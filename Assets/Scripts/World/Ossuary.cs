using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Where the Called laid the crews of every ship that fell (RSG-T254, stage 58). The Shaft goes down through them: a round well
    /// cut with niches, each with someone in it in a shroud and a lamp by some, a stair winding down the wall with you. The Bone Vaults
    /// are older, a nave whose walls are long bones laid end on and courses of skulls between stone piers. The Roll is where the
    /// ships' own plates were set up, hull doors and nameplates standing in ranks, round the prow of one brought whole.
    /// It is a burial place and is kept as one: nothing in it moves but the flames.
    /// </summary>
    public sealed class Ossuary : Parted
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() => Biomes.Add<Ossuary>(Scenery.Ossuary, new Biome
        {
            FogStart = 28f, FogEnd = 152f, Natural = Kin.Stone, Beams = Kin.Stone, Room = 12f,
            Round = new Surrounds.Place { Banks = 14, Thick = 0.16f, Size = 22f, Tint = 0.12f, From = 210f, To = 330f }
        });

        const float Floor = -18.5f, Period = Span * 0.5f;

        protected override int PartOf(int stage) => 0;
        protected override Variant[] Variants() => new[]
        {
            new Variant { Name = "The Shaft", Rows = Shaft, Air = ShaftAir, Landmark = Well, Moves = Flames, Closed = true },
            new Variant { Name = "The Bone Vaults", Rows = Vaults, Air = VaultsAir, Landmark = Shrine, Moves = Flames, Closed = true, Gate = StoneDoor },
            new Variant { Name = "The Roll", Rows = Roll, Air = RollAir, Landmark = Prow, Moves = Flames, Closed = true, Gate = StoneDoor }
        };

        Material stone, hewn, deep, bone, oldBone, cloth, iron, brass, hull, livery, flame;
        Material[] tones, warm;

        protected override void Mix()
        {
            stone = Solid(t => Color.Lerp(t.Rock, t.Fog, 0.5f) * 0.46f, 0.06f, Surface.Rock, 46f);
            stone.SetFloat("_Relief", 0.5f);
            hewn = Solid(t => Color.Lerp(t.Rock, t.Fog, 0.4f) * 0.42f, 0.07f);
            deep = Solid(t => Color.Lerp(t.Rock, t.Fog, 0.75f) * 0.24f, 0.05f);
            bone = Solid(t => Color.Lerp(t.Rock, Color.white, 0.1f) * 0.62f, 0.08f);
            bone.SetFloat("_Smoothness", 0.45f);
            oldBone = Solid(t => Color.Lerp(t.Rock, new Color(0.45f, 0.3f, 0.16f), 0.45f) * 0.5f, 0.07f);
            cloth = Solid(t => Color.Lerp(t.Rock, new Color(0.6f, 0.55f, 0.5f), 0.4f) * 0.5f, 0.09f);
            iron = Solid(t => Color.Lerp(t.Fog, new Color(0.2f, 0.19f, 0.2f), 0.5f) * 0.6f, 0.05f, Surface.Plate, 6f);
            brass = Solid(t => Color.Lerp(t.Rock, new Color(0.7f, 0.45f, 0.15f), 0.6f) * 0.52f, 0.14f);
            brass.SetFloat("_Smoothness", 0.7f);
            hull = Solid(t => Color.Lerp(t.Rock, new Color(0.35f, 0.4f, 0.46f), 0.7f) * 0.44f, 0.06f, Surface.Plate, 8f);
            livery = Solid(t => Color.Lerp(t.Rock, new Color(0.5f, 0.12f, 0.08f), 0.6f) * 0.44f, 0.07f, Surface.Plate, 11f);
            flame = Shine(t => Color.Lerp(t.Accent, new Color(1f, 0.72f, 0.36f), 0.5f) * 1.15f);
            tones = Tones(9, (t, u) => Color.Lerp(Color.Lerp(t.Background, t.Fog, 0.45f), Color.Lerp(t.Rock, t.Accent, 0.32f), u * (0.3f + 0.6f * u)));
            warm = Tones(4, (t, u) => Color.Lerp(Color.Lerp(t.Fog, t.Accent, 0.55f), Color.Lerp(t.Accent, new Color(1f, 0.95f, 0.8f), 0.6f) * 1.35f, u));
        }

        static void Turned(Item it, float degrees)
        {
            for (int i = 0; i < it.T.childCount; i++) it.T.GetChild(i).localRotation = Quaternion.Euler(0f, 0f, degrees);
        }

        readonly List<MeshRenderer> lights = new List<MeshRenderer>();
        void Flames(float dt, float speed)
        {
            foreach (Tongue f in tongues)
            {
                if (!f.It.T.gameObject.activeSelf) continue;
                // Each draws up thin and sinks again in its own time, and now and then gutters.
                float t = Clock + f.Seed, up = 1f + 0.12f * Mathf.Sin(t * 9.1f) + 0.09f * Mathf.Sin(t * 14.7f + f.Seed), gutter = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(t * 0.9f) * Mathf.Sin(t * 2.3f)), 6f);
                f.It.T.localScale = new Vector3(f.Size.x * (1.9f - 0.9f * up) * (1f - 0.25f * gutter), f.Size.y * up * (1f - 0.45f * gutter), 1f);
            }
            // The one thing alive down here: a slow, uneven breathing of the lamps on what stands at the end.
            for (int i = 0; i < lights.Count; i++) Lit(lights[i], Shown.Accent, (i % 4 == 0 ? 0.46f : 0.34f) * (0.88f + 0.12f * Mathf.Sin(Clock * 1.7f + i * 2.1f) * Mathf.Sin(Clock * 0.83f + i)));
        }

        /// <summary>A small oil lamp: a dish on a bracket and a flame that comes to a point.</summary>
        void OilLamp(Cast c, Vector3 at, float size)
        {
            c[brass].Lathe(new[] { new Vector2(0.1f, -0.3f), new Vector2(0.42f, -0.1f), new Vector2(0.5f, 0.1f), new Vector2(0.4f, 0.08f) }, 8, at, Quaternion.Euler(0f, 0f, 0f));
            // Only the heart of the flame is a thing; what is seen of it is the soft light round that, put there by Tended.
            c[flame].Tube(new[] { at + Vector3.up * 0.08f * size, at + Vector3.up * 0.16f * size, at + Vector3.up * 0.28f * size, at + Vector3.up * 0.42f * size, at + Vector3.up * 0.62f * size }, new[] { 0.03f * size, 0.075f * size, 0.085f * size, 0.05f * size, 0f }, 8);
            if (size >= 1.2f) lamps.Add(at + Vector3.up * 0.42f * size);
        }

        sealed class Tongue { public Item It; public Vector2 Size; public float Seed; }
        readonly List<Vector3> lamps = new List<Vector3>();
        readonly Dictionary<Made, Vector3[]> lampsOf = new Dictionary<Made, Vector3[]>();
        readonly List<Tongue> tongues = new List<Tongue>();

        /// <summary>Remember where the lamps modelled since the last time are on this piece.</summary>
        Made Lamped(Made m) { lampsOf[m] = lamps.ToArray(); lamps.Clear(); return m; }

        /// <summary>Stand a piece with its flames lit: each a small upright tongue of light and a wider warmth, turned as the piece is.</summary>
        Item Tended(Made m, Vector3 at, float yaw = 0f, float roll = 0f)
        {
            Quaternion q = Quaternion.Euler(0f, yaw, 0f) * Quaternion.Euler(0f, 0f, roll);
            foreach (Vector3 p in lampsOf[m])
            {
                var size = new Vector2(0.95f, 2.3f);
                tongues.Add(new Tongue { It = Wisp(true, 0, at + q * p + Vector3.back * 0.3f, default, size, 0.9f, t => Color.Lerp(t.Accent, new Color(1f, 0.66f, 0.3f), 0.35f)), Size = size, Seed = 11f * Hash(tongues.Count, 70) });
            }
            return Stand(m, at, yaw);
        }

        // ---------------------------------------------------------------- the shaft

        const int Niches = 13;
        const float Bay = Span / 36f, Ring = 16.6f;

        /// <summary>
        /// One course of the well: a ring of niches cut into the rock, someone lying in each along the way you fly, wrapped and bound,
        /// with a ledge under them and a plate for the ship. The course is turned a little on from the last, so the whole winds down.
        /// </summary>
        Made NicheRing(int kind)
        {
            var c = new Cast();
            const float half = Bay * 0.5f, back = Ring + 4.2f;
            float wide = Tunnel.TwoPi / Niches;
            Vector3 P(float a, float r, float z) => new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, z);
            for (int k = 0; k < Niches; k++)
            {
                float a = k * wide, l = a - wide * 0.36f, h = a + wide * 0.36f, l2 = a - wide * 0.5f, h2 = a + wide * 0.5f, z0 = -half * 0.82f, z1 = half * 0.82f;
                Vector3 o = P(a, 1f, 0f), side = new Vector3(-o.y, o.x, 0f);
                // The pier between, dressed square, and the bands before and behind.
                c[hewn].Face(P(h, Ring, -half), P(h2, Ring + 0.1f, -half), P(h2, Ring + 0.1f, half), P(h, Ring, half), -o).Face(P(l2, Ring + 0.1f, -half), P(l, Ring, -half), P(l, Ring, half), P(l2, Ring + 0.1f, half), -o);
                foreach (var (from, to) in new[] { (-half, z0), (z1, half) }) c[hewn].Face(P(l, Ring, from), P(h, Ring, from), P(h, Ring, to), P(l, Ring, to), -o);
                // The hole itself.
                c[deep].Face(P(l, back, z0), P(h, back, z0), P(h, back, z1), P(l, back, z1), -o);
                c[stone].Face(P(l, Ring, z0), P(l, back, z0), P(l, back, z1), P(l, Ring, z1), side).Face(P(h, Ring, z0), P(h, back, z0), P(h, back, z1), P(h, Ring, z1), -side);
                c[stone].Face(P(l, Ring, z1), P(h, Ring, z1), P(h, back, z1), P(l, back, z1), Vector3.back).Face(P(l, Ring, z0), P(h, Ring, z0), P(h, back, z0), P(l, back, z0), Vector3.forward);
                Quaternion q = Quaternion.LookRotation(Vector3.forward, -o);
                if (Hash(k, kind + 10) < 0.1f) { OilLamp(c, P(a, Ring + 2.4f, 0f), 1.5f); continue; }      // one not filled yet, with its lamp already lit
                // Someone: head, shoulders, the long fall of the cloth, feet; and the bands that bind it.
                Vector3 bed = P(a, Ring + 2.7f, 0f);
                float turn = Hash(k, kind + 13) < 0.5f ? 1f : -1f;
                Vector3 At(float u, float up) => bed - o * up + Vector3.forward * (turn * u * half * 0.74f);
                c[hewn].Box(bed + o * 0.7f, new Vector3(2.7f, 0.5f, half * 1.6f), q);
                c[cloth].Tube(new[] { At(-1f, 0.05f), At(-0.9f, 0.24f), At(-0.74f, 0.3f), At(-0.6f, 0.2f), At(-0.44f, 0.36f), At(0f, 0.3f), At(0.5f, 0.2f), At(0.86f, 0.24f), At(1f, 0.1f) }, new[] { 0f, 0.4f, 0.5f, 0.42f, 0.86f, 0.76f, 0.56f, 0.44f, 0f }, 9);
                for (int b = 0; b < 3; b++) c[oldBone].Tube(new[] { At(-0.34f + 0.42f * b, 0.3f), At(-0.31f + 0.42f * b, 0.3f) }, new[] { 0.92f - 0.13f * b, 0.92f - 0.13f * b }, 9);
                // The name of the ship, on the edge of the shelf.
                c[brass].Box(P(l - wide * 0.02f, Ring - 0.06f, 0f), new Vector3(1.05f, 0.1f, 2.3f), Quaternion.LookRotation(Vector3.forward, P(l, 1f, 0f)));
                if (Hash(k, kind + 16) < 0.3f) OilLamp(c, P(a, Ring + 0.6f, z1 - 0.6f), 1.2f);
            }
            // The moulding between this course and the next.
            c[stone].Lathe(new[] { new Vector2(Ring + 0.2f, half - 0.36f), new Vector2(Ring - 0.42f, half - 0.24f), new Vector2(Ring - 0.42f, half + 0.24f), new Vector2(Ring + 0.2f, half + 0.36f) }, 40, Vector3.zero, Quaternion.Euler(90f, 0f, 0f));
            return Lamped(c.Done("niches", cloth));
        }

        /// <summary>A length of the stair that winds down the wall: treads on corbels and an iron rail.</summary>
        Made Stair()
        {
            var c = new Cast();
            for (int i = 0; i < 6; i++)
            {
                float a = (i - 2.5f) * 0.0815f, z = (i - 2.5f) * Bay / 6f;
                Quaternion q = Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg);
                Vector3 o = q * Vector3.right;
                c[hewn].Box(o * (Ring - 0.6f) + Vector3.forward * z, new Vector3(2.6f, 1.36f, 0.42f), q);
                c[iron].Beam(o * (Ring - 1.8f) + Vector3.forward * z, o * (Ring - 1.8f) + Vector3.forward * (z - 1.3f), 0.1f);
            }
            return c.Done("stair");
        }

        async void Shaft()
        {
            Made[] kinds = { NicheRing(0), NicheRing(1), NicheRing(2) };
            Made stair = Stair();
            for (int i = 0; i < 36; i++)
            {
                await Slices.Breath;
                // Ten degrees a course: once round in the whole of what can be seen.
                float z = (i + 0.5f) * Bay;
                Turned(Tended(kinds[i % 3], new Vector3(0f, 0f, z), 0f, i * 10f), i * 10f);
                Turned(Stand(stair, new Vector3(0f, 0f, z)), 205f + i * 30f);
            }
        }

        async void ShaftAir()
        {
            for (int i = 0; i < 18; i++)
                Wisp(true, i, Around(i * 2.4f, 16f, i * Span / 18f), default, new Vector2(9f, 9f), 0.3f, t => t.Accent);
            await Slices.Breath;
            for (int i = 0; i < 12; i++)
                Wisp(false, i, Around(i * 2.4f, 13.8f, i * Span / 12f), new Vector3(0f, 0f, i * 50f), new Vector2(13f, 4f), 0.12f, t => Color.Lerp(t.Fog, t.Rock, 0.3f));
        }

        /// <summary>The Well: course under course of lamplit niches going down, smaller and smaller, to the flame they keep at the bottom.</summary>
        Transform Well()
        {
            Transform end = Node("The Well", Vector3.zero);
            const int down = 9, around = 26;
            float Wide(int i) => 20f * Mathf.Pow(0.8f, i);
            var walls = new Sculpt();
            for (int i = 0; i < down; i++)
            {
                float r = Wide(i), next = Wide(i + 1), z = i * 2f;
                var step = new MeshKit();
                var dark = new MeshKit();
                var lit = new Sculpt();
                for (int k = 0; k < around; k++)
                {
                    float a = (k + i * 0.35f) * Tunnel.TwoPi / around, w = Tunnel.TwoPi / around;
                    Vector3 P(float t, float f, float at) => new Vector3(Mathf.Cos(t) * f, Mathf.Sin(t) * f, at);
                    // The wall of each course seen foreshortened, a niche in it, and the lip under.
                    float m0 = Mathf.Lerp(r, next, 0.16f), m1 = Mathf.Lerp(r, next, 0.8f);
                    step.Quad(P(a, r, z), P(a + w, r, z), P(a + w, m0, z), P(a, m0, z), Vector3.back);
                    step.Quad(P(a, m1, z + 1f), P(a + w, m1, z + 1f), P(a + w, next, z + 1f), P(a, next, z + 1f), Vector3.back);
                    step.Quad(P(a, m0, z), P(a + w * 0.2f, m0, z), P(a + w * 0.2f, m1, z + 1f), P(a, m1, z + 1f), Vector3.back);
                    dark.Quad(P(a + w * 0.2f, m0, z + 0.1f), P(a + w, m0, z + 0.1f), P(a + w, m1, z + 1f), P(a + w * 0.2f, m1, z + 1f), Vector3.back);
                    if (Hash(k, i + 20) < 0.42f) lit.Lump(P(a + w * 0.6f, Mathf.Lerp(m0, m1, 0.4f), z), Vector3.one * (0.36f * Mathf.Pow(0.86f, i)), Quaternion.identity, 0f, 6, 4);
                }
                int t = Mathf.Min(tones.Length - 1, 3 + i / 2);
                MeshKit.Child(end, "Course", step.Build("course"), tones[t], Vector3.zero, Vector3.zero);
                MeshKit.Child(end, "Niches", dark.Build("niches"), tones[Mathf.Max(0, t - 3)], Vector3.zero, Vector3.zero);
                Relief(end, lit.Done("well lamps"), new[] { warm[2] }, Vector3.back);
            }
            float foot = Wide(down);
            for (int i = 0; i < 4; i++) Part(end, "Bottom", MeshKit.Prism(30, 1f, 0.02f), warm[i], new Vector3(0f, 0f, down * 2f + 1f - i * 0.2f), Vector3.zero, new Vector3(foot * (1.04f - 0.24f * i), foot * (1.04f - 0.24f * i), 1f));
            Mouth(end, tones, Vector2.zero, a => 20f, 9f, 0.12f, 44, 21);
            lights.Add(Flare(end, new Vector3(0f, 0f, -4f), new Vector3(30f, 30f, 1f)));
            return end;
        }

        // ---------------------------------------------------------------- the bone vaults

        /// <summary>A skull, small in the wall: brow, cheek and jaw, and the dark of the eyes. Never drawn large.</summary>
        void Skull(Cast c, Vector3 at, float r, float yaw, float tilt)
        {
            Quaternion q = Quaternion.Euler(tilt, yaw, 0f);
            c[bone].Lump(at, new Vector3(0.78f, 0.86f, 1f) * r, q, 0.02f, 9, 6).Lump(at + q * new Vector3(0f, -0.62f, -0.46f) * r, new Vector3(0.48f, 0.42f, 0.44f) * r, q, 0.03f, 7, 4);
            for (int s = -1; s <= 1; s += 2) c[deep].Lump(at + q * new Vector3(s * 0.32f, -0.12f, -0.82f) * r, new Vector3(0.23f, 0.21f, 0.2f) * r, q, 0f, 6, 4);
            c[deep].Lump(at + q * new Vector3(0f, -0.42f, -0.88f) * r, new Vector3(0.1f, 0.16f, 0.1f) * r, q, 0f, 5, 3);
        }

        /// <summary>
        /// A bay of the right-hand wall: a pier of dressed stone, and between the piers long bones laid with their ends out, course on
        /// course, with a row of skulls through them at two heights.
        /// </summary>
        Made Wall(int kind)
        {
            var c = new Cast();
            const float half = Span / 24f, x = 17.4f, top = 9f;
            c[hewn].Box(new Vector3(x + 0.4f, (Floor + top) * 0.5f, -half), new Vector3(3.4f, top - Floor, 2.6f)).Box(new Vector3(x - 0.2f, Floor + 1f, -half), new Vector3(4.6f, 2f, 3.6f)).Box(new Vector3(x - 0.1f, top - 0.6f, -half), new Vector3(4.4f, 1.2f, 3.4f)).Box(new Vector3(x - 0.7f, top - 1.7f, -half), new Vector3(2.6f, 0.7f, 2.9f));
            c[deep].Face(new Vector3(x + 2.4f, Floor, -half), new Vector3(x + 2.4f, Floor, half), new Vector3(x + 2.4f, top + 1f, half), new Vector3(x + 2.4f, top + 1f, -half), Vector3.left);
            c[stone].Box(new Vector3(x + 1.4f, Floor + 0.6f, 0f), new Vector3(3.6f, 1.2f, half * 2f)).Box(new Vector3(x + 1.2f, top + 0.2f, 0f), new Vector3(3.6f, 1.6f, half * 2f));
            float y = Floor + 1.7f;
            for (int row = 0; y < top - 1f; row++)
            {
                bool heads = row % 7 == 4;
                float size = heads ? 0.86f : 0.56f, z = -half + 1.7f + (row % 2) * size * 0.5f;
                for (int k = 0; z < half - 1.6f; k++)
                {
                    float h = Hash(k + row * 31, kind + 30), sit = x + 1f + 0.35f * h;
                    if (heads) Skull(c, new Vector3(sit, y + 0.3f, z), 0.84f, 90f + 24f * (h - 0.5f), 8f * (Hash(k, row + kind) - 0.5f));
                    else
                    {
                        // The two knuckles of a thigh bone, and a hand's length of the shaft.
                        Material m = h > 0.62f ? oldBone : bone;
                        float lie = 0.16f * (h - 0.5f);
                        c[m].Lump(new Vector3(sit, y + lie, z - 0.21f), new Vector3(0.38f, 0.31f, 0.26f), Quaternion.identity, 0f, 6, 3).Lump(new Vector3(sit, y - lie, z + 0.21f), new Vector3(0.38f, 0.29f, 0.24f), Quaternion.identity, 0f, 6, 3);
                    }
                    z += size * 2f + 0.04f;
                }
                y += heads ? 1.7f : 0.63f;
            }
            OilLamp(c, new Vector3(x - 1.9f, -1f, -half), 1.7f);
            c[iron].Beam(new Vector3(x - 1.9f, -1.4f, -half), new Vector3(x - 0.9f, -2.4f, -half), 0.2f);
            return Lamped(c.Done("bone wall", bone, oldBone));
        }

        /// <summary>The vault over a bay: two ribs crossing, a transverse arch on the piers, and a lantern hung from the boss.</summary>
        Made Ribs()
        {
            var c = new Cast();
            const float half = Span / 24f;
            void Arc(Vector3 a, Vector3 b, float rise, float r, int n)
            {
                var p = new Vector3[n + 1];
                var w = new float[n + 1];
                for (int i = 0; i <= n; i++) { float u = i / (float)n, k = 2f * u - 1f; p[i] = Vector3.Lerp(a, b, u) + Vector3.up * (rise * Mathf.Sqrt(Mathf.Max(0f, 1f - k * k))); w[i] = r; }
                c[hewn].Tube(p, w, 6);
            }
            Arc(new Vector3(-17f, 9f, -half), new Vector3(17f, 9f, -half), 13f, 0.95f, 16);
            Arc(new Vector3(-17f, 9f, -half), new Vector3(17f, 9f, half), 13.6f, 0.6f, 16);
            Arc(new Vector3(17f, 9f, -half), new Vector3(-17f, 9f, half), 13.6f, 0.6f, 16);
            c[hewn].Lathe(new[] { new Vector2(0f, -1f), new Vector2(1.2f, -0.6f), new Vector2(1.5f, 0.4f), new Vector2(0f, 0.8f) }, 10, new Vector3(0f, 22.6f, 0f), Quaternion.identity);
            c[iron].Beam(new Vector3(0f, 21.8f, 0f), new Vector3(0f, 18.9f, 0f), 0.12f);
            c[iron].Lathe(new[] { new Vector2(1.5f, 0f), new Vector2(1.7f, 0.1f), new Vector2(1.7f, 0.34f), new Vector2(1.5f, 0.4f) }, 14, new Vector3(0f, 18f, 0f), Quaternion.identity);
            for (int k = 0; k < 6; k++) { float a = k * Tunnel.TwoPi / 6f; var o = new Vector3(Mathf.Cos(a) * 1.6f, 18f, Mathf.Sin(a) * 1.6f); c[iron].Beam(o, new Vector3(0f, 19f, 0f), 0.08f); OilLamp(c, o + Vector3.up * 0.5f, 0.8f); }
            return c.Done("vault ribs", hewn);
        }

        async void Vaults()
        {
            const int bays = 12;
            Made[] walls = { Wall(0), Wall(1) };
            Made ribs = Ribs();
            for (int i = 0; i < bays; i++)
            {
                await Slices.Breath;
                float z = (i + 0.5f) * Span / bays;
                for (int s = -1; s <= 1; s += 2) Tended(walls[(i + (s > 0 ? 1 : 0)) % 2], new Vector3(0f, 0f, z), s > 0 ? 0f : 180f);
                Stand(ribs, new Vector3(0f, 0f, z));
            }
            await Slices.Breath;
            Loft("Vault Web", Span / bays, 4, r =>
            {
                float d = r == 0 ? 0f : r == 2 ? 1.1f : 0.8f;
                var p = new Vector2[13];
                for (int i = 0; i < 13; i++) { float a = Mathf.PI * i / 12f; p[i] = new Vector2(Mathf.Cos(a) * 19.4f, 9.4f + Mathf.Sin(a) * (14.4f + d)); }
                return p;
            }, new[] { stone }, (r, e) => 0, 1f);
            // Flags worn down the middle by whoever carried them in.
            await Slices.Breath;
            Smooth(Loft("Worn Floor", Span / 4f, 8, r =>
            {
                var p = new Vector2[15];
                for (int i = 0; i < 15; i++) { float x = -21f + 3f * i; p[i] = new Vector2(x, Floor - 0.7f * Mathf.Exp(-x * x / 50f) + 0.12f * Hash(i, r + 33)); }
                return p;
            }, new[] { stone }, (r, e) => 0, 1f));
            var tomb = new Cast();
            // Those who were known: a chest of stone with the lid cut as the one under it lies.
            tomb[hewn].Box(new Vector3(0f, Floor + 0.3f, 0f), new Vector3(4.4f, 0.8f, 7f)).Box(new Vector3(0f, Floor + 1.5f, 0f), new Vector3(3.2f, 1.8f, 5.8f)).Box(new Vector3(0f, Floor + 2.6f, 0f), new Vector3(3.9f, 0.5f, 6.4f));
            tomb[cloth].Tube(new[] { new Vector3(0f, Floor + 3f, -2.5f), new Vector3(0f, Floor + 3.1f, -2.2f), new Vector3(0f, Floor + 3.1f, -1.7f), new Vector3(0f, Floor + 3.1f, -1.2f), new Vector3(0f, Floor + 3f, 1f), new Vector3(0f, Floor + 3.1f, 2.4f), new Vector3(0f, Floor + 3f, 2.7f) }, new[] { 0f, 0.36f, 0.34f, 0.76f, 0.5f, 0.36f, 0f }, 9);
            await Slices.Breath;
            for (int k = 0; k < 4; k++) tomb[brass].Box(new Vector3(-1.64f, Floor + 1.5f, -2.1f + 1.4f * k), new Vector3(0.1f, 1f, 0.9f));
            OilLamp(tomb, new Vector3(0f, Floor + 3.4f, -3.4f), 1.2f);
            await Slices.Breath;
            Made chest = Lamped(tomb.Done("tomb", cloth));
            await Slices.Breath;
            for (int i = 0; i < 10; i++) Tended(chest, new Vector3((i % 2 * 2 - 1) * 10.6f, 0f, (i + 0.3f) * Span / 10f));
        }

        async void VaultsAir()
        {
            for (int i = 0; i < 24; i++)
                Wisp(true, i, new Vector3((i % 2 * 2 - 1) * 15.4f, 0f, i / 2 * Span / 12f), default, new Vector2(13f, 15f), 0.32f, t => t.Accent);
            await Slices.Breath;
            for (int i = 0; i < 12; i++)
                Wisp(true, i, new Vector3(0f, 18.4f, (i + 0.5f) * Span / 12f), default, new Vector2(12f, 8f), 0.24f, t => t.Accent);
            await Slices.Breath;
            for (int i = 0; i < 12; i++)
                Wisp(false, i, new Vector3(-10f + 20f * Hash(i, 34), Floor + 1.6f, i * Span / 12f), default, new Vector2(14f, 2f), 0.18f, t => Color.Lerp(t.Fog, t.Rock, 0.25f));
        }

        /// <summary>The Shrine: an arch of ribs from something far larger than a man, a bank of lamps under it, and a plain stone at the middle.</summary>
        Transform Shrine()
        {
            Transform end = Node("The Shrine", Vector3.zero);
            var sun = new Vector3(0f, -0.5f, -0.6f);
            // The apse behind: courses of stone taking the light from below.
            var wall = new MeshKit[tones.Length];
            for (int i = 0; i < 30; i++)
                for (int j = 0; j < 16; j++)
                {
                    float x = -45f + i * 3f + (j % 2) * 1.5f, y = Floor + j * 3f, lit = 0.85f * Mathf.Exp(-(x * x + (y + 10f) * (y + 10f)) / 420f) + 0.12f * Hash(i, j + 40);
                    int k = Mathf.Clamp((int)(lit * tones.Length), 0, tones.Length - 2);
                    (wall[k] ??= new MeshKit()).Quad(new Vector3(x + 0.1f, y + 0.1f, 9f), new Vector3(x + 2.9f, y + 0.1f, 9f), new Vector3(x + 2.9f, y + 2.9f, 9f), new Vector3(x + 0.1f, y + 2.9f, 9f), Vector3.back);
                }
            var back = new MeshKit();
            back.Quad(new Vector3(-90f, -40f, 9.4f), new Vector3(90f, -40f, 9.4f), new Vector3(90f, 50f, 9.4f), new Vector3(-90f, 50f, 9.4f), Vector3.back);
            MeshKit.Child(end, "Joints", back.Build("joints"), tones[0], Vector3.zero, Vector3.zero);
            for (int k = 0; k < wall.Length; k++) if (wall[k] != null) MeshKit.Child(end, "Apse", wall[k].Build("apse"), tones[k], Vector3.zero, Vector3.zero);
            var ribs = new Sculpt();
            for (int i = 0; i < 4; i++)
                for (int s = -1; s <= 1; s += 2)
                {
                    // Pairs of ribs rising from the floor and meeting at a spine overhead, one behind another.
                    float wide = 15.5f - 1.6f * i, z = -5f + 3.6f * i, high = 21f - 1.2f * i;
                    var p = new Vector3[10];
                    var w = new float[10];
                    for (int k = 0; k < 10; k++) { float u = k / 9f, a = -0.55f + u * 2.1f; p[k] = new Vector3(s * wide * Mathf.Cos(a) * (1f - 0.04f * k), Floor + 7f + (high - Floor - 7f) * Mathf.Sin(a), z + 1.4f * Mathf.Sin(u * 3f)); w[k] = 0.55f + 1.05f * Mathf.Sin(u * Mathf.PI * 0.8f + 0.5f); }
                    ribs.Tube(p, w, 8, 0.7f);
                }
            for (int i = 0; i < 9; i++) ribs.Lump(new Vector3(0f, 21f - 0.5f * i, -6f + 1.8f * i), new Vector3(1.9f, 1.5f, 1f), Quaternion.identity, 0.08f, 9, 6).Beam(new Vector3(0f, 21.6f - 0.5f * i, -6f + 1.8f * i), new Vector3(0f, 25f - 0.6f * i, -5.4f + 1.8f * i), 0.7f);
            ribs.Box(new Vector3(0f, Floor + 1f, -1f), new Vector3(22f, 2f, 9f)).Box(new Vector3(0f, Floor + 2.6f, 0f), new Vector3(16f, 1.4f, 7f)).Box(new Vector3(0f, Floor + 6.6f, 2f), new Vector3(5.6f, 7f, 2f)).Box(new Vector3(0f, Floor + 10.4f, 2f), new Vector3(6.6f, 0.9f, 2.8f));
            Relief(end, ribs.Done("shrine"), tones, sun, -0.06f);
            var flames = new Sculpt();
            for (int i = 0; i < 34; i++)
            {
                float x = -10f + 20f * i / 33f;
                if (Mathf.Abs(x) < 3f && i % 2 == 0) continue;
                var at = new Vector3(x, Floor + (i % 3 == 0 ? 2.2f : 3.5f) + 0.9f * Hash(i, 41), i % 3 == 0 ? -5f : -3f);
                flames.Tube(new[] { at, at + Vector3.up * 0.5f, at + Vector3.up * 1.3f }, new[] { 0.1f, 0.2f, 0f }, 7);
            }
            Relief(end, flames.Done("shrine lamps"), new[] { warm[2] }, Vector3.up);
            lights.Add(Flare(end, new Vector3(0f, Floor + 5f, -8f), new Vector3(52f, 34f, 1f)));
            return end;
        }

        // ---------------------------------------------------------------- the roll

        /// <summary>
        /// Something kept of a ship, stood on a plinth like a headstone: a hull door, a length of her side with the frames showing, a tail
        /// plane. Her name is on a long plate under it, and somebody still brings a lamp.
        /// </summary>
        Made Marker(int kind)
        {
            var c = new Cast();
            c[hewn].Box(new Vector3(0f, Floor + 0.8f, 0f), new Vector3(3.4f, 1.6f, 9f)).Box(new Vector3(0f, Floor + 1.9f, 0f), new Vector3(2.6f, 0.7f, 8.2f));
            float y = Floor + 2.2f;
            Material skin = kind % 2 == 0 ? hull : livery;
            if (kind == 0)
            {
                // A pressure door in its frame, dogs shut.
                c[hull].Box(new Vector3(0f, y + 5f, -3.2f), new Vector3(1.6f, 10f, 1.2f)).Box(new Vector3(0f, y + 5f, 3.2f), new Vector3(1.6f, 10f, 1.2f)).Box(new Vector3(0f, y + 10f, 0f), new Vector3(1.6f, 1.4f, 7.6f));
                c[livery].Box(new Vector3(0.1f, y + 4.7f, 0f), new Vector3(0.8f, 9.2f, 5f));
                for (int i = 0; i < 4; i++) c[iron].Box(new Vector3(-0.5f, y + 1.4f + i * 2.2f, 0f), new Vector3(0.4f, 0.5f, 4.6f)).Box(new Vector3(-0.6f, y + 1.4f + i * 2.2f, -2.6f), new Vector3(0.6f, 0.9f, 0.7f));
                c[brass].Lathe(new[] { new Vector2(1f, -0.12f), new Vector2(1.2f, 0f), new Vector2(1f, 0.12f) }, 14, new Vector3(-0.9f, y + 5.8f, 0f), Quaternion.Euler(0f, 0f, 90f));
            }
            else if (kind == 1)
            {
                // A curve of hull, torn along the top, with her ribs behind it.
                for (int i = 0; i < 6; i++)
                    for (int k = 0; k < 6; k++)
                    {
                        if (k > 3 && Hash(i, k + 50) < 0.45f) continue;
                        float a = -0.5f + k * 0.2f, b = a + 0.19f, z = -4f + i * 1.34f;
                        Vector3 P(float t, float at) => new Vector3(8f - 8.6f * Mathf.Cos(t), y + 4.6f + 9.4f * Mathf.Sin(t), at);
                        c[skin].Face(P(a, z), P(b, z), P(b, z + 1.3f), P(a, z + 1.3f), Vector3.left).Face(P(a, z), P(b, z), P(b, z + 1.3f), P(a, z + 1.3f), Vector3.right);
                    }
                for (int i = 0; i < 4; i++) c[iron].Beam(new Vector3(1f, y, -3.6f + 2.4f * i), new Vector3(0.7f, y + 6f, -3.6f + 2.4f * i), 0.5f).Beam(new Vector3(0.7f, y + 6f, -3.6f + 2.4f * i), new Vector3(1.6f, y + 10f + 2f * Hash(i, 51), -3.6f + 2.4f * i), 0.4f);
            }
            else if (kind == 2)
            {
                // A fin, swept, its leading edge scorched.
                Vector3[] a = { new Vector3(0f, y, -3.6f), new Vector3(0f, y, 3.8f), new Vector3(0f, y + 12f, 4.6f), new Vector3(0f, y + 12f, 2f) };
                for (int s = -1; s <= 1; s += 2) c[hull].Face(a[0] + Vector3.right * s * 0.5f, a[1] + Vector3.right * s * 0.4f, a[2] + Vector3.right * s * 0.15f, a[3] + Vector3.right * s * 0.2f, Vector3.right * s);
                c[iron].Beam(a[0], a[3], 0.9f).Beam(a[3], a[2], 0.5f).Beam(a[1], a[2], 0.5f);
                for (int i = 1; i < 4; i++) c[iron].Beam(Vector3.Lerp(a[0], a[3], i / 4f), Vector3.Lerp(a[1], a[2], i / 4f), 1.02f - 0.2f * i);
                c[livery].Box(new Vector3(0f, y + 8.6f, 2.6f), new Vector3(0.9f, 1.5f, 2.6f));
            }
            else
            {
                // An engine bell, stood on its mouth.
                c[hull].Lathe(new[] { new Vector2(3.4f, 0f), new Vector2(3.3f, 0.5f), new Vector2(2.6f, 3.2f), new Vector2(1.7f, 5.6f), new Vector2(1.2f, 6.8f), new Vector2(1.5f, 7.6f), new Vector2(1.5f, 9f), new Vector2(0f, 9.4f) }, 18, new Vector3(0f, y, 0f), Quaternion.identity);
                for (int i = 0; i < 4; i++) c[iron].Lathe(new[] { new Vector2(3f - 0.46f * i, 1.4f + 1.4f * i), new Vector2(3.35f - 0.46f * i, 1.55f + 1.4f * i), new Vector2(2.95f - 0.46f * i, 1.75f + 1.4f * i) }, 18, new Vector3(0f, y, 0f), Quaternion.identity);
            }
            c[brass].Box(new Vector3(-1.76f, Floor + 0.9f, 0f), new Vector3(0.12f, 0.9f, 6.6f));
            for (int i = 0; i < 9; i++) if (Hash(i, kind + 52) > 0.2f) c[deep].Box(new Vector3(-1.84f, Floor + 0.9f, -2.6f + 0.65f * i), new Vector3(0.05f, 0.5f, 0.36f));
            OilLamp(c, new Vector3(-2.2f, Floor + 2.4f, -3f), 1.2f);
            return Lamped(c.Done("ship's marker"));
        }

        async void Roll()
        {
            Made[] kinds = { Marker(0), Marker(1), Marker(2), Marker(3) };
            await Slices.Breath;
            for (int s = -1; s <= 1; s += 2)
                for (int row = 0; row < 3; row++)
                {
                    int n = 13 - 2 * row;
                    for (int i = 0; i < n; i++) Tended(kinds[(i * 3 + row + (s > 0 ? 2 : 0)) % 4], new Vector3(s * (18.6f + row * 12f), row * 2.4f, (i + 0.5f * (row % 2)) * Span / n), s > 0 ? 0f : 180f);
                }
            await Slices.Breath;
            Smooth(Loft("Steps", Span / 4f, 4, r => new[] { new Vector2(-62f, Floor + 7.2f), new Vector2(-50f, Floor + 7.2f), new Vector2(-36.4f, Floor + 4.8f), new Vector2(-36.3f, Floor + 2.4f), new Vector2(-24.4f, Floor + 2.4f), new Vector2(-24.3f, Floor), new Vector2(24.3f, Floor), new Vector2(24.4f, Floor + 2.4f), new Vector2(36.3f, Floor + 2.4f), new Vector2(36.4f, Floor + 4.8f), new Vector2(50f, Floor + 7.2f), new Vector2(62f, Floor + 7.2f) }, new[] { stone, hewn }, (r, e) => e == 5 ? 1 : 0, 1f));
            // Square piers far back, and a flat roof on them, cut out of the same rock.
            var pier = new Cast();
            for (int s = -1; s <= 1; s += 2)
            {
                await Slices.Breath;
                pier[stone].Box(new Vector3(s * 55f, 8f, 0f), new Vector3(8f, 56f, 8f)).Box(new Vector3(s * 55f, 26f, 0f), new Vector3(12f, 4f, 12f));
                pier[iron].Beam(new Vector3(s * 24f, 36f, 0f), new Vector3(s * 24f, 17.6f, 0f), 0.16f).Lathe(new[] { new Vector2(2.4f, 0f), new Vector2(2.7f, 0.1f), new Vector2(2.7f, 0.5f), new Vector2(2.4f, 0.6f) }, 16, new Vector3(s * 24f, 15f, 0f), Quaternion.identity);
                for (int k = 0; k < 8; k++) { float a = k * Tunnel.TwoPi / 8f; var o = new Vector3(s * 24f + Mathf.Cos(a) * 2.5f, 15.3f, Mathf.Sin(a) * 2.5f); pier[iron].Beam(o, new Vector3(s * 24f, 17.8f, 0f), 0.1f); OilLamp(pier, o + Vector3.up * 0.6f, 1.1f); }
            }
            await Slices.Breath;
            Made piers = pier.Done("piers");
            await Slices.Breath;
            for (int i = 0; i < 8; i++) Stand(piers, new Vector3(0f, 0f, (i + 0.5f) * Span / 8f));
            await Slices.Breath;
            Loft("Rock Roof", Span / 8f, 4, r => { float d = r == 0 ? 3f : 0f; return new[] { new Vector2(64f, -14f), new Vector2(64f, 33f - d), new Vector2(0f, 36f - d), new Vector2(-64f, 33f - d), new Vector2(-64f, -14f) }; }, new[] { stone }, (r, e) => 0, 1f);
        }

        async void RollAir()
        {
            for (int i = 0; i < 26; i++)
                Wisp(true, i, new Vector3((i % 2 * 2 - 1) * 16.6f, Floor + 3.4f, i / 2 * Span / 13f), default, new Vector2(10f, 9f), 0.26f, t => t.Accent);
            await Slices.Breath;
            for (int i = 0; i < 16; i++)
                Wisp(true, i, new Vector3((i % 2 * 2 - 1) * 24f, 15.6f, (i / 2 + 0.5f) * Span / 8f), default, new Vector2(18f, 13f), 0.28f, t => t.Accent);
        }

        /// <summary>The Prow: the fore part of a warship stood on her frames in the dark, bow toward you and up, the lamps of the whole hall under her.</summary>
        Transform Prow()
        {
            Transform end = Node("The Prow", Vector3.zero);
            var sun = new Vector3(-0.55f, -0.35f, -0.7f);
            var ship = new Sculpt();
            Quaternion rise = Quaternion.Euler(-34f, 21f, -5f);
            var keel = new Vector3(2f, -1f, 6f);
            // Sections back from the stem: narrow and deep forward, flaring to the shoulders, the last of them torn.
            const int cuts = 9, around = 14;
            Vector3 P(int i, int k)
            {
                float u = i / (cuts - 1f), a = k * Tunnel.TwoPi / around, wide = 1.2f + 10.4f * Mathf.Pow(u, 0.7f), deep = 2.2f + 8f * Mathf.Pow(u, 0.6f);
                float x = Mathf.Cos(a) * wide * (Mathf.Sin(a) < 0f ? 0.55f + 0.45f * (1f + Mathf.Sin(a)) : 1f), y = Mathf.Sin(a) * deep;
                return keel + rise * new Vector3(x, y, -25f + 40f * u + (i == cuts - 1 ? 6f * (Hash(k % around, 60) - 0.5f) : 0f));
            }
            for (int i = 0; i + 1 < cuts; i++)
                for (int k = 0; k < around; k++)
                {
                    Vector3 mid = (P(i, k) + P(i + 1, k + 1)) * 0.5f, axis = keel + rise * new Vector3(0f, 0f, -25f + 40f * (i + 0.5f) / (cuts - 1f));
                    if (i > 5 && Hash(i, k + 61) > 0.72f) { ship.Beam(P(i, k), P(i + 1, k), 0.5f); continue; }
                    ship.Face(P(i, k), P(i, k + 1), P(i + 1, k + 1), P(i + 1, k), mid - axis);
                    if (k % 2 == 0) ship.Beam(P(i, k), P(i + 1, k), 0.34f);
                    if (i % 2 == 0) ship.Beam(P(i, k), P(i, k + 1), 0.3f);
                }
            ship.Tube(new[] { P(0, 3) - rise * Vector3.forward * 5f, P(0, 3), P(cuts - 2, 3) }, new[] { 0f, 0.8f, 0.9f }, 6);
            // Hawse, a gun deck, and the stump of the bridge.
            for (int s = -1; s <= 1; s += 2)
            {
                ship.Lathe(new[] { new Vector2(0.7f, 0f), new Vector2(1.2f, 0.2f), new Vector2(1.2f, 0.8f), new Vector2(0.7f, 1f) }, 10, keel + rise * new Vector3(s * 4.6f, 0.4f, -17f), rise * Quaternion.Euler(0f, 0f, s * -90f));
                for (int i = 0; i < 4; i++) ship.Box(keel + rise * new Vector3(s * (6.6f + 0.9f * i), 5f + 0.4f * i, -8f + 5f * i), new Vector3(1.6f, 1.4f, 3f), rise).Beam(keel + rise * new Vector3(s * (7.2f + 0.9f * i), 5f + 0.4f * i, -9f + 5f * i), keel + rise * new Vector3(s * (7.8f + 0.9f * i), 5.2f + 0.4f * i, -13f + 5f * i), 0.4f);
            }
            ship.Box(keel + rise * new Vector3(0f, 11f, 6f), new Vector3(7f, 4f, 7f), rise).Box(keel + rise * new Vector3(0f, 13.6f, 7f), new Vector3(5f, 2.4f, 5f), rise);
            Relief(end, ship.Done("prow"), tones, sun, 0f);
            var cradle = new Sculpt();
            for (int i = 0; i < 3; i++)
                for (int s = -1; s <= 1; s += 2)
                    cradle.Beam(new Vector3(s * (9f + 2f * i), Floor - 4f, -4f + 7f * i), new Vector3(s * 5f + 2f, -9f + 5f * i, 1f + 4f * i), 1.5f).Box(new Vector3(s * (9f + 2f * i), Floor - 3f, -4f + 7f * i), new Vector3(5f, 3f, 5f));
            cradle.Box(new Vector3(0f, Floor - 5f, 0f), new Vector3(46f, 4f, 26f)).Box(new Vector3(0f, Floor - 2.6f, 3f), new Vector3(34f, 1.4f, 20f));
            for (int i = 0; i < 12; i++) { float x = -66f + 12f * i; cradle.Box(new Vector3(x, 6f, 24f), new Vector3(6f, 66f, 5f)); }
            Relief(end, cradle.Done("cradle"), tones, new Vector3(0f, 0.2f, -0.9f), 0.42f);
            var flames = new Sculpt();
            for (int i = 0; i < 46; i++)
            {
                float a = Mathf.PI * (0.05f + 0.9f * i / 45f), r = 19f + 3f * Hash(i, 62);
                var at = new Vector3(Mathf.Cos(a) * r, Floor - 2f + 0.7f * Hash(i, 63), -Mathf.Sin(a) * 9f - 1f);
                flames.Tube(new[] { at, at + Vector3.up * 0.5f, at + Vector3.up * 1.4f }, new[] { 0.1f, 0.21f, 0f }, 7);
            }
            Relief(end, flames.Done("prow lamps"), new[] { warm[2] }, Vector3.up);
            lights.Add(Flare(end, new Vector3(0f, Floor + 2f, -11f), new Vector3(66f, 30f, 1f)));
            return end;
        }

        // ---------------------------------------------------------------- the way between

        /// <summary>
        /// A wheel of stone in its slot across the way, turned until its opening lines up: rim cut with the marks it is set by,
        /// a ring of bones let into the face, and lamps in the wall to either side.
        /// </summary>
        async void StoneDoor()
        {
            Transform g = Node("Stone Door", Vector3.zero);
            var mats = new[] { hewn, stone, deep };
            await Slices.Breath;
            Mesh[] made = Bore((a, u) => 14.9f + 0.5f * Mathf.Abs(u * 2f - 1f), a => 95f, -5f, 5f, 48, 1.2f, mats.Length, (a, r, face) => face == 0 ? 0 : r < 28f ? 0 : 1);
            await Slices.Breath;
            for (int i = 0; i < made.Length; i++) if (made[i] != null) MeshKit.Child(g, "Wall", made[i], mats[i], Vector3.zero, Vector3.zero);
            var c = new Cast();
            for (int end = -1; end <= 1; end += 2)
            {
                await Slices.Breath;
                Quaternion q = Quaternion.Euler(end * 90f, 0f, 0f);
                var at = new Vector3(0f, 0f, end * 5f);
                c[hewn].Lathe(new[] { new Vector2(15.5f, 0f), new Vector2(15.5f, 1.8f), new Vector2(17.2f, 2.4f), new Vector2(18.4f, 1.6f), new Vector2(22.4f, 1.6f), new Vector2(23f, 2.4f), new Vector2(25.4f, 2.4f), new Vector2(26f, 0f) }, 48, at, q);
                for (int k = 0; k < 24; k++)
                {
                    float a = (k + 0.5f) * Tunnel.TwoPi / 24f;
                    Quaternion z = Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg);
                    Vector3 o = z * Vector3.right;
                    c[deep].Box(o * 24.2f + Vector3.forward * end * 7.5f, new Vector3(k % 6 == 0 ? 2f : 1.1f, 0.34f, 0.2f), z);
                    // Long bones laid spokewise in the channel.
                    Vector3 from = o * 18.9f + Vector3.forward * end * 6.8f, to = o * 21.9f + Vector3.forward * end * 6.8f;
                    c[bone].Tube(new[] { from, from + o * 0.4f, from + o * 0.8f, to - o * 0.8f, to - o * 0.4f, to }, new[] { 0f, 0.5f, 0.26f, 0.26f, 0.46f, 0f }, 7);
                }
                for (int s = -1; s <= 1; s += 2)
                    for (int k = 0; k < 3; k++)
                    {
                        var niche = new Vector3(s * 31f, -10f + 10f * k, end * 6f);
                        c[hewn].Box(niche + Vector3.down * 2f, new Vector3(4f, 0.8f, 3f)).Box(niche + new Vector3(-1.8f, 0.8f, 0f), new Vector3(0.6f, 5f, 2f)).Box(niche + new Vector3(1.8f, 0.8f, 0f), new Vector3(0.6f, 5f, 2f)).Box(niche + Vector3.up * 3.6f, new Vector3(4.4f, 0.8f, 2.6f));
                        OilLamp(c, niche + Vector3.down * 1.2f, 2f);
                    }
            }
            lamps.Clear();
            await Slices.Breath;
            Raised(c.Done("stone door", bone), g);
            await Slices.Breath;
            Portal(g);
        }
    }
}
