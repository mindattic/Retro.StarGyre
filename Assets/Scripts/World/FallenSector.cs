using System;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Stage 84, The Fallen Sector (RSG-T273): a district that came down whole across a liner, and the people who stayed in it. The
    /// Broken Quarter, blocks tipped and sheared open with the lamps still lit in their rooms; in by a tear in the liner's side
    /// to the Boiler Hall, where families keep the fires in and her screw hangs in the torn stern; and out under two fallen slabs
    /// to the Roofs, a town of huts and tarpaulins climbing the wreck round her funnels in a dusty morning. It is the palest of
    /// the three, because what hunts there is black.
    /// The stage keeps the liner's ribs at 14 to 17 all round, pylons and storeys at 20 to 26 by its fallen girders, and one roof
    /// from 11 to 24 on the left: nothing here lies nearer than 19 but the gates.
    /// </summary>
    public sealed class FallenSector : CityPlace
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() => Biomes.Own<FallenSector>(84);

        static readonly Color Lantern = new Color(1f, 0.66f, 0.28f), Ember = new Color(1f, 0.32f, 0.08f), Rust = new Color(0.4f, 0.19f, 0.11f);

        protected override District[] Stretch() => new[]
        {
            new District
            {
                Name = "The Broken Quarter", Build = Quarter, Mark = LeaningCourt, Up = 0f,
                Look = t =>
                {
                    t.Rock = new Color(0.44f, 0.3f, 0.33f); t.Accent = Lantern;
                    t.Fog = new Color(0.2f, 0.09f, 0.14f); t.Background = new Color(0.075f, 0.035f, 0.065f);
                    t.FogStart = 26f; t.FogEnd = 150f;
                },
                Air = new Surrounds.Place { Banks = 40, Thick = 0.32f, Size = 30f, Tint = 0.14f, From = 190f, To = 350f }
            },
            new District
            {
                Name = "The Boiler Hall", From = 0.32f, Gate = Tear, Build = BoilerHall, Mark = GreatScrew, Up = 0f, Closed = true,
                Look = t =>
                {
                    t.Rock = new Color(0.34f, 0.3f, 0.29f); t.Accent = Ember;
                    t.Fog = new Color(0.095f, 0.042f, 0.026f); t.Background = new Color(0.03f, 0.016f, 0.014f);
                    t.FogStart = 28f; t.FogEnd = 140f;
                },
                Air = new Surrounds.Place { Banks = 22, Thick = 0.24f, Size = 24f, Tint = 0.4f, From = 20f, To = 160f }
            },
            new District
            {
                Name = "The Roofs", From = 0.62f, Gate = FallenSlabs, Build = Roofs, Mark = Funnels, Up = 0f,
                Look = t =>
                {
                    t.Rock = new Color(0.56f, 0.44f, 0.36f); t.Accent = Lantern;
                    t.Fog = new Color(0.43f, 0.28f, 0.19f); t.Background = new Color(0.31f, 0.2f, 0.17f);
                    t.FogStart = 28f; t.FogEnd = 160f;
                },
                Air = new Surrounds.Place { Banks = 42, Thick = 0.3f, Size = 34f, Pale = 0.25f, Tint = 0.12f, From = 185f, To = 355f }
            }
        };

        Material Hulk(float how, float rust) => Solid(t => Color.Lerp(Color.Lerp(t.Rock, new Color(0.36f, 0.36f, 0.38f), 0.4f), Rust, rust) * how, 0.08f, Surface.Plate, 5f);

        /// <summary>
        /// The slope of rubble the way was cleared through: from its foot at near up to high at the far side, both banks. reach is
        /// how far out it runs.
        /// </summary>
        void Banks(Material stone, float near, float high, float reach)
        {
            const int rows = 22, across = 14;
            for (int s = -1; s <= 1; s += 2)
            {
                float side = s;
                Length[] bank = Loft("Rubble Bank", Span * 0.5f, rows, r =>
                {
                    var o = new Vector2[across];
                    float u = r * Tunnel.TwoPi / rows;
                    for (int i = 0; i < across; i++)
                    {
                        float k = i / (across - 1f), rough = i == 0 ? 0f : 2.6f * (Hash(r, i + (side > 0f ? 150 : 170)) - 0.5f) + 2f * Mathf.Sin(u * 2f + i * 0.8f + side) * k;
                        o[i] = new Vector2(side * (near + (reach - near) * Mathf.Pow(k, 1.2f) + (i == 0 ? 0f : 1.6f * (Hash(r, i + 190) - 0.5f))), Mathf.Lerp(-23.4f, high, Mathf.Pow(k, 0.8f)) + rough);
                    }
                    return o;
                }, new[] { stone }, (r, e) => 0, -side * -1f);
                Smooth(0.72f, Array.ConvertAll(bank, l => l.Mesh));
            }
        }

        /// <summary>What is left of the road: its slabs, tilted and parted, with chips of everything between them.</summary>
        void Way(Material slab, Material chip)
        {
            const float period = Span * 0.25f;
            Transform n = Node("Broken Road", Vector3.zero);
            Put(n, "Slabs", slab, k =>
            {
                for (int i = 0; i < 28; i++)
                {
                    if (Hash(i, 320) < 0.14f) continue;
                    float x = (i % 4 - 1.5f) * 9.6f + 1.4f * (Hash(i, 321) - 0.5f), z = (i / 4 + 0.5f) * period / 7f;
                    k.Box(new Vector3(x, -23.4f + 0.7f * Hash(i, 322), z), new Vector3(8.8f, 0.9f, period / 7f - 0.7f), Quaternion.Euler(9f * (Hash(i, 323) - 0.5f), 8f * (Hash(i, 324) - 0.5f), 9f * (Hash(i, 325) - 0.5f)));
                }
            });
            Put(n, "Chips", chip, k => { for (int i = 0; i < 46; i++) { float size = 0.4f + 1.3f * Hash(i, 326) * Hash(i, 327); k.Lump(new Vector3(40f * (Hash(i, 328) - 0.5f), -22.6f, period * Hash(i, 329)), new Vector3(size, size * 0.7f, size), Quaternion.Euler(40f * i, 70f * i, 0f), 0.3f, 6, 4); } });
            Strew(n, period);
        }

        // ---------------------------------------------------------------- the Broken Quarter

        /// <summary>
        /// A block of flats with its street side sheared off: floors, party walls and back wall, on y 0, open toward -x. The stone,
        /// the rooms' own walls, what was left in them, and the lamps of whoever lives there still.
        /// </summary>
        static Mesh[] Sheared(int seed, int floors, float deep)
        {
            Mesh One(int n) => MeshKit.Keep($"sheared{seed}/{floors}/{deep}/{n}", () => Cut(seed, floors, deep)[n]);
            return new[] { One(0), One(1), One(2), One(3) };
        }

        static Mesh[] Cut(int seed, int floors, float deep)
        {
            Sculpt slab = new Sculpt(), room = new Sculpt(), left = new Sculpt(), lamp = new Sculpt();
            const float each = 4.6f;
            const int bays = 3;
            float bay = deep / bays;
            for (int f = 0; f <= floors; f++)
            {
                for (int b = 0; b < bays; b++)
                {
                    // Every floor ends where it broke.
                    float edge = 1.6f + 4.4f * Hash(seed + f, b + 200) * (f / (float)floors), z = (b - 1f) * bay, sag = Hash(seed + f, b + 203) > 0.78f ? 13f : 0f;
                    if (f == floors && Hash(seed, b + 206) > 0.6f) continue;
                    slab.Box(new Vector3((edge + 13f) * 0.5f, f * each - (sag > 0f ? 0.9f : 0f), z), new Vector3(13f - edge, 0.7f, bay - 0.1f), Quaternion.Euler(0f, 0f, sag));
                    for (int k = 0; k < 3; k++) left.Beam(new Vector3(edge + 0.2f, f * each - (sag > 0f ? 2.2f : 0f), z + (k - 1f) * bay * 0.3f), new Vector3(edge - 1.4f - k % 2, f * each - (sag > 0f ? 3f : 0f) + 0.5f - 0.7f * k, z + (k - 1f) * bay * 0.3f + 0.4f), 0.14f);
                    if (f == floors || sag > 0f) continue;
                    room.Box(new Vector3(12.4f, (f + 0.5f) * each, z), new Vector3(0.5f, each - 0.7f, bay - 0.5f));
                    if (Hash(seed + f * 3, b + 209) < 0.7f) left.Box(new Vector3(edge + 3.4f, f * each + 0.9f, z + bay * 0.2f), new Vector3(1.7f, 1f, 2f)).Box(new Vector3(11.6f, f * each + 1.5f, z - bay * 0.22f), new Vector3(0.9f, 2.3f, 1.7f));
                    if (Hash(seed + f * 5, b + 212) < 0.42f) { lamp.Lump(new Vector3(edge + 4f, f * each + 3.1f, z), new Vector3(0.36f, 0.5f, 0.36f), Quaternion.identity, 0f, 6, 4); lamp.Box(new Vector3(12.05f, f * each + 2.3f, z + bay * 0.12f), new Vector3(0.12f, 2f, 1.5f)); }
                }
                if (f < floors) for (int b = 0; b <= bays; b++) { float edge = 4.4f + 5f * Hash(seed + f, b + 215); slab.Box(new Vector3((edge + 13f) * 0.5f, (f + 0.5f) * each, (b - 1.5f) * bay), new Vector3(13f - edge, each - 0.68f, 0.44f)); }
            }
            slab.Box(new Vector3(13.4f, floors * each * 0.5f - 0.6f, 0f), new Vector3(1f, floors * each + 1f, deep + 0.6f));
            return new[] { slab.Done("sheared block"), room.Done("sheared rooms"), left.Done("sheared remains"), lamp.Done("sheared lamps") };
        }

        async void Quarter()
        {
            Material stone = Concrete(0.72f, 9f), pale = Concrete(1.02f, 8f), rubble = Solid(t => t.Rock * 0.6f, 0.08f, Surface.Rock, 11f), iron = Iron(0.4f), lamp = Shine(t => Lantern * 1.8f), dark = Iron(0.25f);
            Material[] wall = { Rooms(t => t.Rock * 0.62f, Warm * 0.8f, 11f), Rooms(t => t.Rock * new Color(0.6f, 0.45f, 0.45f), Warm * 0.55f, 13f), Rooms(t => t.Rock * new Color(0.7f, 0.62f, 0.55f), Color.black, 12f) };
            Material[] paper = { Worn(t => new Color(0.42f, 0.24f, 0.2f), 0.12f, 5f), Worn(t => new Color(0.3f, 0.33f, 0.27f), 0.12f, 5f), Worn(t => new Color(0.45f, 0.35f, 0.21f), 0.12f, 5f) };
            Banks(rubble, 19.5f, -7f, 92f);
            Way(stone, rubble);
            for (int i = 0; i < 12; i++)
            {
                await Slices.Breath;
                float s = i % 2 * 2f - 1f, lean = (i % 3 - 1f) * 8f + 5f * (Hash(i, 220) - 0.5f);
                Transform n = Node("Sheared Block", Vector3.zero), b = Joint(n, new Vector3(s * (32f + 3f * Hash(i, 221)), -21f, 0f));
                b.localScale = new Vector3(s, 1f, 1f);
                b.localRotation = Quaternion.Euler(7f * (Hash(i, 222) - 0.5f), 0f, -s * Mathf.Abs(lean)) * Quaternion.Euler(0f, -s * (34f + 22f * Hash(i, 223)), 0f);
                Mesh[] m = Sheared(i % 4, 6 + i % 4, 19f);
                Part(b, "Slabs", m[0], i % 2 == 0 ? stone : pale, Vector3.zero, Vector3.zero, Vector3.one); Part(b, "Rooms", m[1], paper[i % 3], Vector3.zero, Vector3.zero, Vector3.one);
                Part(b, "Remains", m[2], iron, Vector3.zero, Vector3.zero, Vector3.one); Part(b, "Lamps", m[3], lamp, Vector3.zero, Vector3.zero, Vector3.one);
                Aim(Stream(n, new Vector3(0f, 0f, Back + (i / 2 + 0.25f + 0.5f * (i % 2)) * Span / 6f)));
            }
            // Behind them whole towers that went over: some lie on the next one, some stand at a slant with no foundations.
            for (int i = 0; i < 14; i++)
            {
                await Slices.Breath;
                float s = i % 2 * 2f - 1f, h = 48f + 16f * Hash(i, 224), lean = i % 4 == 0 ? 52f : 12f + 16f * Hash(i, 225);
                Transform n = Node("Fallen Tower", Vector3.zero);
                Raise(n, Tower(new[] { 0, 1, 4, 0, 3 }[i % 5], i % 3 + 10, 17f, h, 16f), wall[i % 3], stone, iron, i % 4 == 0 ? lamp : dark, new Vector3(s * (54f + 14f * Hash(i, 226)), -24f, 0f), 90f * (i % 4), s * (i % 3 == 2 ? 1f : -1f) * lean, 24f * (Hash(i, 227) - 0.5f));
                Aim(Stream(n, new Vector3(0f, 0f, Back + (i / 2 + 0.5f * (i % 2)) * Span / 7f)));
            }
            // Pieces of floor and wall that came down by the way, their bars standing out of them.
            for (int i = 0; i < 26; i++)
            {
                await Slices.Breath;
                float s = i % 2 * 2f - 1f, size = 2f + 2.6f * Hash(i, 228);
                Transform n = Node("Slab", Vector3.zero);
                Put(n, "Slab", i % 3 == 0 ? pale : stone, k => { k.Box(Vector3.zero, new Vector3(size * 1.7f, 0.7f, size * 1.4f)); k.Box(new Vector3(size * 0.5f, 0.9f, size * 0.3f), new Vector3(size * 0.5f, 1.3f, 0.6f)); k.Lump(new Vector3(-size * 0.7f, -0.6f, size * 0.5f), new Vector3(1.2f, 0.9f, 1.1f), Quaternion.identity, 0.26f, 7, 4); });
                Put(n, "Bars", iron, k => { for (int c = 0; c < 4; c++) k.Tube(new[] { new Vector3(size * 0.84f, 0f, (c - 1.5f) * size * 0.3f), new Vector3(size * 0.84f + 1f, 0.2f + 0.3f * c, (c - 1.5f) * size * 0.32f), new Vector3(size * 0.84f + 1.5f, 1.1f, (c - 1.5f) * size * 0.4f) }, new[] { 0.09f, 0.08f, 0.05f }, 4); });
                n.localRotation = Quaternion.Euler(30f * (Hash(i, 229) - 0.5f), 360f * Hash(i, 230), s * (14f + 34f * Hash(i, 231)));
                Stream(n, new Vector3(s * (22.6f + 5f * Hash(i, 232)), -20.6f + 1.6f * Hash(i, 233), Back + (i + 0.5f) * Span / 26f));
            }
            // Washing and lanterns strung over the way, from what stands on one side to what stands on the other.
            await Slices.Breath;
            for (int i = 0; i < 9; i++) Strung(i, 19.5f + 5f * Hash(i, 234), 30f, iron, lamp, Back + (i + 0.4f) * Span / 9f);
        }

        /// <summary>A line of lanterns right across, high over the lane.</summary>
        void Strung(int seed, float y, float half, Material line, Material lamp, float z)
        {
            Transform n = Node("Lantern Line", Vector3.zero);
            float tilt = 6f * (Hash(seed, 235) - 0.5f), slant = 16f * (Hash(seed, 236) - 0.5f);
            Vector3 a = new Vector3(-half, y + 5f - tilt, -slant), b = new Vector3(half, y + 5f + tilt, slant);
            Put(n, "Line", line, k => { Cable(k, a, b, 4f, 0.09f, 12); for (int c = 1; c < 10; c++) { float u = c / 10f; Vector3 p = Vector3.Lerp(a, b, u) + Vector3.down * (16f * u * (1f - u)); k.Beam(p, p + Vector3.down * 0.7f, 0.05f); } });
            Put(n, "Lanterns", lamp, k => { for (int c = 1; c < 10; c++) { if (Hash(seed + c, 237) < 0.2f) continue; float u = c / 10f; k.Lump(Vector3.Lerp(a, b, u) + Vector3.down * (16f * u * (1f - u) + 1.05f), new Vector3(0.3f, 0.42f, 0.3f), Quaternion.identity, 0f, 6, 4); } });
            Aim(Stream(n, new Vector3(0f, 0f, z)));
        }

        /// <summary>Two halves of one great court: it broke at the waist and its head came to rest on its neighbour. There are lights on in both.</summary>
        Transform LeaningCourt()
        {
            Transform end = Node("The Leaning Court", Vector3.zero);
            Material[] tone = Far(t => new Color(0.56f, 0.27f, 0.29f)), back = Far(t => new Color(0.42f, 0.2f, 0.27f));
            Material window = Distant(t => Lantern * 1.25f), dusk = Distant(t => new Color(0.8f, 0.42f, 0.32f) * 0.62f);
            var sun = new Vector3(0.7f, 0.25f, -0.5f);
            // A slab block with its storeys, balconies and stair towers, w half wide.
            void Block(Transform on, float w, float h, float z, int seed)
            {
                var s = new Sculpt();
                s.Box(new Vector3(0f, h * 0.5f, 0f), new Vector3(w * 2f, h, z * 2f));
                int n = Mathf.RoundToInt(h / 4f);
                for (int f = 1; f < n; f++) if (Hash(seed + f, 238) > 0.12f) s.Box(new Vector3(0f, f * 4f, -z - 0.6f), new Vector3(w * 1.94f, 0.7f, 1.6f));
                for (int e = -1; e <= 1; e++) s.Box(new Vector3(e * w * 0.66f, h * 0.5f + 1f, -z - 0.9f), new Vector3(1.6f, h + 2f, 2f));
                // Its broken end: walls left standing at all heights.
                for (int k = 0; k < 7; k++) s.Box(new Vector3((k - 3f) * w * 0.29f, h + 1.4f * Hash(seed + k, 239) * 3f, -z * 0.5f + z * (k % 2)), new Vector3(w * 0.25f, 8f * Hash(seed + k, 240) + 1f, z * 0.8f));
                Relief(on, s.Done("court"), tone, Quaternion.Inverse(on.localRotation) * sun);
                Put(on, "Lit Rooms", window, k => { for (int f = 0; f < n; f++) for (int c = 0; c < 8; c++) if (Hash(seed + f * 8 + c, 241) > 0.8f) k.Box(new Vector3((c - 3.5f) * w * 0.24f, f * 4f + 2.2f, -z - 0.14f), new Vector3(w * 0.12f, 1.7f, 0.2f)); });
            }
            Transform foot = Joint(end, new Vector3(-44f, -34f, 6f)); foot.localRotation = Quaternion.Euler(0f, 0f, 7f); Block(foot, 14f, 52f, 6f, 1);
            Transform head = Joint(end, new Vector3(-41f, 11f, -5f)); head.localRotation = Quaternion.Euler(0f, 0f, -66f); Block(head, 12f, 70f, 5f, 40);
            Transform next = Joint(end, new Vector3(45f, -34f, 8f)); next.localRotation = Quaternion.Euler(0f, 0f, -5f); Block(next, 15f, 62f, 7f, 80);
            var far = new Sculpt();
            for (int i = 0; i < 18; i++)
            {
                float x = (i - 8.5f) * 9.4f, h = 26f + 26f * Hash(i, 242);
                far.Box(new Vector3(x, h * 0.4f - 34f, 24f), new Vector3(8f + 4f * Hash(i, 243), h * 1.3f, 3f), Quaternion.Euler(0f, 0f, 50f * (Hash(i, 244) - 0.5f)));
            }
            for (int i = 0; i < 30; i++) far.Lump(new Vector3((i - 14.5f) * 5.6f, -33f + 3f * Hash(i, 245), 2f - 8f * Hash(i, 246)), new Vector3(5f, 4f + 4f * Hash(i, 247), 3f), Quaternion.Euler(0f, 0f, 40f * i), 0.26f, 7, 5);
            Relief(end, far.Done("fallen skyline"), back, sun, 0.05f);
            Put(end, "Afterglow", dusk, k => k.Tube(new[] { new Vector3(6f, -6f, 30f), new Vector3(6f, -6f, 31f) }, new[] { 13f, 13f }, 30));
            Veil air = Before(end);
            air.Glow(new Vector3(6f, -6f, 36f), new Vector3(170f, 120f, 1f), t => new Color(1f, 0.36f, 0.3f) * 0.34f);
            return end;
        }

        // ---------------------------------------------------------------- the tear

        /// <summary>The liner's side, plate over plate, torn where the district came through it; the frames show in the hole, the edges curl.</summary>
        async void Tear()
        {
            Transform g = Node("Tear in the Liner", Vector3.zero);
            Material[] plate = { Hulk(0.62f, 0.3f), Hulk(0.8f, 0.5f), Hulk(0.34f, 0.6f) };
            Material rib = Hulk(0.55f, 0.5f), port = Shine(t => Lantern * 1.3f), rim = Hulk(1f, 0.2f);
            float In(float a, float u) => 16.6f + 5.4f * Hash(Mathf.RoundToInt(a * 14f), 248) * Hash(Mathf.RoundToInt(a * 14f), 249) + 1.6f * (1f + Uneven(a, 3f)) + 1f * u;
            float Out(float a) => Builder.Edge(a, 92f, 52f, 25f);
            await Slices.Breath;
            Mesh[] m = Bore(In, Out, 0f, 7f, 88, 0f, 3, (a, r, face) => face == 0 ? 2 : Mathf.Repeat(Mathf.Sin(a) * r + 60f, 15f) < 1.7f ? 1 : 0);
            await Slices.Breath;
            for (int i = 0; i < 3; i++) if (m[i] != null) Part(g, "Plates", m[i], plate[i], Vector3.zero, Vector3.zero, Vector3.one);
            Part(g, "Plate Edge", Builder.Rim(Out, 0f, 7f, 88), plate[0], Vector3.zero, Vector3.zero, Vector3.one);
            Put(g, "Torn Edges", rim, s =>
            {
                for (int k = 0; k < 17; k++)
                {
                    // Tongues of plate bent back out of the hole.
                    float a = (k + 0.4f * Hash(k, 250)) * Tunnel.TwoPi / 17f, w = 0.09f + 0.07f * Hash(k, 251), r = In(a, 0f) + 0.6f, l = 4f + 5f * Hash(k, 252);
                    Vector3 p = Around(a - w, r, -0.6f), q = Around(a + w, r, -0.6f), p1 = Around(a - w * 0.8f, r + 1.4f, -l * 0.6f), q1 = Around(a + w * 0.8f, r + 1.4f, -l * 0.6f), tip = Around(a + 0.03f, r + 4f + 2f * Hash(k, 253), -l);
                    s.Sheet(p, q, q1, p1).Sheet(p1, q1, tip, tip);
                }
            });
            Put(g, "Frames", rib, s =>
            {
                // Her frames behind the plate, broken off round the hole at their own lengths.
                for (int k = 0; k < 9; k++)
                {
                    float x = (k - 4f) * 11f;
                    for (int e = -1; e <= 1; e += 2)
                    {
                        float free = Mathf.Abs(x) < 21f ? Mathf.Sqrt(21f * 21f - x * x) : 0f, to = e < 0 ? -25f : 50f;
                        if (e < 0 && free > 20f) continue;
                        s.Box(new Vector3(x, (e * free + to) * 0.5f, 8.4f), new Vector3(1.1f, Mathf.Abs(to - e * free), 2.4f));
                    }
                }
                for (int k = 0; k < 6; k++) for (int e = -1; e <= 1; e += 2) s.Box(new Vector3(e * 57f, -18f + k * 13f, -0.8f), new Vector3(68f, 0.8f, 1.6f));
            });
            Put(g, "Ports", port, s => { for (int row = 0; row < 3; row++) for (int k = 0; k < 18; k++) { float x = (k - 8.5f) * 9f, y = -5f + row * 13f; if (x * x + y * y < 720f || Hash(k + row * 18, 254) < 0.4f) continue; s.Rod(new Vector3(x, y, -0.5f), new Vector3(x, y, 0.4f), 1f, 10); } });
            Put(g, "Port Rims", rib, s => { for (int row = 0; row < 3; row++) for (int k = 0; k < 18; k++) { float x = (k - 8.5f) * 9f, y = -5f + row * 13f; if (x * x + y * y < 720f) continue; s.Hoop(new Vector3(x, y, -0.6f), Vector3.right, Vector3.up, 1.3f, 0.3f, 12, 4); } });
            await Slices.Breath;
            Portal(g, 0f);
        }

        // ---------------------------------------------------------------- the Boiler Hall

        async void BoilerHall()
        {
            Material plate = Hulk(0.5f, 0.35f), shell = Hulk(0.62f, 0.5f), rib = Hulk(0.72f, 0.3f), dark = Iron(0.24f), brass = Solid(t => new Color(0.27f, 0.17f, 0.08f), 0.1f, Surface.Plate, 3f), lag = Solid(t => new Color(0.27f, 0.23f, 0.2f), 0.08f, Surface.Plate, 4f);
            Material fire = Shine(t => Ember * 2f), lamp = Shine(t => Lantern * 1.7f), deck = Iron(0.36f, 4f);
            const float bay = Span / 10f;
            // Her sides from the bilge to the deckhead, frames standing in from them, holes where the light falls in.
            var girth = new[] { new Vector2(18f, -21.4f), new Vector2(34f, -20.6f), new Vector2(46f, -14f), new Vector2(52f, 0f), new Vector2(52f, 18f), new Vector2(47f, 31f), new Vector2(26f, 35f), new Vector2(0f, 36f) };
            for (int s = -1; s <= 1; s += 2)
            {
                await Slices.Breath;
                Vector2[] side = Array.ConvertAll(girth, p => new Vector2(p.x * s, p.y));
                Loft("Liner's Side", Span * 0.5f, 10, r => side, new[] { plate }, (r, e) => e == 5 && (r * 3 + (s > 0 ? 1 : 0)) % 7 == 0 || e == 3 && r == (s > 0 ? 2 : 7) ? -1 : 0, s);
            }
            Transform frame = Node("Frames", Vector3.zero);
            Put(frame, "Frames", rib, k => { for (int s = -1; s <= 1; s += 2) for (int i = 0; i + 1 < girth.Length; i++) { Vector3 a = new Vector3(girth[i].x * s * 0.975f, girth[i].y * 0.97f, 0f), b = new Vector3(girth[i + 1].x * s * 0.975f, girth[i + 1].y * 0.97f, 0f); k.Beam(a, b, 1.3f); if (i > 1) k.Beam(a * 0.95f, b * 0.95f, 0.6f); } });
            Put(frame, "Floor Plates", deck, k => { for (int e = -1; e <= 1; e++) k.Box(new Vector3(e * 11.6f, -20.8f, bay * 0.5f), new Vector3(11.2f, 0.5f, bay - 0.4f)); for (int e = -1; e <= 1; e += 2) for (int c = 0; c < 5; c++) k.Beam(new Vector3(e * 17.4f, -20.6f, (c + 0.5f) * bay * 0.2f), new Vector3(e * 17.4f, -18.4f, (c + 0.5f) * bay * 0.2f), 0.16f); for (int e = -1; e <= 1; e += 2) k.Beam(new Vector3(e * 17.4f, -18.4f, 0f), new Vector3(e * 17.4f, -18.4f, bay), 0.2f); });
            await Slices.Breath;
            Strew(frame, bay);

            // Boilers two high, end on to the way: riveted drums, a round furnace door to each, fires in most.
            await Slices.Breath;
            Mesh drum = MeshKit.Keep("liner boiler", () => new Sculpt().With(k =>
            {
                k.Tube(new[] { new Vector3(0f, 0f, 0f), new Vector3(0.7f, 0f, 0f), new Vector3(17f, 0f, 0f) }, new[] { 6.1f, 6.7f, 6.7f }, 22);
                for (int c = 0; c < 4; c++) k.Hoop(new Vector3(2f + c * 4.4f, 0f, 0f), Vector3.up, Vector3.forward, 6.8f, 0.3f, 22, 4);
                for (int c = 0; c < 18; c++) { float a = c * Tunnel.TwoPi / 18f; k.Lump(new Vector3(0.1f, Mathf.Cos(a) * 5.7f, Mathf.Sin(a) * 5.7f), Vector3.one * 0.26f, Quaternion.identity, 0f, 5, 3); }
            }).Done("boiler")), doors = MeshKit.Keep("liner boiler doors", () => new Sculpt().With(k =>
            {
                // One round door low down, its bars across the fire and its leaf swung back; two pipes down one side.
                var p = new Vector3(-0.2f, -1.9f, 0f);
                k.Hoop(p, Vector3.up, Vector3.forward, 2.5f, 0.5f, 20, 5).Rod(p + new Vector3(-0.8f, 0f, 5.1f), p + new Vector3(-0.4f, 0f, 5.2f), 2.2f, 16).Beam(p + new Vector3(-0.5f, 0f, 2.6f), p + new Vector3(-0.6f, 0f, 3.4f), 0.5f);
                for (int c = -2; c <= 2; c++) { float h = Mathf.Sqrt(1f - c * c * 0.14f) * 2.4f; k.Beam(p + new Vector3(-0.16f, -h, c * 0.85f), p + new Vector3(-0.16f, h, c * 0.85f), 0.24f); }
                for (int c = 0; c < 2; c++) k.Rod(new Vector3(-0.5f, -4f + c * 0.6f, -3.7f - c * 0.9f), new Vector3(-0.5f, 4.2f - c, -3.7f - c * 0.9f), 0.24f, 6);
            }).Done("boiler doors")), glow = MeshKit.Keep("liner boiler fires", () => new Sculpt().With(k => { k.Rod(new Vector3(-0.12f, -1.9f, 0f), new Vector3(0.1f, -1.9f, 0f), 2.3f, 18); }).Done("boiler fires"));
            for (int i = 0; i < 20; i++)
            {
                await Slices.Breath;
                float s = i % 2 * 2f - 1f;
                Transform n = Node("Boilers", Vector3.zero);
                for (int up = 0; up < 2; up++)
                {
                    if (up == 1 && Hash(i, 260) < 0.24f) continue;
                    Transform b = Joint(n, new Vector3(s * (24.5f + up * 2.6f), -13.4f + up * 14.6f, 0f));
                    b.localRotation = Quaternion.Euler(0f, s > 0f ? 0f : 180f, 0f);
                    Part(b, "Drum", drum, up == 0 ? shell : plate, Vector3.zero, Vector3.zero, Vector3.one);
                    Part(b, "Doors", doors, i % 3 == 0 ? brass : dark, Vector3.zero, Vector3.zero, Vector3.one);
                    if (Hash(i, 261 + up) > 0.3f)
                    {
                        Part(b, "Fires", glow, fire, Vector3.zero, Vector3.zero, Vector3.one);
                        Light(b, new Vector3(-1.4f, -2f, 0f), 0.24f, Ember, i * 0.31f, 0.18f);
                    }
                }
                // Uptakes to the deckhead, a gallery along the upper row with a ladder, somebody's lamp.
                Put(n, "Uptakes", lag, k => k.Tube(new[] { new Vector3(s * 34f, 6f, 0f), new Vector3(s * 34f, 14f, 0f), new Vector3(s * 31f, 22f, 0f), new Vector3(s * 24f, 30f, 0f), new Vector3(s * 22f, 36f, 0f) }, new[] { 2.4f, 2.4f, 2.3f, 2.3f, 2.4f }, 10));
                Put(n, "Gallery", deck, k =>
                {
                    k.Box(new Vector3(s * 23.6f, -6.4f, 0f), new Vector3(4.4f, 0.3f, bay - 0.3f)).Beam(new Vector3(s * 21.6f, -4.4f, -bay * 0.5f), new Vector3(s * 21.6f, -4.4f, bay * 0.5f), 0.16f);
                    for (int c = 0; c < 6; c++) k.Beam(new Vector3(s * 21.6f, -6.4f, (c - 2.5f) * bay / 6f), new Vector3(s * 21.6f, -4.4f, (c - 2.5f) * bay / 6f), 0.12f);
                    if (i % 3 == 0) for (int e = 0; e < 2; e++) k.Beam(new Vector3(s * 20.6f, -20.6f, 6f + e), new Vector3(s * 22f, -6f, 6f + e), 0.16f);
                    if (i % 3 == 0) for (int c = 0; c < 9; c++) k.Beam(new Vector3(s * (20.7f + 0.14f * c), -19.6f + c * 1.5f, 6f), new Vector3(s * (20.7f + 0.14f * c), -19.6f + c * 1.5f, 7f), 0.12f);
                });
                if (i % 2 == i / 2 % 2) Put(n, "Lamps", lamp, k => k.Lump(new Vector3(s * 21.8f, -3.4f, 3f), new Vector3(0.3f, 0.45f, 0.3f), Quaternion.identity, 0f, 6, 4).Lump(new Vector3(s * 22.4f, 9.4f, -5f), new Vector3(0.3f, 0.45f, 0.3f), Quaternion.identity, 0f, 6, 4));
                Aim(Stream(n, new Vector3(0f, 0f, Back + (i / 2 + 0.5f) * bay)));
            }
            // Steam mains overhead, lagged and hung on straps, with their valves.
            for (int p = 0; p < 4; p++)
            {
                await Slices.Breath;
                float x = new[] { -15f, -6f, 7.5f, 16f }[p], y = new[] { 25f, 29f, 27.4f, 23.4f }[p], r = new[] { 1.5f, 1f, 1.9f, 1.1f }[p];
                Transform n = Node("Steam Main", Vector3.zero);
                Put(n, "Main", p % 2 == 0 ? lag : shell, k =>
                {
                    for (int c = 0; c < 2; c++) k.Rod(new Vector3(x, y, c * bay * 0.5f), new Vector3(x, y, (c + 1f) * bay * 0.5f), r, 10).Rod(new Vector3(x, y, c * bay * 0.5f - 0.3f), new Vector3(x, y, c * bay * 0.5f + 0.3f), r * 1.35f, 12);
                    k.Beam(new Vector3(x - r * 1.3f, y, 4f), new Vector3(x - r * 1.3f, 36f, 4f), 0.2f).Beam(new Vector3(x + r * 1.3f, y, 4f), new Vector3(x + r * 1.3f, 36f, 4f), 0.2f);
                    if (p == 2) k.Rod(new Vector3(x, y, 11f), new Vector3(x + 3.6f, y - 1.4f, 11f), 0.4f, 7).Hoop(new Vector3(x + 3.7f, y - 1.45f, 11f), Vector3.forward, new Vector3(0.36f, 0.93f, 0f), 1.4f, 0.2f, 12, 4);
                });
                Strew(n, bay);
            }
            await Slices.Breath;
            for (int i = 0; i < 5; i++) Strung(i + 40, 17.4f, 21f, dark, lamp, Back + (i + 0.6f) * Span / 5f);
        }

        /// <summary>Her screw, four blades each as tall as a house, hung in the torn stern with the morning behind it.</summary>
        Transform GreatScrew()
        {
            Transform end = Node("The Great Screw", Vector3.zero);
            Material[] tone = Far(t => new Color(0.72f, 0.42f, 0.2f)), hull = Far(t => new Color(0.3f, 0.15f, 0.1f));
            var sun = new Vector3(0.55f, 0.6f, -0.45f);
            var mid = new Vector3(0f, 3f, -4f);
            var s = new Sculpt();
            for (int b = 0; b < 4; b++)
            {
                float at = b * Mathf.PI * 0.5f + 0.5f;
                // A blade: chords along its length, twisting as they go out, broad past the middle.
                Vector3 P(int i, int k, float face)
                {
                    float u = i / 8f, r = 3f + 23f * u, chord = (3.2f + 9f * Mathf.Sin(Mathf.PI * Mathf.Pow(u, 0.8f) * 0.94f)) * (u > 0.96f ? 0.35f : 1f), twist = Mathf.Lerp(62f, 24f, u) * Mathf.Deg2Rad, c = (k / 4f - 0.5f) * chord, belly = 0.9f * (1f - u) * (1f - 4f * (k / 4f - 0.5f) * (k / 4f - 0.5f));
                    Vector3 o = new Vector3(Mathf.Cos(at), Mathf.Sin(at), 0f), side = new Vector3(-Mathf.Sin(at), Mathf.Cos(at), 0f);
                    return mid + o * r + side * (c * Mathf.Cos(twist) - 3f * u * u) + Vector3.forward * (c * Mathf.Sin(twist) + face * belly);
                }
                for (int i = 0; i < 8; i++) for (int k = 0; k < 4; k++) for (int f = -1; f <= 1; f += 2) s.Face(P(i, k, f), P(i + 1, k, f), P(i + 1, k + 1, f), P(i, k + 1, f), new Vector3(0f, 0f, f));
            }
            s.Tube(new[] { mid + Vector3.back * 7f, mid + Vector3.back * 5f, mid + Vector3.back * 1f, mid + Vector3.forward * 5f, mid + Vector3.forward * 22f }, new[] { 0.4f, 2.6f, 4.4f, 4.6f, 3f }, 18);
            Relief(end, s.Done("great screw"), tone, sun);
            // The stern round it: frames and strakes, a ragged hole through plate after plate.
            var h = new Sculpt();
            for (int ring = 0; ring < 3; ring++)
            {
                const int n = 48;
                float z = 4f + ring * 4f;
                float In(int i) => 29f + ring * 2f + 7f * Hash(i % n, 262 + ring) + 3f * Mathf.Sin(i % n * 0.9f + ring);
                for (int i = 0; i < n; i++) { float a = i * Tunnel.TwoPi / n, b = (i + 1f) * Tunnel.TwoPi / n; h.Face(mid + Around(a, In(i), z), mid + Around(b, In(i + 1), z), mid + Around(b, 110f, z), mid + Around(a, 110f, z), Vector3.back); }
            }
            for (int k = 0; k < 14; k++) { float a = (k + 0.3f) * Tunnel.TwoPi / 14f; h.Beam(mid + Around(a, 25f + 9f * Hash(k, 265), 3f), mid + Around(a + 0.05f, 100f, 1f), 1.6f); }
            for (int k = 0; k < 5; k++) h.Hoop(mid + Vector3.forward * 1.6f, Vector3.right, Vector3.up, 38f + k * 11f, 0.9f, 40, 4);
            // The rudder, over to one side, and the frame it hung on.
            h.Box(new Vector3(20f, -2f, 22f), new Vector3(3f, 54f, 14f), Quaternion.Euler(0f, 24f, -8f)).Beam(new Vector3(-24f, -24f, 1f), mid + Vector3.back * 0.4f + Vector3.forward * 6f, 2.4f).Beam(new Vector3(24f, -24f, 1f), mid + Vector3.forward * 5.6f, 2.4f);
            Relief(end, h.Done("torn stern"), hull, sun, 0.16f);
            Put(end, "Morning", Distant(t => new Color(0.95f, 0.5f, 0.24f) * 0.8f), k => k.Tube(new[] { mid + Vector3.forward * 40f, mid + Vector3.forward * 41f }, new[] { 56f, 56f }, 36));
            Put(end, "Morning Low", Distant(t => new Color(1f, 0.72f, 0.4f) * 1f), k => k.Tube(new[] { mid + new Vector3(-6f, -12f, 38f), mid + new Vector3(-6f, -12f, 39f) }, new[] { 17f, 17f }, 30));
            Veil air = Before(end);
            air.Glow(mid + Vector3.back * 10f, new Vector3(120f, 110f, 1f), t => new Color(1f, 0.44f, 0.16f) * 0.24f);
            return end;
        }

        // ---------------------------------------------------------------- the fallen slabs

        /// <summary>Two buildings that fell against each other and held: storeys on edge either side, rubble packed over, the way out between.</summary>
        async void FallenSlabs()
        {
            Transform g = Node("Fallen Slabs", Vector3.zero);
            Material[] rock = { Solid(t => t.Rock * 0.5f, 0.08f, Surface.Rock, 12f), Solid(t => t.Rock * 0.66f, 0.09f, Surface.Rock, 9f), Concrete(0.62f, 8f) };
            Material slab = Concrete(0.8f, 8f), iron = Iron(0.4f), rooms = Rooms(t => t.Rock * 0.5f, Warm * 0.7f, 8f), lamp = Shine(t => Lantern * 1.7f);
            // The opening is a tent: wide at the road, its head between the two slabs.
            float In(float a, float u)
            {
                float c = Mathf.Abs(Mathf.Cos(a)), sn = Mathf.Sin(a), r = sn < 0f ? 21f : 21.5f / (sn * 0.72f + c * 1f) ;
                return Mathf.Max(16.4f, Mathf.Min(r, 25f)) + 3f * Hash(Mathf.RoundToInt(a * 10.2f) * 7 + Mathf.RoundToInt(u * 6f), 264);
            }
            float Out(float a) => Builder.Edge(a, 88f, 40f, 25f) + 3f * Mathf.Sin(a * 9f);
            await Slices.Breath;
            Mesh[] m = Bore(In, Out, 0f, 20f, 64, 5f, 3, (a, r, face) => face == 0 ? 2 : Uneven(a, r * 0.06f) > 0.05f ? 1 : 0);
            await Slices.Breath;
            for (int i = 0; i < 3; i++) if (m[i] != null) Part(g, "Rubble", m[i], rock[i], Vector3.zero, Vector3.zero, Vector3.one);
            Part(g, "Rubble Top", Builder.Rim(Out, -5f, 25f, 64), rock[0], Vector3.zero, Vector3.zero, Vector3.one);
            for (int e = -1; e <= 1; e += 2)
            {
                await Slices.Breath;
                Transform b = Joint(g, new Vector3(e * 44f, -26f, -7f));
                b.localRotation = Quaternion.Euler(0f, 0f, e * 35f);
                // On its edge, leaning in: windows on the face, floors showing where it was cut.
                Put(b, "Block", rooms, k => k.Box(new Vector3(e * 7.4f, 33f, 0f), new Vector3(12f, 70f, 9f)));
                Put(b, "Floors", slab, k => { for (int f = 0; f < 15; f++) k.Box(new Vector3(e * 7.4f, f * 5f - 1f, 0f), new Vector3(13f, 0.8f, 10.4f)); for (int c = -1; c <= 1; c++) k.Box(new Vector3(e * 7.4f + c * 5.4f, 33f, -4.9f), new Vector3(1f, 70f, 0.9f)); });
            }
            Put(g, "Bars", iron, s => { for (int k = 0; k < 22; k++) { float a = k * 2.399f, r = In(a, 0f) + 1.4f; s.Tube(new[] { Around(a, r, -2f), Around(a + 0.03f, r + 0.6f, -5f), Around(a + 0.08f, r + 0.2f, -7f - 2f * Hash(k, 266)) }, new[] { 0.16f, 0.12f, 0.05f }, 5); } });
            Put(g, "Slabs", slab, s => { for (int k = 0; k < 16; k++) { float a = k * 2.399f + 1f, r = 25f + 16f * Hash(k, 267); s.Box(Around(a, r, -5f - 2f * Hash(k, 268)), new Vector3(9f, 0.9f, 6f), Quaternion.Euler(60f * Hash(k, 269), 40f * k, 50f * k)); } });
            Put(g, "Lamps", lamp, s => { for (int k = 0; k < 7; k++) { float a = Mathf.Lerp(0.3f, Mathf.PI - 0.3f, k / 6f); s.Lump(Around(a, In(a, 0f) - 0.5f, -3f), new Vector3(0.36f, 0.5f, 0.36f), Quaternion.identity, 0f, 6, 4); } });
            await Slices.Breath;
            Portal(g, 0f);
        }

        // ---------------------------------------------------------------- the Roofs

        /// <summary>A hut of whatever came to hand, 5 wide on y 0, its front toward -x: walls, roof, and what is lit in it.</summary>
        static Mesh[] Hut(int kind)
        {
            Mesh One(int n) => MeshKit.Keep($"sector hut{kind}/{n}", () => Built(kind)[n]);
            return new[] { One(0), One(1), One(2), One(3) };
        }

        static Mesh[] Built(int kind)
        {
            Sculpt wall = new Sculpt(), roof = new Sculpt(), odd = new Sculpt(), lit = new Sculpt();
            float w = 2.4f + 0.5f * (kind % 3), h = 2.8f + 0.7f * (kind % 2), d = 2.6f + 0.6f * (kind % 4);
            // Walls of odd sheets, each its own height and not quite in line.
            for (int k = 0; k < 4; k++)
            {
                wall.Box(new Vector3(-w - 0.05f * (k % 2), h * 0.5f, (k - 1.5f) * d * 0.5f), new Vector3(0.24f, h + 0.3f * Hash(kind, k + 270), d * 0.48f)).Box(new Vector3(w, h * 0.5f, (k - 1.5f) * d * 0.5f), new Vector3(0.24f, h, d * 0.48f));
                for (int e = -1; e <= 1; e += 2) wall.Box(new Vector3((k - 1.5f) * w * 0.5f, h * 0.5f, e * (d + 0.06f * (k % 2))), new Vector3(w * 0.48f, h + 0.4f * Hash(kind, k + 274), 0.24f));
            }
            float lift = 0.8f + 0.5f * (kind % 3);
            Quaternion pitch = Quaternion.Euler(0f, 0f, Mathf.Atan2(lift, w * 2f) * Mathf.Rad2Deg);
            for (int k = 0; k < 5; k++) roof.Box(new Vector3(-0.3f, h + 0.5f + 0.06f * (k % 2), (k - 2f) * (d + 0.6f) * 0.4f), new Vector3(w * 2f + 1.7f, 0.14f, (d + 0.6f) * 0.43f), pitch * Quaternion.Euler(0f, 3f * (k % 2), 0f));
            for (int k = 0; k < 7; k++) roof.Box(new Vector3(-0.3f, h + 0.64f, (k - 3f) * (d + 0.4f) * 0.3f), new Vector3(w * 2f + 1.6f, 0.16f, 0.14f), pitch);
            // An awning on poles, a stovepipe, a tank or a bench, a ladder's foot.
            roof.Sheet(new Vector3(-w - 0.2f, h - 0.3f, -d * 0.8f), new Vector3(-w - 0.2f, h - 0.3f, d * 0.8f), new Vector3(-w - 2.2f, h - 1f, d * 0.9f), new Vector3(-w - 2.2f, h - 1f, -d * 0.7f));
            for (int e = -1; e <= 1; e += 2) odd.Beam(new Vector3(-w - 1.8f, 0f, e * d * 0.75f), new Vector3(-w - 1.8f, h - 1f, e * d * 0.75f), 0.12f);
            odd.Rod(new Vector3(w * 0.5f, h, -d * 0.5f), new Vector3(w * 0.5f, h + 2.8f, -d * 0.5f), 0.22f, 7).Rod(new Vector3(w * 0.5f, h + 2.8f, -d * 0.5f), new Vector3(w * 0.5f, h + 3.1f, -d * 0.5f), 0.4f, 7);
            if (kind % 2 == 0) { odd.Rod(new Vector3(w * 0.1f, h + 1.2f, d * 0.4f), new Vector3(w * 0.1f, h + 3f, d * 0.4f), 1f, 10); for (int e = 0; e < 4; e++) odd.Beam(new Vector3(w * 0.1f + (e % 2 - 0.5f) * 1.5f, h, d * 0.4f + (e / 2 - 0.5f) * 1.5f), new Vector3(w * 0.1f + (e % 2 - 0.5f) * 1.3f, h + 1.3f, d * 0.4f + (e / 2 - 0.5f) * 1.3f), 0.12f); }
            else odd.Beam(new Vector3(0f, h, d * 0.6f), new Vector3(0f, h + 4.4f, d * 0.6f), 0.12f).Beam(new Vector3(0f, h + 3.8f, d * 0.6f - 1.2f), new Vector3(0f, h + 3.8f, d * 0.6f + 1.2f), 0.09f).Beam(new Vector3(0f, h + 3f, d * 0.6f - 0.8f), new Vector3(0f, h + 3f, d * 0.6f + 0.8f), 0.09f);
            odd.Box(new Vector3(-w - 1f, 0.3f, -d * 0.3f), new Vector3(0.7f, 0.6f, 1.2f)).Box(new Vector3(-w - 1.2f, 0.45f, d * 0.55f), new Vector3(0.9f, 0.9f, 0.8f));
            // Its doorway and a window; the end toward you has one too.
            lit.Box(new Vector3(-w - 0.2f, h * 0.4f, d * 0.24f), new Vector3(0.1f, h * 0.72f, 0.95f)).Box(new Vector3(-w * 0.3f, h * 0.55f, -d - 0.2f), new Vector3(1.1f, 0.9f, 0.1f));
            lit.Lump(new Vector3(-w - 1.9f, h - 1.4f, d * 0.7f), new Vector3(0.2f, 0.28f, 0.2f), Quaternion.identity, 0f, 5, 3);
            return new[] { wall.Done("hut"), roof.Done("hut roof"), odd.Done("hut things"), lit.Done("hut lights") };
        }

        async void Roofs()
        {
            Material rubble = Solid(t => t.Rock * 0.62f, 0.09f, Surface.Rock, 11f), iron = Iron(0.5f), lit = Shine(t => new Color(1f, 0.72f, 0.38f) * 1.3f), timber = Felt(t => new Color(0.34f, 0.25f, 0.17f), 0.09f, 3f), stone = Concrete(0.85f, 8f);
            Material[] wall = { Solid(t => new Color(0.4f, 0.29f, 0.21f), 0.1f, Surface.Plate, 3f), Solid(t => new Color(0.33f, 0.36f, 0.36f), 0.1f, Surface.Plate, 3f), Worn(t => new Color(0.46f, 0.38f, 0.28f), 0.1f, 4f) };
            Material[] roof = { Solid(t => new Color(0.36f, 0.16f, 0.1f), 0.1f, Surface.Plate, 3f), Solid(t => new Color(0.26f, 0.32f, 0.34f), 0.1f, Surface.Plate, 3f), Felt(t => new Color(0.42f, 0.34f, 0.24f), 0.1f, 3f) };
            Material[] cloth = { Felt(t => new Color(0.46f, 0.15f, 0.12f), 0.14f, 3f), Felt(t => new Color(0.2f, 0.32f, 0.36f), 0.14f, 3f), Felt(t => new Color(0.55f, 0.45f, 0.3f), 0.14f, 3f) };
            Banks(rubble, 20f, 14f, 96f);
            Way(stone, rubble);
            // Terraces of huts up both slopes, on decks propped level out of the rubble.
            for (int i = 0; i < 28; i++)
            {
                await Slices.Breath;
                float s = i % 2 * 2f - 1f;
                Transform n = Node("Huts", Vector3.zero);
                for (int row = 0; row < 4; row++)
                {
                    if (row > 0 && Hash(i, 280 + row) < 0.12f) continue;
                    float x = 25.5f + row * 9f + 2f * Hash(i, 284 + row), y = -18f + row * 6.6f + 1.8f * Hash(i, 288 + row), z = 3f * (Hash(i, 292 + row) - 0.5f);
                    int kind = (i * 5 + row * 3) % 6;
                    Transform h = Joint(n, new Vector3(s * x, y, z));
                    h.localRotation = Quaternion.Euler(0f, (s > 0f ? 0f : 180f) + 16f * (Hash(i, 296 + row) - 0.5f), 0f);
                    Mesh[] m = Hut(kind);
                    float size = 1.05f + 0.35f * Hash(i, 299 + row);
                    Part(h, "Walls", m[0], wall[(i + row) % 3], Vector3.zero, Vector3.zero, Vector3.one * size); Part(h, "Roof", m[1], roof[(i * 2 + row) % 3], Vector3.zero, Vector3.zero, Vector3.one * size);
                    Part(h, "Things", m[2], iron, Vector3.zero, Vector3.zero, Vector3.one * size); Part(h, "Lights", m[3], lit, Vector3.zero, Vector3.zero, Vector3.one * size);
                    Put(h, "Deck", timber, k => { k.Box(new Vector3(-0.8f, -0.33f, 0f), new Vector3(9.6f, 0.3f, 9.3f)); for (int e = 0; e < 4; e++) k.Beam(new Vector3(-4.6f + e / 2 * 7f, -0.3f, (e % 2 - 0.5f) * 7f), new Vector3(-4.2f + e / 2 * 7f, -6f, (e % 2 - 0.5f) * 6.6f), 0.3f); k.Beam(new Vector3(-5.47f, 1.09f, -4.3f), new Vector3(-5.47f, 1.09f, 4.3f), 0.12f); }).localScale = Vector3.one * size;
                }
                Weld(n);
                Aim(Stream(n, new Vector3(0f, 0f, Back + (i / 2 + 0.5f) * Span / 14f)));
            }
            // Water towers and masts over the roofs; stairs down to the way.
            for (int i = 0; i < 8; i++)
            {
                await Slices.Breath;
                float s = i % 2 * 2f - 1f, x = s * (31f + 9f * Hash(i, 303)), top = 13f + 6f * Hash(i, 304);
                Transform n = Node("Water Tower", Vector3.zero);
                Put(n, "Legs", timber, k => { for (int e = 0; e < 4; e++) { float ex = (e % 2 - 0.5f) * 2f, ez = (e / 2 - 0.5f) * 2f; k.Beam(new Vector3(x + ex * 3f, -18f, ez * 3f), new Vector3(x + ex * 1.9f, top, ez * 1.9f), 0.44f); } for (int y = 0; y < 4; y++) { float u = y / 4f, r = Mathf.Lerp(2.9f, 2f, u), h0 = Mathf.Lerp(-16f, top, u); k.Beam(new Vector3(x - r, h0, -r), new Vector3(x + r, h0 + 6f, -r), 0.2f).Beam(new Vector3(x + r, h0, r), new Vector3(x + r, h0 + 6f, -r), 0.2f); } k.Box(new Vector3(x, top, 0f), new Vector3(7f, 0.4f, 7f)); });
                Put(n, "Tank", roof[i % 2], k => { k.Tube(new[] { new Vector3(x, top + 0.2f, 0f), new Vector3(x, top + 6f, 0f), new Vector3(x, top + 6.1f, 0f), new Vector3(x, top + 8f, 0f) }, new[] { 3f, 3f, 3.4f, 0.2f }, 14); for (int h = 0; h < 3; h++) k.Hoop(new Vector3(x, top + 1.2f + h * 2f, 0f), Vector3.right, Vector3.forward, 3.05f, 0.12f, 16, 4); });
                Aim(Stream(n, new Vector3(0f, 0f, Back + (i + 0.3f) * Span / 8f)));
            }
            await Slices.Breath;
            for (int i = 0; i < 9; i++) Strung(i + 70, 20f + 4f * Hash(i, 305), 34f, iron, lit, Back + (i + 0.5f) * Span / 9f);
            // Washing out between the masts, well up and to the sides.
            for (int i = 0; i < 12; i++)
            {
                await Slices.Breath;
                float s = i % 2 * 2f - 1f, y = 3f + 9f * Hash(i, 306), x0 = s * 24f, x1 = s * 44f;
                Transform n = Node("Washing", Vector3.zero);
                Vector3 a = new Vector3(x0, y, -2f), b = new Vector3(x1, y + 6f, 3f);
                Vector3 At(float u) => Vector3.Lerp(a, b, u) + Vector3.down * (5f * u * (1f - u));
                Put(n, "Lines", iron, k => { Cable(k, a, b, 1.25f, 0.07f); k.Beam(new Vector3(x0, -20f, -2.2f), a + new Vector3(0f, 0.5f, -0.2f), 0.26f).Beam(new Vector3(x1, -8f, 3f), b + Vector3.up * 0.5f, 0.26f); });
                for (int c = 0; c < 3; c++)
                    Put(n, "Cloths", cloth[c], k => { for (int j = 0; j < 3; j++) { float u = (c + j * 3f + 0.8f) / 10f, l = 1.4f + 1.8f * Hash(i * 9 + j, 307 + c), blow = 0.6f * Mathf.Sin(i + j * 2f); Vector3 p = At(u), q = At(u + 0.075f); k.Sheet(p, q, q + new Vector3(0f, -l * 0.5f, blow * 0.6f), p + new Vector3(0f, -l * 0.5f, blow * 0.6f)).Sheet(p + new Vector3(0f, -l * 0.5f, blow * 0.6f), q + new Vector3(0f, -l * 0.5f, blow * 0.6f), q + new Vector3(0f, -l, blow * 1.6f), p + new Vector3(0f, -l, blow * 1.6f)); } });
                Aim(Stream(n, new Vector3(0f, 0f, Back + (i + 0.5f) * Span / 12f)));
            }
        }

        /// <summary>Her three funnels, still raked back as she steamed, with the town grown up round their feet and lines of lamps to their heads.</summary>
        Transform Funnels()
        {
            Transform end = Node("The Funnels", Vector3.zero);
            Material[] tone = Far(t => new Color(0.62f, 0.33f, 0.21f)), town = Far(t => new Color(0.5f, 0.33f, 0.24f));
            var sun = new Vector3(0.8f, 0.35f, -0.35f);
            for (int f = 0; f < 3; f++)
            {
                Transform t = Joint(end, new Vector3(-38f + f * 33f, -14f + f * 2f, 8f + f * 4f));
                t.localRotation = Quaternion.Euler(0f, 0f, 13f + (f == 2 ? 9f : 0f));
                float h = 60f - f * 7f, r = 9.4f - f * 0.6f;
                var s = new Sculpt();
                s.Tube(new[] { new Vector3(0f, -20f, 0f), new Vector3(0f, h * 0.8f, 0f), new Vector3(0f, h * 0.8f + 0.2f, 0f), new Vector3(0f, h * 0.92f, 0f), new Vector3(0f, h * 0.92f + 0.2f, 0f), new Vector3(0f, h, 0f) }, new[] { r, r, r * 1.06f, r * 1.06f, r, r }, 24, 1.25f);
                for (int k = 0; k < 6; k++) s.Hoop(new Vector3(0f, 2f + k * 8f, 0f), Vector3.right, Vector3.forward * 1.25f, r * 1.02f, 0.36f, 24, 4);
                for (int e = -1; e <= 1; e += 2) s.Rod(new Vector3(e * r * 0.5f, -10f, -r * 1.3f), new Vector3(e * r * 0.5f, h + 4f, -r * 1.3f), 0.8f, 8);
                // A crow's nest somebody lives in, and stays.
                s.Box(new Vector3(0f, h * 0.5f, -r * 1.5f), new Vector3(9f, 0.7f, 5f)).Box(new Vector3(0f, h * 0.5f + 2.6f, -r * 1.5f), new Vector3(6f, 4.4f, 3.6f)).Box(new Vector3(0f, h * 0.5f + 5.2f, -r * 1.55f), new Vector3(8f, 0.5f, 5f), Quaternion.Euler(0f, 0f, 7f));
                Relief(t, s.Done("funnel"), tone, Quaternion.Inverse(t.localRotation) * sun);
                Put(t, "Nest Lamp", Distant(q => Lantern * 1.5f), k => k.Box(new Vector3(-1f, h * 0.5f + 2.6f, -r * 1.5f - 2f), new Vector3(1.6f, 1.6f, 0.3f)));
            }
            var c = new Sculpt();
            for (int i = 0; i < 90; i++)
            {
                // The hill: huts one on another, heaped highest between the funnels.
                float u = Hash(i, 310) * 2f - 1f, x = u * 88f, crest = -6f + 14f * Mathf.Exp(-u * u * 3f), y = Mathf.Lerp(-34f, crest, Hash(i, 311)), w = 3f + 3f * Hash(i, 312), hi = 2.6f + 2f * Hash(i, 313);
                float z = Mathf.Lerp(-10f, 4f, Mathf.InverseLerp(-34f, 8f, y));
                c.Box(new Vector3(x, y, z), new Vector3(w, hi, 4f), Quaternion.Euler(0f, 24f * (Hash(i, 314) - 0.5f), 0f)).Box(new Vector3(x, y + hi * 0.5f + 0.3f, z - 0.4f), new Vector3(w + 1.2f, 0.5f, 5f), Quaternion.Euler(0f, 0f, 16f * (Hash(i, 315) - 0.5f)));
                if (i % 7 == 0) c.Beam(new Vector3(x, y, z), new Vector3(x, y + 9f, z), 0.4f);
            }
            for (int i = 0; i < 12; i++) c.Lump(new Vector3((i - 5.5f) * 15f, -28f, 8f), new Vector3(13f, 13f + 13f * Mathf.Exp(-(i - 5.5f) * (i - 5.5f) * 0.1f), 7f), Quaternion.identity, 0.16f, 10, 7);
            for (int k = 0; k < 4; k++) Cable(c, new Vector3(-50f + k * 33f - 12f, 40f - k * 4f, -2f), new Vector3(-50f + k * 33f + 18f, -14f, -9f), 5f, 0.3f, 8);
            Relief(end, c.Done("funnel town"), town, sun, 0.04f);
            Put(end, "Town Lamps", Distant(t => Lantern * 1.4f), k =>
            {
                for (int i = 0; i < 60; i++) { float u = Hash(i, 316) * 2f - 1f, y = Mathf.Lerp(-32f, -6f + 12f * Mathf.Exp(-u * u * 3f), Hash(i, 317)); k.Box(new Vector3(u * 80f, y, Mathf.Lerp(-10f, 4f, Mathf.InverseLerp(-34f, 8f, y)) - 2.52f - 0.16f * (i % 3)), new Vector3(0.8f, 0.8f, 0.2f)); }
                for (int l = 0; l < 4; l++) for (int j = 1; j < 9; j++) { float u = j / 9f; k.Lump(Vector3.Lerp(new Vector3(-62f + l * 33f, 40f - l * 4f, -2f), new Vector3(-32f + l * 33f, -14f, -9f), u) + Vector3.down * (20f * u * (1f - u) + 0.7f), Vector3.one * 0.5f, Quaternion.identity, 0f, 5, 3); }
            });
            Veil air = Before(end);
            air.Glow(new Vector3(36f, 8f, 34f), new Vector3(200f, 160f, 1f), t => new Color(1f, 0.6f, 0.3f) * 0.42f);
            for (int i = 0; i < 6; i++) air.Cloud(Look.CloudCard(i), false, new Vector3(-62f + i * 25f, -27f + 3f * (i % 2), -16f - i * 1.5f), new Vector3(44f, 17f, 1f), t => { Color q = t.Fog * 1.1f; q.a = 0.5f; return q; });
            return end;
        }
    }
}
