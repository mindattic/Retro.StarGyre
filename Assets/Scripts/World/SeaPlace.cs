using System;
using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// What the places of act 3's stages build with (RSG-T269): water, weed, coral, wrecks and light under the sea. What stands by the
    /// lane is modelled about the rail's own middle and pressed back out of the lane, so that none of it can come nearer than it may.
    /// </summary>
    public abstract class SeaPlace : StagePlace
    {
        protected const float Room = 13.7f, Half = Span * 0.5f;

        sealed class Ray { public Item It; public MeshRenderer R; public District Of; public Func<Theme, Color> Mix; public float Strength, Pace, Late; }
        readonly List<Ray> rays = new List<Ray>();

        protected sealed override void Moving(float dt)
        {
            foreach (Ray r in rays)
            {
                if (!r.It.T.gameObject.activeSelf) continue;
                float z = r.It.Pos.z, k = Mathf.Clamp01((z + 4f) / 22f) * Mathf.Clamp01((165f - z) / 60f) * (1f + 0.22f * Mathf.Sin(Clock * r.Pace + r.Late));
                Color c = r.Mix(r.Of.Seen) * (r.Strength * k);
                c.a = r.Strength * k;
                Look.Fade(r.R, c, Color.black, 0.999f);
            }
            foreach (Glint g in glints) if (g.Of.On.activeSelf) Shimmer(g);
            Stir(dt);
        }
        /// <summary>What a stage moves besides.</summary>
        protected virtual void Stir(float dt) { }

        static Material shine, murk;

        /// <summary>A soft card beside the lane: light that adds, or cloud that hides. It comes up out of nothing and thins away near you.</summary>
        protected void Card(bool light, int card, Vector3 at, Vector3 euler, Vector2 size, float strength, Func<Theme, Color> mix, float pace = 0.5f, float mul = 1f)
        {
            if (shine == null) { shine = Look.Halo(Color.white, 1f); murk = Look.Cloud(Color.white, false); }
            Transform t = Part(transform, light ? "Light" : "Murk", light ? Look.HaloCard : Look.CloudCard(card), light ? shine : murk, Vector3.zero, euler, new Vector3(size.x, size.y, 1f));
            rays.Add(new Ray { It = Stream(t, new Vector3(at.x, at.y, Back + at.z), default, mul), R = t.GetComponent<MeshRenderer>(), Of = Making, Mix = mix, Strength = strength, Pace = pace, Late = card * 2.4f });
        }

        // ---------------------------------------------------------------- light on water

        sealed class Glint { public Length Of; public int[] Knot; public Vector2[] Lit, Bent; public int Wide, Rows; public float Cell, Tile, Along; public Vector2 Flow; }
        readonly List<Glint> glints = new List<Glint>();
        static Texture2D ripples;

        /// <summary>The light a swell throws together: a fine net of it, soft, over broad pale and dark. It joins up with itself every way.</summary>
        static Texture2D Ripples()
        {
            if (ripples != null) return ripples;
            const int n = 256;
            var c = new Color[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float px = x * Tunnel.TwoPi / n - 250f, py = y * Tunnel.TwoPi / n - 250f, ix = px, iy = py, sum = 1f;
                    for (int k = 1; k <= 4; k++)
                    {
                        float t = 23f * (1f - 3.5f / k), was = ix;
                        ix = px + Mathf.Cos(t - ix) + Mathf.Sin(t + iy);
                        iy = py + Mathf.Sin(t - iy) + Mathf.Cos(t + was);
                        float a = px / (Mathf.Sin(ix + t) * 200f), b = py / (Mathf.Cos(iy + t) * 200f);
                        sum += 1f / Mathf.Sqrt(a * a + b * b);
                    }
                    float net = Mathf.Clamp01(Mathf.Pow(Mathf.Abs(1.17f - Mathf.Pow(sum / 4f, 1.4f)), 6f));
                    float broad = 0.5f + 0.25f * Mathf.Sin(px + 1.3f * Mathf.Sin(py)) + 0.25f * Mathf.Sin(py * 2f + Mathf.Sin(px));
                    c[y * n + x] = Color.Lerp(new Color(0.3f, 0.56f, 0.6f), Color.white, 0.12f + 0.26f * broad + 0.62f * net);
                }
            ripples = new Texture2D(n, n, TextureFormat.RGBA32, true, true) { name = "ripples", wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, anisoLevel = 8 };
            ripples.SetPixels(c);
            ripples.Apply();
            return ripples;
        }

        /// <summary>
        /// A sheet of water with a net of light that sways over it: wide cells across, rows in half a Span, height from the cell and the
        /// way round. tile is how wide one net is, along how many lie in half a Span, flow how fast it slides across and along.
        /// </summary>
        protected Length Glinting(string name, Func<Theme, Color> mix, int wide, float cell, int rows, Func<int, float, float> height, float side, float drift, float tile, float along, Vector2 flow)
        {
            Material skin = Shine(mix);
            skin.SetTexture("_BaseMap", Ripples());
            Length made = Loft(name, Half, rows, r =>
            {
                var p = new Vector2[wide + 1];
                for (int i = 0; i <= wide; i++) p[i] = new Vector2((i - wide * 0.5f) * cell, height(i, Round(r * Half / rows)));
                return p;
            }, new[] { skin }, (r, e) => 0, side, drift)[0];
            Vector3[] rest = made.Rest;
            var g = new Glint { Of = made, Knot = new int[rest.Length], Lit = new Vector2[rest.Length], Bent = new Vector2[(rows * 4 + 1) * (wide + 1)], Wide = wide, Rows = rows, Cell = cell, Tile = tile, Along = along, Flow = flow };
            for (int i = 0; i < rest.Length; i++) g.Knot[i] = Mathf.RoundToInt((rest[i].z - Back) * rows / Half) * (wide + 1) + Mathf.RoundToInt(rest[i].x / cell + wide * 0.5f);
            glints.Add(g);
            Shimmer(g);
            return made;
        }
        void Shimmer(Glint g)
        {
            for (int k = 0; k < g.Bent.Length; k++)
            {
                int i = k % (g.Wide + 1), r = k / (g.Wide + 1);
                float u = Round((float)r * Half / g.Rows);
                g.Bent[k] = new Vector2(i * g.Cell / g.Tile + 0.06f * Mathf.Sin(u * 4f + i * 0.8f + Clock * 0.9f) + Clock * g.Flow.x, r * g.Along / g.Rows + 0.06f * Mathf.Sin(u * 5f - i * 1.1f + Clock * 0.7f) + Clock * g.Flow.y);
            }
            for (int i = 0; i < g.Lit.Length; i++) g.Lit[i] = g.Bent[g.Knot[i]];
            g.Of.Mesh.uv = g.Lit;
        }

        // ---------------------------------------------------------------- colour

        /// <summary>The colour turned round the wheel, made richer or paler.</summary>
        protected static Color Turned(Color c, float hue, float sat = 1f, float value = 1f)
        {
            Color.RGBToHSV(c, out float h, out float s, out float v);
            return Color.HSVToRGB(Mathf.Repeat(h + hue, 1f), Mathf.Clamp01(s * sat), Mathf.Clamp01(v * value));
        }

        /// <summary>A run of tones of one stuff, darkest first.</summary>
        protected Material[] Run(int n, float dark, float pale, Surface surface, float tile, Func<Theme, Color> mix, float glow = 0.1f)
        {
            var m = new Material[n];
            for (int i = 0; i < n; i++) { float k = Mathf.Lerp(dark, pale, i / (n - 1f)); m[i] = Solid(t => mix(t) * k, glow, surface, tile); }
            return m;
        }

        static Texture mottle;

        /// <summary>Something that grows: mottled, its cells only a faint relief with no shine (as Hollow.Felt; the hide's own picture is near white in every cell).</summary>
        protected Material Weed(Func<Theme, Color> mix, float emission, float tile, float relief = 0.35f)
        {
            if (mottle == null) mottle = Skins.Of(Surface.Rock, Color.gray, 1f).GetTexture("_Pattern");
            Material m = Solid(mix, emission, Surface.Hide, tile);
            m.SetTexture("_Pattern", mottle);
            m.SetFloat("_Relief", relief);
            m.SetFloat("_Gloss", 0.04f);
            m.SetFloat("_Calm", 3f);
            return m;
        }

        /// <summary>Take the bumps and the shine of these down to a part of what they were.</summary>
        protected static Material[] Calmed(Material[] of, float part)
        {
            foreach (Material m in of) { m.SetFloat("_Relief", m.GetFloat("_Relief") * part); m.SetFloat("_Gloss", m.GetFloat("_Gloss") * part); m.SetFloat("_Calm", 2f); }
            return of;
        }

        /// <summary>Tones for a landmark, from what the haze has nearly taken to what the light falls on.</summary>
        protected Material[] Hazes(Func<Theme, Color> lit, float most = 0.85f)
        {
            var m = new Material[6];
            for (int i = 0; i < 6; i++) { float u = i / 5f; m[i] = Distant(t => u == 0f ? Color.Lerp(t.Background, t.Fog, 0.35f) : Color.Lerp(t.Fog, lit(t), most * Mathf.Pow(u, 1.4f))); }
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
                if (r < 0.01f) { v[i].y = -room; } else { v[i].x *= room / r; v[i].y *= room / r; }
                any = true;
            }
            if (!any) return m;
            m.vertices = v;
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }

        /// <summary>A mesh of one's own, turned, sized and moved.</summary>
        protected static Mesh Moved(Mesh m, Vector3 at, Quaternion q, float size)
        {
            Vector3[] v = m.vertices;
            for (int i = 0; i < v.Length; i++) v[i] = at + q * (v[i] * size);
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

        /// <summary>Stand one along the rail, z from the start of a Span; turned about the rail's middle, or right about for the other side.</summary>
        protected Item Set(string name, Mesh[] shape, Material[] of, float z, float roll = 0f, bool about = false)
        {
            Transform t = Node(name, Vector3.zero);
            for (int i = 0; i < shape.Length; i++) if (shape[i] != null && shape[i].vertexCount > 0) Part(t, name, shape[i], of[i], Vector3.zero, Vector3.zero, Vector3.one);
            t.localRotation = Quaternion.Euler(0f, 0f, roll) * Quaternion.Euler(0f, about ? 180f : 0f, 0f);
            return Stand(t, 0f, 0f, Back + z);
        }

        /// <summary>A long surface with its edges worn round.</summary>
        protected Length[] Sweep(string name, float period, int rows, Func<float, Vector2[]> outline, Material[] of, Func<int, int, int> tone, float side, float drift = 0f, bool round = true)
        {
            Length[] made = Loft(name, period, rows, r => outline(r * period / rows), of, tone, side, drift);
            if (!round) return made;
            var m = new Mesh[made.Length];
            for (int i = 0; i < m.Length; i++) m[i] = made[i].Mesh;
            Smooth(m);
            return made;
        }

        /// <summary>The way round once in a period, for whatever has to join up with itself.</summary>
        protected static float Round(float z, float period = Half) => z / period * Tunnel.TwoPi;

        /// <summary>A gate through a mass, its edges worn; more can be put on it.</summary>
        protected Transform Hole(string name, Material[] tones, Func<float, float, float> inner, Func<float, float> outer, float near, float far, float rough, Func<float, float, int, int> tone)
        {
            Transform g = Node(name, Vector3.zero);
            var some = new List<Mesh>();
            Mesh[] m = Bore((a, u) => Mathf.Max(14.2f, inner(a, u)), outer, near, far, 52, rough, tones.Length, tone);
            foreach (Mesh one in m) if (one != null) some.Add(one);
            Smooth(some.ToArray());
            for (int i = 0; i < m.Length; i++) if (m[i] != null) MeshKit.Child(g, name, m[i], tones[i], Vector3.zero, Vector3.zero);
            return g;
        }
        protected static void On(Transform g, Material m, Sculpt s) { Mesh made = Press(s.Done(g.name), 14.2f); if (made.vertexCount > 0) MeshKit.Child(g, g.name, made, m, Vector3.zero, Vector3.zero); }

        // ---------------------------------------------------------------- the living

        protected const int Kelps = 3;     // what a kelp's meshes are: stem, old leaf, young leaf

        /// <summary>One long leaf folded along its rib, drooping to a point.</summary>
        protected static void Leaf(Sculpt s, Vector3 at, Vector3 way, Vector3 up, float length, float wide)
        {
            way = way.normalized;
            Vector3 side = Vector3.Cross(way, up).normalized, over = Vector3.Cross(side, way);
            float[] u = { 0f, 0.22f, 0.5f, 0.78f, 1f }, w = { 0.14f, 0.5f, 0.46f, 0.3f, 0f };
            float roll = 0.05f * length * Mathf.Sin(at.x * 3f + at.z * 5f);
            Vector3 Rib(int i) => at + way * (length * u[i]) - over * (length * 0.34f * u[i] * u[i]) + side * (roll * Mathf.Sin(u[i] * 7f));
            for (int i = 0; i < 4; i++)
                for (int k = -1; k <= 1; k += 2)
                    s.Sheet(Rib(i), Rib(i) + side * (k * wide * w[i]) + over * (wide * w[i] * 0.45f), Rib(i + 1) + side * (k * wide * w[i + 1]) + over * (wide * w[i + 1] * 0.45f), Rib(i + 1));
        }

        /// <summary>A stalk of giant kelp through these points, with leaves both ways and the float at each one's root.</summary>
        protected static void Kelp(Sculpt stem, Sculpt old, Sculpt young, int seed, Vector3[] path, float thick, int leaves, float length, bool ends = false)
        {
            var r = new float[path.Length];
            for (int i = 0; i < r.Length; i++) r[i] = thick * (1f - 0.25f * i / r.Length) * (ends && (i == 0 || i == r.Length - 1) ? 0f : 1f);
            stem.Tube(path, r, 6);
            for (int n = 0; n < leaves; n++)
            {
                float at = (n + 0.6f * Hash(seed, n + 3)) / leaves * (path.Length - 1.001f);
                int i = (int)at;
                Vector3 p = Vector3.Lerp(path[i], path[i + 1], at - i), along = (path[i + 1] - path[i]).normalized;
                Vector3 across = Quaternion.AngleAxis(n * 137f + 360f * Hash(seed, 1), along) * Vector3.Cross(along, Mathf.Abs(along.y) > 0.8f ? Vector3.forward : Vector3.up).normalized;
                Vector3 way = across * 0.8f + along * (0.7f + 0.8f * Hash(seed, n + 40));
                Leaf(Hash(seed, n + 80) < 0.28f ? young : old, p, way, along, length * (0.7f + 0.6f * Hash(seed, n + 120)), length * 0.15f);
                if (n % 2 == 0) stem.Lump(p + way.normalized * thick * 1.7f, Vector3.one * thick * 0.95f, Quaternion.identity, 0f, 6, 4);
            }
        }

        /// <summary>A school of fish, all turned nearly one way, about a point.</summary>
        protected static void School(Sculpt s, int seed, Vector3 about, Vector3 spread, int count, float size)
        {
            for (int i = 0; i < count; i++)
            {
                float a = i * 2.399f, r = Mathf.Sqrt((i + 0.5f) / count);
                Vector3 p = about + Vector3.Scale(new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, Hash(i, seed) * 2f - 1f), spread);
                Quaternion q = Quaternion.Euler(14f * (Hash(i, seed + 1) - 0.5f), 200f + 26f * Mathf.Sin(p.x * 0.3f + seed), 0f);
                float k = size * (0.75f + 0.5f * Hash(i, seed + 2));
                s.Tube(new[] { p + q * new Vector3(0f, 0f, 1f) * k, p + q * new Vector3(0f, 0f, 0.35f) * k, p - q * new Vector3(0f, 0f, 0.7f) * k }, new[] { 0f, 0.27f * k, 0.05f * k }, 5, 1.7f);
                s.Sheet(p - q * new Vector3(0f, 0f, 0.62f) * k, p - q * new Vector3(0f, -0.42f, 1.15f) * k, p - q * new Vector3(0f, 0f, 0.95f) * k, p - q * new Vector3(0f, 0.42f, 1.15f) * k);
            }
        }

        /// <summary>A boulder of brain coral, 1 across the half: ridges winding all over it.</summary>
        protected static Mesh Brain(int seed, int fine) => MeshKit.Keep($"brain{seed}/{fine}", () =>
        {
            Mesh from = MeshKit.Ico(1f, fine);
            Vector3[] v = from.vertices;
            for (int i = 0; i < v.Length; i++)
            {
                Vector3 d = v[i].normalized;
                float N(float x, float y, float at) => Mathf.PerlinNoise(x * 2.3f + at + seed, y * 2.3f + at * 1.7f);
                float wind = (N(d.x, d.y, 9f) + N(d.y, d.z, 23f) + N(d.z, d.x, 41f)) * 15f, ridge = Mathf.Abs(Mathf.Sin(wind));
                v[i] = d * (0.91f + 0.09f * ridge) * (0.82f + 0.36f * Mathf.PerlinNoise(d.x * 1.3f + 20f + seed, d.z * 1.3f + 20f));
                v[i].y *= 0.8f;
            }
            var m = new Mesh { name = "brain coral", vertices = v, triangles = from.triangles };
            m.RecalculateNormals();
            Smooth(0.2f, m);
            m.RecalculateBounds();
            return m;
        });

        // ---------------------------------------------------------------- wrecks

        /// <summary>
        /// A merchant ship, bow toward +z, 60 long and 13 wide, her waterline at y 0: a flared hull, hatches between king posts, the
        /// bridge aft with its funnel. Hull, upperworks, lit ports; a broken one ends amidships in her own frames.
        /// </summary>
        protected static Sculpt[] Freighter(bool broken)
        {
            Sculpt hull = new Sculpt(), top = new Sculpt(), lit = new Sculpt();
            // Where along her, half her beam, her deck, her keel.
            float[,] at = { { -30f, 4.2f, 5.4f, -1f }, { -25f, 6f, 5f, -4.2f }, { -8f, 6.5f, 4.2f, -5f }, { 12f, 6.4f, 4.4f, -5f }, { 22f, 4.6f, 5.8f, -4.6f }, { 28f, 1.8f, 7f, -3.2f }, { 31f, 0.15f, 7.8f, 1.5f } };
            Vector3 P(int s, int e)
            {
                int i = e < 4 ? e : 7 - e;
                float w = at[s, 1], up = at[s, 2], down = at[s, 3];
                Vector3 p = i == 0 ? new Vector3(w, up, 0f) : i == 1 ? new Vector3(w * 0.95f, up * 0.2f, 0f) : i == 2 ? new Vector3(w * 0.8f, down * 0.72f, 0f) : new Vector3(w * 0.34f, down, 0f);
                return new Vector3(e < 4 ? p.x : -p.x, p.y, at[s, 0]);
            }
            int first = broken ? 2 : 0;
            for (int s = first; s < 6; s++)
                for (int e = 0; e < 8; e++)
                {
                    Vector3 a = P(s, e), b = P(s, (e + 1) % 8), c = P(s + 1, (e + 1) % 8), d = P(s + 1, e), o = (a + b + c + d) * 0.25f;
                    hull.Face(a, b, c, d, e == 7 ? Vector3.up : new Vector3(o.x, o.y - 0.5f, 0f));
                }
            for (int e = 0; e < 4; e++) hull.Face(P(first, e), P(first, 7 - e), P(first, (7 - e + 7) % 8), P(first, (e + 1) % 8), Vector3.back);
            if (broken)
                for (int i = 0; i < 5; i++)
                {
                    float z = -9.5f - i * 1.9f, w = 6.3f - 0.3f * i;
                    for (int side = -1; side <= 1; side += 2)
                    {
                        float high = 4f - 6f * Hash(i, side + 7);
                        top.Beam(new Vector3(side * w * 0.4f, -4.9f, z), new Vector3(side * w * 0.82f, -3.4f, z), 0.4f).Beam(new Vector3(side * w * 0.82f, -3.4f, z), new Vector3(side * w, high, z + 0.4f), 0.4f);
                        if (i < 4) top.Beam(new Vector3(side * w * 0.82f, -3.4f, z + 0.4f), new Vector3(side * w * 0.8f, -3.4f, z - 2f), 0.3f);
                    }
                    top.Beam(new Vector3(-w * 0.4f, -4.9f, z), new Vector3(w * 0.4f, -4.9f, z), 0.4f);
                }
            else
            {
                for (int f = 0; f < 4; f++)
                {
                    float w = 10.4f - 1.3f * f, d = 8f - 1.1f * f, y = 6.2f + 2.5f * f;
                    top.Box(new Vector3(0f, y, -21f), new Vector3(w, 2.2f, d)).Box(new Vector3(0f, y + 1.2f, -21f), new Vector3(w + 0.8f, 0.24f, d + 0.8f));
                    for (int i = 0; i < 6; i++) if (Hash(i, f + 60) < 0.45f) lit.Box(new Vector3((i - 2.5f) * w / 6.6f, y + 0.2f, -21f + d * 0.5f + 0.04f), new Vector3(0.7f, 0.6f, 0.1f));
                }
                top.Box(new Vector3(0f, 14.8f, -19.4f), new Vector3(13.4f, 1.1f, 2f)).Rod(new Vector3(0f, 12f, -26.4f), new Vector3(0f, 18.4f, -27.4f), 1.5f, 10, 1.3f).Beam(new Vector3(0f, 15f, -20f), new Vector3(0f, 22f, -20.4f), 0.35f);
            }
            for (int i = broken ? 1 : 0; i < 4; i++)
            {
                float z = -11f + 9f * i;
                top.Box(new Vector3(0f, 5.1f, z), new Vector3(7f, 1.5f, 5.6f)).Box(new Vector3(0f, 6f, z), new Vector3(7.6f, 0.3f, 6f));
                if (i == 3) continue;
                for (int side = -1; side <= 1; side += 2)
                {
                    top.Rod(new Vector3(side * 2.6f, 4f, z + 4.5f), new Vector3(side * 2.4f, 14f, z + 4.5f), 0.42f, 7, 0.3f);
                    top.Rod(new Vector3(side * 2.6f, 6f, z + 4.3f), new Vector3(side * 5.4f, 12.4f, z - 1.8f + side), 0.22f, 6);
                }
                top.Beam(new Vector3(-2.7f, 13.4f, z + 4.5f), new Vector3(2.7f, 13.4f, z + 4.5f), 0.5f);
            }
            // Bulwark at the bow, and her anchors home in their pipes.
            for (int side = -1; side <= 1; side += 2) top.Beam(new Vector3(side * 4.6f, 6.2f, 22f), new Vector3(side * 1.8f, 7.5f, 28f), 0.5f).Beam(new Vector3(side * 1.8f, 7.5f, 28f), new Vector3(0f, 8.4f, 31f), 0.5f).Box(new Vector3(side * 3.6f, 2.8f, 25.4f), new Vector3(0.5f, 2.2f, 1.6f), Quaternion.Euler(0f, side * -22f, 10f));
            return new[] { hull, top, lit };
        }
    }
}
