using System;
using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// The top of the Slow (RSG-T153): a gallery of honey the rail winds down, its walls folded where they sagged and then
    /// stopped, drips drawn to points overhead and streams piling up in coils on the pool below. Ships hang in it halfway
    /// through blowing up, their pilots still drinking their tea. Strings of bright hoops, each with a gap where someone
    /// drew breath, wind down the lane nose to tail, and one enormous drop hangs at the end of it, about to fall.
    /// </summary>
    public sealed class Amber : Winding
    {
        // Everything stands in step with the walls, so a ship always keeps the hollow made for it.
        const float Period = Span * 0.5f, Pool = -22f;
        const int Rows = 22, Edges = 40;
        sealed class Hoop { public Item It; public float Roll, Size, Beat; public Vector3 Along; }
        sealed class Wreck { public Item It; public Transform Fire, Bits, Nose, Tail; public float Phase; }
        readonly List<Hoop> hoops = new List<Hoop>();
        readonly List<Wreck> wrecks = new List<Wreck>();
        readonly List<Item> drips = new List<Item>(), falling = new List<Item>();
        readonly List<float> rest = new List<float>();
        Material[] honey;            // deep to bright
        Material glint, call, faint, fire, hot, soot, hull, trim, glass;
        Transform drop, caught;

        protected override void Raise()
        {
            // Brighter and warmer than the stage's rock, so it is honey the light gets into and not stone.
            Color Thick(Theme t) => t.Rock * new Color(1.06f, 0.94f, 0.68f);
            honey = new[]
            {
                Solid(t => Thick(t) * 0.85f, 0.15f), Solid(t => Thick(t) * 1.4f, 0.15f),
                Solid(t => Color.Lerp(Thick(t), t.Accent, 0.08f) * 1.9f, 0.15f), Solid(t => Color.Lerp(Thick(t), t.Accent, 0.28f) * 1.9f, 0.15f)
            };
            glint = Shine(t => Color.Lerp(t.Accent, Color.Lerp(t.Rock, Color.white, 0.6f), 0.4f) * 0.8f);
            call = Shine(t => t.Accent * 1.1f);
            faint = Shine(t => Color.Lerp(t.Rock, t.Accent, 0.6f) * 0.6f);
            fire = Shine(t => Color.Lerp(t.Accent, new Color(1f, 0.4f, 0.08f), 0.8f) * 1.15f);
            hot = Shine(t => Color.Lerp(t.Accent, new Color(1f, 0.93f, 0.75f), 0.7f) * 1.5f);
            soot = Solid(t => Color.Lerp(t.Background, t.Rock, 0.16f), 0.1f, Surface.Rock, 12f);
            hull = Solid(t => Color.Lerp(t.Rock, new Color(0.78f, 0.82f, 0.88f), 0.75f) * 1.5f, 0.15f, Surface.Plate, 6f);
            trim = Solid(t => Color.Lerp(t.Accent, new Color(0.75f, 0.2f, 0.12f), 0.7f) * 1.5f, 0.15f);
            glass = Shine(t => Color.Lerp(t.Accent, Color.white, 0.5f) * 0.8f);

            Gallery();
            for (int i = 0; i < 44; i++) Drip(i);
            for (int i = 0; i < 12; i++) Pour(i);
            for (int i = 0; i < 16; i++) Fall(i);
            for (int i = 0; i < 4; i++) Ship(i);
            // Two strings wound together down the lane, and a fainter, older one the other way outside them.
            Chain(0f, 17f, 1f, 84, 2f, call);
            Chain(Mathf.PI, 17f, 1f, 84, 2f, call);
            Chain(1.2f, 20f, -1f, 60, 2.7f, faint);
            Drop();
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
            Loft("Honey", Period, Rows, r =>
            {
                var p = new Vector2[Edges + 1];
                for (int i = 0; i <= Edges; i++)
                {
                    float a = (i % Edges) * Tunnel.TwoPi / Edges;
                    p[i] = Around(a, Wall(a, r * step), 0f);
                }
                return p;
            }, honey, (r, e) =>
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
            }, honey, (r, e) =>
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

        Material[] Syrup => new[] { honey[1], honey[2], honey[3], glint };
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

        /// <summary>A stream that reached the pool, and the rope of it folded in coils where it landed.</summary>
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

        static Vector2[] Tear(float size, float tall)
        {
            // Round below, drawn up to a point.
            var p = new Vector2[10];
            for (int k = 0; k < 10; k++)
            {
                float u = k / 9f, a = u * Mathf.PI;
                p[k] = new Vector2(size * Mathf.Sin(a) * Mathf.Pow(Mathf.Cos(a * 0.5f), 1.1f) * 1.25f, -size * 0.8f + (size + tall) * Mathf.Pow(u, 1.45f));
            }
            p[0].x = p[9].x = 0f;
            return p;
        }

        void Fall(int i)
        {
            Transform d = Node("Falling", Vector3.zero);
            float size = 0.55f + 0.75f * Hash(i, 5), a = Mathf.PI * 0.5f + (Hash(i, 6) - 0.5f) * 4.2f;
            Turned(d, Syrup, Tear(size, size * 2.6f), 8, (r, s) => s == 5 && r > 1 && r < 7 ? 3 : r < 3 ? 2 : r < 6 ? 1 + s % 2 : 1);
            Vector3 at = Around(a, 17f + 4f * Hash(i, 7), Back + (i + Hash(i, 8)) * Span / 16f);
            falling.Add(Aim(Stream(d, at)));
            rest.Add(at.y);
        }

        // ---------------------------------------------------------------- the calls

        void Chain(float from, float radius, float hand, int count, float size, Material mat)
        {
            for (int i = 0; i < count; i++)
            {
                float z = (i + 0.5f) * Span / count, a = from + hand * z / Period * Tunnel.TwoPi;
                // The old string has lost the ones that hung in front of the ships.
                if (mat == faint && Hump(z, Mathf.Cos(a) > 0f ? 25f : 80f, 13f) > 0.45f) continue;
                Transform h = Node("Call", Vector3.zero);
                MeshKit.Child(h, "Hoop", Rim(), mat, Vector3.zero, Vector3.zero);
                var along = new Vector3(-Mathf.Sin(a) * hand * Tunnel.TwoPi * radius / Period, Mathf.Cos(a) * hand * Tunnel.TwoPi * radius / Period, 1f);
                hoops.Add(new Hoop { It = Stream(h, Around(a, radius, Back + z)), Roll = i * 17f, Size = size, Along = along, Beat = (float)i / count });
            }
        }

        Mesh rim;
        /// <summary>One hoop: a thin round band with a gap in it, tapering to a point either side of the gap.</summary>
        Mesh Rim()
        {
            if (rim != null) return rim;
            var k = new MeshKit();
            const int n = 22;
            const float sweep = 5.5f;
            for (int i = 0; i < n; i++)
            {
                float a = i * sweep / n, b = (i + 1) * sweep / n, ta = Thick(i), tb = Thick(i + 1);
                for (int e = 0; e < 4; e++)
                {
                    float p = e * Mathf.PI * 0.5f, q = p + Mathf.PI * 0.5f, m = p + Mathf.PI * 0.25f, mid = (a + b) * 0.5f;
                    k.Quad(P(a, p, ta), P(a, q, ta), P(b, q, tb), P(b, p, tb), new Vector3(Mathf.Cos(mid) * Mathf.Cos(m), Mathf.Sin(mid) * Mathf.Cos(m), Mathf.Sin(m)));
                }
            }
            return rim = k.Build("call");
            float Thick(int i) => 0.012f + 0.085f * Mathf.Sqrt(Mathf.Clamp01(Mathf.Min(i, n - i) / 3f));
            Vector3 P(float a, float p, float t) => Around(a, 1f + Mathf.Cos(p) * t, Mathf.Sin(p) * t);
        }

        // ---------------------------------------------------------------- the ships

        void Ship(int i)
        {
            float side = i % 2 == 0 ? 1f : -1f, z = i % 2 == 0 ? 25f : 80f;
            bool freighter = i == 1 || i == 2;
            Transform s = Node("Wreck", Vector3.zero);
            var w = new Wreck { Nose = Joint(s, Vector3.zero), Tail = Joint(s, Vector3.zero), Fire = Joint(s, Vector3.zero), Bits = Joint(s, Vector3.zero), Phase = i * 0.7f };
            if (freighter) Freighter(w.Nose, w.Tail); else Racer(w.Nose, w.Tail);
            Burst(w.Fire, i);
            for (int k = 0; k < 26; k++)
            {
                // Plates and rivets on their way out, going nowhere.
                Vector3 d = Ball(k, 26);
                d.z *= 0.6f;
                float far = 3f + 2.6f * Hash(k, 11 + i);
                Transform b = k % 4 == 0 ? Part(w.Bits, "Shard", MeshKit.Octa(1f, 1f, 1f), glint, d * far, Vector3.zero, new Vector3(0.09f, 0.09f, 0.7f))
                                         : Block(w.Bits, k % 3 == 0 ? trim : hull, d * far, new Vector3(0.3f + 0.7f * Hash(k, 12), 0.12f, 0.25f + 0.5f * Hash(k, 13)));
                b.localRotation = k % 4 == 0 ? Quaternion.LookRotation(d) : Quaternion.Euler(Hash(k, 14) * 360f, Hash(k, 15) * 360f, Hash(k, 16) * 360f);
            }
            Weld(w.Nose); Weld(w.Tail); Weld(w.Fire); Weld(w.Bits);
            s.localScale = Vector3.one * 1.25f;
            // Nose toward you and a little in, so you can see who is flying it.
            s.localRotation = Quaternion.Euler(-6f, 180f + side * 38f, side * 10f);
            w.It = Aim(Stream(s, new Vector3(side * 23.5f, i < 2 ? 1.5f : -2.5f, Back + z + (i < 2 ? 0f : Period))));
            wrecks.Add(w);
        }

        static Vector3 Ball(int k, int n)
        {
            float y = 1f - (k + 0.5f) * 2f / n, r = Mathf.Sqrt(1f - y * y), a = k * 2.39996f;
            return new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r);
        }

        void Burst(Transform f, int seed)
        {
            Lump(f, hot, Vector3.zero, Vector3.one * 1.25f, seed, 0.2f);
            const int n = 34;
            for (int k = 0; k < n; k++)
            {
                Vector3 d = Ball(k, n);
                // Flat across the break: it is coming out between the halves.
                d = new Vector3(d.x, d.y, d.z * 0.45f).normalized;
                float len = 2f + 2.6f * Hash(k, seed);
                Spire(f, k % 3 == 0 ? hot : fire, d * 0.5f, new Vector3(0.55f, len, 0.55f), default, 5).localRotation = Quaternion.FromToRotation(Vector3.up, d);
                if (k % 4 == 1) Lump(f, soot, d * (len * 0.8f + 0.5f), Vector3.one * (0.5f + 0.5f * Hash(k, seed + 7)), k % 5, 0.25f);
            }
        }

        /// <summary>Someone in a helmet with a mug, looking where they are going, and not behind them.</summary>
        void Pilot(Transform p, Vector3 seat)
        {
            Transform q = Joint(p, seat);
            q.localScale = Vector3.one * 1.35f;
            Lump(q, trim, new Vector3(0f, 0.1f, 0f), new Vector3(0.62f, 0.6f, 0.45f));
            Lump(q, hull, new Vector3(0f, 0.95f, 0f), Vector3.one * 0.56f, 0, 0f, 2);
            Lump(q, soot, new Vector3(0f, 0.95f, 0.2f), new Vector3(0.44f, 0.32f, 0.42f));
            for (int s = -1; s <= 1; s += 2) Lump(q, glass, new Vector3(s * 0.16f, 0.99f, 0.56f), new Vector3(0.07f, 0.1f, 0.06f));
            Beam(q, trim, new Vector3(0.55f, 0.3f, 0.1f), new Vector3(0.6f, 0.5f, 0.75f), 0.24f, 0.24f);
            Block(q, glint, new Vector3(0.5f, 0.68f, 0.85f), new Vector3(0.3f, 0.34f, 0.3f));
        }

        void Racer(Transform nose, Transform tail)
        {
            Transform front = Joint(nose, new Vector3(0f, 0f, 1.5f));
            front.localRotation = Quaternion.Euler(90f, 0f, 0f);
            Turned(front, new[] { hull, trim, soot }, new[] { new Vector2(0f, 0.3f), new Vector2(1.3f, -0.2f), new Vector2(1.45f, 1.2f), new Vector2(1.15f, 3f), new Vector2(0.75f, 4.4f), new Vector2(0f, 6f) }, 8, (r, s) => r == 0 ? 2 : r == 3 ? 1 : 0);
            Block(nose, soot, new Vector3(0f, 1.15f, 3f), new Vector3(1.5f, 0.7f, 1.9f));
            Pilot(nose, new Vector3(0f, 1.6f, 2.8f));
            // The windscreen's frame.
            for (int s = -1; s <= 1; s += 2) Beam(nose, glass, new Vector3(s * 0.75f, 1.4f, 3.9f), new Vector3(s * 0.5f, 2.2f, 3.6f), 0.08f, 0.08f);
            Beam(nose, glass, new Vector3(-0.5f, 2.2f, 3.6f), new Vector3(0.5f, 2.2f, 3.6f), 0.08f, 0.08f);

            Transform back = Joint(tail, new Vector3(0f, 0f, -1.5f));
            back.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            Turned(back, new[] { hull, trim, soot }, new[] { new Vector2(0f, 0.3f), new Vector2(1.35f, -0.2f), new Vector2(1.4f, 1.5f), new Vector2(1f, 2.8f), new Vector2(1.25f, 3.6f), new Vector2(0f, 3.1f) }, 8, (r, s) => r == 0 || r == 4 ? 2 : r == 2 ? 1 : 0);
            for (int s = -1; s <= 1; s += 2)
            {
                Block(tail, hull, new Vector3(s * 2.6f, 0f, -2.6f), new Vector3(3f, 0.2f, 1.5f), new Vector3(0f, s * 24f, s * 8f));
                Block(tail, trim, new Vector3(s * 4f, 0.3f, -3.2f), new Vector3(0.22f, 1.2f, 1.7f));
            }
            Block(tail, trim, new Vector3(0f, 1.9f, -3.4f), new Vector3(0.2f, 1.8f, 1.4f), new Vector3(-24f, 0f, 0f));
        }

        void Freighter(Transform nose, Transform tail)
        {
            // A square cab in front, a frame of crates behind.
            Block(nose, hull, new Vector3(0f, -0.4f, 2.9f), new Vector3(3f, 1.7f, 3f));
            Block(nose, trim, new Vector3(0f, -0.9f, 4.55f), new Vector3(3.2f, 0.6f, 0.5f));
            Block(nose, soot, new Vector3(0f, 0.5f, 2.9f), new Vector3(2.5f, 0.3f, 2.4f));
            Block(nose, hull, new Vector3(0f, 2.55f, 2.6f), new Vector3(2.9f, 0.3f, 2.8f));
            Block(nose, trim, new Vector3(0f, 2.85f, 2.4f), new Vector3(1.6f, 0.35f, 1f));
            for (int s = -1; s <= 1; s += 2)
            {
                for (int d = -1; d <= 1; d += 2) Block(nose, hull, new Vector3(s * 1.3f, 1.5f, 2.7f + d * 1.2f), new Vector3(0.2f, 1.9f, 0.2f));
                Block(nose, glass, new Vector3(s * 1.1f, -0.2f, 4.45f), new Vector3(0.5f, 0.35f, 0.12f));
            }
            Pilot(nose, new Vector3(0f, 0.9f, 3f));
            for (int s = -1; s <= 1; s += 2) Block(tail, soot, new Vector3(s * 0.9f, -1.1f, -3.7f), new Vector3(0.4f, 0.5f, 5f));
            for (int k = 0; k < 6; k++)
                Block(tail, k % 3 == 0 ? trim : k % 3 == 1 ? hull : honey[2], new Vector3((k % 2 - 0.5f) * 1.75f, 0.1f + (k == 5 ? 0.9f : 0f), -2f - k / 2 * 1.75f), new Vector3(1.6f, 1.6f, 1.6f), new Vector3(k == 5 ? 25f : 0f, k == 1 ? 14f : 0f, k == 5 ? 20f : 0f));
            Block(tail, hull, new Vector3(0f, -0.2f, -6.7f), new Vector3(3.2f, 2.2f, 0.9f));
        }

        // ---------------------------------------------------------------- the horizon

        void Drop()
        {
            Material skin = Distant(t => Color.Lerp(t.Fog, t.Rock, 0.55f)), body = Distant(t => Color.Lerp(t.Rock, t.Accent, 0.1f) * 0.9f), heart = Distant(t => Color.Lerp(t.Rock, t.Accent, 0.45f)),
                     light = Distant(t => Color.Lerp(t.Accent, Color.white, 0.3f)), dark = Distant(t => Color.Lerp(t.Background, t.Rock, 0.22f));
            drop = Node("Great Drop", Vector3.zero);
            // Glass by layers: a dark skin, the body, and the light gathered low down inside it.
            Leaf(skin, 19f, 58f, 0f, 0f, 0f);
            Leaf(body, 17.2f, 52f, 0f, 0f, -1f);
            Leaf(heart, 12.5f, 27f, 1.5f, -2.4f, -2f);
            Leaf(light, 5.6f, 2.5f, 3f, -7.5f, -3f);
            // The long highlight down one shoulder, a point at each end.
            var k = new MeshKit();
            for (int i = 0; i < 14; i++)
            {
                Vector3 a = S(i / 14f, -1f), b = S(i / 14f, 1f), c = S((i + 1) / 14f, 1f), d = S((i + 1) / 14f, -1f);
                k.Quad(a, b, c, d, Vector3.back);
            }
            MeshKit.Child(drop, "Highlight", k.Build("highlight"), light, Vector3.zero, Vector3.zero);
            for (int i = 0; i < 9; i++) Part(drop, "Bubble", MeshKit.Prism(10, 1f, 0.05f), i % 3 == 0 ? light : skin, new Vector3((Hash(i, 21) - 0.5f) * 17f, -9f + 20f * Hash(i, 22), -3.4f), Vector3.zero, Vector3.one * (0.35f + 0.7f * Hash(i, 23)));
            Weld(drop);

            // Something got caught in it a very long time ago, with all its sails up.
            caught = Joint(drop, new Vector3(-1f, 1f, -4f));
            var hullLine = new MeshKit();
            hullLine.Quad(new Vector3(-5.5f, 0.4f, 0f), new Vector3(6.4f, 0.9f, 0f), new Vector3(4f, -1.8f, 0f), new Vector3(-4f, -1.8f, 0f), Vector3.back);
            for (int m = 0; m < 3; m++)
            {
                float x = -3.2f + m * 3.3f, h = m == 1 ? 8.5f : 6.8f;
                hullLine.Quad(new Vector3(x - 0.14f, 0f, 0f), new Vector3(x + 0.14f, 0f, 0f), new Vector3(x + 0.05f, h, 0f), new Vector3(x - 0.05f, h, 0f), Vector3.back);
                for (int j = 0; j < 2; j++)
                {
                    float y = 1.2f + j * h * 0.42f, w = 1.45f - j * 0.4f, up = h * 0.36f;
                    hullLine.Quad(new Vector3(x - w, y, 0f), new Vector3(x + w * 1.15f, y + 0.2f, 0f), new Vector3(x + w * 0.8f, y + up, 0f), new Vector3(x - w * 0.8f, y + up, 0f), Vector3.back);
                }
            }
            hullLine.Tri(new Vector3(4.2f, 5.4f, 0f), new Vector3(8.4f, 1.6f, 0f), new Vector3(4.7f, 1.3f, 0f), Vector3.back);
            MeshKit.Child(caught, "Caught", hullLine.Build("caught"), dark, Vector3.zero, Vector3.zero);

            Vector3 S(float u, float edge)
            {
                float a = Mathf.Lerp(-0.5f, 1.15f, u), r = 14.2f - 5.5f * Mathf.Clamp01(a);
                return new Vector3(-Mathf.Cos(a) * r + edge * 0.75f * Mathf.Sin(u * Mathf.PI), -4f + Mathf.Sin(a) * 19f, -3.2f);
            }
            void Leaf(Material m, float size, float tall, float x, float y, float z)
            {
                Vector2[] line = Tear(size, tall);
                var leaf = new MeshKit();
                for (int i = 0; i + 1 < line.Length; i++)
                    for (int j = 0; j < 4; j++)
                    {
                        // Finer than the outline, so its shoulders are round.
                        Vector2 p = Fine(i + j * 0.25f), q = Fine(i + (j + 1) * 0.25f);
                        leaf.Quad(new Vector3(x - p.x, y + p.y, z), new Vector3(x + p.x, y + p.y, z), new Vector3(x + q.x, y + q.y, z), new Vector3(x - q.x, y + q.y, z), Vector3.back);
                    }
                MeshKit.Child(drop, "Leaf", leaf.Build("leaf"), m, Vector3.zero, Vector3.zero);
                Vector2 Fine(float at)
                {
                    float u = Mathf.Clamp01(at / 9f), a = u * Mathf.PI;
                    return new Vector2(Mathf.Max(0.02f, size * Mathf.Sin(a) * Mathf.Pow(Mathf.Max(0f, Mathf.Cos(a * 0.5f)), 1.1f) * 1.25f), -size * 0.8f + (size + tall) * Mathf.Pow(u, 1.45f));
                }
            }
        }

        // ---------------------------------------------------------------- motion

        protected override void Live(float dt, float speed)
        {
            foreach (Hoop h in hoops)
            {
                // A ring goes down the line, hoop to hoop, toward you.
                float p = Mathf.Repeat(h.Beat * 4f + Clock * 0.55f, 1f), ring = Mathf.Exp(-p * 9f) * Mathf.Clamp01(p * 30f);
                h.It.T.localRotation = Quaternion.LookRotation(h.Along + Heading(h.It.Pos.z) / 6f - Vector3.forward) * Quaternion.Euler(0f, 0f, h.Roll + Clock * 14f);
                h.It.T.localScale = Vector3.one * h.Size * (0.82f + 0.32f * ring);
            }
            for (int i = 0; i < drips.Count; i++) drips[i].T.localScale = new Vector3(1f, 0.96f + 0.04f * Mathf.Sin(Clock * 0.6f + i * 1.3f), 1f);
            // Falling, technically.
            for (int i = 0; i < falling.Count; i++) falling[i].Pos.y = rest[i] - 0.6f * Mathf.Sin(Clock * 0.35f + i);
            foreach (Wreck w in wrecks)
            {
                // It gets a little further on in the time it takes you to go by.
                float on = Ease(130f, 0f, w.It.Pos.z);
                w.Fire.localScale = Vector3.one * (Mathf.Lerp(0.82f, 1.12f, on) + 0.015f * Mathf.Sin(Clock * 2f + w.Phase));
                w.Bits.localScale = Vector3.one * Mathf.Lerp(0.75f, 1.1f, on);
                w.Bits.localRotation = Quaternion.Euler(0f, 0f, on * 14f);
                w.Nose.localPosition = new Vector3(0f, 0f, on * 0.5f);
                w.Tail.localPosition = new Vector3(0f, 0f, -on * 0.7f);
                w.Tail.localRotation = Quaternion.Euler(on * -9f, 0f, on * 7f);
            }
            Horizon(drop, FarOff);
            // Forever about to let go.
            float sag = Mathf.Sin(Clock * 0.5f);
            drop.localPosition += new Vector3(0f, 1f - sag * 0.8f, 0f);
            drop.localScale = new Vector3(1f - sag * 0.02f, 1f + sag * 0.03f, 1f);
            drop.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(Clock * 0.3f) * 1.5f);
            caught.localRotation = Quaternion.Euler(0f, 0f, 9f + Mathf.Sin(Clock * 0.23f) * 5f);
        }
    }
}
