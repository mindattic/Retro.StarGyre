using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Over the surface of a star held in a cage (RSG-T229, stage 99). The ground is fire: a sea of bright grains with dark
    /// seams, swelling and sinking, falling away on both sides to a round horizon, and all the light comes up from it. Black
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
        const int Heats = 5, Arcs = 9, FarTones = 6;

        sealed class Mast { public Transform T; public Quaternion Rest; }
        sealed class Row { public Item It; public MeshRenderer Lamps, Halos; public readonly List<Mast> Masts = new List<Mast>(); public int Turn; }
        sealed class Swell { public Item It; public Transform T; public MeshRenderer R; public float Size, Seed; }
        sealed class Flare { public Item It; public readonly List<Transform> Strands = new List<Transform>(), Drops = new List<Transform>(); public MeshRenderer Glow; public Vector2 Size; public float Seed; }

        readonly Material[] heat = new Material[Heats];
        readonly List<Row> rows = new List<Row>();
        readonly List<Swell> swells = new List<Swell>();
        readonly List<Flare> flares = new List<Flare>();
        Material girder, under, plate, fins, lamp, fire, pale, ray;
        Transform end;
        MeshRenderer limbGlow, ringGlow;
        Color sun, alarm;

        static Color Sun(Theme t) => Color.Lerp(t.Accent, new Color(1f, 0.74f, 0.32f), 0.88f);
        static float Ground(float x) => -24f - 0.0045f * x * x;

        /// <summary>The star's own colours, seam to grain. Kept under a shot's brightness.</summary>
        static Color Heat(Theme t, int i)
        {
            Color s = Sun(t), ember = Color.Lerp(t.Accent, new Color(0.62f, 0.13f, 0.03f), 0.75f);
            return Color.Lerp(ember * 0.5f, Color.Lerp(s, Color.white, 0.1f * i / (Heats - 1f)) * 0.86f, i / (Heats - 1f));
        }

        protected override void Raise()
        {
            girder = Solid(t => Color.Lerp(t.Rock, t.Background, 0.45f) * 0.42f, 0.05f, Surface.Plate, 4f);
            plate = Solid(t => t.Rock * 0.5f, 0.06f, Surface.Plate, 6f);
            under = Solid(t => Color.Lerp(t.Rock, Sun(t), 0.6f) * 0.5f, 0.55f, Surface.Plate, 4f);
            fins = Solid(t => Color.Lerp(t.Rock, new Color(0.55f, 0.16f, 0.07f), 0.55f) * 0.55f, 0.35f);
            lamp = Shine(t => Color.Lerp(t.Accent, new Color(1f, 0.16f, 0.1f), 0.5f) * 2f);
            fire = Shine(t => Color.Lerp(Sun(t), t.Accent, 0.3f) * 1.15f);
            pale = Shine(t => Color.Lerp(Sun(t), Color.white, 0.25f) * 1.25f);
            ray = Look.Halo(Color.white, 1f);
            for (int i = 0; i < Heats; i++)
            {
                int tone = i;
                heat[i] = SkyDome.Keep(Shine(t => Heat(t, tone)));       // the veil would put the star out half way to its horizon
            }
            Surface1();
            for (int i = 0; i < 22; i++) Swelling(i);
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

        /// <summary>Grains of fire, close and small under the way and larger out to the sides, over the dark red they float on.</summary>
        void Surface1()
        {
            const int cuts = 24;
            Loft("Star", Period, 16, r =>
            {
                var p = new Vector2[cuts + 1];
                for (int i = 0; i <= cuts; i++) { float u = i / (float)cuts * 2f - 1f, x = Mathf.Sign(u) * Mathf.Pow(Mathf.Abs(u), 1.4f) * 150f; p[i] = new Vector2(x, Ground(x) - 0.35f); }
                return p;
            }, new[] { heat[0], heat[1] }, (r, e) => Hash(r, e) > 0.62f ? 1 : 0, 1f);

            Transform d = Node("Grains", Vector3.zero);
            var k = new MeshKit[Heats];
            for (int i = 0; i < Heats; i++) k[i] = new MeshKit();
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side > 0 ? 0f : -4.8f;
                for (int c = 0; Mathf.Abs(x) < 140f; c++)
                {
                    float wide = 4.8f + Mathf.Abs(x) * 0.075f;
                    int along = Mathf.Max(5, Mathf.RoundToInt(Period / wide));
                    float pitch = Period / along;
                    for (int r = 0; r < along; r++)
                    {
                        int seed = c * 61 + r + (side > 0 ? 0 : 7919);
                        var at = new Vector3(x + (Hash(seed, 1) - 0.5f) * wide * 0.4f, 0f, (r + 0.5f * (c % 2) + 0.3f * (Hash(seed, 2) - 0.5f)) * pitch);
                        // Middling grains mostly; a few white hot, a few sinking.
                        float how = Hash(seed, 3) * 0.6f + 0.4f * (0.5f + 0.5f * Mathf.Sin(at.x * 0.09f + 2f * Mathf.Sin(at.z / Period * Tunnel.TwoPi)));
                        int tone = how < 0.2f ? 1 : how < 0.52f ? 2 : how < 0.82f ? 3 : 4;
                        var rim = new Vector3[7];
                        for (int a = 0; a < 7; a++)
                        {
                            float w = (a + 0.5f * Hash(seed, 4)) * Tunnel.TwoPi / 7f, reach = 0.44f + 0.12f * Hash(seed * 7 + a, 5);
                            Vector3 p = at + new Vector3(Mathf.Cos(w) * wide * reach, 0f, Mathf.Sin(w) * pitch * reach);
                            p.y = Ground(p.x);
                            rim[a] = p;
                        }
                        at.y = Ground(at.x) + 0.12f * wide;
                        for (int a = 0; a < 7; a++) k[tone].Tri(at, rim[a], rim[(a + 1) % 7], Vector3.up);
                    }
                    x += side * wide;
                }
            }
            // Spots: cold places where the field comes through, dark in the middle with a combed edge.
            for (int s = 0; s < 3; s++)
            {
                float x = new[] { -34f, 46f, 19f }[s], z = (s + 0.4f) * Period / 3f, big = new[] { 8f, 11f, 4.5f }[s];
                const int spokes = 26;
                for (int a = 0; a < spokes; a++)
                {
                    float w = a * Tunnel.TwoPi / spokes, v = (a + 1f) * Tunnel.TwoPi / spokes, reach = big * (0.85f + 0.3f * Hash(a, s + 6));
                    Vector3 P(float t, float r) { var p = new Vector3(x + Mathf.Cos(t) * r, 0f, z + Mathf.Sin(t) * r * 0.8f); p.y = Ground(p.x) + 0.12f * (4.8f + Mathf.Abs(p.x) * 0.075f) + 0.3f; return p; }
                    k[a % 2 == 0 ? 1 : 0].Tri(P(w, big * 0.5f), P(v, big * 0.5f), P((w + v) * 0.5f, reach), Vector3.up);
                    k[0].Tri(P(0f, 0f), P(w, big * 0.52f), P(v, big * 0.52f), Vector3.up);
                }
            }
            for (int i = 0; i < Heats; i++) MeshKit.Child(d, "Grains", k[i].Build("star grains"), heat[i], Vector3.zero, Vector3.zero);
            Strew(d, Period);
        }

        /// <summary>A grain that is coming up now: it swells, whitens the ground round it and sinks again.</summary>
        void Swelling(int i)
        {
            Transform t = Node("Swell", Vector3.zero);
            float x = (Hash(i, 10) * 2f - 1f) * (i % 3 == 0 ? 16f : 52f), size = 2.4f + 2.6f * Hash(i, 11) + Mathf.Abs(x) * 0.03f;
            Transform b = Part(t, "Swell", MeshKit.Ico(1f, 2, 0.12f, i % 6), heat[3 + i % 2], Vector3.zero, Vector3.zero, Vector3.one);
            MeshRenderer r = Halo(t, new Vector3(0f, 0.8f, -size), new Vector2(size * 5f, size * 2.4f));
            swells.Add(new Swell { It = Stream(t, new Vector3(x, Ground(x) - 0.3f, Back + (i + Hash(i, 12)) * Span / 22f)), T = b, R = r, Size = size, Seed = Hash(i, 13) });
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

        const int Strands = 5, Drops = 6;
        static Vector3 Loop(float u, int strand)
        {
            // Wide-shouldered, leaning a little, every strand its own height; in units of the whole loop.
            float a = u * Mathf.PI, tall = 1f - 0.13f * strand + 0.05f * Mathf.Sin(strand * 2.3f);
            return new Vector3(-0.5f * Mathf.Cos(a) * (1f + 0.35f * Mathf.Sin(a)) * (1f - 0.07f * strand) + 0.1f * Mathf.Sin(a) * Mathf.Sin(strand * 1.7f), Mathf.Pow(Mathf.Max(0f, Mathf.Sin(a)), 0.75f) * tall, 0.05f * Mathf.Sin(a * 2f + strand * 1.9f));
        }

        /// <summary>A loop of fire standing off the star, outside the cage, with drops of it running back down.</summary>
        void Prominence(int i)
        {
            float side = i % 2 * 2f - 1f, x = side * (62f + 34f * Hash(i, 20)), wide = 26f + 18f * Hash(i, 21), high = 40f + 34f * Hash(i, 22);
            Transform t = Node("Prominence", Vector3.zero);
            var f = new Flare { Size = new Vector2(wide, high), Seed = Hash(i, 23) };
            for (int s = 0; s < Strands; s++)
            {
                int strand = s;
                Mesh ribbon = MeshKit.Keep("prominence " + s, () =>
                {
                    var k = new MeshKit();
                    const int n = 30;
                    Vector3 Across(float w)
                    {
                        Vector3 d = Loop(Mathf.Min(1f, w + 0.02f), strand) - Loop(Mathf.Max(0f, w - 0.02f), strand);
                        return new Vector3(-d.y, d.x, 0f).normalized * ((0.03f - 0.0035f * strand) * Mathf.Pow(Mathf.Max(0f, Mathf.Sin(w * Mathf.PI)), 0.6f) * (1f + 0.5f * Mathf.Sin(w * 23f + strand * 2f)));
                    }
                    for (int j = 0; j < n; j++)
                    {
                        float u = j / (float)n, v = (j + 1f) / n;
                        Vector3 a = Loop(u, strand), b = Loop(v, strand), p = Across(u), q = Across(v);
                        k.Quad(a - p, a + p, b + q, b - q, Vector3.back);
                        k.Quad(a - p, a + p, b + q, b - q, Vector3.forward);
                    }
                    return k.Build("prominence");
                });
                f.Strands.Add(Part(t, "Fire", ribbon, s % 2 == 0 ? fire : heat[2], Vector3.zero, Vector3.zero, Vector3.one));
            }
            for (int k = 0; k < Drops; k++) f.Drops.Add(Part(t, "Falling Fire", MeshKit.Octa(1f, 1f, 1f), pale, Vector3.zero, Vector3.zero, Vector3.one));
            f.Glow = Halo(t, new Vector3(0f, high * 0.25f, -2f), new Vector2(wide * 3f, high * 1.5f));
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
            var gold = new Material[FarTones];
            for (int i = 0; i < FarTones; i++) { float u = i / (FarTones - 1f); gold[i] = Distant(t => Color.Lerp(Heat(t, 1), Color.Lerp(Sun(t), Color.white, 0.4f) * 1.45f, u * u)); }
            Material iron = Distant(t => t.Background * 0.7f), night = Distant(t => Color.black), hoop = Distant(t => Color.Lerp(Sun(t), Color.white, 0.65f) * 1.9f), hoopDim = Distant(t => Color.Lerp(Sun(t), Color.white, 0.3f) * 0.95f), red = Distant(t => Color.Lerp(t.Accent, new Color(1f, 0.16f, 0.1f), 0.5f) * 1.9f);
            var k = new MeshKit[FarTones];
            for (int i = 0; i < FarTones; i++) k[i] = new MeshKit();
            const int cuts = 64;
            float[] down = { 0f, 0.5f, 1.3f, 2.5f, 4.2f, 6.6f, 10f, 15f, 44f };
            for (int c = 0; c < cuts; c++)
            {
                float x0 = (c / (float)cuts * 2f - 1f) * 150f, x1 = ((c + 1f) / cuts * 2f - 1f) * 150f;
                for (int r = 0; r + 1 < down.Length; r++)
                    // Hottest along the very edge, broken into grains drawn flat by distance.
                    k[Mathf.Clamp(5 - r + (Hash(c + r * 3, r + 30) > 0.6f ? 1 : 0) - (Hash(c * 3 + r, r + 31) > 0.72f ? 1 : 0), 1, FarTones - 1)].Quad(new Vector3(x0, Limb(x0) - down[r], 0f), new Vector3(x1, Limb(x1) - down[r], 0f), new Vector3(x1, Limb(x1) - down[r + 1], 0f), new Vector3(x0, Limb(x0) - down[r + 1], 0f), Vector3.back);
                // Spicules: a ragged fringe of small flames.
                for (int j = 0; j < 3; j++)
                {
                    float x = Mathf.Lerp(x0, x1, (j + Hash(c, j + 32)) / 3f), h = 0.6f + 1.6f * Hash(c * 3 + j, 33);
                    k[3].Tri(new Vector3(x - 0.4f, Limb(x) - 0.3f, 0.2f), new Vector3(x + 0.4f, Limb(x) - 0.3f, 0.2f), new Vector3(x + 0.7f * (Hash(c, j + 34) - 0.5f), Limb(x) + h, 0.2f), Vector3.back);
                }
            }
            for (int i = 0; i < FarTones; i++) MeshKit.Child(end, "Limb", k[i].Build("star limb"), gold[i], Vector3.zero, Vector3.zero);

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
            limbGlow = Halo(end, new Vector3(0f, -13f, -13f), new Vector2(330f, 44f));
            ringGlow = Halo(end, aim + new Vector3(0f, -4f, -8f), new Vector2(96f, 26f));
        }

        // ---------------------------------------------------------------- motion

        static float Seen(float z) => Ease(114f, 72f, z) * Ease(-13f, 6f, z);

        protected override void Live(float dt, float speed)
        {
            // The star boils: its tones breathe, each at its own time.
            Theme now = Rail.CurrentTheme;
            for (int i = 1; i < Heats; i++) { Color c = Heat(now, i) * (1f + 0.1f * Mathf.Sin(Clock * (0.9f + 0.23f * i) + i * 2.1f)); c.a = 1f; heat[i].SetColor(BaseColor, c); }
            foreach (Swell s in swells)
            {
                float t = Mathf.Repeat(Clock * 0.21f + s.Seed, 1f), up = Ease(0f, 0.45f, t) * Ease(1f, 0.6f, t);
                s.T.localScale = new Vector3(s.Size * (0.55f + 0.45f * up), s.Size * 0.42f * up + 0.01f, s.Size * (0.55f + 0.45f * up));
                Look.Fade(s.R, sun * (0.3f * up * Seen(s.It.Pos.z)), Color.black, 0.999f);
            }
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
                float t = Mathf.Repeat(Clock * 0.07f + f.Seed, 1f), high = 0f;
                for (int i = 0; i < f.Strands.Count; i++)
                {
                    float late = 0.02f * i, up = Ease(late, 0.24f + late, t) * (0.86f + 0.14f * Ease(0.2f, 0.7f, t)) * Ease(1f - late, 0.72f - late, t);
                    high = Mathf.Max(high, up);
                    f.Strands[i].localScale = new Vector3(f.Size.x * (0.7f + 0.3f * up), Mathf.Max(0.01f, f.Size.y * up), f.Size.x);
                }
                for (int i = 0; i < f.Drops.Count; i++)
                {
                    float u = Mathf.Repeat(Clock * 0.16f + i / (float)f.Drops.Count, 1f), fall = 0.5f + 0.5f * u * u * (i % 2 * 2 - 1);
                    Vector3 p = Loop(fall, i % Strands), ahead = Loop(Mathf.Clamp01(fall + 0.02f * (i % 2 * 2 - 1)), i % Strands) - p;
                    f.Drops[i].localPosition = Vector3.Scale(p, new Vector3(f.Size.x, f.Size.y * high, f.Size.x));
                    f.Drops[i].localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(ahead.y * f.Size.y, ahead.x * f.Size.x) * Mathf.Rad2Deg);
                    f.Drops[i].localScale = new Vector3(0.8f + 2f * u, 0.32f, 0.32f) * (high * Ease(1f, 0.9f, u));
                }
                Look.Fade(f.Glow, sun * (0.2f * high * Seen(f.It.Pos.z)), Color.black, 0.999f);
            }
            Horizon(end, FarOff);
            Look.Fade(limbGlow, sun * 0.42f, Color.black, 0.999f);
            Look.Fade(ringGlow, sun * (0.3f + 0.05f * Mathf.Sin(Clock * 1.3f)), Color.black, 0.999f);
        }
        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
    }
}
