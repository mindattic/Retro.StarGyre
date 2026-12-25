using System;
using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// What the stages of Lastlight are built from (RSG-T273): towers of five kinds with their roofs and pipes, lettered signs,
    /// roads, crowds with lamps, ships. Each stage makes its own part of the city out of them, in its own light.
    /// The city's flat ground (Surrounds, 24.6 down) goes on under every district, so nothing here lies near that height.
    /// </summary>
    public abstract class CityPlace : StagePlace
    {
        protected const float Street = -19f;
        protected static readonly Color Warm = new Color(1.5f, 0.95f, 0.45f), Cold = new Color(0.55f, 1.05f, 1.45f), Rose = new Color(1.4f, 0.55f, 0.85f);

        /// <summary>A wall full of windows, some of them lit.</summary>
        protected Material Rooms(Func<Theme, Color> wall, Color light, float tile, float emission = 0.06f)
        {
            Material m = Solid(wall, emission, Surface.Windows, tile);
            if (m.HasProperty("_LightColor")) m.SetColor("_LightColor", light);
            return m;
        }
        protected Material Iron(float how, float tile = 5f) => Solid(t => Color.Lerp(t.Rock, new Color(0.3f, 0.32f, 0.37f), 0.5f) * how, 0.08f, Surface.Plate, tile);
        protected Material Concrete(float how, float tile = 14f) => Worn(t => Color.Lerp(t.Rock, new Color(0.42f, 0.4f, 0.4f), 0.4f) * how, 0.09f, tile);

        /// <summary>Weathered stone or concrete: stains, pits and fine cracks, no ripples.</summary>
        protected Material Worn(Func<Theme, Color> mix, float emission, float tile)
        {
            Material m = Solid(mix, emission, Surface.Rock, tile);
            Texture2D[] two = Grain.Of(Grain.Kind.Stone);
            m.SetTexture("_Pattern", two[0]);
            m.SetTexture("_Bumps", two[1]);
            m.SetFloat("_Gloss", 0.05f);
            m.SetFloat("_Relief", 0.7f);
            m.SetFloat("_Calm", 1.5f);
            return m;
        }

        static Texture mottle;

        /// <summary>Cloth, timber, weed, hulls of fabric: mottled and dull, the hide's cells only a faint relief.</summary>
        protected Material Felt(Func<Theme, Color> mix, float emission, float tile)
        {
            if (mottle == null) mottle = Skins.Of(Surface.Rock, Color.gray, 1f).GetTexture("_Pattern");
            Material m = Solid(mix, emission, Surface.Hide, tile);
            m.SetTexture("_Pattern", mottle);
            m.SetFloat("_Relief", 0.3f);
            m.SetFloat("_Gloss", 0.04f);
            m.SetFloat("_Calm", 3f);
            return m;
        }

        /// <summary>Tones for a landmark, from the haze up to its lit side.</summary>
        protected Material[] Far(Func<Theme, Color> lit) => new[]
        {
            Distant(t => Color.Lerp(t.Background, t.Fog, 0.45f)), Distant(t => Color.Lerp(t.Fog, lit(t), 0.14f)), Distant(t => Color.Lerp(t.Fog, lit(t), 0.32f)),
            Distant(t => Color.Lerp(t.Fog, lit(t), 0.56f)), Distant(t => Color.Lerp(t.Fog, lit(t), 0.86f))
        };

        // ---------------------------------------------------------------- towers

        /// <summary>
        /// A building standing on y 0, w across and d deep: 0 stepped back as it climbs, 1 two slabs with the core between them,
        /// 2 eight-sided with decks round it, 3 modules racked one over another, 4 a blade with a slanted head.
        /// Its meshes are the walls, the stone, the iron and the lamps.
        /// </summary>
        protected static Mesh[] Tower(int kind, int seed, float w, float h, float d) => new[]
        {
            MeshKit.Keep($"tower{kind}/{seed}/{w}/{h}/{d}/0", () => Raised(kind, seed, w, h, d)[0]), MeshKit.Keep($"tower{kind}/{seed}/{w}/{h}/{d}/1", () => Raised(kind, seed, w, h, d)[1]),
            MeshKit.Keep($"tower{kind}/{seed}/{w}/{h}/{d}/2", () => Raised(kind, seed, w, h, d)[2]), MeshKit.Keep($"tower{kind}/{seed}/{w}/{h}/{d}/3", () => Raised(kind, seed, w, h, d)[3])
        };

        static Mesh[] Raised(int kind, int seed, float w, float h, float d)
        {
            Sculpt wall = new Sculpt(), stone = new Sculpt(), iron = new Sculpt(), lamp = new Sculpt();
            float x = w * 0.5f, z = d * 0.5f, head = h, roofX = x, roofZ = z;
            Quaternion q = Quaternion.identity;
            if (kind == 0)
            {
                float a = h * (0.46f + 0.12f * Hash(seed, 1)), b = h * (0.74f + 0.08f * Hash(seed, 2));
                wall.Pier(Vector3.zero, new[] { new Vector3(0f, x, z), new Vector3(a, x, z), new Vector3(a, x * 0.76f, z * 0.8f), new Vector3(b, x * 0.76f, z * 0.8f), new Vector3(b, x * 0.5f, z * 0.56f), new Vector3(h, x * 0.5f, z * 0.56f) }, 1.1f, q);
                Belt(stone, a, x, z); Belt(stone, b, x * 0.76f, z * 0.8f); Belt(stone, h, x * 0.5f, z * 0.56f); Belt(stone, 6.5f, x, z);
                // Buttresses run up past each step.
                for (int k = 0; k < 4; k++)
                {
                    float e = k % 2 * 2f - 1f, f = k / 2 * 2f - 1f;
                    stone.Box(new Vector3(e * x * 0.42f, a * 0.5f + 1.6f, f * (z + 0.22f)), new Vector3(1f, a + 3.2f, 0.8f)).Box(new Vector3(e * (x + 0.22f), a * 0.5f + 1.6f, f * z * 0.42f), new Vector3(0.8f, a + 3.2f, 1f));
                    stone.Box(new Vector3(e * x * 0.3f, (a + b) * 0.5f + 1f, f * (z * 0.8f + 0.2f)), new Vector3(0.8f, b - a + 2f, 0.7f));
                }
                roofX = x * 0.5f; roofZ = z * 0.56f;
            }
            else if (kind == 1)
            {
                float low = h * (0.8f + 0.1f * Hash(seed, 1));
                wall.Pier(new Vector3(-x * 0.56f, 0f, 0f), new[] { new Vector3(0f, x * 0.44f, z), new Vector3(h, x * 0.44f, z) }, 0.5f, q).Pier(new Vector3(x * 0.6f, 0f, 0f), new[] { new Vector3(0f, x * 0.4f, z * 0.86f), new Vector3(low, x * 0.4f, z * 0.86f) }, 0.5f, q);
                stone.Box(new Vector3(0f, low * 0.5f + 2f, 0f), new Vector3(x * 0.6f, low + 4f, z * 0.9f));
                // Bands of lifts and landings in the slot between the two; fins down the faces.
                for (int k = 0; k < 5; k++) iron.Box(new Vector3(0f, low * (k + 0.74f) / 5f, 0f), new Vector3(x * 0.9f, 1.1f, z * 2f + 2.2f));
                for (int k = 0; k < 4; k++) for (int f = -1; f <= 1; f += 2) stone.Box(new Vector3(-x * (0.94f - 0.25f * k), h * 0.5f + 1f, f * (z + 0.3f)), new Vector3(0.36f, h - 6f, 0.9f));
                for (int k = 0; k < 3; k++) stone.Box(new Vector3(-x - 0.3f, h * 0.5f + 1f, z * (k - 1f) * 0.62f), new Vector3(0.9f, h - 6f, 0.36f));
                Belt(stone, h, x * 0.44f, z, -x * 0.56f); Belt(stone, low, x * 0.4f, z * 0.86f, x * 0.6f);
                lamp.Box(new Vector3(0f, low * 0.5f, -z * 0.9f - 0.2f), new Vector3(0.5f, low * 0.9f, 0.16f));
                roofX = x * 0.4f; roofZ = z;
            }
            else if (kind == 2)
            {
                float r = Mathf.Min(x, z);
                wall.Pier(Vector3.zero, new[] { new Vector3(0f, r * 0.92f, r * 0.92f), new Vector3(h, r * 0.92f, r * 0.92f) }, r * 0.54f, q);
                int decks = Mathf.Max(3, Mathf.RoundToInt(h / 9f));
                for (int k = 1; k <= decks; k++)
                {
                    float y = k * h / decks, o = k == decks ? r * 1.24f : r * (k % 3 == 0 ? 1.12f : 1.02f);
                    stone.Pier(new Vector3(0f, y - 0.9f, 0f), new[] { new Vector3(-0.8f, r * 0.9f, r * 0.9f), new Vector3(0f, o, o), new Vector3(0.7f, o, o) }, o * 0.56f, q);
                    if (k % 3 == 0 || k == decks) for (int j = 0; j < 8; j++) { float a = (j + 0.5f) * Tunnel.TwoPi / 8f; lamp.Box(new Vector3(Mathf.Cos(a) * o, y - 1.1f, Mathf.Sin(a) * o), new Vector3(0.3f, 0.3f, 0.3f)); }
                }
                iron.Tube(new[] { new Vector3(0f, h, 0f), new Vector3(0f, h + 3f, 0f), new Vector3(0f, h + 4f, 0f), new Vector3(0f, h + 7f, 0f) }, new[] { r * 0.6f, r * 0.55f, r * 0.8f, r * 0.2f }, 12);
                head = h + 5f; roofX = roofZ = r * 0.3f;
            }
            else if (kind == 3)
            {
                int floors = Mathf.Max(3, Mathf.RoundToInt(h / 8.5f));
                float each = h / floors;
                stone.Box(new Vector3(0f, h * 0.5f, 0f), new Vector3(x * 0.9f, h, z * 0.9f));
                for (int k = 0; k < floors; k++)
                {
                    float ox = (Hash(seed + k, 3) - 0.5f) * x * 0.5f, oz = (Hash(seed + k, 4) - 0.5f) * z * 0.4f, wide = x * (0.74f + 0.2f * Hash(seed + k, 5));
                    wall.Pier(new Vector3(ox, k * each + 0.7f, oz), new[] { new Vector3(0f, wide, z * 0.78f), new Vector3(each - 1.8f, wide, z * 0.78f) }, 0.6f, q);
                    stone.Box(new Vector3(ox, (k + 1) * each - 0.7f, oz), new Vector3(wide * 2f + 0.7f, 0.5f, z * 1.56f + 0.7f)).Box(new Vector3(ox, k * each + 0.45f, oz), new Vector3(wide * 1.9f, 0.5f, z * 1.5f));
                    // A rail round each roof, and struts under what hangs out.
                    iron.Beam(new Vector3(ox - wide, (k + 1) * each - 0.06f, oz - z * 0.8f - 0.14f), new Vector3(ox + wide, (k + 1) * each - 0.06f, oz - z * 0.8f - 0.14f), 0.14f);
                    for (int f = -1; f <= 1; f += 2) if (k > 0) iron.Beam(new Vector3(f * x * 0.42f, k * each - 3f, -z * 0.45f), new Vector3(ox + f * wide * 0.94f, k * each + 0.2f, oz - z * 0.7f), 0.4f);
                    if (k % 2 == seed % 2) lamp.Box(new Vector3(ox, k * each + 1f, oz - z * 0.78f - 0.35f), new Vector3(wide * 1.5f, 0.22f, 0.2f));
                }
            }
            else
            {
                // The head is cut off on a slope, away from the lane's end.
                float low = h * 0.72f;
                Vector3 P(int k, bool top) { float e = k == 1 || k == 2 ? 1f : -1f, f = k >= 2 ? 1f : -1f; return new Vector3(e * x * (top ? 0.8f : 1f), top ? (f < 0f ? low : h) : 0f, f * z * (top ? 0.86f : 1f)); }
                for (int k = 0; k < 4; k++) { Vector3 m = P(k, false) + P((k + 1) % 4, false); wall.Face(P(k, false), P((k + 1) % 4, false), P((k + 1) % 4, true), P(k, true), new Vector3(m.x, 0f, m.z)); }
                stone.Face(P(0, true), P(1, true), P(2, true), P(3, true), new Vector3(0f, 1f, -0.5f));
                for (int k = 0; k < 4; k++) { stone.Beam(P(k, false), P(k, true) + Vector3.up * 0.6f, 0.9f).Beam(P(k, true), P((k + 1) % 4, true), 0.8f); }
                for (int k = 1; k < 4; k++) stone.Beam(Vector3.Lerp(P(0, false), P(1, false), k / 4f) + Vector3.back * 0.1f, Vector3.Lerp(P(0, true), P(1, true), k / 4f) + Vector3.back * 0.1f, 0.5f);
                lamp.Beam(Vector3.Lerp(P(0, true), P(1, true), 0.1f) + new Vector3(0f, 0.8f, -0.3f), Vector3.Lerp(P(0, true), P(1, true), 0.9f) + new Vector3(0f, 0.8f, -0.3f), 0.24f);
                head = h - 2f; roofX = x * 0.3f; roofZ = z * 0.2f;
            }
            // What stands on a roof: tanks, ducts, a mast with its lamp.
            iron.Rod(new Vector3(roofX * 0.4f, head, roofZ * 0.2f), new Vector3(roofX * 0.4f, head + 2.6f, roofZ * 0.2f), Mathf.Min(1.5f, roofX * 0.4f), 9).Box(new Vector3(-roofX * 0.36f, head + 0.8f, -roofZ * 0.3f), new Vector3(roofX * 0.7f, 1.7f, roofZ * 0.7f));
            float tall = 5f + 9f * Hash(seed, 6);
            iron.Beam(new Vector3(-roofX * 0.2f, head, roofZ * 0.4f), new Vector3(-roofX * 0.2f, head + tall, roofZ * 0.4f), 0.28f).Beam(new Vector3(-roofX * 0.2f - 1.2f, head + tall * 0.7f, roofZ * 0.4f), new Vector3(1.2f - roofX * 0.2f, head + tall * 0.7f, roofZ * 0.4f), 0.16f);
            lamp.Lump(new Vector3(-roofX * 0.2f, head + tall + 0.3f, roofZ * 0.4f), Vector3.one * 0.36f, q, 0f, 6, 4);
            // Pipes and cold boxes low on the walls.
            if (kind < 2) for (int k = 0; k < 5; k++)
            {
                float f = k % 2 * 2f - 1f, at = Mathf.Lerp(-0.8f, 0.8f, Hash(seed + k, 7)) * z * 0.6f, up = h * (0.1f + 0.3f * Hash(seed + k, 8));
                iron.Rod(new Vector3(f * (x + 0.58f), 0f, at), new Vector3(f * (x + 0.58f), up + 4f, at), 0.22f, 6).Box(new Vector3(f * (x + 0.63f), up, at + 1.7f), new Vector3(1f, 1.2f, 1.5f));
            }
            return new[] { wall.Done("tower"), stone.Done("tower stone"), iron.Done("tower iron"), lamp.Done("tower lamps") };
        }

        /// <summary>A course of stone standing out round a wall at height y.</summary>
        static void Belt(Sculpt s, float y, float x, float z, float at = 0f) =>
            s.Pier(new Vector3(at, y, 0f), new[] { new Vector3(-0.8f, x + 0.1f, z + 0.1f), new Vector3(-0.3f, x + 0.55f, z + 0.55f), new Vector3(0.5f, x + 0.55f, z + 0.55f) }, 1.1f, Quaternion.identity);

        protected static Transform Raise(Transform on, Mesh[] tower, Material wall, Material stone, Material iron, Material lamp, Vector3 at, float turn = 0f, float lean = 0f, float tip = 0f)
        {
            Transform t = Joint(on, at);
            t.localRotation = Quaternion.Euler(tip, 0f, lean) * Quaternion.Euler(0f, turn, 0f);
            Part(t, "Walls", tower[0], wall, Vector3.zero, Vector3.zero, Vector3.one);
            Part(t, "Stone", tower[1], stone, Vector3.zero, Vector3.zero, Vector3.one);
            Part(t, "Iron", tower[2], iron, Vector3.zero, Vector3.zero, Vector3.one);
            Part(t, "Lamps", tower[3], lamp, Vector3.zero, Vector3.zero, Vector3.one);
            return t;
        }

        // ---------------------------------------------------------------- street things

        /// <summary>A sign that stands out from a wall over the street, its letters one under another. y is its head.</summary>
        protected static void Sign(Transform on, string word, Vector3 head, float pitch, Material box, Material lit)
        {
            float high = word.Length * 8f * pitch, wide = 5f * pitch;
            Put(on, "Sign Box", box, s =>
            {
                s.Box(head + new Vector3(0f, -high * 0.5f, 0.45f), new Vector3(wide + pitch * 2f, high + pitch, 0.5f));
                for (int e = -1; e <= 1; e += 2) s.Beam(head + new Vector3(e * (wide * 0.5f + pitch * 1.2f), 0.5f, 0.45f), head + new Vector3(e * (wide * 0.5f + pitch * 1.2f), -high - 0.5f, 0.45f), 0.26f);
            });
            Part(on, "Sign", Lastlight.Words(word, pitch, true), lit, head + new Vector3(-2f * pitch, -4f * pitch, 0.06f), Vector3.zero, Vector3.one);
        }

        /// <summary>The same, written along: at is its middle.</summary>
        protected static void Board(Transform on, string word, Vector3 at, float pitch, Material box, Material lit)
        {
            float wide = (word.Length * 6f - 1f) * pitch;
            Put(on, "Sign Box", box, s => s.Box(at + new Vector3(0f, 0f, 0.5f), new Vector3(wide + pitch * 3f, pitch * 9.4f, 0.5f)).Box(at + new Vector3(0f, pitch * 5.2f, 0.4f), new Vector3(wide + pitch * 4f, pitch * 0.8f, 0.9f)).Box(at + new Vector3(0f, -pitch * 5.2f, 0.4f), new Vector3(wide + pitch * 4f, pitch * 0.8f, 0.9f)));
            Part(on, "Sign", Lastlight.Words(word, pitch), lit, at + new Vector3(-(word.Length * 6f - 2f) * 0.5f * pitch, 0f, 0.1f), Vector3.zero, Vector3.one);
        }

        /// <summary>A flying car, 5 long, nose toward +z: its body, its glass and its lamps, white before and red behind.</summary>
        protected static Mesh[] Car(int kind) => new[]
        {
            MeshKit.Keep("city car" + kind, () => new Sculpt().With(s =>
            {
                float van = kind == 1 ? 1f : 0f;
                Rows(s, new[] { new Vector4(-2.5f, 0.85f, -0.2f, 0.5f + van), new Vector4(-1.9f, 1.1f, -0.45f, 0.62f + van), new Vector4(1f, 1.05f, -0.45f, 0.45f + van * 0.8f), new Vector4(2.7f, 0.6f, -0.2f, 0.12f) });
                for (int e = -1; e <= 1; e += 2) s.Box(new Vector3(e * 1.2f, -0.35f, -1.5f), new Vector3(0.5f, 0.4f, 1.5f)).Box(new Vector3(e * 1.15f, -0.35f, 1.3f), new Vector3(0.4f, 0.35f, 1f));
            }).Done("car")),
            MeshKit.Keep("city car glass" + kind, () => new Sculpt().With(s => Rows(s, kind == 1 ? new[] { new Vector4(1.1f, 0.9f, 0.5f, 1.2f), new Vector4(2f, 0.7f, 0.3f, 0.5f) } : new[] { new Vector4(-1.5f, 0.75f, 0.5f, 0.75f), new Vector4(-0.7f, 0.78f, 0.5f, 1.05f), new Vector4(0.3f, 0.76f, 0.4f, 1f), new Vector4(1.5f, 0.6f, 0.3f, 0.42f) })).Done("car glass")),
            MeshKit.Keep("city car head", () => new Sculpt().Box(new Vector3(-0.42f, -0.02f, 2.72f), new Vector3(0.32f, 0.14f, 0.1f)).Box(new Vector3(0.42f, -0.02f, 2.72f), new Vector3(0.32f, 0.14f, 0.1f)).Done("car head")),
            MeshKit.Keep("city car tail", () => new Sculpt().Box(new Vector3(0f, 0.2f, -2.56f), new Vector3(1.5f, 0.14f, 0.1f)).Done("car tail"))
        };

        /// <summary>A hull by stations of (along, half width, foot, head), six-sided and closed.</summary>
        protected static Sculpt Rows(Sculpt h, Vector4[] at)
        {
            Vector3 P(int i, int k) { Vector4 s = at[i]; float mid = Mathf.Lerp(s.z, s.w, 0.42f); return (k % 6) switch { 0 => new Vector3(s.y * 0.62f, s.z, s.x), 1 => new Vector3(s.y, mid, s.x), 2 => new Vector3(s.y * 0.82f, s.w, s.x), 3 => new Vector3(-s.y * 0.82f, s.w, s.x), 4 => new Vector3(-s.y, mid, s.x), _ => new Vector3(-s.y * 0.62f, s.z, s.x) }; }
            for (int i = 0; i + 1 < at.Length; i++)
            {
                var mid = new Vector3(0f, (at[i].z + at[i].w + at[i + 1].z + at[i + 1].w) * 0.25f, 0f);
                for (int k = 0; k < 6; k++) { Vector3 o = (P(i, k) + P(i + 1, k + 1)) * 0.5f - mid; o.z = 0f; h.Face(P(i, k), P(i, k + 1), P(i + 1, k + 1), P(i + 1, k), o); }
            }
            for (int e = 0; e < at.Length; e += at.Length - 1) h.Face(P(e, 0), P(e, 1), P(e, 4), P(e, 5), e == 0 ? Vector3.back : Vector3.forward).Face(P(e, 1), P(e, 2), P(e, 3), P(e, 4), e == 0 ? Vector3.back : Vector3.forward);
            return h;
        }

        protected Item Drive(int kind, Material body, Material glass, Material head, Material tail, Vector3 at, bool toward, float mul, float size = 1f)
        {
            Transform t = Node("Car", Vector3.zero), c = Joint(t, Vector3.zero);
            c.localRotation = Quaternion.Euler(0f, toward ? 180f : 0f, 0f);
            c.localScale = Vector3.one * size;
            Mesh[] m = Car(kind);
            Part(c, "Body", m[0], body, Vector3.zero, Vector3.zero, Vector3.one); Part(c, "Glass", m[1], glass, Vector3.zero, Vector3.zero, Vector3.one);
            Part(c, "Head", m[2], head, Vector3.zero, Vector3.zero, Vector3.one); Part(c, "Tail", m[3], tail, Vector3.zero, Vector3.zero, Vector3.one);
            return Aim(Stream(t, at, default, mul));
        }

        /// <summary>Somebody standing on p in a long coat, hood up, holding a lamp out on a stick.</summary>
        protected static void Bearer(Sculpt coat, Sculpt lamp, Vector3 p, float turn, int seed)
        {
            Quaternion q = Quaternion.Euler(0f, turn, 0f);
            float tall = 1.65f + 0.3f * Hash(seed, 9);
            coat.Tube(new[] { p, p + q * new Vector3(0f, tall * 0.55f, 0f), p + q * new Vector3(0f, tall * 0.82f, 0.02f), p + q * new Vector3(0f, tall * 0.92f, 0.04f), p + q * new Vector3(0f, tall * 1.06f, 0f) }, new[] { 0.42f, 0.3f, 0.32f, 0.17f, 0.1f }, 6);
            Vector3 hand = p + q * new Vector3(0.3f, tall * 0.72f, 0.45f);
            coat.Beam(p + q * new Vector3(0.26f, tall * 0.78f, 0f), hand, 0.15f).Beam(hand + Vector3.down * 0.3f, hand + Vector3.up * 0.9f, 0.05f);
            lamp.Lump(hand + Vector3.up * 0.75f, new Vector3(0.17f, 0.23f, 0.17f), Quaternion.identity, 0f, 5, 3);
        }

        // ---------------------------------------------------------------- ships

        /// <summary>
        /// A ship of the outer lanes, 40 long, keel at y 0, bow toward +z: 0 a freighter with her house aft and holds before it,
        /// 1 a tanker, all pipes and domes. Its meshes are hull, works, windows and lamps.
        /// </summary>
        protected static Mesh[] Vessel(int kind)
        {
            Mesh One(int n) => MeshKit.Keep($"lastlight vessel{kind}/{n}", () => Laid(kind)[n]);
            return new[] { One(0), One(1), One(2), One(3) };
        }

        static Mesh[] Laid(int kind)
        {
            Sculpt h = new Sculpt(), w = new Sculpt(), g = new Sculpt(), l = new Sculpt();
            float deck = kind == 0 ? 7f : 5.6f, wide = kind == 0 ? 4.6f : 5.4f;
            Rows(h, new[] { new Vector4(-20f, wide * 0.7f, 2.4f, deck + 0.8f), new Vector4(-16f, wide, 0.4f, deck + 0.4f), new Vector4(7f, wide, 0f, deck), new Vector4(14f, wide * 0.78f, 0.3f, deck + 0.6f), new Vector4(19f, wide * 0.3f, 1.4f, deck + 1.8f), new Vector4(20.6f, 0.2f, 3.8f, deck + 2.4f) });
            // A belt along each side, frames down from it, the drives, the house with its wings and funnel.
            for (int e = -1; e <= 1; e += 2)
            {
                w.Beam(new Vector3(e * wide * 1.06f, deck * 0.46f, -15.6f), new Vector3(e * wide * 1.06f, deck * 0.42f, 6.6f), 0.84f);
                for (int k = 0; k < 9; k++) w.Beam(new Vector3(e * wide * 1.02f, deck * 0.45f, -14f + k * 2.6f), new Vector3(e * wide * 0.85f, deck + 0.1f, -14f + k * 2.6f), 0.96f);
                w.Rod(new Vector3(e * wide * 0.5f, 3f, -22.4f), new Vector3(e * wide * 0.5f, 3f, -19f), 1.7f, 12).Rod(new Vector3(e * wide * 0.5f, 3f, -23f), new Vector3(e * wide * 0.5f, 3f, -22.2f), 2f, 12);
                w.Beam(new Vector3(e * wide * 0.8f, deck + 1.2f, -8f), new Vector3(e * wide * 0.62f, deck + 1.9f, 14f), 0.12f);
            }
            g.Pier(new Vector3(0f, deck, -13f), new[] { new Vector3(0f, wide * 0.78f, 3.6f), new Vector3(3.4f, wide * 0.78f, 3.6f), new Vector3(3.4f, wide * 0.66f, 2.8f), new Vector3(7f, wide * 0.6f, 2.6f) }, 0.5f, Quaternion.identity);
            w.Box(new Vector3(0f, deck + 7.4f, -12.4f), new Vector3(wide * 2.5f, 0.6f, 3.4f)).Box(new Vector3(0f, deck + 3.5f, -13f), new Vector3(wide * 1.7f, 0.4f, 8f)).Rod(new Vector3(0f, deck + 7f, -15f), new Vector3(0f, deck + 11.4f, -15.8f), 1.2f, 10);
            w.Beam(new Vector3(0f, deck + 7.6f, -11.6f), new Vector3(0f, deck + 14f, -12f), 0.3f).Beam(new Vector3(-2.4f, deck + 11.8f, -11.9f), new Vector3(2.4f, deck + 11.8f, -11.9f), 0.2f);
            if (kind == 0)
                for (int k = 0; k < 3; k++)
                {
                    float z = -5f + k * 6.4f;
                    w.Box(new Vector3(0f, deck + 0.6f, z), new Vector3(wide * 1.4f, 1.2f, 4.6f)).Box(new Vector3(0f, deck + 1.4f, z), new Vector3(wide * 1.5f, 0.3f, 4.9f));
                    w.Tube(new[] { new Vector3(0f, deck, z + 3.2f), new Vector3(0f, deck + 9f, z + 3.2f) }, new[] { 0.42f, 0.22f }, 7).Beam(new Vector3(0f, deck + 2f, z + 3.2f), new Vector3(k % 2 == 0 ? 4.4f : -4.4f, deck + 7.6f, z + 1f), 0.26f).Beam(new Vector3(0f, deck + 9f, z + 3.2f), new Vector3(k % 2 == 0 ? 4.4f : -4.4f, deck + 7.6f, z + 1f), 0.08f);
                }
            else
            {
                for (int k = 0; k < 3; k++) w.Tube(new[] { new Vector3(0f, deck - 0.4f, -4.4f + k * 6.4f), new Vector3(0f, deck + 1.6f, -4.4f + k * 6.4f), new Vector3(0f, deck + 2.9f, -4.4f + k * 6.4f), new Vector3(0f, deck + 3.4f, -4.4f + k * 6.4f) }, new[] { 3f, 2.8f, 1.6f, 0.3f }, 12);
                for (int e = -1; e <= 1; e += 2) w.Rod(new Vector3(e * 3.6f, deck + 0.8f, -8f), new Vector3(e * 3.2f, deck + 0.9f, 13f), 0.24f, 6);
            }
            l.Lump(new Vector3(0f, deck + 14.3f, -12f), Vector3.one * 0.34f, Quaternion.identity, 0f, 6, 4);
            for (int e = -1; e <= 1; e += 2) l.Lump(new Vector3(e * wide * 1.24f, deck + 7.9f, -11.4f), Vector3.one * 0.3f, Quaternion.identity, 0f, 6, 4);
            return new[] { h.Done("vessel"), w.Done("vessel works"), g.Done("vessel house"), l.Done("vessel lamps") };
        }

        protected static Transform Float(Transform on, int kind, Material hull, Material works, Material house, Material lamp, Vector3 at, Quaternion lie, float size)
        {
            Transform t = Joint(on, at);
            t.localRotation = lie;
            t.localScale = Vector3.one * size;
            Mesh[] m = Vessel(kind);
            Part(t, "Hull", m[0], hull, Vector3.zero, Vector3.zero, Vector3.one); Part(t, "Works", m[1], works, Vector3.zero, Vector3.zero, Vector3.one);
            Part(t, "House", m[2], house, Vector3.zero, Vector3.zero, Vector3.one); Part(t, "Lamps", m[3], lamp, Vector3.zero, Vector3.zero, Vector3.one);
            return t;
        }

        /// <summary>Dark water right across the view, y down, its swell running along the lane.</summary>
        protected void Water(float y, Material tone, float swell)
        {
            const int rows = 26, across = 30;
            Length[] sea = Loft("Water", Span * 0.5f, rows, r =>
            {
                float u = r * Tunnel.TwoPi / rows;
                var o = new Vector2[across + 1];
                for (int i = 0; i <= across; i++)
                {
                    float k = i / (float)across * 2f - 1f, x = Mathf.Sign(k) * Mathf.Pow(Mathf.Abs(k), 1.5f) * 150f;
                    o[i] = new Vector2(x, y + swell * (0.5f * Mathf.Sin(u * 5f + x * 0.21f) + 0.3f * Mathf.Sin(u * 8f - x * 0.34f) + 0.35f * (Hash(r, i + 90) - 0.5f)));
                }
                return o;
            }, new[] { tone }, (r, e) => 0, 1f, 3f);
            Smooth(Array.ConvertAll(sea, l => l.Mesh));
        }

        /// <summary>Rain driven past outside the lane, thin and slanting.</summary>
        protected void Rain(Material m, int drops, float slant, float drift)
        {
            var s = new Sculpt();
            const float period = Span * 0.5f;
            for (int i = 0; i < drops; i++)
            {
                float a = Hash(i, 11) * Tunnel.TwoPi, r = 15.5f + 24f * Hash(i, 12), z = Hash(i, 13) * period, l = 1.4f + 1.4f * Hash(i, 14);
                Vector3 p = Around(a, r, z), d = new Vector3(slant * 0.3f, -1f, -slant) * l;
                // None may cross the lane or run on through the road.
                if (p.y + d.y < Street + 1f || ((Vector2)p).magnitude < 15.5f || ((Vector2)(p + d)).magnitude < 15.5f || ((Vector2)(p + d * 0.5f)).magnitude < 15.5f) continue;
                s.Sheet(p, p + d, p + d + new Vector3(0.045f, 0f, 0f), p + new Vector3(0.045f, 0f, 0f));
            }
            Transform n = Node("Rain", Vector3.zero);
            Part(n, "Rain", s.Done("rain"), m, Vector3.zero, Vector3.zero, Vector3.one);
            Strew(n, period, drift);
        }
    }
}
