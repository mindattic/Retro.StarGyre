using System;
using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// A gorge with no rock in it (RSG-T227, stage 72): two walls of hanging cable, every strand as thick as a warship and
    /// under load. The cables run with the lane in long sags, three deep on each side, and each layer creeps past the next.
    /// Clamps and spacer frames hold the near ones apart, yokes carry the whole of it, and there is no floor and no roof, only
    /// more cable thinning to threads. A slow wave goes down the walls, and in each of them one cable carries a signal: blue
    /// pulses that race ahead of you to the Anchor Drum, the reel that all of it is winding on to. Past
    /// that are the Winding House and the Span (CableGorgeDistricts.cs, RSG-T253).
    /// </summary>
    public sealed partial class CableGorge : Winding
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() => Biomes.Add<CableGorge>(Scenery.CableGorge, new Biome
        {
            FogStart = 32f, FogEnd = 160f, Natural = Kin.Truss, Beams = Kin.Truss, Room = 12f,
            Round = new Surrounds.Place { Banks = 34, Thick = 0.3f, Size = 36f, Tint = 0.08f, From = 215f, To = 325f }
        });

        const float Period = Span * 0.5f, Swing = 0.9f, Inner = 14.6f;
        const float Fine = 2.6f, Lay4 = 20f;       // how closely the near cables are cut, and their twist: one turn in so many radii
        const int Signal = 3, Trail = 18;

        /// <summary>One cable: where it hangs, how thick, and how it sags along a period. side is -1, +1, or 0 for one that hangs free.</summary>
        sealed class Cable
        {
            public float Side, X, Y, R, Sag, Slope, Phase, Bulge;
            public int Turns;
            /// <summary>Its middle at a distance into the period. It only ever strays outward from X.</summary>
            public Vector3 At(float z)
            {
                float u = z / Period * Tunnel.TwoPi, x = X + Bulge * (0.5f + 0.5f * Mathf.Sin(u + Phase * 2f));
                return new Vector3(Side == 0f ? x : Side * x, Y + Sag * Mathf.Cos(u * Turns + Phase) + Slope * Mathf.Sin(u + Phase), z);
            }
            public Vector3 Along(float z) => (At(z + 0.6f) - At(z - 0.6f)).normalized;
        }

        /// <summary>A long piece that takes the wave: its points as they lie at rest.</summary>
        sealed class Waver { public Length L; public Vector3[] Still; public float Side; }
        /// <summary>Something fixed to the near cables: where it is when they are still.</summary>
        sealed class Rider { public Item It; public Vector3 Home; public float Side; }
        sealed class Pulse { public Cable On; public Length L; public Transform[] Light; public MeshRenderer[] R; public MeshRenderer Halo; public float Z; }
        sealed class Cradle { public Item It; public Transform T; public Quaternion Rest; public float Seed, Loose; }
        sealed class Mote { public Item It; public float Size, Seed; }
        sealed class Soft { public Item It; public MeshRenderer R; public float Strength; }

        readonly List<Waver> wavers = new List<Waver>();
        readonly List<Rider> riders = new List<Rider>();
        readonly List<Pulse> pulses = new List<Pulse>();
        readonly List<Cradle> cradles = new List<Cradle>();
        readonly List<Mote> motes = new List<Mote>();
        readonly List<Soft> mist = new List<Soft>();
        readonly List<MeshRenderer> warning = new List<MeshRenderer>();
        readonly Material[] strand = new Material[4];
        Material brass, iron, grease, vein, blue, lamp, cloud, ray;
        Transform end, turning;
        MeshRenderer glare, spark;
        Color signal, dust, warm;

        // ---------------------------------------------------------------- colours

        static Color Metal(Theme t) => Color.Lerp(t.Rock, new Color(0.44f, 0.4f, 0.36f), 0.35f);
        static Color Brass(Theme t) => Color.Lerp(t.Rock, new Color(0.78f, 0.52f, 0.2f), 0.55f);

        protected override void Raise()
        {
            cloud = Look.Cloud(Color.white, false);
            ray = Look.Halo(Color.white, 1f);
            run = Course();
        }

        /// <summary>The gorge itself: everything in it but the Drum.</summary>
        async void Strands()
        {
            for (int i = 0; i < strand.Length; i++)
            {
                await Slices.Breath;
                float lit = new[] { 0.62f, 0.5f, 0.36f, 0.24f }[i];
                strand[i] = Solid(t => Color.Lerp(Metal(t), Brass(t), lit * 0.5f) * lit, 0.07f, Surface.Plate, 5f);
            }
            brass = Solid(t => Brass(t) * 0.62f, 0.1f, Surface.Plate, 6f);
            iron = Solid(t => Metal(t) * 0.3f, 0.05f, Surface.Plate, 5f);
            grease = Solid(t => Color.Lerp(t.Background, t.Rock, 0.25f) * 0.7f, 0.04f);
            vein = Shine(t => t.Accent * 0.6f);
            blue = Shine(t => Color.Lerp(t.Accent, Color.white, 0.2f) * 1.9f);
            lamp = Shine(t => Color.Lerp(Brass(t), new Color(1f, 0.75f, 0.4f), 0.6f) * 1.4f);
            Walls();
            Threads();
            await Slices.Breath;
            for (int i = 0; i < 5; i++) Yoke(i);
            await Slices.Breath;
            for (int i = 0; i < 5; i++) Basket(i);
            Air();
        }

        protected override void Dress(Theme t)
        {
            Take(run, t);
            base.Dress(t);
            signal = t.Accent;
            warm = Color.Lerp(Brass(t), new Color(1f, 0.7f, 0.35f), 0.5f);
            dust = Color.Lerp(t.Fog, t.Rock, 0.35f);
        }

        // ---------------------------------------------------------------- cable

        /// <summary>
        /// Laid cable: four strands twisted round each other, with the valleys between them winding along it. The twist comes
        /// round again in a period, so the piece repeats.
        /// </summary>
        static Mesh Rope(List<Cable> all, float step, int lobes, float lay)
        {
            var v = new List<Vector3>();
            var n = new List<Vector3>();
            var tris = new List<int>();
            int sides = lobes > 0 ? lobes * 3 : 6, rows = Mathf.RoundToInt(Period / step);
            step = Period / rows;
            int count = Mathf.CeilToInt((Span + Period) / step) + 1;
            foreach (Cable c in all)
            {
                int first = v.Count;
                float round = lobes > 0 ? Mathf.Round(Period / (lay * c.R) * lobes) / lobes : 0f;
                for (int r = 0; r < count; r++)
                {
                    float z = r * step, into = Mathf.Repeat(z, Period);
                    Vector3 at = c.At(into), along = c.Along(into), side = Vector3.Cross(Vector3.up, along).normalized, up = Vector3.Cross(along, side);
                    at.z = Back + z;
                    for (int k = 0; k < sides; k++)
                    {
                        float turn = (z / Period * round + (float)k / sides) * Tunnel.TwoPi, deep = lobes > 0 && k % 3 == 0 ? 0.74f : 1f;
                        // The points either side of a crest lean toward the valleys, so each strand is lit as a round thing.
                        float lean = lobes > 0 && k % 3 != 0 ? (k % 3 == 1 ? -0.55f : 0.55f) : 0f;
                        Vector3 p = at + (side * Mathf.Cos(turn) + up * Mathf.Sin(turn)) * (c.R * deep);
                        p.z = at.z;     // a ring at one depth bends and sways as one
                        v.Add(p);
                        n.Add(side * Mathf.Cos(turn + lean) + up * Mathf.Sin(turn + lean));
                    }
                }
                for (int r = 0; r + 1 < count; r++)
                    for (int k = 0; k < sides; k++)
                    {
                        int a = first + r * sides + k, b = first + r * sides + (k + 1) % sides, d = a + sides, e = b + sides;
                        tris.Add(a); tris.Add(b); tris.Add(e);
                        tris.Add(a); tris.Add(e); tris.Add(d);
                    }
            }
            var m = new Mesh { name = "cable", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            m.SetVertices(v);
            m.SetNormals(n);
            m.SetTriangles(tris, 0);
            Face(m);
            return m;
        }

        /// <summary>Turn the faces to look the way their normals do.</summary>
        static void Face(Mesh m)
        {
            Vector3[] v = m.vertices, n = m.normals;
            int[] t = m.triangles;
            Vector3 a = v[t[0]], turned = Vector3.Cross(v[t[1]] - a, v[t[2]] - a);
            if (Vector3.Dot(turned, n[t[0]] + n[t[1]] + n[t[2]]) >= 0f) return;
            for (int i = 0; i < t.Length; i += 3) (t[i + 1], t[i + 2]) = (t[i + 2], t[i + 1]);
            m.triangles = t;
        }

        Length Hang(string name, Mesh mesh, Material mat, float drift, float side)
        {
            Length l = Lay(name, mesh, mat, Period, drift);
            // Everything on one side of the lane says so, or each frame it would be searched for the ship, which it never nears.
            float from = float.MaxValue, to = float.MinValue;
            foreach (Vector3 v in l.Rest) { from = Mathf.Min(from, v.x); to = Mathf.Max(to, v.x); }
            if (from > 13f || to < -13f) mesh.bounds = new Bounds(new Vector3(from > 13f ? 363f : -363f, 0f, 80f), Vector3.one * 700f);
            if (side != 0f) wavers.Add(new Waver { L = l, Still = (Vector3[])l.Rest.Clone(), Side = side });
            return l;
        }

        void Walls()
        {
            for (int s = -1; s <= 1; s += 2)
            {
                float side = s;
                int me = s > 0 ? 50 : 0;
                // Near: the ones you fly beside, close packed, no two sagging alike.
                var near = new List<Cable>();
                for (int i = 0; i < 7; i++)
                {
                    float r = i == Signal ? 1.95f : 1.25f + 0.65f * Hash(i, me + 1);
                    near.Add(new Cable
                    {
                        Side = side, X = Inner + r + 0.3f, Y = -25f + 8.2f * i + 1.4f * (Hash(i, me + 2) - 0.5f), R = r,
                        Sag = i == Signal ? 1.8f : 2.2f + 1.8f * Hash(i, me + 3), Slope = 1.6f * (Hash(i, me + 4) - 0.5f), Phase = Hash(i, me + 5) * 2.4f + s, Bulge = 1.2f + 1.6f * Hash(i, me + 6), Turns = 1 + i % 2
                    });
                }
                var a = new List<Cable>();
                var b = new List<Cable>();
                for (int i = 0; i < near.Count; i++) (i % 2 == 0 ? a : b).Add(near[i]);
                Hang("Cable", Rope(a, Fine, 4, Lay4), strand[0], 0f, side);
                Length carries = Hang("Cable", Rope(b, Fine, 4, Lay4), strand[1], 0f, side);
                Vein(near[Signal], side);
                Fittings(near, side, me);
                for (int k = 0; k < 2; k++) Send(near[Signal], carries, k * 78f + (s > 0 ? 0f : 37f));

                // Behind them a second and a third layer, each on its own slope and each creeping its own way.
                var mid = new List<Cable>();
                for (int i = 0; i < 8; i++)
                {
                    float r = 1.7f + 0.8f * Hash(i, me + 11);
                    mid.Add(new Cable { Side = side, X = 20.8f + 2.4f * Hash(i, me + 12), Y = -34f + 9f * i, R = r, Sag = 3f + 2f * Hash(i, me + 13), Slope = 3f, Phase = 1.6f + Hash(i, me + 14) * 2.6f, Bulge = 2f, Turns = 1 });
                }
                Hang("Cable Behind", Rope(mid, 5.5f, 4, 27f), strand[2], -3.2f, 0f);
                var far = new List<Cable>();
                for (int i = 0; i < 10; i++)
                {
                    float r = 1.5f + 1.2f * Hash(i, me + 21);
                    far.Add(new Cable { Side = side, X = 30f + 9f * Hash(i, me + 22), Y = -60f + 13f * i, R = r, Sag = 5f, Slope = 4f, Phase = Hash(i, me + 23) * 6.3f, Bulge = 5f, Turns = 1 });
                }
                Hang("Far Cable", Rope(far, 7f, 3, 36f), strand[3], 2.6f, 0f);
            }
        }

        /// <summary>Strands with nothing under them or over them but more of the same, down to threads.</summary>
        void Threads()
        {
            var thin = new List<Cable>();
            var stout = new List<Cable>();
            for (int i = 0; i < 22; i++)
            {
                bool below = i % 3 != 0;
                float deep = Hash(i, 100), y = below ? -30f - 70f * deep : 38f + 60f * deep;
                (i % 4 == 0 ? stout : thin).Add(new Cable { Side = 0f, X = Mathf.Lerp(-34f, 34f, Hash(i, 101)) * (1f + deep), Y = y, R = i % 4 == 0 ? 1f + 0.5f * Hash(i, 102) : 0.2f + 0.3f * Hash(i, 103), Sag = 4f + 5f * deep, Slope = 3f, Phase = 6.3f * Hash(i, 104), Bulge = 6f, Turns = 1 });
            }
            Hang("Thread", Rope(thin, 11f, 0, 1f), strand[2], 1.4f, 0f);
            Hang("Deep Cable", Rope(stout, 7f, 3, 48f), strand[3], -1.4f, 0f);
        }

        /// <summary>A lit filament let into two of the signal cable's valleys.</summary>
        void Vein(Cable c, float side)
        {
            var k = new MeshKit();
            int rows = Mathf.RoundToInt(Period / Fine);
            float each = Period / rows, round = Mathf.Round(Period / (Lay4 * c.R) * 4f) / 4f;
            int count = Mathf.CeilToInt((Span + Period) / each);
            Vector3 P(int r, float valley, float off, out Vector3 outward)
            {
                float z = r * each, into = Mathf.Repeat(z, Period), turn = (z / Period * round + valley) * Tunnel.TwoPi + off;
                Vector3 along = c.Along(into), x = Vector3.Cross(Vector3.up, along).normalized, y = Vector3.Cross(along, x);
                outward = x * Mathf.Cos(turn) + y * Mathf.Sin(turn);
                Vector3 at = c.At(into);
                at += outward * (c.R * 0.8f);
                at.z = Back + z;
                return at;
            }
            for (int j = 0; j < 4; j += 2)
                for (int r = 0; r < count; r++)
                {
                    Vector3 a = P(r, j / 4f, -0.07f, out Vector3 o), b = P(r, j / 4f, 0.07f, out _), d = P(r + 1, j / 4f, -0.07f, out _), e = P(r + 1, j / 4f, 0.07f, out _);
                    k.Quad(a, b, e, d, o);
                }
            Hang("Signal", k.Build("vein"), vein, 0f, side);
        }

        // ---------------------------------------------------------------- what holds the near cables

        /// <summary>Clamps, splices, frayed strands and the spacer frames, all of which ride the cables they are on.</summary>
        void Fittings(List<Cable> near, float side, int me)
        {
            for (int i = 0; i < near.Count; i++)
            {
                Cable c = near[i];
                float z0 = 8f + 30f * Hash(i, me + 31), z1 = 66f + 26f * Hash(i, me + 32);
                var one = new Forge();
                if (i % 2 == 0) Splice(one, c.R); else Clamp(one, c.R, i);
                Ride(one, i % 2 == 0 ? "Splice" : "Clamp", c.At(z0), Quaternion.LookRotation(c.Along(z0)), side, true);
                var two = new Forge();
                bool frayed = i == 1 || i == 5;
                if (frayed) Fray(two, c.R, side, i); else Clamp(two, c.R, i + 1);
                Ride(two, frayed ? "Frayed Strand" : "Clamp", c.At(z1), Quaternion.LookRotation(c.Along(z1)), side, true);
            }
            foreach (float z in new[] { 0.5f * Period, 0.98f * Period })
            {
                var f = new Forge();
                Frame(f, near, side, z);
                Ride(f, "Spacer Frame", new Vector3(0f, 0f, z), Quaternion.identity, side, false);
            }
        }

        /// <summary>One fitting's parts, a mesh for each material.</summary>
        sealed class Forge
        {
            public readonly Dictionary<Material, Sculpt> By = new Dictionary<Material, Sculpt>();
            public Sculpt Of(Material m) => By.TryGetValue(m, out Sculpt s) ? s : By[m] = new Sculpt();
            /// <summary>A collar with bevelled ends, its axis along forward.</summary>
            public void Ring(Material m, Vector3 at, Vector3 forward, float half, float r, float lip)
                => Of(m).Tube(new[] { at - forward * half, at - forward * (half - lip), at + forward * (half - lip), at + forward * half }, new[] { r - lip * 0.8f, r, r, r - lip * 0.8f }, 12);
        }

        /// <summary>Put a fitting on its cable, at its place in both of the periods a Span holds; there it takes the wave with the cable.</summary>
        void Ride(Forge made, string name, Vector3 at, Quaternion turn, float side, bool aim)
        {
            var parts = new List<KeyValuePair<Material, Mesh>>();
            foreach (var kv in made.By) parts.Add(new KeyValuePair<Material, Mesh>(kv.Key, kv.Value.Done("fitting")));
            for (int copy = 0; copy < 2; copy++)
            {
                Transform t = Node(name, Vector3.zero);
                foreach (var kv in parts) MeshKit.Child(t, name, kv.Value, kv.Key, Vector3.zero, Vector3.zero);
                t.localRotation = turn;
                Item it = Stream(t, new Vector3(at.x, at.y, Back + at.z + copy * Period));
                if (aim) Aim(it);
                riders.Add(new Rider { It = it, Home = at, Side = side });
            }
        }

        void Clamp(Forge f, float r, int seed)
        {
            // Two shells bolted together over a greased sleeve.
            f.Ring(grease, Vector3.zero, Vector3.forward, 1.9f, r * 1.05f, 0.1f);
            f.Ring(iron, Vector3.zero, Vector3.forward, 1.35f, r * 1.2f, 0.16f);
            Quaternion roll = Quaternion.Euler(0f, 0f, 40f * Hash(seed, 33) + 70f);
            for (int e = -1; e <= 1; e += 2)
            {
                f.Of(iron).Box(roll * new Vector3(e * r * 1.32f, 0f, 0f), new Vector3(r * 0.5f, 0.5f, 2.3f), roll);
                for (int b = -1; b <= 1; b += 2) f.Of(brass).Box(roll * new Vector3(e * r * 1.36f, 0f, b * 0.7f), new Vector3(0.34f, 0.86f, 0.34f), roll);
            }
        }

        void Splice(Forge f, float r)
        {
            // A long collar in steps, brass at the middle.
            f.Ring(iron, Vector3.zero, Vector3.forward, 4.2f, r * 1.08f, 0.24f);
            f.Ring(brass, Vector3.zero, Vector3.forward, 2.6f, r * 1.2f, 0.26f);
            for (int b = -1; b <= 1; b += 2) f.Ring(iron, new Vector3(0f, 0f, b * 1.7f), Vector3.forward, 0.28f, r * 1.29f, 0.1f);
            f.Ring(grease, Vector3.zero, Vector3.forward, 0.5f, r * 1.24f, 0.08f);
        }

        void Fray(Forge f, float r, float side, int seed)
        {
            // One strand has gone: its wires stand out of the cable, away from the lane and above and below it.
            f.Ring(iron, Vector3.back * 1.4f, Vector3.forward, 0.6f, r * 1.18f, 0.14f);
            for (int w = 0; w < 9; w++)
            {
                float a = Mathf.Lerp(-1.5f, 1.5f, w / 8f), far = 3f + 2.4f * Hash(w, seed + 34), curl = 1.2f * (Hash(w, seed + 35) - 0.3f);
                var o = new Vector3(side * (0.15f + 0.5f * Mathf.Cos(a)), Mathf.Sin(a), 0f);
                f.Of(w % 3 == 0 ? brass : strand[1]).Tube(new[]
                {
                    o * r * 0.8f + Vector3.back, o * r + Vector3.forward * far * 0.3f, o * (r + 0.9f) + Vector3.forward * far * 0.66f,
                    o * (r + 2f + curl) + Vector3.forward * far * 0.9f, o * (r + 2.9f + 1.5f * curl) + new Vector3(0f, -0.5f, far)
                }, new[] { 0.17f, 0.17f, 0.14f, 0.1f, 0f }, 4);
            }
        }

        /// <summary>A lattice spine behind the near cables, with an arm and a collar out to each.</summary>
        void Frame(Forge f, List<Cable> near, float side, float z)
        {
            Vector3 At(int i) { Vector3 p = near[i].At(z); p.z = 0f; return p; }
            Vector3 Spine(int i, float deep) => At(i) + new Vector3(side * (near[i].R + 1.2f + deep), 0f, 0f);
            for (int i = 0; i < near.Count; i++)
            {
                float r = near[i].R;
                Vector3 at = At(i), along = near[i].Along(z);
                f.Ring(brass, at, along, 0.8f, r * 1.22f, 0.2f);
                f.Ring(iron, at, along, 1.5f, r * 1.1f, 0.12f);
                for (int e = -1; e <= 1; e += 2) f.Of(iron).Beam(at + new Vector3(side * r * 0.6f, e * r * 0.95f, 0f), Spine(i, 0f) + new Vector3(0f, e * 0.5f, 0f), 0.4f);
                if (i + 1 == near.Count) break;
                for (int d = -1; d <= 1; d += 2)
                {
                    var o = new Vector3(0f, 0f, d * 0.9f);
                    f.Of(iron).Beam(Spine(i, 0f) + o, Spine(i + 1, 0f) + o, 0.45f).Beam(Spine(i, 1.9f) + o, Spine(i + 1, 1.9f) + o, 0.4f);
                    for (int j = 0; j < 4; j++) f.Of(iron).Beam(Vector3.Lerp(Spine(i, j % 2 * 1.9f), Spine(i + 1, j % 2 * 1.9f), j / 4f) + o, Vector3.Lerp(Spine(i, (j + 1) % 2 * 1.9f), Spine(i + 1, (j + 1) % 2 * 1.9f), (j + 1) / 4f) + o, 0.2f);
                }
                if (i % 2 == 1) f.Of(brass).Box(Vector3.Lerp(Spine(i, 0f), Spine(i + 1, 0f), 0.5f) + new Vector3(-side * 0.35f, 0f, 0f), new Vector3(0.3f, 1.4f, 1.4f));
            }
        }

        /// <summary>The great trestles outside it all, that take the weight of both walls.</summary>
        void Yoke(int i)
        {
            Transform t = Node("Yoke", Vector3.zero);
            var s = new Sculpt();
            var trim = new Sculpt();
            const float x = 26.8f, top = 47f;
            for (int d = -1; d <= 1; d += 2)
            {
                float z = d * 1.8f;
                for (int e = -1; e <= 1; e += 2)
                {
                    s.Beam(new Vector3(e * (x - 1.4f), -70f, z), new Vector3(e * (x - 1.4f), top - 6f, z), 0.9f).Beam(new Vector3(e * (x + 1.8f), -70f, z), new Vector3(e * (x + 1.8f), top, z), 0.9f);
                    for (int k = 0; k < 18; k++)
                    {
                        float y = -70f + 6.3f * k, a = k % 2 == 0 ? -1.4f : 1.8f;
                        s.Beam(new Vector3(e * (x + a), y, z), new Vector3(e * (x + 0.4f - a), y + 6.3f, z), 0.4f);
                    }
                    // Haunches where the head meets the legs.
                    s.Beam(new Vector3(e * (x - 1.4f), top - 12f, z), new Vector3(e * (x - 9f), top - 1f, z), 0.7f);
                }
                s.Beam(new Vector3(-x - 5f, top, z), new Vector3(x + 5f, top, z), 1f).Beam(new Vector3(-x - 3f, top + 4.4f, z), new Vector3(x + 3f, top + 4.4f, z), 0.9f);
                for (int k = 0; k < 12; k++) { float a = -27f + 4.5f * k; s.Beam(new Vector3(a, top + (k % 2 == 0 ? 0f : 4.4f), z), new Vector3(a + 4.5f, top + (k % 2 == 0 ? 4.4f : 0f), z), 0.4f); }
            }
            for (int e = -1; e <= 1; e += 2)
            {
                // A sheave at each shoulder with a hanger running down over it, and plates at the joints.
                Vector3 hub = new Vector3(e * 21.5f, top + 2.4f, 0f);
                trim.Lathe(new[] { new Vector2(0.5f, -0.8f), new Vector2(3.3f, -0.8f), new Vector2(3.4f, -0.5f), new Vector2(2.8f, 0f), new Vector2(3.4f, 0.5f), new Vector2(3.3f, 0.8f), new Vector2(0.5f, 0.8f) }, 18, hub, Quaternion.Euler(90f, 0f, 0f));
                s.Tube(new[] { hub + new Vector3(-e * 2.9f, 0f, 0f), hub + new Vector3(-e * 2.9f, -14f, 0f) }, new[] { 0.35f, 0.35f }, 6);
                trim.Box(new Vector3(e * 18.6f, top - 13f, 0f), new Vector3(2.4f, 2f, 1.4f));
                s.Beam(new Vector3(e * 18.6f, top - 13f, 0f), new Vector3(e * 21f, top - 21f, 0f), 0.4f);
                for (int k = 0; k < 4; k++) trim.Box(new Vector3(e * (x + 0.2f), -30f + 19f * k, -2.35f), new Vector3(4.4f, 2.6f, 0.3f));
                Kitbash.Of("Cylinderical_Joint").Fit(6f).Coat(brass).Put(t, new Vector3(e * x, top + 1.5f, 0f), new Vector3(0f, 0f, 90f));
                Kitbash.Of("Storage_Clamp").Fit(5f).Coat(iron).Put(t, new Vector3(e * (x - 2.4f), 12f, 0f), new Vector3(0f, e * 90f, 0f));
                Block(t, lamp, new Vector3(e * (x - 2.1f), 26f, -2.2f), new Vector3(0.5f, 1.2f, 0.3f));
            }
            MeshKit.Child(t, "Truss", s.Done("yoke"), iron, Vector3.zero, Vector3.zero);
            MeshKit.Child(t, "Trim", trim.Done("yoke trim"), brass, Vector3.zero, Vector3.zero);
            Weld(t);
            for (int e = -1; e <= 1; e += 2)
                warning.Add(Part(t, "Lamp Glow", Look.HaloCard, ray, new Vector3(e * 24.6f, 26f, -2.6f), Vector3.zero, Vector3.one * 7f).GetComponent<MeshRenderer>());
            Aim(Stream(t, new Vector3(0f, 0f, Back + (i + 0.5f) * Span / 5f)));
        }

        /// <summary>An inspection cradle let down beside the wall on two lines; the last of them has only one left.</summary>
        void Basket(int i)
        {
            float side = i % 2 * 2f - 1f, y = new[] { 9f, -12f, 15f, -4f, 19f }[i], x = side * 14.3f;
            bool broken = i == 3;
            Transform t = Node("Cradle", Vector3.zero);
            // It turns about where its lines leave the wall above, just out of the cables' way.
            Transform hang = Joint(t, new Vector3(x, y + 6f, 0f));
            var s = new Sculpt();
            var trim = new Sculpt();
            const float half = 2.7f, wide = 0.75f;
            s.Box(new Vector3(0f, -6f, 0f), new Vector3(wide * 2f, 0.22f, half * 2f));
            for (int e = -1; e <= 1; e += 2)
            {
                s.Beam(new Vector3(e * wide, -4.8f, -half), new Vector3(e * wide, -4.8f, half), 0.12f).Beam(new Vector3(e * wide, -5.4f, -half), new Vector3(e * wide, -5.4f, half), 0.08f);
                for (int k = 0; k < 6; k++) s.Beam(new Vector3(e * wide, -6f, -half + k * half * 0.4f), new Vector3(e * wide, -4.8f, -half + k * half * 0.4f), 0.1f);
                trim.Box(new Vector3(e * wide, -5.8f, 0f), new Vector3(0.08f, 0.3f, half * 2f));
                if (broken && e > 0) { s.Tube(new[] { new Vector3(0f, -4.6f, half * 0.9f), new Vector3(0.1f, -5.6f, half + 0.5f), new Vector3(0f, -7.4f, half + 0.4f), new Vector3(0.1f, -9f, half + 0.7f) }, new[] { 0.09f, 0.09f, 0.08f, 0f }, 4); continue; }
                s.Beam(new Vector3(-wide, -4.8f, e * half * 0.9f), new Vector3(0f, -3.6f, e * half * 0.9f), 0.12f).Beam(new Vector3(wide, -4.8f, e * half * 0.9f), new Vector3(0f, -3.6f, e * half * 0.9f), 0.12f).Beam(new Vector3(0f, -3.6f, e * half * 0.9f), new Vector3(0f, 0.3f, broken ? 0f : e * half * 0.9f), 0.1f);
            }
            trim.Box(new Vector3(0f, -5.3f, -1.4f), new Vector3(0.8f, 1f, 0.9f)).Box(new Vector3(0.2f, -5.5f, 0.9f), new Vector3(0.7f, 0.7f, 1.3f));
            s.Tube(new[] { new Vector3(0f, -4.9f, -1.4f), new Vector3(0f, -4.1f, -1.4f), new Vector3(0f, -4f, -1.2f) }, new[] { 0.2f, 0.2f, 0.05f }, 7);
            Part(hang, "Basket", s.Done("cradle"), iron, Vector3.zero, Vector3.zero, Vector3.one);
            Part(hang, "Panels", trim.Done("cradle trim"), brass, Vector3.zero, Vector3.zero, Vector3.one);
            Block(hang, broken ? blue : lamp, new Vector3(0f, -4.6f, -half), new Vector3(0.4f, 0.24f, 0.2f));
            // The davit it hangs from, reaching out from behind the wall.
            var arm = new Sculpt();
            for (int e = -1; e <= 1; e += 2) { float z = broken ? 0f : e * half * 0.9f; arm.Beam(new Vector3(x, y + 6.3f, z), new Vector3(x + side * 11f, y + 9.6f, z), 0.36f).Beam(new Vector3(x + side * 11f, y + 9.6f, z), new Vector3(x + side * 11.5f, y + 1f, z), 0.4f); }
            arm.Beam(new Vector3(x + side * 11f, y + 9.6f, -4f), new Vector3(x + side * 11f, y + 9.6f, 4f), 0.6f);
            Part(t, "Davit", arm.Done("davit"), iron, Vector3.zero, Vector3.zero, Vector3.one);
            Quaternion rest = broken ? Quaternion.Euler(-24f, 0f, 0f) : Quaternion.identity;
            cradles.Add(new Cradle { It = Aim(Stream(t, new Vector3(0f, 0f, Back + (i + 0.2f) * Span / 5f))), T = hang, Rest = rest, Seed = i * 1.7f, Loose = broken ? 3f : 1f });
        }

        /// <summary>A pulse on the signal cable: light running along it, brightest in front and dying away behind.</summary>
        void Send(Cable on, Length l, float z)
        {
            var p = new Pulse { On = on, L = l, Z = Back + z, Light = new Transform[Trail], R = new MeshRenderer[Trail] };
            for (int k = 0; k < Trail; k++)
            {
                p.Light[k] = Part(transform, "Pulse", Look.HaloCard, ray, Vector3.zero, Vector3.zero, Vector3.one * (on.R * (k == 0 ? 2.2f : 3.6f - 1.4f * k / Trail)));
                p.R[k] = p.Light[k].GetComponent<MeshRenderer>();
            }
            p.Halo = Part(transform, "Pulse Glow", Look.HaloCard, ray, Vector3.zero, Vector3.zero, Vector3.one * 24f).GetComponent<MeshRenderer>();
            pulses.Add(p);
        }

        void Air()
        {
            // Metal dust off the cables, glinting as it turns.
            Mesh flake = MeshKit.Octa(0.5f, 0.5f, 0.12f);
            for (int i = 0; i < 60; i++)
            {
                Transform t = Part(transform, "Dust", flake, lamp, Vector3.zero, Vector3.zero, Vector3.zero);
                motes.Add(new Mote { Size = 0.06f + 0.08f * Hash(i, 110), Seed = 6.3f * Hash(i, 111), It = Stream(t, Around(6.283f * Hash(i, 112), 12.6f + 4f * Hash(i, 113), Back + (i + 0.5f) * Span / 60f), new Vector3(90f, 140f, 60f), 0.92f + 0.2f * Hash(i, 114)) });
            }
            for (int i = 0; i < 14; i++)
            {
                Transform t = Part(transform, "Haze", Look.CloudCard(i), cloud, Vector3.zero, new Vector3(0f, 0f, 40f * (Hash(i, 115) - 0.5f)), new Vector3(12f + 7f * Hash(i, 116), 4f + 3f * Hash(i, 117), 1f));
                mist.Add(new Soft { R = t.GetComponent<MeshRenderer>(), Strength = 0.12f + 0.1f * Hash(i, 118), It = Stream(t, Around(Mathf.Lerp(-2.5f, -0.64f, Hash(i, 119)), 22f + 8f * Hash(i, 120), Back + (i + 0.5f) * Span / 14f)) });
            }
        }

        // ---------------------------------------------------------------- the horizon

        const float Core = 31f, Flange = 45f, HalfWide = 23f, Squash = 0.22f;
        static readonly Quaternion Set = Quaternion.Euler(0f, -40f, 0f) * Quaternion.Euler(0f, 0f, -7f);

        /// <summary>The Anchor Drum: a reel wider than the view, spoked flanges either side of the wound cable, turning as it takes it in.</summary>
        void Drum()
        {
            end = Node("Anchor Drum", Vector3.zero);
            const int tones = 7, round = 60, wraps = 17;
            var tone = new Material[tones];
            for (int i = 0; i < tones; i++)
            {
                float u = i / (tones - 1f);
                tone[i] = Distant(t => Color.Lerp(Color.Lerp(t.Background, t.Fog, 0.5f), Color.Lerp(Metal(t), Brass(t) * 1.25f, u), 0.12f + 0.88f * u * u + 0.08f * u));
            }
            Material cold = Distant(t => t.Accent * 1.3f), gap = Distant(t => t.Background * 0.6f);
            // Its axle lies across the view, turned enough to show one flange's face. Flattened toward us, so none of it comes up the gorge.
            Transform reel = Joint(end, new Vector3(0f, 15f, 6f));
            reel.localScale = new Vector3(1f, 1f, Squash);
            Transform set = Joint(reel, Vector3.zero);
            set.localRotation = Set;
            var kit = new MeshKit[tones];
            for (int i = 0; i < tones; i++) kit[i] = new MeshKit();
            Vector3 light = new Vector3(-0.35f, 0.75f, -0.56f).normalized;
            int Shade(Vector3 n, float dim = 1f) => Mathf.Clamp((int)((0.3f + 0.7f * Vector3.Dot(Set * n, light)) * dim * tones), 0, tones - 1);
            Vector3 P(float x, float r, float a) => new Vector3(x, Mathf.Cos(a) * r, Mathf.Sin(a) * r);
            for (int k = 0; k < round; k++)
            {
                float a0 = k * Tunnel.TwoPi / round, a1 = (k + 1) * Tunnel.TwoPi / round, am = (a0 + a1) * 0.5f;
                Vector3 o = P(0f, 1f, am);
                // Wound cable: every turn round, lit on its shoulder and black in the crease.
                for (int w = 0; w < wraps; w++)
                {
                    float x0 = Mathf.Lerp(-HalfWide, HalfWide, w / (float)wraps), wide = 2f * HalfWide / wraps, fat = Core + 1.6f * Hash(w, 130);
                    for (int j = 0; j < 4; j++)
                    {
                        float u0 = j / 4f, u1 = (j + 1) / 4f, r0 = fat + 1.35f * Mathf.Sin(u0 * Mathf.PI), r1 = fat + 1.35f * Mathf.Sin(u1 * Mathf.PI);
                        Vector3 n = (o + new Vector3((u0 + u1 - 1f) * 1.3f, 0f, 0f)).normalized;
                        kit[Shade(n, j == 0 || j == 3 ? 0.5f : 1f)].Quad(P(x0 + u0 * wide, r0, a0), P(x0 + u1 * wide, r1, a0), P(x0 + u1 * wide, r1, a1), P(x0 + u0 * wide, r0, a1), n);
                    }
                }
                for (int s = -1; s <= 1; s += 2)
                {
                    // Each flange's tread, its rolled lip, and the ring of plate inside the rim.
                    float x = s * HalfWide, x1 = s * (HalfWide + 3.4f);
                    kit[Shade(o, 0.85f)].Quad(P(x, Flange, a0), P(x1, Flange, a0), P(x1, Flange, a1), P(x, Flange, a1), o);
                    kit[Shade(o)].Quad(P(x1, Flange, a0), P(x1 + s * 0.5f, Flange + 1.3f, a0), P(x1 + s * 0.5f, Flange + 1.3f, a1), P(x1, Flange, a1), o);
                    var face = new Vector3(s, 0f, 0f);
                    kit[Shade(face, 0.9f)].Quad(P(x1, 36.5f, a0), P(x1, Flange, a0), P(x1, Flange, a1), P(x1, 36.5f, a1), face);
                    kit[Shade(face, 1.25f)].Quad(P(x1 + s * 0.4f, 41.5f, a0), P(x1 + s * 0.4f, 43f, a0), P(x1 + s * 0.4f, 43f, a1), P(x1 + s * 0.4f, 41.5f, a1), face);
                    kit[Shade(face, 0.55f)].Quad(P(x1, 36.5f, a0), P(x, 35.6f, a0), P(x, 35.6f, a1), P(x1, 36.5f, a1), -o);
                    kit[Shade(-face, 0.6f)].Quad(P(x, Core, a0), P(x, Flange, a0), P(x, Flange, a1), P(x, Core, a1), -face);
                    kit[Shade(face, 1.1f)].Quad(P(x1 + s * 1.2f, 4f, a0), P(x1 + s * 1.2f, 9.5f, a0), P(x1 + s * 1.2f, 9.5f, a1), P(x1 + s * 1.2f, 4f, a1), face);
                    kit[Shade(o, 0.7f)].Quad(P(x1 + s * 1.2f, 9.5f, a0), P(x, 9.5f, a0), P(x, 9.5f, a1), P(x1 + s * 1.2f, 9.5f, a1), o);
                }
            }
            for (int i = 0; i < tones; i++) MeshKit.Child(set, "Reel", kit[i].Build("reel"), tone[i], Vector3.zero, Vector3.zero);

            // What can be seen to turn: spokes with holes between them, bolts, and a bright mark on some of the turns.
            turning = Joint(set, Vector3.zero);
            var dark = new MeshKit();
            for (int s = -1; s <= 1; s += 2)
                for (int k = 0; k < 24; k++) { float a0 = k * Tunnel.TwoPi / 24f, a1 = (k + 1) * Tunnel.TwoPi / 24f, x = s * (HalfWide + 0.4f); dark.Quad(P(x, 0f, a0), P(x, 36.6f, a0), P(x, 36.6f, a1), P(x, 0f, a1), new Vector3(s, 0f, 0f)); }
            MeshKit.Child(turning, "Hollow", dark.Build("reel hollow"), gap, Vector3.zero, Vector3.zero);
            var spoke = new Sculpt();
            var web = new Sculpt();
            var bolt = new Sculpt();
            for (int s = -1; s <= 1; s += 2)
            {
                float x = s * (HalfWide + 2.7f);
                for (int k = 0; k < 10; k++)
                {
                    float a = k * Tunnel.TwoPi / 10f;
                    // A spoke is two flanges closing toward the rim, laced across.
                    for (int e = -1; e <= 1; e += 2) spoke.Beam(P(x, 8f, a + e * 0.27f), P(x, 37.5f, a + e * 0.05f), 1.5f);
                    for (int j = 0; j < 5; j++) { float u = j / 5f, v = (j + 1) / 5f; int e = j % 2 * 2 - 1; web.Beam(P(x - s * 0.4f, Mathf.Lerp(9f, 37f, u), a + e * Mathf.Lerp(0.25f, 0.05f, u)), P(x - s * 0.4f, Mathf.Lerp(9f, 37f, v), a - e * Mathf.Lerp(0.25f, 0.05f, v)), 0.8f); }
                    for (int j = 0; j < 3; j++) bolt.Box(P(x + s * 1.3f, 39.2f, a + 0.2094f * j), new Vector3(0.7f, 1.1f, 1.1f), Quaternion.Euler(a * Mathf.Rad2Deg, 0f, 0f));
                }
                web.Lathe(new[] { new Vector2(22f, 0f), new Vector2(23.4f, 0f) }, 40, new Vector3(x, 0f, 0f), Quaternion.Euler(0f, 0f, 90f));
            }
            MeshKit.Child(turning, "Spokes", spoke.Done("spokes"), tone[4], Vector3.zero, Vector3.zero);
            MeshKit.Child(turning, "Web", web.Done("web"), tone[2], Vector3.zero, Vector3.zero);
            MeshKit.Child(turning, "Bolts", bolt.Done("bolts"), tone[6], Vector3.zero, Vector3.zero);
            var mark = new Sculpt();
            for (int k = 0; k < 14; k++) { float x = Mathf.Lerp(-HalfWide + 2f, HalfWide - 2f, Hash(k, 131)), a = 6.283f * Hash(k, 132); mark.Beam(P(x, Core + 2.9f, a), P(x, Core + 2.9f, a + 0.07f), 0.9f); }
            MeshKit.Child(turning, "Marks", mark.Done("signal marks"), cold, Vector3.zero, Vector3.zero);

            // The bearings it stands in, and the cables of both walls coming in to it.
            var stand = new Sculpt();
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 hub = reel.localPosition + Vector3.Scale(Set * new Vector3(s * (HalfWide + 6f), 0f, 0f), new Vector3(1f, 1f, Squash));
                for (int e = -1; e <= 1; e += 2)
                {
                    stand.Beam(hub + new Vector3(e * 3f, 2f, 1f), hub + new Vector3(e * 13f, -78f, 1f), 2.2f);
                    for (int j = 0; j < 7; j++) stand.Beam(hub + new Vector3(e * (3f + 1.35f * j), 2f - 10.8f * j, 1f), hub + new Vector3(-e * (4.35f + 1.35f * j), -8.8f - 10.8f * j, 1f), 0.9f);
                }
            }
            MeshKit.Child(end, "Bearings", stand.Done("bearings"), tone[1], Vector3.zero, Vector3.zero);
            var coming = new[] { new Sculpt(), new Sculpt() };
            for (int i = 0; i < 20; i++)
            {
                bool over = i % 2 == 0;
                float side = i % 4 < 2 ? -1f : 1f, w = Mathf.Lerp(-HalfWide + 2f, HalfWide - 2f, (i + 0.5f) / 20f), a = over ? -0.35f : Mathf.PI + 0.35f;
                Vector3 on = reel.localPosition + Vector3.Scale(Set * P(w, Core + 2.6f, a), new Vector3(1f, 1f, Squash));
                var off = new Vector3(side * (19f + 12f * Hash(i, 133)), over ? 10f + 18f * Hash(i, 134) : -30f + 22f * Hash(i, 134), -16f);
                var p = new Vector3[7];
                var r = new float[7];
                for (int k = 0; k < 7; k++) { float u = k / 6f; p[k] = Vector3.Lerp(on, off, u) + new Vector3(0f, -5f * Mathf.Sin(u * Mathf.PI) * (over ? 1f : 0.4f), 0f); r[k] = 0.85f + 0.3f * u; }
                coming[i / 2 % 2].Tube(p, r, 6);
            }
            for (int k = 0; k < 2; k++) MeshKit.Child(end, "Incoming", coming[k].Done("incoming"), tone[2 + k * 2], Vector3.zero, Vector3.zero);
            glare = Part(end, "Warm Dark", Look.HaloCard, ray, new Vector3(-10f, 22f, 26f), Vector3.zero, new Vector3(210f, 170f, 1f)).GetComponent<MeshRenderer>();
            spark = Part(end, "Arriving Signal", Look.HaloCard, ray, new Vector3(0f, 15f, -12f), Vector3.zero, Vector3.one * 40f).GetComponent<MeshRenderer>();
        }

        // ---------------------------------------------------------------- motion

        /// <summary>Soft things can't be hidden by distance: they come up out of nothing, and thin away as you reach them.</summary>
        static float Seen(float z) => Ease(116f, 70f, z) * Ease(-12f, 10f, z);
        static void Glow(MeshRenderer r, Color c, float strength) => Look.Fade(r, c * strength, Color.black, 0.999f);

        /// <summary>How far the wave has moved the near cables at a place in the period: up and down, and outward but never in.</summary>
        Vector3 Wave(float rest, float side)
        {
            float a = (rest / Period * 2f) * Tunnel.TwoPi - Clock * 1.05f + side;
            return new Vector3(side * 0.6f * Swing * (1f + Mathf.Sin(a + 0.9f)), Swing * Mathf.Sin(a), 0f);
        }

        protected override void Live(float dt, float speed)
        {
            foreach (Waver w in wavers)
            {
                Vector3[] still = w.Still, rest = w.L.Rest;
                float last = float.NaN;
                Vector3 move = Vector3.zero;
                for (int i = 0; i < still.Length; i++)
                {
                    Vector3 v = still[i];
                    if (v.z != last) { last = v.z; move = Wave(v.z - Back, w.Side); }
                    rest[i] = new Vector3(v.x + move.x, v.y + move.y, v.z);
                }
            }
            foreach (Rider r in riders)
            {
                Vector3 move = Wave(r.Home.z, r.Side);
                r.It.Pos = new Vector3(r.Home.x + move.x, r.Home.y + move.y, r.It.Pos.z);
            }
            float arrived = 0f;
            foreach (Pulse p in pulses)
            {
                // It leaves from behind you, overtakes, and is gone into the haze ahead.
                p.Z += 62f * dt;
                if (p.Z > 126f) p.Z = Back - 30f;
                arrived = Mathf.Max(arrived, Ease(98f, 120f, p.Z) * Ease(126f, 121f, p.Z));
                for (int k = 0; k < Trail; k++)
                {
                    // Set on the side of the cable that faces the lane, close enough together to run into one streak.
                    float z = p.Z - 1.3f * k - 0.05f * k * k;
                    Vector3 at = Place(p, z), inward = Rail.Bend(z) - at;
                    inward.z = 0f;
                    p.Light[k].localPosition = at + inward.normalized * (p.On.R * 0.95f);
                    p.R[k].enabled = z > Back && Shows(run[0], z);
                    Glow(p.R[k], Color.Lerp(signal, Color.white, k == 0 ? 0.6f : 0.25f * Mathf.Pow(0.6f, k)), (k == 0 ? 1.1f : 0.5f * Mathf.Pow(0.84f, k)) * Seen(z));
                }
                p.Halo.transform.localPosition = p.Light[1].localPosition + new Vector3(0f, 0f, -3f);
                p.Halo.enabled = Shows(run[0], p.Z);
                Glow(p.Halo, signal, 0.4f * Seen(p.Z));
            }
            foreach (Cradle c in cradles)
            {
                float a = 1.4f * Mathf.Sin(Clock * 1.1f + c.Seed) + 0.5f * Mathf.Sin(Clock * 1.9f + c.Seed * 2f);
                c.T.localRotation = c.Rest * Quaternion.Euler(a * c.Loose, 0f, 0f);
            }
            foreach (Mote m in motes) m.It.T.localScale = Vector3.one * (m.Size * (0.3f + 0.9f * Mathf.Pow(0.5f + 0.5f * Mathf.Sin(Clock * 2.3f + m.Seed), 6f)) * Seen(m.It.Pos.z));
            foreach (Soft s in mist) { Color c = dust; c.a = s.Strength * Seen(s.It.Pos.z); Look.Fade(s.R, c, Color.black, 0.999f); }
            foreach (MeshRenderer r in warning) Glow(r, warm, 0.5f * Seen(r.transform.position.z));
            Elsewhere(dt);
            turning.localRotation = Quaternion.Euler(-7f * Clock, 0f, 0f);
            Glow(glare, warm, 0.16f * Sight(run[0]));
            Glow(spark, signal, 0.7f * arrived * Sight(run[0]));
        }

        /// <summary>Where the signal cable's middle is, at a depth ahead of the ship.</summary>
        Vector3 Place(Pulse p, float z)
        {
            float into = Mathf.Repeat(z - Back + p.L.Off, Period);
            Vector3 at = p.On.At(into) + Wave(into, p.On.Side);
            at.z = z;
            return at + Rail.Bend(z);
        }
    }
}
