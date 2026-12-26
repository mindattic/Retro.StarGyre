using System;
using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Stage 85, The High Wires (RSG-T273): the top of Lastlight and then over it. The Roofs, the high road running between
    /// blocks crusted with tanks, ducts and glasshouses, under the power lines; out through the gallery at the end of it to the
    /// Drop, nothing underneath but the crowns of lower towers, wind engines turning on the heads of the tall ones and a moon as
    /// wide as a district; and through the wind break to First Light, mist filling the streets, mooring masts and lift ships
    /// standing out of it. The stage's own towers lean in to within 1 of the middle and its cable cars run between pylons 24 out;
    /// nothing here comes nearer than 17. Its gallery, 29 wide, is the way from the first district to the second, and from there
    /// the whole city lies 60 down, so nothing of ours lies flat under the lane. First Light is pale, for the Mirage's black plates.
    /// </summary>
    public sealed class HighWires : CityPlace
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() => Biomes.Own<HighWires>(85);

        static readonly Color Spark = new Color(1f, 0.91f, 0.42f), Moon = new Color(0.72f, 0.82f, 1f), Dawn = new Color(1f, 0.72f, 0.54f), Warning = new Color(1f, 0.16f, 0.1f);
        const float Road = -16.4f, Mist = -37f;
        readonly List<KeyValuePair<Transform, float>> rotors = new List<KeyValuePair<Transform, float>>();

        protected override District[] Stretch() => new[]
        {
            new District
            {
                Name = "The Roofs of Lastlight", Build = Rooftops, Mark = GridHead, Up = 0f,
                Look = t =>
                {
                    t.Rock = new Color(0.33f, 0.37f, 0.52f); t.Accent = Spark;
                    t.Fog = new Color(0.075f, 0.105f, 0.225f); t.Background = new Color(0.022f, 0.032f, 0.085f);
                    t.FogStart = 38f; t.FogEnd = 176f;
                },
                Air = new Surrounds.Place { Banks = 34, Thick = 0.26f, Size = 32f, Tint = 0.1f, From = 195f, To = 345f }
            },
            new District
            {
                // The stage's gallery comes on the same step and hides the change.
                Name = "The Drop", From = 0.4f, Gate = RoadTower, Build = Drop, Mark = Crown, Up = 0f,
                Look = t =>
                {
                    t.Rock = new Color(0.24f, 0.29f, 0.44f); t.Accent = Moon;
                    t.Fog = new Color(0.05f, 0.078f, 0.17f); t.Background = new Color(0.014f, 0.022f, 0.062f);
                    t.FogStart = 50f; t.FogEnd = 215f;
                },
                Air = new Surrounds.Place { Banks = 26, Thick = 0.2f, Size = 44f, Pale = 0.12f, Tint = 0.2f, From = 185f, To = 355f }
            },
            new District
            {
                Name = "First Light", From = 0.66f, Gate = WindBreak, Build = FirstLight, Mark = SunDock, Up = 0f,
                Look = t =>
                {
                    t.Rock = new Color(0.47f, 0.45f, 0.55f); t.Accent = Dawn;
                    t.Fog = new Color(0.46f, 0.39f, 0.47f); t.Background = new Color(0.32f, 0.31f, 0.45f);
                    t.FogStart = 42f; t.FogEnd = 205f;
                },
                Air = new Surrounds.Place { Banks = 34, Thick = 0.28f, Size = 42f, Pale = 0.4f, Tint = 0.2f, From = 190f, To = 350f }
            }
        };

        readonly List<Transform[]> arcs = new List<Transform[]>();

        protected override void Moving(float dt)
        {
            for (int i = 0; i < arcs.Count; i++)
            {
                // Struck for a moment, jumping from path to path, then dark for a while.
                int now = Mathf.PerlinNoise(Clock * 0.6f, i * 31f) < 0.45f ? -1 : (int)(Hash(i, (int)(Clock * 17f) % 997) * 3f);
                for (int a = 0; a < 3; a++) arcs[i][a].gameObject.SetActive(a == now);
            }
            foreach (var r in rotors) if (r.Key.gameObject.activeInHierarchy) r.Key.localRotation *= Quaternion.Euler(0f, 0f, r.Value * dt);
        }

        // ---------------------------------------------------------------- the Roofs

        /// <summary>The top of a block, its roof at y 0 and its street side toward -x at x 0: walls, stone, iron, what is lit, what is glass.</summary>
        static Mesh Block(int kind, int part) => MeshKit.Keep($"roof block{kind}/{part}", () => Roofed(kind)[part]);
        static Mesh[] Roofed(int kind)
        {
            Sculpt wall = new Sculpt(), stone = new Sculpt(), iron = new Sculpt(), lit = new Sculpt();
            const float w = 19f, d = 14.2f;
            wall.Box(new Vector3(w * 0.5f, -13f, 0f), new Vector3(w, 26f, d));
            // Cornice and parapet, broken where somebody goes across.
            stone.Box(new Vector3(w * 0.5f, -1f, 0f), new Vector3(w + 1.1f, 0.7f, d + 0.7f)).Box(new Vector3(w * 0.5f, -7.4f, 0f), new Vector3(w + 0.5f, 0.4f, d + 0.3f));
            for (int e = -1; e <= 1; e += 2) { stone.Box(new Vector3(0.1f, 0.5f, e * d * 0.29f), new Vector3(0.7f, 1.4f, d * 0.36f)); stone.Box(new Vector3(w * 0.5f, 0.5f, e * (d * 0.5f - 0.3f)), new Vector3(w - 1f, 1.1f, 0.5f)); }
            for (int c = 0; c < 4; c++) stone.Box(new Vector3(-0.2f, -13f, (c - 1.5f) * d * 0.31f), new Vector3(0.7f, 24f, 0.9f));
            // A stair head with its door, a duct that turns twice, cowls, a tank, and something of its own for each.
            float at = d * 0.24f * (kind % 2 * 2f - 1f);
            wall.Box(new Vector3(w * 0.66f, 1.7f, at), new Vector3(3.6f, 3.6f, 3.4f)); stone.Box(new Vector3(w * 0.66f, 3.7f, at), new Vector3(4.2f, 0.4f, 4f));
            lit.Box(new Vector3(w * 0.66f - 1.86f, 1.3f, at), new Vector3(0.16f, 2.1f, 1.2f));
            iron.Box(new Vector3(3.6f, 0.8f, -at), new Vector3(1.5f, 1.3f, d * 0.5f)).Box(new Vector3(7f, 0.86f, -at - d * 0.18f), new Vector3(6.6f, 1.2f, 1.4f)).Box(new Vector3(10f, 2.4f, -at - d * 0.18f), new Vector3(1.3f, 4f, 1.3f));
            for (int c = 0; c < 3; c++) { var p = new Vector3(5.6f + c * 2.3f, 0f, -at + d * 0.12f); iron.Tube(new[] { p, p + Vector3.up * 1.7f, p + new Vector3(-0.5f, 2.4f, 0f), p + new Vector3(-1.2f, 2.5f, 0f) }, new[] { 0.36f, 0.36f, 0.46f, 0.66f }, 8); }
            if (kind % 3 == 0)
            {
                // A water tank on legs.
                var p = new Vector3(w * 0.36f, 0f, at);
                iron.Rod(p + Vector3.up * 4.6f, p + Vector3.up * 9.4f, 2.3f, 14).Tube(new[] { p + Vector3.up * 9.4f, p + Vector3.up * 10.8f }, new[] { 2.5f, 0.1f }, 14);
                for (int k = 0; k < 2; k++) iron.Rod(p + Vector3.up * (5.6f + k * 2.4f), p + Vector3.up * (5.9f + k * 2.4f), 2.42f, 14);
                for (int k = 0; k < 4; k++) { float a = (k + 0.5f) * Mathf.PI * 0.5f; iron.Beam(p + new Vector3(Mathf.Cos(a) * 2.6f, 0f, Mathf.Sin(a) * 2.6f), p + new Vector3(Mathf.Cos(a) * 1.8f, 4.8f, Mathf.Sin(a) * 1.8f), 0.3f); float b = a + Mathf.PI * 0.5f; iron.Beam(p + new Vector3(Mathf.Cos(a) * 2.5f, 0.6f, Mathf.Sin(a) * 2.5f), p + new Vector3(Mathf.Cos(b) * 1.9f, 4.2f, Mathf.Sin(b) * 1.9f), 0.12f); }
            }
            else if (kind % 3 == 1)
            {
                // A glasshouse, lit, its ribs outside.
                var p = new Vector3(w * 0.32f, 0.2f, at);
                Vector3 G(int k, float z) { float a = Mathf.PI * k / 6f; return p + new Vector3(-Mathf.Cos(a) * 2.6f, 0.9f + Mathf.Sin(a) * 2.6f, z); }
                for (int k = 0; k < 6; k++) { Vector3 o = G(k, 0f) + G(k + 1, 0f) - p * 2f; lit.Face(G(k, -2.8f), G(k, 2.8f), G(k + 1, 2.8f), G(k + 1, -2.8f), o); for (int e = -1; e <= 1; e += 2) lit.Face(G(k, e * 2.8f), G(k + 1, e * 2.8f), p + new Vector3(0f, 0.9f, e * 2.8f), p + new Vector3(0f, 0.9f, e * 2.8f), new Vector3(0f, 0f, e)); }
                for (int z = 0; z < 5; z++) for (int k = 0; k < 6; k++) iron.Beam(G(k, -2.8f + z * 1.4f), G(k + 1, -2.8f + z * 1.4f), 0.17f);
                stone.Box(p + new Vector3(0f, 0.3f, 0f), new Vector3(5.5f, 1f, 6f));
            }
            else
            {
                // An aerial farm: masts with their dishes and yards.
                for (int k = 0; k < 3; k++)
                {
                    var p = new Vector3(w * 0.22f + k * 2.2f, 0f, at + (k - 1f) * 1.8f); float tall = 7f + 4f * Hash(kind + k, 560);
                    iron.Beam(p, p + Vector3.up * tall, 0.22f); for (int y = 0; y < 3; y++) iron.Beam(p + new Vector3(0f, tall - 0.8f - y * 1.3f, -1.4f + 0.3f * y), p + new Vector3(0f, tall - 0.8f - y * 1.3f, 1.4f - 0.3f * y), 0.1f);
                    if (k == 1) iron.Lathe(new[] { new Vector2(0f, 0f), new Vector2(0.9f, 0.16f), new Vector2(1.6f, 0.6f), new Vector2(1.5f, 0.62f), new Vector2(0f, 0.14f) }, 14, p + new Vector3(-0.3f, tall * 0.5f, 0f), Quaternion.Euler(0f, 0f, 62f));
                }
            }
            // Skylights.
            for (int c = 0; c < 2; c++) lit.Box(new Vector3(w * 0.84f, 0.3f, (c - 0.5f) * 5f), new Vector3(2.2f, 0.5f, 3f));
            return new[] { wall.Done("roof block"), stone.Done("roof stone"), iron.Done("roof iron"), lit.Done("roof lit") };
        }

        /// <summary>A pylon on y 0: four legs drawn in to a waist, three pairs of arms, the strings of insulators hanging from them.</summary>
        static Sculpt Pylon(Sculpt s, Vector3 at, float tall, float size)
        {
            Vector3 P(float x, float y, float z) => at + new Vector3(x * size, y * tall, z * size);
            for (int e = -1; e <= 1; e += 2) for (int f = -1; f <= 1; f += 2) s.Beam(P(e * 4f, 0f, f * 4f), P(e * 1.2f, 0.62f, f * 1.2f), 0.5f * size).Beam(P(e * 1.2f, 0.62f, f * 1.2f), P(e * 0.5f, 1f, f * 0.5f), 0.4f * size);
            for (int k = 0; k < 6; k++)
            {
                float a = k / 6f * 0.62f, b = (k + 1f) / 6f * 0.62f, wa = Mathf.Lerp(4f, 1.2f, k / 6f), wb = Mathf.Lerp(4f, 1.2f, (k + 1f) / 6f);
                for (int e = -1; e <= 1; e += 2) s.Beam(P(-wa, a, e * wa), P(wb, b, e * wb), 0.2f * size).Beam(P(wa, a, e * wa), P(-wb, b, e * wb), 0.2f * size).Beam(P(e * wa, a, -wa), P(e * wb, b, wb), 0.2f * size);
                s.Beam(P(-wb, b, -wb), P(wb, b, -wb), 0.2f * size);
            }
            for (int k = 0; k < 3; k++) for (int e = -1; e <= 1; e += 2)
                {
                    float y = 0.66f + k * 0.12f, reach = k == 1 ? 9f : 7f;
                    s.Beam(P(e * 1f, y, -0.9f), P(e * reach, y + 0.012f, 0f), 0.26f * size).Beam(P(e * 1f, y, 0.9f), P(e * reach, y + 0.012f, 0f), 0.26f * size).Beam(P(e * 0.9f, y + 0.07f, 0f), P(e * reach, y + 0.012f, 0f), 0.2f * size);
                }
            return s;
        }
        static Vector3 Hung(Vector3 at, float tall, float size, int k, int e) => at + new Vector3(e * (k == 1 ? 9f : 7f) * size, (0.672f + k * 0.12f) * tall - 2.6f * size, 0f);

        async void Rooftops()
        {
            Material[] wall = { Rooms(t => new Color(0.17f, 0.19f, 0.29f), Warm * 0.8f, 8f), Rooms(t => new Color(0.2f, 0.18f, 0.24f), Warm * 0.65f, 7f), Rooms(t => new Color(0.13f, 0.18f, 0.26f), Cold * 0.75f, 9f) };
            Material stone = Concrete(0.84f, 8f), shade = Concrete(0.52f, 12f), iron = Iron(0.62f), dark = Iron(0.34f), tar = Solid(t => t.Rock * 0.3f, 0.06f, Surface.Plate, 6f);
            Material[] glow = { Shine(t => new Color(1f, 0.74f, 0.4f) * 0.95f), Shine(t => new Color(0.62f, 1f, 0.72f) * 0.6f), Shine(t => new Color(0.7f, 0.88f, 1f) * 0.8f) };
            Material red = Shine(t => Warning * 1.9f), lamp = Shine(t => t.Accent * 1.7f), line = Shine(t => new Color(0.75f, 0.8f, 1f) * 0.5f), wire = Solid(t => t.Fog * 0.5f, 0.06f), insulator = Solid(t => new Color(0.5f, 0.32f, 0.22f), 0.14f);
            // The high road, on its own piers, straight over the roofs to wherever it ends.
            const int bays = 10; const float bay = Span / bays;
            for (int i = 0; i < bays; i++)
            {
                await Slices.Breath;
                int id = i;
                Transform n = Node("High Road", Vector3.zero);
                Put(n, "Deck", shade, k =>
                {
                    k.Box(new Vector3(0f, Road - 0.6f, 0f), new Vector3(30f, 1.2f, bay * 0.996f));
                    for (int e = -1; e <= 1; e += 2) k.Box(new Vector3(e * 9f, Road - 2.2f, 0f), new Vector3(2f, 2.2f, bay * 0.98f)).Box(new Vector3(e * 10f, Road - 6f, 0f), new Vector3(2.4f, 6.4f, 2.4f));
                    k.Box(new Vector3(0f, Road - 3.6f, 0f), new Vector3(26f, 1.6f, 2.8f));
                });
                Put(n, "Parapets", stone, k => { for (int e = -1; e <= 1; e += 2) { k.Box(new Vector3(e * 15.2f, Road + 0.4f, 0f), new Vector3(0.8f, 1.9f, bay * 0.94f)); for (int c = 0; c < 4; c++) k.Box(new Vector3(e * 15.8f, Road - 0.1f, (c - 1.5f) * bay * 0.24f), new Vector3(0.7f, 2.6f, 0.8f)); } });
                Put(n, "Standards", dark, k => { float e = id % 2 * 2f - 1f; k.Tube(new[] { new Vector3(e * 16.4f, Road - 1f, 3f), new Vector3(e * 16.4f, Road + 7.4f, 3f), new Vector3(e * 16f, Road + 8.6f, 3f), new Vector3(e * 14.6f, Road + 9f, 3f) }, new[] { 0.26f, 0.18f, 0.15f, 0.12f }, 6); });
                Put(n, "Road Lamps", lamp, k => { float e = id % 2 * 2f - 1f; k.Box(new Vector3(e * 14.5f, Road + 8.8f, 3f), new Vector3(1.5f, 0.2f, 0.6f)); });
                Put(n, "Lines", line, k => { for (int e = -1; e <= 1; e += 2) for (int c = 0; c < 2; c++) k.Box(new Vector3(e * 4.8f, Road + 0.06f, (c - 0.5f) * bay * 0.5f), new Vector3(0.3f, 0.12f, 4.6f)); });
                Aim(Stream(n, new Vector3(0f, 0f, Back + (i + 0.5f) * bay)));
            }
            // Blocks shoulder to shoulder down both sides, their roofs at every height; a second rank, higher, behind.
            for (int i = 0; i < 28; i++)
            {
                await Slices.Breath;
                float s = i % 2 * 2f - 1f; int kind = (i * 5 + i / 6) % 6; float y = -14.5f + 8f * Hash(i, 561) - (i % 5 == 0 ? 3f : 0f);
                Transform n = Node("Block", Vector3.zero), h = Joint(n, new Vector3(s * (20.6f + 1.6f * Hash(i, 562)), y, 0f));
                h.localRotation = Quaternion.Euler(0f, s > 0f ? 0f : 180f, 0f);
                Part(h, "Walls", Block(kind, 0), wall[(i / 2 + kind) % 3], Vector3.zero, Vector3.zero, Vector3.one); Part(h, "Stone", Block(kind, 1), stone, Vector3.zero, Vector3.zero, Vector3.one);
                Part(h, "Iron", Block(kind, 2), iron, Vector3.zero, Vector3.zero, Vector3.one); Part(h, "Lit", Block(kind, 3), glow[kind % 3], Vector3.zero, Vector3.zero, Vector3.one);
                Put(h, "Tar", tar, k => k.Box(new Vector3(9.5f, -0.1f, 0f), new Vector3(18.4f, 0.3f, 13.4f)));
                Stream(n, new Vector3(0f, 0f, Back + (i / 2 + 0.5f) * Span / 14f));
            }
            for (int i = 0; i < 16; i++)
            {
                await Slices.Breath;
                float s = i % 2 * 2f - 1f, h = 34f + 46f * Hash(i, 563) * Hash(i, 564), w = 15f + 5f * Hash(i, 565);
                Transform n = Node("Tower", Vector3.zero);
                Raise(n, Tower(i % 5, i % 4, w, h + 30f, 17f), wall[i % 3], stone, dark, red, new Vector3(s * (57f + 16f * Hash(i, 566)), -54f, 0f), s > 0f ? 180f : 0f);
                Stream(n, new Vector3(0f, 0f, Back + (i / 2 + 0.5f) * Span / 8f));
            }
            // The lines: pylons standing on the roofs either side and six wires on each, dipping from arm to arm.
            const float tall = 58f, size = 1.05f, gap = Span / 5f;
            for (int e = -1; e <= 1; e += 2)
            {
                await Slices.Breath;
                var foot = new Vector3(e * 36f, -24.2f, 0f);
                Transform n = Node("Power Line", Vector3.zero);
                Put(n, "Pylon", iron, k => Pylon(k, foot, tall, size));
                Put(n, "Insulators", insulator, k => { for (int a = 0; a < 3; a++) for (int f = -1; f <= 1; f += 2) { Vector3 p = Hung(foot, tall, size, a, f); for (int c = 0; c < 4; c++) k.Rod(p + Vector3.up * (0.4f + c * 0.6f), p + Vector3.up * (0.62f + c * 0.6f), 0.42f, 8); } });
                Put(n, "Wires", wire, k => { for (int a = 0; a < 3; a++) for (int f = -1; f <= 1; f += 2) { Vector3 p = Hung(foot, tall, size, a, f); Cable(k, p, p + new Vector3(0f, 0f, gap), 5f, 0.17f, 10); } });
                Put(n, "Beacon", red, k => k.Lump(foot + new Vector3(0f, tall + 0.4f, 0f), Vector3.one * 0.6f, Quaternion.identity, 0f, 7, 5));
                Strew(n, gap);
            }
            // Something is always arcing over up there: from an arm down past its insulators to the wire, in one of three paths at a time.
            Material spark = Shine(t => Spark * 1.7f);
            for (int i = 0; i < 5; i++)
            {
                await Slices.Breath;
                float s = i % 2 * 2f - 1f; int arm = i % 3;
                Vector3 low = Hung(new Vector3(s * 36f, -24.2f, 0f), tall, size, arm, s > 0f ? -1 : 1), top = low + new Vector3(0f, 2.9f, 0f);
                Transform n = Node("Flashover", Vector3.zero); var path = new Transform[3];
                for (int a = 0; a < 3; a++)
                {
                    int id = i * 3 + a;
                    path[a] = Put(n, "Arc", spark, k => { Vector3 At(int c) { float u = c / 7f, wide = Mathf.Sin(u * Mathf.PI); return Vector3.Lerp(top, low, u) + new Vector3(-s * wide * (0.7f + 0.5f * a) + 0.5f * wide * (Hash(id, c + 720) - 0.5f), 0.25f * wide * (Hash(id, c + 730) - 0.5f), 0.9f * wide * (Hash(id, c + 740) - 0.5f)); } for (int c = 0; c < 7; c++) k.Beam(At(c), At(c + 1), 0.13f); });
                }
                arcs.Add(path);
                Light(n, low, 0.3f, Spark, 3.1f * i, 0f);
                Stream(n, new Vector3(0f, 0f, Back + i * gap));
            }
        }

        /// <summary>The mast every line in the city comes to, with its heads one over another and the load crackling round them.</summary>
        Transform GridHead()
        {
            Transform end = Node("The Grid Head", Vector3.zero);
            Material[] tone = Far(t => new Color(0.6f, 0.66f, 0.95f)), town = Far(t => new Color(0.34f, 0.38f, 0.62f));
            Material hot = Distant(t => Spark * 1.4f), red = Distant(t => Warning * 1.2f), wire = Distant(t => Color.Lerp(t.Fog, new Color(0.62f, 0.68f, 1f), 0.42f)), pane = Distant(t => new Color(1f, 0.78f, 0.42f));
            var sun = new Vector3(-0.6f, 0.45f, -0.6f);
            var s = new Sculpt();
            for (int e = -1; e <= 1; e += 2)
            {
                s.Beam(new Vector3(e * 19f, -30f, 0f), new Vector3(e * 5f, 6f, 0f), 2.6f).Beam(new Vector3(e * 5f, 6f, 0f), new Vector3(e * 1.8f, 44f, 0f), 1.8f);
                for (int k = 0; k < 5; k++) { float a = k / 5f, b = (k + 1f) / 5f; s.Beam(new Vector3(e * Mathf.Lerp(19f, 5f, a), Mathf.Lerp(-30f, 6f, a), 0.6f * e), new Vector3(-e * Mathf.Lerp(19f, 5f, b), Mathf.Lerp(-30f, 6f, b), 0.6f * e), 1f); }
                for (int k = 0; k < 6; k++) { float a = k / 6f, b = (k + 1f) / 6f; s.Beam(new Vector3(e * Mathf.Lerp(5f, 1.8f, a), Mathf.Lerp(6f, 44f, a), 0.5f * e), new Vector3(-e * Mathf.Lerp(5f, 1.8f, b), Mathf.Lerp(6f, 44f, b), 0.5f * e), 0.7f); }
            }
            float[] arm = { 27f, 22f, 16f }, up = { 8f, 20f, 32f };
            for (int l = 0; l < 3; l++) for (int e = -1; e <= 1; e += 2)
                {
                    s.Beam(new Vector3(e * 3f, up[l], -1f), new Vector3(e * arm[l], up[l] + 1f, -1f), 1.2f).Beam(new Vector3(e * 2.6f, up[l] + 5f, -1f), new Vector3(e * arm[l], up[l] + 1.4f, -1f), 0.9f);
                    for (int c = 1; c < 5; c++) { float u = c / 5f; s.Beam(new Vector3(e * Mathf.Lerp(3f, arm[l], u), up[l], -1f), new Vector3(e * Mathf.Lerp(2.6f, arm[l], u - 0.1f), Mathf.Lerp(up[l] + 5f, up[l] + 1.4f, u - 0.1f), -1f), 0.5f); }
                    for (int c = 0; c < 3; c++) { float x = e * Mathf.Lerp(arm[l] * 0.45f, arm[l], c / 2f); for (int k = 0; k < 5; k++) s.Rod(new Vector3(x, up[l] - 1.2f - k * 0.9f, -1f), new Vector3(x, up[l] - 0.8f - k * 0.9f, -1f), 1.1f, 9); }
                }
            s.Lathe(new[] { new Vector2(1.6f, 43f), new Vector2(5f, 45f), new Vector2(5.4f, 46f), new Vector2(2f, 47f), new Vector2(3.4f, 49f), new Vector2(3.6f, 50f), new Vector2(0.6f, 51f), new Vector2(0.3f, 58f) }, 16, Vector3.zero, Quaternion.identity);
            Relief(end, s.Done("grid head"), tone, sun, 0.06f);
            // Every line in from both sides, drawn together to the arms.
            Put(end, "Lines In", wire, k => { for (int l = 0; l < 3; l++) for (int e = -1; e <= 1; e += 2) for (int c = 0; c < 3; c++) { float x = e * Mathf.Lerp(arm[l] * 0.45f, arm[l], c / 2f); var p = new Vector3(x, up[l] - 5.6f, -1.6f); Cable(k, p, new Vector3(e * (82f + c * 8f), up[l] + 6f + c * 5f, -12f), 7f, 0.34f, 12); } });
            Put(end, "Load", hot, k =>
            {
                for (int i = 0; i < 9; i++)
                {
                    // Forked, from ring to ring of the head and off the ends of the arms.
                    int l = i % 3; float e = i % 2 * 2f - 1f; Vector3 p = new Vector3(e * arm[l] * (i < 6 ? 1f : 0.7f), up[l] - 5.4f, -2.4f);
                    for (int c = 0; c < 6; c++) { Vector3 q = p + new Vector3(-e * (0.8f + 1.6f * Hash(i * 7 + c, 567)), 2.4f * (Hash(i * 7 + c, 568) - 0.62f), 0f); k.Beam(p, q, 0.34f - 0.04f * c); p = q; }
                }
                k.Lump(new Vector3(0f, 52f, -1f), new Vector3(1.3f, 1.6f, 1.3f), Quaternion.identity, 0f, 9, 6);
            });
            Put(end, "Beacons", red, k => { for (int l = 0; l < 3; l++) for (int e = -1; e <= 1; e += 2) k.Lump(new Vector3(e * (arm[l] + 0.6f), up[l] + 2f, -1.4f), Vector3.one * 0.7f, Quaternion.identity, 0f, 7, 5); });
            var low = new Sculpt();
            for (int i = 0; i < 30; i++) { float x = (i - 14.5f) * 5.6f, h = 9f + 21f * Hash(i, 569) * (0.4f + Mathf.Abs(x) / 70f); low.Box(new Vector3(x, -34f + h * 0.5f, 10f + i % 4 * 2.2f), new Vector3(5f + 2f * Hash(i, 570), h, 3f)).Box(new Vector3(x + 1f, -34f + h + 1f, 10f + i % 4 * 2.2f), new Vector3(1.6f, 2.4f, 1.4f)); }
            Relief(end, low.Done("roofs beyond"), town, sun, 0.05f);
            Put(end, "Panes", pane, k => { for (int i = 0; i < 30; i++) { float x = (i - 14.5f) * 5.6f, h = 9f + 21f * Hash(i, 569) * (0.4f + Mathf.Abs(x) / 70f); for (int c = 0; c < 8; c++) if (Hash(i * 8 + c, 571) > 0.45f) k.Box(new Vector3(x + (c % 2 - 0.5f) * 2f, -34f + h - 2f - c / 2 * 2.6f, 8.2f + i % 4 * 2.2f), new Vector3(0.7f, 1f, 0.2f)); } });
            Veil air = Before(end);
            air.Glow(new Vector3(0f, 14f, 20f), new Vector3(130f, 120f, 1f), t => new Color(0.35f, 0.45f, 1f) * 0.36f);
            air.Glow(new Vector3(0f, 50f, -6f), new Vector3(44f, 44f, 1f), t => Spark * 0.4f);
            return end;
        }

        // ---------------------------------------------------------------- the way out

        /// <summary>The last tower of all, with the road going in at one side of it and nothing on the other.</summary>
        async void RoadTower()
        {
            Transform g = Node("Road Tower", Vector3.zero);
            Material wall = Rooms(t => new Color(0.13f, 0.16f, 0.25f), Warm * 0.8f, 9f), stone = Concrete(0.8f, 9f), iron = Iron(0.5f), lamp = Shine(t => new Color(1f, 0.86f, 0.55f) * 1.6f), red = Shine(t => Warning * 1.8f);
            const float in_ = 16.6f, deep = 22f;
            await Slices.Breath;
            Part(g, "Walls", new Sculpt().With(s =>
            {
                for (int e = -1; e <= 1; e += 2) s.Box(new Vector3(e * 31f, -20f, deep * 0.5f), new Vector3(26f, 150f, deep)).Box(new Vector3(e * 56f, -34f, deep * 0.5f + 1f), new Vector3(22f, 122f, deep - 3f));
                s.Box(new Vector3(0f, 41f, deep * 0.5f), new Vector3(36.2f, 44f, deep)).Box(new Vector3(0f, -58f, deep * 0.5f), new Vector3(36.2f, 72f, deep));
            }).Done("road tower"), wall, Vector3.zero, Vector3.zero, Vector3.one);
            await Slices.Breath;
            Part(g, "Frame", new Sculpt().With(s =>
            {
                for (int e = -1; e <= 1; e += 2)
                {
                    s.Box(new Vector3(e * (in_ + 1f), 0.6f, deep * 0.5f), new Vector3(2f, 38f, deep + 2.6f));
                    for (int k = 0; k < 4; k++) s.Box(new Vector3(e * (22f + k * 7.4f), -20f, -0.7f), new Vector3(1.6f, 148f, 1.8f));
                    s.Beam(new Vector3(e * in_, 10f, -1f), new Vector3(e * 10.6f, 19f, -1f), 2.4f).Beam(new Vector3(e * in_, 10f, deep + 0.8f), new Vector3(e * 10.6f, 19f, deep + 0.8f), 2.4f);
                }
                s.Box(new Vector3(0f, 19.4f, deep * 0.5f), new Vector3(37f, 2.2f, deep + 2.6f)).Box(new Vector3(0f, -19f, deep * 0.5f), new Vector3(37f, 2.4f, deep + 5f));
                for (int k = 0; k < 6; k++) s.Box(new Vector3(0f, 28f + k * 6.4f, -0.4f), new Vector3(34f, 0.9f, 1.4f));
            }).Done("road tower frame"), stone, Vector3.zero, Vector3.zero, Vector3.one);
            await Slices.Breath;
            Part(g, "Ragged End", new Sculpt().With(s => { for (int k = 0; k < 13; k++) { float x = (k - 6f) * 2.5f, l = 2f + 6f * Hash(k, 572); s.Beam(new Vector3(x, -18.6f, deep + 2f), new Vector3(x + 0.6f * (Hash(k, 573) - 0.5f), -18.9f - 0.5f * l * Hash(k, 574), deep + 2.6f + l), 0.36f); } }).Done("road tower rods"), iron, Vector3.zero, Vector3.zero, Vector3.one);
            await Slices.Breath;
            Part(g, "Strips", new Sculpt().With(s => { for (int e = -1; e <= 1; e += 2) for (int k = 0; k < 4; k++) s.Box(new Vector3(e * 8f, 18.1f, 2.5f + k * 5.6f), new Vector3(0.5f, 0.4f, 3.6f)); }).Done("road tower strips"), lamp, Vector3.zero, Vector3.zero, Vector3.one);
            await Slices.Breath;
            Part(g, "Beacons", new Sculpt().With(s => { for (int e = -1; e <= 1; e += 2) for (int k = 0; k < 4; k++) s.Lump(new Vector3(e * 19.6f, -12f + k * 11f, -1.2f), Vector3.one * 0.5f, Quaternion.identity, 0f, 7, 5); }).Done("road tower beacons"), red, Vector3.zero, Vector3.zero, Vector3.one);
            await Slices.Breath;
            Portal(g, 0f);
        }

        // ---------------------------------------------------------------- the Drop

        /// <summary>A wind engine's wheel: three blades, twisted from root to tip, 1 long, facing -z.</summary>
        static Mesh Wheel() => MeshKit.Keep("wind wheel", () => new Sculpt().With(s =>
        {
            s.Tube(new[] { new Vector3(0f, 0f, -0.16f), new Vector3(0f, 0f, -0.1f), new Vector3(0f, 0f, 0.06f) }, new[] { 0.02f, 0.07f, 0.075f }, 12);
            for (int b = 0; b < 3; b++)
            {
                Quaternion q = Quaternion.Euler(0f, 0f, b * 120f);
                Vector3 P(int k, float e, float t) { float u = k / 6f, w = Mathf.Lerp(0.055f, 0.016f, u) * (u < 0.15f ? 0.6f : 1f), a = Mathf.Lerp(46f, 6f, u) * Mathf.Deg2Rad; return q * new Vector3(e * w * Mathf.Cos(a), 0.05f + 0.95f * u, e * w * Mathf.Sin(a) + t * (1f - 0.7f * u)); }
                for (int k = 0; k < 6; k++)
                {
                    s.Face(P(k, -1f, 0f), P(k, 1f, 0f), P(k + 1, 1f, 0f), P(k + 1, -1f, 0f), Vector3.back).Face(P(k, -1f, 0f), P(k, 0f, 0.03f), P(k + 1, 0f, 0.03f), P(k + 1, -1f, 0f), new Vector3(0f, 0f, 1f)).Face(P(k, 0f, 0.03f), P(k, 1f, 0f), P(k + 1, 1f, 0f), P(k + 1, 0f, 0.03f), new Vector3(0f, 0f, 1f));
                }
            }
        }).Done("wind wheel"));

        async void Drop()
        {
            Material[] wall = { Rooms(t => new Color(0.11f, 0.14f, 0.24f), Warm * 0.95f, 9f), Rooms(t => new Color(0.1f, 0.15f, 0.22f), Cold * 0.85f, 10f), Rooms(t => new Color(0.15f, 0.14f, 0.22f), Warm * 0.7f, 8f) };
            Material stone = Concrete(0.7f, 10f), iron = Iron(0.55f), dark = Iron(0.3f), blade = Solid(t => new Color(0.62f, 0.68f, 0.8f), 0.16f, Surface.Plate, 6f), red = Shine(t => Warning * 2f), cold = Shine(t => t.Accent * 1.3f), wire = Solid(t => t.Fog * 0.4f, 0.06f), crown = Shine(t => new Color(1f, 0.76f, 0.42f) * 0.9f);
            // Tall ones, few and far apart, running down out of sight; most carry a wind engine on the head.
            for (int i = 0; i < 14; i++)
            {
                await Slices.Breath;
                float s = i % 2 * 2f - 1f, x = s * (34f + 22f * Hash(i, 580)), head = -6f + 26f * Hash(i, 581), h = 84f + head; int id = i;
                Transform n = Node("High Tower", Vector3.zero);
                Raise(n, Tower(i % 3 == 0 ? 2 : i % 3 == 1 ? 4 : 0, i % 4, 13f, h, 13f), wall[i % 3], stone, dark, red, new Vector3(x, head - h, 0f), s > 0f ? 180f : 0f);
                if (i % 7 != 3)
                {
                    float up = head + 15f, r = 11.5f + 3f * Hash(i, 582); r = Mathf.Min(r, Mathf.Abs(x) - 19f);
                    Put(n, "Stalk", stone, k => k.Tube(new[] { new Vector3(x, head - 8f, 1f), new Vector3(x, head + 4f, 1f), new Vector3(x, up, 1f) }, new[] { 1.5f, 1.2f, 0.8f }, 10));
                    Put(Joint(n, new Vector3(x, 0f, 0f)), "House", iron, k => Rows(k, new[] { new Vector4(-2.6f, 0.9f, up - 0.8f, up + 0.8f), new Vector4(-1.6f, 1.2f, up - 1.2f, up + 1.2f), new Vector4(3f, 1.1f, up - 1f, up + 1.3f), new Vector4(5f, 0.6f, up - 0.3f, up + 1.1f) }));
                    Transform w = Part(n, "Wheel", Wheel(), blade, new Vector3(x, up, -3f), new Vector3(0f, 0f, 77f * i), new Vector3(r, r, r));
                    rotors.Add(new KeyValuePair<Transform, float>(w, (id % 2 == 0 ? 1f : -1f) * (40f + 30f * Hash(id, 583))));
                    Put(n, "House Lamp", red, k => k.Lump(new Vector3(x, up + 1.7f, 2f), Vector3.one * 0.4f, Quaternion.identity, 0f, 6, 4));
                }
                Stream(n, new Vector3(0f, 0f, Back + (i + 0.5f) * Span / 14f));
            }
            // Crowns of the lower ones, their lamps on, between here and the streets.
            for (int i = 0; i < 26; i++)
            {
                await Slices.Breath;
                float s = i % 2 * 2f - 1f, x = s * (15f + 58f * Hash(i, 584)), head = -27f - 22f * Hash(i, 585) - (Mathf.Abs(x) < 24f ? 6f : 0f), w = 9f + 6f * Hash(i, 586); int id = i;
                Transform n = Node("Crown", Vector3.zero);
                Raise(n, Tower(i % 5, i % 3, w, 44f, w), wall[(i + 1) % 3], stone, dark, i % 3 == 0 ? red : cold, new Vector3(x - s * 0.8f, head - 44f, 1.3f), 90f * (i % 4));
                Stream(n, new Vector3(0f, 0f, Back + (i + 0.3f) * Span / 26f));
            }
            // Cables from head to head, far over and to the sides, with lamps on some and a maintenance cage on one or two.
            for (int i = 0; i < 9; i++)
            {
                await Slices.Breath;
                float s = i % 2 * 2f - 1f, y = 24f + 14f * Hash(i, 587), x = s * (21f + 5f * Hash(i, 588)); int id = i;
                Transform n = Node("Span Wires", Vector3.zero);
                Put(n, "Wires", wire, k => { for (int c = 0; c < 3; c++) Cable(k, new Vector3(-62f, y + 14f + c * 1.2f, c * 1.4f), new Vector3(62f, y + 10f + c * 1.2f, 9f + c * 1.4f), 9f, 0.15f, 14); });
                Put(n, "Span Lamps", i % 3 == 0 ? red : crown, k => { for (int c = 0; c < 7; c++) { float u = (c + 0.5f) / 7f; k.Lump(new Vector3(-62f + 124f * u, y + 14f - 4f * u - 36f * u * (1f - u) - 0.5f, 9f * u), new Vector3(0.3f, 0.42f, 0.3f), Quaternion.identity, 0f, 6, 4); } });
                Aim(Stream(n, new Vector3(0f, 0f, Back + (i + 0.5f) * Span / 9f)));
            }
        }

        /// <summary>The tallest of them against the moon, wheels turning on its shoulders.</summary>
        Transform Crown()
        {
            Transform end = Node("The Crown", Vector3.zero);
            Material[] disc = { Distant(t => new Color(0.62f, 0.7f, 0.88f)), Distant(t => new Color(0.54f, 0.62f, 0.81f)), Distant(t => new Color(0.71f, 0.78f, 0.93f)) };
            Material[] tone = Far(t => new Color(0.2f, 0.25f, 0.44f));
            Material pane = Distant(t => new Color(1f, 0.78f, 0.42f)), red = Distant(t => Warning * 1.4f), wheel = Distant(t => new Color(0.09f, 0.12f, 0.25f));
            var m = new Vector3(8f, 12f, 26f);
            Put(end, "Moon", disc[0], k => k.Tube(new[] { m, m + Vector3.forward }, new[] { 41f, 41f }, 64));
            // Its seas, and craters that catch the light.
            Put(end, "Seas", disc[1], k => { for (int i = 0; i < 9; i++) { float a = Hash(i, 589) * Tunnel.TwoPi, r = 26f * Mathf.Sqrt(Hash(i, 590)), w = 5f + 8f * Hash(i, 591); w = Mathf.Min(w, 38f - r); int n = 18; Vector3 c = m + Around(a, r, -0.5f - 0.12f * i); for (int j = 0; j < n; j++) { Vector3 E(int q) { float b = q % n * Tunnel.TwoPi / n; return c + new Vector3(Mathf.Cos(b), Mathf.Sin(b) * 0.72f, 0f) * w * (0.82f + 0.22f * Mathf.Sin(b * 3f + i) + 0.09f * Mathf.Sin(b * 7f)); } k.Face(E(j), E(j + 1), c, c, Vector3.back); } } });
            Put(end, "Craters", disc[2], k => { for (int i = 0; i < 16; i++) { float a = Hash(i, 592) * Tunnel.TwoPi, r = 36f * Mathf.Sqrt(Hash(i, 593)); k.Hoop(m + Around(a, r, -1.9f), Vector3.right, Vector3.up, 0.8f + 1.9f * Hash(i, 594), 0.3f, 16, 4); } });
            var s = new Sculpt();
            s.Pier(new Vector3(-3f, -60f, 0f), new[] { new Vector3(0f, 12f, 8f), new Vector3(34f, 11f, 8f), new Vector3(34.5f, 9.4f, 7f), new Vector3(62f, 8.4f, 6.4f), new Vector3(62.5f, 6.6f, 5f), new Vector3(84f, 5.4f, 4.4f), new Vector3(85f, 7f, 5.6f), new Vector3(88f, 7f, 5.6f), new Vector3(89f, 3f, 3f), new Vector3(98f, 2.2f, 2.2f), new Vector3(112f, 0.4f, 0.4f) }, 1.6f, Quaternion.identity);
            for (int e = -1; e <= 1; e += 2)
            {
                s.Beam(new Vector3(-3f + e * 7f, -4f, -1f), new Vector3(-3f + e * 17f, 6f, -1f), 1.6f).Beam(new Vector3(-3f + e * 8f, -20f, -1f), new Vector3(-3f + e * 17f, 6f, -1f), 1f).Beam(new Vector3(-3f + e * 17f, 4f, -1f), new Vector3(-3f + e * 17f, 12f, -1f), 1.3f);
                for (int k = 0; k < 4; k++) s.Box(new Vector3(-3f + (k - 1.5f) * 4.4f, -18f, -6.6f), new Vector3(0.7f, 64f, 1f));
            }
            for (int i = 0; i < 26; i++) { float x = (i - 12.5f) * 6.6f, h = 26f + 30f * Hash(i, 595) * (0.5f + Mathf.Abs(x) / 90f); if (Mathf.Abs(x + 3f) < 14f) h *= 0.6f; s.Box(new Vector3(x, -64f + h * 0.5f, 8f + i % 4 * 2.4f), new Vector3(4.4f + 3f * Hash(i, 596), h, 3f)); if (i % 3 == 0) s.Beam(new Vector3(x, -64f + h, 8f), new Vector3(x, -56f + h, 8f), 0.6f); }
            Relief(end, s.Done("crown"), tone, new Vector3(0.7f, 0.5f, -0.1f), 0.12f);
            Put(end, "Panes", pane, k =>
            {
                for (int i = 0; i < 60; i++) if (Hash(i, 597) > 0.4f) k.Box(new Vector3(-3f + (i % 4 - 1.5f) * 4.4f + 2.2f * (i % 4 == 3 ? -1f : 1f), -48f + i / 4 * 4.2f, -8.3f), new Vector3(1.1f, 1.5f, 0.3f));
                for (int i = 0; i < 26; i++) { float x = (i - 12.5f) * 6.6f, h = 26f + 30f * Hash(i, 595) * (0.5f + Mathf.Abs(x) / 90f); if (Mathf.Abs(x + 3f) < 14f) h *= 0.6f; for (int c = 0; c < 9; c++) if (Hash(i * 9 + c, 598) > 0.5f) k.Box(new Vector3(x + (c % 3 - 1f) * 1.5f, -67f + h - c / 3 * 3.4f, 6.2f + i % 4 * 2.4f), new Vector3(0.7f, 1.2f, 0.2f)); }
            });
            for (int e = -1; e <= 1; e += 2) rotors.Add(new KeyValuePair<Transform, float>(Part(end, "Wheel", Wheel(), wheel, new Vector3(-3f + e * 17f, 12f, -4f), new Vector3(0f, 0f, 40f * e), Vector3.one * 15f), e * 24f));
            Put(end, "Beacons", red, k => { k.Lump(new Vector3(-3f, 52.6f, -1f), Vector3.one * 0.9f, Quaternion.identity, 0f, 8, 5); for (int e = -1; e <= 1; e += 2) k.Lump(new Vector3(-3f + e * 7.6f, 27f, -6f), Vector3.one * 0.7f, Quaternion.identity, 0f, 8, 5); });
            Veil air = Before(end);
            air.Glow(m + Vector3.forward * 6f, new Vector3(170f, 170f, 1f), t => Moon * 0.34f);
            air.Glow(new Vector3(0f, -46f, -14f), new Vector3(190f, 50f, 1f), t => new Color(1f, 0.6f, 0.3f) * 0.2f);
            return end;
        }

        // ---------------------------------------------------------------- the wind break

        /// <summary>A frame of louvres hung between two towers to take the wind off the masts, with one bay left out.</summary>
        async void WindBreak()
        {
            Transform g = Node("Wind Break", Vector3.zero);
            Material wall = Rooms(t => Color.Lerp(t.Rock, new Color(0.3f, 0.32f, 0.42f), 0.6f), Warm * 0.5f, 9f), steel = Solid(t => Color.Lerp(t.Rock, new Color(0.36f, 0.38f, 0.47f), 0.5f), 0.1f, Surface.Plate, 6f), slat = Solid(t => new Color(0.62f, 0.56f, 0.56f), 0.13f, Surface.Plate, 5f), dark = Iron(0.45f), lamp = Shine(t => new Color(1f, 0.8f, 0.5f) * 1.6f), red = Shine(t => Warning * 1.8f);
            // An eight-sided bay of 15.4, framed deep, and stout members from its corners to the edges.
            const int sides = 8; const float r = 17.6f;
            Vector3 C(int i, float far, float z) { float a = (i + 0.5f) * Tunnel.TwoPi / sides; return Around(a, far, z); }
            await Slices.Breath;
            Part(g, "Bay", new Sculpt().With(s =>
            {
                for (int i = 0; i < sides; i++)
                {
                    Vector3 a = C(i, r, 0f), b = C(i + 1, r, 0f), m = (a + b) * 0.5f, o = m.normalized; Quaternion q = Quaternion.LookRotation(Vector3.forward, o); float l = (b - a).magnitude;
                    s.Box(m + new Vector3(0f, 0f, 3f), new Vector3(l + 0.7f, 1.7f, 9f), q).Box(m + o * 1.1f + new Vector3(0f, 0f, -1.7f), new Vector3(l + 1.6f, 1.2f, 1.2f), q);
                    s.Box(C(i, r + 1f, 3f), new Vector3(3f, 3f, 10.4f), Quaternion.Euler(0f, 0f, (i + 0.5f) * 45f));
                }
                foreach (float x in new[] { -46f, -32f, 32f, 46f }) s.Box(new Vector3(x, 0f, 3f), new Vector3(1.8f, 124f, 6f));
                for (int e = -1; e <= 1; e += 2)
                {
                    s.Box(new Vector3(e * 7.2f, 40f, 3f), new Vector3(1.8f, 42f, 6f)).Box(new Vector3(e * 7.2f, -40f, 3f), new Vector3(1.8f, 42f, 6f));
                    for (int k = -1; k <= 1; k += 2) s.Box(new Vector3(e * 39f, k * 19.4f, 2.6f), new Vector3(42f, 1.8f, 6.4f)).Box(new Vector3(0f, k * 40f, 2.6f), new Vector3(120f, 1.6f, 6.4f)).Box(new Vector3(0f, k * 60f, 2.6f), new Vector3(120f, 2.4f, 6.4f));
                }
            }).Done("wind break bay"), steel, Vector3.zero, Vector3.zero, Vector3.one);
            await Slices.Breath;
            Part(g, "Louvres", new Sculpt().With(s =>
            {
                Quaternion q = Quaternion.Euler(38f, 0f, 0f);
                for (int k = -18; k <= 18; k++)
                {
                    float y = k * 3.2f, half = Mathf.Abs(y);
                    // Each runs from the bay's edge to the tower.
                    float from = half < 7.4f ? 18.8f : half < 18.4f ? 18.8f - (half - 7.4f) * 0.98f : 0f;
                    for (int e = -1; e <= 1; e += 2) s.Box(new Vector3(e * (from + 60f) * 0.5f, y, 3f), new Vector3(60f - from, 0.24f, 3.3f), q);
                }
            }).Done("wind break louvres"), slat, Vector3.zero, Vector3.zero, Vector3.one);
            await Slices.Breath;
            Part(g, "Rams", new Sculpt().With(s => { for (int e = -1; e <= 1; e += 2) for (int c = 0; c < 3; c++) for (int k = -1; k <= 1; k += 2) { float x = e * (25f + c * 14f); s.Rod(new Vector3(x, k * 5f, 0.4f), new Vector3(x, k * 34f, 0.4f), 0.3f, 7).Rod(new Vector3(x, k * 12f, 0.2f), new Vector3(x, k * 19f, 0.2f), 0.7f, 9); } }).Done("wind break rams"), dark, Vector3.zero, Vector3.zero, Vector3.one);
            await Slices.Breath;
            for (int e = -1; e <= 1; e += 2) Raise(g, Tower(0, 9, 24f, 130f, 20f), wall, steel, dark, red, new Vector3(e * 71f, -84f, 4f), e > 0 ? 180f : 0f);
            await Slices.Breath;
            Part(g, "Lamps", new Sculpt().With(s => { for (int i = 0; i < sides; i++) s.Lump(C(i, r + 0.6f, -2.7f), Vector3.one * 0.5f, Quaternion.identity, 0f, 7, 5); }).Done("wind break lamps"), lamp, Vector3.zero, Vector3.zero, Vector3.one);
            await Slices.Breath;
            Portal(g, 0f);
        }

        // ---------------------------------------------------------------- First Light

        /// <summary>A lift ship 1 long, nose toward +z: her envelope, her frames and fins, her car and engines, her lamps.</summary>
        static Mesh[] Lifter() => new[] { Lift(0), Lift(1), Lift(2), Lift(3) };
        static Mesh Lift(int part) => MeshKit.Keep("lift ship" + part, () =>
        {
            Sculpt skin = new Sculpt(), frame = new Sculpt(), car = new Sculpt(), lamp = new Sculpt();
            const int round = 16;
            float[] z = { -0.5f, -0.46f, -0.36f, -0.2f, 0f, 0.2f, 0.34f, 0.44f, 0.49f, 0.5f }, r = { 0.008f, 0.03f, 0.068f, 0.104f, 0.118f, 0.112f, 0.09f, 0.056f, 0.022f, 0f };
            Vector3 P(int k, int i, float more = 0f) { float a = i * Tunnel.TwoPi / round; return new Vector3(Mathf.Cos(a) * (r[k] + more), Mathf.Sin(a) * (r[k] + more) * 0.92f, z[k]); }
            for (int k = 0; k + 1 < z.Length; k++) for (int i = 0; i < round; i++) { Vector3 o = P(k, i) + P(k + 1, i + 1); o.z = 0f; skin.Face(P(k, i), P(k, i + 1), P(k + 1, i + 1), P(k + 1, i), o); }
            for (int k = 2; k < 8; k++) for (int i = 0; i < round; i++) frame.Beam(P(k, i, 0.0016f), P(k, i + 1, 0.0016f), 0.005f);
            for (int i = 1; i < round; i += 2) for (int k = 1; k < 8; k++) frame.Beam(P(k, i, 0.0012f), P(k + 1, i, 0.0012f), 0.0036f);
            for (int f = 0; f < 4; f++)
            {
                Quaternion q = Quaternion.Euler(0f, 0f, 45f + f * 90f);
                frame.Sheet(q * new Vector3(0.03f, 0f, -0.44f), q * new Vector3(0.15f, 0f, -0.485f), q * new Vector3(0.15f, 0f, -0.4f), q * new Vector3(0.076f, 0f, -0.3f)).Sheet(q * new Vector3(0.03f, 0.004f, -0.44f), q * new Vector3(0.076f, 0.004f, -0.3f), q * new Vector3(0.15f, 0.004f, -0.4f), q * new Vector3(0.15f, 0.004f, -0.485f));
            }
            // The car along her keel, and four engines on outriggers.
            car.Box(new Vector3(0f, -0.128f, 0.06f), new Vector3(0.036f, 0.036f, 0.3f)).Box(new Vector3(0f, -0.13f, 0.23f), new Vector3(0.044f, 0.03f, 0.07f)).Box(new Vector3(0f, -0.15f, 0.02f), new Vector3(0.026f, 0.016f, 0.2f));
            for (int e = -1; e <= 1; e += 2) for (int f = 0; f < 2; f++) { var p = new Vector3(e * 0.13f, -0.075f, -0.14f + f * 0.24f); car.Rod(p + Vector3.back * 0.03f, p + Vector3.forward * 0.03f, 0.017f, 9).Beam(p, new Vector3(e * 0.09f, -0.05f, p.z), 0.008f); car.Beam(p + new Vector3(0f, -0.036f, -0.034f), p + new Vector3(0f, 0.036f, -0.034f), 0.005f); }
            for (int c = 0; c < 9; c++) for (int e = -1; e <= 1; e += 2) lamp.Box(new Vector3(e * 0.0186f, -0.126f, -0.07f + c * 0.03f), new Vector3(0.002f, 0.009f, 0.014f));
            lamp.Lump(new Vector3(0f, 0f, 0.503f), Vector3.one * 0.006f, Quaternion.identity, 0f, 6, 4);
            return new[] { skin, frame, car, lamp }[part].Done("lift ship");
        });

        async void FirstLight()
        {
            Material mist = Solid(t => Color.Lerp(t.Fog, new Color(0.86f, 0.72f, 0.74f), 0.42f), 0.34f), stone = Concrete(0.84f, 10f), iron = Iron(0.66f), dark = Iron(0.42f), red = Shine(t => Warning * 1.6f), lamp = Shine(t => new Color(1f, 0.82f, 0.52f) * 1.3f), wire = Solid(t => t.Rock * 0.5f, 0.08f);
            Material[] wall = { Rooms(t => new Color(0.36f, 0.35f, 0.46f), Warm * 0.55f, 9f), Rooms(t => new Color(0.42f, 0.36f, 0.42f), Warm * 0.4f, 8f) };
            Material[] skin = { Felt(t => new Color(0.55f, 0.52f, 0.56f), 0.12f, 7f), Felt(t => new Color(0.46f, 0.3f, 0.26f), 0.12f, 7f), Felt(t => new Color(0.3f, 0.38f, 0.46f), 0.12f, 7f) };
            // The mist, lying in the streets like water, humped where there is something under it.
            const int rows = 20;
            await Slices.Breath;
            Length[] sea = Loft("Street Mist", Span * 0.5f, rows, r =>
            {
                float u = r * Tunnel.TwoPi / rows; var o = new Vector2[29];
                for (int i = 0; i < 29; i++) { float k = i / 14f - 1f, x = Mathf.Sign(k) * Mathf.Pow(Mathf.Abs(k), 1.3f) * 160f; o[i] = new Vector2(x, Mist + 3f * Mathf.Sin(x * 0.09f + 1.6f * Mathf.Sin(u)) * Mathf.Cos(u + x * 0.03f) + 1.5f * Mathf.Sin(u * 3f + x * 0.17f) + 0.0006f * x * x); }
                return o;
            }, new[] { mist }, (r, e) => 0, 1f, 2f);
            await Slices.Breath;
            Smooth(-2f, Array.ConvertAll(sea, l => l.Mesh));
            // Tops standing out of it.
            for (int i = 0; i < 22; i++)
            {
                await Slices.Breath;
                float s = i % 2 * 2f - 1f, x = s * (22f + 52f * Hash(i, 600)), head = -28f + 20f * Hash(i, 601) * Mathf.InverseLerp(18f, 50f, Mathf.Abs(x)), w = 10f + 6f * Hash(i, 602);
                Transform n = Node("Top", Vector3.zero);
                Raise(n, Tower(i % 5, i % 3, w, 40f, w), wall[i % 2], stone, dark, red, new Vector3(x, head - 40f, 0f), 90f * (i % 4));
                Stream(n, new Vector3(0f, 0f, Back + (i + 0.5f) * Span / 22f));
            }
            // Mooring masts, stayed, and a lift ship riding at most of them, all with their heads to the same wind.
            for (int i = 0; i < 8; i++)
            {
                await Slices.Breath;
                float s = i % 2 * 2f - 1f, x = s * (32f + 8f * Hash(i, 603)), head = 6f + 14f * Hash(i, 604) - (i % 4 < 2 ? 0f : 9f), size = 46f + 14f * Hash(i, 605);
                Transform n = Node("Mooring", Vector3.zero);
                Put(n, "Mast", iron, k =>
                {
                    Lattice(k, new Vector3(x, Mist - 4f, 0f), new Vector3(x, head - 3f, 0f), 2.6f, 2.6f, 0.36f, 12);
                    k.Lathe(new[] { new Vector2(1.6f, head - 3.4f), new Vector2(3.4f, head - 2.6f), new Vector2(3.4f, head - 2.2f), new Vector2(1.4f, head - 1.8f), new Vector2(1.1f, head + 0.6f), new Vector2(0f, head + 1.2f) }, 12, new Vector3(x, 0f, 0f), Quaternion.identity);
                    for (int c = 0; c < 10; c++) { float a = c * Tunnel.TwoPi / 10f, b = (c + 1f) * Tunnel.TwoPi / 10f; k.Beam(new Vector3(x + Mathf.Cos(a) * 3.3f, head - 1.1f, Mathf.Sin(a) * 3.3f), new Vector3(x + Mathf.Cos(b) * 3.3f, head - 1.1f, Mathf.Sin(b) * 3.3f), 0.13f); }
                });
                Put(n, "Stays", wire, k => { for (int c = 0; c < 4; c++) { float a = (c + 0.5f) * Mathf.PI * 0.5f; k.Beam(new Vector3(x, head - 4f, 0f), new Vector3(x + Mathf.Cos(a) * 15f, Mist - 1f, Mathf.Sin(a) * 15f), 0.13f); } });
                Put(n, "Mast Lamps", lamp, k => { for (int c = 0; c < 4; c++) k.Lump(new Vector3(x, head + 1.6f - c * 9f, c == 0 ? 0f : -1.7f), Vector3.one * 0.4f, Quaternion.identity, 0f, 6, 4); });
                if (i % 8 != 5)
                {
                    // She swings outward from the lane, never over it.
                    Transform h = Joint(n, new Vector3(x, head, 0f)); h.localRotation = Quaternion.Euler(-3f, 180f + s * (14f + 8f * Hash(i, 606)), 0f); h.localScale = Vector3.one * size;
                    Mesh[] m = Lifter(); var off = new Vector3(0f, 0f, -0.53f);
                    Part(h, "Envelope", m[0], skin[i % 3], off, Vector3.zero, Vector3.one); Part(h, "Frames", m[1], dark, off, Vector3.zero, Vector3.one); Part(h, "Car", m[2], iron, off, Vector3.zero, Vector3.one); Part(h, "Ports", m[3], lamp, off, Vector3.zero, Vector3.one);
                }
                Stream(n, new Vector3(0f, 0f, Back + (i + 0.5f) * Span / 8f));
            }
            // Aerials with nothing on them, thin, near the lane, to feel the speed by.
            for (int i = 0; i < 12; i++)
            {
                await Slices.Breath;
                float s = i % 2 * 2f - 1f, x = s * (20f + 5f * Hash(i, 607)), head = -9f + 17f * Hash(i, 608); int id = i;
                Transform n = Node("Aerial", Vector3.zero);
                Put(n, "Pole", dark, k => { k.Tube(new[] { new Vector3(x, Mist - 4f, 0f), new Vector3(x, head - 8f, 0f), new Vector3(x, head, 0f) }, new[] { 0.5f, 0.3f, 0.1f }, 6); for (int c = 0; c < 5; c++) k.Beam(new Vector3(x - 1.8f + 0.25f * c, head - 1.4f - c * 1.5f, 0f), new Vector3(x + 1.8f - 0.25f * c, head - 1.4f - c * 1.5f, 0f), 0.13f); });
                Put(n, "Tip", red, k => k.Lump(new Vector3(x, head + 0.3f, 0f), Vector3.one * 0.32f, Quaternion.identity, 0f, 6, 4));
                Stream(n, new Vector3(0f, 0f, Back + (i + 0.5f) * Span / 12f));
            }
        }

        /// <summary>The sun coming up through the mist behind the sky dock, its ring of berths and the ships hung in them.</summary>
        Transform SunDock()
        {
            Transform end = Node("The Sky Dock", Vector3.zero);
            Material[] sun = { Distant(t => new Color(1f, 0.7f, 0.5f)), Distant(t => new Color(1f, 0.8f, 0.6f) * 1.08f), Distant(t => new Color(1f, 0.91f, 0.76f) * 1.2f) };
            Material[] tone = Far(t => new Color(0.5f, 0.42f, 0.54f)), cloud = Far(t => new Color(0.98f, 0.76f, 0.7f));
            Material pane = Distant(t => new Color(1f, 0.86f, 0.6f) * 1.15f);
            var c0 = new Vector3(-6f, -4f, 28f); var way = new Vector3(-0.1f, 0.25f, 0.4f);
            for (int l = 0; l < 3; l++) { float r = 34f - l * 5f; Vector3 c = c0 + Vector3.back * l * 1.2f; Put(end, "Sun", sun[l], k => k.Tube(new[] { c, c + Vector3.forward * 0.5f }, new[] { r, r }, 56)); }
            var s = new Sculpt();
            var hub = new Vector3(5f, 8f, 4f);
            // The dock: a mast, a hub of decks, a ring on six spokes tipped toward us, berths off it.
            s.Tube(new[] { new Vector3(5f, -50f, 4f), new Vector3(5f, -10f, 4f), new Vector3(5f, 24f, 4f), new Vector3(5f, 44f, 4f) }, new[] { 5f, 2.8f, 2f, 0.3f }, 12);
            s.Lathe(new[] { new Vector2(2f, -6f), new Vector2(8f, -2.4f), new Vector2(9f, 0f), new Vector2(8f, 1.6f), new Vector2(4f, 2.4f), new Vector2(5.4f, 5f), new Vector2(5.4f, 6.4f), new Vector2(1.6f, 8f) }, 18, hub, Quaternion.identity);
            Vector3 On(float a, float r, float h = 0f) => hub + new Vector3(Mathf.Cos(a) * r, h + Mathf.Sin(a) * r * 0.22f, Mathf.Sin(a) * r * 0.5f);
            for (int i = 0; i < 48; i++) { float a = i * Tunnel.TwoPi / 48f, b = (i + 1f) * Tunnel.TwoPi / 48f; s.Beam(On(a, 34f), On(b, 34f), 1.8f).Beam(On(a, 30f, 0.4f), On(b, 30f, 0.4f), 0.8f); if (i % 2 == 0) s.Beam(On(a, 30f, 0.4f), On(b, 34f), 0.6f); }
            for (int i = 0; i < 6; i++) { float a = (i + 0.35f) * Tunnel.TwoPi / 6f; s.Beam(On(a, 7f), On(a, 34f), 1.4f).Beam(On(a, 3f, 18f), On(a, 33f, 0.6f), 0.36f).Beam(On(a, 34f, -5f), On(a, 34f, 5f), 1.4f); }
            Relief(end, s.Done("sky dock"), tone, way, 0.05f);
            for (int i = 0; i < 4; i++)
            {
                // Lift ships at the berths, end on and side on.
                float a = new[] { 0.35f, 2.9f, 3.9f, 5.6f }[i]; Transform h = Joint(end, On(a, 40f, -4f)); h.localRotation = Quaternion.Euler(0f, new[] { 78f, -64f, -100f, 60f }[i], 0f); h.localScale = Vector3.one * (26f + 5f * (i % 2));
                Mesh[] m = Lifter(); foreach (int p in new[] { 0, 2 }) Relief(h, m[p], tone, Quaternion.Inverse(h.localRotation) * way, p == 0 ? 0f : 0.2f);
            }
            Put(end, "Dock Lamps", pane, k => { for (int i = 0; i < 24; i++) { float a = (i + 0.5f) * Tunnel.TwoPi / 24f; k.Lump(On(a, 34f, -1.3f) + Vector3.back * 0.8f, Vector3.one * 0.42f, Quaternion.identity, 0f, 6, 4); } for (int i = 0; i < 11; i++) k.Box(hub + new Vector3((i - 5f) * 1.4f, -0.6f, -9.2f + 0.16f * (i - 5f) * (i - 5f)), new Vector3(0.7f, 0.9f, 0.3f)); });
            // Banks of cloud across the foot of it, crest beyond crest.
            for (int l = 0; l < 4; l++)
            {
                var b = new Sculpt(); int id = l;
                Vector3 P(int j) { float x = (j - 24f) * 4.6f; return new Vector3(x, -30f + (3 - id) * 6.4f + 3.4f * Mathf.Sin(x * 0.09f + id * 2.1f) + 1.9f * Mathf.Sin(x * 0.23f + id * 1.3f), 14f - (3 - id) * -3f - id * 7f); }
                for (int j = 0; j < 48; j++) { Vector3 p = P(j), q = P(j + 1); b.Face(p, q, q + new Vector3(0f, -5f, -2.6f), p + new Vector3(0f, -5f, -2.6f), new Vector3(0f, 0.6f, -1f)).Face(p + new Vector3(0f, -5f, -2.6f), q + new Vector3(0f, -5f, -2.6f), q + new Vector3(0f, -34f, -3.4f), p + new Vector3(0f, -34f, -3.4f), new Vector3(0f, 0.05f, -1f)); }
                Relief(end, b.Done("cloud bank"), cloud, new Vector3(0f, 1f, 0.2f), 0.1f);
            }
            Veil air = Before(end);
            air.Glow(c0 + Vector3.forward * 6f, new Vector3(200f, 170f, 1f), t => Dawn * 0.4f);
            air.Glow(c0 + Vector3.back * 44f, new Vector3(110f, 90f, 1f), t => Dawn * 0.16f);
            return end;
        }
    }
}
