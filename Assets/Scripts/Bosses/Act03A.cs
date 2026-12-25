using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    // The bosses of stages 21 to 23 (RSG-T128): a bell that has gone on calling since its crew died, a reef beast on guard over
    // the spawn, and the thing that owns the kelp. All three are built of many parts on real joints and moved by springs, so that
    // what hangs from them follows late and comes to rest late.

    /// <summary>A number on a spring: follows late, runs past, settles.</summary>
    public struct Spring
    {
        public float X, V;
        public float Tick(float to, float stiff, float damp, float dt)
        {
            dt = Mathf.Min(dt, 0.033f);
            V += ((to - X) * stiff - V * damp) * dt;
            return X += V * dt;
        }
    }

    /// <summary>What the three are modelled with.</summary>
    static class Sinew
    {
        /// <summary>A limb through these points, drawn afresh: a point where its radius is nothing.</summary>
        public static void Limb(Weave w, IList<Vector3> p, IList<float> r, int sides, int count = 0)
        {
            int n = count > 0 ? count : p.Count;
            Vector3 side = Vector3.zero, s0 = default, u0 = default;
            for (int i = 0; i < n; i++)
            {
                Vector3 along = (p[Mathf.Min(i + 1, n - 1)] - p[Mathf.Max(i - 1, 0)]).normalized;
                if (along == Vector3.zero) along = Vector3.forward;
                if (i == 0) side = Vector3.Cross(along, Mathf.Abs(along.y) > 0.9f ? Vector3.forward : Vector3.up);
                side = Vector3.ProjectOnPlane(side, along).normalized;
                Vector3 up = Vector3.Cross(along, side);
                if (i > 0)
                    for (int k = 0; k < sides; k++)
                    {
                        float a = k * Tunnel.TwoPi / sides, b = (k + 1) * Tunnel.TwoPi / sides;
                        Vector3 A(Vector3 c, Vector3 x, Vector3 y, float q, float rad) => c + (x * Mathf.Cos(q) + y * Mathf.Sin(q)) * rad;
                        w.From((p[i - 1] + p[i]) * 0.5f, A(p[i - 1], s0, u0, a, r[i - 1]), A(p[i], side, up, a, r[i]), A(p[i], side, up, b, r[i]), A(p[i - 1], s0, u0, b, r[i - 1]));
                    }
                s0 = side; u0 = up;
            }
        }

        /// <summary>A hoop of rod.</summary>
        public static Sculpt Hoop(this Sculpt s, Vector3 c, Vector3 x, Vector3 y, float radius, float thick, int round = 24, int sides = 6)
        {
            var p = new Vector3[round + 1]; var r = new float[round + 1];
            for (int i = 0; i <= round; i++) { float a = i * Tunnel.TwoPi / round; p[i] = c + (x * Mathf.Cos(a) + y * Mathf.Sin(a)) * radius; r[i] = thick; }
            return s.Tube(p, r, sides);
        }

        /// <summary>A bottle: a drum with domed ends.</summary>
        public static Sculpt Flask(this Sculpt s, Vector3 a, Vector3 b, float r, int sides = 10)
        {
            Vector3 d = (b - a).normalized * r;
            return s.Tube(new[] { a, a + d * 0.18f, a + d * 0.55f, b - d * 0.55f, b - d * 0.18f, b }, new[] { r * 0.25f, r * 0.72f, r, r, r * 0.72f, r * 0.25f }, sides);
        }
    }

    // ================================================================ 21

    /// <summary>
    /// THE DROWNED BELL. A deep-sea pressure hull hung from a length of its own chain, crusted with two seasons of growth, ballast
    /// swinging at its rim, its work arms still answering a dead man's console. It swings like the bell it looks like: at the top of
    /// each swing the sonar runs out of its mouth on a jointed mast and calls, and with each call the water stands higher in the ring.
    /// </summary>
    public sealed class DrownedBell : KitBoss
    {
        static readonly Color Bronze = new Color(0.2f, 0.27f, 0.235f), Rust = new Color(0.25f, 0.115f, 0.06f), Pale = new Color(0.42f, 0.44f, 0.38f), Sonar = new Color(0.1f, 1f, 0.35f);
        const int Weights = 11, Links = 9, Mast = 8, Weeds = 13;
        const float Long = 7.6f;
        static readonly Vector2[] Shape = { new Vector2(0.5f, 0.35f), new Vector2(1.25f, 0.2f), new Vector2(1.95f, -0.25f), new Vector2(2.4f, -0.95f), new Vector2(2.62f, -2f), new Vector2(2.75f, -3.2f), new Vector2(2.98f, -4.4f), new Vector2(3.35f, -5.4f), new Vector2(3.9f, -6.3f), new Vector2(4.5f, -7f), new Vector2(4.85f, -7.6f) };

        sealed class Arm { public Transform Shoulder, Elbow, Wrist; public readonly Transform[] Claw = new Transform[3]; public Spring Lift, Bend, Turn; public float Side, Grip; public bool Gone; }
        Transform bell, head, glow, backlight, inner;
        readonly Transform[] link = new Transform[Links], weight = new Transform[Weights], weight2 = new Transform[Weights], mast = new Transform[Mast];
        readonly Spring[] hang = new Spring[Weights], late = new Spring[Weights];
        readonly Arm[] arms = new Arm[2];
        readonly List<MeshRenderer> cracks = new List<MeshRenderer>(), ports = new List<MeshRenderer>();
        Weave weed;
        Spring swing, tilt, reach, jolt, chain;
        Clear open;
        Flood flood;
        float wantSwing, wantReach, flinch, pulse, side = 1f, crackle, bright;
        int hp;
        bool dying;

        protected override float Grade => 0.4f;
        protected override float Uptime => 0.34f;
        protected override bool HullTurns => false;

        /// <summary>A place on the outside of the hull, and which way is out of it there. a: round it, 0 to the right, -90 degrees to the front.</summary>
        static Vector3 Skin(float a, float y, float off, out Vector3 normal)
        {
            int i = 0;
            while (i < Shape.Length - 2 && Shape[i + 1].y > y) i++;
            Vector2 p = Shape[i], q = Shape[i + 1], d = (q - p).normalized;
            float r = Mathf.Lerp(p.x, q.x, Mathf.InverseLerp(p.y, q.y, y));
            normal = new Vector3(Mathf.Cos(a) * -d.y, d.x, Mathf.Sin(a) * -d.y).normalized;
            return new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r) + normal * off;
        }

        protected override void Build()
        {
            Body.Radius = R * 0.84f;
            backlight = Around.Backlight(Hull, new Color(0.15f, 0.65f, 0.6f), 0.34f, R * 4.4f);
            bell = Smith.Node(Hull, "Bell");
            Material bronze = Skins.Of(Surface.Plate, Bronze, 5.2f, 0.07f), rust = Skins.Of(Surface.Plate, Rust, 3f, 0.05f), dark = Skins.Of(Surface.Plate, Bronze * 0.45f, 3f, 0.05f), growth = Skins.Of(Surface.Rock, new Color(0.2f, 0.25f, 0.2f), 1.6f, 0.06f), shell = Skins.Of(Surface.Stone, Pale * 0.8f, 1.5f, 0.06f);
            // The hull: one casting, thick at the lip, open below, with its frames showing on the inside.
            var cast = new Sculpt();
            cast.Lathe(Shape, 30, Vector3.zero, Quaternion.identity);
            cast.Lathe(new[] { new Vector2(4.85f, -7.6f), new Vector2(4.98f, -7.85f), new Vector2(4.8f, -8.05f), new Vector2(4.45f, -7.9f), new Vector2(4.3f, -7.4f) }, 30, Vector3.zero, Quaternion.identity);
            Forms.Put(bell, "Casting", cast, bronze);
            var lining = new Sculpt();
            lining.Lathe(new[] { new Vector2(4.3f, -7.4f), new Vector2(3.55f, -6.2f), new Vector2(2.85f, -5f), new Vector2(2.5f, -3.4f), new Vector2(2.3f, -1.8f), new Vector2(1.6f, -0.8f), new Vector2(0f, -0.5f) }, 24, Vector3.zero, Quaternion.identity);
            for (int i = 0; i < 12; i++) { float a = i * Tunnel.TwoPi / 12f; for (int k = 0; k < 3; k++) { Vector2 p = new[] { new Vector2(4.2f, -7.4f), new Vector2(3.4f, -6.1f), new Vector2(2.7f, -4.9f), new Vector2(2.4f, -3.4f) }[k], q = new[] { new Vector2(3.4f, -6.1f), new Vector2(2.7f, -4.9f), new Vector2(2.4f, -3.4f), Vector2.zero }[k]; lining.Beam(new Vector3(Mathf.Cos(a) * p.x, p.y, Mathf.Sin(a) * p.x), new Vector3(Mathf.Cos(a) * q.x, q.y, Mathf.Sin(a) * q.x), 0.16f); } }
            Forms.Put(bell, "Lining", lining, dark);
            Sculpt iron = new Sculpt(), rivets = new Sculpt(), patch = new Sculpt(), pipe = new Sculpt();
            foreach (float y in new[] { -0.7f, -2.3f, -4.3f, -6.1f, -7.3f }) { Vector3 e = Skin(0f, y, 0.06f, out _); iron.Hoop(new Vector3(0f, y, 0f), Vector3.right, Vector3.forward, e.x, y < -7f ? 0.24f : 0.15f, 30); for (int i = 0; i < 30; i++) { Vector3 p = Skin((i + 0.5f) * Tunnel.TwoPi / 30f, y + 0.3f, 0.02f, out Vector3 n); rivets.Lump(p, new Vector3(0.09f, 0.09f, 0.09f), Quaternion.identity, 0f, 5, 3); } }
            for (int i = 0; i < 10; i++)
            {
                float a = (i + 0.5f) * Tunnel.TwoPi / 10f;
                for (int k = 2; k < 9; k++) iron.Beam(Skin(a, Shape[k].y, 0.05f, out _), Skin(a, Shape[k + 1].y, 0.05f, out _), 0.2f);
            }
            // Repairs, plate over plate, each a little crooked.
            for (int i = 0; i < 17; i++)
            {
                float h = Forms.Hash(i, 3), a = i * 2.4f, y = -1.2f - 5.2f * Forms.Hash(i, 8);
                Vector3 p = Skin(a, y, 0.04f, out Vector3 n);
                Quaternion q = Quaternion.LookRotation(n, Vector3.up) * Forge.Turn(9f * (h - 0.5f));
                Vector3 size = new Vector3(0.8f + 0.7f * h, 0.7f + 0.6f * Forms.Hash(i, 9), 0.12f);
                patch.Box(p, size, q);
                for (int c = 0; c < 4; c++) rivets.Lump(p + q * new Vector3((c % 2 - 0.5f) * size.x * 0.8f, (c / 2 - 0.5f) * size.y * 0.8f, 0.08f), Vector3.one * 0.07f, Quaternion.identity, 0f, 5, 3);
            }
            // Portholes between the frames, two rows, most of them still lit from inside.
            for (int i = 0; i < 10; i++)
                for (int row = 0; row < 2; row++)
                {
                    if (row == 1 && i % 2 == 0) continue;
                    float a = i * Tunnel.TwoPi / 10f - Mathf.PI * 0.5f, y = row == 0 ? -3.3f : -5.3f, r = row == 0 ? 0.52f : 0.42f;
                    if (row == 0 && i == 0) continue;     // the hatch is here
                    Vector3 p = Skin(a, y, 0.02f, out Vector3 n), x = Vector3.Cross(Vector3.up, n).normalized, u = Vector3.Cross(n, x);
                    iron.Hoop(p + n * 0.08f, x, u, r, 0.13f, 14, 5);
                    for (int c = 0; c < 7; c++) { float b = c * 0.9f; rivets.Lump(p + n * 0.14f + (x * Mathf.Cos(b) + u * Mathf.Sin(b)) * (r + 0.02f), Vector3.one * 0.06f, Quaternion.identity, 0f, 5, 3); }
                    var pane = new Sculpt(); pane.Lump(p, new Vector3(r, r, 0.14f), Quaternion.LookRotation(n, u), 0f, 12, 5);
                    ports.Add(Forms.Put(bell, "Port", pane, i % 3 == 1 ? Skins.Of(Surface.Ice, new Color(0.06f, 0.09f, 0.1f), 1f, 0.1f) : Look.Glow(new Color(0.2f, 0.85f, 0.5f), 0.95f)).GetComponent<MeshRenderer>());
                }
            // The hatch, with its wheel and dogs.
            {
                Vector3 p = Skin(-Mathf.PI * 0.5f, -3.3f, 0.1f, out Vector3 n), x = Vector3.right, u = Vector3.Cross(n, x);
                patch.Lump(p, new Vector3(0.95f, 1.2f, 0.22f), Quaternion.LookRotation(n, u), 0f, 14, 5);
                iron.Hoop(p + n * 0.12f, x, u, 0.86f, 0.12f, 18, 5).Hoop(p + n * 0.42f, x, u, 0.42f, 0.07f, 14, 5);
                for (int i = 0; i < 4; i++) { float b = i * Mathf.PI / 4f; Vector3 d = x * Mathf.Cos(b) + u * Mathf.Sin(b); iron.Beam(p + n * 0.42f - d * 0.42f, p + n * 0.42f + d * 0.42f, 0.07f); Vector3 e = x * Mathf.Cos(b * 2f + 0.8f) + u * Mathf.Sin(b * 2f + 0.8f); iron.Beam(p + e * 0.7f + n * 0.2f, p + e * 1.15f + n * 0.16f, 0.17f); }
            }
            // Air bottles racked round the shoulder, and the lines that run from them down into the skirt.
            for (int i = 0; i < 8; i++)
            {
                if (i == 6) continue;
                float a = i * Tunnel.TwoPi / 8f + 0.1f;
                Vector3 p = Skin(a, -1.1f, 0.42f, out _), q = Skin(a, -2.7f, 0.46f, out _);
                pipe.Flask(p, q, 0.36f);
                iron.Hoop(Vector3.Lerp(p, q, 0.3f), Vector3.right, Vector3.forward, 0.4f, 0.06f, 10, 4).Hoop(Vector3.Lerp(p, q, 0.75f), Vector3.right, Vector3.forward, 0.4f, 0.06f, 10, 4);
                pipe.Tube(new[] { q, Skin(a, -3.1f, 0.3f, out _), Skin(a + 0.18f, -4f, 0.2f, out _), Skin(a + 0.2f, -5.6f, 0.18f, out _), Skin(a + 0.1f, -6.8f, 0.2f, out _) }, new[] { 0.1f, 0.09f, 0.09f, 0.09f, 0.09f }, 6);
            }
            // The crown: a yoke, its pin, and four stays.
            iron.Box(new Vector3(-0.75f, 0.9f, 0f), new Vector3(0.4f, 1.6f, 0.9f)).Box(new Vector3(0.75f, 0.9f, 0f), new Vector3(0.4f, 1.6f, 0.9f)).Rod(new Vector3(-1.15f, 1.35f, 0f), new Vector3(1.15f, 1.35f, 0f), 0.24f, 9);
            for (int i = 0; i < 4; i++) { float a = Mathf.PI * (0.25f + 0.5f * i); iron.Rod(new Vector3(Mathf.Cos(a) * 0.5f, 1f, Mathf.Sin(a) * 0.4f), Skin(a, -0.8f, 0.1f, out _), 0.11f, 6); }
            Forms.Put(bell, "Frames", iron, rust); Forms.Put(bell, "Rivets", rivets, Skins.Of(Surface.Plate, Bronze * 1.5f, 1f, 0.08f)); Forms.Put(bell, "Repairs", patch, Skins.Of(Surface.Plate, new Color(0.27f, 0.24f, 0.2f), 1.8f, 0.06f)); Forms.Put(bell, "Lines", pipe, Skins.Of(Surface.Plate, new Color(0.36f, 0.27f, 0.1f), 1.6f, 0.07f));
            Grow(growth, shell);
            // Ballast at the rim, each block on two joints of its own.
            for (int i = 0; i < Weights; i++)
            {
                float a = (i + 0.5f) * Tunnel.TwoPi / Weights;
                weight[i] = Smith.Node(bell, "Ballast Chain", new Vector3(Mathf.Cos(a) * 4.7f, -7.9f, Mathf.Sin(a) * 4.7f));
                Sculpt c = new Sculpt(), b = new Sculpt();
                for (int k = 0; k < 3; k++) c.Hoop(new Vector3(0f, -0.14f - 0.24f * k, 0f), k % 2 == 0 ? Vector3.right : Vector3.forward, Vector3.up, 0.15f, 0.05f, 8, 4);
                Forms.Put(weight[i], "Chain", c, rust);
                weight2[i] = Smith.Node(weight[i], "Ballast", new Vector3(0f, -0.75f, 0f));
                float w = 0.5f + 0.16f * Forms.Hash(i, 2);
                b.Hoop(new Vector3(0f, 0f, 0f), Vector3.right, Vector3.up, 0.15f, 0.05f, 8, 4).Tube(new[] { new Vector3(0f, -0.12f, 0f), new Vector3(0f, -0.25f, 0f), new Vector3(0f, -0.4f, 0f), new Vector3(0f, -1.25f, 0f), new Vector3(0f, -1.4f, 0f) }, new[] { w * 0.3f, w * 0.7f, w, w * 1.1f, w * 0.8f }, 8).Hoop(new Vector3(0f, -0.85f, 0f), Vector3.right, Vector3.forward, w * 1.08f, 0.06f, 12, 4);
                Forms.Put(weight2[i], "Block", b, i % 3 == 0 ? rust : dark);
            }
            for (int i = 0; i < Links; i++)
            {
                link[i] = Smith.Node(Hull, "Link");
                var s = new Sculpt();
                s.Tube(new[] { new Vector3(-0.3f, -0.45f, 0f), new Vector3(-0.3f, 0.45f, 0f), new Vector3(-0.12f, 0.72f, 0f), new Vector3(0.12f, 0.72f, 0f), new Vector3(0.3f, 0.45f, 0f), new Vector3(0.3f, -0.45f, 0f), new Vector3(0.12f, -0.72f, 0f), new Vector3(-0.12f, -0.72f, 0f), new Vector3(-0.3f, -0.45f, 0f) }, new[] { 0.16f, 0.16f, 0.16f, 0.16f, 0.16f, 0.16f, 0.16f, 0.16f, 0.16f }, 6);
                Forms.Put(link[i], "Iron", s, i % 2 == 0 ? rust : dark);
            }
            for (int i = 0; i < 2; i++) WorkArm(i, rust, dark, bronze);
            BuildMast(dark, rust);
            // The cracks that will open when it goes: from the rim up to the crown.
            for (int i = 0; i < 9; i++)
            {
                var s = new Sculpt(); var p = new List<Vector3>(); var r = new List<float>();
                float a = -Mathf.PI * 0.5f + (i - 4) * 0.36f;
                for (int k = 0; k < 9; k++) { a += 0.16f * (Forms.Hash(i, k) - 0.5f); p.Add(Skin(a, -7.5f + 0.86f * k, 0.09f, out _)); r.Add(k == 8 ? 0f : 0.09f * (1f - k / 11f)); }
                s.Tube(p, r, 4);
                MeshRenderer c = Forms.Put(bell, "Crack", s, Look.Glow(new Color(0.65f, 1f, 0.8f), 2f)).GetComponent<MeshRenderer>();
                c.gameObject.SetActive(false);
                cracks.Add(c);
            }
            weed = new Weave(Hull, "Weed", Skins.Of(Surface.Hide, new Color(0.13f, 0.24f, 0.1f), 1.5f, 0.1f));
            inner = MeshKit.Child(bell, "Light Inside", Look.HaloCard, Look.Halo(new Color(0.12f, 0.8f, 0.4f), 0.5f), new Vector3(0f, -6.6f, 0f), Vector3.zero, 6f).transform;
            for (int i = 0; i < Weights; i++) hang[i].X = late[i].X = 0f;
        }

        void Grow(Material growth, Material shell)
        {
            // Two seasons of it, thickest at the rim and wherever water stands: mussels in clumps, worm tubes, sponge.
            Sculpt g = new Sculpt(), s = new Sculpt();
            for (int i = 0; i < 30; i++)
            {
                float a = i * 2.17f, y = -7.4f + 3.6f * Mathf.Pow(Forms.Hash(i, 4), 2.2f);
                if (Mathf.Abs(Tunnel.Delta(a, -Mathf.PI * 0.5f)) < 0.35f && y > -4.8f) continue;
                Vector3 p = Skin(a, y, 0.05f, out Vector3 n);
                float k = 0.24f + 0.34f * Forms.Hash(i, 6);
                g.Lump(p, new Vector3(k * 1.5f, k * 1.2f, k * 0.7f), Quaternion.LookRotation(n, Vector3.up), 0.25f, 8, 5);
                for (int c = 0; c < 6; c++)
                {
                    float b = c * 1.05f + i, q = k * (0.7f + 0.5f * Forms.Hash(i, c));
                    Vector3 o = p + Quaternion.LookRotation(n, Vector3.up) * new Vector3(Mathf.Cos(b) * q, Mathf.Sin(b) * q, k * 0.45f);
                    if (i % 3 == 0) s.Tube(new[] { o - n * 0.2f, o + n * 0.25f, o + n * 0.5f + Vector3.up * 0.18f }, new[] { 0.07f, 0.08f, 0.1f }, 6);
                    else s.Lump(o, new Vector3(0.12f, 0.24f, 0.09f), Quaternion.LookRotation(n, Vector3.up) * Forge.Turn(b * 57f), 0.05f, 6, 4);
                }
            }
            Forms.Put(bell, "Growth", g, growth); Forms.Put(bell, "Mussels", s, shell);
        }

        void WorkArm(int i, Material rust, Material dark, Material bronze)
        {
            float e = i == 0 ? -1f : 1f;
            var arm = arms[i] = new Arm { Side = e };
            Vector3 at = Skin(-Mathf.PI * 0.5f + e * 0.95f, -5f, 0.3f, out _);
            arm.Shoulder = Smith.Node(bell, "Shoulder", at);
            // Every length of it is a pair of plates with a ram between, on a drum of a joint.
            void Length(Transform on, float len, float w)
            {
                Sculpt plate = new Sculpt(), ram = new Sculpt();
                for (int s = -1; s <= 1; s += 2) plate.Wedge(new Vector3(0f, 0f, s * w * 0.8f), new Vector3(0f, -len, s * w * 0.55f), w * 0.95f, w * 0.6f, 0.13f, 0.11f);
                for (int k = 1; k < 4; k++) plate.Beam(new Vector3(-w * 0.4f, -len * k / 4f, -w * 0.7f), new Vector3(w * 0.4f, -len * (k + 0.4f) / 4f, w * 0.7f), 0.09f);
                ram.Rod(new Vector3(0f, 0f, -w * 1.15f), new Vector3(0f, 0f, w * 1.15f), w * 0.95f, 12).Rod(new Vector3(w * 0.9f, -len * 0.12f, 0f), new Vector3(w * 0.7f, -len * 0.55f, 0f), w * 0.3f, 8).Rod(new Vector3(w * 0.7f, -len * 0.55f, 0f), new Vector3(w * 0.45f, -len * 0.92f, 0f), w * 0.17f, 8);
                ram.Tube(new[] { new Vector3(-w * 0.9f, 0.1f, -w * 0.6f), new Vector3(-w * 1.5f, -len * 0.4f, -w * 0.5f), new Vector3(-w * 0.6f, -len * 0.95f, -w * 0.4f) }, new[] { 0.06f, 0.06f, 0.06f }, 5);
                Forms.Put(on, "Plates", plate, bronze); Forms.Put(on, "Rams", ram, dark);
            }
            Length(arm.Shoulder, 2.9f, 0.5f);
            arm.Elbow = Smith.Node(arm.Shoulder, "Elbow", new Vector3(0f, -2.9f, 0f));
            Length(arm.Elbow, 2.5f, 0.4f);
            arm.Wrist = Smith.Node(arm.Elbow, "Wrist", new Vector3(0f, -2.5f, 0f));
            Forms.Put(arm.Wrist, "Palm", new Sculpt().Tube(new[] { new Vector3(0f, 0.2f, 0f), new Vector3(0f, -0.1f, 0f), new Vector3(0f, -0.5f, 0f), new Vector3(0f, -0.7f, 0f) }, new[] { 0.3f, 0.45f, 0.5f, 0.3f }, 10), rust);
            for (int k = 0; k < 3; k++)
            {
                Transform turn = Smith.Node(arm.Wrist, "Knuckle", new Vector3(0f, -0.5f, 0f));
                turn.localRotation = Quaternion.Euler(0f, k * 120f, 0f);
                arm.Claw[k] = Smith.Node(turn, "Finger", new Vector3(0.38f, 0f, 0f));
                Forms.Put(arm.Claw[k], "Jaw", new Sculpt().Rod(new Vector3(0f, 0f, -0.2f), new Vector3(0f, 0f, 0.2f), 0.17f, 8).Wedge(new Vector3(0f, 0f, 0f), new Vector3(0.42f, -0.7f, 0f), 0.2f, 0.17f, 0.17f, 0.15f).Wedge(new Vector3(0.42f, -0.66f, 0f), new Vector3(0.02f, -1.45f, 0f), 0.17f, 0.03f, 0.15f, 0.04f), k == 0 ? bronze : dark);
            }
        }

        void BuildMast(Material dark, Material rust)
        {
            for (int i = 0; i < Mast; i++)
            {
                mast[i] = Smith.Node(Hull, "Mast");
                var s = new Sculpt();     // one metre long, stretched to the gap it spans
                for (int k = 0; k < 3; k++) { float a = k * Tunnel.TwoPi / 3f, b = a + Tunnel.TwoPi / 3f; Vector3 p = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 0.34f, q = new Vector3(Mathf.Cos(b), 0f, Mathf.Sin(b)) * 0.34f; s.Rod(p, p + Vector3.down, 0.075f, 6).Rod(p, q + Vector3.down, 0.05f, 5); }
                s.Hoop(Vector3.zero, Vector3.right, Vector3.forward, 0.42f, 0.1f, 12, 5);
                Forms.Put(mast[i], "Truss", s, i % 2 == 0 ? dark : rust);
            }
            head = NewNode("Sonar");
            Sculpt body = new Sculpt(), cage = new Sculpt(), cells = new Sculpt();
            body.Tube(new[] { new Vector3(0f, 0.9f, 0f), new Vector3(0f, 0.6f, 0f), new Vector3(0f, 0.2f, 0f), new Vector3(0f, -0.7f, 0f), new Vector3(0f, -1.1f, 0f) }, new[] { 0.4f, 0.8f, 0.95f, 0.95f, 0.4f }, 12);
            for (int k = 0; k < 8; k++) { float a = k * Mathf.PI / 4f + 0.39f; Vector3 o = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)); cage.Tube(new[] { o * 0.6f + Vector3.up * 0.8f, o * 1.4f + Vector3.up * 0.25f, o * 1.45f + Vector3.down * 0.7f, o * 0.75f + Vector3.down * 1.35f, o * 0.2f + Vector3.down * 1.5f }, new[] { 0.09f, 0.09f, 0.09f, 0.08f, 0.06f }, 6); }
            cage.Hoop(new Vector3(0f, -0.2f, 0f), Vector3.right, Vector3.forward, 1.46f, 0.09f, 20, 5);
            for (int row = 0; row < 3; row++) for (int k = 0; k < 12; k++) { float a = (k + row * 0.5f) * Tunnel.TwoPi / 12f; cells.Box(new Vector3(Mathf.Cos(a) * 0.98f, 0.1f - 0.36f * row, Mathf.Sin(a) * 0.98f), new Vector3(0.36f, 0.27f, 0.16f), Quaternion.Euler(0f, 90f - a * Mathf.Rad2Deg, 0f)); }
            Forms.Put(head, "Housing", body, dark); Forms.Put(head, "Cage", cage, rust);
            Lamp(head, cells.Done("sonar cells"), Vector3.zero);
            glow = MeshKit.Child(Hull, "Call", Look.HaloCard, Look.Halo(Sonar, 0.8f), new Vector3(0f, -0.2f, 0f), Vector3.zero, 1f).transform;
            Core = new Part { Name = "Emitter", T = head, Hp = 100, Max = 100, Color = Sonar, Size = 2f };
            Guard(open = new Clear(), Core);
        }

        /// <summary>Only while its sonar hangs clear of the rim, and only from the side it has swung out to.</summary>
        sealed class Clear : Lock
        {
            public bool Out;
            public float At;
            public override bool Open(Part p) => Out;
            public override bool Accepts(Part p, float angle, KitBoss boss) => Out && Mathf.Abs(Tunnel.Delta(At, angle)) < 0.85f;
            public override float StandAt(Part p, KitBoss boss, ref bool roll) => Out ? At : float.NaN;
        }

        void Call()
        {
            pulse = 1f; jolt.V += 9f;
            AudioHub.I.Play(Sfx.Ping, 1f, 0.42f); AudioHub.I.Play(Sfx.Ping, 0.7f, 0.84f); AudioHub.I.Play(Sfx.BigBoom, 0.5f, 0.4f);
            Effects.I.Shock(head.position, Sonar, 5f, 0.6f);
            Juice.I.Shake(0.3f);
        }

        protected override IEnumerator Round()
        {
            flood = Flood.Create(G.HazardRoot, Halved ? 0.3f : 0f);
            G.AddHazard(flood);
            float[] level = Halved ? new[] { -0.42f, -0.08f, 0.14f } : new[] { -0.6f, -0.24f, 0.1f };
            for (int k = 0; k < 3; k++)
            {
                side = -side;
                // It draws back the other way first, then the whole weight of it comes over.
                wantSwing = -side * 26f;
                AudioHub.I.Play(Sfx.Hit, 0.5f, 0.35f);
                yield return Wait(0.62f);
                wantSwing = side * 97f;
                AudioHub.I.Play(Sfx.WallPass, 0.7f, 0.4f);
                yield return Wait(0.6f);
                wantReach = 1f;
                yield return Wait(0.35f);
                open.At = side > 0f ? 0.5f : Mathf.PI - 0.5f;
                open.Out = true;
                Call();
                flood.Raise(level[k]);
                yield return Wait(1.05f);
                // The call goes out as a ring of light: there is one gap in it, up where the water has not reached.
                Wave(Sonar, 0.9f, 0.5f, 0.55f, Mathf.PI * 0.5f - side * (Halved ? 0.75f : 0.5f));
                yield return Wait(Halved ? 1.45f : 1.75f);
                open.Out = false;
                wantReach = 0f;
                yield return Wait(0.3f);
            }
            wantSwing = 0f;
            yield return Wait(0.5f);
            flood.Drain();
            AudioHub.I.Play(Sfx.WallPass, 0.6f, 0.3f);
            // What it still carries for blasting, rolled out while the water falls.
            float you = G.Player.Angle;
            yield return AimedBurst(() => arms[1].Gone ? CentrePos : arms[1].Wrist.position, Halved ? 7 : 5, 0.16f, 14f);
            yield return Wait(0.6f);
            Charges c = PlantCharges(0.36f, new Color(1f, 0.55f, 0.15f), 1.5f, 0.35f, you, you + 1.1f, you - 1.1f, you + Mathf.PI);
            yield return Until(c);
            yield return Wait(0.3f);
        }

        protected override void OnLit(Part p, bool lit) => AudioHub.I.Play(lit ? Sfx.PowerUp : Sfx.Hit, 0.4f, lit ? 0.7f : 0.5f);

        protected override void OnHalved()
        {
            // The left arm goes, half the ports blow in, and the first cracks show.
            Arm a = arms[0];
            Vfx.I.Fireball(a.Elbow.position, 1.8f, new Color(1f, 0.6f, 0.25f));
            Breakup.I.Wreck(a.Elbow, a.Elbow.position, new Vector3(-5f, -2f, -5f), 1.4f, 2f, 0.3f, 16, 0.5f);
            a.Elbow.gameObject.SetActive(false);
            a.Gone = true;
            for (int i = 0; i < ports.Count; i += 2) { Effects.I.Sparkle(ports[i].bounds.center, Brine.Foam, 6, 1.2f); ports[i].sharedMaterial = Skins.Of(Surface.Ice, new Color(0.04f, 0.06f, 0.07f), 1f, 0.05f); }
            for (int i = 3; i < 6; i++) cracks[i].gameObject.SetActive(true);
            jolt.V += 22f; swing.V += 160f * side;
            AudioHub.I.Play(Sfx.BigBoom, 0.9f, 0.9f);
            Juice.I.Shake(0.7f);
        }

        protected override void Pose(float dt)
        {
            if (Core.Hp < hp) flinch = 1f;
            hp = Core.Hp;
            flinch = Mathf.MoveTowards(flinch, 0f, dt * 4f);
            pulse = Mathf.MoveTowards(pulse, 0f, dt * 1.1f);
            float t = FightTime + 0.01f;
            Around.Fade(backlight, CurrentZ - Z);
            swing.Tick(State == St.Intro ? 14f * Mathf.Sin(Time.time * 1.7f) : dying ? 0f : wantSwing + (wantSwing == 0f ? 9f * Mathf.Sin(t * 1.5f) : 4f * Mathf.Sin(t * 2.3f)), 26f, 5.2f, dt);
            tilt.Tick(24f + 5f * Mathf.Sin(t * 0.9f) - 14f * Mathf.Abs(swing.X) / 97f + 5f * flinch * Mathf.Sin(t * 45f), 20f, 5f, dt);
            jolt.Tick(0f, 160f, 9f, dt);
            reach.Tick(wantReach, 60f, 9f, dt);
            float th = swing.X * Mathf.Deg2Rad;
            var pivot = new Vector3(-3.6f * Mathf.Sin(th), 3.7f - 1.7f * (1f - Mathf.Cos(th)) + 0.12f * jolt.X, 0f);
            Hull.localScale = Vector3.one * 1.18f;
            bell.localPosition = pivot;
            bell.localRotation = Quaternion.Euler(tilt.X, 0f, 0f) * Forge.Turn(swing.X) * Quaternion.Euler(0f, 16f * Mathf.Sin(t * 0.43f), 0f);
            Chain(pivot, dt, t);
            // The ballast lags the swing: each on its own two joints.
            Vector3 down = bell.InverseTransformDirection(Vector3.down);
            for (int i = 0; i < Weights; i++)
            {
                float a = (i + 0.5f) * Tunnel.TwoPi / Weights, outward = Mathf.Cos(a), rate = 34f + 9f * Forms.Hash(i, 5);
                float to = Mathf.Clamp(Mathf.Atan2(down.x, Mathf.Max(0.25f, -down.y)) * Mathf.Rad2Deg, -72f, 72f);
                to = outward > 0f ? Mathf.Max(to, -20f) : Mathf.Min(to, 20f);      // the lip stops it swinging in
                hang[i].Tick(to, rate, 4.5f, dt); late[i].Tick(hang[i].X, rate * 0.8f, 3.6f, dt);
                float fore = Mathf.Clamp(-Mathf.Atan2(down.z, Mathf.Max(0.3f, -down.y)) * Mathf.Rad2Deg, -50f, 50f);
                weight[i].localRotation = Quaternion.Euler(fore, 0f, hang[i].X);
                weight2[i].localRotation = Quaternion.Euler(fore * 0.3f + 4f * Mathf.Sin(t * 2.1f + i), 0f, (late[i].X - hang[i].X) * 1.6f);
            }
            foreach (Arm a in arms)
            {
                // At rest they feel about in front of it; on the swing they fly out, on the call they clench.
                float idle = Mathf.Sin(t * 1.1f + a.Side * 1.3f), push = -swing.V * 0.12f, clench = Mathf.Max(pulse, flinch);
                a.Lift.Tick(a.Side * (34f + 13f * idle) + push + (a.Gone ? 12f * Mathf.Sin(t * 7f) : 0f), 40f, 7f, dt);
                a.Bend.Tick(-a.Side * (58f + 20f * Mathf.Sin(t * 1.1f + a.Side * 1.3f - 0.8f) + 34f * clench) + push * 0.8f, 46f, 6f, dt);
                a.Turn.Tick(30f * Mathf.Sin(t * 0.8f + a.Side) + push, 30f, 5f, dt);
                a.Grip = Mathf.MoveTowards(a.Grip, clench > 0.2f ? 0f : 0.5f + 0.5f * Mathf.Sin(t * 1.7f + a.Side * 2f), dt * 3f);
                a.Shoulder.localRotation = Quaternion.Euler(38f + 9f * Mathf.Sin(t * 0.9f + a.Side), 0f, a.Lift.X);
                a.Elbow.localRotation = Quaternion.Euler(24f + 7f * idle, 0f, a.Bend.X);
                a.Wrist.localRotation = Quaternion.Euler(10f * idle, a.Turn.X, a.Bend.X * -0.3f);
                foreach (Transform c in a.Claw) c.localRotation = Forge.Turn(34f * a.Grip - 8f);
            }
            // The mast: folded up inside, run out past the lip on a long curve, its tip a beat behind the rest.
            float k = Mathf.Clamp(reach.X, 0f, 1.15f), end = Mathf.Lerp(-6.4f, -11.2f, k), curl = Mathf.Clamp(-swing.V * 0.012f, -1.8f, 1.8f) + 0.35f * Mathf.Sin(t * 1.9f) + 0.5f * flinch * Mathf.Sin(t * 40f);
            Vector3 On(float u) => new Vector3(curl * u * u, Mathf.Lerp(-1.6f, end, u), 0.25f * Mathf.Sin(t * 1.3f + 2f * u) * u);
            for (int i = 0; i < Mast; i++)
            {
                Vector3 a = bell.localPosition + bell.localRotation * On(i / (float)Mast), b = bell.localPosition + bell.localRotation * On((i + 1f) / Mast);
                mast[i].localPosition = a;
                mast[i].localRotation = Quaternion.FromToRotation(Vector3.down, (b - a).normalized);
                mast[i].localScale = new Vector3(1f, (b - a).magnitude, 1f);
            }
            Vector3 tip = bell.localPosition + bell.localRotation * On(1f), from = bell.localPosition + bell.localRotation * On(0.9f);
            head.localPosition = tip + (tip - from).normalized * 0.8f;
            head.localRotation = Quaternion.FromToRotation(Vector3.down, (tip - from).normalized) * Quaternion.Euler(0f, t * 70f, 0f);
            bright = Mathf.MoveTowards(bright, open.Out ? 1f : 0.25f, dt * 3f);
            glow.localPosition = head.localPosition + Vector3.back * 1.6f;
            glow.localScale = Vector3.one * ((State == St.Intro ? 0.4f : 1f) * (3.2f * bright + 6f * pulse + 0.5f * Mathf.Sin(t * 6f) * bright));
            inner.rotation = Quaternion.identity;
            inner.localScale = Vector3.one * (4f + 7f * pulse + (dying ? 14f * crackle : 0f));
            Strands(t);
            if (State != St.Dying) CoreOpen = open.Out;
        }

        void Chain(Vector3 pivot, float dt, float t)
        {
            // Snapped off above, and still trying to follow.
            chain.Tick(swing.X, 14f, 3f, dt);
            Vector3 a = pivot + Forge.Turn(swing.X) * new Vector3(0f, 1.5f, 0f);
            for (int i = 0; i < Links; i++)
            {
                float k = (i + 1f) / Links, lean = Mathf.Lerp(swing.X, chain.X, k) * (1f - k * 0.55f) * -0.55f + 9f * Mathf.Sin(t * 1.4f - i * 0.7f) * k;
                Vector3 d = Forge.Turn(lean) * Vector3.up * 0.98f + Vector3.forward * (0.12f * i * 0.2f);
                link[i].localPosition = a + d * 0.5f;
                link[i].localRotation = Quaternion.FromToRotation(Vector3.up, d.normalized) * Quaternion.Euler(0f, i % 2 * 90f, 0f);
                a += d;
            }
        }

        void Strands(float t)
        {
            weed.Clear();
            var p = new Vector3[7]; var r = new float[7];
            for (int i = 0; i < Weeds; i++)
            {
                float a = i * Tunnel.TwoPi / Weeds + 0.2f, len = 1.8f + 2.6f * Forms.Hash(i, 7);
                Vector3 at = bell.localPosition + bell.localRotation * Skin(a, -6.2f + 2.6f * Forms.Hash(i, 9), 0.1f, out Vector3 n), d = bell.localRotation * n;
                p[0] = at;
                for (int j = 1; j < 7; j++)
                {
                    float k = j / 6f;
                    d = Vector3.Lerp(d, Vector3.down + new Vector3(-swing.V * 0.012f + 0.4f * Mathf.Sin(t * 1.6f + i - k * 3f), 0f, -0.2f), 0.45f).normalized;
                    p[j] = p[j - 1] + d * (len / 6f);
                    r[j] = 0.13f * (1f - k) * (j % 2 == 0 ? 1f : 1.7f);
                }
                r[0] = 0.1f;
                Sinew.Limb(weed, p, r, 4);
            }
            weed.Done();
        }

        protected override IEnumerator Die()
        {
            // The last call has no answer either. It swings to rest, the cracks climb from rim to crown, light fills it, and it goes in on itself.
            dying = true; open.Out = false; wantReach = 0.25f;
            swing.V = 120f * side;
            for (int i = 0; i < cracks.Count; i++)
            {
                MeshRenderer c = cracks[(i * 4 + 4) % 9];
                c.gameObject.SetActive(true);
                crackle = (i + 1f) / cracks.Count;
                jolt.V += 10f; flinch = 1f;
                Vector3 at = c.bounds.center;
                Effects.I.Sparkle(at, new Color(0.6f, 1f, 0.85f), 8, 1.5f);
                Effects.I.Debris(at, Bronze * 1.8f, 5, 1.2f);
                AudioHub.I.Play(Sfx.Hit, 0.8f, 0.35f + 0.05f * i);
                AudioHub.I.Play(Sfx.Ping, 0.5f, 0.42f - 0.02f * i);
                Juice.I.Shake(0.12f + 0.04f * i);
                yield return Wait(Mathf.Lerp(0.42f, 0.16f, crackle));
            }
            foreach (MeshRenderer m in ports) m.sharedMaterial = Look.Glow(new Color(0.65f, 1f, 0.8f), 2f);
            pulse = 1f;
            AudioHub.I.Play(Sfx.Ping, 1f, 0.3f);
            yield return Wait(0.45f);
            Vector3 full = transform.localScale;
            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.55f)
            {
                // Crushed: it folds from the sides first.
                float e = t * t;
                transform.localScale = Vector3.Scale(full, new Vector3(Mathf.Max(0.04f, 1f - e * 1.1f), Mathf.Max(0.05f, 1f - 0.7f * e), Mathf.Max(0.04f, 1f - e)));
                if (Random.value < 0.8f) Effects.I.Sparks(CentrePos + (Vector3)(Random.insideUnitCircle.normalized * R * (1.2f - e)), Brine.Foam, 2);
                Juice.I.Shake(0.2f);
                yield return null;
            }
            HideAll();
            transform.localScale = full;
            Vfx.I.Fireball(CentrePos, 5f, new Color(0.5f, 1f, 0.85f));
            Effects.I.Burst(CentrePos, new Color(0.6f, 1f, 0.9f), 6f, 40, false);
            Effects.I.Shock(CentrePos, Brine.Foam, 12f, 0.7f);
            Effects.I.Debris(CentrePos, Bronze * 1.8f, 30, 2f);
            AudioHub.I.Play(Sfx.BigBoom, 1f, 0.5f);
            Juice.I.Flash(new Color(0.7f, 1f, 0.9f), 0.6f);
            Juice.I.Shake(1f);
        }
    }

    /// <summary>
    /// Water across the ring, up to a level. It is solid to a ship until it drains. After the Bell is hurt it slops from side to side as
    /// well. Levels are in ring radii, up from the middle.
    /// </summary>
    public sealed class Flood : Hazard
    {
        const int Wide = 24, Along = 15;
        const float Front = -1.4f, Back = 84f, Dry = -1.7f;
        Weave water, foam, veil;
        float level = Dry, want = Dry, slop, age, hurt;
        bool draining;

        public static Flood Create(Transform parent, float slop)
        {
            var go = new GameObject("Flood");
            go.transform.SetParent(parent, false);
            var f = go.AddComponent<Flood>();
            f.slop = slop;
            f.water = new Weave(go.transform, "Water", Look.Lit(Brine.Mid, 0.3f));
            f.foam = new Weave(go.transform, "Foam", Look.Lit(Brine.Foam * 0.8f, 0.25f));
            f.veil = new Weave(go.transform, "Under Water", Brine.Veil(new Color(0.03f, 0.2f, 0.25f, 0.5f)));
            f.Draw();
            return f;
        }

        public void Raise(float to) => want = to;
        public void Drain() { want = Dry; draining = true; }

        float Tip(float at) => slop * Mathf.Sin(at * 1.75f);
        bool Under(Vector2 p, float hull, float later)
        {
            float t = Tip(age + later), l = Mathf.MoveTowards(level, want, later * 0.75f);
            return Mathf.Cos(t) * p.y - Mathf.Sin(t) * p.x < l + hull;
        }

        public override void Tick(float dt, Game game)
        {
            age += dt; hurt -= dt;
            level = Mathf.MoveTowards(level, want, dt * (draining ? 1.1f : 0.75f) * Mathf.Clamp(Mathf.Abs(want - level) * 6f, 0.15f, 1f));
            Draw();
            PlayerShip ship = game.Player;
            if (ship.Alive && hurt <= 0f && !(draining && level < -1.02f) && Under((Vector2)ship.Position / Tunnel.RingRadius, HullHalf * 0.6f / Tunnel.RingRadius, 0f)) { hurt = 0.6f; Effects.I.Sparkle(ship.Position, Brine.Foam, 12, 1.4f); game.PlayerCrash(); }
            if (draining && level <= Dry + 0.02f) Remove();
        }

        float Height(float x, float z) => 0.3f * Mathf.Sin(x * 0.5f + age * 2.1f + z * 0.13f) + 0.24f * Mathf.Sin(z * 0.42f - age * 2.7f + x * 0.2f) + 0.12f * Mathf.Sin(x * 1.3f - age * 3.4f);

        void Draw()
        {
            water.Clear(); foam.Clear(); veil.Clear();
            float t = Tip(age), y = level * Tunnel.RingRadius;
            Vector3 x = new Vector3(Mathf.Cos(t), Mathf.Sin(t), 0f), u = new Vector3(-x.y, x.x, 0f);
            Vector3 P(int i, int j)
            {
                float a = (i / (float)Wide - 0.5f) * 60f, k = j / (float)Along, z = Mathf.Lerp(Front, Back, k * k);
                return x * a + u * (y + Height(a, z) * (0.5f + k)) + new Vector3(0f, 0f, z) + Brine.Bend(z) * Tunnel.EaseInOut(z / 24f);
            }
            for (int j = 0; j < Along; j++)
                for (int i = 0; i < Wide; i++)
                    water.Both(P(i, j), P(i, j + 1), P(i + 1, j + 1), P(i + 1, j));
            // Foam lies on it in long thin streaks, thickest in the middle, drawn out to nothing.
            for (int n = 0; n < 34; n++)
            {
                float a = (Forms.Hash(n, 2) - 0.5f) * 46f, z = 1f + Mathf.Repeat(60f * Forms.Hash(n, 4) - age * 9f, 60f), long1 = 2f + 3f * Forms.Hash(n, 6), wide = (0.12f + 0.2f * Forms.Hash(n, 7)) * Mathf.Clamp01((60f - z) / 12f);
                Vector3 On(float x1, float z1) => x * x1 + u * (y + Height(x1, z1) * (0.5f + Mathf.Sqrt((z1 - Front) / (Back - Front))) + (y > 0f ? -0.1f : 0.1f)) + new Vector3(0f, 0f, z1) + Brine.Bend(z1) * Tunnel.EaseInOut(z1 / 24f);
                foam.Both(On(a - long1, z), On(a, z + wide), On(a + long1, z + 0.4f), On(a, z - wide));
            }
            for (int i = 0; i < Wide; i++)
            {
                Vector3 a = P(i, 0), b = P(i + 1, 0), n = Vector3.back * 0.06f;
                float h = 0.3f + 0.25f * Mathf.Sin(i * 1.9f + age * 3f), h2 = 0.3f + 0.25f * Mathf.Sin((i + 1) * 1.9f + age * 3f);
                foam.Both(a + n, b + n, b + n - u * h2, a + n - u * h);
                veil.Quad(a, b, b - u * 26f, a - u * 26f);
            }
            water.Done(); foam.Done(); veil.Done();
        }

        public override bool Threatens(float angle, float within) => Under(new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)), 0.12f, 0f) || Under(new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)), 0.12f, within);
        public override float LaneAt(float angle) => Threatens(angle, 0.7f) ? Mathf.PI * 0.5f + (Tunnel.Delta(Mathf.PI * 0.5f, angle) > 0f ? 0.6f : -0.6f) : float.NaN;
        public override bool ShotHits(float angle, float prevZ, float z, Vector3 a, Vector3 b, int damage, Game game)
        {
            // Fire from under it or through it is lost.
            if (level < -1f || prevZ > 6f) return false;
            return Under((Vector2)b / Tunnel.RingRadius, -0.05f, 0f);
        }
        void OnDestroy() => Brine.Release(gameObject);
    }

    // ================================================================ 22

    /// <summary>
    /// SPINEBACK. A reef beast the size of a gunboat, round as a mine and plated like one: every scute carries a spine on its own root,
    /// laid flat along it until it is roused. Two yellow eyes in sockets of bone, a beak that cracks coral. It guards the spawn. It
    /// gulps, swells, rolls its pale belly up at you, and its spines stand out through the whole ring; then they go down again, a slice
    /// at a time.
    /// </summary>
    public sealed class Spineback : KitBoss
    {
        static readonly Color Hide = new Color(0.25f, 0.12f, 0.12f), Bone = new Color(0.36f, 0.3f, 0.23f), Belly = new Color(0.44f, 0.29f, 0.25f), Eye = new Color(1f, 0.6f, 0.05f), Venom = new Color(0.75f, 1f, 0.12f), Fin = new Color(0.56f, 0.24f, 0.12f), Heart0 = new Color(1f, 0.3f, 0.12f);
        const int Scutes = 78, Rings = 20, Sides = 24, Rays = 10;
        sealed class Scute { public Transform T, Spine; public float U, A, Size, Lag; public Spring Up; public bool Bare; }
        readonly List<Scute> scutes = new List<Scute>();
        readonly Transform[] eye = new Transform[2], brow = new Transform[2], lid = new Transform[2], gill = new Transform[6];
        Transform fish, upper, lower, heart, backlight, face;
        Weave back, pale, fins, rays;
        Spring swell, pitch, yaw, roll, jaw;
        Timed open;
        float wantSwell, wantPitch, wantYaw, wantRoll, wantJaw, erect, wantErect, flinch, blink, blinkIn = 2f, stroke = 1f, beat, gone;
        int hp;
        SpineRing ring;

        protected override float Grade => 0.45f;
        protected override float Uptime => 0.4f;
        protected override bool HullTurns => false;
        protected override float BodyDepth => 3f;

        // ---- its shape. Nose at -z, back up. u runs nose to tail, a round it: 0 to its left as you face it... to the right on the screen.

        static float Girth(float u) => u < 0.06f ? Mathf.Lerp(0.95f, 1.9f, u / 0.06f) : u < 0.72f ? Mathf.Lerp(1.9f, 4.1f, Mathf.Sin(Mathf.Clamp01((u - 0.06f) / 0.38f) * Mathf.PI * 0.5f)) * (u > 0.44f ? 1f - 0.42f * Mathf.Pow((u - 0.44f) / 0.28f, 2f) : 1f) : Mathf.Lerp(4.1f * 0.58f, 0.75f, Tunnel.EaseOut((u - 0.72f) / 0.28f));
        Vector3 At(float u, float a)
        {
            float s = swell.X, g = Girth(u), c = Mathf.Cos(a), e = Mathf.Sin(a), mid = Mathf.Sin(Mathf.PI * Mathf.Clamp01((u - 0.02f) / 0.86f));
            g *= 1f + (0.34f + 0.16f * Mathf.Max(0f, -e)) * s * mid + 0.02f * Mathf.Sin(beat * 1.7f) * mid;
            // A brow, a flat-sided face, a keel of belly.
            float w = g * (1f - 0.1f * Mathf.Max(0f, 0.3f - u) * 3f), h = g * (0.93f + (e < 0f ? 0.1f * mid : 0f));
            float z = Mathf.Lerp(-5f, 5.8f, u) * (1f - 0.13f * s), bend = u > 0.55f ? (u - 0.55f) * (u - 0.55f) * 9f : 0f;
            return new Vector3(c * w + bend * Mathf.Sin(beat * 2.2f) * stroke, e * h - 0.25f * mid, z);
        }
        Vector3 Out(float u, float a)
        {
            Vector3 p = At(u, a), n = Vector3.Cross(At(u + 0.02f, a) - p, At(u, a + 0.05f) - p).normalized;
            return Vector3.Dot(n, new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f)) < 0f ? -n : n;
        }

        protected override void Build()
        {
            Body.Radius = R * 0.84f;
            backlight = Around.Backlight(Hull, new Color(1f, 0.55f, 0.3f), 0.34f, R * 4.4f);
            fish = Smith.Node(Hull, "Beast");
            Material hide = Skins.Of(Surface.Hide, Hide, 3f, 0.08f), bone = Skins.Of(Surface.Rock, Bone, 3.6f, 0.07f), horn = Skins.Of(Surface.Rock, Bone * 0.6f, 2.6f, 0.06f), dark = Look.Lit(new Color(0.05f, 0.03f, 0.03f));
            back = new Weave(fish, "Back", hide);
            pale = new Weave(fish, "Belly", Skins.Of(Surface.Hide, Belly, 5.5f, 0.1f));
            fins = new Weave(fish, "Fin Skin", Skins.Of(Surface.Hide, Fin, 2f, 0.2f));
            rays = new Weave(fish, "Fin Rays", horn);
            var plate = new Mesh[4]; var spine = new Mesh[3]; var tips = new Mesh[3];
            for (int k = 0; k < 4; k++) plate[k] = Plate(k);
            for (int k = 0; k < 3; k++) { plate[3] = plate[3]; Spine(k, out spine[k], out tips[k]); }
            Material venom = Look.Glow(Venom, 1.1f);
            for (int i = 0; scutes.Count < Scutes && i < 400; i++)
            {
                // Rows of them, each set in the gaps of the row before.
                int row = i / 15; float u = 0.2f + row * 0.07f, a = (i % 15 + (row % 2) * 0.5f) * Tunnel.TwoPi / 15f - Mathf.PI * 0.5f, under = Mathf.Abs(Tunnel.Delta(a, -Mathf.PI * 0.5f));
                if (u > 0.9f) break;
                if (under < 0.95f || u < 0.27f && Mathf.Abs(Mathf.Cos(a)) > 0.8f || Mathf.Abs(Mathf.Sin(a)) < 0.17f && u > 0.33f && u < 0.45f) continue;
                int kind = i * 7 % 4;
                var s = new Scute { U = u, A = a, Size = Mathf.Lerp(0.62f, 1.06f, Mathf.Clamp01(Girth(u) / 4.1f)) * (0.92f + 0.16f * Forms.Hash(i, 2)), Lag = Forms.Hash(i, 3), T = Smith.Node(fish, "Scute") };
                MeshKit.Child(s.T, "Plate", plate[kind], i % 5 == 2 ? horn : bone, Vector3.zero, Vector3.zero);
                s.Spine = Smith.Node(s.T, "Spine Root", new Vector3(0f, 0f, 0.34f));
                MeshKit.Child(s.Spine, "Spine", spine[kind % 3], horn, Vector3.zero, Vector3.zero);
                MeshKit.Child(s.Spine, "Venom", tips[kind % 3], venom, Vector3.zero, Vector3.zero);
                scutes.Add(s);
            }
            Face(bone, horn, dark);
            heart = NewNode("Air Heart");
            // Seen through the skin of its belly: chambers, and the vessels between them.
            Sculpt cells = new Sculpt();
            // Wrapped round the belly it lies in.
            Vector3 Lie(float x, float y, float z) => new Vector3(x, y, z + 0.17f * (x * x + y * y));
            // Air sacs in pairs down the midline, like lit ribs under the skin.
            for (int i = 0; i < 6; i++) for (int e = -1; e <= 1; e += 2) { float y = (i - 2.5f) * 0.62f, long1 = 1.75f - 0.13f * (i - 2.5f) * (i - 2.5f); cells.Tube(new[] { Lie(e * 0.16f, y, 0f), Lie(e * 0.5f, y + 0.14f, -0.06f), Lie(e * long1 * 0.75f, y + 0.02f, -0.02f), Lie(e * long1, y - 0.3f, 0.02f) }, new[] { 0.06f, 0.17f, 0.12f, 0f }, 7); }
            for (int i = 0; i < 7; i++) cells.Lump(Lie(0f, (i - 3f) * 0.56f, 0.02f), new Vector3(0.1f, 0.2f, 0.12f), Quaternion.identity, 0.08f, 7, 5);
            Lamp(heart, cells.Done("air heart"), Vector3.zero);
            Core = new Part { Name = "Air Heart", T = heart, Hp = 100, Max = 100, Color = Heart0, Size = 2.4f };
            Guard(open = new Timed(3f), Core);
        }

        /// <summary>A shield of bone, six or seven sided, ridged up to the root of its spine. It lies in x and y, out along z.</summary>
        static Mesh Plate(int kind)
        {
            var s = new Sculpt();
            int n = 6 + kind % 2;
            Vector3[] Loop(float r, float z, float rough) { var p = new Vector3[n]; for (int i = 0; i < n; i++) { float a = i * Tunnel.TwoPi / n + kind * 0.3f, q = r * (1f + rough * (Forms.Hash(i, kind) - 0.5f)); p[i] = new Vector3(Mathf.Cos(a) * q * 0.96f, Mathf.Sin(a) * q * 1.16f, z); } return p; }
            Forms.Loft(s, new[] { Loop(1f, -0.25f, 0.2f), Loop(1.04f, 0.02f, 0.2f), Loop(0.86f, 0.17f, 0.2f), Loop(0.5f, 0.25f, 0.25f), Loop(0.4f, 0.42f, 0.1f), Loop(0.26f, 0.48f, 0f) });
            for (int i = 0; i < n; i++) { float a = i * Tunnel.TwoPi / n + kind * 0.3f; s.Tube(new[] { new Vector3(Mathf.Cos(a) * 0.88f, Mathf.Sin(a) * 1.02f, 0.12f), new Vector3(Mathf.Cos(a) * 0.6f, Mathf.Sin(a) * 0.68f, 0.25f), new Vector3(Mathf.Cos(a) * 0.3f, Mathf.Sin(a) * 0.34f, 0.42f) }, new[] { 0.03f, 0.07f, 0.09f }, 5); }
            for (int i = 0; i < 5; i++) { float a = i * 1.26f + kind; s.Lump(new Vector3(Mathf.Cos(a) * 0.72f, Mathf.Sin(a) * 0.82f, 0.21f), Vector3.one * (0.07f + 0.05f * Forms.Hash(i, kind + 9)), Quaternion.identity, 0.1f, 6, 4); }
            return s.Done("scute " + kind);
        }

        /// <summary>A grooved spine with a knuckle at its root, a slight curve to it, and barbs near the point.</summary>
        static void Spine(int kind, out Mesh shaft, out Mesh tip)
        {
            Sculpt s = new Sculpt(), t = new Sculpt();
            float len = 2.5f + 0.35f * kind;
            Vector3 On(float k) => new Vector3(0f, 0.24f * k * k, len * k);
            s.Lump(Vector3.zero, new Vector3(0.24f, 0.24f, 0.2f), Quaternion.identity, 0.08f, 8, 5);
            s.Tube(new[] { On(0f), On(0.1f), On(0.3f), On(0.55f), On(0.8f), On(1f) }, new[] { 0.15f, 0.2f, 0.165f, 0.115f, 0.07f, 0f }, 7);
            for (int i = 0; i < 3; i++) s.Tube(new[] { On(0.34f + 0.12f * i), On(0.34f + 0.12f * i) + new Vector3(i % 2 == 0 ? 0.22f : -0.22f, 0.05f, -0.16f) }, new[] { 0.06f, 0f }, 4);
            t.Tube(new[] { On(0.74f), On(0.86f), On(1.03f) }, new[] { 0.092f, 0.074f, 0f }, 6);
            shaft = s.Done("spine " + kind); tip = t.Done("venom " + kind);
        }

        void Face(Material bone, Material horn, Material dark)
        {
            face = Smith.Node(fish, "Face");
            for (int e = 0; e < 2; e++)
            {
                float side = e == 0 ? -1f : 1f;
                Transform socket = Smith.Node(face, "Socket", new Vector3(side * 2.0f, 1.12f, -4.2f));
                socket.localRotation = Quaternion.Euler(-14f, side * -40f, 0f);
                socket.localScale = Vector3.one * 0.88f;
                // Bone round the eye, built up in knuckles, deep enough to shade it.
                var s = new Sculpt();
                for (int i = 0; i < 11; i++) { float a = i * Tunnel.TwoPi / 11f, up = Mathf.Sin(a) > 0.2f ? 1.25f : 1f; s.Lump(new Vector3(Mathf.Cos(a) * 1.08f, Mathf.Sin(a) * 1.02f, -0.12f), new Vector3(0.38f * up, 0.34f * up, 0.5f), Forge.Turn(a * Mathf.Rad2Deg), 0.14f, 7, 5); }
                Forms.Put(socket, "Orbit", s, bone);
                Forms.Put(socket, "Hollow", new Sculpt().Lump(new Vector3(0f, 0f, 0.25f), new Vector3(1f, 0.96f, 0.4f), Quaternion.identity, 0f, 12, 5), dark);
                eye[e] = Smith.Node(socket, "Eye", new Vector3(0f, 0f, 0.12f));
                Forms.Put(eye[e], "Ball", new Sculpt().Lump(Vector3.zero, Vector3.one * 0.86f, Quaternion.Euler(90f, 0f, 0f), 0f, 16, 10), Look.Lit(new Color(0.5f, 0.36f, 0.08f), 0.3f));
                var iris = new Sculpt(); var pupil = new Sculpt();
                for (int i = 0; i < 20; i++) { float a = i * Tunnel.TwoPi / 20f; iris.Beam(new Vector3(Mathf.Cos(a) * 0.16f, Mathf.Sin(a) * 0.2f, -0.845f), new Vector3(Mathf.Cos(a) * 0.5f, Mathf.Sin(a) * 0.5f, -0.7f), 0.12f); }
                pupil.Lump(new Vector3(0f, 0f, -0.8f), new Vector3(0.13f, 0.42f, 0.1f), Quaternion.identity, 0f, 10, 6);
                Forms.Put(eye[e], "Iris", iris, Look.Glow(Eye, 1.15f)); Forms.Put(eye[e], "Pupil", pupil, dark);
                // Lids: two shells on one hinge line through the eye.
                lid[e] = Smith.Node(socket, "Lid", new Vector3(0f, 0f, 0.12f));
                var l = new Sculpt();
                for (int i = 0; i < 6; i++) for (int k = 0; k < 4; k++)
                {
                    Vector3 L(float q, float v) { float x = (q - 0.5f) * 2.9f, y = v * 1.45f; return new Vector3(Mathf.Sin(x) * Mathf.Cos(y), Mathf.Sin(y), -Mathf.Cos(x) * Mathf.Cos(y)) * 0.93f; }
                    l.Sheet(L(i / 6f, k / 4f), L((i + 1) / 6f, k / 4f), L((i + 1) / 6f, (k + 1) / 4f), L(i / 6f, (k + 1) / 4f));
                }
                Forms.Put(lid[e], "Shell", l, Skins.Of(Surface.Hide, Hide * 0.8f, 1.2f, 0.06f));
                brow[e] = Smith.Node(socket, "Brow", new Vector3(0f, 0.85f, 0f));
                Forms.Put(brow[e], "Ridge", new Sculpt().Tube(new[] { new Vector3(-side * 1.35f, -0.25f, -0.5f), new Vector3(-side * 0.6f, 0.12f, -0.75f), new Vector3(side * 0.3f, 0.34f, -0.6f), new Vector3(side * 1.4f, 0.75f, 0.1f), new Vector3(side * 2.1f, 1.35f, 0.7f) }, new[] { 0.22f, 0.36f, 0.4f, 0.27f, 0f }, 7).Thorn(new Vector3(side * 0.3f, 0.5f, -0.5f), new Vector3(side * 0.3f, 1f, 0f), new Vector3(0f, 0f, 0.5f), 0.2f).Thorn(new Vector3(-side * 0.4f, 0.35f, -0.6f), new Vector3(0f, 0.8f, 0f), new Vector3(0f, 0f, 0.4f), 0.16f), bone);
            }
            // The beak: two plates of fused teeth on one hinge, worn at the edge, and the lips behind them.
            for (int j = 0; j < 2; j++)
            {
                float up = j == 0 ? 1f : -1f;
                Transform hinge = Smith.Node(face, j == 0 ? "Upper Jaw" : "Lower Jaw", new Vector3(0f, -0.5f, -3.6f));
                if (j == 0) upper = hinge; else lower = hinge;
                Sculpt teeth = new Sculpt(), lip = new Sculpt();
                // Fangs, long and short, raked back and crossing the row above; the mouth is drawn down at the corners.
                for (int i = 0; i < 17; i++)
                {
                    float a = ((i + (j == 0 ? 0f : 0.5f)) / 16f - 0.5f) * 2.5f, x = Mathf.Sin(a), front = Mathf.Cos(a), long1 = (i % 2 == 0 ? 1.15f : 0.62f) * (0.75f + 0.5f * Forms.Hash(i, j + 3)) * (0.6f + 0.4f * front);
                    var root = new Vector3(x * 1.62f, up * (0.5f + 0.18f * front) - 0.75f * x * x, -0.45f - front * 1.75f);
                    teeth.Thorn(root, new Vector3(-x * 0.12f, -up * long1, -0.3f * front), new Vector3(x * 0.1f, 0f, 0.42f), i % 2 == 0 ? 0.17f : 0.12f);
                    if (i % 2 == 0) lip.Lump(root + new Vector3(0f, up * 0.04f, 0f), new Vector3(0.24f, 0.2f, 0.24f), Quaternion.identity, 0.1f, 7, 5);
                }
                for (int i = 0; i < 8; i++) { float a = ((i + 0.5f) / 8f - 0.5f) * 2.7f; lip.Lump(new Vector3(Mathf.Sin(a) * 1.75f, up * (0.62f + 0.2f * Mathf.Cos(a)) - 0.75f * Mathf.Sin(a) * Mathf.Sin(a), -0.35f - Mathf.Cos(a) * 1.6f), new Vector3(0.42f, 0.3f, 0.4f), Quaternion.Euler(0f, -a * Mathf.Rad2Deg, 0f), 0.1f, 8, 5); }
                lip.Tube(new[] { new Vector3(-2f, up * 0.3f - 1.25f, 0.2f), new Vector3(-1.25f, up * 0.75f - 0.5f, -0.75f), new Vector3(0f, up * 0.95f, -1.4f), new Vector3(1.25f, up * 0.75f - 0.5f, -0.75f), new Vector3(2f, up * 0.3f - 1.25f, 0.2f) }, new[] { 0.3f, 0.5f, 0.6f, 0.5f, 0.3f }, 8);
                Forms.Put(hinge, "Beak", teeth, Skins.Of(Surface.Ice, new Color(0.5f, 0.42f, 0.27f), 2f, 0.1f)); Forms.Put(hinge, "Lip", lip, Skins.Of(Surface.Hide, Hide * 0.6f, 1.4f, 0.07f));
            }
            Forms.Put(face, "Throat", new Sculpt().Lump(new Vector3(0f, -0.5f, -3.9f), new Vector3(1.35f, 0.75f, 0.7f), Quaternion.identity, 0f, 12, 6), Look.Lit(new Color(0.16f, 0.02f, 0.03f), 0.2f));
            for (int i = 0; i < 6; i++)
            {
                // Three gill plates a side, each hinged along its front edge and lying over the next.
                float side = i % 2 == 0 ? -1f : 1f; int k = i / 2;
                gill[i] = Smith.Node(fish, "Gill Plate");
                var g = new Sculpt(); var h = new List<Vector3[]>();
                for (int r = 0; r <= 4; r++) { float y = (r / 4f - 0.5f) * (3f - 0.5f * k), w = 1.05f * Mathf.Sqrt(Mathf.Max(0.08f, 1f - Mathf.Pow(Mathf.Abs(r / 2f - 1f), 2.4f))); h.Add(new[] { new Vector3(0f, y, 0f), new Vector3(side * 0.2f, y, w * 0.5f), new Vector3(side * 0.08f, y, w), new Vector3(-side * 0.12f, y, w * 0.5f) }); }
                Forms.Loft(g, h);
                Forms.Put(gill[i], "Plate", g, k == 1 ? horn : bone);
            }
        }

        // ---------------------------------------------------------------- the fight

        protected override IEnumerator Round()
        {
            // One turn on the reef: it noses round to look at you and flings loose spines.
            wantYaw = Random.value < 0.5f ? 34f : -34f; wantErect = 0.45f; wantJaw = 0.3f;
            yield return Wait(0.7f);
            wantJaw = 1f;
            yield return AimedBurst(() => upper.position, Halved ? 6 : 4, 0.17f, 15f);
            wantYaw = 0f; wantJaw = 0.1f;
            yield return Wait(0.5f);
            // It gulps first: in, small and tight. Then out.
            wantSwell = -0.35f; wantErect = 0f; wantPitch = -16f; wantJaw = 1f;
            AudioHub.I.Play(Sfx.WallPass, 0.7f, 0.35f);
            yield return Wait(0.6f);
            wantJaw = 0f; wantSwell = 1f; wantErect = 1f; wantPitch = 74f;
            float dir = Random.value < 0.5f ? 1f : -1f;
            ring = SpineRing.Create(G.HazardRoot, Z, G.Player.Angle, dir, Halved ? 6 : 4, Halved ? 0.92f : 1.15f, Halved);
            G.AddHazard(ring);
            yield return Wait(1.05f);
            open.Show(ring.Length - 0.6f);
            yield return Until(ring);
            // The breath goes out of it all at once.
            wantSwell = 0f; wantErect = 0.15f; wantPitch = 0f; stroke = 2.4f;
            AudioHub.I.Play(Sfx.Boom, 0.6f, 0.45f);
            for (int i = 0; i < 6; i++) Effects.I.Sparkle(upper.position + Random.insideUnitSphere, Brine.Foam, 5, 1.6f);
            yield return Wait(0.8f);
            stroke = 1f;
            for (int i = 0; i < (Halved ? 2 : 1); i++)
            {
                wantRoll = 24f * dir; wantErect = 0.8f; wantJaw = 0.7f; stroke = 3f;
                yield return Charge(G.Player.Angle, 0.95f, 1.15f, 0.95f);
                wantRoll = 0f; wantErect = 0.15f; wantJaw = 0.1f; stroke = 1f;
            }
            yield return Wait(0.2f);
        }

        protected override void OnLit(Part p, bool lit) => AudioHub.I.Play(lit ? Sfx.PowerUp : Sfx.Hit, 0.4f, 0.6f);

        protected override void OnHalved()
        {
            // One flank loses its armour: the plates go, and what is under them shows.
            int lost = 0;
            foreach (Scute s in scutes)
            {
                if (Mathf.Cos(s.A) < 0.2f || Forms.Hash(lost * 3 + (int)(s.U * 40f), 7) < 0.35f || s.U > 0.7f) { lost++; continue; }
                Breakup.I.Wreck(s.T, s.T.position, new Vector3(4f, 1f, -4f), 1.6f, 1.6f, 0f, 3, 0f);
                s.T.gameObject.SetActive(false); s.Bare = true; lost++;
            }
            flinch = 1f; yaw.V += 260f; roll.V -= 200f;
            Vfx.I.Fireball(CentrePos + new Vector3(4f, 1f, -3f), 1.6f, Heart0);
            Effects.I.Sparkle(CentrePos + new Vector3(4f, 1f, -3f), Venom, 18, 1.8f);
            AudioHub.I.Play(Sfx.BigBoom, 0.8f, 0.8f);
            Juice.I.Shake(0.6f);
        }

        protected override void Pose(float dt)
        {
            if (Core.Hp < hp) flinch = 1f;
            hp = Core.Hp;
            flinch = Mathf.MoveTowards(flinch, 0f, dt * 5f);
            beat += dt * (1f + 0.6f * (stroke - 1f));
            float t = beat;
            Around.Fade(backlight, CurrentZ - Z);
            bool calm = State == St.Intro;
            if (calm) { wantErect = 0.7f; wantJaw = 0.6f; }
            swell.Tick(wantSwell - 0.06f * flinch, 34f, 6.2f, dt);
            pitch.Tick(wantPitch + 5f * Mathf.Sin(t * 0.8f), 22f, 6.5f, dt);
            yaw.Tick(wantYaw + 13f * Mathf.Sin(t * 0.57f) * (wantPitch > 40f ? 0.3f : 1f), 16f, 5f, dt);
            roll.Tick(wantRoll + 6f * Mathf.Sin(t * 0.43f) - yaw.V * 0.06f, 18f, 5f, dt);
            jaw.Tick(wantJaw + 0.1f * Mathf.Sin(t * 2.4f), 70f, 9f, dt);
            erect = Mathf.MoveTowards(erect, wantErect, dt * 2.4f);
            fish.localPosition = new Vector3(0.35f * Mathf.Sin(t * 0.7f), 0.3f * Mathf.Sin(t * 1.1f), 0f) + Random.insideUnitSphere * (0.05f * flinch);
            fish.localRotation = Quaternion.Euler(pitch.X, yaw.X, roll.X);
            fish.localScale = Vector3.one * 1.12f;
            Skin();
            foreach (Scute s in scutes)
            {
                if (s.Bare) continue;
                Vector3 p = At(s.U, s.A), n = Out(s.U, s.A), aft = (At(s.U + 0.04f, s.A) - p).normalized;
                s.T.localPosition = p - n * 0.06f;
                s.T.localRotation = Quaternion.LookRotation(n, -aft);
                s.T.localScale = Vector3.one * (s.Size * (1f + 0.16f * Mathf.Max(0f, swell.X)));
                // Up they come in a wave from the head back; laid down they point at the tail.
                float up = s.Up.Tick(Mathf.Clamp01(erect * 1.5f - 0.5f * s.U - 0.2f * s.Lag + 0.12f * flinch * Mathf.Sin(t * 60f + s.Lag * 9f)), 90f, 11f, dt);
                s.Spine.localRotation = Quaternion.Euler(Mathf.LerpUnclamped(74f, 4f, up) + 2f * Mathf.Sin(t * 1.9f + s.Lag * 7f), 0f, 0f);
            }
            // Face: it watches you, whichever way the rest of it is turned.
            face.localScale = Vector3.one * (1f - 0.04f * swell.X);
            face.localPosition = new Vector3(0f, 0f, 0.6f * Mathf.Max(0f, swell.X));
            blinkIn -= dt;
            if (blinkIn < 0f) { blinkIn = 2.2f + 2f * Random.value; blink = 1f; }
            blink = Mathf.MoveTowards(blink, 0f, dt * 5f);
            float shut = Mathf.Max(Mathf.Sin(Mathf.PI * Mathf.Clamp01(blink)), 0.8f * flinch, State == St.Dying ? gone : 0f);
            for (int e = 0; e < 2; e++)
            {
                Vector3 look = eye[e].parent.InverseTransformPoint(G.Player.Position) - eye[e].localPosition;
                look = Vector3.RotateTowards(Vector3.back, look.normalized, 0.62f, 0f);
                eye[e].localRotation = Quaternion.Slerp(eye[e].localRotation, Quaternion.FromToRotation(Vector3.back, look), 1f - Mathf.Exp(-9f * dt));
                lid[e].localRotation = Quaternion.Euler(Mathf.Lerp(16f, -46f, shut), 0f, (e == 0 ? -1f : 1f) * 17f);
                brow[e].localRotation = Forge.Turn((e == 0 ? 1f : -1f) * (-6f - 13f * jaw.X + 4f * Mathf.Sin(t * 0.9f)));
            }
            upper.localRotation = Quaternion.Euler(11f * jaw.X, 0f, 0f);
            lower.localRotation = Quaternion.Euler(-27f * jaw.X, 0f, 0f);
            for (int i = 0; i < 6; i++)
            {
                float side = i % 2 == 0 ? -1f : 1f, u = 0.235f + 0.045f * (i / 2), a = side > 0f ? -0.12f : Mathf.PI + 0.12f, flap = 9f + 11f * Mathf.Max(0f, Mathf.Sin(t * 2.6f - (i / 2) * 0.55f)) + 22f * Mathf.Max(0f, -swell.V * 0.2f);
                Vector3 p = At(u, a), n = Out(u, a), aft = (At(u + 0.05f, a) - p).normalized;
                gill[i].localPosition = p + n * 0.1f;
                gill[i].localRotation = Quaternion.LookRotation(aft, Vector3.up) * Quaternion.Euler(0f, side * flap, 0f);
            }
            Vector3 belly = At(0.42f, -Mathf.PI * 0.5f), under = Out(0.42f, -Mathf.PI * 0.5f);
            heart.position = fish.TransformPoint(belly + under * 0.12f);
            heart.rotation = fish.rotation * Quaternion.LookRotation(-under, Vector3.back);
            float thump = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(FightTime * 7f)), 6f);
            heart.localScale = Vector3.one * (0.72f + 0.3f * Mathf.Max(0f, swell.X) + 0.06f * thump);
            Paddle(t);
            if (State != St.Dying) CoreOpen = open.Open(Core);
        }

        void Skin()
        {
            back.Clear(); pale.Clear();
            for (int j = 0; j < Rings; j++)
                for (int i = 0; i < Sides; i++)
                {
                    float u = j / (float)Rings, v = (j + 1f) / Rings, a = i * Tunnel.TwoPi / Sides, b = (i + 1f) * Tunnel.TwoPi / Sides;
                    bool under = Mathf.Abs(Tunnel.Delta((a + b) * 0.5f, -Mathf.PI * 0.5f)) < 0.92f && j > 1 && j < Rings - 3;
                    (under ? pale : back).From((At(u, 0f) + At(v, Mathf.PI)) * 0.5f, At(u, b), At(v, b), At(v, a), At(u, a));
                }
            back.Done(); pale.Done();
        }

        /// <summary>Fins: rays on their own joints with skin slung between them, each ray a little behind the one before.</summary>
        void Paddle(float t)
        {
            fins.Clear(); rays.Clear();
            var line = new Vector3[5]; var last = new Vector3[5]; var r = new float[5];
            void Fan(Vector3 root, Vector3 along, Vector3 first, Vector3 end, float len, float wave, float rate, float phase, Vector3 beatWay, int n)
            {
                for (int i = 0; i < n; i++)
                {
                    float k = i / (n - 1f);
                    Vector3 at = root + along * (k - 0.5f), d = Vector3.Slerp(first, end, k).normalized;
                    float l = len * (0.72f + 0.28f * Mathf.Sin(Mathf.PI * (0.2f + 0.75f * k)));
                    for (int j = 0; j < 5; j++) { float q = j / 4f; line[j] = at + d * (l * q) + beatWay * (wave * q * q * Mathf.Sin(t * rate + phase - k * 1.5f - q * 1.2f)); r[j] = Mathf.Lerp(0.13f, 0.02f, q); }
                    Sinew.Limb(rays, line, r, 5);
                    if (i > 0) for (int j = 0; j < 4; j++)
                    {
                        // The edge is notched between the rays.
                        Vector3 mid0 = (last[j] + line[j]) * 0.5f, mid1 = (last[j + 1] + line[j + 1]) * 0.5f - d * (j == 3 ? l * 0.1f : 0f);
                        fins.Both(last[j], last[j + 1], mid1, mid0); fins.Both(mid0, mid1, line[j + 1], line[j]);
                    }
                    line.CopyTo(last, 0);
                }
            }
            for (int e = -1; e <= 1; e += 2)
            {
                float a = e > 0 ? -0.1f : Mathf.PI + 0.1f;
                Vector3 root = At(0.4f, a);
                Fan(root, new Vector3(0f, -1.6f, 0.5f), new Vector3(e, 0.75f, 0.25f), new Vector3(e * 0.8f, -0.9f, 0.7f), 3.9f, 1.25f, 3.6f, e * 0.6f, new Vector3(0f, 0.25f, -1f), Rays);
            }
            Vector3 top = At(0.74f, Mathf.PI * 0.5f), low = At(0.76f, -Mathf.PI * 0.5f), end1 = (At(1f, 0f) + At(1f, Mathf.PI)) * 0.5f;
            Fan(top, new Vector3(0f, 0f, 1.8f), new Vector3(0f, 1f, 0.1f), new Vector3(0f, 0.6f, 1f), 2.9f, 0.5f, 3f, 1f, Vector3.right, 8);
            Fan(low, new Vector3(0f, 0f, 1.5f), new Vector3(0f, -1f, 0.1f), new Vector3(0f, -0.5f, 1f), 2.3f, 0.5f, 3f, 2f, Vector3.right, 7);
            Fan(end1, new Vector3(0f, -1.1f, 0f), new Vector3(0f, 1f, 0.8f), new Vector3(0f, -1f, 0.8f), 4.2f, 0.9f * stroke, 2.2f, -1.2f, Vector3.right, 11);
            fins.Done(); rays.Done();
        }

        protected override IEnumerator Die()
        {
            // It swells once more, past what it can hold, and the air goes out through the side of it.
            wantSwell = 1.5f; wantErect = 1f; wantPitch = 40f; wantJaw = 1f;
            for (float s = 0f; s < 1.15f; s += Time.deltaTime) { flinch = Mathf.Max(flinch, s); Juice.I.Shake(0.05f + 0.12f * s); yield return null; }
            Vector3 hole = CentrePos + new Vector3(3f, -1.5f, -3f);
            Vfx.I.Fireball(hole, 2.6f, Heart0);
            Effects.I.Burst(hole, Brine.Foam, 4f, 30, false);
            AudioHub.I.Play(Sfx.BigBoom, 1f, 0.6f);
            Juice.I.Shake(0.8f); Juice.I.HitStop(0.08f);
            wantSwell = -0.45f; wantErect = 0f; stroke = 0.2f;
            // Backward through the reef, turning over, shedding spines and breaking what it hits.
            Vector3 at = fish.localPosition;
            float next = 0f; int shed = 0;
            for (float s = 0f; s < 2.7f; s += Time.deltaTime)
            {
                float k = s / 2.7f;
                gone = Mathf.Clamp01(s * 1.2f);
                Vector3 way = new Vector3(-3.6f * Mathf.Sin(k * 7f) * (1f - 0.4f * k), 1.8f * Mathf.Sin(k * 9f), 40f * k * k + 6f * k);
                transform.position = CentrePos + way;
                wantPitch = 40f + 420f * k; wantRoll = 260f * k;
                Effects.I.Sparkle(fish.TransformPoint(new Vector3(3f, -2f, -1f)), Brine.Foam, 2, 1.8f);
                next -= Time.deltaTime;
                if (next <= 0f)
                {
                    next = 0.16f;
                    for (int i = 0; i < 5 && shed < scutes.Count; i++, shed++)
                    {
                        Scute c = scutes[(shed * 29) % scutes.Count];
                        if (c.Bare) continue;
                        Breakup.I.Wreck(c.T, c.T.position, new Vector3(0f, 0f, -9f), 1.7f, 1.7f, 0f, 3, 0f);
                        c.T.gameObject.SetActive(false); c.Bare = true;
                    }
                    if (shed % 3 == 0)
                    {
                        Effects.I.Debris(transform.position + new Vector3(way.x > 0f ? 5f : -5f, 0f, 2f), new Color(0.9f, 0.4f, 0.4f), 9, 2f);
                        AudioHub.I.Play(Sfx.Boom, 0.6f, 0.55f); Juice.I.Shake(0.35f);
                    }
                }
                yield return null;
            }
            Vfx.I.Fireball(transform.position, 4f, Heart0);
            Effects.I.Debris(transform.position, Bone * 1.6f, 26, 2.4f);
            AudioHub.I.Play(Sfx.BigBoom, 0.9f, 0.5f);
            Juice.I.Shake(0.7f);
            HideAll();
            transform.position = CentrePos;
        }
    }

    /// <summary>
    /// Spineback's spines at full stretch: two dozen of them from its hide out past the ring, all the way round, but for one slice where
    /// they are drawn in. That slice moves a step at a time; the next one draws in before the last goes out again. At the end they go in
    /// for good, slice after slice.
    /// </summary>
    public sealed class SpineRing : Standing
    {
        const int Count = 24;
        const float Step = Tunnel.TwoPi / Count, Clear = 0.56f, Turn = 1.02f, Overlap = 0.5f;
        readonly Transform[] spine = new Transform[Count], tip = new Transform[Count];
        readonly Spring[] len = new Spring[Count];
        float first, dir, every, from;
        int steps, heard = -1;
        bool back;

        public float Length => WarnTime + Hold;

        public static SpineRing Create(Transform parent, float fromZ, float you, float dir, int steps, float every, bool back)
        {
            var s = New<SpineRing>(parent, "Spine Ring", 1.3f, steps * every + 1.7f, true);
            s.first = you; s.dir = dir; s.steps = steps; s.every = every; s.from = fromZ; s.back = back;
            Material horn = Skins.Of(Surface.Rock, new Color(0.33f, 0.25f, 0.18f), 3f, 0.08f);
            for (int i = 0; i < Count; i++)
            {
                Transform t = s.spine[i] = Smith.Node(s.transform, "Long Spine");
                int kind = i % 3;
                Sculpt shaft = new Sculpt(), hot = new Sculpt();
                // Along x (out) and z (toward you); drawn to its full reach and scaled down to nothing in the body.
                Vector3 root = new Vector3(3.6f, 0f, -1.5f), end = new Vector3(9.9f, 0f, -fromZ - 1.4f), bow = new Vector3(0.9f, 0f, 1.6f);
                Vector3 On(float k) => Vector3.Lerp(root, end, k) + bow * (4f * k * (1f - k));
                shaft.Tube(new[] { On(0f), On(0.06f), On(0.12f), On(0.3f), On(0.5f), On(0.7f), On(0.85f), On(1f) }, new[] { 0.3f, 0.46f, 0.33f, 0.31f, 0.26f, 0.21f, 0.15f, 0.04f }, 8);
                for (int k = 0; k < 7; k++) { float q = 0.36f + 0.075f * k, e = k % 2 == 0 ? 1f : -1f; shaft.Tube(new[] { On(q), On(q - 0.02f) + new Vector3(0.1f, e * 0.42f, 0.55f) }, new[] { 0.12f, 0f }, 5); }
                for (int k = 0; k < 5; k++) shaft.Hoop(On(0.16f + 0.05f * k), Vector3.up, Vector3.Cross(Vector3.up, end - root).normalized, 0.33f, 0.05f, 9, 4);
                hot.Tube(new[] { On(0.88f), On(0.95f), On(1.03f) }, new[] { 0.15f, 0.12f, 0f }, 7);
                Forms.Put(t, "Shaft", shaft, horn);
                s.tip[i] = Forms.Put(t, "Venom", hot, Look.Glow(new Color(0.62f, 0.72f, 0.1f), 1f));
            }
            s.Draw(0f);
            return s;
        }

        float Slice(int n) { n = Mathf.Clamp(n, 0, steps); if (back && n > steps / 2) n = steps - n + 0; return first + dir * Turn * n; }

        /// <summary>Is it safe there at this moment of its life?</summary>
        bool Down(float angle, float at, float w)
        {
            float t = at - WarnTime, room = Clear - w;
            if (t < 0f) return Mathf.Abs(Tunnel.Delta(Slice(0), angle)) < room;
            float end = steps * every;
            if (t > end)
            {
                // Drawn in slice by slice, spreading from the last one.
                return Mathf.Abs(Tunnel.Delta(Slice(steps), angle)) < room + (t - end) * 2.6f;
            }
            int n = (int)(t / every);
            float into = t - n * every;
            if (Mathf.Abs(Tunnel.Delta(Slice(n), angle)) < room) return true;
            // While both are down so is all between them: there is never a sliver standing in the way across.
            float mid = Slice(n) + 0.5f * Tunnel.Delta(Slice(n), Slice(n + 1));
            return into > every - Overlap && Mathf.Abs(Tunnel.Delta(mid, angle)) < room + 0.5f * Mathf.Abs(Tunnel.Delta(Slice(n), Slice(n + 1)));
        }

        protected override bool Covers(Vector2 p, float hull, float at)
        {
            float d = p.magnitude;
            return d > 0.62f && !Down(Mathf.Atan2(p.y, p.x), at, hull / Mathf.Max(0.3f, d));
        }

        public override bool Threatens(float angle, float within) => Age > WarnTime - 0.55f && base.Threatens(angle, Mathf.Min(within, 0.45f));

        public override float LaneAt(float angle)
        {
            if (Age < WarnTime - 0.9f || Age > LiveTo - 1f) return float.NaN;
            float t = Mathf.Max(0f, Age - WarnTime); int n = (int)(t / every);
            return Tunnel.Wrap(t - n * every > every - Overlap + 0.05f ? Slice(n + 1) : Slice(n));
        }

        protected override void Draw(float dt)
        {
            for (int i = 0; i < Count; i++)
            {
                float a = (i + 0.5f) * Step + first;
                // Judged a moment ahead, so that a spine is seen coming out before it can kill.
                bool down = Down(a, Mathf.Max(Age, 0f) + 0.1f, 0f) || Age > LiveTo;
                float to = down ? 0.3f : Age < WarnTime - 0.42f ? 0.5f + 0.1f * Warned01 : 1f;
                if (Age < 0.12f) len[i].X = 0.05f;
                len[i].Tick(to, down ? 60f : 210f, down ? 13f : 19f, dt);
                float k = Mathf.Clamp(len[i].X, 0.02f, 1.04f) * (1f - Left01);
                spine[i].localPosition = new Vector3(0f, 0f, from);
                spine[i].localRotation = Forge.Turn(a * Mathf.Rad2Deg + 1.2f * Mathf.Sin(Age * 3f + i));
                spine[i].localScale = new Vector3(Mathf.Lerp(0.62f, 1f, k), 1f, k) * (k < 0.05f ? 0f : 1f);
            }
            int now = Age < WarnTime ? -1 : (int)((Age - WarnTime) / every);
            if (now == heard || now > steps) return;
            heard = now;
            AudioHub.I.Play(Sfx.Hit, 0.8f, 0.55f + 0.05f * now);
            Juice.I.Shake(0.14f);
        }

        protected override void OnStrike() { AudioHub.I.Play(Sfx.WallPass, 0.9f, 0.7f); Juice.I.Shake(0.3f); }
        protected override void OnDestroy() => Brine.Release(gameObject);
    }

    // ================================================================ 23

    /// <summary>
    /// THE MANTLE. A cephalopod that fills the well: a long sac that breathes, fins that never stop rippling, lidded eyes that follow
    /// you, eight arms with skin slung between them. Every arm is one long chain that moves from the root and is followed late by its tip.
    /// It takes the colour of the water until it wants to be seen. Then the arms come past you on every side, the web shuts, and there
    /// is one slit of light left.
    /// </summary>
    public sealed class Mantle : KitBoss
    {
        const int Arms = 8, Joints = 17, Rings = 16, Sides = 20;
        const float Water = 0.62f;
        static readonly Color Skin0 = new Color(0.42f, 0.17f, 0.15f), Hidden = new Color(0.07f, 0.16f, 0.12f), Under0 = new Color(0.66f, 0.55f, 0.46f), Blue = new Color(0.2f, 0.6f, 1f), Gill = new Color(1f, 0.42f, 0.16f);
        readonly Vector3[,] arm = new Vector3[Arms, Joints];
        readonly float[] thick = new float[Joints];
        readonly Vector3[] line = new Vector3[Joints];
        readonly List<Renderer> lids = new List<Renderer>();
        readonly Transform[] eye = new Transform[2], lidUp = new Transform[2], lidLow = new Transform[2], beak = new Transform[2];
        readonly float[] rise = new float[Arms];
        Weave sac, belly, fins, limbs, suckers, web, lights;
        Transform body, backlight, heart, siphon, mouth;
        Spring wrap, breath, lean, sway, turn;
        Clear open;
        Shroud shroud;
        Lash lash;
        float wantWrap, wantLean, seen, wantSeen = 1f, flinch, blink, blinkIn = 2f, clock, slit, spin = 1f, jet, death = -1f;
        int hp;
        bool set;

        sealed class Clear : Lock
        {
            public Shroud Of;
            bool On => Of != null && !Of.Dead && Of.Shut;
            public override bool Open(Part p) => On;
            public override float StandAt(Part p, KitBoss boss, ref bool roll) => On ? Of.Slit : float.NaN;
        }

        protected override float Grade => 0.5f;
        protected override float Uptime => 0.32f;
        protected override bool HullTurns => false;

        protected override void Build()
        {
            Body.Radius = R * 0.84f;
            backlight = Around.Backlight(Hull, new Color(0.3f, 0.8f, 0.45f), 0.4f, R * 4.6f);
            body = Smith.Node(Hull, "Body");
            sac = new Weave(body, "Sac", Skins.Of(Surface.Hide, Skin0, 3.2f, 0.1f));
            belly = new Weave(Hull, "Underside", Skins.Of(Surface.Hide, Under0, 2.6f, 0.12f));
            fins = new Weave(body, "Fins", Skins.Of(Surface.Hide, Skin0 * 0.9f, 2.4f, 0.14f));
            limbs = new Weave(Hull, "Arms", Skins.Of(Surface.Hide, Skin0, 2.2f, 0.1f));
            suckers = new Weave(Hull, "Suckers", Look.Lit(new Color(0.74f, 0.6f, 0.52f), 0.12f));
            web = new Weave(Hull, "Web", Skins.Of(Surface.Hide, Skin0 * 0.72f, 6f, 0.16f));
            lights = new Weave(Hull, "Light Organs", Look.Glow(Blue, 1.7f));
            Material dark = Look.Lit(new Color(0.03f, 0.03f, 0.035f)), lidSkin = Skins.Of(Surface.Hide, Skin0 * 0.85f, 1.3f, 0.08f);
            for (int e = 0; e < 2; e++)
            {
                float side = e == 0 ? -1f : 1f;
                Transform socket = Smith.Node(body, "Socket", new Vector3(side * 2.05f, 1.55f, -1.5f));
                socket.localRotation = Quaternion.Euler(-6f, side * -34f, side * -14f);
                Forms.Put(socket, "Orbit", new Sculpt().Hoop(new Vector3(0f, 0f, -0.05f), Vector3.right * 1.12f, Vector3.up, 0.98f, 0.33f, 18, 7).Lump(new Vector3(0f, 0f, 0.55f), new Vector3(1.35f, 1.2f, 0.9f), Quaternion.identity, 0.06f, 12, 7), lidSkin);
                lids.Add(socket.GetComponentInChildren<Renderer>());
                eye[e] = Smith.Node(socket, "Eye");
                Forms.Put(eye[e], "Ball", new Sculpt().Lump(Vector3.zero, new Vector3(0.92f, 0.86f, 0.86f), Quaternion.Euler(90f, 0f, 0f), 0f, 18, 11), Look.Lit(new Color(0.62f, 0.5f, 0.2f), 0.4f));
                // A cephalopod's pupil: a wide dark bar, turned down at both ends.
                Forms.Put(eye[e], "Pupil", new Sculpt().Tube(new[] { new Vector3(-0.56f, -0.2f, -0.68f), new Vector3(-0.34f, 0.02f, -0.79f), new Vector3(0f, 0.09f, -0.84f), new Vector3(0.34f, 0.02f, -0.79f), new Vector3(0.56f, -0.2f, -0.68f) }, new[] { 0.06f, 0.15f, 0.17f, 0.15f, 0.06f }, 8), dark);
                for (int l = 0; l < 2; l++)
                {
                    Transform lid = Smith.Node(socket, l == 0 ? "Upper Lid" : "Lower Lid");
                    if (l == 0) lidUp[e] = lid; else lidLow[e] = lid;
                    float up = l == 0 ? 1f : -1f; var s = new Sculpt();
                    for (int i = 0; i < 8; i++) for (int k = 0; k < 4; k++)
                    {
                        Vector3 L(float q, float v) { float x = (q - 0.5f) * 3f, y = v * 1.5f; return new Vector3(Mathf.Sin(x) * Mathf.Cos(y) * 1.03f, up * Mathf.Sin(y), -Mathf.Cos(x) * Mathf.Cos(y)) * 0.97f; }
                        s.Sheet(L(i / 8f, k / 4f), L((i + 1) / 8f, k / 4f), L((i + 1) / 8f, (k + 1) / 4f), L(i / 8f, (k + 1) / 4f));
                    }
                    lids.Add(Forms.Put(lid, "Skin", s, lidSkin).GetComponent<Renderer>());
                }
            }
            siphon = Smith.Node(body, "Siphon", new Vector3(1.5f, -0.4f, -0.6f));
            Forms.Put(siphon, "Funnel", new Sculpt().Tube(new[] { new Vector3(-0.4f, 0.2f, 0.9f), new Vector3(0f, 0f, 0.2f), new Vector3(0.35f, -0.1f, -0.6f), new Vector3(0.6f, -0.12f, -1.3f), new Vector3(0.66f, -0.12f, -1.45f) }, new[] { 0.75f, 0.66f, 0.5f, 0.52f, 0.36f }, 12), lidSkin);
            mouth = NewNode("Mouth");
            Forms.Put(mouth, "Lips", new Sculpt().Hoop(Vector3.zero, Vector3.right, Vector3.up, 0.72f, 0.26f, 18, 7).Hoop(new Vector3(0f, 0f, 0.2f), Vector3.right, Vector3.up, 1.02f, 0.3f, 20, 7), Skins.Of(Surface.Hide, Under0 * 0.7f, 1f, 0.08f));
            for (int k = 0; k < 2; k++)
            {
                float up = k == 0 ? 1f : -1f;
                beak[k] = Smith.Node(mouth, "Beak", new Vector3(0f, 0f, 0.35f));
                var s = new Sculpt();
                Vector3[] Cut(float z, float w, float h, float y) => new[] { new Vector3(-w, up * y, z), new Vector3(-w * 0.6f, up * (y + h), z), new Vector3(w * 0.6f, up * (y + h), z), new Vector3(w, up * y, z) };
                Forms.Loft(s, new[] { Cut(0f, 0.55f, 0.45f, 0f), Cut(-0.45f, 0.48f, 0.4f, 0.02f), Cut(-0.85f, 0.28f, 0.26f, k == 0 ? -0.02f : 0.04f), Cut(-1.1f, 0.05f, 0.06f, k == 0 ? -0.22f : 0.02f) });
                Forms.Put(beak[k], "Horn", s, dark);
            }
            // Gill lines, one down each valley between the arms: dark until the web is shut and it has nothing over them.
            heart = NewNode("Gills");
            var g = new Sculpt();
            for (int i = 0; i < Arms; i++) { float a = i * Tunnel.TwoPi / Arms; for (int k = -1; k <= 1; k++) { float b = a + k * 0.13f; g.Tube(new[] { Brine.At(b, 1.45f, 0f), Brine.At(b + 0.03f * k, 1.95f, -0.12f), Brine.At(b + 0.05f * k, 2.55f + (k == 0 ? 0.35f : 0f), 0.1f) }, new[] { 0.05f, 0.13f, 0f }, 6); } }
            Lamp(heart, g.Done("gill lines"), Vector3.zero);
            Core = new Part { Name = "Gills", T = heart, Hp = 100, Max = 100, Color = Gill, Size = 2.4f };
            Guard(open = new Clear(), Core);
            for (int j = 0; j < Joints; j++) thick[j] = 0.92f * Mathf.Pow(1f - j / (Joints - 1f), 0.8f) + (j == Joints - 1 ? 0f : 0.05f);
            wrap.X = 0f; seen = 1f;
        }

        // ---------------------------------------------------------------- the fight

        protected override IEnumerator Round()
        {
            // It goes: only the lights on it are left, and then the arms.
            wantSeen = 0.12f; wantLean = -8f; spin = -spin;
            AudioHub.I.Play(Sfx.WallPass, 0.5f, 0.3f);
            yield return Wait(0.8f);
            for (int i = 0; i < (Halved ? 3 : 2); i++)
            {
                lash = Lash.Create(G.HazardRoot, G.Player.Angle, Halved ? 4 : 3, (i % 2 == 0 ? spin : -spin) * (Halved ? 0.75f : 0.5f), Halved ? 1f : 1.15f, Halved ? 1.5f : 1.3f);
                G.AddHazard(lash);
                yield return Until(lash);
                yield return Wait(0.15f);
            }
            yield return RingVolley(Halved ? 24 : 18, 60f, 13f);
            // It draws all its arms in; and then it is all round you.
            wantSeen = 1f; wantLean = 14f; wantWrap = -0.35f;
            AudioHub.I.Play(Sfx.BigBoom, 0.6f, 0.28f);
            yield return Wait(0.75f);
            wantLean = -52f; wantWrap = 1f; jet = 1f;
            shroud = Shroud.Create(G.HazardRoot, G.Player.Angle + spin * 0.45f, spin, Halved ? 1.75f : 1.45f, Halved ? 0.82f : 0.62f, Halved ? 8f : 7f, Halved ? 0.42f : 0.47f);
            G.AddHazard(shroud);
            open.Of = shroud;
            yield return Wait(2.6f);
            // Light out of the gills, down the slit: never quite where you are.
            while (shroud != null && !shroud.Dead && shroud.Left > 1.2f)
            {
                G.Shots.FireEnemy(CentrePos + Vector3.back * 2f, shroud.Slit + Random.Range(-0.3f, 0.3f), 11.5f, 1.1f);
                yield return Wait(Halved ? 0.7f : 1f);
            }
            yield return Until(shroud);
            wantWrap = 0f; wantLean = 0f; jet = 1f;
            yield return Wait(0.9f);
        }

        protected override void OnLit(Part p, bool lit) => AudioHub.I.Play(lit ? Sfx.PowerUp : Sfx.Hit, 0.4f, 0.5f);

        protected override void OnHalved()
        {
            // It blanches from end to end, and loses the ends of two arms.
            flinch = 1f; seen = 0f; sway.V += 200f; breath.V += 6f;
            for (int k = 2; k < Arms; k += 4)
            {
                Vector3 at = Hull.TransformPoint(arm[k, 11]);
                Effects.I.Sparkle(at, Blue, 14, 1.7f); Effects.I.Debris(at, Skin0 * 1.6f, 9, 1.5f);
                rise[k] = -1f;
            }
            AudioHub.I.Play(Sfx.BigBoom, 0.8f, 1.1f);
            Juice.I.Shake(0.5f);
        }

        protected override void Pose(float dt)
        {
            if (Core.Hp < hp) flinch = 1f;
            hp = Core.Hp;
            flinch = Mathf.MoveTowards(flinch, 0f, dt * 4f);
            jet = Mathf.MoveTowards(jet, 0f, dt * 0.9f);
            clock += dt * (death >= 0f ? Mathf.Lerp(1f, 0.25f, death) : 1f);
            float t = clock;
            Around.Fade(backlight, CurrentZ - Z);
            bool over = shroud == null || shroud.Dead;
            if (over && wantWrap > 0.5f) wantWrap = 0f;
            // Shut exactly when it starts to kill, and away as it lets go.
            if (!over) { wrap.X = shroud.Closed; wrap.V = 0f; } else wrap.Tick(wantWrap, 30f, 8f, dt);
            breath.Tick(0.5f + 0.5f * Mathf.Sin(t * 1.5f) - 1.4f * jet, 40f, 5f, dt);
            lean.Tick(wantLean + 4f * Mathf.Sin(t * 0.7f), 18f, 6f, dt);
            sway.Tick(9f * Mathf.Sin(t * 0.5f), 14f, 4f, dt);
            turn.Tick(5f * Mathf.Sin(t * 0.63f + 1f), 14f, 4f, dt);
            float w = Mathf.Clamp01(wrap.X);
            body.localScale = Vector3.one * 1.12f;
            body.localPosition = new Vector3(0.5f * Mathf.Sin(t * 0.6f), 0.35f * Mathf.Sin(t * 0.9f) + 0.1f, 0.9f + 1.5f * w) + Random.insideUnitSphere * (0.06f * flinch);
            body.localRotation = Quaternion.Euler(lean.X * -0.55f, turn.X, sway.X);
            slit = over ? Tunnel.Wrap(slit + Tunnel.Delta(slit, Mathf.PI * 0.5f + 0.12f * Mathf.Sin(t * 0.4f)) * (1f - Mathf.Exp(-dt * 1.8f))) : Tunnel.Wrap(slit + Tunnel.Delta(slit, shroud.Slit) * (1f - Mathf.Exp(-dt * (shroud.Shut ? 40f : 9f))));
            Sac(t, w);
            Reach(t, dt, w);
            Eyes(t, dt);
            Hide(dt);
            mouth.localPosition = new Vector3(0f, -0.3f - 1.9f * (1f - w), -1.6f); mouth.localScale = Vector3.one * (0.78f + 0.12f * w);
            float bite = 14f + 14f * Mathf.Max(0f, Mathf.Sin(t * 2.3f)) * (0.5f + w);
            beak[0].localRotation = Quaternion.Euler(bite, 0f, 0f); beak[1].localRotation = Quaternion.Euler(-bite, 0f, 0f);
            heart.localPosition = new Vector3(0f, -0.3f, -1.95f);
            heart.localRotation = Forge.Turn((slit) * Mathf.Rad2Deg);
            heart.localScale = Vector3.one * (1f + 0.3f * w + 0.05f * Mathf.Sin(t * 6f) * w);
            if (State != St.Dying) CoreOpen = open.Open(Core);
        }

        /// <summary>The sac stands up and back from the head, breathing; fins ripple down both sides of it.</summary>
        void Sac(float t, float w)
        {
            Vector3 On(float u, float a, out Vector3 mid)
            {
                float b = breath.X, r = u < 0.2f ? Mathf.Lerp(1.7f, 2.35f, u / 0.2f) : u < 0.32f ? Mathf.Lerp(2.35f, 2.1f, (u - 0.2f) / 0.12f) : Mathf.Lerp(2.1f, 3.15f, Mathf.Sin(Mathf.Clamp01((u - 0.32f) / 0.34f) * 1.571f)) * Mathf.Sqrt(Mathf.Max(0f, 1f - Mathf.Pow(Mathf.Clamp01((u - 0.6f) / 0.4f), 2.3f)));
                r *= 1f + 0.07f * b * Mathf.Clamp01((u - 0.3f) * 4f) + 0.05f * Mathf.Sin(t * 1.5f - u * 5f) * u + 0.035f * Mathf.Sin(a * 5f + u * 17f);
                float s = u * 9.6f;
                mid = new Vector3(0.5f * u * u * Mathf.Sin(t * 0.8f - u * 2f) * 2f, -0.5f + s * 0.9f - 0.3f * u * u, 0.25f + 1.4f * u + 2.6f * u * u + 0.3f * Mathf.Sin(t * 0.7f - u * 2f) * u);
                return mid + new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r * -0.25f, Mathf.Sin(a) * r * 0.86f);
            }
            sac.Clear(); fins.Clear();
            for (int j = 0; j < Rings; j++)
                for (int i = 0; i < Sides; i++)
                {
                    float u = j / (float)Rings, v = (j + 1f) / Rings, a = i * Tunnel.TwoPi / Sides, b = (i + 1f) * Tunnel.TwoPi / Sides;
                    Vector3 p = On(u, a, out Vector3 mid);
                    sac.From(mid, p, On(v, a, out _), On(v, b, out _), On(u, b, out _));
                }
            // Warts and horns over the eyes.
            for (int k = 0; k < 18; k++)
            {
                float u = 0.16f + 0.72f * Forms.Hash(k, 3), a = -Mathf.PI * 0.5f + 2.3f * (Forms.Hash(k, 5) - 0.5f), h = 0.2f + 0.34f * Forms.Hash(k, 6) + 0.25f * (1f - seen);
                Vector3 p = On(u, a, out Vector3 mid), n = (p - mid).normalized;
                Vector3[] q = { p - n * 0.1f, p + n * h * 0.6f, p + n * h + Vector3.up * 0.12f };
                Sinew.Limb(sac, q, new[] { 0.24f, 0.13f, 0f }, 5);
            }
            for (int e = 0; e < 2; e++)
            {
                Vector3 l0 = default, l1 = default, l2 = default;
                for (int j = 0; j <= 14; j++)
                {
                    float u = Mathf.Lerp(0.4f, 0.97f, j / 14f), wide = 2.1f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(j / 14f * 0.9f + 0.06f)), wave = Mathf.Sin(t * 3.4f - j * 0.75f + e * 0.5f), side = e == 0 ? -1f : 1f;
                    Vector3 p = On(u, e == 0 ? Mathf.PI : 0f, out _), m = p + new Vector3(side * wide * 0.55f, 0.1f, 0.3f * wave), o = p + new Vector3(side * wide * (1f - 0.12f * wave), 0.3f, 0.95f * wave);
                    if (j > 0) { fins.Both(l0, l1, m, p); fins.Both(l1, l2, o, m); }
                    l0 = p; l1 = m; l2 = o;
                }
            }
            sac.Done(); fins.Done();
        }

        /// <summary>Where the arms are, and everything that is drawn on them.</summary>
        void Reach(float t, float dt, float w)
        {
            limbs.Clear(); suckers.Clear(); web.Clear(); lights.Clear(); belly.Clear();
            Vector3 centre = new Vector3(0f, -0.3f - 1.9f * (1f - w), 0f);
            bool lashing = lash != null && !lash.Dead;
            float half = shroud != null && !shroud.Dead ? shroud.Half : 0.45f, draw = Mathf.Max(0f, -wrap.X) * 1.7f;
            for (int k = 0; k < Arms; k++)
            {
                float rest = 1.2f + k / (Arms - 1f) * (Tunnel.TwoPi - 2.4f), shut = half + 0.15f + k / (Arms - 1f) * (Tunnel.TwoPi - 2f * half - 0.3f), a = slit + Mathf.Lerp(rest, shut, Mathf.Clamp01(w * 1.3f));
                int mine = -1;
                if (lashing) for (int i = 0; i < lash.Count; i++) if (k == Mathf.RoundToInt(i * Arms / (float)lash.Count) % Arms) mine = i;
                float hit = 0f, pull = 0f, la = 0f;
                if (mine >= 0) { hit = lash.Out(out pull); la = lash.Line(mine); }
                Vector3 at = centre + Brine.At(a, 1.55f, -0.9f);
                float head = a, grown = rise[k] < 0f ? 0.68f : 1f;
                for (int j = 0; j < Joints; j++)
                {
                    float u = j / (Joints - 1f);
                    // At rest: out from the root, each length turned a little from the last, the tip curling.
                    float curl = 0.55f * u * Mathf.Sin(t * 0.95f + k * 1.3f - u * 2.6f) + (k % 2 == 0 ? 1f : -1f) * Mathf.Pow(u, 3f) * (2.2f + 0.7f * Mathf.Sin(t * 0.6f + k) + 1.4f * draw);
                    head = a + curl;
                    if (j > 0) at += Brine.At(head, 9.4f * (1f - 0.55f * Mathf.Clamp01(draw)) / (Joints - 1f));
                    Vector3 p = at + Vector3.back * (2.1f * Mathf.Sin(Mathf.PI * u * 0.8f) + 0.9f * u * Mathf.Sin(t * 1.15f + k * 0.9f - u * 3f) + 1.2f * draw * u);
                    if (w > 0f)
                    {
                        // Shut: past you on every side, bellied out like the inside of a bell.
                        float z = Mathf.Lerp(14.6f, -8.5f, Tunnel.EaseOut(u) * 0.35f + u * 0.65f), r = 1.6f + 6.25f * Mathf.Sin(Mathf.Clamp01(u * 1.9f) * Mathf.PI * 0.5f) + 0.12f * Mathf.Sin(t * 2f + u * 7f + k);
                        r += 1.3f * Mathf.Clamp01((-3f - z) / 5f) + 5f * u * (1f - w);      // it shuts from outside the ring, and opens outward
                        Vector3 q = Brine.At(a, r, z - CurrentZ);
                        p = Vector3.Lerp(p, q, Tunnel.EaseInOut(w * 1.6f - 0.6f * (1f - u) * (1f - w)));
                    }
                    if (mine >= 0)
                    {
                        // It lifts and coils back; then the whip runs down it from the root.
                        Vector3 back = centre + Brine.At(la, 1.5f + 5.5f * u - 2f * u * u, -0.9f - 1.5f * u) + Brine.At(la + 1.57f, 1.6f * Mathf.Sin(u * 5f)) * u, z = Brine.At(la, 1.5f + 7.6f * Mathf.Pow(u, 0.7f), Mathf.Lerp(-1f, -CurrentZ - 2.2f, u)) + Brine.At(la + 1.57f, 0.22f * Mathf.Sin(t * 5f - u * 9f) * (1f - u));
                        p = Vector3.Lerp(p, back, pull);
                        p = Vector3.Lerp(p, z, Mathf.Clamp01(hit * 2f - u * (hit < 1f ? 1f : 0f)));
                    }
                    if (death >= 0f) p += Vector3.up * (4.6f * death * u * u) + Vector3.forward * (3f * death * u) - Brine.At(a, 3.5f * death * u);
                    // The tip follows late.
                    float quick = mine >= 0 && hit > 0f || w > 0.7f ? 34f : Mathf.Lerp(16f, 5.5f, u);
                    arm[k, j] = set ? Vector3.Lerp(arm[k, j], p, 1f - Mathf.Exp(-dt * quick)) : p;
                    line[j] = arm[k, j];
                }
                int count = Mathf.Max(3, Mathf.RoundToInt(Joints * grown));
                float keep = thick[count - 1]; if (grown < 1f) thick[count - 1] = 0f;
                Sinew.Limb(limbs, line, thick, 9, count);
                thick[count - 1] = keep;
                for (int j = 1; j < count - 1; j++)
                {
                    // Suckers in two rows on the side toward the middle, and the lights along the back of each.
                    Vector3 along = (line[j + 1] - line[j - 1]).normalized, inward = Vector3.ProjectOnPlane(Vector3.Lerp(Vector3.back, new Vector3(-line[j].x, -line[j].y, 0f).normalized, w), along).normalized, side = Vector3.Cross(along, inward);
                    for (int e = -1; e <= 1; e += 2) for (int n = 0; n < 2; n++)
                    {
                        float r = thick[j] * 0.36f; if (r < 0.05f) continue;
                        Vector3 p = Vector3.Lerp(line[j], line[j + 1], n * 0.5f) + (inward * 0.86f + side * (e * 0.46f)) * thick[j], y = (inward + side * (e * 0.5f)).normalized, x = Vector3.Cross(along, y).normalized;
                        Cup(p, x, along, y, r);
                    }
                    float beat = Mathf.Pow(0.5f + 0.5f * Mathf.Sin(t * 3.4f - j * 0.7f + k * 0.4f), 3f), s = (0.05f + 0.15f * beat) * (0.7f + 0.5f * (1f - seen)) * (death > 0.6f ? 0f : 1f);
                    for (int e = -1; e <= 1; e += 2)
                    {
                        Vector3 p = line[j] + (side * (e * 0.95f) + inward * 0.35f) * (thick[j] + 0.03f);
                        lights.Both(p - along * s * 2f, p + side * s * 0.8f + inward * s * 0.5f, p + along * s * 2f, p - side * s * 0.8f - inward * s * 0.5f);
                    }
                }
            }
            set = true;
            // Skin between each arm and the next, slung in toward the middle, its free edge scalloped.
            for (int k = 0; k < Arms; k++)
            {
                int n = (k + 1) % Arms;
                bool gap = n == 0;       // the slit is always between the last arm and the first
                float upTo = gap ? Mathf.Lerp(0.2f, 0f, w * 2.5f) : Mathf.Lerp(0.42f, 1f, w);
                if (upTo <= 0.02f) continue;
                const int cross = 5;
                Vector3 Hang(int j, int c, float f)
                {
                    float q = c / (float)cross, sag = Mathf.Sin(Mathf.PI * q), jj = Mathf.Min(j * f - sag * 1.6f * (1f - 0.5f * w) * Mathf.Clamp01(j / 4f), Joints - 1.001f); jj = Mathf.Max(0f, jj);
                    int i = (int)jj; float m = jj - i;
                    Vector3 x = Vector3.Lerp(arm[k, i], arm[k, i + 1], m), y = Vector3.Lerp(arm[n, i], arm[n, i + 1], m);
                    // Sides the middle, not straight across.
                    float ra = new Vector2(x.x, x.y).magnitude, rb = new Vector2(y.x, y.y).magnitude, aa = Mathf.Atan2(x.y, x.x), d = Tunnel.Delta(aa, Mathf.Atan2(y.y, y.x));
                    float fold = 0.14f * sag * Mathf.Sin(q * 12.6f + clock * 2f + j * 0.3f);
                    Vector3 o = Brine.At(aa + d * q, Mathf.Lerp(ra, rb, q) * (1f - 0.05f * sag * (1f - w)) + fold);
                    o.z = Mathf.Lerp(x.z, y.z, q) + 0.5f * sag * (1f - w);
                    return o;
                }
                const int rows = 12;
                float reach = (Joints - 1f) * upTo / rows;
                for (int j = 0; j < rows; j++)
                    for (int c = 0; c < cross; c++) web.Both(Hang(j, c, reach), Hang(j + 1, c, reach), Hang(j + 1, c + 1, reach), Hang(j, c + 1, reach));
            }
            // The pale ring of flesh the arms grow from.
            for (int i = 0; i < 24; i++)
                for (int j = 0; j < 4; j++)
                {
                    Vector3 P(int q, int r) { float a = slit + q * Tunnel.TwoPi / 24f, k = r / 4f; return centre + Brine.At(a, Mathf.Lerp(0.9f, 2.9f, k) + 0.12f * Mathf.Sin(a * 8f) * k, -1.35f - 0.5f * Mathf.Sin(k * Mathf.PI) + 0.7f * k); }
                    belly.Quad(P(i, j), P(i + 1, j), P(i + 1, j + 1), P(i, j + 1));
                }
            limbs.Done(); suckers.Done(); web.Done(); lights.Done(); belly.Done();
        }

        void Cup(Vector3 p, Vector3 x, Vector3 y, Vector3 n, float r)
        {
            for (int i = 0; i < 6; i++)
            {
                float a = i * Mathf.PI / 3f, b = a + Mathf.PI / 3f;
                Vector3 u = x * Mathf.Cos(a) + y * Mathf.Sin(a), v = x * Mathf.Cos(b) + y * Mathf.Sin(b);
                suckers.Both(p + u * r, p + v * r, p + v * r * 0.75f + n * r * 0.55f, p + u * r * 0.75f + n * r * 0.55f);
                suckers.Tri(p + u * r * 0.75f + n * r * 0.55f, p + v * r * 0.75f + n * r * 0.55f, p + n * r * 0.15f); suckers.Tri(p + v * r * 0.75f + n * r * 0.55f, p + u * r * 0.75f + n * r * 0.55f, p + n * r * 0.15f);
            }
        }

        void Eyes(float t, float dt)
        {
            blinkIn -= dt;
            if (blinkIn < 0f) { blinkIn = 2.6f + 2.4f * Random.value; blink = 1f; }
            blink = Mathf.MoveTowards(blink, 0f, dt * 3f);
            float shut = Mathf.Max(Mathf.Sin(Mathf.PI * Mathf.Clamp01(blink)), 0.75f * flinch, 0.35f * (1f - seen), death >= 0f ? Mathf.Clamp01(death * 1.3f) : 0f);
            for (int e = 0; e < 2; e++)
            {
                Vector3 look = eye[e].parent.InverseTransformPoint(G.Player.Position);
                look = Vector3.RotateTowards(Vector3.back, look.normalized, 0.6f, 0f);
                eye[e].localRotation = Quaternion.Slerp(eye[e].localRotation, Quaternion.FromToRotation(Vector3.back, look), 1f - Mathf.Exp(-6f * dt));
                lidUp[e].localRotation = Quaternion.Euler(Mathf.Lerp(48f, -4f, shut), 0f, 0f);
                lidLow[e].localRotation = Quaternion.Euler(Mathf.Lerp(-62f, 2f, shut), 0f, 0f);
            }
            siphon.localRotation = Quaternion.Euler(10f * Mathf.Sin(t * 1.5f), 14f * Mathf.Sin(t * 0.8f) + 30f * jet, 0f);
            siphon.localScale = Vector3.one * (1f + 0.12f * breath.X);
            if (jet > 0.5f && Random.value < 0.4f) Effects.I.Sparkle(siphon.position, Brine.Foam, 2, 1.2f);
        }

        /// <summary>Its colour: the water's while it hides, its own while it hunts, and bands of both running over it between.</summary>
        void Hide(float dt)
        {
            seen = Mathf.MoveTowards(seen, wantSeen, dt * 0.95f);
            if (State == St.Intro) return;
            Color c = Color.Lerp(Hidden, Skin0, seen), pale = Color.Lerp(Hidden * 1.6f, Under0, Mathf.Lerp(0.4f + 0.6f * seen, 1f, Mathf.Clamp01(wrap.X)));
            c = Color.Lerp(c, new Color(0.62f, 0.4f, 0.34f), 0.5f * flinch + 0.12f * seen * Mathf.Sin(clock * 2.7f));
            if (death >= 0f)
            {
                // Through every shade it has, quicker and quicker, and stops at white.
                Color any = Color.HSVToRGB(Mathf.Repeat(0.4f + death * death * 4.5f, 1f), 0.55f, 0.32f);
                c = Color.Lerp(any, new Color(0.4f, 0.43f, 0.42f), Tunnel.EaseInOut((death - 0.62f) / 0.25f)); pale = Color.Lerp(c, pale, 0.3f);
            }
            void Paint(Weave w, Color col, float e) => Look.Fade(w.R, col, col * e, 0.995f);
            foreach (Renderer lid in lids) Look.Fade(lid, c * 0.85f, c * 0.07f, 0.995f);
            Paint(sac, c, 0.12f); Paint(limbs, c, 0.12f); Paint(fins, c * 0.9f, 0.16f); Paint(web, c * 0.72f, 0.16f); Paint(belly, pale, 0.12f); Paint(suckers, pale * 1.1f, 0.12f);
        }

        protected override IEnumerator Die()
        {
            open.Of = null; wantWrap = 0f; wantLean = 30f; wantSeen = 1f; jet = 1f;
            flinch = 1f;
            AudioHub.I.Play(Sfx.BigBoom, 0.8f, 0.4f);
            Juice.I.Shake(0.6f);
            const float long1 = 5f;
            Vector3 from = transform.position;
            float note = 0f;
            for (float s = 0f; s < long1; s += Time.deltaTime)
            {
                death = Mathf.Clamp01(s / (long1 * 0.72f));
                // It hangs there while the colours run. Then, white, it goes down.
                float k = Mathf.Clamp01((s - long1 * 0.5f) / (long1 * 0.5f));
                transform.position = from + new Vector3(0.6f * Mathf.Sin(s * 1.3f), -26f * k * k, 20f * k * k);
                note -= Time.deltaTime;
                if (note <= 0f && s < long1 * 0.7f) { note = 0.3f; AudioHub.I.Play(Sfx.Ping, 0.4f, 1.2f - 0.9f * s / long1); Effects.I.Sparkle(CentrePos + Random.insideUnitSphere * 5f, Color.HSVToRGB(Mathf.Repeat(s * 0.9f, 1f), 0.6f, 1f), 5, 1.4f); }
                yield return null;
            }
            HideAll();
            AudioHub.I.Play(Sfx.BigBoom, 0.5f, 0.2f);
        }
    }

    /// <summary>
    /// The web shut round the ring. It is solid everywhere but the slit, and the slit wanders: one way, slower, and back. The beast
    /// draws it with its own arms; this only says when, where and what kills.
    /// </summary>
    public sealed class Shroud : Standing
    {
        float from, dir, swing, rate;
        public float Half { get; private set; }
        public bool Shut => Age >= WarnTime - 0.15f && Age < LiveTo;
        public float Closed => Mathf.Min(Tunnel.EaseInOut(Age / WarnTime), 1f - Left01);
        public float Left => LiveTo - Age;
        public float Slit => At(Age);

        public static Shroud Create(Transform parent, float slit, float dir, float swing, float rate, float hold, float half)
        {
            var s = New<Shroud>(parent, "Shroud", 1.9f, hold, true);
            s.from = slit; s.dir = dir; s.swing = swing; s.rate = rate; s.Half = half;
            return s;
        }

        float At(float at) => Tunnel.Wrap(from + dir * swing * Mathf.Sin(rate * Mathf.Max(0f, at - WarnTime)));
        protected override bool Covers(Vector2 p, float hull, float at)
        {
            float d = p.magnitude;
            return d > 0.9f - hull && Mathf.Abs(Tunnel.Delta(At(at), Mathf.Atan2(p.y, p.x))) > Half - hull * 0.8f;
        }
        public override bool Threatens(float angle, float within) => Age > WarnTime - 0.9f && base.Threatens(angle, Mathf.Min(within, 0.5f));
        public override float LaneAt(float angle) => Age > WarnTime - 1.2f && Age < LiveTo ? At(Age + 0.12f) : float.NaN;
        protected override void Draw(float dt) { }
        protected override void OnStrike() { AudioHub.I.Play(Sfx.BigBoom, 0.7f, 0.35f); Juice.I.Shake(0.35f); }
        protected override void OnDestroy() { }
    }

    /// <summary>Arms brought down across the ring and dragged round it. They are the beast's own; this says when, where and what kills.</summary>
    public sealed class Lash : Standing
    {
        const float Wide = 0.085f;
        float first, rate;
        public int Count { get; private set; }

        public static Lash Create(Transform parent, float you, int count, float rate, float warn, float hold)
        {
            var l = New<Lash>(parent, "Lash", warn, hold, true);
            l.first = you; l.Count = count; l.rate = rate;
            return l;
        }

        public float Line(int i) => LineAt(i, Age);
        float LineAt(int i, float at) => first + i * Tunnel.TwoPi / Count + rate * Mathf.Max(0f, at - WarnTime);
        /// <summary>1 while it lies across the ring; pull: how far it has drawn back to strike.</summary>
        public float Out(out float pull)
        {
            const float strike = 0.22f;
            pull = Tunnel.EaseInOut(Age / (WarnTime - strike));      // and it goes back the way it came
            return Age < WarnTime - strike ? 0f : Left01 > 0f ? 1f - Left01 : Mathf.Clamp01((Age - WarnTime + strike) / strike);
        }

        protected override bool Covers(Vector2 p, float hull, float at)
        {
            float d = p.magnitude, a = Mathf.Atan2(p.y, p.x), w = hull / Mathf.Max(0.3f, d);
            if (d < 0.8f - hull) return false;
            for (int i = 0; i < Count; i++) if (Mathf.Abs(Tunnel.Delta(LineAt(i, at), a)) < Wide + w) return true;
            return false;
        }
        public override float LaneAt(float angle)
        {
            if (Age < WarnTime - 0.7f || Age > LiveTo) return float.NaN;
            float best = angle, d = 99f, half = Mathf.PI / Count;
            for (int i = 0; i < Count; i++) { float m = Line(i) + half, off = Mathf.Abs(Tunnel.Delta(m, angle)); if (off < d) { d = off; best = m; } }
            return d > half * 0.55f ? Tunnel.Wrap(best) : float.NaN;
        }
        protected override void Draw(float dt) { }
        protected override void OnStrike() { AudioHub.I.Play(Sfx.Boom, 0.8f, 0.6f); Juice.I.Shake(0.35f); }
        protected override void OnDestroy() { }
    }
}
