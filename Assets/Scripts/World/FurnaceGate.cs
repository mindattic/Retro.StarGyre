using System;
using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Stage 10, Furnace Gate (RSG-T278): up to the gate, through the thickness of it, and out on the side with no controls. The
    /// Slag Yards, with stacks on both hands and the blowers turning between them; under the gate's raised leaf to the Firing Line,
    /// furnace after furnace let into the brick, all alight; and by the locks to the Far Side, cold and blue with soot falling.
    /// The stage's bulkheads and blast doors come down the lane itself: nothing of this stands nearer than 14.
    /// </summary>
    public sealed class FurnaceGate : StagePlace
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() => Biomes.Own<FurnaceGate>(10);

        static readonly Color Fire = new Color(1f, 0.4f, 0.1f), Red = new Color(1f, 0.2f, 0.1f), Cold = new Color(0.36f, 0.5f, 0.68f);

        protected override District[] Stretch() => new[]
        {
            new District
            {
                Name = "The Slag Yards", Build = Yards, Up = 8f,
                Look = t => { t.Fog = new Color(0.128f, 0.052f, 0.028f); t.Background = new Color(0.036f, 0.014f, 0.012f); t.FogStart = 42f; t.FogEnd = 185f; },
                Air = new Surrounds.Place { Banks = 40, Thick = 0.32f, Size = 40f, From = 195f, To = 345f, Pale = 0.05f }
            },
            new District
            {
                Name = "The Firing Line", From = 0.3f, Gate = RaisedLeaf, Build = FiringLine, Up = 2f, Closed = true,
                Look = t =>
                {
                    t.Rock = new Color(0.42f, 0.25f, 0.18f);
                    t.Fog = new Color(0.1f, 0.042f, 0.022f);
                    t.Background = new Color(0.03f, 0.012f, 0.01f);
                    t.FogStart = 28f; t.FogEnd = 150f;
                },
                Air = new Surrounds.Place { Banks = 24, Thick = 0.24f, Size = 20f, From = 200f, To = 340f, Pale = 0.05f }
            },
            new District
            {
                Name = "The Far Side", From = 0.63f, Gate = Locks, Build = FarSide, Up = 4f,
                Look = t =>
                {
                    t.Rock = new Color(0.33f, 0.38f, 0.45f);
                    t.Fog = new Color(0.042f, 0.063f, 0.09f);
                    t.Background = new Color(0.012f, 0.018f, 0.029f);
                    t.FogStart = 36f; t.FogEnd = 180f;
                },
                Air = new Surrounds.Place { Banks = 34, Thick = 0.28f, Size = 40f, Tint = 0f, Pale = 0.12f }
            }
        };

        Material Iron(float how, float rust = 0f, float tile = 6f) => Solid(t => Color.Lerp(Color.Lerp(t.Rock, new Color(0.4f, 0.4f, 0.43f), 0.45f), new Color(0.44f, 0.2f, 0.11f), rust) * how, 0.07f, Surface.Plate, tile);
        Material Brick(float how, float tile = 7f) => Solid(t => t.Rock * how, 0.07f, Surface.Stone, tile);
        static Material Embers(float strength, float tile) => Skins.Of(Surface.Molten, new Color(0.09f, 0.04f, 0.03f), tile, 0.08f, Fire * strength);

        // ---------------------------------------------------------------- weather and work

        readonly List<(MeshRenderer R, Item It, float Late, float Strong, int Kind)> smokes = new List<(MeshRenderer, Item, float, float, int)>();
        static Material hiding, warm;

        /// <summary>A soft card on something that goes by: kind 0 smoke, 1 the glow of a fire.</summary>
        void Puff(Transform on, Item it, int i, Vector3 at, float size, float strong, int kind)
        {
            if (hiding == null) hiding = Look.Cloud(Color.white, false);
            if (warm == null) warm = Look.Halo(Color.white, 1f);
            Transform p = Part(on, kind == 0 ? "Smoke" : "Glow", kind == 0 ? Look.CloudCard(i) : Look.HaloCard, kind == 0 ? hiding : warm, at, Vector3.zero, Vector3.one * size);
            smokes.Add((p.GetComponent<MeshRenderer>(), it, i * 0.37f, strong, kind));
        }

        readonly List<Transform> rotors = new List<Transform>();

        protected override void Moving(float dt)
        {
            foreach (var s in smokes)
            {
                Theme t = s.It.Home.Seen;
                if (!s.It.T.gameObject.activeSelf || t == null) continue;
                float z = s.It.Pos.z, near = Ease(-8f, 14f, z) * (1f - Ease(95f, 140f, z));
                if (s.Kind == 0)
                {
                    Color c = Color.Lerp(t.Fog, t.Rock, 0.16f);
                    c.a = s.Strong * near * (0.85f + 0.15f * Mathf.Sin(Clock * 0.6f + s.Late * 9f));
                    Look.Fade(s.R, c, Color.black, 0.999f);
                }
                else Look.Fade(s.R, Fire * (s.Strong * near * (0.72f + 0.4f * Mathf.PerlinNoise(Clock * 2.6f, s.Late * 7f))), Color.black, 0.999f);
            }
            foreach (Transform r in rotors) r.localRotation *= Quaternion.Euler(0f, 0f, 46f * dt);
        }

        // ---------------------------------------------------------------- the Slag Yards

        async void Yards()
        {
            Material[] slag = { Solid(t => t.Rock * 0.32f, 0.08f, Surface.Rock, 14f), Solid(t => t.Rock * 0.46f, 0.08f, Surface.Rock, 10f), Solid(t => Color.Lerp(t.Rock, Color.gray, 0.5f) * 0.26f, 0.08f, Surface.Rock, 8f) };
            Material seam = Embers(1.5f, 11f), brick = Brick(0.62f), iron = Iron(0.46f, 0.4f), dark = Iron(0.3f);
            // Tipped slag in long banks, still hot in the trenches between them.
            const int rows = 40, cols = 41;
            Vector2 Land(int r, int i)
            {
                float u = r * Tunnel.TwoPi / rows, x = (i - 20f) * 6f, bank = Mathf.Abs(Mathf.Sin(x * 0.075f + 0.5f * Mathf.Sin(u) + 0.3f * Mathf.Sin(u * 3f + 1f)));
                return new Vector2(x + 1.4f * Mathf.Sin(u * 5f + i), -31f + 9.5f * Mathf.Pow(bank, 0.8f) * (0.75f + 0.25f * Mathf.Sin(u * 2f + i * 0.8f)) + 2.4f * (Hash(r, i + 200) - 0.5f) + 0.0016f * x * x);
            }
            await Slices.Breath;
            Length[] ground = Loft("Slag", Span * 0.5f, rows, r => { var o = new Vector2[cols]; for (int i = 0; i < cols; i++) o[i] = Land(r % rows, i); return o; }, new[] { slag[0], slag[1], slag[2], seam },
                (r, e) => { float y = (Land(r, e).y + Land(r, e + 1).y) * 0.5f - 0.0016f * Mathf.Pow((e - 19.5f) * 6f, 2f); return y < -29.4f && Hash(r / 3, e + 230) < 0.62f ? 3 : Hash(r / 2, e / 2 + 240) < 0.3f ? 1 : Hash(r, e + 250) < 0.25f ? 2 : 0; }, 1f);
            await Slices.Breath;
            Modelling.Smooth(Array.ConvertAll(ground, l => l.Mesh));

            // Stacks: brick, banded with iron, a gallery near the head, on a square foot with a flue run in from the side.
            await Slices.Breath;
            Mesh shaft = new Sculpt().With(s =>
            {
                s.Tube(new[] { new Vector3(0f, -4f, 0f), new Vector3(0f, 20f, 0f), new Vector3(0f, 58f, 0f), new Vector3(0f, 60f, 0f), new Vector3(0f, 63f, 0f) }, new[] { 6.4f, 5.4f, 4f, 4.9f, 4.7f }, 18);
                s.Box(new Vector3(0f, -3f, 0f), new Vector3(15f, 12f, 15f)).Box(new Vector3(0f, 3.6f, 0f), new Vector3(16.4f, 1.4f, 16.4f));
            }).Done("yard stack"), bands = new Sculpt().With(s =>
            {
                for (int i = 0; i < 7; i++) { float y = 9f + i * 8f; s.Hoop(new Vector3(0f, y, 0f), Vector3.right, Vector3.forward, Mathf.Lerp(6f, 4f, Mathf.InverseLerp(0f, 58f, y)) + 0.1f, 0.34f, 20, 5); }
                s.Hoop(new Vector3(0f, 50f, 0f), Vector3.right, Vector3.forward, 6.3f, 0.3f, 20, 4).Hoop(new Vector3(0f, 52f, 0f), Vector3.right, Vector3.forward, 6.3f, 0.16f, 20, 4);
                for (int i = 0; i < 10; i++) { float a = i * Tunnel.TwoPi / 10f; var o = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)); s.Beam(o * 4.4f + Vector3.up * 47f, o * 6.3f + Vector3.up * 50f, 0.3f).Beam(o * 6.3f + Vector3.up * 50f, o * 6.3f + Vector3.up * 52f, 0.16f); }
                for (int i = 0; i < 24; i++) s.Box(new Vector3(0f, 6f + i * 1.9f, -Mathf.Lerp(6f, 4.3f, i / 24f) - 0.5f), new Vector3(1.5f, 0.2f, 0.2f));
                s.Beam(new Vector3(-0.8f, 5f, -6.6f), new Vector3(-0.8f, 50f, -4.8f), 0.2f).Beam(new Vector3(0.8f, 5f, -6.6f), new Vector3(0.8f, 50f, -4.8f), 0.2f);
            }).Done("stack bands"), flue = new Sculpt().With(s =>
            {
                s.Tube(new[] { new Vector3(5f, 7f, 0f), new Vector3(12f, 8.6f, 0f), new Vector3(24f, 8.6f, 0f), new Vector3(28f, 6f, 0f), new Vector3(29f, -10f, 0f) }, new[] { 2.7f, 2.7f, 2.7f, 2.7f, 2.7f }, 12);
                for (int i = 0; i < 4; i++) s.Tube(new[] { new Vector3(10f + i * 4.4f, 8.6f, 0f), new Vector3(10.7f + i * 4.4f, 8.6f, 0f) }, new[] { 3.2f, 3.2f }, 12).Beam(new Vector3(10.3f + i * 4.4f, 6f, 0f), new Vector3(10.3f + i * 4.4f, -8f, 0f), 0.7f);
            }).Done("stack flue");
            for (int i = 0; i < 12; i++)
            {
                await Slices.Breath;
                float s = i % 2 * 2f - 1f, x = s * (i % 4 < 2 ? 37f : 62f), size = 0.86f + 0.3f * Hash(i, 260);
                Transform t = Node("Stack", Vector3.zero), h = Joint(t, new Vector3(0f, -24f, 0f));
                h.localRotation = Quaternion.Euler(0f, s > 0f ? 0f : 180f, 0f);
                h.localScale = Vector3.one * size;
                Part(h, "Shaft", shaft, brick, Vector3.zero, Vector3.zero, Vector3.one);
                Part(h, "Bands", bands, dark, Vector3.zero, new Vector3(0f, s > 0f ? 0f : 180f, 0f), Vector3.one);
                Part(h, "Flue", flue, iron, Vector3.zero, Vector3.zero, Vector3.one);
                Item it = Stand(t, x, 0f, Back + (i + 0.5f) * Span / 12f);
                float top = -24f + 64f * size;
                for (int k = 0; k < 4; k++) Puff(t, it, i + k, new Vector3(-s * (1f + 4f * k), top + 5f + 7f * k, 3f * k), 6f + 3.4f * k, 0.62f - 0.12f * k, 0);
                Puff(t, it, i, new Vector3(0f, top + 1f, -1f), 17f, 0.4f, 1);
                if (i % 2 == i / 4 % 2) Light(t, new Vector3(-s * 6.5f * size, -24f + 51.6f * size, 0f), 0.7f, Red, i * 0.2f, 0.4f);
            }
            // The ladle road: portals over the yard, a rail between them, and ladles on it with the last of a cast in them.
            await Slices.Breath;
            Mesh portal = new Sculpt().With(s =>
            {
                for (int k = -1; k <= 1; k += 2) { Lattice(s, new Vector3(k * 24f, -30f, 0f), new Vector3(k * 21f, 24f, 0f), 3f, 3f, 0.6f, 9); s.Box(new Vector3(k * 24f, -27f, 0f), new Vector3(5.4f, 5f, 5.4f)); s.Beam(new Vector3(k * 21f, 15f, 0f), new Vector3(k * 11f, 24f, 0f), 0.9f); }
                Lattice(s, new Vector3(-27f, 25.4f, 0f), new Vector3(27f, 25.4f, 0f), 3f, 3f, 0.6f, 11);
            }).Done("ladle portal"), rail = new Sculpt().With(s =>
            {
                const float half = Span / 14f;
                for (int k = -1; k <= 1; k += 2) s.Box(new Vector3(k * 7f, 23f, 0f), new Vector3(0.9f, 1.8f, half * 2f)).Box(new Vector3(k * 7f, 22f, 0f), new Vector3(1.8f, 0.4f, half * 2f));
                for (int k = 0; k < 6; k++) s.Beam(new Vector3(-7f, 23.4f, (k - 2.5f) * half / 3f), new Vector3(7f, 23.4f, (k - 2.5f) * half / 3f + (k % 2 - 0.5f) * 3f), 0.4f);
            }).Done("ladle rail"), ladle = new Sculpt().With(s =>
            {
                s.Lathe(new[] { new Vector2(2.1f, -3.2f), new Vector2(3f, -2.6f), new Vector2(3.6f, 2.6f), new Vector2(3.9f, 2.8f), new Vector2(3.9f, 3.3f), new Vector2(3.2f, 3.3f), new Vector2(3.2f, 1.4f) }, 16, Vector3.zero, Quaternion.identity).Lathe(new[] { new Vector2(0f, -3.2f), new Vector2(2.1f, -3.2f) }, 16, Vector3.zero, Quaternion.identity);
                for (int k = -1; k <= 1; k += 2) s.Rod(new Vector3(k * 3.4f, 0.6f, 0f), new Vector3(k * 4.7f, 0.6f, 0f), 0.6f, 8).Beam(new Vector3(k * 4.4f, 0.4f, 0f), new Vector3(k * 4.4f, 6f, 0f), 0.5f);
                s.Beam(new Vector3(-4.6f, 6f, 0f), new Vector3(4.6f, 6f, 0f), 0.8f).Hoop(new Vector3(0f, -0.6f, 0f), Vector3.right, Vector3.forward, 3.4f, 0.24f, 16, 4);
            }).Done("ladle");
            Material pour = Embers(1.7f, 5f);
            for (int i = 0; i < 7; i++)
            {
                await Slices.Breath;
                Transform t = Node("Ladle Road", Vector3.zero);
                Part(t, "Portal", portal, dark, Vector3.zero, Vector3.zero, Vector3.one);
                Part(t, "Rail", rail, iron, Vector3.zero, Vector3.zero, Vector3.one);
                Item it = Stand(t, 0f, 0f, Back + (i + 0.5f) * Span / 7f);
                if (i % 2 == 0) continue;
                // Hung well above the lane, where only its lit rim and the glow on its bail are seen.
                float x = (i % 4 - 2f) * 7f;
                Transform l = Joint(t, new Vector3(x, 18.8f, 9f));
                l.localScale = Vector3.one * 0.62f;
                Part(l, "Ladle", ladle, dark, Vector3.zero, Vector3.zero, Vector3.one);
                Part(l, "Iron", MeshKit.Circle(3.2f, 16), pour, new Vector3(0f, 1.6f, 0f), new Vector3(90f, 0f, 0f), Vector3.one);
                Puff(t, it, i, new Vector3(x, 21f, 8f), 15f, 0.34f, 1);
            }
            Blowers(iron, dark);
            // Light that comes up out of the trenches.
            for (int i = 0; i < 12; i++)
            {
                await Slices.Breath;
                Transform t = Node("Heat", Vector3.zero);
                Item it = Stream(t, new Vector3((i % 3 - 1) * 42f + 8f * (Hash(i, 262) - 0.5f), -28f, Back + (i + 0.5f) * Span / 12f));
                Puff(t, it, i, Vector3.zero, 26f, 0.2f, 1);
            }
        }

        static void Bar(Sculpt s, Vector3 a, Vector3 b, float wide, float deep)
        {
            Vector3 d = b - a;
            s.Box((a + b) * 0.5f, new Vector3(wide, d.magnitude, deep), Quaternion.Euler(0f, 0f, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg - 90f));
        }

        /// <summary>The blowers that feed the stacks: a drum on legs in the gap between two of them, nine blades turning before the fire in it, and a duct run off behind.</summary>
        void Blowers(Material iron, Material dark)
        {
            const float r = 9.4f;
            Mesh drum = new Sculpt().With(s =>
            {
                s.Lathe(new[] { new Vector2(r, -4f), new Vector2(r + 1.3f, -4f), new Vector2(r + 1.3f, -2.8f), new Vector2(r + 0.7f, -2.6f), new Vector2(r + 0.7f, 4.6f), new Vector2(5f, 8.6f), new Vector2(3.4f, 9f) }, 32, Vector3.zero, Quaternion.Euler(90f, 0f, 0f));
                s.Lathe(new[] { new Vector2(r, 4.6f), new Vector2(r, -4f) }, 32, Vector3.zero, Quaternion.Euler(90f, 0f, 0f));
                for (int i = 0; i < 16; i++) s.Rod(Around((i + 0.5f) * Tunnel.TwoPi / 16f, r + 0.65f, -4f), Around((i + 0.5f) * Tunnel.TwoPi / 16f, r + 0.65f, -4.5f), 0.32f, 6);
                s.Tube(new[] { new Vector3(0f, 0f, 8f), new Vector3(0f, 0f, 12f), new Vector3(0f, 2f, 16f), new Vector3(0f, 8f, 18f), new Vector3(0f, 30f, 18f) }, new[] { 3.4f, 3.4f, 3.4f, 3.2f, 3f }, 12);
            }).Done("blower drum"), frame = new Sculpt().With(s =>
            {
                for (int i = 0; i < 3; i++) { float a = Mathf.PI * 0.5f + i * Tunnel.TwoPi / 3f; Bar(s, Around(a - 0.12f, 1.8f, -4.2f), Around(a - 0.03f, r + 0.5f, -4.2f), 0.5f, 0.7f); Bar(s, Around(a + 0.12f, 1.8f, -4.2f), Around(a + 0.03f, r + 0.5f, -4.2f), 0.5f, 0.7f); }
                s.Rod(new Vector3(0f, 0f, -3.6f), new Vector3(0f, 0f, -5.4f), 2.1f, 16, 1.5f);
                for (int k = -1; k <= 1; k += 2) for (int e = 0; e < 2; e++) s.Beam(new Vector3(k * 6.4f, -7.6f, -2.4f + e * 6f), new Vector3(k * 8.6f, -26f, -3.4f + e * 8f), 1.1f);
                for (int k = -1; k <= 1; k += 2) s.Beam(new Vector3(k * 7.6f, -17f, -3f), new Vector3(k * 7.6f, -17f, 4f), 0.7f);
                s.Beam(new Vector3(-7.6f, -17f, -3f), new Vector3(7.6f, -17f, -3f), 0.7f);
            }).Done("blower frame"), blades = new Sculpt().With(s =>
            {
                for (int b = 0; b < 9; b++)
                {
                    // A blade: pitched at the root and flatter out, its edge swept.
                    float a0 = b * Tunnel.TwoPi / 9f;
                    Vector3 P(float u, float v) => Around(a0 + 0.26f * u * u + v * Mathf.Lerp(0.42f, 0.27f, u), Mathf.Lerp(1.6f, r - 0.4f, u), -v * Mathf.Lerp(2.6f, 1.2f, u));
                    for (int i = 0; i < 5; i++) s.Sheet(P(i / 5f, -0.5f), P(i / 5f, 0.5f), P((i + 1f) / 5f, 0.5f), P((i + 1f) / 5f, -0.5f)).Beam(P(i / 5f, 0.5f), P((i + 1f) / 5f, 0.5f), 0.22f);
                }
                s.Rod(new Vector3(0f, 0f, 1f), new Vector3(0f, 0f, -1.4f), 1.9f, 14);
            }).Done("blower blades"), back = new Sculpt().Lathe(new[] { new Vector2(0f, 0f), new Vector2(r, 0f) }, 24, Vector3.zero, Quaternion.Euler(90f, 0f, 0f)).Done("blower fire");
            Material fire = Embers(1.5f, 7f);
            foreach (int i in new[] { 3, 6, 11 })
            {
                float s = i % 2 * 2f - 1f;
                Transform t = Node("Blower", Vector3.zero), h = Joint(t, Vector3.zero);
                h.localRotation = Quaternion.Euler(0f, s * 38f, 0f);
                Part(h, "Drum", drum, iron, Vector3.zero, Vector3.zero, Vector3.one);
                Part(h, "Frame", frame, dark, Vector3.zero, Vector3.zero, Vector3.one);
                Part(h, "Fire", back, fire, new Vector3(0f, 0f, 3.6f), Vector3.zero, Vector3.one);
                rotors.Add(Part(h, "Blades", blades, dark, Vector3.zero, Vector3.zero, Vector3.one));
                Item it = Stand(t, s * 37f, -4f, Back + (i + 0.5f) * Span / 12f);
                Puff(h, it, i, new Vector3(0f, 0f, -5.8f), 24f, 0.3f, 1);
            }
        }

        // ---------------------------------------------------------------- under the leaf

        /// <summary>One leaf of the gate run up into its slot: a square way under the teeth of it, between two guides cut as racks.</summary>
        async void RaisedLeaf()
        {
            Transform g = Node("Raised Leaf", Vector3.zero);
            Material iron = Iron(0.5f, 0.3f), dark = Iron(0.32f), brick = Brick(0.55f), stripe = Skins.Of(Surface.Hazard, new Color(0.55f, 0.36f, 0.12f), 5f, 0.1f), hot = Embers(1.5f, 6f);
            Put(g, "Wall", brick, s =>
            {
                for (int k = -1; k <= 1; k += 2)
                {
                    for (int i = 0; i < 7; i++) s.Box(new Vector3(k * (53f + i % 2 * 0.8f), -42f + i * 14f, 7f), new Vector3(60f, 13.6f, 15f));
                    s.Box(new Vector3(k * 53f, 72f, 7f), new Vector3(62f, 44f, 17f));
                }
                s.Box(new Vector3(0f, 66f, 9f), new Vector3(46f, 56f, 13f)).Box(new Vector3(0f, -36f, 7f), new Vector3(46f, 34f, 15f));
            });
            Put(g, "Guides", iron, s =>
            {
                for (int k = -1; k <= 1; k += 2)
                {
                    s.Box(new Vector3(k * 19.6f, 12f, 1f), new Vector3(5.4f, 74f, 7f)).Box(new Vector3(k * 24f, 12f, -1.4f), new Vector3(3.4f, 74f, 4f));
                    // The rack the leaf climbs, and a pinion in it on either side.
                    for (int i = 0; i < 24; i++) s.Box(new Vector3(k * 19.6f, -22f + i * 3f, -3f), new Vector3(3.4f, 1.5f, 1.6f));
                    s.Rod(new Vector3(k * 27f, 22f, -6f), new Vector3(k * 27f, 22f, -2f), 4.6f, 18).Rod(new Vector3(k * 27f, 22f, -7.4f), new Vector3(k * 27f, 22f, -1f), 1.4f, 10);
                    for (int i = 0; i < 14; i++) { float a = i * Tunnel.TwoPi / 14f; s.Box(new Vector3(k * 27f, 22f, -4f) + Around(a, 5.2f, 0f), new Vector3(1.5f, 1.2f, 3.6f), Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg)); }
                }
                s.Box(new Vector3(0f, -19f, 4f), new Vector3(42f, 4f, 13f));
            });
            Put(g, "Leaf", dark, s =>
            {
                for (int r = 0; r < 4; r++) for (int c = 0; c < 5; c++) s.Box(new Vector3((c - 2f) * 6.7f, 25f + r * 8f, 0f), new Vector3(6.3f, 7.6f, 3.4f)).Box(new Vector3((c - 2f) * 6.7f, 25f + r * 8f, -2.2f), new Vector3(1.4f, 7.6f, 1.2f));
                for (int i = 0; i < 6; i++) { float x = (i - 2.5f) * 5.6f; s.Tube(new[] { new Vector3(x, 22f, 0f), new Vector3(x, 19f, 0f), new Vector3(x, 16.4f, 0f) }, new[] { 1.6f, 1.4f, 0f }, 4); }
            });
            Put(g, "Edge", stripe, s => { s.Box(new Vector3(0f, 21.4f, -1.4f), new Vector3(34f, 1.5f, 1.4f)).Box(new Vector3(0f, -16.8f, -2.4f), new Vector3(33f, 0.8f, 1.6f)); for (int k = -1; k <= 1; k += 2) s.Box(new Vector3(k * 16.6f, 2f, -2.4f), new Vector3(0.8f, 36f, 1.6f)); });
            // Firelight in slots down both sides.
            Put(g, "Slots", hot, s => { for (int k = -1; k <= 1; k += 2) for (int i = 0; i < 5; i++) s.Box(new Vector3(k * 34f, -28f + i * 14f, -0.9f), new Vector3(5f, 7f, 0.6f)); });
            Put(g, "Bars", dark, s => { for (int k = -1; k <= 1; k += 2) for (int i = 0; i < 5; i++) { for (int b = 0; b < 4; b++) s.Box(new Vector3(k * 34f + (b - 1.5f) * 1.5f, -28f + i * 14f, -1.7f), new Vector3(0.45f, 8.4f, 0.5f)); s.Box(new Vector3(k * 34f, -23.7f + i * 14f, -1.6f), new Vector3(7.4f, 1.2f, 2f)).Box(new Vector3(k * 34f, -32.3f + i * 14f, -1.6f), new Vector3(7.4f, 1.2f, 2.4f)); } });
            await Slices.Breath;
            for (int i = 0; i < 6; i++) Light(g, new Vector3((i % 2 * 2f - 1f) * 17.2f, -10f + i / 2 * 11f, -3.4f), 0.6f, Red, i / 2 / 3f, 0.7f);
            await Slices.Breath;
            Portal(g);
        }

        // ---------------------------------------------------------------- the Firing Line

        async void FiringLine()
        {
            const int bays = 10;
            const float bay = Span / bays;
            Material brick = Brick(0.66f, 6f), soot = Brick(0.36f, 6f), iron = Iron(0.44f, 0.25f, 5f), dark = Iron(0.27f, 0f, 5f), coals = Embers(1.9f, 4.5f), brass = Solid(t => new Color(0.52f, 0.36f, 0.17f), 0.08f, Surface.Plate, 4f);
            Material[] mats = { brick, soot, iron, dark, coals, brass };
            Mesh[][] side = { Furnace(bay, 0), Furnace(bay, 1), Furnace(bay, 2) }, over = { Overhead(bay, 0), Overhead(bay, 1) };
            for (int i = 0; i < bays; i++)
            {
                await Slices.Breath;
                Transform t = Node("Firing Line", Vector3.zero);
                for (int k = 0; k < mats.Length; k++) if (over[i % 2][k].vertexCount > 0) Part(t, "Overhead", over[i % 2][k], mats[k], Vector3.zero, Vector3.zero, Vector3.one);
                for (int s = -1; s <= 1; s += 2)
                {
                    Transform w = Joint(t, Vector3.zero);
                    w.localRotation = Quaternion.Euler(0f, s > 0 ? 0f : 180f, 0f);
                    int kind = (i + (s > 0 ? 0 : 2)) % 3;
                    for (int k = 0; k < mats.Length; k++) if (side[kind][k].vertexCount > 0) Part(w, "Furnace", side[kind][k], mats[k], Vector3.zero, Vector3.zero, Vector3.one);
                }
                Item it = Stand(t, 0f, 0f, Back + (i + 0.5f) * bay);
                for (int s = -1; s <= 1; s += 2) { Puff(t, it, i * 2 + s + 1, new Vector3(s * 19f, -5f, -1f), 21f, 0.34f, 1); if (i % 3 == 1) Puff(t, it, i + s, new Vector3(s * 17f, 19f, 4f), 7f, 0.3f, 0); }
                Light(t, new Vector3(i % 2 == 0 ? -17.5f : 17.5f, 14.4f, -bay * 0.5f), 0.5f, new Color(1f, 0.72f, 0.4f), i * 0.21f, 0.6f);
            }
        }

        static Sculpt[] Six() { var s = new Sculpt[6]; for (int i = 0; i < 6; i++) s[i] = new Sculpt(); return s; }
        static Mesh[] All(Sculpt[] s, string name) { var m = new Mesh[s.Length]; for (int i = 0; i < m.Length; i++) m[i] = s[i].Done(name + "-" + i); return m; }

        /// <summary>A bay of the wall on the right, its face at x 20: one arched mouth with its fire, the gear before it, the brick above. Kind 2 has its doors shut.</summary>
        static Mesh[] Furnace(float bay, int kind)
        {
            Sculpt[] s = Six();
            const float x = 21f, sill = -13f, spring = -5f, r = 6f;
            float side = (bay - r * 2f) * 0.5f;
            // Brick round the mouth: piers, arch, and the wall above in courses that step out as they rise.
            for (int e = -1; e <= 1; e += 2) s[0].Box(new Vector3(x + 5f, -9f, e * (r + side * 0.5f)), new Vector3(10f, 30f, side));
            s[0].Box(new Vector3(x + 5f, sill - 6f, 0f), new Vector3(10f, 12f, r * 2f));
            const int stones = 11;
            for (int i = 0; i < stones; i++)
            {
                float a = (i + 0.5f) * Mathf.PI / stones;
                s[1].Box(new Vector3(x + 4.4f, spring + Mathf.Sin(a) * (r + 1f), Mathf.Cos(a) * (r + 1f)), new Vector3(10.4f, 2f, 2.1f), Quaternion.Euler(-a * Mathf.Rad2Deg + 90f, 0f, 0f));
            }
            for (int i = 0; i < 5; i++) { float y = 4.6f + i * 6f; s[i % 2].Box(new Vector3(x + 5f - 0.5f * i, y, 0f), new Vector3(10f, 5.8f, bay)); }
            // Fill between the arch and the first course, set back in the dark.
            s[1].Box(new Vector3(x + 7f, 0f, 0f), new Vector3(5f, 5f, r * 2f + 1f)).Box(new Vector3(x + 9.6f, spring, 0f), new Vector3(1f, 17f, r * 2f + 1f));
            // The buttress between bays, with an iron tie.
            s[1].Box(new Vector3(x - 0.6f, 3f, -bay * 0.5f), new Vector3(3.4f, 62f, 3f));
            for (int i = 0; i < 5; i++) s[3].Box(new Vector3(x - 0.7f, -17f + i * 9f, -bay * 0.5f), new Vector3(4f, 0.8f, 3.6f));
            if (kind < 2)
            {
                // The bed: coals heaped to the back, and bars before them.
                for (int i = 0; i < 15; i++) s[4].Lump(new Vector3(x + 5f + 3f * Hash(i, 270), sill + 0.8f + 3.4f * Hash(i, 271) * (0.4f + Hash(i, 270)), (i / 14f - 0.5f) * 10.6f), new Vector3(2f, 1.7f, 1.6f) * (0.8f + 0.5f * Hash(i, 272)), Quaternion.Euler(i * 40f, i * 70f, 0f), 0.2f, 7, 5);
                for (int i = 0; i < 6; i++) { float z = (i - 2.5f) * 1.9f, top = spring + Mathf.Sqrt(Mathf.Max(0f, r * r - z * z)); if (kind == 1 && i == 3) continue; s[3].Box(new Vector3(x + 1f, (sill + top) * 0.5f, z), new Vector3(0.5f, top - sill, 0.5f)); }
                s[3].Box(new Vector3(x + 1f, -8.6f, 0f), new Vector3(0.7f, 0.7f, r * 2f)).Box(new Vector3(x + 1f, -3.4f, 0f), new Vector3(0.7f, 0.7f, r * 1.9f));
                // Doors thrown back against the wall.
                for (int e = -1; e <= 1; e += 2) s[2].Box(new Vector3(x - 0.7f, -7.6f, e * (r + 2.3f)), new Vector3(0.7f, 10.4f, 4.4f), Quaternion.Euler(0f, e * 14f, 0f)).Box(new Vector3(x - 1.2f, -5f, e * (r + 2.3f)), new Vector3(0.5f, 0.8f, 4.8f), Quaternion.Euler(0f, e * 14f, 0f)).Box(new Vector3(x - 1.2f, -10f, e * (r + 2.3f)), new Vector3(0.5f, 0.8f, 4.8f), Quaternion.Euler(0f, e * 14f, 0f));
            }
            else
            {
                s[2].Box(new Vector3(x + 0.6f, -6.4f, 0f), new Vector3(1f, 13f, r * 2f - 0.4f));
                for (int i = 0; i < 3; i++) s[3].Box(new Vector3(x - 0.1f, -10.6f + i * 4.2f, 0f), new Vector3(0.7f, 0.9f, r * 2f));
                for (int i = 0; i < 4; i++) s[4].Box(new Vector3(x - 0.02f, -11.8f, (i - 1.5f) * 2.6f), new Vector3(0.3f, 0.7f, 1.5f));
                s[5].Hoop(new Vector3(x - 0.8f, -5.6f, 0f), Vector3.up, Vector3.forward, 1.7f, 0.22f, 18, 6).Beam(new Vector3(x - 0.8f, -7.3f, 0f), new Vector3(x - 0.8f, -3.9f, 0f), 0.24f).Beam(new Vector3(x - 0.8f, -5.6f, -1.7f), new Vector3(x - 0.8f, -5.6f, 1.7f), 0.24f);
            }
            // Under the mouth a plated walk, its rail, and the ash pit's grating with the last of the heat below it.
            s[3].Box(new Vector3(x - 2.6f, -16.4f, 0f), new Vector3(5f, 0.6f, bay)).Box(new Vector3(x - 5f, -14.6f, 0f), new Vector3(0.18f, 0.18f, bay));
            for (int i = 0; i < 6; i++) s[3].Box(new Vector3(x - 5f, -15.4f, (i - 2.5f) * bay / 6f), new Vector3(0.18f, 1.8f, 0.18f));
            s[4].Box(new Vector3(x - 8.8f, -23f, 0f), new Vector3(5f, 0.6f, bay * 0.7f));
            for (int i = 0; i < 12; i++) s[3].Box(new Vector3(x - 8.8f, -21.4f, (i - 5.5f) * bay / 12f), new Vector3(7.6f, 0.7f, 0.5f));
            s[2].Box(new Vector3(x - 15.6f, -21.6f, 0f), new Vector3(6.2f, 1.4f, bay)).Box(new Vector3(x - 17f, -20.7f, 0f), new Vector3(0.5f, 0.5f, bay));
            // Mains along the wall over the arch, with their valves; a gauge.
            s[2].Tube(new[] { new Vector3(x - 1.7f, 8.6f, -bay * 0.5f), new Vector3(x - 1.7f, 8.6f, bay * 0.5f) }, new[] { 1.5f, 1.5f }, 12).Tube(new[] { new Vector3(x - 1.2f, 12f, -bay * 0.5f), new Vector3(x - 1.2f, 12f, bay * 0.5f) }, new[] { 0.8f, 0.8f }, 9);
            for (int i = 0; i < 3; i++) { float z = (i - 1f) * bay / 3f; s[3].Tube(new[] { new Vector3(x - 1.7f, 8.6f, z - 0.4f), new Vector3(x - 1.7f, 8.6f, z + 0.4f) }, new[] { 1.95f, 1.95f }, 12); }
            s[5].Tube(new[] { new Vector3(x - 1.7f, 8.6f, 4f), new Vector3(x - 2.4f, 4.6f, 4f), new Vector3(x - 0.4f, 2.4f, 4f) }, new[] { 0.5f, 0.5f, 0.5f }, 8).Hoop(new Vector3(x - 3f, 5.6f, 4f), Vector3.up, Vector3.forward, 0.9f, 0.16f, 12, 5);
            s[5].Rod(new Vector3(x - 1.2f, 4.6f, -4f), new Vector3(x - 0.2f, 4.6f, -4f), 1f, 14);
            return All(s, "furnace");
        }

        /// <summary>A bay of the roof: a truss, vents through it, flues from both walls into one great trunk.</summary>
        static Mesh[] Overhead(float bay, int kind)
        {
            Sculpt[] s = Six();
            Lattice(s[3], new Vector3(-24f, 27f, -bay * 0.5f), new Vector3(24f, 27f, -bay * 0.5f), 2.4f, 4f, 0.7f, 10);
            s[1].Box(new Vector3(0f, 41f, 0f), new Vector3(62f, 3f, bay)).Box(new Vector3(-25f, 35f, 0f), new Vector3(10f, 10f, bay)).Box(new Vector3(25f, 35f, 0f), new Vector3(10f, 10f, bay));
            s[2].Tube(new[] { new Vector3(0f, 33f, -bay * 0.5f), new Vector3(0f, 33f, bay * 0.5f) }, new[] { 4.6f, 4.6f }, 16);
            for (int i = 0; i < 3; i++) s[3].Tube(new[] { new Vector3(0f, 33f, (i - 1f) * bay / 3f - 0.4f), new Vector3(0f, 33f, (i - 1f) * bay / 3f + 0.4f) }, new[] { 5.1f, 5.1f }, 16);
            for (int k = -1; k <= 1; k += 2) s[2].Tube(new[] { new Vector3(k * 21f, 24f, k * 3f), new Vector3(k * 14f, 26f, k * 3f), new Vector3(k * 8f, 30f, k * 2f), new Vector3(k * 3f, 33f, k * 2f) }, new[] { 1.8f, 1.8f, 1.8f, 1.8f }, 10);
            if (kind == 1) for (int k = -1; k <= 1; k += 2) { Chain(s[3], new Vector3(k * 9f, 25f, 5f), new Vector3(k * 12f, 25f, -5f), 4f, 1f); s[3].Box(new Vector3(k * 9f, 25.5f, 5f), new Vector3(1.4f, 1.6f, 1.4f)); }
            s[1].Box(new Vector3(0f, -27f, 0f), new Vector3(44f, 4f, bay));
            return All(s, "overhead");
        }

        // ---------------------------------------------------------------- the locks

        /// <summary>The way out through the far face: twelve bolts drawn back from a round throat, plate overlapping plate.</summary>
        async void Locks()
        {
            Transform g = Node("The Locks", Vector3.zero);
            Material iron = Iron(0.55f), dark = Iron(0.33f), rust = Iron(0.5f, 0.55f), stripe = Skins.Of(Surface.Hazard, new Color(0.42f, 0.36f, 0.2f), 5f, 0.08f);
            const int bolts = 12;
            float Out(float a) => 78f;
            await Slices.Breath;
            Mesh[] m = Bore((a, u) => 16.2f + 1.4f * Mathf.Abs(2f * u - 1f), Out, 6f, 22f, 48, 0f, 2, (a, r, face) => face == 0 ? 1 : (int)(r / 13f) % 2);
            await Slices.Breath;
            for (int i = 0; i < 2; i++) if (m[i] != null) Part(g, "Face", m[i], i == 0 ? iron : dark, Vector3.zero, Vector3.zero, Vector3.one);
            Put(g, "Collars", dark, s =>
            {
                s.Hoop(new Vector3(0f, 0f, 4.6f), Vector3.right, Vector3.up, 18.4f, 1.9f, 48, 7).Hoop(new Vector3(0f, 0f, 4.8f), Vector3.right, Vector3.up, 44f, 1.8f, 56, 6);
                for (int i = 0; i < bolts; i++)
                {
                    float a = (i + 0.5f) * Tunnel.TwoPi / bolts;
                    for (int k = 0; k < 3; k++) s.Box(Around(a, 27f + k * 7f, 1.4f), new Vector3(2.4f, 9f - k * 0.6f, 8f), Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg));
                    float b = i * Tunnel.TwoPi / bolts;
                    s.Beam(Around(b, 21f, 4f), Around(b, 43f, 4f), 1.4f);
                }
            });
            Put(g, "Bolts", iron, s =>
            {
                for (int i = 0; i < bolts; i++)
                {
                    float a = (i + 0.5f) * Tunnel.TwoPi / bolts, back = i % 5 == 3 ? 2.4f : 0f;
                    s.Rod(Around(a, 20.6f + back, 0.6f), Around(a, 46f + back, 0.6f), 2.7f, 12).Rod(Around(a, 18.9f + back, 0.6f), Around(a, 20.8f + back, 0.6f), 1.9f, 12, 2.7f);
                }
            });
            // Leaves of armour laid one over the next round the throat.
            Put(g, "Leaves", rust, s =>
            {
                for (int i = 0; i < bolts; i++)
                {
                    float a = i * Tunnel.TwoPi / bolts, b = a + Tunnel.TwoPi / bolts * 1.16f;
                    s.Sheet(Around(a, 48f, 2f), Around(b, 48f, 4.4f), Around(b, 66f, 4.4f), Around(a, 64f, 2f)).Beam(Around(a, 48f, 1.8f), Around(a, 64f, 1.8f), 1f).Beam(Around(a, 48f, 1.8f), Around(b, 48f, 4.2f), 0.9f);
                }
            });
            Put(g, "Lip", stripe, s => { for (int i = 0; i < 24; i++) if (i % 2 == 0) { float a = (i + 0.5f) * Tunnel.TwoPi / 24f; s.Box(Around(a, 16.8f, 5f), new Vector3(1.2f, 3.4f, 2.4f), Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg)); } });
            await Slices.Breath;
            for (int i = 0; i < bolts; i++) Light(g, Around(i * Tunnel.TwoPi / bolts, 20f, 2.4f), 0.55f, i % 5 == 3 ? Red : new Color(0.6f, 0.8f, 1f), i / (float)bolts, 0.5f);
            await Slices.Breath;
            Portal(g);
        }

        // ---------------------------------------------------------------- the Far Side

        async void FarSide()
        {
            Material iron = Iron(0.46f, 0.12f), dark = Iron(0.3f), rust = Iron(0.42f, 0.4f), drift = Solid(t => t.Rock * 0.3f, 0.08f, Surface.Sand, 12f);
            // Soot has drifted deep over everything on this side.
            const int rows = 36;
            await Slices.Breath;
            Length[] ground = Loft("Soot", Span * 0.5f, rows, r =>
            {
                float u = r * Tunnel.TwoPi / rows;
                var o = new Vector2[34];
                for (int i = 0; i < 34; i++) { float x = (i - 16.5f) * 7f; o[i] = new Vector2(x, -30f + 2.8f * Mathf.Sin(x * 0.09f + 0.8f * Mathf.Sin(u) + 1f) + 1.7f * Mathf.Sin(u * 3f + x * 0.05f) + 0.8f * Mathf.Sin(u * 5f - x * 0.13f) + 0.0022f * x * x); }
                return o;
            }, new[] { drift }, (r, e) => 0, 1f);
            await Slices.Breath;
            Modelling.Smooth(Array.ConvertAll(ground, l => l.Mesh));

            // Ribs of the outer casing, standing in pairs where the shell between them has gone.
            await Slices.Breath;
            Mesh rib = new Sculpt().With(s =>
            {
                Vector3 On(float u, float r) { float a = Mathf.Lerp(-0.75f, 1.32f, u); return new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r * 0.95f, 0f); }
                const int bits = 14;
                for (int i = 0; i < bits; i++)
                {
                    float u = i / (float)bits, v = (i + 1f) / bits;
                    Bar(s, On(u, 44f), On(v, 44f), 1.4f, 5f); Bar(s, On(u, 50f), On(v, 50f), 1.4f, 5f);
                    Bar(s, On(u, 44f), On(v, 50f), 0.9f, 1.4f); Bar(s, On(u, 47f), On(v, 47f), 6.4f, 0.8f);
                    s.Box(On(u, 47f), new Vector3(7.6f, 1f, 5.6f), Quaternion.Euler(0f, 0f, Mathf.Lerp(-43f, 76f, u)));
                }
            }).Done("casing rib");
            for (int i = 0; i < 14; i++)
            {
                await Slices.Breath;
                float s = i % 2 * 2f - 1f;
                Transform t = Node("Casing Rib", Vector3.zero), h = Joint(t, Vector3.zero);
                h.localRotation = Quaternion.Euler(0f, s > 0f ? 0f : 180f, 0f);
                Part(h, "Rib", rib, i % 3 == 0 ? rust : iron, Vector3.zero, Vector3.zero, Vector3.one);
                Stand(t, 0f, -3f, Back + (i / 2 + 0.5f + 0.12f * s) * Span / 7f);
            }
            // What is left of the shell, a plate here and there, and stringers from rib to rib.
            for (int i = 0; i < 14; i++)
            {
                await Slices.Breath;
                float s = i % 2 * 2f - 1f, a = Mathf.Lerp(-0.5f, 1.1f, Hash(i, 280)), z = Span / 7f;
                int n = i;
                Transform t = Node("Shell", Vector3.zero);
                Put(t, "Plate", i % 3 == 0 ? iron : rust, q =>
                {
                    for (int k = 0; k < 3; k++) if (Hash(n, k + 281) > 0.25f) { float b = a + k * 0.17f; q.Box(new Vector3(s * Mathf.Cos(b) * 51f, Mathf.Sin(b) * 48f, 0f), new Vector3(0.7f, 8.4f, z * (0.5f + 0.5f * Hash(n, k + 285))), Quaternion.Euler(0f, 0f, s * b * Mathf.Rad2Deg)); }
                    for (int k = 0; k < 4; k++) { float b = -0.6f + k * 0.55f; q.Beam(new Vector3(s * Mathf.Cos(b) * 45f, Mathf.Sin(b) * 42.5f, -z * 0.5f), new Vector3(s * Mathf.Cos(b) * 45f, Mathf.Sin(b) * 42.5f, z * 0.5f), 0.8f); }
                });
                Stand(t, 0f, -3f, Back + (i / 2 + 1f) * z);
            }
            // The bolts that shut it, thrown out here and never drawn back: the ends of them lie in the soot.
            for (int i = 0; i < 12; i++)
            {
                await Slices.Breath;
                float s = i % 2 * 2f - 1f, size = 0.8f + 0.5f * Hash(i, 290);
                Transform t = Node("Dead Bolt", Vector3.zero);
                Put(t, "Bolt", i % 3 == 1 ? rust : iron, q =>
                {
                    q.Rod(new Vector3(0f, 0f, -9f), new Vector3(0f, 0f, 9f), 2.7f, 14).Rod(new Vector3(0f, 0f, -11f), new Vector3(0f, 0f, -9f), 1.8f, 14, 2.7f);
                    for (int k = 0; k < 4; k++) q.Rod(new Vector3(0f, 0f, -4f + k * 3.6f), new Vector3(0f, 0f, -3f + k * 3.6f), 3.2f, 14);
                });
                t.localScale = Vector3.one * size;
                t.localRotation = Quaternion.Euler(-16f + 26f * Hash(i, 291), 360f * Hash(i, 292), 0f);
                Stream(t, new Vector3(s * (10f + 30f * Hash(i, 293)), -28f, Back + (i + 0.5f) * Span / 12f));
            }
            // Stands where the levers were: every one of them cut off at the plate.
            for (int i = 0; i < 6; i++)
            {
                await Slices.Breath;
                float s = i % 2 * 2f - 1f;
                Transform t = Node("Dead Controls", Vector3.zero);
                Put(t, "Desk", dark, q =>
                {
                    q.Pier(new Vector3(0f, -30f, 0f), new[] { new Vector3(0f, 6f, 4f), new Vector3(3f, 5f, 3.2f), new Vector3(9f, 4.4f, 2.8f), new Vector3(10.4f, 5.2f, 3.4f) }, 0.8f, Quaternion.identity);
                    for (int k = 0; k < 5; k++) q.Rod(new Vector3((k - 2f) * 1.8f, -19.8f, 0f), new Vector3((k - 2f) * 1.8f, -18.4f + 0.6f * Hash(k, 295), 0.3f), 0.32f, 7);
                    Lattice(q, new Vector3(0f, -20f, 4f), new Vector3(0f, -4f, 5f), 1.8f, 1.8f, 0.36f, 5);
                    q.Box(new Vector3(0f, -4f, 3.8f), new Vector3(7f, 4.4f, 0.8f)).Box(new Vector3(0f, -1.5f, 3.4f), new Vector3(7.8f, 0.5f, 2f));
                });
                if (i % 3 == 0) Light(t, new Vector3(2.4f, -4f, 3.1f), 0.4f, Red, i * 0.27f, 0f);
                Stand(t, s * (25f + 5f * (i % 3)), 0f, Back + (i + 0.5f) * Span / 6f);
            }
            // Flakes of soot, coming down.
            Material flake = Solid(t => Color.Lerp(t.Rock, t.Fog, 0.3f) * 0.62f, 0.1f);
            await Slices.Breath;
            Mesh flakes = new Sculpt().With(s => { for (int i = 0; i < 26; i++) { float size = 0.1f + 0.2f * Hash(i, 296); s.Box(new Vector3(Hash(i, 297) - 0.5f, Hash(i, 298) - 0.5f, Hash(i, 299) - 0.5f) * 11f, new Vector3(size, 0.03f, size * 0.7f), Quaternion.Euler(360f * Hash(i, 300), 360f * Hash(i, 301), 0f)); } }).Done("soot flakes");
            await Slices.Breath;
            for (int i = 0; i < 26; i++) Stream("Soot", flakes, flake, Around(i * 2.4f, 21f + 16f * Hash(i, 302), Back + (i + 0.5f) * Span / 26f), new Vector3(0f, 0f, 70f * i), Vector3.one, new Vector3(3f, 2f, 9f * (i % 2 * 2 - 1)));
        }
    }
}
