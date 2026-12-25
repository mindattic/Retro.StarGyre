using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Over the surface of a star held in a cage (RSG-T229, stage 99). The ground is fire: a sea of small bright grains with
    /// dark lanes between, boiling, falling away on both sides to a round horizon, and all the light comes up from it. Black
    /// girder arcs of the cage go by either side and overhead, finned, clamped and joined by long trusses, with transmitter
    /// masts standing on them that all lean one way and fold a few degrees row by row, red lamp first. They are aimed at the
    /// Last Ring, a thin bright hoop over the horizon with nothing in it but black. Beyond the cage prominences climb, hang and
    /// pour back. The star itself is drawn past the distance veil, so the far arcs stand against it as silhouettes.
    /// </summary>
    public sealed class CaptiveStar : Winding
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() => Biomes.Add<CaptiveStar>(Scenery.CaptiveStar, new Biome
        {
            Stars = true, FogStart = 60f, FogEnd = 260f, Natural = Kin.Hull, Beams = Kin.Truss, Room = 16f,
            Round = new Surrounds.Place { Banks = 8, Thick = 0.1f, Size = 34f, Tint = 0.4f, From = 200f, To = 340f }
        });

        const float Period = Span * 0.5f, RowEvery = 1.05f, FoldFor = 3.2f;
        const int Heats = 5, Arcs = 9;

        sealed class Mast { public Transform T; public Quaternion Rest; }
        sealed class Row { public Item It; public MeshRenderer Lamps, Halos; public readonly List<Mast> Masts = new List<Mast>(); public int Turn; }
        sealed class Flare { public Item It; public readonly List<MeshRenderer> Strands = new List<MeshRenderer>(), Drops = new List<MeshRenderer>(); public MeshRenderer Glow, Foot; public Vector2 Size; public float Seed; }

        readonly List<Row> rows = new List<Row>();
        readonly List<Flare> flares = new List<Flare>();
        Material girder, under, plate, fins, lamp, fire, ray, surface, limb, plasma, spray;
        Transform end;
        MeshRenderer limbGlow, limbCore, ringGlow;
        Color sun, alarm;

        static Color Sun(Theme t) => Color.Lerp(t.Accent, new Color(1f, 0.74f, 0.32f), 0.88f);
        const float Fall = 0.0045f;
        static float Ground(float x) => -24f - Fall * x * x;

        /// <summary>The star's own colours, seam to grain. Kept under a shot's brightness.</summary>
        static Color Heat(Theme t, int i)
        {
            Color s = Sun(t), ember = Color.Lerp(t.Accent, new Color(0.62f, 0.13f, 0.03f), 0.75f);
            return Color.Lerp(ember * 0.5f, Color.Lerp(s, Color.white, 0.1f * i / (Heats - 1f)) * 0.86f, i / (Heats - 1f));
        }

        const int SkyQueue = 2950;

        /// <summary>One of the star's own shaders, or its plain colour where they cannot run.</summary>
        Material Fire(string shader, System.Func<Theme, Color> plain, int queue)
        {
            Shader s = Resources.Load<Shader>("Shaders/" + shader);
            Material m = s != null && s.isSupported ? new Material(s) { name = shader } : Shine(plain);
            m.renderQueue = queue;
            return m;
        }

        protected override void Raise()
        {
            girder = Solid(t => Color.Lerp(t.Rock, t.Background, 0.45f) * 0.42f, 0.05f, Surface.Plate, 4f);
            plate = Solid(t => t.Rock * 0.5f, 0.06f, Surface.Plate, 6f);
            under = Solid(t => Color.Lerp(t.Rock, Sun(t), 0.6f) * 0.5f, 0.55f, Surface.Plate, 4f);
            fins = Solid(t => Color.Lerp(t.Rock, new Color(0.55f, 0.16f, 0.07f), 0.55f) * 0.55f, 0.35f);
            lamp = Shine(t => Color.Lerp(t.Accent, new Color(1f, 0.16f, 0.1f), 0.5f) * 2f);
            fire = Shine(t => Color.Lerp(Sun(t), t.Accent, 0.3f) * 1.15f);
            ray = Look.Halo(Color.white, 1f);
            // The veil would put the star out half way to its horizon, so all of it is drawn after that.
            surface = Fire("StarSurface", t => Heat(t, 3), SkyQueue);
            limb = Fire("StarSurface", t => Color.Lerp(Sun(t), Color.white, 0.4f) * 1.45f, SkyQueue);
            plasma = Fire("Plasma", t => Color.Lerp(Sun(t), t.Accent, 0.3f) * 0.8f, SkyQueue + 5);
            spray = Fire("Plasma", t => Color.Lerp(Sun(t), Color.white, 0.3f), SkyQueue + 5);
            surface.SetFloat("_Ride", 1f);
            limb.SetFloat("_Edge", 1f);
            plasma.SetFloat("_Speed", 0.07f);
            spray.SetFloat("_Speed", 0.3f);
            spray.SetFloat("_Knots", 2f);
            foreach (Material m in new[] { surface, limb })
            {
                m.SetFloat("_Bend", Fall);
                m.SetFloat("_Period", Period);
                // Spots: cold places where the field comes through.
                m.SetVector("_SpotA", new Vector4(-36f, 14f, 9f, 0f));
                m.SetVector("_SpotB", new Vector4(47f, 52f, 12f, 0f));
                m.SetVector("_SpotC", new Vector4(20f, 88f, 5f, 0f));
            }
            Surface1();
            Trusses();
            for (int i = 0; i < Arcs; i++) Arc(i);
            for (int i = 0; i < 7; i++) Prominence(i);
            for (int i = 0; i < 34; i++)
                Stream("Plasma", MeshKit.Octa(1f, 1f, 1f), fire, Around(AnyAngle, Random.Range(13f, 27f), AnyZ), Vector3.zero, new Vector3(0.045f, 0.045f, Random.Range(1.4f, 3.6f)), default, Random.Range(1.4f, 2f));
            LastRing();
        }

        protected override void Dress(Theme t)
        {
            base.Dress(t);
            sun = Sun(t);
            alarm = Color.Lerp(t.Accent, new Color(1f, 0.16f, 0.1f), 0.5f);
            foreach (Material m in new[] { surface, limb })
            {
                m.SetColor("_Lane", Color.Lerp(sun, new Color(0.7f, 0.14f, 0.02f), 0.82f) * 0.78f);
                m.SetColor("_Grain", Color.Lerp(sun, new Color(1f, 0.46f, 0.1f), 0.6f) * 0.95f);
                m.SetColor("_Hot", Color.Lerp(sun, Color.white, 0.4f) * 1.05f);
                m.SetColor("_Blaze", Color.Lerp(sun, Color.white, 0.5f) * 1.9f);
            }
            foreach (Material m in new[] { plasma, spray }) m.SetColor("_Core", Color.Lerp(sun, Color.white, 0.4f) * 1.4f);
            spray.SetColor(BaseColor, sun * 1.1f);
        }

        static void Put(Transform on, string name, Sculpt s, Material m) => MeshKit.Child(on, name, s.Done("star " + name), m, Vector3.zero, Vector3.zero);
        MeshRenderer Halo(Transform on, Vector3 at, Vector2 size) => Part(on, "Light", Look.HaloCard, ray, at, Vector3.zero, new Vector3(size.x, size.y, 1f)).GetComponent<MeshRenderer>();

        /// <summary>The same shape in two materials: whatever faces the fire below is lit by it.</summary>
        void PutLit(Transform on, string name, Sculpt s, Material above)
        {
            Mesh whole = s.Done("star " + name);
            Vector3[] v = whole.vertices;
            int[] t = whole.triangles;
            var top = new MeshKit();
            var low = new MeshKit();
            int tops = 0, lows = 0;
            for (int i = 0; i < t.Length; i += 3)
            {
                Vector3 a = v[t[i]], b = v[t[i + 1]], c = v[t[i + 2]], n = Vector3.Cross(b - a, c - a);
                if (n.normalized.y < -0.35f) { low.Tri(a, b, c, n); lows++; } else { top.Tri(a, b, c, n); tops++; }
            }
            DestroyImmediate(whole);
            if (tops > 0) MeshKit.Child(on, name, top.Build("star " + name), above, Vector3.zero, Vector3.zero);
            if (lows > 0) MeshKit.Child(on, name + " Underside", low.Build("star " + name + " under"), under, Vector3.zero, Vector3.zero);
        }

        // ---------------------------------------------------------------- the surface

        /// <summary>The ground, a coarse curved sheet: every grain, lane and spot on it is the shader's.</summary>
        void Surface1()
        {
            const int cuts = 40;
            Loft("Star", Period, 20, r =>
            {
                var p = new Vector2[cuts + 1];
                for (int i = 0; i <= cuts; i++) { float u = i / (float)cuts * 2f - 1f, x = Mathf.Sign(u) * Mathf.Pow(Mathf.Abs(u), 1.4f) * 150f; p[i] = new Vector2(x, Ground(x)); }
                return p;
            }, new[] { surface }, (r, e) => 0, 1f);
        }

        // ---------------------------------------------------------------- the cage

        // One arc from its crown down the right side: over the way, down past it, and out over the curve of the star.
        static readonly Vector2[] Line = { new Vector2(-12f, 23f), new Vector2(0f, 24.5f), new Vector2(12f, 23f), new Vector2(23f, 17f), new Vector2(30f, 7f), new Vector2(34f, -3f), new Vector2(41f, -13f), new Vector2(56f, -25f), new Vector2(78f, -40f), new Vector2(108f, -60f), new Vector2(140f, -84f) };
        static Vector3 On(float u, float side)
        {
            float v = Mathf.Clamp01(u) * (Line.Length - 3) + 1f;
            int i = Mathf.Min((int)v, Line.Length - 3);
            float f = v - i;
            Vector2 a = Line[i - 1], b = Line[i], c = Line[i + 1], d = Line[i + 2];
            Vector2 p = 0.5f * (2f * b + (c - a) * f + (2f * a - 5f * b + 4f * c - d) * f * f + (3f * b - a - 3f * c + d) * f * f * f);
            return new Vector3(p.x * side, p.y, 0f);
        }
        static Vector3 Out(float u, float side)
        {
            Vector3 d = On(Mathf.Min(u + 0.01f, 1f), side) - On(Mathf.Max(u - 0.01f, 0f), side);
            Vector3 n = new Vector3(-d.y, d.x, 0f).normalized * side;
            return u < 0.01f ? Vector3.up : n;
        }

        /// <summary>One arc: a laced box girder with clamps, cooling fins on its flanks, and the masts that stand on it.</summary>
        void Arc(int i)
        {
            Transform t = Node("Cage Arc", Vector3.zero);
            var frame = new Sculpt();
            var box = new Sculpt();
            var cool = new Sculpt();
            const int n = 30;
            for (int s = -1; s <= 1; s += 2)
                for (int k = 0; k < n; k++)
                {
                    float u = k / (float)n, v = (k + 1f) / n;
                    Vector3 a = On(u, s), b = On(v, s), oa = Out(u, s), ob = Out(v, s);
                    for (int e = 0; e < 4; e++)
                    {
                        float up = e < 2 ? 1.5f : -1.5f, z = e % 2 == 0 ? 1.7f : -1.7f;
                        frame.Beam(a + oa * up + Vector3.forward * z, b + ob * up + Vector3.forward * z, e < 2 ? 0.55f : 0.75f);
                    }
                    bool odd = k % 2 == 1;
                    for (int z = -1; z <= 1; z += 2) frame.Beam(a + oa * (odd ? 1.5f : -1.5f) + Vector3.forward * z * 1.7f, b + ob * (odd ? -1.5f : 1.5f) + Vector3.forward * z * 1.7f, 0.34f);
                    for (int r = -1; r <= 1; r += 2) frame.Beam(a + oa * r * 1.5f + Vector3.forward * (odd ? 1.7f : -1.7f), b + ob * r * 1.5f + Vector3.forward * (odd ? -1.7f : 1.7f), 0.3f);
                    Quaternion q = Quaternion.LookRotation(Vector3.forward, oa);
                    if (k % 5 == 2)
                    {
                        // A clamp: a heavy collar round the whole girder, bolted.
                        box.Box(a, new Vector3(1.6f, 4.1f, 4.5f), q).Box(a + oa * 2.2f, new Vector3(2.4f, 0.6f, 3.2f), q);
                        for (int z = -1; z <= 1; z += 2) box.Box(a - oa * 2.1f + Vector3.forward * z * 1.4f, new Vector3(0.9f, 0.7f, 0.7f), q);
                    }
                    else if (k % 5 == 4 && k > 6)
                        for (int f = 0; f < 6; f++) cool.Box(a + oa * 2.7f + (b - a) * (f / 6f), new Vector3(0.14f, 2.6f, 5.4f - 0.5f * Mathf.Abs(f - 2.5f)), q);
                }
            box.Box(new Vector3(0f, 24.5f, 0f), new Vector3(3.4f, 4.4f, 4.8f)).Box(new Vector3(0f, 21.9f, 0f), new Vector3(2f, 0.9f, 2.4f));
            PutLit(t, "Girder", frame, girder);
            PutLit(t, "Clamps", box, plate);
            Put(t, "Cooling Fins", cool, fins);
            for (int s = -1; s <= 1; s += 2) Kitbash.Of("SpaceExcalibur_Tiny_Thrusters").Fit(3.4f).Coat(plate).Put(t, On(0.4f, s) + Out(0.4f, s) * 2.8f, new Vector3(0f, 180f, 0f));
            Weld(t);

            var row = new Row { Turn = i };
            var lights = new List<CombineInstance>();
            var glows = new List<CombineInstance>();
            float[] where = { 0.09f, 0.27f, 0.46f, 0.62f };
            foreach (float u in where)
                for (int s = -1; s <= 1; s += 2)
                {
                    Vector3 o = Out(u, s), foot = On(u, s) + o * 2f, aim = (o * 0.75f + Vector3.forward * 0.8f + Vector3.up * 0.15f).normalized;
                    float tall = u < 0.2f ? 13f : 15f + 4f * Hash(i, (int)(u * 100f));
                    Transform m = Joint(t, foot);
                    m.localRotation = Quaternion.LookRotation(aim, o);
                    m.localScale = Vector3.one * (tall / 16f);
                    MeshKit.Child(m, "Mast", MastMesh(), girder, Vector3.zero, Vector3.zero);
                    MeshKit.Child(m, "Mast Heads", HeadMesh(), plate, Vector3.zero, Vector3.zero);
                    row.Masts.Add(new Mast { T = m, Rest = m.localRotation });
                    // Its lamp stands at the foot, so a fold never carries it off.
                    lights.Add(new CombineInstance { mesh = MeshKit.Octa(0.5f, 0.7f, 0.5f), transform = Matrix4x4.Translate(foot + o * 1.1f + Vector3.back * 1.4f) });
                    glows.Add(new CombineInstance { mesh = Look.HaloCard, transform = Matrix4x4.TRS(foot + o * 1.1f + Vector3.back * 2.2f, Quaternion.identity, Vector3.one * 7f) });
                }
            MeshRenderer Joined(string name, List<CombineInstance> all, Material mat)
            {
                var j = new Mesh { name = name };
                j.CombineMeshes(all.ToArray(), true, true);
                return MeshKit.Child(t, name, j, mat, Vector3.zero, Vector3.zero).GetComponent<MeshRenderer>();
            }
            row.Lamps = Joined("Row Lamps", lights, lamp);
            row.Halos = Joined("Lamplight", glows, ray);
            row.It = Aim(Stream(t, new Vector3(0f, 0f, Back + (i + 0.5f) * Span / Arcs)));
            rows.Add(row);
        }

        /// <summary>A transmitter mast 16 long up +z: a tapering three-legged lattice, stayed at the foot.</summary>
        static Mesh MastMesh() => MeshKit.Keep("star mast", () =>
        {
            var s = new Sculpt();
            const int bays = 8;
            Vector3 Leg(int k, float z) { float a = k * Tunnel.TwoPi / 3f + Mathf.PI * 0.5f, r = Mathf.Lerp(1.15f, 0.2f, z / 16f); return new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, z); }
            for (int b = 0; b < bays; b++)
            {
                float z0 = b * 14f / bays, z1 = (b + 1f) * 14f / bays;
                for (int k = 0; k < 3; k++) s.Beam(Leg(k, z0), Leg(k, z1), 0.24f).Beam(Leg(k, z0), Leg(k + 1, z1), 0.13f).Beam(Leg(k, z1), Leg(k + 1, z1), 0.13f);
            }
            s.Beam(new Vector3(0f, 0f, 13.5f), new Vector3(0f, 0f, 18.5f), 0.14f).Box(new Vector3(0f, 0f, 0f), new Vector3(3f, 3f, 0.8f)).Box(new Vector3(0f, 0f, -0.7f), new Vector3(2f, 2f, 0.8f));
            for (int k = 0; k < 3; k++) { float a = k * Tunnel.TwoPi / 3f + Mathf.PI * 0.5f; s.Beam(new Vector3(Mathf.Cos(a) * 1.6f, Mathf.Sin(a) * 1.6f, 0.2f), Leg(k, 5f), 0.18f); }
            return s.Done("star mast");
        });

        /// <summary>What it sends with: spars of short rods, and a horn at the head.</summary>
        static Mesh HeadMesh() => MeshKit.Keep("star mast heads", () =>
        {
            var s = new Sculpt();
            for (int k = 0; k < 4; k++)
            {
                float z = 7f + k * 2.1f, w = 2.6f - 0.42f * k;
                s.Beam(new Vector3(-w, 0f, z), new Vector3(w, 0f, z), 0.2f);
                for (int e = -1; e <= 1; e += 2) s.Box(new Vector3(e * w, 0f, z + 0.3f), new Vector3(0.36f, 1.1f, 0.9f)).Box(new Vector3(e * w * 0.55f, 0f, z + 0.2f), new Vector3(0.28f, 0.8f, 0.6f));
            }
            s.Lathe(new[] { new Vector2(0.18f, 0f), new Vector2(0.24f, 0.8f), new Vector2(0.5f, 1.5f), new Vector2(1.15f, 2.1f), new Vector2(1.22f, 2.06f) }, 12, new Vector3(0f, 0f, 13.8f), Quaternion.Euler(90f, 0f, 0f));
            return s.Done("star mast heads");
        });

        /// <summary>The long trusses that tie arc to arc, at the crown, the shoulders and the hips.</summary>
        void Trusses()
        {
            Transform d = Node("Cage Truss", Vector3.zero);
            var frame = new Sculpt();
            var box = new Sculpt();
            const int bays = 20;
            foreach (float u in new[] { 0.17f, 0.4f, 0.58f })
                for (int s = -1; s <= 1; s += 2)
                {
                    Vector3 c = On(u, s) - Out(u, s) * (u < 0.2f ? 0.4f : 1.2f), o = Out(u, s), w = Vector3.Cross(o, Vector3.forward);
                    for (int b = 0; b < bays; b++)
                    {
                        float z0 = b * Period / bays, z1 = (b + 1f) * Period / bays;
                        Vector3 A(int k, float z) => c + (k == 0 ? o * 0.9f : (k == 1 ? w : -w) * 0.95f - o * 0.6f) + Vector3.forward * z;
                        for (int k = 0; k < 3; k++) frame.Beam(A(k, z0), A(k, z1), 0.36f).Beam(A(k, z0), A((k + 1 + b % 2) % 3, z1), 0.2f);
                        if (b % 5 == 1) box.Box(c + Vector3.forward * (z0 + 2f), new Vector3(2.4f, 2f, 3.4f), Quaternion.LookRotation(Vector3.forward, o)).Box(c + o * 1.2f + Vector3.forward * (z0 + 2f), new Vector3(1.2f, 0.7f, 2.2f), Quaternion.LookRotation(Vector3.forward, o));
                    }
                }
            PutLit(d, "Truss", frame, girder);
            PutLit(d, "Boxes", box, plate);
            Strew(d, Period);
        }

        // ---------------------------------------------------------------- prominences

        const int Strands = 5, Threads = 7, Drops = 14;
        static Vector3 Loop(float u, int strand)
        {
            // Wide-shouldered, leaning a little, every strand its own height; in units of the whole loop.
            float a = u * Mathf.PI, tall = 1f - 0.13f * strand + 0.05f * Mathf.Sin(strand * 2.3f);
            return new Vector3(-0.5f * Mathf.Cos(a) * (1f + 0.35f * Mathf.Sin(a)) * (1f - 0.07f * strand) + 0.1f * Mathf.Sin(a) * Mathf.Sin(strand * 1.7f), Mathf.Pow(Mathf.Max(0f, Mathf.Sin(a)), 0.75f) * tall, 0.05f * Mathf.Sin(a * 2f + strand * 1.9f));
        }

        /// <summary>One strand: a few fine threads twisting about each other in a wide faint glow, all on one mesh for the plasma shader.</summary>
        static Mesh StrandMesh(int strand) => MeshKit.Keep("plasma strand " + strand, () =>
        {
            var v = new List<Vector3>();
            var uv = new List<Vector2>();
            var c = new List<Color>();
            var t = new List<int>();
            const int n = 48;
            for (int k = 0; k < Threads; k++)
            {
                bool veil = k == 0;
                int seed = strand * Threads + k, first = v.Count;
                float half = veil ? 0.085f : 0.008f + 0.012f * Hash(seed, 40), strong = veil ? 0.2f : 0.55f + 0.45f * Hash(seed, 41);
                Vector3 At(float w)
                {
                    float free = Mathf.Sin(w * Mathf.PI), wander = veil ? 0f : 0.055f * free * Mathf.Sin(w * (5f + 6f * Hash(seed, 42)) + seed * 1.7f);
                    Vector3 p = Loop(w, strand);
                    return p + new Vector3(p.x * 0.5f, p.y - 0.2f, 0f).normalized * wander + Vector3.forward * (0.05f * free * Mathf.Sin(w * 7f + seed));
                }
                for (int j = 0; j <= n; j++)
                {
                    float u = j / (float)n;
                    Vector3 d = At(Mathf.Min(1f, u + 0.01f)) - At(Mathf.Max(0f, u - 0.01f)), across = new Vector3(-d.y, d.x, 0f).normalized * (half * (0.45f + 0.55f * Mathf.Sin(u * Mathf.PI)));
                    // Bright at the feet, thin over the top, gone where it meets the ground.
                    var tint = new Color(seed / 32f, 0f, 0f, strong * (1f - 0.45f * Mathf.Sin(u * Mathf.PI)) * Ease(0f, 0.03f, u) * Ease(1f, 0.97f, u));
                    Vector3 at = At(u);
                    v.Add(at - across); v.Add(at + across);
                    uv.Add(new Vector2(0f, u)); uv.Add(new Vector2(1f, u));
                    c.Add(tint); c.Add(tint);
                    if (j == n) continue;
                    int q = first + j * 2;
                    t.AddRange(new[] { q, q + 1, q + 3, q, q + 3, q + 2 });
                }
            }
            var m = new Mesh { name = "plasma strand" };
            m.SetVertices(v); m.SetUVs(0, uv); m.SetColors(c); m.SetTriangles(t, 0); m.RecalculateBounds();
            return m;
        });

        /// <summary>A loop of fire standing off the star, outside the cage, with drops of it running back down.</summary>
        void Prominence(int i)
        {
            float side = i % 2 * 2f - 1f, x = side * (62f + 34f * Hash(i, 20)), wide = 26f + 18f * Hash(i, 21), high = 40f + 34f * Hash(i, 22);
            Transform t = Node("Prominence", Vector3.zero);
            var f = new Flare { Size = new Vector2(wide, high), Seed = Hash(i, 23) };
            for (int s = 0; s < Strands; s++) f.Strands.Add(Part(t, "Fire", StrandMesh(s), plasma, Vector3.zero, Vector3.zero, Vector3.one).GetComponent<MeshRenderer>());
            for (int k = 0; k < Drops; k++) f.Drops.Add(Halo(t, Vector3.zero, Vector2.one));
            f.Glow = Halo(t, new Vector3(0f, high * 0.25f, -2f), new Vector2(wide * 3f, high * 1.5f));
            f.Foot = Halo(t, new Vector3(0f, 2f, -4f), new Vector2(wide * 2.6f, 15f));
            t.localRotation = Quaternion.Euler(0f, side * 24f, -side * 7f);
            f.It = Stream(t, new Vector3(x, Ground(x) - 1f, Back + (i + 0.5f) * Span / 7f));
            flares.Add(f);
        }

        // ---------------------------------------------------------------- the horizon

        const float RingY = 19f;
        static float Limb(float x) => -11f - 0.0017f * x * x;

        /// <summary>The edge of the star, the last arcs of the cage going over it with a mast at every joint, and what they are aimed at.</summary>
        void LastRing()
        {
            end = Node("The Last Ring", Vector3.zero);
            Material iron = Distant(t => t.Background * 0.7f), night = Distant(t => Color.black), hoop = Distant(t => Color.Lerp(Sun(t), Color.white, 0.65f) * 1.9f), hoopDim = Distant(t => Color.Lerp(Sun(t), Color.white, 0.3f) * 0.95f), red = Distant(t => Color.Lerp(t.Accent, new Color(1f, 0.16f, 0.1f), 0.5f) * 1.9f);
            // The edge itself. uv says how far beyond the horizon's near side each point stands, and how much of the blaze it has:
            // the grains on it are drawn flat by distance, and it whitens to the very rim.
            var ev = new List<Vector3>();
            var eu = new List<Vector2>();
            var et = new List<int>();
            const int cuts = 64;
            float[] down = { 0f, 0.5f, 1.3f, 2.5f, 4.2f, 6.6f, 10f, 15f, 44f }, hot = { 1f, 1f, 0.86f, 0.66f, 0.46f, 0.32f, 0.24f, 0.2f, 0.2f };
            for (int c = 0; c <= cuts; c++)
                for (int r = 0; r < down.Length; r++)
                {
                    float x = (c / (float)cuts * 2f - 1f) * 150f;
                    ev.Add(new Vector3(x, Limb(x) - down[r], 0f));
                    eu.Add(new Vector2(160f / (1f + down[r] * 0.5f), hot[r]));
                    if (c == cuts || r + 1 == down.Length) continue;
                    int q = c * down.Length + r;
                    et.AddRange(new[] { q, q + down.Length, q + down.Length + 1, q, q + down.Length + 1, q + 1 });
                }
            var edge = new Mesh { name = "star limb" };
            edge.SetVertices(ev); edge.SetUVs(0, eu); edge.SetTriangles(et, 0); edge.RecalculateBounds();
            MeshKit.Child(end, "Limb", edge, limb, Vector3.zero, Vector3.zero);

            // Spicules: a fringe of small soft flames all along it, leaning together in places.
            var fringe = new Mesh { name = "star spicules" };
            var fv = new List<Vector3>();
            var fu = new List<Vector2>();
            var fc = new List<Color>();
            var ft = new List<int>();
            for (int i = 0; i < 420; i++)
            {
                float x = (i + Hash(i, 32)) / 420f * 300f - 150f, tall = 0.8f + 2.4f * Hash(i, 33) * Hash(i, 35) + (i % 53 == 0 ? 3f : 0f), half = 0.16f + 0.3f * Hash(i, 34), lean = tall * 0.5f * Mathf.Sin(x * 0.11f + 2f * Hash(i, 36));
                int q = fv.Count;
                for (int e = 0; e < 3; e++)
                {
                    float u = e * 0.5f, w = half * (1f - 0.6f * u);
                    var at = new Vector3(x + lean * u * u, Limb(x) - 0.4f + tall * u, -0.4f);
                    fv.Add(at + Vector3.left * w); fv.Add(at + Vector3.right * w);
                    fu.Add(new Vector2(0f, 0.5f + 0.5f * u)); fu.Add(new Vector2(1f, 0.5f + 0.5f * u));
                    var tint = new Color(i % 32 / 32f, 0f, 0f, 1f - u); fc.Add(tint); fc.Add(tint);
                    if (e < 2) ft.AddRange(new[] { q + e * 2, q + e * 2 + 2, q + e * 2 + 3, q + e * 2, q + e * 2 + 3, q + e * 2 + 1 });
                }
            }
            fringe.SetVertices(fv); fringe.SetUVs(0, fu); fringe.SetColors(fc); fringe.SetTriangles(ft, 0); fringe.RecalculateBounds();
            MeshKit.Child(end, "Spicules", fringe, spray, Vector3.zero, Vector3.zero);

            var bars = new Sculpt();
            var dots = new Sculpt();
            var aim = new Vector3(0f, RingY, -4f);
            for (int a = 0; a < 4; a++)
            {
                // Each arc smaller and lower than the last, its feet behind the edge.
                float rx = 78f - a * 15f, ry = 60f - a * 11.5f, z = -10f + a * 2.2f, thick = 1.25f - 0.2f * a;
                const int n = 28;
                Vector3 P(float u, float grow = 0f) { float w = Mathf.Lerp(-0.12f, Mathf.PI + 0.12f, u); return new Vector3(Mathf.Cos(w) * (rx + grow), Limb(rx) - 1f + Mathf.Sin(w) * (ry + grow), z); }
                for (int j = 0; j < n; j++)
                {
                    float u = j / (float)n, v = (j + 1f) / n;
                    bars.Beam(P(u), P(v), thick * 0.5f).Beam(P(u, -2.4f * thick), P(v, -2.4f * thick), thick * 0.5f).Beam(P(u, j % 2 == 0 ? 0f : -2.4f * thick), P(v, j % 2 == 0 ? -2.4f * thick : 0f), thick * 0.3f);
                    if (j % 3 != 1) continue;
                    // A mast on it, leaning to the ring.
                    Vector3 foot = P(u), way = ((aim - foot).normalized * 0.75f + (P(u, 1f) - foot)).normalized, head = foot + way * (7.5f - 1.3f * a);
                    bars.Tube(new[] { foot, head }, new[] { 0.55f - 0.09f * a, 0.12f }, 4);
                    Vector3 across = Vector3.Cross(way, Vector3.forward);
                    for (int q = 1; q <= 2; q++) bars.Beam(Vector3.Lerp(foot, head, 0.4f + 0.22f * q) - across * (1.2f - 0.3f * q), Vector3.Lerp(foot, head, 0.4f + 0.22f * q) + across * (1.2f - 0.3f * q), 0.2f);
                    dots.Box(foot + way * 1.2f + Vector3.back * 0.8f, Vector3.one * (0.85f - 0.12f * a));
                }
            }
            Put(end, "Far Cage", bars, iron);
            Put(end, "Far Lamps", dots, red);

            // The ring, all but edge-on: the near side thick and bright, the far side a thread, black between.
            var near = new MeshKit();
            var far = new MeshKit();
            var hole = new MeshKit();
            const int parts = 96;
            Quaternion tip = Quaternion.Euler(0f, 0f, -7f);
            Vector3 R(float a, float r, float z) => aim + tip * new Vector3(Mathf.Cos(a) * 31f * r, Mathf.Sin(a) * 5.4f * r, z);
            for (int j = 0; j < parts; j++)
            {
                float a = j * Tunnel.TwoPi / parts, b = (j + 1f) * Tunnel.TwoPi / parts, front = 0.5f - 0.5f * Mathf.Sin((a + b) * 0.5f), thin = 0.02f + 0.03f * front;
                (front > 0.35f ? near : far).Quad(R(a, 1f, 0f), R(b, 1f, 0f), R(b, 1f + thin, 0f) + Vector3.down * 0.55f * front, R(a, 1f + thin, 0f) + Vector3.down * 0.55f * front, Vector3.back);
                hole.Tri(R(0f, 0f, 0.4f), R(a, 1.005f, 0.4f), R(b, 1.005f, 0.4f), Vector3.back);
                if (j % 8 == 4) near.Quad(R(a, 0.985f, -0.2f), R(b, 0.985f, -0.2f), R(b, 1f + thin * 1.7f, -0.2f) + Vector3.down * 0.8f * front, R(a, 1f + thin * 1.7f, -0.2f) + Vector3.down * 0.8f * front, Vector3.back);
            }
            MeshKit.Child(end, "Inside", hole.Build("last ring inside"), night, Vector3.zero, Vector3.zero);
            MeshKit.Child(end, "Ring", near.Build("last ring"), hoop, Vector3.zero, Vector3.zero);
            MeshKit.Child(end, "Ring Far Side", far.Build("last ring far"), hoopDim, Vector3.zero, Vector3.zero);
            limbGlow = Halo(end, new Vector3(0f, -12f, -13f), new Vector2(330f, 60f));
            limbCore = Halo(end, new Vector3(0f, -11.5f, -14f), new Vector2(210f, 17f));
            ringGlow = Halo(end, aim + new Vector3(0f, -4f, -8f), new Vector2(96f, 26f));
        }

        // ---------------------------------------------------------------- motion

        static float Seen(float z) => Ease(114f, 72f, z) * Ease(-13f, 6f, z);

        protected override void Live(float dt, float speed)
        {
            foreach (Row r in rows)
            {
                // Its lamp comes on, then the row bends to it, holds, and straightens; the next row is already lit.
                float t = Mathf.Repeat(Clock - r.Turn * RowEvery, Arcs * RowEvery), warn = Ease(0f, 0.15f, t) * Ease(FoldFor + 0.5f, FoldFor, t), bend = Ease(0.7f, 1.35f, t) * Ease(FoldFor, FoldFor - 0.9f, t);
                float settle = t > 1.35f && t < FoldFor - 0.9f ? 1.2f * Mathf.Exp(-(t - 1.35f) * 5f) * Mathf.Sin((t - 1.35f) * 16f) : 0f;
                foreach (Mast m in r.Masts) m.T.localRotation = m.Rest * Quaternion.Euler(9f * bend + settle, 0f, 0f);
                Look.Fade(r.Lamps, alarm * Mathf.Lerp(0.55f, 2.6f, warn), Color.black, 0.999f);
                Look.Fade(r.Halos, alarm * ((0.12f + 0.6f * warn) * Seen(r.It.Pos.z)), Color.black, 0.999f);
            }
            foreach (Flare f in flares)
            {
                // Up quickly, on slowly, and down again strand by strand.
                float t = Mathf.Repeat(Clock * 0.07f + f.Seed, 1f), high = 0f, seen = Seen(f.It.Pos.z);
                for (int i = 0; i < f.Strands.Count; i++)
                {
                    float late = 0.02f * i, up = Ease(late, 0.24f + late, t) * (0.86f + 0.14f * Ease(0.2f, 0.7f, t)) * Ease(1f - late, 0.72f - late, t);
                    high = Mathf.Max(high, up);
                    f.Strands[i].transform.localScale = new Vector3(f.Size.x * (0.7f + 0.3f * up), Mathf.Max(0.01f, f.Size.y * up), f.Size.x);
                    Look.Fade(f.Strands[i], sun * (0.62f * Ease(0f, 0.35f, up) * seen), Color.black, 0.999f);
                }
                for (int i = 0; i < f.Drops.Count; i++)
                {
                    // Rain: it lets go near the top and falls faster and faster down one leg or the other.
                    float u = Mathf.Repeat(Clock * (0.12f + 0.07f * Hash(i, 45)) + i * 0.618f, 1f), way = i % 2 * 2 - 1, fall = 0.5f + way * (0.06f + 0.43f * u * u);
                    Vector3 p = Loop(fall, i % Strands), ahead = Loop(Mathf.Clamp01(fall + 0.02f * way), i % Strands) - p;
                    Transform d = f.Drops[i].transform;
                    d.localPosition = Vector3.Scale(p, new Vector3(f.Size.x, f.Size.y * high, f.Size.x)) + Vector3.back * 0.5f;
                    d.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(ahead.y * f.Size.y, ahead.x * f.Size.x) * Mathf.Rad2Deg);
                    d.localScale = new Vector3(1.6f + 6f * u, 1.1f, 1f);
                    Look.Fade(f.Drops[i], Color.Lerp(sun, Color.white, 0.3f) * (0.9f * high * Ease(0f, 0.15f, u) * Ease(1f, 0.9f, u) * seen), Color.black, 0.999f);
                }
                Look.Fade(f.Glow, sun * (0.16f * high * seen), Color.black, 0.999f);
                Look.Fade(f.Foot, sun * (0.5f * high * seen), Color.black, 0.999f);
            }
            Horizon(end, FarOff);
            Look.Fade(limbGlow, sun * (0.5f + 0.04f * Mathf.Sin(Clock * 0.7f)), Color.black, 0.999f);
            Look.Fade(limbCore, Color.Lerp(sun, Color.white, 0.4f) * 0.6f, Color.black, 0.999f);
            Look.Fade(ringGlow, sun * (0.3f + 0.05f * Mathf.Sin(Clock * 1.3f)), Color.black, 0.999f);
        }
        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
    }
}
