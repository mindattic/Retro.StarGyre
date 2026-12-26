using System;
using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Stage 17, Supply Line (RSG-T268): the line to the front, followed to its end. The Marshalling Yard, terraced and floodlit,
    /// cranes astride it and everything in its row; through a blast lock on to the Screw, the line itself, two tracks wound
    /// round the lane in a cage of steel with trains going by all round; and through a throat jammed with hulls to the Last
    /// Halt, where train after train has run into the one before, on time, with nobody left to stop them.
    /// The stage's own rails and piers (TwinRails) turn within 21 of the middle, and its convoy passes inside that: nothing here
    /// comes nearer than 21.5 but the gates. No red lamp stands here, because red on this line means a hull is crossing.
    /// </summary>
    public sealed class SupplyLine : StagePlace
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() => Biomes.Own<SupplyLine>(17);

        static readonly Color Sodium = new Color(1f, 0.72f, 0.28f), Go = new Color(0.35f, 1f, 0.6f), Cold = new Color(0.72f, 0.88f, 1f), Rusty = new Color(0.42f, 0.2f, 0.13f);

        protected override District[] Stretch() => new[]
        {
            new District
            {
                Name = "The Marshalling Yard", Build = Yards, Mark = Depot, Up = -2f,
                Look = t => { t.Rock = new Color(0.33f, 0.3f, 0.36f); t.Accent = Sodium; t.Fog = new Color(0.185f, 0.14f, 0.17f); t.Background = new Color(0.06f, 0.048f, 0.08f); },
                Air = new Surrounds.Place { Banks = 34, Thick = 0.32f, Size = 30f, From = 200f, To = 340f, Tint = 0.18f }
            },
            new District
            {
                Name = "The Screw", From = 0.3f, Gate = BlastLock, Build = Screw, Mark = SpiralMountain, Up = -2f,
                Look = t =>
                {
                    t.Rock = new Color(0.3f, 0.29f, 0.44f);
                    t.Accent = Cold;
                    t.Fog = new Color(0.105f, 0.1f, 0.235f);
                    t.Background = new Color(0.032f, 0.032f, 0.095f);
                    t.FogStart = 40f; t.FogEnd = 185f;
                },
                Air = new Surrounds.Place { Banks = 22, Thick = 0.24f, Size = 46f, From = 200f, To = 340f, Tint = 0.1f }
            },
            new District
            {
                Name = "The Last Halt", From = 0.62f, Gate = Throat, Build = LastHalt, Mark = Buffers, Up = -2f,
                Look = t =>
                {
                    t.Rock = new Color(0.36f, 0.38f, 0.35f);
                    t.Accent = new Color(0.86f, 0.92f, 0.82f);
                    t.Fog = new Color(0.17f, 0.19f, 0.165f);
                    t.Background = new Color(0.062f, 0.074f, 0.068f);
                    t.FogStart = 24f; t.FogEnd = 150f;
                },
                Air = new Surrounds.Place { Banks = 50, Thick = 0.42f, Size = 28f, Pale = 0.26f, Tint = 0.04f }
            }
        };

        Material Steel(float how, float rust = 0f) => Solid(t => Color.Lerp(Color.Lerp(t.Rock, new Color(0.4f, 0.42f, 0.48f), 0.45f), Rusty, rust) * how, 0.08f, Surface.Plate, 6f);
        Material Paint(Color c, float how) => Solid(t => Color.Lerp(t.Rock, c, 0.65f) * how, 0.08f, Surface.Plate, 5f);
        void Run(string name, Material m, float x0, float x1, float y0, float y1) =>
            Loft(name, Span * 0.5f, 10, r => new[] { new Vector2(x0, y0), new Vector2(x1, y0), new Vector2(x1, y1), new Vector2(x0, y1), new Vector2(x0, y0) }, new[] { m }, (r, e) => 0, -1f);

        /// <summary>A wagon's three pieces on a node.</summary>
        static void Stock(Transform on, Mesh[] wagon, Material hull, Material iron, Material lamp)
        {
            Part(on, "Hull", wagon[0], hull, Vector3.zero, Vector3.zero, Vector3.one);
            Part(on, "Iron", wagon[1], iron, Vector3.zero, Vector3.zero, Vector3.one);
            Part(on, "Slits", wagon[2], lamp, Vector3.zero, Vector3.zero, Vector3.one);
        }

        // ---------------------------------------------------------------- the Marshalling Yard

        const float Pit = -28.5f, Terrace = -19.5f, Shelf = -8f;

        async void Yards()
        {
            Material ballast = Solid(t => t.Rock * 0.36f, 0.09f, Surface.Rock, 5f), ballast2 = Solid(t => t.Rock * 0.46f, 0.09f, Surface.Rock, 4f), wall = Solid(t => t.Rock * 0.62f, 0.08f, Surface.Stone, 8f);
            Material steel = Steel(0.6f), dark = Steel(0.32f), rail = Solid(t => new Color(0.46f, 0.45f, 0.47f), 0.12f), lamp = Shine(t => Sodium * 1.9f), slit = Shine(t => Sodium * 0.9f);
            Material[] paint = { Paint(new Color(0.24f, 0.27f, 0.23f), 0.75f), Paint(new Color(0.34f, 0.24f, 0.19f), 0.75f), Paint(new Color(0.22f, 0.25f, 0.34f), 0.8f) };
            Material hazard = Solid(t => new Color(0.42f, 0.32f, 0.1f), 0.08f, Surface.Hazard, 2.2f);
            // Ballast in a pit and on two terraces, the walls between them of cut stone.
            float[] x = { -120f, -74f, -46f, -45.2f, -22.4f, -21.6f, 0f, 21.6f, 22.4f, 45.2f, 46f, 74f, 120f }, y = { 20f, Shelf, Shelf, Terrace, Terrace, Pit, Pit, Pit, Terrace, Terrace, Shelf, Shelf, 20f };
            await Slices.Breath;
            Loft("Yard", Span * 0.5f, 10, r => { var o = new Vector2[x.Length]; for (int i = 0; i < o.Length; i++) o[i] = new Vector2(x[i], y[i]); return o; }, new[] { ballast, ballast2, wall }, (r, e) => e == 2 || e == 4 || e == 7 || e == 9 ? 2 : e == 5 || e == 6 ? 0 : 1, 1f);
            await Slices.Breath;
            foreach (float at in new[] { -46.4f, -22.8f, 22.8f, 46.4f }) Run("Coping", steel, at - 0.6f, at + 0.6f, Mathf.Abs(at) > 30f ? Shelf - 0.5f : Terrace - 0.5f, Mathf.Abs(at) > 30f ? Shelf + 0.5f : Terrace + 0.5f);
            float[] track = { -36f, -28.5f, -13.5f, -4.5f, 4.5f, 13.5f, 28.5f, 36f };
            Transform ties = Node("Sleepers", Vector3.zero);
            Put(ties, "Sleepers", dark, s => { foreach (float a in track) for (int j = 0; j < 5; j++) s.Box(new Vector3(a, Level(a) + 0.18f, (j + 0.5f) * 4.4f), new Vector3(4f, 0.34f, 1f)); });
            await Slices.Breath;
            Strew(ties, 22f);
            await Slices.Breath;
            foreach (float a in track) for (int e = -1; e <= 1; e += 2) Run("Rail", rail, a + e * 1.45f - 0.16f, a + e * 1.45f + 0.16f, Level(a) + 0.36f, Level(a) + 0.74f);
            // Trains made up and waiting, and two on the move, one each way.
            var kinds = new[] { Builder.Wagon(0), Builder.Wagon(1), Builder.Wagon(2), Builder.Wagon(3) };
            const int fit = 16;
            for (int a = 0; a < track.Length; a++)
            {
                await Slices.Breath;
                float mul = a == 3 ? 0.55f : a == 4 ? 1.5f : 1f;
                for (int i = 0; i < fit; i++)
                {
                    bool going = mul != 1f;
                    if (going ? i > 8 : Hash(i / 3, a + 40) < 0.34f) continue;
                    // The moving ones have their engine at the end they are going to.
                    int kind = going ? (i == (a == 3 ? 8 : 0) ? 3 : i % 3 == 2 ? 1 : 0) : (a + i / 3) % 3;
                    Transform w = Node("Wagon", Vector3.zero);
                    w.localRotation = Quaternion.Euler(0f, a == 4 ? 180f : 0f, 0f);
                    Stock(w, kinds[kind], paint[(a + i / 3) % 3], dark, slit);
                    Aim(Stream(w, new Vector3(track[a], Level(track[a]) + 0.75f, Back + (i + 0.5f) * Span / fit), default, mul));
                }
            }
            // Cranes astride the lot, what they carry held out over the terraces.
            Mesh legs = Crane(out Mesh crab, out Mesh load, out Mesh floods);
            for (int i = 0; i < 4; i++)
            {
                await Slices.Breath;
                float side = i % 2 * 2f - 1f, over = side * (27f + 5f * Hash(i, 50));
                Transform c = Node("Crane", Vector3.zero);
                Part(c, "Legs", legs, steel, Vector3.zero, Vector3.zero, Vector3.one);
                Part(c, "Floods", floods, lamp, Vector3.zero, Vector3.zero, Vector3.one);
                Part(c, "Crab", crab, dark, new Vector3(over, 0f, 0f), Vector3.zero, Vector3.one);
                Part(c, "Load", load, paint[i % 3], new Vector3(over, i % 3 == 0 ? 0f : -13f, 0f), Vector3.zero, Vector3.one);
                Part(c, "Falls", new Sculpt().With(s => { for (int k = 0; k < 4; k++) s.Beam(new Vector3((k % 2 - 0.5f) * 2f, 30f, (k / 2 - 0.5f) * 5f), new Vector3((k % 2 - 0.5f) * 2f, i % 3 == 0 ? 16.5f : 3.5f, (k / 2 - 0.5f) * 5f), 0.14f); }).Done("crane falls"), dark, new Vector3(over, 0f, 0f), Vector3.zero, Vector3.one);
                for (int k = -1; k <= 1; k += 2) Light(c, new Vector3(k * 42f, 39f, 0f), 0.8f, Sodium, i * 0.25f, 0.5f);
                Stand(c, 0f, 0f, Back + (i + 0.5f) * Span / 4f);
            }
            // Boxes stacked on the shelf, a control tower among them, and lamps on tall poles.
            await Slices.Breath;
            Mesh boxes = Stacks(), tower = Control(out Mesh panes), pole = new Sculpt().With(s => { s.Tube(new[] { new Vector3(0f, 0f, 0f), new Vector3(0f, 26f, 0f) }, new[] { 0.5f, 0.24f }, 8); s.Beam(new Vector3(-2.2f, 26f, 0f), new Vector3(2.2f, 26f, 0f), 0.3f); for (int k = 0; k < 4; k++) s.Box(new Vector3(-1.8f + 1.2f * k, 26.4f, -0.3f), new Vector3(0.9f, 0.7f, 0.5f), Quaternion.Euler(-30f, 0f, 0f)); }).Done("lamp pole"), bulbs = new Sculpt().With(s => { for (int k = 0; k < 4; k++) s.Box(new Vector3(-1.8f + 1.2f * k, 26.2f, -0.62f), new Vector3(0.76f, 0.5f, 0.12f), Quaternion.Euler(-30f, 0f, 0f)); }).Done("pole lamps");
            for (int i = 0; i < 12; i++)
            {
                await Slices.Breath;
                float side = i % 2 * 2f - 1f;
                Transform n = Node("Shelf", Vector3.zero);
                if (i % 6 < 4) { Part(n, "Stack", boxes, paint[i % 3], new Vector3(side * 57f, Shelf, 0f), new Vector3(0f, i % 4 < 2 ? 0f : 180f, 0f), Vector3.one); }
                else { Part(n, "Control", tower, steel, new Vector3(side * 53f, Shelf, 0f), Vector3.zero, Vector3.one); Part(n, "Windows", panes, lamp, new Vector3(side * 53f, Shelf, 0f), Vector3.zero, Vector3.one); }
                Vector3 foot = new Vector3(side * 25.2f, Terrace, 9f);
                Part(n, "Pole", pole, dark, foot, Vector3.zero, Vector3.one);
                Part(n, "Pole Lamps", bulbs, lamp, foot, Vector3.zero, Vector3.one);
                Part(n, "Glow", Look.HaloCard, Look.Halo(Sodium, 0.34f), foot + new Vector3(0f, 26f, -1.4f), Vector3.zero, Vector3.one * 11f);
                Part(n, "Buffer", new Sculpt().With(s => { s.Box(new Vector3(0f, 1.6f, 0f), new Vector3(4.4f, 0.9f, 0.7f)); for (int e = -1; e <= 1; e += 2) s.Beam(new Vector3(e * 1.5f, 0f, 3f), new Vector3(e * 1.5f, 1.8f, 0f), 0.5f).Rod(new Vector3(e * 1.3f, 1.7f, -0.3f), new Vector3(e * 1.3f, 1.7f, -1.3f), 0.45f, 9); }).Done("buffer stop"), hazard, new Vector3(side * 42f, Terrace, -5f), Vector3.zero, Vector3.one);
                Stand(n, 0f, 0f, Back + (i + 0.5f) * Span / 12f);
            }
        }

        static float Level(float x) => Mathf.Abs(x) < 21f ? Pit : Terrace;

        static Mesh Crane(out Mesh crab, out Mesh load, out Mesh floods)
        {
            Sculpt s = new Sculpt(), c = new Sculpt(), b = new Sculpt(), l = new Sculpt();
            for (int k = -1; k <= 1; k += 2)
            {
                for (int e = -1; e <= 1; e += 2)
                {
                    Lattice(s, new Vector3(k * 42f, Terrace + 1.6f, e * 7f), new Vector3(k * 40f, 30f, e * 2.6f), 2f, 2f, 0.5f, 9);
                    s.Box(new Vector3(k * 42f, Terrace + 0.9f, e * 7f), new Vector3(1.8f, 1.6f, 4.4f));
                    Lattice(s, new Vector3(-48f, 32f, e * 3f), new Vector3(48f, 32f, e * 3f), 1.6f, 4f, 0.5f, 22);
                }
                s.Beam(new Vector3(k * 41.7f, Terrace + 12f, -5.6f), new Vector3(k * 41.7f, Terrace + 12f, 5.6f), 0.8f).Beam(new Vector3(k * 40.6f, 12f, -4.2f), new Vector3(k * 40.6f, 12f, 4.2f), 0.7f);
                s.Beam(new Vector3(k * 40.5f, 34f, 0f), new Vector3(k * 42f, 39f, 0f), 0.6f).Beam(new Vector3(k * 42f, 38.6f, 0f), new Vector3(k * 16f, 34.4f, 0f), 0.36f);
            }
            for (int i = 0; i < 8; i++) l.Box(new Vector3((i - 3.5f) * 10.5f, 29.5f, -3.4f), new Vector3(2f, 0.45f, 0.9f), Quaternion.Euler(-22f, 0f, 0f));
            c.Box(new Vector3(0f, 35.2f, 0f), new Vector3(6f, 2.2f, 7.4f)).Box(new Vector3(3.6f, 28f, -2.6f), new Vector3(2.4f, 2.6f, 2.4f)).Rod(new Vector3(-1.8f, 36.8f, 0f), new Vector3(1.8f, 36.8f, 0f), 1.1f, 12);
            b.Box(new Vector3(0f, 14f, 0f), new Vector3(3.4f, 3.4f, 9f)).Box(new Vector3(0f, 16.2f, 0f), new Vector3(2.8f, 0.6f, 6f));
            for (int i = 0; i < 5; i++) for (int e = -1; e <= 1; e += 2) b.Box(new Vector3(e * 1.78f, 14f, (i - 2f) * 1.9f), new Vector3(0.22f, 3.3f, 0.5f));
            crab = c.Done("crane crab"); load = b.Done("crane load"); floods = l.Done("crane floods");
            return s.Done("crane");
        }

        static Mesh Stacks() => new Sculpt().With(s =>
        {
            for (int c = 0; c < 4; c++) for (int d = 0; d < 2; d++)
            {
                int high = 1 + (int)(3.6f * Hash(c, d + 60));
                for (int h = 0; h < high; h++)
                {
                    var at = new Vector3((c - 1.5f) * 4.1f + 0.3f * Hash(h, c), 1.75f + 3.55f * h, (d - 0.5f) * 10.4f + 0.6f * Hash(h, c + d));
                    s.Box(at, new Vector3(3.4f, 3.4f, 9f));
                    for (int e = -1; e <= 1; e += 2) for (int i = 0; i < 4; i++) s.Box(at + new Vector3(e * 1.78f, 0f, (i - 1.5f) * 2.3f), new Vector3(0.2f, 3f, 0.6f));
                    s.Box(at + new Vector3(0f, 0f, -4.6f), new Vector3(2.6f, 2.7f, 0.22f));
                }
            }
        }).Done("stacks");

        static Mesh Control(out Mesh panes)
        {
            Sculpt s = new Sculpt(), p = new Sculpt();
            s.Pier(Vector3.zero, new[] { new Vector3(0f, 4.4f, 4.4f), new Vector3(2f, 4.4f, 4.4f), new Vector3(2f, 2.4f, 2.4f), new Vector3(23f, 1.9f, 1.9f), new Vector3(25.5f, 5f, 5f), new Vector3(26.4f, 5.2f, 5.2f), new Vector3(26.4f, 4.3f, 4.3f), new Vector3(30f, 4.9f, 4.9f), new Vector3(30f, 5.8f, 5.8f), new Vector3(31f, 5.6f, 5.6f) }, 1.4f, Quaternion.identity);
            s.Beam(new Vector3(1.4f, 31f, 0f), new Vector3(1.4f, 40f, 0f), 0.3f).Lathe(new[] { new Vector2(0f, 0f), new Vector2(1.6f, 0.5f), new Vector2(2.3f, 1.4f) }, 12, new Vector3(-1.6f, 32.4f, 0f), Quaternion.Euler(-60f, 0f, 0f));
            for (int f = 0; f < 4; f++) { Quaternion q = Quaternion.Euler(0f, f * 90f, 0f); for (int i = 0; i < 4; i++) p.Box(q * new Vector3((i - 1.5f) * 1.5f, 28.2f, -4.72f), new Vector3(1.2f, 2.3f, 0.12f), q * Quaternion.Euler(9.5f, 0f, 0f)); for (int i = 0; i < 3; i++) p.Box(q * new Vector3(0f, 6f + 5.5f * i, -2.42f), new Vector3(0.7f, 1f, 0.14f), q); }
            panes = p.Done("control panes");
            return s.Done("control tower");
        }

        Material[] Tones(Func<Theme, Color> lit) => new[]
        {
            Distant(t => Color.Lerp(t.Background, t.Fog, 0.5f)), Distant(t => Color.Lerp(t.Fog, lit(t), 0.13f)), Distant(t => Color.Lerp(t.Fog, lit(t), 0.3f)),
            Distant(t => Color.Lerp(t.Fog, lit(t), 0.52f)), Distant(t => Color.Lerp(t.Fog, lit(t), 0.8f))
        };

        /// <summary>The sheds the yard empties into: three great roofs side by side, lit through their end glass, trains standing in the light.</summary>
        Transform Depot()
        {
            Transform end = Node("The Depot", Vector3.zero);
            Material[] tone = Tones(t => Color.Lerp(t.Rock, Sodium, 0.45f));
            Sculpt s = new Sculpt(), g = new Sculpt(), dim = new Sculpt(), trains = new Sculpt();
            (float x, float r)[] sheds = { (-54f, 23f), (0f, 30f), (54f, 23f) };
            const float foot = -26f;
            foreach ((float x, float r) in sheds)
            {
                const int n = 20;
                Vector3 On(int i, float at, float z) { float a = Mathf.PI * i / n; return new Vector3(x + Mathf.Cos(a) * at, foot + 6f + Mathf.Sin(a) * at, z); }
                for (int i = 0; i < n; i++)
                {
                    s.Face(On(i, r, 0f), On(i + 1, r, 0f), On(i + 1, r + 4f, 0f), On(i, r + 4f, 0f), Vector3.back);
                    s.Face(On(i, r + 4f, 0f), On(i + 1, r + 4f, 0f), On(i + 1, r + 4f, 30f), On(i, r + 4f, 30f), On(i, 1f, 0f) - new Vector3(x, foot + 6f, 0f));
                    if (i % 2 == 0) s.Beam(On(i, r + 4.4f, -0.6f), On(i, r - 1f, -0.6f), 1f);
                }
                // The end glass: panes between bars, open below for the tracks, some panes dark.
                int across = (int)(r / 3.4f);
                for (int cx = -across; cx <= across; cx++) for (int cy = 0; cy < 9; cy++)
                {
                    float px = cx * 3.2f, py = 9f + cy * 3.4f;
                    if (new Vector2(Mathf.Abs(px) + 1.5f, py - 6f + 1.6f).magnitude > r) continue;
                    (Hash(cx + cy * 9, (int)r) < 0.3f ? dim : g).Box(new Vector3(x + px, foot + py, 4f), new Vector3(2.7f, 2.9f, 0.3f));
                }
                for (int k = -2; k <= 2; k++) { s.Box(new Vector3(x + k * r * 0.38f, foot + 3f, 1f), new Vector3(1.6f, 9f, 3f)); }
                s.Box(new Vector3(x, foot + 7.2f, 0.6f), new Vector3(r * 2f, 1.4f, 2.4f));
                for (int k = 0; k < 4; k++) { float tx = x + (k - 1.5f) * r * 0.38f; g.Box(new Vector3(tx, foot + 3f, 5f), new Vector3(r * 0.3f, 6.6f, 0.3f)); if (k % 2 == 0) trains.Pier(new Vector3(tx, foot, -1.4f), new[] { new Vector3(0f, 2.2f, 2f), new Vector3(2.4f, 2.6f, 2f), new Vector3(4.6f, 1.9f, 1.6f) }, 0.7f, Quaternion.identity); }
            }
            // Its clock tower, and the ground it stands on.
            s.Pier(new Vector3(29f, foot, -3f), new[] { new Vector3(-6f, 5f, 4f), new Vector3(48f, 4.4f, 3.6f), new Vector3(48f, 5.4f, 4.6f), new Vector3(50f, 5.4f, 4.6f), new Vector3(50f, 4.8f, 4f), new Vector3(62f, 4.6f, 3.8f), new Vector3(62f, 5.8f, 5f), new Vector3(64f, 5.8f, 5f), new Vector3(72f, 0.6f, 0.6f) }, 1.2f, Quaternion.identity);
            g.Tube(new[] { new Vector3(29f, foot + 56f, -7.4f), new Vector3(29f, foot + 56f, -7f) }, new[] { 3.3f, 3.3f }, 22);
            trains.Beam(new Vector3(29f, foot + 56f, -7.8f), new Vector3(29f, foot + 58.6f, -7.8f), 0.4f).Beam(new Vector3(29f, foot + 56f, -7.8f), new Vector3(30.7f, foot + 55.2f, -7.8f), 0.5f);
            s.Box(new Vector3(0f, foot - 8f, 6f), new Vector3(280f, 16f, 8f));
            Relief(end, s.Done("sheds"), tone, new Vector3(-0.3f, 0.7f, -0.6f));
            MeshKit.Child(end, "Glass", g.Done("shed glass"), Distant(t => Sodium * 1.15f), Vector3.zero, Vector3.zero);
            MeshKit.Child(end, "Dim Glass", dim.Done("dim glass"), Distant(t => Color.Lerp(t.Fog, Sodium, 0.35f)), Vector3.zero, Vector3.zero);
            MeshKit.Child(end, "Trains", trains.Done("shed trains"), tone[0], Vector3.zero, Vector3.zero);
            Veil air = Before(end);
            foreach ((float x, float r) in sheds) air.Glow(new Vector3(x, foot + r * 0.5f, -9f), new Vector3(r * 3.6f, r * 2.4f, 1f), t => Sodium * 0.17f);
            return end;
        }

        // ---------------------------------------------------------------- the blast lock

        /// <summary>An eight-sided frame that can be shut against a blast, its leaves drawn back all round on their rams.</summary>
        async void BlastLock()
        {
            Transform g = Node("Blast Lock", Vector3.zero);
            Material body = Steel(0.48f), dark = Steel(0.28f), leaf = Paint(new Color(0.3f, 0.32f, 0.36f), 0.85f), hazard = Solid(t => new Color(0.46f, 0.35f, 0.1f), 0.1f, Surface.Hazard, 2.6f);
            float Eight(float a, float flat) => flat / Mathf.Cos(Mathf.Repeat(a + Mathf.PI / 8f, Mathf.PI / 4f) - Mathf.PI / 8f);
            await Slices.Breath;
            Mesh[] m = Bore((a, u) => Eight(a, u < 0.3f ? 17f : u < 0.7f ? 15.6f : 16.6f), a => Eight(a, 47f), 0f, 15f, 64, 0f, 2, (a, r, face) => face == 0 ? 1 : 0);
            await Slices.Breath;
            for (int i = 0; i < 2; i++) if (m[i] != null) Part(g, "Frame", m[i], i == 0 ? body : dark, Vector3.zero, Vector3.zero, Vector3.one);
            Part(g, "Frame Edge", Builder.Rim(a => Eight(a, 47f), 0f, 15f, 64), dark, Vector3.zero, Vector3.zero, Vector3.one);
            Quaternion Way(int i) => Quaternion.Euler(0f, 0f, i * 45f - 90f);
            Put(g, "Leaves", leaf, s =>
            {
                // Each a wedge of plates, thickest at its heel, its point just clear of the way.
                for (int i = 0; i < 8; i++)
                {
                    Quaternion q = Way(i);
                    s.Pier(new Vector3(0f, 0f, -2.6f), new[] { new Vector3(17.6f, 3.2f, 1.1f), new Vector3(23f, 5.6f, 1.7f), new Vector3(23f, 6f, 2.1f), new Vector3(32f, 9.4f, 2.4f), new Vector3(35f, 9f, 2f) }, 0.9f, q);
                    for (int k = -1; k <= 1; k += 2) s.Box(q * new Vector3(k * 3.4f, 28f, -5.2f), new Vector3(1.2f, 9f, 0.8f), q * Quaternion.Euler(0f, 0f, k * -11f));
                }
            });
            Put(g, "Rams", dark, s =>
            {
                for (int i = 0; i < 8; i++)
                {
                    Quaternion q = Way(i);
                    for (int k = -1; k <= 1; k += 2) s.Rod(q * new Vector3(k * 1.5f, 33f, -4.6f), q * new Vector3(k * 1.5f, 44f, -4.6f), 1f, 10).Rod(q * new Vector3(k * 1.5f, 25f, -5f), q * new Vector3(k * 1.5f, 34f, -4.6f), 0.5f, 8);
                    s.Box(q * new Vector3(0f, 43.6f, -3f), new Vector3(8f, 4f, 6f), q);
                    // Ribs of the frame between the leaves.
                    Quaternion h = Quaternion.Euler(0f, 0f, i * 45f - 67.5f);
                    s.Beam(h * new Vector3(0f, 20.4f, -1.4f), h * new Vector3(0f, 50f, -1.4f), 2.6f);
                }
            });
            Put(g, "Edge Marks", hazard, s => { for (int i = 0; i < 8; i++) { Quaternion q = Way(i); s.Box(q * new Vector3(0f, 17.7f, -0.8f), new Vector3(13.6f, 1f, 1.5f), q); } });
            Put(g, "Lamps", Shine(t => Go * 1.7f), s => { for (int i = 0; i < 8; i++) { Quaternion h = Quaternion.Euler(0f, 0f, i * 45f - 67.5f); s.Box(h * new Vector3(0f, 21.5f, -3f), new Vector3(0.8f, 2.4f, 0.5f), h); } });
            await Slices.Breath;
            Portal(g);
        }

        // ---------------------------------------------------------------- the Screw

        const float Pitch = Span * 0.5f, Bed = 27f, Cage = 38f;
        readonly List<(Item It, int Strand)> rolling = new List<(Item, int)>();
        Item mark;      // a bracket of the first track: where the screw has got to

        static float Turn(float z) => (z - Back) / Pitch * Tunnel.TwoPi;

        async void Screw()
        {
            Material steel = Steel(0.66f), dark = Steel(0.36f), bed = Steel(0.46f), rail = Solid(t => new Color(0.5f, 0.52f, 0.6f), 0.14f), lamp = Shine(t => Cold * 1.8f), green = Shine(t => Go * 1.8f), slit = Shine(t => Cold * 1.1f);
            Vector2[] Box(float r0, float r1, float z0, float z1) => new[] { new Vector2(r0, z0), new Vector2(r1, z0), new Vector2(r1, z1), new Vector2(r0, z1) };
            await Slices.Breath;
            void Wind(string name, Material m, Vector2[] section)
            {
                for (int k = 0; k < 2; k++)
                {
                    Mesh coil = Coil(section, Pitch, 1f, 36, Span + Pitch + 12f);
                    // The second track is the first turned half round.
                    if (k == 1) { Vector3[] v = coil.vertices, n = coil.normals; for (int i = 0; i < v.Length; i++) { v[i].x = -v[i].x; v[i].y = -v[i].y; n[i].x = -n[i].x; n[i].y = -n[i].y; } coil.vertices = v; coil.normals = n; }
                    Lay(name, coil, m, Pitch);
                }
            }
            Wind("Track Bed", bed, Box(Bed, Bed + 1.1f, -4.6f, 4.6f));
            await Slices.Breath;
            foreach (float e in new[] { -4.6f, 4.6f }) Wind("Girder", dark, Box(Bed - 0.7f, Bed + 2.6f, e - 0.45f, e + 0.45f));
            await Slices.Breath;
            foreach (float e in new[] { -1.75f, 1.75f }) Wind("Rail", rail, Box(Bed - 0.36f, Bed + 0.1f, e - 0.19f, e + 0.19f));
            // The cage: eight long girders, hoops of lattice round them, feet down to the valley.
            for (int c = 0; c < 8; c++)
            {
                await Slices.Breath;
                Vector2 at = (Vector2)Around(c * Mathf.PI / 4f, Cage, 0f);
                Loft("Long Girder", Pitch, 10, r => { var o = new Vector2[5]; for (int i = 0; i < 5; i++) { float a = (i + c * 0.5f + 0.5f) * Mathf.PI * 0.5f; o[i] = at + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 1.5f; } return o; }, new[] { dark }, (r, e) => 0, -1f);
            }
            await Slices.Breath;
            Mesh hoop = new Sculpt().With(s =>
            {
                for (int c = 0; c < 8; c++) Lattice(s, Around(c * Mathf.PI / 4f, Cage, 0f), Around((c + 1) * Mathf.PI / 4f, Cage, 0f), 2.4f, 2.4f, 0.55f, 6);
                foreach (float x in new[] { -26.9f, 26.9f }) { Lattice(s, new Vector3(x, -26.9f, 0f), new Vector3(x * 1.5f, -64f, 0f), 4f, 4f, 0.8f, 5); }
                Lattice(s, new Vector3(0f, -Cage, 0f), new Vector3(0f, -64f, 0f), 4f, 4f, 0.8f, 4);
            }).Done("cage hoop");
            for (int i = 0; i < 8; i++)
            {
                await Slices.Breath;
                Transform h = Node("Cage", Vector3.zero);
                Part(h, "Hoop", hoop, i % 3 == 0 ? dark : steel, Vector3.zero, Vector3.zero, Vector3.one);
                for (int c = 1; c < 8; c += 2) Light(h, Around(c * Mathf.PI / 4f, Cage - 2.6f, -1.6f), 0.7f, Cold, i * 0.125f, 0.6f);
                Stand(h, 0f, 0f, Back + (i + 0.25f) * Span / 8f);
            }
            // Where each eighth of a turn is hung from the cage: a bracket, its walkway, its lamp. x runs outward, z along the lane.
            await Slices.Breath;
            Mesh bracket = new Sculpt().With(s =>
            {
                for (int e = -1; e <= 1; e += 2)
                {
                    s.Beam(new Vector3(Bed + 1.6f, 0f, e * 4.6f), new Vector3(Cage - 0.8f, 0f, e * 1f), 1f).Beam(new Vector3(Bed + 1.6f, e * -5f, e * 4.6f), new Vector3(Cage - 0.8f, 0f, 0f), 0.6f);
                    s.Beam(new Vector3(Bed - 0.6f, e * 0.6f, e * 5f), new Vector3(Bed - 3.4f, e * 0.6f, e * 5f), 0.26f);
                }
                s.Box(new Vector3(Bed + 1.9f, 0f, 0f), new Vector3(1.4f, 1.8f, 9.6f)).Box(new Vector3(Bed + 5f, 0f, 0f), new Vector3(3f, 3.4f, 2.6f));
            }).Done("track bracket"), lens = new Sculpt().Box(new Vector3(Bed - 3.3f, 0.6f, 5f), new Vector3(0.5f, 0.8f, 0.8f)).Box(new Vector3(Bed - 3.3f, -0.6f, -5f), new Vector3(0.5f, 0.8f, 0.8f)).Done("track lamp");
            await Slices.Breath;
            for (int k = 0; k < 2; k++)
                for (int i = 0; i < 16; i++)
                {
                    float z = Back + (i + 1) * Pitch / 8f;
                    Transform b = Node("Bracket", Vector3.zero);
                    b.localRotation = Quaternion.Euler(0f, 0f, Turn(z) * Mathf.Rad2Deg + k * 180f);
                    Part(b, "Bracket", bracket, steel, Vector3.zero, Vector3.zero, Vector3.one);
                    Part(b, "Lamp", lens, i % 4 == 1 ? green : lamp, Vector3.zero, Vector3.zero, Vector3.one);
                    Item it = Stand(b, 0f, 0f, z);
                    if (k == 0 && i == 7) mark = it;
                }
            // Trains on both, one drawing ahead of you and one coming back empty.
            Material[] paint = { Paint(new Color(0.23f, 0.24f, 0.33f), 0.8f), Paint(new Color(0.33f, 0.26f, 0.24f), 0.8f) };
            var kinds = new[] { Builder.Wagon(0), Builder.Wagon(1), Builder.Wagon(2), Builder.Wagon(3) };
            float round = Tunnel.TwoPi * Bed, step = (Builder.WagonLong + 0.5f) * Pitch / Mathf.Sqrt(round * round + Pitch * Pitch);
            await Slices.Breath;
            for (int k = 0; k < 2; k++)
                for (int train = 0; train < 2; train++)
                    for (int i = 0; i < 9; i++)
                    {
                        Transform w = Node("Rolling Stock", Vector3.zero);
                        Stock(w, kinds[i == (k == 0 ? 8 : 0) ? 3 : (i + train) % 4 == 2 ? 1 : k == 1 && i % 3 == 0 ? 2 : 0], paint[(i / 2 + train) % 2], dark, slit);
                        rolling.Add((Stream(w, new Vector3(0f, 0f, Back + train * Span * 0.5f + 8f + i * step), default, k == 0 ? 0.62f : 1.4f), k));
                    }
        }

        protected override void Moving(float dt)
        {
            if (mark == null) return;
            foreach (var r in rolling)
            {
                // The screw is a whole number of turns in a Span, so going round to the far end changes nothing.
                float z = r.It.Pos.z, a = Turn(Back + 8f * Pitch / 8f) + (z - mark.Pos.z) / Pitch * Tunnel.TwoPi + r.Strand * Mathf.PI, c = Mathf.Cos(a), s = Mathf.Sin(a);
                r.It.Pos.x = c * (Bed - 0.3f);
                r.It.Pos.y = s * (Bed - 0.3f);
                float w = Bed * Tunnel.TwoPi / Pitch;
                Vector3 along = new Vector3(-s * w, c * w, 1f);
                if (r.Strand == 1) along = -along;
                r.It.T.localRotation = Quaternion.LookRotation(Heading(z)) * Quaternion.LookRotation(along, new Vector3(-c, -s, 0f));
            }
        }

        /// <summary>Where the line climbs out of the valley: a mountain with a viaduct wound up it, five times round, lit trains on every turn.</summary>
        Transform SpiralMountain()
        {
            Transform end = Node("The Spiral Mountain", Vector3.zero);
            Material[] rock = Tones(t => Color.Lerp(t.Rock, new Color(0.55f, 0.6f, 0.85f), 0.25f) * 0.8f), stone = Tones(t => Color.Lerp(t.Rock, Cold, 0.5f));
            var sun = new Vector3(-0.7f, 0.5f, -0.5f);
            const float foot = -50f, top = 62f;
            Vector3 mid = new Vector3(6f, 0f, 34f);
            float Wide(float u) => Mathf.Lerp(66f, 13f, Mathf.Pow(u, 0.8f));
            var peak = new MeshKit();
            const int rows = 22, round = 40;
            Vector3 Skin(int r, int c)
            {
                float u = r / (float)rows, a = (c % round) * Tunnel.TwoPi / round, rough = 1f + 0.1f * Mathf.Sin(a * 5f + u * 3f) + 0.09f * (Hash(c % round, r + 70) - 0.5f) - 0.05f * Mathf.Sin(u * 30f);
                float w = r == rows ? 2f : Wide(u) * 0.86f * rough;
                return mid + new Vector3(Mathf.Cos(a) * w, Mathf.Lerp(foot, top + 16f, u), Mathf.Sin(a) * w * 0.5f);
            }
            for (int r = 0; r < rows; r++) for (int c = 0; c < round; c++) peak.Quad(Skin(r, c), Skin(r, c + 1), Skin(r + 1, c + 1), Skin(r + 1, c), Skin(r, c) - mid - new Vector3(0f, Skin(r, c).y - 14f, 0f));
            Relief(end, peak.Build("mountain"), rock, sun);
            Sculpt s = new Sculpt(), l = new Sculpt();
            const int steps = 170;
            Vector3 On(int i) { float u = i / (float)steps, a = u * Tunnel.TwoPi * 5f - 0.6f, w = Wide(u) + 3.5f; return mid + new Vector3(Mathf.Cos(a) * w, Mathf.Lerp(foot + 8f, top, u), Mathf.Sin(a) * w * 0.5f); }
            for (int i = 0; i < steps; i++)
            {
                Vector3 p = On(i), q = On(i + 1);
                if ((p.z + q.z) * 0.5f > mid.z + 6f) continue;      // round the back
                s.Beam(p, q, 2.2f);
                s.Beam(p, new Vector3(Mathf.Lerp(p.x, mid.x, 0.06f), p.y - 9f, p.z + 1.4f), 1.1f);
                if (i % 2 == 0) s.Beam(Vector3.Lerp(p, q, 0.5f) + Vector3.down * 2f, p + new Vector3(0f, -4.4f, 0.4f), 0.7f);
                if (i % 34 < 13) l.Box((p + q) * 0.5f + new Vector3(0f, 2.1f, -0.6f), new Vector3(2.2f, 0.8f, 0.5f));
            }
            Relief(end, s.Done("spiral viaduct"), stone, sun);
            MeshKit.Child(end, "Trains", l.Done("spiral trains"), Distant(t => new Color(1f, 0.84f, 0.56f) * 1.5f), Vector3.zero, Vector3.zero);
            Veil air = Before(end);
            air.Glow(new Vector3(-34f, 30f, 66f), new Vector3(190f, 120f, 1f), t => Color.Lerp(t.Fog, Cold, 0.2f) * 0.5f);
            for (int i = 0; i < 5; i++) air.Cloud(Look.CloudCard(i), false, new Vector3(-64f + 32f * i, -36f + 5f * Mathf.Sin(i * 2.3f), -6f - i), new Vector3(36f, 15f, 1f), t => { Color c = t.Fog * 1.15f; c.a = 0.6f; return c; });
            return end;
        }

        // ---------------------------------------------------------------- the throat

        /// <summary>The last tunnel, its lining squeezed out of true, with everything that ran in behind it jammed round the outside.</summary>
        async void Throat()
        {
            Transform g = Node("Throat", Vector3.zero);
            Material lining = Solid(t => t.Rock * 0.62f, 0.08f, Surface.Plate, 7f), inside = Solid(t => t.Rock * 0.4f, 0.08f, Surface.Plate, 5f), dark = Steel(0.3f), rust = Steel(0.6f, 0.7f), slit = Shine(t => t.Accent * 0.7f);
            float In(float a, float u) => 15.3f + 0.5f * Mathf.Sin(a * 3f + 1f) * u;
            float Out(float a) => 20.4f + 0.7f * Mathf.Sin(a * 2f);
            await Slices.Breath;
            Mesh[] m = Bore(In, Out, -4f, 24f, 48, 0f, 2, (a, r, face) => face == 0 ? 1 : 0);
            await Slices.Breath;
            for (int i = 0; i < 2; i++) if (m[i] != null) Part(g, "Lining", m[i], i == 0 ? lining : inside, Vector3.zero, Vector3.zero, Vector3.one);
            Part(g, "Lining Back", Builder.Rim(Out, -4f, 24f, 48), lining, Vector3.zero, Vector3.zero, Vector3.one);
            Put(g, "Lining Ribs", dark, s =>
            {
                for (int z = 0; z < 4; z++) for (int i = 0; i < 16; i++) { float a = (i + 0.5f) * Tunnel.TwoPi / 16f; s.Box(Around(a, 21.2f, -2.6f + z * 8f), new Vector3(1.6f, 8.6f, 1.6f), Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg)); }
                for (int i = 0; i < 24; i++) { float a = i * Tunnel.TwoPi / 24f; s.Box(Around(a, 17.9f, -4.5f), new Vector3(3.2f, 0.7f, 1.1f), Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg)); }
            });
            // Hulls driven in on one another, their noses toward you, three deep.
            Transform jam = Joint(g, Vector3.zero);
            Material[] paint = { rust, Paint(new Color(0.25f, 0.27f, 0.24f), 0.8f), Paint(new Color(0.24f, 0.24f, 0.3f), 0.8f) };
            var kinds = new[] { Builder.Wagon(0, false), Builder.Wagon(1, false) };
            for (int i = 0; i < 38; i++)
            {
                await Slices.Breath;
                int ring = i < 11 ? 0 : i < 24 ? 1 : 2, n = ring == 0 ? 11 : ring == 1 ? 13 : 14;
                float a = (i + 0.3f * Hash(i, 80)) * Tunnel.TwoPi / n + ring * 0.3f, r = 28f + ring * 9.5f + 1.6f * Hash(i, 81);
                Transform w = Joint(jam, Around(a, r, 4f + 5f * Hash(i, 82) + ring * 2f));
                // Leaning away from the way at their near ends, so that none reaches in over it.
                w.localRotation = Quaternion.LookRotation(Around(a, 0.42f + 0.3f * Hash(i, 83), -1f), Around(a + 0.6f * (Hash(i, 84) - 0.5f), 1f, 0f));
                w.localScale = Vector3.one * (1.25f + 0.25f * Hash(i, 85));
                Stock(w, kinds[i % 4 == 3 ? 1 : 0], paint[i % 3], dark, slit);
            }
            await Slices.Breath;
            Weld(jam);
            Put(g, "Torn Rails", rust, s =>
            {
                for (int i = 0; i < 12; i++) { float a = i * Tunnel.TwoPi / 12f + 0.2f; s.Tube(new[] { Around(a, 22.5f, -3f), Around(a, 23f, -11f), Around(a + 0.1f, 26f + 3f * Hash(i, 86), -16f - 3f * Hash(i, 87)), Around(a + 0.16f, 33f, -17f) }, new[] { 0.3f, 0.3f, 0.26f, 0.14f }, 5); }
            });
            Put(g, "Lamps", Shine(t => new Color(0.95f, 1f, 0.86f) * 1.7f), s => { for (int i = 0; i < 6; i++) { float a = (i + 0.5f) * Tunnel.TwoPi / 6f; s.Box(Around(a, 18f, -5.2f), new Vector3(0.7f, 2f, 0.4f), Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg)); } });
            await Slices.Breath;
            Portal(g);
        }

        // ---------------------------------------------------------------- the Last Halt

        async void LastHalt()
        {
            Material ash = Solid(t => t.Rock * 0.6f, 0.1f, Surface.Sand, 12f), ash2 = Solid(t => t.Rock * 0.74f, 0.1f, Surface.Sand, 9f), dark = Steel(0.3f, 0.2f), rust = Steel(0.6f, 0.75f), steel = Steel(0.5f), rail = Steel(0.7f, 0.4f), slit = Shine(t => t.Accent * 0.55f), lit = Shine(t => t.Accent * 1.9f);
            Material[] paint = { rust, Paint(new Color(0.27f, 0.29f, 0.25f), 0.85f), Paint(new Color(0.25f, 0.25f, 0.31f), 0.85f), Paint(new Color(0.36f, 0.27f, 0.2f), 0.8f) };
            // Ash has drifted over the tracks and half way up the wrecks.
            const int rows = 22;
            await Slices.Breath;
            Length[] ground = Loft("Ash", Span * 0.5f, rows, r =>
            {
                float u = r * Tunnel.TwoPi / rows;
                var o = new Vector2[19];
                for (int i = 0; i < 19; i++)
                {
                    float x = (i - 9f) * 6.6f, far = Mathf.Abs(x);
                    o[i] = new Vector2(x + 1.2f * Mathf.Sin(u * 2f + i), -26.6f + 13f * Ease(17f, 52f, far) + (0.9f * Mathf.Sin(u * 3f + i * 0.9f) + 0.6f * Mathf.Sin(u * 5f - i * 0.6f)) * (far < 12f ? 0.5f : 1f));
                }
                return o;
            }, new[] { ash, ash2 }, (r, e) => e % 4 == 1 ? 1 : 0, 1f);
            await Slices.Breath;
            Smooth(Array.ConvertAll(ground, l => l.Mesh));
            await Slices.Breath;
            for (int e = -1; e <= 1; e += 2) for (int k = -1; k <= 1; k += 2) Run("Rail", rail, k * 5f + e * 1.45f - 0.17f, k * 5f + e * 1.45f + 0.17f, -26.4f, -25.4f);

            // Four heaps, each some of a dozen trains that telescoped; every place in the two ridges is one of them, turned about.
            var kinds = new[] { Builder.Wagon(0, false), Builder.Wagon(1, false), Builder.Wagon(2, false), Builder.Wagon(3, false) };
            const int heaps = 4, along = 10;
            var made = new List<KeyValuePair<Mesh, Material>>[heaps];
            // By tier: how high, how near the lane its middles may come, how many.
            (float y, float x, int n)[] tier = { (-23.5f, 21f, 3), (-15f, 30f, 3), (-7f, 32.5f, 3), (1f, 36f, 2), (9f, 41f, 2) };
            for (int h = 0; h < heaps; h++)
            {
                await Slices.Breath;
                Transform t = Node("Heap", Vector3.zero);
                int at = 0;
                foreach ((float y, float x, int n) in tier)
                    for (int i = 0; i < n; i++, at++)
                    {
                        int id = h * 20 + at;
                        Transform w = Joint(t, new Vector3(x + 7.5f * i + 3f * Hash(id, 90), y + 2f * (Hash(id, 91) - 0.5f), 17f * (Hash(id, 92) - 0.5f)));
                        w.localRotation = Quaternion.Euler(64f * (Hash(id, 93) - 0.5f), 180f * (id % 2) + 62f * (Hash(id, 94) - 0.5f), 90f * (Hash(id, 95) - 0.5f));
                        w.localScale = Vector3.one * 1.12f;
                        Stock(w, kinds[at % 5 == 3 ? 1 : at % 7 == 5 ? 2 : at == 6 ? 3 : 0], paint[(id * 3 + h) % 4], dark, slit);
                    }
                Weld(t);
                made[h] = new List<KeyValuePair<Mesh, Material>>();
                foreach (MeshFilter f in t.GetComponentsInChildren<MeshFilter>()) made[h].Add(new KeyValuePair<Mesh, Material>(f.sharedMesh, f.GetComponent<MeshRenderer>().sharedMaterial));
                DestroyImmediate(t.gameObject);
            }
            for (int i = 0; i < along * 2; i++)
            {
                await Slices.Breath;
                bool left = i % 2 == 1;
                Transform n = Node("Wrecked Trains", Vector3.zero), t = Joint(n, Vector3.zero);
                t.localRotation = Quaternion.Euler(0f, left ? 180f : 0f, 0f);
                foreach (var kv in made[(i / 2 * 3 + (left ? 1 : 0)) % heaps]) Part(t, "Heap", kv.Key, kv.Value, Vector3.zero, Vector3.zero, Vector3.one);
                Stand(n, 0f, 0f, Back + (i / 2 + (left ? 0.75f : 0.25f)) * Span / along);
            }
            // Hulls that were thrown up on end, with rails torn up round them like wire.
            for (int i = 0; i < 6; i++)
            {
                await Slices.Breath;
                float side = i % 2 * 2f - 1f;
                Transform n = Node("Hull On End", Vector3.zero), w = Joint(n, new Vector3(side * (33f + 4f * Hash(i, 100)), -2f, 0f));
                w.localRotation = Quaternion.Euler(-78f + 16f * Hash(i, 101), side * 40f, 12f * side);
                w.localScale = Vector3.one * 1.9f;
                Stock(w, kinds[i % 3 == 1 ? 1 : 3], paint[i % 4], dark, i % 3 == 0 ? lit : slit);
                if (i % 3 == 0) Part(n, "Head Lamp", Look.HaloCard, Look.Halo(new Color(0.9f, 0.96f, 0.86f), 0.4f), w.localPosition + new Vector3(-side * 3f, 13f, -4f), Vector3.zero, Vector3.one * 15f);
                Put(n, "Torn Rails", rail, s =>
                {
                    for (int k = 0; k < 4; k++)
                    {
                        float x = side * (18.5f + 2.4f * k), z = 5f * (k - 1.5f);
                        s.Tube(new[] { new Vector3(x - side * 5f, -26f, z - 9f), new Vector3(x, -24.6f, z - 3f), new Vector3(x + side * 3.6f, -17f, z), new Vector3(x + side * 6.4f, -6f - 5f * Hash(i, k + 102), z + 2f), new Vector3(x + side * 5.4f, 1f - 5f * Hash(i, k + 102), z + 4.5f) }, new[] { 0.3f, 0.3f, 0.28f, 0.26f, 0.2f }, 5);
                    }
                });
                Stand(n, 0f, 0f, Back + (i + 0.5f) * Span / 6f);
            }
            // The wires' gantries still reach over it all, pushed out of line.
            await Slices.Breath;
            Mesh gantry = new Sculpt().With(s =>
            {
                Lattice(s, new Vector3(-54f, -18f, 0f), new Vector3(-50f, 31f, 0f), 2.4f, 2.4f, 0.5f, 10);
                Lattice(s, new Vector3(-51f, 30f, 0f), new Vector3(47f, 34f, 0f), 2.4f, 3f, 0.5f, 20);
                Lattice(s, new Vector3(58f, -18f, 0f), new Vector3(47f, 34f, 0f), 2.4f, 2.4f, 0.5f, 10);
                for (int k = 0; k < 6; k++) { float x = -34f + 13.6f * k; s.Beam(new Vector3(x, 31f, 0f), new Vector3(x, 26.4f, 0f), 0.4f).Beam(new Vector3(x - 1.4f, 26.6f, 0f), new Vector3(x + 1.4f, 26.6f, 0f), 0.24f); }
                for (int k = 0; k < 3; k++) s.Tube(new[] { new Vector3(-27f + 26f * k, 26.4f, 0f), new Vector3(-27f + 26.4f * k, 25f, 6f), new Vector3(-25f + 25.5f * k, 25.6f, 13f), new Vector3(-22f + 24f * k, 28f, 17f) }, new[] { 0.14f, 0.13f, 0.12f, 0.05f }, 4);
            }).Done("wire gantry");
            for (int i = 0; i < 5; i++)
            {
                await Slices.Breath;
                Transform n = Node("Gantry", Vector3.zero), t = Joint(n, Vector3.zero);
                t.localRotation = Quaternion.Euler(0f, i % 2 * 180f, 4f * (Hash(i, 105) - 0.5f));
                Part(t, "Gantry", gantry, i % 2 == 0 ? steel : rust, Vector3.zero, Vector3.zero, Vector3.one);
                Stand(n, 0f, 0f, Back + (i + 0.5f) * Span / 5f);
            }
        }

        /// <summary>The end of the line: the terminal's front wall burst through, and the trains that did it standing in the breach.</summary>
        Transform Buffers()
        {
            Transform end = Node("The Buffers", Vector3.zero);
            Material[] tone = Tones(t => Color.Lerp(t.Rock, t.Accent, 0.4f)), near = Tones(t => t.Rock * 0.62f);
            var sun = new Vector3(0.55f, 0.6f, -0.55f);
            var s = new Sculpt();
            const float foot = -34f;
            for (int k = -1; k <= 1; k += 2)
                for (int b = 0; b < 4; b++)
                {
                    // Bays of a tall front, each lower as it is nearer the breach.
                    float x = k * (31f + b * 19f), high = foot + (b == 0 ? 26f + 9f * k : b == 1 ? 58f : 66f - 5f * b);
                    s.Pier(new Vector3(x - k * 8f, 0f, 6f), new[] { new Vector3(foot - 20f, 3.4f, 4f), new Vector3(high - 4f, 2.6f, 3f), new Vector3(high - 4f, 3.4f, 4f), new Vector3(high, 3.4f, 4f) }, 0.7f, Quaternion.identity);
                    if (b > 0) s.Box(new Vector3(x + k * 1.6f, high - 5f, 8f), new Vector3(17f, 8f, 4f));
                    s.Box(new Vector3(x + k * 1.6f, foot + 6f, 8f), new Vector3(17f, 14f, 4f));
                    for (int m = 0; m < 3; m++) s.Box(new Vector3(x + k * (1.6f + (m - 1) * 4.4f), (foot + high) * 0.5f, 8.6f), new Vector3(0.9f, high - foot - 6f, 1.6f));
                    for (int y = 0; y < 4; y++) if (foot + 20f + y * 9f < high - 9f) s.Box(new Vector3(x + k * 1.6f, foot + 20f + y * 9f, 8.6f), new Vector3(16f, 0.9f, 1.5f));
                }
            for (int i = 0; i < 34; i++) s.Lump(new Vector3(58f * (Hash(i, 110) - 0.5f), foot + 1f + 9f * Hash(i, 111), -3f - 5f * Hash(i, 112)), new Vector3(2.4f, 1.7f, 2f) * (1f + Hash(i, 113)), Quaternion.Euler(0f, 0f, i * 50f), 0.24f, 7, 4);
            Relief(end, s.Done("terminal front"), tone, sun);
            // Each came through on top of the last.
            Mesh hull = Builder.Wagon(0, false)[0], engine = Builder.Wagon(3, false)[0];
            for (int i = 0; i < 15; i++)
            {
                float u = Hash(i, 114) - 0.5f;
                Transform w = Joint(end, new Vector3(34f * u, foot + 6f + 2.5f * i * (1f - Mathf.Abs(u)), -9f - 0.8f * (i % 5)));
                Quaternion lie = Quaternion.Euler(-14f - 58f * Hash(i, 115), 180f + 100f * (Hash(i, 116) - 0.5f), 40f * (Hash(i, 117) - 0.5f));
                w.localRotation = lie;
                w.localScale = Vector3.one * (1.9f + 0.5f * Hash(i, 118));
                Relief(w, i % 4 == 0 ? engine : hull, i % 2 == 0 ? near : tone, Quaternion.Inverse(lie) * sun);
            }
            Veil air = Before(end);
            air.Glow(new Vector3(0f, 0f, 14f), new Vector3(104f, 96f, 1f), t => t.Accent * 0.4f);
            for (int i = 0; i < 6; i++) air.Cloud(Look.CloudCard(i + 1), false, new Vector3(-50f + 20f * i, foot + 2f + 4f * Mathf.Sin(i * 1.7f), -24f - i), new Vector3(30f, 13f, 1f), t => { Color c = t.Fog * 1.1f; c.a = 0.6f; return c; });
            return end;
        }
    }
}
