using System;
using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// A Rockway whose long pieces really bend (RSG-T123): walls, roads and coils are single meshes running the length of
    /// the view, every point of them laid along the rail each frame, so they snake with it instead of stepping. A long
    /// piece repeats every period and slides by the distance flown; it starts beyond the veil, so nothing arrives in sight.
    /// Colours are given as recipes and mixed again for every stage that shows the place.
    /// </summary>
    public abstract class Winding : Rockway
    {
        protected const float FarOff = 112f;     // where the landmark stands

        protected sealed class Length
        {
            public Mesh Mesh;
            public Vector3[] Rest, Now;
            public float Period, Drift, Off;
        }

        readonly List<Length> lengths = new List<Length>();
        readonly List<KeyValuePair<Item, Quaternion>> aimed = new List<KeyValuePair<Item, Quaternion>>();

        // ---------------------------------------------------------------- colour

        sealed class Recipe { public Material M; public Func<Theme, Color> Mix; public float Emission = -1f; public bool Far; }
        readonly List<Recipe> recipes = new List<Recipe>();
        static readonly int BaseColor = Shader.PropertyToID("_BaseColor"), EmissionColor = Shader.PropertyToID("_EmissionColor");

        /// <summary>An unlit colour; above 1 it blooms.</summary>
        protected Material Shine(Func<Theme, Color> mix) => Add(new Recipe { M = new Material(Look.Glow(Color.white, 1f)), Mix = mix });
        /// <summary>A lit colour with some light of its own.</summary>
        protected Material Solid(Func<Theme, Color> mix, float emission, Surface? surface = null, float tile = 9f)
            => Add(new Recipe { M = new Material(surface.HasValue ? Skins.Of(surface.Value, Color.gray, tile, 0.1f) : Look.Lit(Color.gray, 0.1f)), Mix = mix, Emission = emission });
        /// <summary>A colour for the landmark, seen through the haze as it is given.</summary>
        protected Material Distant(Func<Theme, Color> mix) => Add(new Recipe { M = SkyDome.Landmark(new Material(Look.Glow(Color.white, 1f))), Mix = mix, Far = true });

        Material Add(Recipe r) { recipes.Add(r); return r.M; }

        protected override void Dress(Theme t)
        {
            base.Dress(t);
            float fog = Mathf.Clamp(Mathf.InverseLerp(t.FogStart, t.FogEnd, FarOff - Tunnel.CameraZ), 0f, 0.93f);
            foreach (Recipe r in recipes)
            {
                Color c = r.Mix(t);
                // The fog will take its share of a far thing, so give it that much more to start with.
                if (r.Far) for (int i = 0; i < 3; i++) c[i] = Mathf.Max(0f, (c[i] - t.Fog[i] * fog) / (1f - fog));
                c.a = 1f;
                r.M.SetColor(BaseColor, c);
                if (r.Emission >= 0f) r.M.SetColor(EmissionColor, c * r.Emission);
            }
        }

        // ---------------------------------------------------------------- long pieces

        /// <summary>Lay a mesh along the rail. It must reach from Back to Front plus one period, and repeat every period.</summary>
        protected Length Lay(string name, Mesh mesh, Material mat, float period, float drift = 0f)
        {
            mesh.MarkDynamic();
            var l = new Length { Mesh = mesh, Rest = mesh.vertices, Period = period, Drift = drift };
            l.Now = new Vector3[l.Rest.Length];
            mesh.bounds = new Bounds(new Vector3(0f, 0f, 80f), Vector3.one * 700f);
            Skins.Ride(MeshKit.Make(name, mesh, mat, transform));
            lengths.Add(l);
            return l;
        }

        /// <summary>
        /// Sweep an outline along the rail. outline(row) gives it at one of the rows of a period; shade(row, edge) picks each
        /// face's material. Faces look to the left of the outline's direction for side +1, to the right for -1.
        /// </summary>
        protected Length[] Loft(string name, float period, int rows, Func<int, Vector2[]> outline, Material[] mats, Func<int, int, int> shade, float side, float drift = 0f)
        {
            var kits = new MeshKit[mats.Length];
            var cuts = new Vector2[rows][];
            for (int r = 0; r < rows; r++) cuts[r] = outline(r);
            float step = period / rows;
            int count = Mathf.CeilToInt((Span + period) / step);
            for (int r = 0; r < count; r++)
            {
                Vector2[] a = cuts[r % rows], b = cuts[(r + 1) % rows];
                float z = Back + r * step;
                for (int e = 0; e + 1 < a.Length; e++)
                {
                    int m = shade(r % rows, e);
                    if (m < 0) continue;
                    Vector2 d = a[e + 1] - a[e] + b[e + 1] - b[e];
                    (kits[m] ?? (kits[m] = new MeshKit())).Quad(new Vector3(a[e].x, a[e].y, z), new Vector3(a[e + 1].x, a[e + 1].y, z),
                        new Vector3(b[e + 1].x, b[e + 1].y, z + step), new Vector3(b[e].x, b[e].y, z + step), new Vector3(-d.y, d.x, 0f) * side);
                }
            }
            var made = new List<Length>();
            for (int m = 0; m < mats.Length; m++) if (kits[m] != null) made.Add(Lay(name, kits[m].Build(name), mats[m], period, drift));
            return made.ToArray();
        }

        /// <summary>Lay everything under a node along the rail, repeated every period. The node holds one period of it, from z = 0.</summary>
        protected void Strew(Transform node, float period, float drift = 0f)
        {
            node.localPosition = Vector3.zero;
            var by = Sorted(node);
            int copies = Mathf.CeilToInt(Span / period) + 1;
            foreach (var kv in by)
            {
                var all = new List<CombineInstance>();
                for (int c = 0; c < copies; c++)
                    foreach (CombineInstance one in kv.Value)
                        all.Add(new CombineInstance { mesh = one.mesh, transform = Matrix4x4.Translate(new Vector3(0f, 0f, Back + c * period)) * one.transform });
                Lay(node.name, Combined(node.name, all), kv.Key, period, drift);
            }
            DestroyImmediate(node.gameObject);
        }

        /// <summary>Join everything under a node into one mesh for each material: many small parts at the cost of a few.</summary>
        protected static void Weld(Transform node)
        {
            var by = Sorted(node);
            for (int i = node.childCount - 1; i >= 0; i--) DestroyImmediate(node.GetChild(i).gameObject);
            foreach (var kv in by) MeshKit.Child(node, node.name, Combined(node.name, kv.Value), kv.Key, Vector3.zero, Vector3.zero);
        }

        static Dictionary<Material, List<CombineInstance>> Sorted(Transform node)
        {
            var by = new Dictionary<Material, List<CombineInstance>>();
            Matrix4x4 home = node.worldToLocalMatrix;
            foreach (MeshFilter f in node.GetComponentsInChildren<MeshFilter>())
            {
                Material m = f.GetComponent<MeshRenderer>().sharedMaterial;
                if (!by.TryGetValue(m, out var list)) by[m] = list = new List<CombineInstance>();
                list.Add(new CombineInstance { mesh = f.sharedMesh, transform = home * f.transform.localToWorldMatrix });
            }
            return by;
        }

        static Mesh Combined(string name, List<CombineInstance> parts)
        {
            var m = new Mesh { name = name, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            m.CombineMeshes(parts.ToArray(), true, true);
            return m;
        }

        /// <summary>
        /// A band wound round the rail. section is its outline as (radius, along), counter-clockwise; hand is +1 or -1.
        /// </summary>
        protected static Mesh Coil(Vector2[] section, float pitch, float hand, int perTurn, float length)
        {
            var k = new MeshKit();
            int n = Mathf.CeilToInt(length / pitch * perTurn);
            for (int i = 0; i < n; i++)
            {
                float t0 = (float)i / perTurn, t1 = (i + 1f) / perTurn, mid = (t0 + t1) * 0.5f * Tunnel.TwoPi * hand;
                for (int e = 0; e < section.Length; e++)
                {
                    Vector2 p = section[e], q = section[(e + 1) % section.Length], d = q - p;
                    var face = new Vector3(Mathf.Cos(mid) * d.y, Mathf.Sin(mid) * d.y, -d.x);
                    k.Quad(On(p, t0), On(q, t0), On(q, t1), On(p, t1), face);
                }
            }
            return k.Build("coil");
            Vector3 On(Vector2 p, float turn)
            {
                float a = turn * Tunnel.TwoPi * hand;
                return new Vector3(Mathf.Cos(a) * p.x, Mathf.Sin(a) * p.x, Back + turn * pitch + p.y);
            }
        }

        /// <summary>Keep a thing square to the rail as the rail turns.</summary>
        protected Item Aim(Item it) { aimed.Add(new KeyValuePair<Item, Quaternion>(it, it.T.localRotation)); return it; }

        /// <summary>The way the rail points at depth z.</summary>
        protected Vector3 Heading(float z) => Rail.Bend(z + 3f) - Rail.Bend(z - 3f) + new Vector3(0f, 0f, 6f);

        protected sealed override void Frame(float dt, float speed)
        {
            foreach (Length l in lengths)
            {
                l.Off = Mathf.Repeat(l.Off + (speed + l.Drift) * dt, l.Period);
                float last = float.NaN;
                Vector3 bend = Vector3.zero;
                Vector3[] rest = l.Rest, now = l.Now;
                for (int i = 0; i < rest.Length; i++)
                {
                    Vector3 v = rest[i];
                    if (v.z != last) { last = v.z; bend = Rail.Bend(v.z - l.Off); }
                    now[i] = new Vector3(v.x + bend.x, v.y + bend.y, v.z - l.Off);
                }
                l.Mesh.SetVertices(now, 0, now.Length, UnityEngine.Rendering.MeshUpdateFlags.DontRecalculateBounds);
            }
            foreach (var kv in aimed) kv.Key.T.localRotation = Quaternion.LookRotation(Heading(kv.Key.Pos.z)) * kv.Value;
            Live(dt, speed);
        }

        /// <summary>Whatever moves by itself.</summary>
        protected virtual void Live(float dt, float speed) { }

        // ---------------------------------------------------------------- parts

        protected static Transform Block(Transform parent, Material mat, Vector3 pos, Vector3 size, Vector3 euler = default)
            => Part(parent, "Block", MeshKit.Box(Vector3.one), mat, pos, euler, size);
        protected static Transform Lump(Transform parent, Material mat, Vector3 pos, Vector3 size, int seed = 0, float rough = 0f, int fine = 1)
            => Part(parent, "Lump", MeshKit.Ico(1f, fine, rough, seed), mat, pos, Vector3.zero, size);
        /// <summary>A cone or spire from its base, tapering to a point.</summary>
        protected static Transform Spire(Transform parent, Material mat, Vector3 foot, Vector3 size, Vector3 euler = default, int sides = 6)
            => Part(parent, "Spire", MeshKit.Pyramid(sides, 1f, 1f), mat, foot, euler, size);
        /// <summary>A beam from one point to another.</summary>
        protected static Transform Beam(Transform parent, Material mat, Vector3 a, Vector3 b, float wide, float deep)
        {
            Transform t = Block(parent, mat, (a + b) * 0.5f, new Vector3(wide, deep, Vector3.Distance(a, b)));
            Vector3 d = b - a;
            t.localRotation = Quaternion.LookRotation(d, Mathf.Abs(d.normalized.y) > 0.95f ? Vector3.forward : Vector3.up);
            return t;
        }
        protected static Transform Joint(Transform parent, Vector3 pos)
        {
            Transform t = new GameObject("Joint").transform;
            t.SetParent(parent, false);
            t.localPosition = pos;
            return t;
        }
        protected static float Ease(float from, float to, float x) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(from, to, x));
        /// <summary>A steady pseudo-random 0..1 for a pair of whole numbers.</summary>
        protected static float Hash(int a, int b) => Mathf.Repeat(Mathf.Sin(a * 12.9898f + b * 78.233f) * 43758.547f, 1f);
    }
}
