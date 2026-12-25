using System;
using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// A biome in several parts (RSG-T254): one place, but three stretches of it that differ in what stands beside the lane, in
    /// the light and in what waits at the far end. Each part is a <see cref="Variant"/>: its rows, its air, its landmark and what
    /// moves in it. The parts are the stage's districts (RSG-T252): it starts in the one <see cref="PartOf"/> gives it and flies
    /// on through the others in turn (<see cref="Course"/>). -placePart 0, 1 or 2 shows one of them alone in -placeView.
    /// </summary>
    public abstract class Parted : Winding
    {
        protected sealed class Variant
        {
            public string Name;
            /// <summary>Lays out one Span of what stands and lies along the lane; hangs its light and weather.</summary>
            public Action Rows, Air;
            public Func<Transform> Landmark;
            public Action<float, float> Moves;
            /// <summary>How much higher than the rail the landmark stands.</summary>
            public float Up;
            /// <summary>The landmark closes the view: nothing of the place is to be seen beyond it.</summary>
            public bool Closed;
            /// <summary>The way in from another part, handed to Portal; without one it is a neck through solid rock.</summary>
            public Action Gate;
            /// <summary>Its light and haze, on a copy of the stage's theme; without one the second part is darker and the third clearer.</summary>
            public Action<Theme> Look;
            /// <summary>Its banks of fog, or null for the biome's own.</summary>
            public Surrounds.Place Banks;
        }

        sealed class Soft { public Item It; public MeshRenderer R; public Func<Theme, Color> Mix; public float Strength; public bool Adds; }
        sealed class Built
        {
            public Variant Is;
            public District District;
            public readonly List<MeshRenderer> Flares = new List<MeshRenderer>();
            public readonly List<Soft> Softs = new List<Soft>();
        }

        Variant[] variants;
        Built[] built;
        Built now;
        float sight = 1f;
        Theme shown;
        Material cloud, ray;
        readonly List<KeyValuePair<Material, Func<Theme, Color>>> veins = new List<KeyValuePair<Material, Func<Theme, Color>>>();
        static readonly int LightColor = Shader.PropertyToID("_LightColor");
        static int asked = -2;

        protected abstract Variant[] Variants();
        /// <summary>Which part a stage flies through.</summary>
        protected abstract int PartOf(int stage);
        /// <summary>The parts a stage flies through, first to last; the last has the boss.</summary>
        protected virtual int[] Course(int stage)
        {
            var all = new int[variants.Length];
            for (int i = 0; i < all.Length; i++) all[i] = (Mathf.Clamp(PartOf(stage), 0, all.Length - 1) + i) % all.Length;
            return all;
        }
        /// <summary>The materials all the parts share.</summary>
        protected abstract void Mix();

        protected Theme Shown => shown;

        protected sealed override void Raise()
        {
            cloud = Look.Cloud(Color.white, false);
            ray = Look.Halo(Color.white, 1f);
            Mix();
            variants = Variants();
        }

        protected sealed override void Dress(Theme t)
        {
            shown = t;
            if (built == null) Found();
            int[] order = Asked >= 0 ? new[] { Mathf.Min(Asked, variants.Length - 1) } : Course(t.Stage);
            var way = new District[order.Length];
            for (int i = 0; i < way.Length; i++)
            {
                Built b = built[order[i]];
                way[i] = b.District;
                // As the stage is; then under a darker air; then out into a clearer one.
                float dim = i % 3 == 1 ? 0.7f : i % 3 == 2 ? 1.22f : 1f, far = i % 3 == 1 ? -12f : i % 3 == 2 ? 10f : 0f;
                b.District.From = i == 0 ? 0f : Mathf.Lerp(0.3f, 0.62f, (i - 1f) / Mathf.Max(1f, way.Length - 2f));
                b.District.Look = b.Is.Look ?? (l => { l.Fog *= dim; l.Background *= dim; l.FogEnd += far; });
            }
            Take(way, t);
            base.Dress(t);
            foreach (var v in veins) v.Key.SetColor(LightColor, v.Value(t));
        }

        /// <summary>Make all the parts at once, while the stage is opening: none may be built in flight.</summary>
        void Found()
        {
            built = new Built[variants.Length];
            var all = new District[variants.Length];
            for (int i = 0; i < all.Length; i++)
            {
                Variant v = variants[i];
                Built b = built[i] = new Built { Is = v };
                b.District = all[i] = new District
                {
                    Name = v.Name, Up = v.Up, Closed = v.Closed, Air = v.Banks, Gate = v.Gate ?? Neck,
                    Build = () =>
                    {
                        now = b;
                        int from = Items.Count;
                        v.Rows();
                        v.Air();
                        if (v.Closed) for (int k = from; k < Items.Count; k++) Items[k].Restless = true;
                    },
                    Mark = v.Landmark
                };
            }
            Settle(all);
        }

        /// <summary>The plain way from one part to the next: a neck worn through a ridge, which in a shut-in place has no top to it.</summary>
        void Neck()
        {
            bool shut = Array.Exists(variants, v => v.Closed);
            int salt = 40 * Array.IndexOf(built, now);
            Transform g = Node("Neck", Vector3.zero);
            Mesh[] made = Bore((a, u) => 14.5f + 2.6f * Mathf.Abs(Mathf.Sin(a * 1.5f + salt)) + 0.9f * Hash(Mathf.RoundToInt(a * 7.6f), salt + 800) + 5f * (u - 0.5f) * (u - 0.5f) * 4f, a =>
            {
                if (shut) return 95f;
                float s = Mathf.Sin(a), side = 95f / Mathf.Max(0.02f, Mathf.Abs(Mathf.Cos(a)));
                return Mathf.Min(side, (s > 0f ? 25f + 9f * Hash(Mathf.RoundToInt(a * 7.6f), salt + 801) : 40f) / Mathf.Max(0.02f, Mathf.Abs(s)));
            }, -13f, 13f, 48, 4.5f, Stone.Length, (a, r, face) => (int)(Stone.Length * Mathf.Clamp01((face == 0 ? 0.15f : 0.3f + 0.2f * Mathf.Cos(a)) + 0.45f * Hash((int)(a * 7.6f), (int)(r * 0.25f) + salt + 802))));
            for (int i = 0; i < made.Length; i++) if (made[i] != null) MeshKit.Child(g, "Rock", made[i], Stone[i], Vector3.zero, Vector3.zero);
            Portal(g);
        }

        static int Asked
        {
            get
            {
                if (asked > -2) return asked;
                string[] args = Environment.GetCommandLineArgs();
                int i = Array.IndexOf(args, "-placePart");
                return asked = i >= 0 && i + 1 < args.Length && int.TryParse(args[i + 1], out int n) ? n : -1;
            }
        }

        protected sealed override void Live(float dt, float speed)
        {
            foreach (Built b in built)
            {
                if (b.District.Seen == null) continue;
                foreach (Soft s in b.Softs)
                {
                    if (!s.It.T.gameObject.activeSelf) continue;
                    float a = s.Strength * Seen(s.It.Pos.z);
                    Color c = s.Mix(b.District.Seen);
                    if (s.Adds) c *= a;
                    c.a = s.Adds ? 1f : a;
                    Look.Fade(s.R, c, Color.black, 0.999f);
                }
                if (!Reaches(b.District, out _, out _)) continue;
                now = b;
                sight = Sight(b.District);
                b.Is.Moves?.Invoke(dt, speed);
            }
        }

        // ---------------------------------------------------------------- colour

        /// <summary>A run of tones from dark to light; far ones are for landmarks, unlit, their shading put in by <see cref="Relief"/>.</summary>
        protected Material[] Tones(int n, Func<Theme, float, Color> mix, bool far = true)
        {
            var m = new Material[n];
            for (int i = 0; i < n; i++) { float u = i / (n - 1f); m[i] = far ? Distant(t => mix(t, u)) : Shine(t => mix(t, u)); }
            return m;
        }
        /// <summary>The colour of a skin's own lights: veins in ice, slots in plate.</summary>
        protected Material Veined(Material m, Func<Theme, Color> light) { veins.Add(new KeyValuePair<Material, Func<Theme, Color>>(m, light)); return m; }

        // ---------------------------------------------------------------- modelling

        /// <summary>One thing made of several materials, each modelled as one mesh.</summary>
        protected sealed class Cast
        {
            readonly Dictionary<Material, Sculpt> by = new Dictionary<Material, Sculpt>();
            public Sculpt this[Material m]
            {
                get { if (!by.TryGetValue(m, out Sculpt s)) by[m] = s = new Sculpt(); return s; }
            }
            public Made Done(string name, params Material[] rounded)
            {
                var made = new Made { Name = name };
                foreach (var kv in by)
                {
                    Mesh m = kv.Value.Done(name);
                    if (Array.IndexOf(rounded, kv.Key) >= 0) Smooth(m);
                    made.Parts.Add(new KeyValuePair<Material, Mesh>(kv.Key, m));
                }
                return made;
            }
        }
        protected sealed class Made { public string Name; public readonly List<KeyValuePair<Material, Mesh>> Parts = new List<KeyValuePair<Material, Mesh>>(); }

        protected Transform Raised(Made m, Transform on = null)
        {
            Transform t = on != null ? on : Node(m.Name, Vector3.zero);
            foreach (var p in m.Parts) Part(t, m.Name, p.Value, p.Key, Vector3.zero, Vector3.zero, Vector3.one);
            return t;
        }

        /// <summary>Stand something along the lane, square to the rail. at is measured from the rail; its z from the start of a Span.</summary>
        protected Item Stand(Made m, Vector3 at, float yaw = 0f)
        {
            Transform t = Raised(m);
            t.localRotation = Quaternion.Euler(0f, yaw, 0f);
            return Aim(Stream(t, new Vector3(at.x, at.y, Back + Mathf.Repeat(at.z, Span))));
        }

        /// <summary>A soft card beside the lane: cloud that hides, or light that adds. It comes up out of nothing and thins away near you.</summary>
        protected Item Wisp(bool adds, int card, Vector3 at, Vector3 euler, Vector2 size, float strength, Func<Theme, Color> mix, float mul = 1f)
        {
            Transform t = Part(transform, "Wisp", adds ? Look.HaloCard : Look.CloudCard(card), adds ? ray : cloud, Vector3.zero, euler, new Vector3(size.x, size.y, 1f));
            Item it = Stream(t, new Vector3(at.x, at.y, Back + Mathf.Repeat(at.z, Span)), default, mul);
            now.Softs.Add(new Soft { It = it, R = t.GetComponent<MeshRenderer>(), Mix = mix, Strength = strength, Adds = adds });
            return it;
        }

        /// <summary>A soft light on the landmark.</summary>
        protected MeshRenderer Flare(Transform on, Vector3 at, Vector3 size, float turn = 0f)
        {
            var r = Part(on, "Flare", Look.HaloCard, ray, at, new Vector3(0f, 0f, turn), size).GetComponent<MeshRenderer>();
            now.Flares.Add(r);
            return r;
        }
        /// <summary>Light a flare. One that belongs to another part's landmark stands for the same one on this part's, so parts may share their Moves.</summary>
        protected void Lit(MeshRenderer flare, Color c, float strength)
        {
            foreach (Built b in built)
            {
                int i = b.Flares.IndexOf(flare);
                if (i >= 0 && b != now) flare = i < now.Flares.Count ? now.Flares[i] : null;
                if (i >= 0) break;
            }
            if (flare == null) return;
            c *= strength * sight; c.a = 1f;
            Look.Fade(flare, c, Color.black, 0.999f);
        }

        protected static float Seen(float z) => Ease(112f, 68f, z) * Ease(-12f, 10f, z);

        /// <summary>Round off a surface: every corner shared by several faces is lit as one, but a sharp edge stays sharp, and so do
        /// the two sides of a sheet.</summary>
        protected static void Smooth(params Mesh[] meshes)
        {
            var meet = new Dictionary<Vector3Int, List<Vector3>>();
            Vector3Int Key(Vector3 v) => Vector3Int.RoundToInt(v * 40f);
            foreach (Mesh m in meshes)
            {
                Vector3[] v = m.vertices, n = m.normals;
                for (int i = 0; i < v.Length; i++) { Vector3Int k = Key(v[i]); if (!meet.TryGetValue(k, out List<Vector3> all)) meet[k] = all = new List<Vector3>(); all.Add(n[i]); }
            }
            foreach (Mesh m in meshes)
            {
                Vector3[] v = m.vertices, n = m.normals;
                for (int i = 0; i < v.Length; i++)
                {
                    Vector3 sum = Vector3.zero;
                    foreach (Vector3 other in meet[Key(v[i])]) if (Vector3.Dot(other, n[i]) > 0.3f) sum += other;
                    if (sum != Vector3.zero) n[i] = sum.normalized;
                }
                m.normals = n;
            }
        }
        protected static void Smooth(Length[] pieces)
        {
            var m = new Mesh[pieces.Length];
            for (int i = 0; i < m.Length; i++) m[i] = pieces[i].Mesh;
            Smooth(m);
        }

        /// <summary>
        /// An unlit mesh with its shading painted in: each face takes a tone by how it is turned to the sun. For landmarks, which
        /// stand beyond the reach of the light, and for reflections, which must not be solid.
        /// </summary>
        protected static void Relief(Transform on, Mesh from, Material[] tones, Vector3 sun, float dim = 0f)
        {
            foreach (var p in Shaded(from, tones, sun, dim)) MeshKit.Child(on, from.name, p.Value, p.Key, Vector3.zero, Vector3.zero);
        }

        protected static List<KeyValuePair<Material, Mesh>> Shaded(Mesh from, Material[] tones, Vector3 sun, float dim = 0f)
        {
            Vector3[] v = from.vertices;
            int[] t = from.triangles;
            var kits = new MeshKit[tones.Length];
            sun = sun.normalized;
            for (int i = 0; i < t.Length; i += 3)
            {
                Vector3 a = v[t[i]], b = v[t[i + 1]], c = v[t[i + 2]], n = Vector3.Cross(b - a, c - a);
                if (n.sqrMagnitude < 1e-10f) continue;
                float lit = 0.5f + 0.5f * Vector3.Dot(n.normalized, sun) - dim;
                int k = Mathf.Clamp((int)(lit * tones.Length), 0, tones.Length - 1);
                (kits[k] ?? (kits[k] = new MeshKit())).Tri(a, b, c, n);
            }
            var parts = new List<KeyValuePair<Material, Mesh>>();
            for (int k = 0; k < kits.Length; k++) if (kits[k] != null) parts.Add(new KeyValuePair<Material, Mesh>(tones[k], kits[k].Build(from.name)));
            return parts;
        }

        /// <summary>The same mesh upside down under a level, as still water shows it.</summary>
        protected static Mesh Mirrored(Mesh from, float level)
        {
            Vector3[] v = from.vertices;
            int[] t = from.triangles;
            for (int i = 0; i < v.Length; i++) v[i].y = 2f * level - v[i].y;
            for (int i = 0; i < t.Length; i += 3) { int was = t[i]; t[i] = t[i + 1]; t[i + 1] = was; }
            var m = new Mesh { name = from.name, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32, vertices = v, triangles = t };
            m.RecalculateNormals();
            return m;
        }

        static readonly float[] Away = { 0f, 0.7f, 1.8f, 3.6f, 6.4f, 10.5f, 17f, 28f, 48f, 95f };

        /// <summary>The end of a place shut in by walls: a wall with a ragged hole in it, lit round the hole and dark away from it.</summary>
        protected static void Mouth(Transform on, Material[] tones, Vector2 at, Func<float, float> edge, float glow, float rough, int around, int seed)
        {
            var kits = new MeshKit[tones.Length];
            for (int i = 0; i < kits.Length; i++) kits[i] = new MeshKit();
            Vector3 P(int c, int k)
            {
                k = k % around;
                float a = (k + (c > 0 ? 0.6f * (Hash(k, c + seed) - 0.5f) : 0f)) * Tunnel.TwoPi / around, r = edge(a) + Away[c] * (1f + rough * (Hash(k + 40, c + seed) - 0.5f));
                return new Vector3(at.x + Mathf.Cos(a) * r, at.y + Mathf.Sin(a) * r, -0.05f * Away[c] - rough * 2.4f * Hash(k, c + seed + 9));
            }
            for (int c = 0; c + 1 < Away.Length; c++)
                for (int k = 0; k < around; k++)
                {
                    Vector3 p = P(c, k), q = P(c, k + 1), s = P(c + 1, k + 1), t = P(c + 1, k);
                    float lit = Mathf.Exp(-Away[c] / glow) * (0.75f + 0.25f * Vector3.Dot(Vector3.Cross(q - p, t - p).normalized, new Vector3(0.6f, -0.5f, -0.6f))) + 0.14f * (Hash(k, c + seed + 5) - 0.5f);
                    kits[Mathf.Clamp((int)(lit * tones.Length), 0, tones.Length - 1)].Quad(p, q, s, t, Vector3.back);
                }
            for (int i = 0; i < kits.Length; i++) MeshKit.Child(on, "Mouth", kits[i].Build("mouth"), tones[i], Vector3.zero, Vector3.zero);
        }

        // ---------------------------------------------------------------- parts

        /// <summary>A six-sided crystal from its foot, with a blunt point. The foot's own end is left buried.</summary>
        protected static void Crystal(Sculpt s, Vector3 foot, Vector3 way, float thick, float tall, float tip = 0.24f)
        {
            way.Normalize();
            s.Tube(new[] { foot, foot + way * tall * (1f - tip), foot + way * tall }, new[] { thick, thick * 0.93f, 0f }, 6);
        }

        /// <summary>A lattice mast: three or four legs drawing in, laced bay by bay. Every other bay takes the second colour.</summary>
        protected static void Lattice(Sculpt one, Sculpt two, Vector3 foot, Vector3 head, float wide, float narrow, int legs, int bays, float thick)
        {
            Vector3 up = (head - foot).normalized, x = Vector3.Cross(up, Mathf.Abs(up.y) > 0.9f ? Vector3.forward : Vector3.up).normalized, y = Vector3.Cross(up, x);
            Vector3 At(int leg, int bay)
            {
                float u = bay / (float)bays, a = (leg + 0.5f) * Tunnel.TwoPi / legs, r = Mathf.Lerp(wide, narrow, Mathf.Pow(u, 0.8f)) * 0.5f;
                return Vector3.Lerp(foot, head, u) + (x * Mathf.Cos(a) + y * Mathf.Sin(a)) * r;
            }
            for (int b = 0; b < bays; b++)
            {
                Sculpt s = b / 2 % 2 == 0 ? one : two;
                for (int l = 0; l < legs; l++)
                {
                    s.Beam(At(l, b), At(l, b + 1), thick);
                    s.Beam(At(l, b + 1), At(l + 1, b + 1), thick * 0.6f);
                    if (b % 2 == l % 2) s.Beam(At(l, b), At(l + 1, b + 1), thick * 0.5f); else s.Beam(At(l + 1, b), At(l, b + 1), thick * 0.5f);
                }
            }
        }

        /// <summary>A line hung between two points, sagging.</summary>
        protected static void Hang(Sculpt s, Vector3 a, Vector3 b, float sag, float thick, int parts = 6, int sides = 4)
        {
            var p = new Vector3[parts + 1];
            var r = new float[parts + 1];
            for (int i = 0; i <= parts; i++) { float u = i / (float)parts; p[i] = Vector3.Lerp(a, b, u) + Vector3.down * (sag * 4f * u * (1f - u)); r[i] = thick; }
            s.Tube(p, r, sides);
        }
    }
}
