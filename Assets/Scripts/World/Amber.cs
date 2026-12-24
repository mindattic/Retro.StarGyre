using System;
using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// The top of the Slow (RSG-T153, RSG-T172): a gallery of amber the rail winds down, its walls folded where they sagged
    /// and then stopped, long spines of it drawn to points overhead. Warships and freighters hang in it halfway through
    /// blowing up, broken in two with the fire still standing between the halves. Lengths of dead signal cable, crusted with
    /// crystal and still carrying a pulse, wind down the walls, and at the end hangs a fractured mass of amber the size of
    /// a mountain with a whole warship sealed in it, bow down.
    /// </summary>
    public sealed class Amber : Winding
    {
        // Everything stands in step with the walls, so a ship always keeps the hollow made for it.
        const float Period = Span * 0.5f, Pool = -22f;
        const int Rows = 22, Edges = 40;
        sealed class Link { public Item It; public Transform Core; public float Beat; public Vector3 Along, Out; }
        sealed class Wreck { public Item It; public Transform Fire, Glare, Bits, Nose, Tail; public float Phase; }
        readonly List<Link> links = new List<Link>();
        readonly List<Wreck> wrecks = new List<Wreck>();
        readonly List<Item> drips = new List<Item>(), falling = new List<Item>();
        readonly List<float> rest = new List<float>();
        Material[] amber;            // deep to bright
        Material glint, call, faint;
        Transform mass;

        protected override void Raise()
        {
            // Brighter and warmer than the stage's rock, so it is resin the light gets into and not stone.
            Color Thick(Theme t) => t.Rock * new Color(1.06f, 0.94f, 0.68f);
            amber = new[]
            {
                Solid(t => Thick(t) * 0.85f, 0.15f), Solid(t => Thick(t) * 1.4f, 0.15f),
                Solid(t => Color.Lerp(Thick(t), t.Accent, 0.08f) * 1.9f, 0.15f), Solid(t => Color.Lerp(Thick(t), t.Accent, 0.28f) * 1.9f, 0.15f)
            };
            glint = Shine(t => Color.Lerp(t.Accent, Color.Lerp(t.Rock, Color.white, 0.6f), 0.4f) * 0.8f);
            call = Shine(t => t.Accent * 1.1f);
            faint = Shine(t => Color.Lerp(t.Rock, t.Accent, 0.6f) * 0.6f);

            Gallery();
            for (int i = 0; i < 44; i++) Drip(i);
            for (int i = 0; i < 12; i++) Pour(i);
            for (int i = 0; i < 16; i++) Fall(i);
            for (int i = 0; i < 4; i++) Ship(i);
            // Two cables wound together down the lane, and a fainter, older one the other way outside them, all broken in lengths.
            Cable(0f, 17f, 1f, 84, 2f, call);
            Cable(Mathf.PI, 17f, 1f, 84, 2f, call);
            Cable(1.2f, 20f, -1f, 60, 2.4f, faint);
            Mass();
        }

        // ---------------------------------------------------------------- the gallery

        static float Hump(float z, float at, float wide)
        {
            float d = Mathf.Repeat(z - at + Period * 0.5f, Period) - Period * 0.5f;
            return Mathf.Exp(-d * d / (wide * wide));
        }

        /// <summary>How far the wall stands from the rail at an angle, z into the period.</summary>
        static float Wall(float a, float z)
        {
            float u = z / Period * Tunnel.TwoPi, side = Mathf.Cos(a);
            float r = 27.5f + 2.2f * Mathf.Sin(u * 2f + a * 2f) + 1.5f * Mathf.Sin(u * 3f - a * 3f) - 1.7f * Mathf.Abs(Mathf.Sin(a * 5f + 0.8f * Mathf.Sin(u)));
            // The hollows the ships hang in.
            r += 13f * Mathf.Clamp01(side) * Hump(z, 25f, 13f) + 13f * Mathf.Clamp01(-side) * Hump(z, 80f, 13f);
            return r;
        }

        void Gallery()
        {
            float step = Period / Rows;
            Loft("Amber", Period, Rows, r =>
            {
                var p = new Vector2[Edges + 1];
                for (int i = 0; i <= Edges; i++)
                {
                    float a = (i % Edges) * Tunnel.TwoPi / Edges;
                    p[i] = Around(a, Wall(a, r * step), 0f);
                }
                return p;
            }, amber, (r, e) =>
            {
                float a = (e + 0.5f) * Tunnel.TwoPi / Edges, z = (r + 0.5f) * step, u = z / Period * Tunnel.TwoPi;
                // Windows worn right through the sides.
                if (Mathf.Abs(Mathf.Cos(a)) > 0.45f && Mathf.Sin(u * 3f + a) * Mathf.Sin(a * 3f + u) > 0.72f) return -1;
                float fold = Mathf.Abs(Mathf.Sin(a * 5f + 0.8f * Mathf.Sin(u)));
                return Mathf.Clamp(Mathf.FloorToInt(fold * 2.7f + 0.45f + 0.4f * Mathf.Sin(u * 2f + a * 3f)), 0, 3);
            }, 1f);
            // What is behind the windows: more of it, and lit.
            Material far = Shine(t => Color.Lerp(t.Fog, t.Rock, 0.45f)), farther = Shine(t => Color.Lerp(t.Fog, t.Accent, 0.4f));
            Loft("Beyond", Period, 11, r =>
            {
                var p = new Vector2[17];
                for (int i = 0; i < 17; i++) p[i] = Around(i * Tunnel.TwoPi / 16f, 50f + 5f * Hash(r, i % 16), 0f);
                return p;
            }, new[] { far, farther }, (r, e) => Hash(r + 3, e) > 0.6f ? 1 : 0, 1f, 12f);

            // Light running along the folds, in lengths that taper away to nothing at both ends.
            const int veins = 10;
            Loft("Vein", Period, Rows, r =>
            {
                var p = new Vector2[veins * 2];
                for (int i = 0; i < veins; i++)
                {
                    float z = r * step, u = z / Period * Tunnel.TwoPi, a = (i + 0.5f) * Mathf.PI / 5f - 0.16f * Mathf.Sin(u);
                    float wide = 0.009f * Mathf.Max(0f, Mathf.Sin(u * 2f + i * 1.7f));
                    p[i * 2] = Around(a - wide, Wall(a - wide, z) - 0.35f, 0f);
                    p[i * 2 + 1] = Around(a + wide, Wall(a + wide, z) - 0.35f, 0f);
                }
                return p;
            }, new[] { glint }, (r, e) => e % 2 == 0 ? 0 : -1, 1f);

            // The pool, creeping along slower than you are.
            Loft("Pool", 55f, 22, r =>
            {
                var p = new Vector2[23];
                for (int i = 0; i < 23; i++) p[i] = new Vector2((i - 11) * 3f, Pool + 0.6f * Swell(r, i));
                return p;
            }, amber, (r, e) =>
            {
                float w = Swell(r + 0.5f, e + 0.5f);
                return w > 0.8f ? 3 : w > 0.2f ? 2 : w > -0.6f ? 1 : 0;
            }, 1f, -6f);
            float Swell(float r, float i) => Mathf.Sin(r / 22f * Tunnel.TwoPi * 2f + 1.5f * Mathf.Sin(i * 0.42f) + i * 0.16f);
        }

        /// <summary>A body turned on a lathe, its outline given as (radius, height).</summary>
        static void Turned(Transform parent, Material[] mats, Vector2[] outline, int sides, Func<int, int, int> shade)
        {
            var kits = new MeshKit[mats.Length];
            for (int i = 0; i + 1 < outline.Length; i++)
                for (int s = 0; s < sides; s++)
                {
                    float a = s * Tunnel.TwoPi / sides, b = (s + 1) * Tunnel.TwoPi / sides, mid = (a + b) * 0.5f;
                    Vector2 p = outline[i], q = outline[i + 1];
                    float rise = Mathf.Abs(q.y - p.y) + 0.001f, face = (p.x - q.x) * Mathf.Sign(q.y - p.y);
                    var outward = new Vector3(Mathf.Cos(mid) * rise, face, Mathf.Sin(mid) * rise);
                    int m = shade(i, s);
                    MeshKit k = kits[m] ?? (kits[m] = new MeshKit());
                    Vector3 pa = At(p, a), pb = At(p, b), qa = At(q, a), qb = At(q, b);
                    if (p.x > 0.001f) k.Tri(pa, pb, qa, outward);
                    if (q.x > 0.001f) k.Tri(pb, qb, qa, outward);
                }
            for (int m = 0; m < mats.Length; m++) if (kits[m] != null) MeshKit.Child(parent, "Turned", kits[m].Build("turned"), mats[m], Vector3.zero, Vector3.zero);
            Vector3 At(Vector2 p, float a) => new Vector3(Mathf.Cos(a) * p.x, p.y, Mathf.Sin(a) * p.x);
        }

        Material[] Syrup => new[] { amber[1], amber[2], amber[3], glint };
        // Brighter toward the thin end, with one long highlight down the side the light is on.
        static int Sheen(int row, int rows, int side, int sides) => side == sides * 5 / 8 && row > 0 && row < rows - 1 && row % 4 != 3 ? 3 : Mathf.Clamp(row * 3 / rows + side % 2, 0, 2);

        /// <summary>A drip hanging from the roof, drawn out to a point.</summary>
        void Drip(int i)
        {
            float a = Mathf.PI * 0.5f + (Hash(i, 1) - 0.5f) * 1.7f, z = (i + 0.3f) * Span / 44f;
            Vector3 root = Around(a, Wall(a, Mathf.Repeat(z, Period)) + 1.2f, 0f);
            // The point stops well short of the ring, whatever it hangs over.
            float reach = Mathf.Sqrt(Mathf.Max(0f, 15f * 15f - root.x * root.x)), room = root.y - Mathf.Max(reach, 4f);
            float len = room * Mathf.Lerp(0.45f, 0.93f, Hash(i, 2)), fat = 1.3f + 1.7f * Hash(i, 3);
            Transform d = Node("Drip", Vector3.zero);
            Turned(d, Syrup, new[]
            {
                new Vector2(fat * 1.7f, 0f), new Vector2(fat, -len * 0.12f), new Vector2(fat * 0.6f, -len * 0.3f), new Vector2(fat * 0.4f, -len * 0.5f),
                new Vector2(fat * 0.42f, -len * 0.66f), new Vector2(fat * 0.3f, -len * 0.8f), new Vector2(0f, -len)
            }, 12, (r, s) => Sheen(r, 6, s, 12));
            drips.Add(Aim(Stream(d, new Vector3(root.x, root.y, Back + z))));
        }

        /// <summary>A column of it that ran down to the pool and set, with the ridges it left where it landed.</summary>
        void Pour(int i)
        {
            float side = i % 2 * 2f - 1f, z = (i + 0.5f) * Span / 12f, x = side * (18.5f + 3f * Hash(i, 4));
            // Not in front of a ship.
            if (Hump(z, side > 0f ? 25f : 80f, 13f) > 0.35f) return;
            float a = Mathf.Atan2(20f, x), top = Mathf.Max(16f, Mathf.Sqrt(Mathf.Max(0f, Mathf.Pow(Wall(a, Mathf.Repeat(z, Period)) + 2f, 2f) - x * x)));
            Transform p = Node("Pour", Vector3.zero);
            var line = new Vector2[11];
            for (int k = 0; k < 11; k++)
            {
                float u = k / 10f, y = Mathf.Lerp(top, Pool + 3.4f, u);
                line[k] = new Vector2(0.5f + 2.6f * Mathf.Pow(1f - u, 4f) + 0.22f * Mathf.Sin(k * 2.1f + i), y);
            }
            Turned(p, Syrup, line, 12, (r, s) => Sheen(r, 10, s, 12));
            var rope = new List<Vector2>();
            for (int k = 0; k < 4; k++)
            {
                float r = 3.6f - k * 0.8f, y = Pool - 0.4f + k * 1.05f;
                rope.Add(new Vector2(r - 0.5f, y)); rope.Add(new Vector2(r, y + 0.5f)); rope.Add(new Vector2(r - 0.45f, y + 1f));
            }
            rope.Add(new Vector2(0f, Pool + 4f));
            Turned(p, Syrup, rope.ToArray(), 10, (r, s) => r % 3 == 1 ? (s == 6 ? 3 : 2) : r % 3 == 0 ? 1 : 0);
            Aim(Stream(p, new Vector3(x, 0f, Back + z)));
        }

        void Fall(int i)
        {
            Transform d = Node("Falling", Vector3.zero);
            float size = 0.55f + 0.75f * Hash(i, 5), a = Mathf.PI * 0.5f + (Hash(i, 6) - 0.5f) * 4.2f;
            // A splinter of the roof, broken off and stopped on its way down.
            Turned(d, Syrup, new[] { new Vector2(0f, -size * 2.1f), new Vector2(size * 0.62f, -size * 0.5f), new Vector2(size * (0.4f + 0.25f * Hash(i, 9)), size * 0.7f), new Vector2(0f, size * 1.5f) }, 5, (r, s) => s == 3 ? 3 : (r + s) % 3);
            d.localRotation = Quaternion.Euler(0f, 0f, (Hash(i, 10) - 0.5f) * 70f);
            Vector3 at = Around(a, 17f + 4f * Hash(i, 7), Back + (i + Hash(i, 8)) * Span / 16f);
            falling.Add(Aim(Stream(d, at)));
            rest.Add(at.y);
        }

        // ---------------------------------------------------------------- the cables

        const int Run = 8, Broken = 5;     // links in an unbroken length, and links missing before the next

        /// <summary>A dead signal cable crusted with crystal. It hangs in lengths, never far enough round to close into a hoop.</summary>
        void Cable(float from, float radius, float hand, int count, float size, Material mat)
        {
            for (int i = 0; i < count; i++)
            {
                int at = (i + (int)(from * 3f)) % (Run + Broken);
                if (at >= Run) continue;
                float z = (i + 0.5f) * Span / count, a = from + hand * z / Period * Tunnel.TwoPi;
                // None hang in front of the ships.
                if (Hump(z, Mathf.Cos(a) > 0f ? 25f : 80f, 13f) > (mat == faint ? 0.45f : 0.8f)) continue;
                Transform h = Node("Cable", Vector3.zero);
                MeshKit.Child(h, "Crust", Crust(i % 4), amber[i % 3 == 0 ? 1 : 0], Vector3.zero, Vector3.zero);
                Transform core = MeshKit.Child(h, "Core", Core(), mat, Vector3.zero, Vector3.zero).transform;
                h.localScale = Vector3.one * size * (at == 0 || at == Run - 1 ? 0.72f : 1f);
                var along = new Vector3(-Mathf.Sin(a) * hand * Tunnel.TwoPi * radius / Period, Mathf.Cos(a) * hand * Tunnel.TwoPi * radius / Period, 1f);
                links.Add(new Link { It = Stream(h, Around(a, radius, Back + z)), Core = core, Along = along, Out = Around(a, 1f, 0f), Beat = (float)i / count });
            }
        }

        readonly Mesh[] crusts = new Mesh[4];
        Mesh core;
        /// <summary>One link: a rough sleeve of amber round the cable, and splinters standing off it away from the lane (local y).</summary>
        Mesh Crust(int kind)
        {
            if (crusts[kind] != null) return crusts[kind];
            var s = new Sculpt();
            float R(int n) => 0.8f + 0.45f * Hash(kind * 7 + n, 31);
            s.Tube(new[] { new Vector3(0f, 0f, -1.22f), new Vector3(0.05f, 0.04f, -0.7f), new Vector3(-0.04f, 0.1f, 0.1f), new Vector3(0.03f, 0.03f, 0.75f), new Vector3(0f, 0f, 1.2f) },
                new[] { 0.2f, 0.4f * R(1), 0.46f * R(2), 0.38f * R(3), 0.2f }, 6);
            for (int i = 0; i < 5; i++)
            {
                // Mostly outward, some to the sides, all raked back along the cable.
                float turn = (Hash(kind * 5 + i, 32) - 0.5f) * 2.6f, tall = (i == 0 ? 1.7f : 0.75f) * R(i + 4), z = -0.8f + i * 0.4f;
                var way = new Vector3(Mathf.Sin(turn), Mathf.Cos(turn), -0.45f + 0.3f * Hash(i, kind + 33)).normalized;
                var foot = new Vector3(0f, 0.05f, z);
                s.Tube(new[] { foot, foot + way * tall * 0.55f, foot + way * tall }, new[] { 0.24f, 0.17f, 0f }, 4);
            }
            return crusts[kind] = s.Done("crust");
        }

        /// <summary>The cable itself, seen where the crust has split between one link and the next.</summary>
        Mesh Core() => core != null ? core : core = new Sculpt().Tube(new[] { new Vector3(0f, 0f, -1.75f), new Vector3(0f, 0f, -1f), new Vector3(0f, 0f, 1f), new Vector3(0f, 0f, 1.75f) }, new[] { 0f, 0.13f, 0.13f, 0f }, 5).Done("core");

        // ---------------------------------------------------------------- the ships

        void Ship(int i)
        {
            float side = i % 2 == 0 ? 1f : -1f, z = i % 2 == 0 ? 25f : 80f;
            Transform s = Node("Wreck", Vector3.zero);
            var w = new Wreck { Nose = Joint(s, Vector3.zero), Tail = Joint(s, Vector3.zero), Fire = Joint(s, Vector3.zero), Bits = Joint(s, Vector3.zero), Glare = Joint(s, Vector3.zero), Phase = i * 0.7f };
            // Two warships and two freighters, the halves already well apart, and what is coming out between them.
            Hulks.Halves(Joint(w.Nose, new Vector3(0f, 0f, 1.2f)), Joint(w.Tail, new Vector3(0f, 0f, -1.2f)), i == 1 || i == 2, 14f, 1.75f, i + 2);
            Hulks.Fire(w.Fire, 1.7f, i);
            Hulks.Plates(w.Bits, 3f, 5.6f, 24, i + 11);
            Hulks.Glare(w.Glare, 1.9f);
            s.localScale = Vector3.one * 1.25f;
            // Bows toward you and a little in, so you see down her side and into the break.
            s.localRotation = Quaternion.Euler(-6f, 180f + side * 66f, side * 10f);
            w.It = Aim(Stream(s, new Vector3(side * 23.5f, i < 2 ? 1.5f : -2.5f, Back + z + (i < 2 ? 0f : Period))));
            wrecks.Add(w);
        }

        // ---------------------------------------------------------------- the horizon

        /// <summary>The end of the gallery: a hanging mountain of amber, cracked and broken off in points, lit from inside
        /// round the warship that is sealed in it. Unlit colours by facet, since it stands beyond where the lights reach.</summary>
        void Mass()
        {
            const int tones = 6;
            var tone = new Material[tones];
            for (int i = 0; i < tones; i++)
            {
                float u = i / (tones - 1f);
                tone[i] = Distant(t => Color.Lerp(Color.Lerp(t.Background, t.Rock, 0.16f + 0.62f * u), t.Accent, 0.62f * u * u) * (0.8f + 0.25f * u));
            }
            Material hull = Distant(t => Color.Lerp(t.Background, t.Rock, 0.05f)), ember = Distant(t => new Color(1f, 0.3f, 0.12f)), seam = Distant(t => Color.Lerp(t.Background, t.Rock, 0.2f));
            mass = Node("Amber Mass", Vector3.zero);
            var kits = new MeshKit[tones];
            for (int i = 0; i < tones; i++) kits[i] = new MeshKit();
            var light = new Vector3(-0.5f, 0.55f, -0.67f);
            Vector3 axis = Quaternion.Euler(0f, 0f, Dive) * Vector3.right;

            // The body: a crooked wedge, broad where it leaves the roof, every corner pushed about so no edge runs smooth.
            const int rows = 15, cols = 10;
            var p = new Vector3[rows + 1, cols + 1];
            for (int r = 0; r <= rows; r++)
                for (int c = 0; c <= cols; c++)
                {
                    float y = Mathf.Lerp(-15f, 54f, r / (float)rows), x = c / (float)cols * 2f - 1f, half = 15f + 0.012f * (y + 15f) * (y + 15f) + 3.2f * Hash(r, 41);
                    bool edge = c == 0 || c == cols || r == 0;
                    p[r, c] = new Vector3(x * half + 3f * Mathf.Sin(y * 0.09f) + (Hash(r * 13 + c, 42) - 0.5f) * (edge ? 4.6f : 2.6f), y + (Hash(r * 13 + c, 43) - 0.5f) * 3.4f, -7f * Mathf.Sqrt(Mathf.Max(0f, 1f - x * x)) - 2.2f * Hash(r * 13 + c, 44));
                }
            for (int r = 0; r < rows; r++)
                for (int c = 0; c < cols; c++)
                    if ((r + c) % 2 == 0) { Facet(p[r, c], p[r, c + 1], p[r + 1, c + 1]); Facet(p[r, c], p[r + 1, c + 1], p[r + 1, c]); }
                    else { Facet(p[r, c], p[r, c + 1], p[r + 1, c]); Facet(p[r, c + 1], p[r + 1, c + 1], p[r + 1, c]); }
            // Where it broke: long points along the foot and off both shoulders.
            for (int i = 0; i < 9; i++) Point(new Vector3(-15f + i * 3.7f, -10f + 3f * Hash(i, 45), -3f - 3f * Hash(i, 46)), new Vector3((Hash(i, 47) - 0.5f) * 5f, -8f - 13f * Hash(i, 48), 1f), 2.6f + 1.6f * Hash(i, 49));
            for (int i = 0; i < 6; i++)
            {
                int side = i % 2 * 2 - 1;
                Point(new Vector3(side * (15f + i * 1.6f), 2f + i * 5f, -1f), new Vector3(side * (6f + 6f * Hash(i, 50)), -11f - 7f * Hash(i, 51), 1f), 3.4f);
            }
            for (int i = 0; i < tones; i++) MeshKit.Child(mass, "Facets", kits[i].Build("facets"), tone[i], Vector3.zero, Vector3.zero);
            // Fractures running out from the hull.
            for (int i = 0; i < 9; i++)
            {
                float a = i * 0.698f + Hash(i, 52) * 0.5f;
                Vector3 from = new Vector3(Mathf.Cos(a) * 9f, Mathf.Sin(a) * 6f, -11f), way = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f), kink = from + Quaternion.Euler(0f, 0f, 24f * (Hash(i, 53) - 0.5f)) * way * 5f;
                Part(mass, "Crack", new Sculpt().Tube(new[] { from, kink, kink + Quaternion.Euler(0f, 0f, 60f * (Hash(i, 54) - 0.5f)) * way * 6f }, new[] { 0f, 0.26f, 0f }, 4).Done("crack"), seam, Vector3.zero, Vector3.zero, Vector3.one);
            }
            Weld(mass);

            // The warship, side on and whole, going down by the bow: ram, gun decks, citadel, masts, drive block and keel fin.
            Transform ship = Joint(mass, new Vector3(0.5f, 1.5f, -13f));
            ship.localRotation = Quaternion.Euler(0f, 0f, Dive);
            ship.localScale = Vector3.one * 1.12f;
            var k = new MeshKit();
            var low = new[] { new Vector2(-17f, 0.1f), new Vector2(-11f, -1.5f), new Vector2(-3f, -2.4f), new Vector2(7f, -2.7f), new Vector2(12.5f, -2.3f), new Vector2(14f, -1.6f) };
            var high = new[] { new Vector2(-17f, 0.5f), new Vector2(-11f, 0.9f), new Vector2(-3f, 1.5f), new Vector2(7f, 1.9f), new Vector2(12.5f, 1.8f), new Vector2(14f, 1.2f) };
            for (int i = 0; i + 1 < low.Length; i++) k.Quad(low[i], low[i + 1], high[i + 1], high[i], Vector3.back);
            MeshKit.Child(ship, "Hull", k.Build("hull"), hull, Vector3.zero, Vector3.zero);
            void B(float x, float y, float w, float h, float lean = 0f) => Block(ship, hull, new Vector3(x, y, 0f), new Vector3(w, h, 0.4f), new Vector3(0f, 0f, lean));
            B(3.5f, 2.6f, 8f, 2f); B(4.2f, 4.2f, 4.6f, 1.8f); B(4.8f, 5.6f, 2.4f, 1.4f); B(5.2f, 8f, 0.45f, 4.6f); B(5.2f, 8.4f, 2.6f, 0.3f); B(3.4f, 6.6f, 0.3f, 3f);
            foreach (float x in new[] { -8.6f, -4.4f }) { B(x, 1.7f + (x + 9f) * 0.08f, 2.2f, 1.2f); B(x - 2.2f, 2.1f + (x + 9f) * 0.08f, 3f, 0.34f, -7f); }
            B(9.6f, 2.5f, 2.2f, 1.3f); B(12f, 3f, 2.8f, 0.34f, 7f);
            B(15f, 0.9f, 2.6f, 1.3f); B(15f, -0.9f, 2.6f, 1.3f); B(12.2f, 3.4f, 1.6f, 3.4f, -24f); B(8f, -3.7f, 3.4f, 2.6f, 18f); B(-1f, -2.9f, 4f, 0.9f);
            // Her last fires, stopped with her.
            for (int i = 0; i < 5; i++) Block(ship, ember, new Vector3(-0.5f + i * 0.5f, -1.5f + 0.75f * i, -0.4f), new Vector3(0.3f + 0.4f * Hash(i, 55), 0.9f, 0.2f), new Vector3(0f, 0f, i % 2 * 50f - 40f));
            Weld(ship);

            void Facet(Vector3 a, Vector3 b, Vector3 c)
            {
                Vector3 n = Vector3.Cross(b - a, c - a).normalized;
                if (n.z > 0f) n = -n;
                // How near the hull this is, along her length: the light is in there with her.
                Vector3 mid = (a + b + c) / 3f, off = new Vector3(mid.x - 0.5f, mid.y - 1.5f, 0f);
                float along = Vector3.Dot(off, axis), across = (off - axis * along).magnitude, near = Mathf.Exp(-along * along / 330f - across * across / 95f);
                float lit = 0.5f * Mathf.Clamp01(Vector3.Dot(n, light)) + 0.72f * near - 0.08f;
                kits[Mathf.Clamp((int)(lit * tones), 0, tones - 1)].Tri(a, b, c, Vector3.back);
            }
            void Point(Vector3 root, Vector3 reach, float wide)
            {
                Vector3 tip = root + reach, l = root + new Vector3(-wide, 1.5f, 0f), r = root + new Vector3(wide, 2.5f, 0f), mid = root + new Vector3(wide * 0.15f, 1f, -2.4f), up = root + new Vector3(0.4f, 7f, 0.5f);
                Facet(l, mid, tip); Facet(mid, r, tip); Facet(l, up, mid); Facet(up, r, mid);
            }
        }
        const float Dive = 32f;      // degrees her bow has dropped

        // ---------------------------------------------------------------- motion

        protected override void Live(float dt, float speed)
        {
            foreach (Link h in links)
            {
                // A pulse goes down the cable, link to link, toward you.
                float p = Mathf.Repeat(h.Beat * 4f + Clock * 0.55f, 1f), pulse = Mathf.Exp(-p * 9f) * Mathf.Clamp01(p * 30f);
                h.It.T.localRotation = Quaternion.LookRotation(h.Along + Heading(h.It.Pos.z) / 6f - Vector3.forward, h.Out);
                h.Core.localScale = new Vector3(0.7f + 2f * pulse, 0.7f + 2f * pulse, 1f);
            }
            for (int i = 0; i < drips.Count; i++) drips[i].T.localScale = new Vector3(1f, 0.96f + 0.04f * Mathf.Sin(Clock * 0.6f + i * 1.3f), 1f);
            // Still falling, slower than you can see.
            for (int i = 0; i < falling.Count; i++) falling[i].Pos.y = rest[i] - 0.6f * Mathf.Sin(Clock * 0.35f + i);
            foreach (Wreck w in wrecks)
            {
                // It gets a little further on in the time it takes you to go by.
                float on = Ease(130f, 0f, w.It.Pos.z);
                w.Fire.localScale = Vector3.one * (Mathf.Lerp(0.82f, 1.12f, on) + 0.015f * Mathf.Sin(Clock * 2f + w.Phase));
                // The soft light of it can't be hidden by distance, so it comes up from nothing; square to you always.
                w.Glare.rotation = Quaternion.identity;
                w.Glare.localScale = Vector3.one * Ease(105f, 55f, w.It.Pos.z);
                w.Bits.localScale = Vector3.one * Mathf.Lerp(0.75f, 1.1f, on);
                w.Bits.localRotation = Quaternion.Euler(0f, 0f, on * 14f);
                w.Nose.localPosition = new Vector3(0f, 0f, on * 0.5f);
                w.Tail.localPosition = new Vector3(0f, 0f, -on * 0.7f);
                w.Tail.localRotation = Quaternion.Euler(on * -9f, 0f, on * 7f);
            }
            Horizon(mass, FarOff);
            mass.localPosition += new Vector3(0f, 1f - Mathf.Sin(Clock * 0.5f) * 0.4f, 0f);
        }
    }
}
