using System;
using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// What the land places of acts 3, 5 and 6 build with (RSG-T272): rock that broke, columns, masonry, dust and light. What stands by
    /// the lane is modelled about the rail's own middle and pressed back out of it, so that none of it can come nearer than it may.
    /// </summary>
    public abstract class LandPlace : StagePlace
    {
        protected const float Room = 14f, Half = Span * 0.5f;

        sealed class Ray { public Item It; public MeshRenderer R; public District Of; public Func<Theme, Color> Mix; public float Strength, Pace, Late; }
        readonly List<Ray> rays = new List<Ray>();
        readonly List<(Item It, float Pace, float Late)> whirls = new List<(Item, float, float)>();

        protected sealed override void Moving(float dt)
        {
            foreach (var w in whirls) if (w.It.T.gameObject.activeSelf) w.It.T.localRotation = Quaternion.Euler(0f, 0f, w.Late + Clock * w.Pace);
            foreach (Ray r in rays)
            {
                if (!r.It.T.gameObject.activeSelf) continue;
                float z = r.It.Pos.z, k = Mathf.Clamp01((z + 4f) / 22f) * Mathf.Clamp01((165f - z) / 60f) * (1f + 0.22f * Mathf.Sin(Clock * r.Pace + r.Late));
                Color c = r.Mix(r.Of.Seen) * (r.Strength * k);
                c.a = r.Strength * k;
                Look.Fade(r.R, c, Color.black, 0.999f);
            }
            Stir(dt);
        }
        /// <summary>What a stage moves besides.</summary>
        protected virtual void Stir(float dt) { }

        static Material shine, murk;

        /// <summary>A soft card beside the lane: light that adds, or cloud that hides. It comes up out of nothing and thins away near you.</summary>
        protected void Card(bool light, int card, Vector3 at, Vector3 euler, Vector2 size, float strength, Func<Theme, Color> mix, float pace = 0.5f)
        {
            if (shine == null) { shine = Look.Halo(Color.white, 1f); murk = Look.Cloud(Color.white, false); }
            Transform t = Part(transform, light ? "Light" : "Murk", light ? Look.HaloCard : Look.CloudCard(card), light ? shine : murk, Vector3.zero, euler, new Vector3(size.x, size.y, 1f));
            rays.Add(new Ray { It = Stream(t, new Vector3(at.x, at.y, Back + at.z)), R = t.GetComponent<MeshRenderer>(), Of = Making, Mix = mix, Strength = strength, Pace = pace, Late = card * 2.4f });
        }

        /// <summary>Ash, sand or sparks on the wind: rings of small flecks well out from the lane, turning slowly about it.</summary>
        protected void Flecks(Material m, int rings, int each, float size, float near, float far, float pace, float stretch = 1f)
        {
            var made = new Mesh[3];
            for (int k = 0; k < 3; k++)
            {
                var s = new Sculpt();
                for (int i = 0; i < each; i++)
                {
                    float a = (i + Hash(i, k + 900)) * Tunnel.TwoPi / each, r = Mathf.Lerp(near, far, Hash(i, k + 903)), one = size * (0.5f + Hash(i, k + 906));
                    s.Lump(Around(a, r, (Hash(i, k + 909) - 0.5f) * Span / rings), new Vector3(one, one * 0.6f, one * stretch), Quaternion.Euler(0f, 0f, 360f * Hash(i, k + 912)), 0f, 4, 2);
                }
                made[k] = s.Done("flecks");
            }
            for (int i = 0; i < rings; i++)
            {
                Transform t = Node("Flecks", Vector3.zero);
                Part(t, "Flecks", made[i % 3], m, Vector3.zero, Vector3.zero, Vector3.one);
                whirls.Add((Stream(t, new Vector3(0f, 0f, Back + (i + 0.5f) * Span / rings)), pace * (0.7f + 0.6f * Hash(i, 915)), 360f * Hash(i, 916)));
            }
        }

        // ---------------------------------------------------------------- colour

        /// <summary>A run of tones of one stuff, darkest first.</summary>
        protected Material[] Run(int n, float dark, float pale, Surface? surface, float tile, Func<Theme, Color> mix, float glow = 0.1f)
        {
            var m = new Material[n];
            for (int i = 0; i < n; i++) { float k = Mathf.Lerp(dark, pale, i / (n - 1f)); m[i] = Solid(t => mix(t) * k, glow, surface, tile); }
            return m;
        }

        /// <summary>Tones for a landmark, from what the haze has nearly taken to what the light falls on.</summary>
        protected Material[] Hazes(Func<Theme, Color> lit, float most = 0.85f, float least = 0.35f)
        {
            var m = new Material[6];
            for (int i = 0; i < 6; i++) { float u = i / 5f; m[i] = Distant(t => u == 0f ? Color.Lerp(t.Background, t.Fog, least) : Color.Lerp(t.Fog, lit(t), most * Mathf.Pow(u, 1.4f))); }
            return m;
        }

        // ---------------------------------------------------------------- standing things

        /// <summary>Move whatever comes nearer to the lane's middle than it may straight out to where it may.</summary>
        protected static Mesh Press(Mesh m, float room = Room)
        {
            Vector3[] v = m.vertices;
            bool any = false;
            for (int i = 0; i < v.Length; i++)
            {
                float r = Mathf.Sqrt(v[i].x * v[i].x + v[i].y * v[i].y);
                if (r >= room) continue;
                if (r < 0.01f) v[i].y = -room; else { v[i].x *= room / r; v[i].y *= room / r; }
                any = true;
            }
            if (!any) return m;
            m.vertices = v;
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }

        /// <summary>Finish a thing modelled about the rail's middle.</summary>
        protected static Mesh[] Cast(string name, bool round, params Sculpt[] parts)
        {
            var m = new Mesh[parts.Length];
            for (int i = 0; i < m.Length; i++) { m[i] = Press(parts[i].Done(name)); if (round && m[i].vertexCount > 0) Smooth(0.55f, m[i]); }
            return m;
        }

        protected static Sculpt[] Sculpts(int n) { var s = new Sculpt[n]; for (int i = 0; i < n; i++) s[i] = new Sculpt(); return s; }

        /// <summary>Stand one along the rail, z from the start of a Span; turned about the rail's middle, or right about for the other side.</summary>
        protected Item Set(string name, Mesh[] shape, Material[] of, float z, float roll = 0f, bool about = false)
        {
            Transform t = Node(name, Vector3.zero);
            for (int i = 0; i < shape.Length; i++) if (shape[i] != null && shape[i].vertexCount > 0) Part(t, name, shape[i], of[i], Vector3.zero, Vector3.zero, Vector3.one);
            t.localRotation = Quaternion.Euler(0f, 0f, roll) * Quaternion.Euler(0f, about ? 180f : 0f, 0f);
            return Stand(t, 0f, 0f, Back + z);
        }

        /// <summary>A long surface; round wears its edges.</summary>
        protected void Sweep(string name, float period, int rows, Func<float, Vector2[]> outline, Material[] of, Func<int, int, int> tone, float side, bool round = true)
        {
            Length[] made = Loft(name, period, rows, r => outline(r * period / rows), of, tone, side);
            if (!round) return;
            var m = new Mesh[made.Length];
            for (int i = 0; i < m.Length; i++) m[i] = made[i].Mesh;
            Smooth(m);
        }

        /// <summary>The way round once in a period, for whatever has to join up with itself.</summary>
        protected static float Round(float z, float period = Half) => z / period * Tunnel.TwoPi;

        /// <summary>A gate through a mass; more can be put on it.</summary>
        protected Transform Hole(string name, Material[] tones, Func<float, float, float> inner, Func<float, float> outer, float near, float far, float rough, Func<float, float, int, int> tone, bool round = true)
        {
            Transform g = Node(name, Vector3.zero);
            var some = new List<Mesh>();
            Mesh[] m = Bore((a, u) => Mathf.Max(14.3f, inner(a, u)), outer, near, far, 52, rough, tones.Length, tone);
            foreach (Mesh one in m) if (one != null) some.Add(one);
            if (round) Smooth(some.ToArray());
            for (int i = 0; i < m.Length; i++) if (m[i] != null) MeshKit.Child(g, name, m[i], tones[i], Vector3.zero, Vector3.zero);
            return g;
        }
        protected static void On(Transform g, Material m, Sculpt s, bool round = false)
        {
            Mesh made = Press(s.Done(g.name), 14.3f);
            if (round) Smooth(0.55f, made);
            if (made.vertexCount > 0) MeshKit.Child(g, g.name, made, m, Vector3.zero, Vector3.zero);
        }

        // ---------------------------------------------------------------- stone

        /// <summary>Six-sided columns packed as they grow. top gives how high the one at (x, z) stands, NaN for none; they lean by lean for each unit up.</summary>
        protected static void Pipes(Sculpt[] tones, Vector3 at, float size, int across, float foot, Func<float, float, float> top, int seed, Vector3 lean = default)
        {
            for (int q = -across; q <= across; q++)
                for (int r = -across; r <= across; r++)
                {
                    if (Mathf.Abs(q + r) > across) continue;
                    float x = 1.5f * q * size, z = Mathf.Sqrt(3f) * (r + q * 0.5f) * size, h = top(x, z);
                    if (float.IsNaN(h) || h <= foot) continue;
                    Vector3 P(float y) => at + new Vector3(x, y, z) + lean * (y - foot);
                    float crack = Mathf.Lerp(foot, h, 0.55f + 0.3f * Hash(q * 7 + seed, r * 3)), wide = size * 0.97f;
                    Vector3 off = new Vector3(Hash(q, r + seed) - 0.5f, 0f, Hash(r, q + seed) - 0.5f) * size * 0.2f;
                    Sculpt s = tones[(int)(Hash(q * 5 + seed, r * 11) * tones.Length * 0.999f)];
                    s.Tube(new[] { P(foot), P(crack) }, new[] { wide, wide }, 6);
                    s.Tube(new[] { P(crack) + off, P(h) + off }, new[] { wide * 0.94f, wide * 0.92f }, 6);
                }
        }

        /// <summary>A block worked square and since worn: its corners are off and no face is quite true.</summary>
        protected static void Ashlar(Sculpt s, Vector3 c, Vector3 size, Quaternion q, int seed)
        {
            Vector3 h = size * 0.5f;
            float cut = Mathf.Min(h.x, Mathf.Min(h.y, h.z)) * 0.22f;
            var ring = new Vector3[4][];
            for (int l = 0; l < 4; l++)
            {
                float y = l == 0 ? -h.y : l == 1 ? -h.y + cut : l == 2 ? h.y - cut : h.y, inset = l == 0 || l == 3 ? cut : 0f;
                ring[l] = new Vector3[8];
                for (int k = 0; k < 8; k++)
                {
                    float sx = k < 2 || k > 5 ? 1f : -1f, sz = k < 4 ? 1f : -1f;
                    bool along = k % 4 == 0 || k % 4 == 3;
                    ring[l][k] = c + q * new Vector3(sx * (h.x - inset - (along ? 0f : cut)), y + cut * 0.5f * (Hash(k / 2 + seed, l / 2) - 0.5f), sz * (h.z - inset - (along ? cut : 0f)));
                }
            }
            for (int k = 0; k < 8; k++)
                for (int l = 0; l < 3; l++)
                {
                    int m = (k + 1) % 8;
                    s.Face(ring[l][k], ring[l][m], ring[l + 1][m], ring[l + 1][k], (ring[l][k] + ring[l][m] + ring[l + 1][m] + ring[l + 1][k]) * 0.25f - c);
                }
            for (int l = 0; l < 4; l += 3)
            {
                Vector3[] f = ring[l];
                Vector3 way = q * (l == 0 ? Vector3.down : Vector3.up);
                s.Face(f[0], f[1], f[2], f[3], way).Face(f[0], f[3], f[4], f[7], way).Face(f[4], f[5], f[6], f[7], way);
            }
        }

        /// <summary>
        /// A wall of living rock from foot to foot along a line, u 0 to 1 along it: how high it stands and how thick. Its faces are
        /// broken in ledges and its top in teeth. The last of tones is for its ledges and its top, the second for the rest.
        /// </summary>
        protected static void Fin(Sculpt[] tones, Func<float, Vector3> foot, Func<float, float> top, Func<float, float> thick, int along, int up, int seed, float rough = 1f)
        {
            Vector3 P(int i, int j, int face)
            {
                float u = i / (float)along, v = j / (float)up, high = top(u) + (Hash(i, seed + 3) - 0.5f) * 3f * rough;
                Vector3 at = foot(u), way = (foot(Mathf.Min(1f, u + 0.02f)) - foot(Mathf.Max(0f, u - 0.02f))).normalized, over = new Vector3(-way.z, 0f, way.x);
                float worn = Mathf.PerlinNoise(u * along * 0.33f + seed * 7.1f + face * 9f, v * up * 0.62f + seed) * 2f - 1f, ledge = Hash(j * 3 + seed, face + 5) - 0.5f;
                float half = thick(u) * (0.62f - 0.3f * v) + (worn * 1.5f + ledge * 1.1f) * rough;
                if (i == 0 || i == along) half = Mathf.Min(half, 0.3f);
                return at + Vector3.up * Mathf.Max(0f, high - at.y) * v + over * (face * Mathf.Max(0.3f, half)) + way * (0.9f * rough * (Hash(i * 5 + face, j * 7 + seed) - 0.5f));
            }
            for (int i = 0; i < along; i++)
            {
                for (int face = -1; face <= 1; face += 2)
                    for (int j = 0; j < up; j++)
                    {
                        Vector3 a = P(i, j, face), b = P(i + 1, j, face), c = P(i + 1, j + 1, face), d = P(i, j + 1, face), other = (P(i, j, -face) + P(i + 1, j + 1, -face)) * 0.5f, way = (a + c) * 0.5f - other;
                        Vector3 n = Vector3.Cross(c - a, d - b).normalized;
                        if (Vector3.Dot(n, way) < 0f) n = -n;
                        s(n.y > 0.4f ? tones.Length - 1 : 1 % tones.Length).Face(a, b, c, d, way);
                    }
                s(tones.Length - 1).Face(P(i, up, -1), P(i + 1, up, -1), P(i + 1, up, 1), P(i, up, 1), Vector3.up);
            }
            Sculpt s(int k) => tones[k];
        }

        /// <summary>A plate, of crust or of glass: a broken many-sided slab, tipped a little.</summary>
        protected static void Slab(Sculpt s, Vector3 at, float wide, float thick, int seed)
        {
            const int n = 7;
            Quaternion q = Quaternion.Euler(7f * (Hash(seed, 3) - 0.5f) * thick, 0f, 7f * (Hash(seed, 4) - 0.5f) * thick);
            Vector3 P(int k, float y, float k2) { k %= n; float a = (k + 0.5f * Hash(seed, k + 8)) * Tunnel.TwoPi / n, r = wide * (0.72f + 0.36f * Hash(seed, k + 16)) * k2; return at + q * new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r); }
            Vector3 up = at + q * new Vector3(0f, thick * 1.12f, 0f);
            for (int k = 0; k < n; k++)
            {
                Vector3 a = P(k, 0f, 1.05f), b = P(k + 1, 0f, 1.05f), c = P(k + 1, thick, 0.9f), d = P(k, thick, 0.9f);
                s.Face(a, b, c, d, (a + b) * 0.5f - at);
                Vector3 e = (c + up) * 0.5f, f = (d + up) * 0.5f;
                s.Face(d, c, e, f, Vector3.up);
                if (k % 2 == 0 && k + 1 < n) s.Face(up, f, e, (P(k + 2, thick, 0.9f) + up) * 0.5f, Vector3.up);
                else if (k == n - 1) s.Face(up, f, (f + e) * 0.5f, e, Vector3.up);
            }
        }

        /// <summary>A closed skin over rings of points, from the first level to the last.</summary>
        protected static void Hull(Sculpt s, int levels, int around, Func<int, int, Vector3> at, bool capped = true)
        {
            var mid = new Vector3[levels];
            for (int l = 0; l < levels; l++) { for (int k = 0; k < around; k++) mid[l] += at(l, k); mid[l] /= around; }
            for (int l = 0; l + 1 < levels; l++)
                for (int k = 0; k < around; k++)
                {
                    Vector3 a = at(l, k), b = at(l, (k + 1) % around), c = at(l + 1, (k + 1) % around), d = at(l + 1, k);
                    s.Face(a, b, c, d, (a + b + c + d) * 0.25f - (mid[l] + mid[l + 1]) * 0.5f);
                }
            if (!capped) return;
            for (int e = 0; e < 2; e++)
            {
                int l = e * (levels - 1);
                Vector3 way = e == 0 ? mid[0] - mid[1] : mid[l] - mid[l - 1];
                for (int k = 0; k < around; k += 2) s.Face(at(l, k), at(l, k + 1), at(l, (k + 2) % around), mid[l], way);
            }
        }

        /// <summary>
        /// A tower of storeys: piers at its corners and between its windows, a course of stone at every floor, its windows deep and
        /// dark. s is stone, trim, shadow; it stands on foot and rises along q's up, each storey a little narrower.
        /// </summary>
        protected static void Tower(Sculpt[] s, Vector3 foot, Quaternion q, float wide, float deep, int storeys, float high, int bays, int seed, bool broken = false)
        {
            for (int f = 0; f < storeys; f++)
            {
                float k = Mathf.Pow(0.955f, f), w = wide * k, d = deep * k, y = f * high;
                bool last = broken && f == storeys - 1;
                Vector3 P(float x, float up, float z) => foot + q * new Vector3(x, up, z);
                s[2].Box(P(0f, y + high * (last ? 0.3f : 0.5f), 0f), new Vector3(w - 1.5f, high * (last ? 0.6f : 1f) - 0.1f, d - 1.5f), q);
                for (int side = 0; side < 4; side++)
                {
                    float run = side % 2 == 0 ? w : d, off = (side % 2 == 0 ? d : w) * 0.5f - 0.45f, turn = side < 2 ? 1f : -1f;
                    for (int b = 0; b <= bays; b++)
                    {
                        if (b == bays) continue;        // the next side's corner
                        float at = (b / (float)bays - 0.5f) * (run - 0.9f), tall = high * (last ? 0.25f + 0.9f * Hash(seed + b, side + 7) : 1f) - 0.7f, thick = b == 0 ? 1.7f : 0.8f;
                        Vector3 c = side % 2 == 0 ? new Vector3(at * turn, 0f, off * turn) : new Vector3(off * turn, 0f, -at * turn);
                        s[0].Box(P(c.x, y + tall * 0.5f, c.z), new Vector3(thick, tall, thick), q);
                        if (b > 0 && last) continue;
                        // A sill wall under each window.
                        float mid = ((b + 0.5f) / bays - 0.5f) * (run - 0.9f);
                        Vector3 m = side % 2 == 0 ? new Vector3(mid * turn, 0f, (off - 0.12f) * turn) : new Vector3((off - 0.12f) * turn, 0f, -mid * turn);
                        float sill = high * (0.2f + 0.22f * (Hash(seed + f * 3, 5) < 0.4f ? 1f : 0f));
                        s[0].Box(P(m.x, y + sill * 0.5f, m.z), side % 2 == 0 ? new Vector3(run / bays - 0.3f, sill, 0.5f) : new Vector3(0.5f, sill, run / bays - 0.3f), q);
                    }
                }
                if (!last) s[1].Box(P(0f, y + high - 0.36f, 0f), new Vector3(w + 0.8f, 0.66f, d + 0.8f), q);
            }
        }

        /// <summary>A bell with its crown and its clapper, mouth down, hung at the point given. size is its height.</summary>
        protected static void Bell(Sculpt metal, Sculpt dark, Vector3 hung, float size, Quaternion q)
        {
            Vector2[] line = { new Vector2(0f, -0.12f), new Vector2(0.2f, -0.13f), new Vector2(0.27f, -0.2f), new Vector2(0.3f, -0.36f), new Vector2(0.34f, -0.6f), new Vector2(0.42f, -0.82f), new Vector2(0.54f, -0.97f), new Vector2(0.56f, -1.04f), new Vector2(0.5f, -1.04f), new Vector2(0.38f, -0.84f), new Vector2(0.29f, -0.55f), new Vector2(0.2f, -0.24f) };
            for (int i = 0; i < line.Length; i++) line[i] *= size;
            metal.Lathe(line, 20, hung, q);
            foreach (float at in new[] { 0.36f, 0.66f, 0.9f })
            {
                float r = (at < 0.5f ? 0.305f : at < 0.8f ? 0.365f : 0.485f) * size;
                metal.Lathe(new[] { new Vector2(r, -at * size + 0.02f * size), new Vector2(r + 0.022f * size, -at * size), new Vector2(r, -at * size - 0.02f * size) }, 20, hung, q);
            }
            metal.Tube(new[] { hung, hung + q * new Vector3(0f, -0.13f * size, 0f) }, new[] { 0.06f * size, 0.09f * size }, 8);
            dark.Tube(new[] { hung + q * new Vector3(0f, -0.2f * size, 0f), hung + q * new Vector3(0.05f, -0.85f, 0f) * size, hung + q * new Vector3(0.06f, -1.1f, 0f) * size }, new[] { 0.025f * size, 0.04f * size, 0.085f * size }, 7);
        }

        /// <summary>A robed and hooded figure of stone facing q's -z, high units tall, its hands together before it. cloth, dark (what is under the hood).</summary>
        protected static void Robed(Sculpt cloth, Sculpt dark, Vector3 foot, Quaternion q, float high, int around, int folds, int seed, float bow = 0.5f)
        {
            // By level: height, half width, half depth, how far it bends forward; all in parts of its height.
            float[,] body = { { 0f, 0.2f, 0.16f, 0f }, { 0.05f, 0.185f, 0.145f, 0f }, { 0.3f, 0.155f, 0.12f, 0f }, { 0.52f, 0.14f, 0.105f, 0.005f }, { 0.66f, 0.155f, 0.1f, 0.012f }, { 0.75f, 0.165f, 0.09f, 0.03f }, { 0.79f, 0.12f, 0.075f, 0.03f }, { 0.815f, 0.07f, 0.055f, 0.022f } };
            Vector3 B(int l, int k)
            {
                float a = k % around * Tunnel.TwoPi / around, deep = l < 5 ? 0.075f * (1f - l * 0.13f) : 0.015f, fold = 1f + deep * Mathf.Sin(a * folds + 1.4f * Mathf.Sin(a * 2f + seed) + l * 0.12f);
                return foot + q * (new Vector3(Mathf.Cos(a) * body[l, 1] * fold, body[l, 0], Mathf.Sin(a) * body[l, 2] * fold - body[l, 3] * bow * 2f) * high);
            }
            Hull(cloth, 8, around, B);
            // The hood comes forward over the face to a point, and what is in it is only dark.
            Quaternion nod = q * Quaternion.Euler(-16f * bow - 4f, 0f, 0f);
            Vector3 head = foot + q * (new Vector3(0f, 0.875f, -0.07f * bow - 0.012f) * high);
            float[,] hood = { { 0.075f, 0.035f, 0.02f }, { 0.055f, 0.075f, 0.005f }, { 0.01f, 0.086f, 0f }, { -0.045f, 0.08f, 0f }, { -0.085f, 0.07f, -0.004f } };
            int half = Mathf.Max(8, around / 2);
            Vector3 H(int l, int k)
            {
                float a = k % half * Tunnel.TwoPi / half, up = Mathf.Sin(a), peak = Mathf.Pow(Mathf.Clamp01(up), 3f) * 0.022f;
                return head + nod * (new Vector3(Mathf.Cos(a) * hood[l, 1] * 0.86f, up * hood[l, 1] * 1.2f + hood[l, 2] + peak, hood[l, 0] - (l == 4 ? peak * 1.2f : 0f)) * high);
            }
            Vector3 In(int l, int k) { float a = k % half * Tunnel.TwoPi / half, r = l == 0 ? 0.03f : 0.06f; return head + nod * (new Vector3(Mathf.Cos(a) * r * 0.86f, Mathf.Sin(a) * r * 1.2f, l == 0 ? -0.03f : -0.075f) * high); }
            Hull(cloth, 5, half, H, false);
            Vector3 deepest = head + nod * new Vector3(0f, 0f, -0.028f * high);
            for (int k = 0; k < half; k++)
            {
                Vector3 back = nod * Vector3.back;
                cloth.Face(H(4, k), H(4, k + 1), In(1, k + 1), In(1, k), back);
                dark.Face(In(1, k), In(1, k + 1), In(0, k + 1), In(0, k), deepest - (In(1, k) + In(0, k)) * 0.5f);
                if (k % 2 == 0) dark.Face(In(0, k), In(0, k + 1), In(0, k + 2), deepest, back);
            }
            // Wide sleeves that meet in front.
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 A(float x, float y, float z) => foot + q * (new Vector3(x * side, y, z - 0.03f * bow) * high);
                cloth.Tube(new[] { A(0.14f, 0.745f, -0.01f), A(0.165f, 0.63f, -0.05f), A(0.135f, 0.545f, -0.12f), A(0.055f, 0.55f, -0.17f), A(0.012f, 0.555f, -0.18f) }, new[] { 0.045f * high, 0.052f * high, 0.056f * high, 0.05f * high, 0.036f * high }, 9, 1.15f);
            }
        }

        /// <summary>A branch of glass where lightning went into the ground: crooked, forked again and again.</summary>
        protected static void Branch(Sculpt s, Vector3 at, Vector3 way, float length, float thick, int forks, int seed)
        {
            var p = new Vector3[5];
            var r = new float[5];
            way = way.normalized;
            for (int i = 0; i < 5; i++)
            {
                p[i] = at;
                r[i] = thick * (1f - 0.13f * i) * (forks == 0 && i == 4 ? 0f : 1f);
                at += (way + new Vector3(Hash(seed, i + 1) - 0.5f, 0.35f * (Hash(seed, i + 6) - 0.5f), Hash(seed, i + 11) - 0.5f) * 0.7f) * (length * 0.25f);
            }
            s.Tube(p, r, forks > 1 ? 7 : 5);
            if (forks == 0) return;
            for (int k = 0; k < 2 + seed % 2; k++)
            {
                Vector3 out_ = new Vector3(Hash(seed, k + 21) - 0.5f, 0.1f, Hash(seed, k + 31) - 0.5f).normalized;
                Branch(s, k == 0 ? p[4] : p[2 + k % 2], way * 0.75f + out_ * 0.75f, length * (0.55f + 0.2f * Hash(seed, k + 41)), thick * (k == 0 ? 0.52f : 0.4f), forks - 1, seed * 3 + k + 1);
            }
        }

        /// <summary>A stretch of land as a mesh, its height given over x and z: for landmarks. Lit with Relief.</summary>
        protected static Mesh Land(int nx, int nz, float x0, float x1, float z0, float z1, Func<float, float, float> high)
        {
            var kit = new MeshKit();
            Vector3 P(int i, int j) { float x = Mathf.Lerp(x0, x1, i / (float)nx), z = Mathf.Lerp(z0, z1, j / (float)nz); return new Vector3(x, high(x, z), z); }
            for (int i = 0; i < nx; i++) for (int j = 0; j < nz; j++) kit.Quad(P(i, j), P(i + 1, j), P(i + 1, j + 1), P(i, j + 1), Vector3.up);
            Mesh m = kit.Build("land");
            Smooth(0.2f, m);
            return m;
        }
    }

    /// <summary>
    /// Surfaces the shared images don't have (RSG-T272), worked out once when first asked for: dressed stone, sawn timber with its
    /// grain up or along, glass with what was caught in it, and rock laid down in soft beds. Each tiles, and is a pattern and its bumps as Skins has them.
    /// </summary>
    public static class Grain
    {
        public enum Kind { Stone, Upright, Along, Glass, Bedded }
        const int N = 256;
        static readonly Texture2D[][] made = new Texture2D[5][];

        public static Texture2D[] Of(Kind kind)
        {
            if (made[(int)kind] != null && made[(int)kind][0] != null) return made[(int)kind];
            var shade = new float[N * N];
            var high = new float[N * N];
            float[] cracks = kind == Kind.Stone ? Cracked(3, 110, 0.55f, 0.55f, 11) : kind == Kind.Glass ? Cracked(4, 90, 0.4f, 0.5f, 41) : null;
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float u = (x + 0.5f) / N, v = (y + 0.5f) / N;
                    Vector2 one = kind == Kind.Stone ? Stone(u, v, cracks[y * N + x]) : kind == Kind.Glass ? Glass(u, v, cracks[y * N + x]) : kind == Kind.Bedded ? Bedded(u, v) : kind == Kind.Upright ? Wood(u, v) : Wood(v, u);
                    shade[y * N + x] = one.x;
                    high[y * N + x] = one.y;
                }
            float steep = kind == Kind.Stone ? 5f : kind == Kind.Glass ? 2f : kind == Kind.Bedded ? 10f : 4f;
            var pattern = new Color32[N * N];
            var bumps = new Color32[N * N];
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    byte s = (byte)(Mathf.Clamp01(shade[y * N + x]) * 255f);
                    pattern[y * N + x] = new Color32(s, s, s, 0);
                    float dx = high[y * N + (x + 1) % N] - high[y * N + (x + N - 1) % N], dy = high[(y + 1) % N * N + x] - high[(y + N - 1) % N * N + x];
                    Vector3 n = new Vector3(-dx * steep, -dy * steep, 1f).normalized;
                    bumps[y * N + x] = new Color32((byte)((n.x * 0.5f + 0.5f) * 255f), (byte)((n.y * 0.5f + 0.5f) * 255f), (byte)((n.z * 0.5f + 0.5f) * 255f), 255);
                }
            return made[(int)kind] = new[] { Image(kind + " pattern", pattern, false), Image(kind + " bumps", bumps, true) };
        }

        static Texture2D Image(string name, Color32[] of, bool linear)
        {
            var t = new Texture2D(N, N, TextureFormat.RGBA32, true, linear) { name = name, wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, anisoLevel = 4 };
            t.SetPixels32(of);
            t.Apply(true, true);
            return t;
        }

        static float Spot(int x, int y, int seed) { uint h = (uint)(x * 374761393 + y * 668265263 + seed * 974711); h = (h ^ (h >> 13)) * 1274126177u; return ((h ^ (h >> 16)) & 0xFFFF) / 65535f; }

        /// <summary>Smooth noise, 0 to 1, of this many cells to the tile each way.</summary>
        static float Noise(float u, float v, int across, int up, int seed)
        {
            float x = u * across, y = v * up;
            int i = Mathf.FloorToInt(x), j = Mathf.FloorToInt(y);
            float a = x - i, b = y - j;
            a = a * a * (3f - 2f * a);
            b = b * b * (3f - 2f * b);
            int Lap(int k, int n) => (k % n + n) % n;
            float P(int di, int dj) => Spot(Lap(i + di, across), Lap(j + dj, up), seed);
            return Mathf.Lerp(Mathf.Lerp(P(0, 0), P(1, 0), a), Mathf.Lerp(P(0, 1), P(1, 1), a), b);
        }
        static float Cloudy(float u, float v, int cells, int seed) => 0.5f * Noise(u, v, cells, cells, seed) + 0.3f * Noise(u, v, cells * 2, cells * 2, seed + 1) + 0.2f * Noise(u, v, cells * 4, cells * 4, seed + 2);

        /// <summary>1 along a few cracks that wander, fork and thin out, 0 elsewhere. turn is how crooked they are, thick in points of the image.</summary>
        static float[] Cracked(int count, int steps, float turn, float thick, int seed)
        {
            var on = new float[N * N];
            void Run(float x, float y, float way, int left, float wide, int s)
            {
                for (int i = 0; i < left; i++)
                {
                    if (i % 7 == 0) way += turn * (Spot(i, s, seed) - 0.5f) * 2f;
                    x += Mathf.Cos(way);
                    y += Mathf.Sin(way);
                    float r = wide * (0.35f + 0.65f * (1f - i / (float)left));
                    int cx = Mathf.RoundToInt(x), cy = Mathf.RoundToInt(y);
                    for (int dy = -2; dy <= 2; dy++)
                        for (int dx = -2; dx <= 2; dx++)
                        {
                            float d = Mathf.Sqrt((cx + dx - x) * (cx + dx - x) + (cy + dy - y) * (cy + dy - y));
                            int at = ((cy + dy) % N + N) % N * N + ((cx + dx) % N + N) % N;
                            on[at] = Mathf.Max(on[at], Mathf.Clamp01(r + 0.5f - d));
                        }
                    if (left > 30 && i == left / 3 + s % 9) Run(x, y, way + (Spot(s, i, seed) < 0.5f ? 0.8f : -0.8f), left / 2, wide * 0.7f, s * 5 + 1);
                }
            }
            for (int k = 0; k < count; k++) Run(N * Spot(k, 1, seed), N * Spot(k, 2, seed), Tunnel.TwoPi * Spot(k, 3, seed), (int)(steps * (0.6f + 0.6f * Spot(k, 4, seed))), thick, k + 1);
            return on;
        }

        static Vector2 Stone(float u, float v, float crack)
        {
            float grit = Noise(u, v, 128, 128, 3), fine = Noise(u, v, 64, 64, 4), stain = Cloudy(u, v, 3, 5), bent = 0.02f * Noise(u, v, 16, 16, 9);
            float pit = Mathf.Clamp01((Noise(u + bent, v - bent, 40, 40, 6) - 0.86f) * 9f);
            // The claw chisel's strokes, slanting, only here and there and hardly there at all.
            float slant = Mathf.Sin((u * 9f + v * 23f + 0.35f * Noise(u, v, 6, 6, 8)) * Tunnel.TwoPi), strokes = slant * Mathf.Clamp01((Noise(u, v, 9, 5, 7) - 0.6f) * 4f);
            return new Vector2(0.5f + 0.1f * (grit - 0.5f) + 0.07f * (fine - 0.5f) + 0.2f * (stain - 0.5f) - 0.22f * crack - 0.12f * pit + 0.012f * strokes,
                0.16f * grit + 0.14f * fine + 0.35f * stain - 0.5f * crack - 0.3f * pit + 0.05f * strokes);
        }

        /// <summary>Bare rock in broad beds, one a little darker than the next, swelling slowly, with no pit or crack in it: for whole cliffs, at a large tile.</summary>
        static Vector2 Bedded(float u, float v)
        {
            float swell = Cloudy(u, v, 2, 50), at = Mathf.Repeat(v + 0.09f * (Noise(u, v, 2, 2, 53) - 0.5f), 1f) * 6f;
            int bed = Mathf.FloorToInt(at) % 6;
            float tone = Mathf.Lerp(Spot(bed, 0, 54), Spot((bed + 1) % 6, 0, 54), Mathf.SmoothStep(0f, 1f, (at - Mathf.Floor(at) - 0.6f) / 0.4f));
            return new Vector2(0.47f + 0.13f * (tone - 0.5f) + 0.12f * (swell - 0.5f) + 0.03f * (Noise(u, v, 48, 48, 55) - 0.5f), 0.8f * swell + 0.12f * tone);
        }

        /// <summary>Two sawn faces to the tile, the grain up them, a knot in some, dark checks where it dried.</summary>
        static Vector2 Wood(float u, float v)
        {
            float sway = 0.035f * (Noise(u, v, 2, 2, 20) - 0.5f), knot = 0f;
            for (int k = 0; k < 2; k++)
            {
                float dx = Mathf.Repeat(u - 0.27f - 0.5f * k + 0.5f, 1f) - 0.5f, dy = (Mathf.Repeat(v - 0.3f - 0.4f * k + 0.5f, 1f) - 0.5f) * 0.5f, d = Mathf.Sqrt(dx * dx + dy * dy);
                sway += dx * 0.8f * Mathf.Exp(-d * d * 260f);
                knot = Mathf.Max(knot, Mathf.Clamp01(1f - d / 0.02f));
            }
            float line = Noise(u + sway, v, 56, 3, 21), broad = Noise(u + sway, v, 14, 2, 22), check = Mathf.Clamp01((Noise(u + sway, v, 40, 4, 23) - 0.86f) * 9f);
            return new Vector2(0.48f + 0.09f * (line - 0.5f) + 0.12f * (broad - 0.5f) + 0.06f * (Cloudy(u, v, 3, 24) - 0.5f) - 0.16f * check - 0.14f * knot, 0.3f * line + 0.25f * broad - 0.45f * check - 0.2f * knot);
        }

        /// <summary>Melted in layers, each a little darker or paler than the last, with sand caught between them, bubbles, and a few cracks.</summary>
        static Vector2 Glass(float u, float v, float crack)
        {
            float warp = v + 0.1f * (Cloudy(u, v, 2, 30) - 0.5f), at = Mathf.Repeat(warp, 1f) * 7f;
            int layer = Mathf.FloorToInt(at);
            float into = at - layer, tone = Mathf.Lerp(Spot(layer, 0, 31), Spot((layer + 1) % 7, 0, 31), Mathf.SmoothStep(0f, 1f, (into - 0.55f) / 0.45f)), thin = Noise(u, warp, 3, 26, 32);
            float seam = Mathf.Exp(-(into - 0.6f) * (into - 0.6f) * 60f), sand = Mathf.Clamp01((Noise(u, v, 110, 110, 33) - 0.62f) * 5f) * seam * Mathf.Clamp01((Noise(u, v, 4, 4, 34) - 0.3f) * 3f);
            float bubble = 0f;
            int bu = Mathf.FloorToInt(u * 18f), bv = Mathf.FloorToInt(v * 18f);
            if (Spot(bu, bv, 35) < 0.2f)
            {
                float r = 0.1f + 0.2f * Spot(bu, bv, 36), dx = u * 18f - bu - 0.35f - 0.3f * Spot(bu, bv, 37), dy = v * 18f - bv - 0.35f - 0.3f * Spot(bu, bv, 38), d = Mathf.Sqrt(dx * dx + dy * dy) / r;
                bubble = d < 1f ? 0.25f + 0.75f * Mathf.Pow(d, 4f) : 0f;
            }
            return new Vector2(0.44f + 0.17f * (tone - 0.5f) + 0.07f * (thin - 0.5f) - 0.2f * sand + 0.2f * bubble + 0.3f * crack, 0.12f * tone + 0.06f * thin + 0.25f * bubble - 0.4f * crack);
        }
    }
}
