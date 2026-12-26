using System;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Stage 83, The Undercity (RSG-T273): down through what Lastlight was built on. The Old Town, the first city, its gabled
    /// houses still standing along their canal under the deck of the one that replaced it; over the weir at its end to the Levels,
    /// two cliffs of flats facing each other across a drop, bridge under bridge, all the light there is coming up from below;
    /// and through a collar in the bedplate to the Footings, where the piles of the whole city stand in lit water and one well
    /// lets the day down to them. Stage 65 has the freight road, the cistern and the interchange, so there is none of those here.
    /// The stage's transit lines cross the lane with their towers at 22 to either side, and its lit window comes by on the left at
    /// 21 in the second district. Rain falls within 26 of the lane. The last district is pale, for the Basilisk's dark hulls.
    /// </summary>
    public sealed class Undercity : CityPlace
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() => Biomes.Own<Undercity>(83);

        static readonly Color Gas = new Color(1f, 0.66f, 0.28f), Deep = new Color(0.42f, 1f, 0.85f), Day = new Color(1f, 0.93f, 0.74f);
        const float Canal = -21f, Quay = -17.6f, Lit = -23.5f;

        protected override District[] Stretch() => new[]
        {
            new District
            {
                Name = "The Old Town", Build = OldTown, Mark = Minster, Up = 0f,
                Look = t =>
                {
                    t.Rock = new Color(0.42f, 0.28f, 0.25f); t.Accent = Gas;
                    t.Fog = new Color(0.13f, 0.068f, 0.075f); t.Background = new Color(0.036f, 0.02f, 0.032f);
                    t.FogStart = 30f; t.FogEnd = 158f;
                },
                Air = new Surrounds.Place { Banks = 30, Thick = 0.26f, Size = 28f, Tint = 0.2f, From = 200f, To = 340f }
            },
            new District
            {
                Name = "The Levels", From = 0.3f, Gate = Weir, Build = Levels, Mark = Riser, Up = 0f,
                Look = t =>
                {
                    t.Rock = new Color(0.27f, 0.32f, 0.45f); t.Accent = Deep;
                    t.Fog = new Color(0.055f, 0.1f, 0.165f); t.Background = new Color(0.018f, 0.03f, 0.066f);
                    t.FogStart = 30f; t.FogEnd = 160f;
                },
                Air = new Surrounds.Place { Banks = 34, Thick = 0.28f, Size = 34f, Tint = 0.4f, From = 205f, To = 335f }
            },
            new District
            {
                Name = "The Footings", From = 0.62f, Gate = Collar, Build = Footings, Mark = DayWell, Up = 0f,
                Look = t =>
                {
                    t.Rock = new Color(0.5f, 0.58f, 0.57f); t.Accent = Day;
                    t.Fog = new Color(0.33f, 0.45f, 0.44f); t.Background = new Color(0.2f, 0.29f, 0.29f);
                    t.FogStart = 34f; t.FogEnd = 178f;
                },
                Air = new Surrounds.Place { Banks = 26, Thick = 0.24f, Size = 34f, Pale = 0.4f, Tint = 0.12f, From = 200f, To = 340f }
            }
        };

        new Material Masonry(float how, Color tint, float tile = 5f) => Solid(t => Color.Lerp(t.Rock, tint, 0.6f) * how, 0.09f, Surface.Stone, tile);

        // ---------------------------------------------------------------- the Old Town

        const int Houses = 7;

        /// <summary>
        /// One of the old houses: its front at x 0 looking along -x, 11 deep, wide along z, on y 0. The gable is stepped, curved
        /// or plain. Its meshes are the walls, the dressed stone, the roof and the panes, lit and dark.
        /// </summary>
        static Mesh[] House(int kind) => new[] { One(kind, 0), One(kind, 1), One(kind, 2), One(kind, 3), One(kind, 4) };
        static Mesh One(int kind, int part) => MeshKit.Keep($"old house{kind}/{part}", () => Built(kind)[part]);
        static float Broad(int kind) => 7.4f + 2.6f * Hash(kind, 500);

        static Mesh[] Built(int kind)
        {
            Sculpt wall = new Sculpt(), stone = new Sculpt(), roof = new Sculpt(), lit = new Sculpt(), dark = new Sculpt();
            const float deep = 11f, floor = 3.9f;
            float w = Broad(kind) * 0.5f, eaves = 4f + floor * (3 + kind % 3), ridge = eaves + w * 1.35f;
            wall.Box(new Vector3(deep * 0.5f, eaves * 0.5f, 0f), new Vector3(deep, eaves, w * 2f));
            // The gable, front and back, and the roof between them.
            for (int e = 0; e < 2; e++)
            {
                float x = e == 0 ? 0f : deep; var o = new Vector3(e == 0 ? -1f : 1f, 0f, 0f);
                wall.Face(new Vector3(x, eaves, -w), new Vector3(x, eaves, w), new Vector3(x, ridge, 0.02f), new Vector3(x, ridge, -0.02f), o);
            }
            for (int e = -1; e <= 1; e += 2)
                roof.Face(new Vector3(0.5f, eaves - 0.5f, e * (w + 0.5f)), new Vector3(deep + 0.3f, eaves - 0.5f, e * (w + 0.5f)), new Vector3(deep + 0.3f, ridge + 0.2f, 0f), new Vector3(0.5f, ridge + 0.2f, 0f), new Vector3(0f, 1f, e));
            if (kind % 3 == 0)
                for (int k = 0; k < 6; k++) { float y = Mathf.Lerp(eaves, ridge, k / 6f), z = w * (1f - k / 6f); wall.Box(new Vector3(0.1f, y + 0.7f, 0f), new Vector3(0.9f, w * 0.25f + 0.9f, z * 2f - 0.1f)); stone.Box(new Vector3(0.1f, y + 1.23f + w * 0.125f, 0f), new Vector3(1.2f, 0.36f, z * 2f + 0.1f)); }
            else if (kind % 3 == 1)
            {
                // Swept up to a neck with a cap on it.
                var line = new[] { new Vector2(w - 0.1f, eaves), new Vector2(w - 0.16f, eaves + 1.3f), new Vector2(w * 0.62f, eaves + 2.2f), new Vector2(w * 0.5f, eaves + 3.6f), new Vector2(w * 0.5f, ridge + 0.6f), new Vector2(w * 0.3f, ridge + 1.5f), new Vector2(0.02f, ridge + 2f) };
                for (int k = 0; k + 1 < line.Length; k++)
                {
                    Vector2 a = line[k], b = line[k + 1];
                    wall.Face(new Vector3(-0.4f, a.y, -a.x), new Vector3(-0.4f, a.y, a.x), new Vector3(-0.4f, b.y, b.x), new Vector3(-0.4f, b.y, -b.x), Vector3.left).Face(new Vector3(0.6f, a.y, -a.x), new Vector3(0.6f, a.y, a.x), new Vector3(0.6f, b.y, b.x), new Vector3(0.6f, b.y, -b.x), Vector3.right);
                    for (int e = -1; e <= 1; e += 2) stone.Beam(new Vector3(0.1f, a.y, e * a.x), new Vector3(0.1f, b.y, e * b.x), 1.16f);
                }
            }
            else for (int e = -1; e <= 1; e += 2) stone.Beam(new Vector3(0f, eaves - 0.6f, e * (w + 0.3f)), new Vector3(0f, ridge + 0.5f, 0f), 0.8f);
            // Courses, quoins, a hoist beam in the gable, the door with its steps and hood.
            for (int f = 0; f < 3 + kind % 3; f++) stone.Box(new Vector3(-0.06f, 4f + f * floor, 0f), new Vector3(0.5f, 0.34f, w * 2f - 0.1f));
            for (int e = -1; e <= 1; e += 2) stone.Box(new Vector3(0.12f, eaves * 0.5f - 0.2f, e * (w - 0.42f)), new Vector3(0.62f, eaves, 0.72f));
            stone.Box(new Vector3(0f, 0.4f, 0f), new Vector3(0.7f, 1.1f, w * 2f - 0.3f)).Beam(new Vector3(-2f, eaves + w * 0.74f, 0f), new Vector3(1f, eaves + w * 0.74f, 0f), 0.36f);
            float door = (kind % 2 - 0.5f) * w;
            stone.Box(new Vector3(-0.9f, 0.32f, door), new Vector3(1.9f, 0.62f, 2.4f)).Box(new Vector3(-0.5f, 3.5f, door), new Vector3(1.3f, 0.26f, 2.3f));
            dark.Box(new Vector3(-0.1f, 2f, door), new Vector3(0.5f, 2.7f, 1.4f));
            // Windows with sills, some lit; a round one in the gable.
            for (int f = 0; f < 3 + kind % 3; f++)
                for (int c = 0; c < 3; c++)
                {
                    float z = (c - 1f) * w * 0.6f, y = f * floor + (f == 0 ? 2.3f : 2.1f) + (f == 0 ? 0f : 0.15f);
                    if (f == 0 && Mathf.Abs(z - door) < 1.6f) continue;
                    bool on = Hash(kind * 31 + f * 7 + c, 501) > 0.52f;
                    (on ? lit : dark).Box(new Vector3(-0.02f, y, z), new Vector3(0.24f, 2.2f, w * 0.34f));
                    stone.Box(new Vector3(-0.2f, y - 1.25f, z), new Vector3(0.7f, 0.24f, w * 0.34f + 0.6f)).Box(new Vector3(-0.14f, y + 1.25f, z), new Vector3(0.5f, 0.3f, w * 0.34f + 0.4f)).Box(new Vector3(-0.16f, y, z), new Vector3(0.18f, 2.2f, 0.14f));
                }
            (kind % 2 == 0 ? lit : dark).Box(new Vector3(-0.02f, eaves + w * 0.36f, 0f), new Vector3(0.2f, 1.5f, 1.1f));
            // Chimneys with their pots.
            for (int e = -1; e <= 1; e += 2) { stone.Box(new Vector3(deep * (0.3f + 0.4f * (e > 0 ? 1f : 0f)), ridge - 0.4f, e * w * 0.42f), new Vector3(1.3f, 5f, 1.1f)); for (int k = -1; k <= 1; k += 2) stone.Rod(new Vector3(deep * (0.3f + 0.4f * (e > 0 ? 1f : 0f)) + k * 0.32f, ridge + 2f, e * w * 0.42f), new Vector3(deep * (0.3f + 0.4f * (e > 0 ? 1f : 0f)) + k * 0.32f, ridge + 3f, e * w * 0.42f), 0.22f, 6); }
            return new[] { wall.Done("old house"), stone.Done("old house stone"), roof.Done("old house roof"), lit.Done("old house lit"), dark.Done("old house dark") };
        }

        async void OldTown()
        {
            Material[] wall = { Masonry(1f, new Color(0.45f, 0.19f, 0.13f)), Masonry(0.95f, new Color(0.5f, 0.36f, 0.23f)), Masonry(0.9f, new Color(0.3f, 0.2f, 0.2f)), Masonry(1f, new Color(0.42f, 0.41f, 0.36f)) };
            Material[] slate = { Solid(t => new Color(0.17f, 0.16f, 0.21f), 0.07f, Surface.Plate, 2.4f), Solid(t => new Color(0.3f, 0.14f, 0.1f), 0.07f, Surface.Plate, 2.4f) };
            Material dressed = Worn(t => new Color(0.4f, 0.33f, 0.28f), 0.09f, 5f), pane = Shine(t => new Color(1f, 0.64f, 0.28f) * 0.95f), blind = Solid(t => new Color(0.05f, 0.045f, 0.06f), 0.05f), kerb = Masonry(0.72f, new Color(0.36f, 0.33f, 0.32f), 6f);
            Material iron = Iron(0.34f), lamp = Shine(t => t.Accent * 1.9f), above = Concrete(0.6f, 16f), strip = Shine(t => new Color(0.75f, 0.86f, 1f) * 0.9f), hull = Felt(t => new Color(0.2f, 0.13f, 0.1f), 0.08f, 4f), green = Solid(t => new Color(0.12f, 0.26f, 0.23f), 0.09f, Surface.Plate, 4f);
            Water(Canal, Solid(t => t.Fog * 0.55f, 0.1f), 0.5f);
            // The quays, stone to the water, a kerb along the top of each.
            for (int s = -1; s <= 1; s += 2)
            {
                await Slices.Breath;
                float e = s;
                Loft("Quay", Span * 0.25f, 5, r => new[] { new Vector2(e * 19.6f, Canal - 2f), new Vector2(e * 20.1f, Quay + 0.5f), new Vector2(e * 21.2f, Quay + 0.5f), new Vector2(e * 21.2f, Quay), new Vector2(e * 27f, Quay), new Vector2(e * 140f, Quay + 1f) }, new[] { kerb, dressed }, (r, k) => k == 1 || k == 2 ? 1 : 0, -s);
            }
            // Two rows of houses either side, the front ones shoulder to shoulder, the ones behind taller and seen over them.
            await Slices.Breath;
            for (int side = -1; side <= 1; side += 2)
                for (int row = 0; row < 2; row++)
                {
                    float at = 0f; int i = side + 40 + row * 60;
                    while (at < Span - 5f)
                    {
                        int kind = (i * 5 + i / 7) % Houses; float w = Broad(kind), left = Span - at;
                        float size = row == 0 ? 1f : 1.5f, wide = w * size;
                        if (left < wide + 6f) wide = left;
                        Transform n = Node("House", Vector3.zero), h = Joint(n, new Vector3(side * (row == 0 ? 27f + 0.8f * Hash(i, 502) : 45f + 4f * Hash(i, 503)), Quay - 0.1f + row * 0.9f, 0f));
                        h.localRotation = Quaternion.Euler(0f, side > 0 ? 0f : 180f, 0f);
                        h.localScale = new Vector3(size, size * (0.92f + 0.18f * Hash(i, 504)), wide / w * 0.995f);
                        Mesh[] m = House(kind);
                        Part(h, "Walls", m[0], wall[(i * 3 + kind) % 4], Vector3.zero, Vector3.zero, Vector3.one); if (row == 0) Part(h, "Dressings", m[1], dressed, Vector3.zero, Vector3.zero, Vector3.one); Part(h, "Slates", m[2], slate[i % 2], Vector3.zero, Vector3.zero, Vector3.one);
                        Part(h, "Panes", m[3], pane, Vector3.zero, Vector3.zero, Vector3.one); Part(h, "Blind Panes", m[4], blind, Vector3.zero, Vector3.zero, Vector3.one);
                        Stream(n, new Vector3(0f, 0f, Back + at + wide * 0.5f));
                        at += wide; i++;
                    }
                }
            // Gas lamps, bollards and moored barges down the quays.
            for (int i = 0; i < 18; i++)
            {
                await Slices.Breath;
                float s = i % 2 * 2f - 1f, x = s * 22.4f;
                Transform n = Node("Quay Lamp", Vector3.zero);
                Put(n, "Post", iron, k => k.Tube(new[] { new Vector3(x, Quay - 0.2f, 0f), new Vector3(x, Quay + 0.8f, 0f), new Vector3(x, Quay + 1f, 0f), new Vector3(x, Quay + 5.6f, 0f) }, new[] { 0.42f, 0.32f, 0.15f, 0.11f }, 7).Beam(new Vector3(x - 0.6f, Quay + 5f, 0f), new Vector3(x + 0.6f, Quay + 5f, 0f), 0.09f).Lathe(new[] { new Vector2(0.5f, 6.7f), new Vector2(0.62f, 6.75f), new Vector2(0.12f, 7.4f), new Vector2(0f, 7.5f) }, 6, new Vector3(x, Quay, 0f), Quaternion.identity).Rod(new Vector3(x - s * 1.4f, Quay - 0.2f, 5f), new Vector3(x - s * 1.4f, Quay + 1.2f, 5f), 0.32f, 7));
                Put(n, "Flame", lamp, k => k.Lump(new Vector3(x, Quay + 6.2f, 0f), new Vector3(0.36f, 0.5f, 0.36f), Quaternion.identity, 0f, 6, 4));
                Aim(Stream(n, new Vector3(0f, 0f, Back + (i / 2 + 0.5f * (i % 2)) * Span / 9f)));
            }
            for (int i = 0; i < 8; i++)
            {
                await Slices.Breath;
                float s = i % 2 * 2f - 1f; int seed = i;
                Transform n = Node("Barge", Vector3.zero), b = Joint(n, new Vector3(s * 17.9f, Canal - 0.9f, 0f));
                b.localRotation = Quaternion.Euler(0f, i % 3 == 0 ? 180f : 0f, 0f);
                Put(b, "Hull", i % 2 == 0 ? hull : green, k => Rows(k, new[] { new Vector4(-8f, 0.8f, 0.6f, 2.1f), new Vector4(-6.6f, 1.5f, 0f, 1.9f), new Vector4(5.6f, 1.5f, 0f, 1.9f), new Vector4(8.4f, 0.3f, 0.9f, 2.5f) }));
                Put(b, "Cabin", i % 2 == 0 ? green : hull, k => k.Box(new Vector3(0f, 2.3f, -3.6f), new Vector3(2f, 1f, 4.6f)).Box(new Vector3(0f, 2.95f, -3.6f), new Vector3(2.3f, 0.2f, 5f)).Rod(new Vector3(0.4f, 2.9f, -2f), new Vector3(0.4f, 4.1f, -2f), 0.14f, 6).Beam(new Vector3(0f, 2.4f, -0.8f), new Vector3(0f, 2.7f, 6f), 0.18f));
                Put(b, "Ports", pane, k => { for (int e = -1; e <= 1; e += 2) for (int c = 0; c < 3; c++) k.Box(new Vector3(e * 1.02f, 2.35f, -5f + c * 1.4f), new Vector3(0.1f, 0.42f, 0.6f)); });
                Aim(Stream(n, new Vector3(0f, 0f, Back + (i + 0.3f) * Span / 8f)));
            }
            // What was put on top of it: piers come down between the houses and carry the deck of the next city, slot after slot of it.
            for (int i = 0; i < 6; i++)
            {
                await Slices.Breath;
                Transform n = Node("Deck Above", Vector3.zero);
                Put(n, "Deck", above, k =>
                {
                    k.Box(new Vector3(0f, 47f, 0f), new Vector3(210f, 4.4f, 24f));
                    for (int e = -1; e <= 1; e += 2)
                    {
                        k.Tube(new[] { new Vector3(e * 41f, Quay - 1f, 0f), new Vector3(e * 41f, 32f, 0f), new Vector3(e * 39f, 40f, 0f), new Vector3(e * 36f, 45.2f, 0f) }, new[] { 2.8f, 2.8f, 4.4f, 9f }, 10);
                        k.Box(new Vector3(0f, 43.6f, e * 8.6f), new Vector3(200f, 3.2f, 1.6f));
                    }
                    for (int c = -4; c <= 4; c++) if (Mathf.Abs(c) != 2) k.Box(new Vector3(c * 18f, 44f, 0f), new Vector3(1.4f, 2.2f, 16f));
                });
                Put(n, "Pipes", iron, k => { for (int c = 0; c < 4; c++) k.Rod(new Vector3(-90f, 41.4f - c % 2 * 0.9f, -7f + c * 4.4f), new Vector3(90f, 41.4f - c % 2 * 0.9f, -7f + c * 4.4f), 0.5f, 7); });
                Put(n, "Strip Lamps", strip, k => { for (int c = -3; c <= 3; c++) k.Box(new Vector3(c * 14f + 7f, 41.8f, -8.6f), new Vector3(5f, 0.26f, 0.5f)); });
                Aim(Stream(n, new Vector3(0f, 0f, Back + (i + 0.5f) * Span / 6f)));
            }
        }

        /// <summary>The old minster at the head of the canal. The new city stands on its two towers.</summary>
        Transform Minster()
        {
            Transform end = Node("The Minster", Vector3.zero);
            Material[] tone = Far(t => new Color(0.74f, 0.42f, 0.3f)), over = Far(t => new Color(0.36f, 0.3f, 0.42f));
            Material glass = Distant(t => new Color(1f, 0.68f, 0.32f) * 1.15f), deepGlass = Distant(t => new Color(0.85f, 0.32f, 0.16f)), small = Distant(t => new Color(1f, 0.76f, 0.42f)), cold = Distant(t => new Color(0.6f, 0.75f, 1f) * 0.7f);
            var sun = new Vector3(-0.5f, 0.2f, -0.8f);
            var s = new Sculpt();
            for (int e = -1; e <= 1; e += 2)
            {
                // A tower in five stages, buttressed at its corners.
                float x = e * 21f;
                s.Pier(new Vector3(x, -24f, 6f), new[] { new Vector3(0f, 8.4f, 8f), new Vector3(16f, 8.4f, 8f), new Vector3(16.4f, 7.8f, 7.4f), new Vector3(33f, 7.8f, 7.4f), new Vector3(33.4f, 7.2f, 6.8f), new Vector3(54f, 7.2f, 6.8f), new Vector3(55f, 8.2f, 7.8f), new Vector3(58f, 8.2f, 7.8f) }, 0.6f, Quaternion.identity);
                for (int c = -1; c <= 1; c += 2) for (int l = 0; l < 3; l++) s.Box(new Vector3(x + c * 7.6f, -24f + 9f + l * 17f, -2.4f + l * 0.6f), new Vector3(2.6f - l * 0.4f, 18.4f + l * 0.6f, 3.6f - l * 0.6f));
                for (int l = 0; l < 2; l++) s.Box(new Vector3(x, -7.6f + l * 17f, -2.2f + l * 0.6f), new Vector3(15f, 1.2f, 2.2f));
                // Arches hollowed in each stage stand as ribs.
                for (int c = 0; c < 3; c++) for (int l = 1; l < 3; l++) s.Beam(new Vector3(x + (c - 1f) * 4f, -6f + (l - 1) * 17f, -2.4f), new Vector3(x + (c - 1f) * 4f, 7f + (l - 1) * 19f, -1.9f), 0.7f);
                s.Beam(new Vector3(x - 7f, 34f, 0f), new Vector3(x - 14f, 40f, 0f), 2f).Beam(new Vector3(x + 7f, 34f, 0f), new Vector3(x + 14f, 40f, 0f), 2f);
                // Aisles, lower, to either side, with flying buttresses over them.
                s.Box(new Vector3(e * 37f, -14f, 12f), new Vector3(18f, 20f, 8f)).Beam(new Vector3(e * 29f, 12f, 8f), new Vector3(e * 45f, -4f, 8f), 1.6f).Box(new Vector3(e * 45.6f, -11f, 7f), new Vector3(2.6f, 26f, 4f));
            }
            // The west front between them: gable, arches round the great window, three doors.
            s.Box(new Vector3(0f, -8f, 8f), new Vector3(27f, 34f, 6f)).Face(new Vector3(-13.4f, 9f, 5f), new Vector3(13.4f, 9f, 5f), new Vector3(0.1f, 27f, 5f), new Vector3(-0.1f, 27f, 5f), Vector3.back);
            for (int e = -1; e <= 1; e += 2) s.Beam(new Vector3(e * 14f, 8.4f, 4f), new Vector3(0f, 28f, 4f), 1.5f);
            Vector2 Arch(float w, float foot, float spring, float u)
            {
                // Pointed: two arcs struck from the opposite springings.
                if (u < 0.3f) return new Vector2(-w, Mathf.Lerp(foot, spring, u / 0.3f));
                if (u > 0.7f) return new Vector2(w, Mathf.Lerp(spring, foot, (u - 0.7f) / 0.3f));
                float a = Mathf.InverseLerp(0.3f, 0.5f, u < 0.5f ? u : 1f - u) * 60f * Mathf.Deg2Rad, x = w - 2f * w * Mathf.Cos(a);
                return new Vector2(u < 0.5f ? x : -x, spring + 2f * w * Mathf.Sin(a));
            }
            for (int l = 0; l < 3; l++) for (int i = 0; i < 24; i++) { Vector2 a = Arch(9.4f + l * 1.1f, -9f, 5f, i / 24f), b = Arch(9.4f + l * 1.1f, -9f, 5f, (i + 1f) / 24f); s.Beam(new Vector3(a.x, a.y, 4f - l * 0.7f), new Vector3(b.x, b.y, 4f - l * 0.7f), 1f); }
            for (int d = -1; d <= 1; d++) for (int l = 0; l < 2; l++) for (int i = 0; i < 12; i++) { Vector2 a = Arch(3f + l, -23f, -17f, i / 12f), b = Arch(3f + l, -23f, -17f, (i + 1f) / 12f); s.Beam(new Vector3(d * 8.6f + a.x, a.y, 3.8f - l * 0.8f), new Vector3(d * 8.6f + b.x, b.y, 3.8f - l * 0.8f), 0.8f); }
            Relief(end, s.Done("minster"), tone, sun, 0.04f);
            // The window: lights and tracery with the lamps on behind them.
            Put(end, "Great Window", glass, k => { for (int i = 0; i < 24; i++) { Vector2 a = Arch(8.9f, -9f, 5f, i / 24f), b = Arch(8.9f, -9f, 5f, (i + 1f) / 24f); k.Face(new Vector3(a.x, a.y, 4.4f), new Vector3(b.x, b.y, 4.4f), new Vector3(0f, 0f, 4.4f), new Vector3(0f, 0f, 4.4f), Vector3.back); } });
            Put(end, "Tracery", deepGlass, k => { for (int c = -3; c <= 3; c++) k.Beam(new Vector3(c * 2.4f, -9f, 3.7f), new Vector3(c * 2.4f, 6f, 3.7f), 0.36f); k.Hoop(new Vector3(0f, 11f, 3.5f), Vector3.right, Vector3.up, 4f, 0.4f, 24, 5); for (int i = 0; i < 6; i++) { float a = i * Tunnel.TwoPi / 6f; k.Beam(new Vector3(0f, 11f, 3.5f), new Vector3(Mathf.Cos(a) * 4f, 11f + Mathf.Sin(a) * 4f, 3.5f), 0.3f); } k.Beam(new Vector3(-9f, 4.6f, 3.6f), new Vector3(9f, 4.6f, 3.6f), 0.4f).Beam(new Vector3(-9f, -2f, 3.6f), new Vector3(9f, -2f, 3.6f), 0.4f); });
            Put(end, "Doors", small, k => { for (int d = -1; d <= 1; d++) k.Box(new Vector3(d * 8.6f, -19.4f, 4.6f), new Vector3(d == 0 ? 4.6f : 2f, 7f, 0.4f)); for (int e = -1; e <= 1; e += 2) for (int l = 0; l < 2; l++) for (int c = 0; c < 2; c++) k.Box(new Vector3(e * 21f + (c - 0.5f) * 4f, 1f + l * 18f, -1.55f + l * 0.6f), new Vector3(1f, 5.4f, 0.4f)); });
            // The deck of the new city, and the feet of its towers, on the old ones' heads.
            var deck = new Sculpt().Box(new Vector3(0f, 41f, 10f), new Vector3(170f, 5f, 16f)).Box(new Vector3(0f, 37.6f, 6f), new Vector3(170f, 2f, 3f));
            for (int i = 0; i < 11; i++) deck.Box(new Vector3((i - 5f) * 13f, 60f, 12f + i % 2 * 3f), new Vector3(7f + 3f * Hash(i, 505), 36f, 8f));
            for (int i = 0; i < 14; i++) deck.Beam(new Vector3((i - 7f) * 11f, 38f, 4f), new Vector3((i - 6f) * 11f, 34.6f, 4f), 0.6f);
            Relief(end, deck.Done("deck on the minster"), over, new Vector3(0f, -0.6f, -0.8f), 0.08f);
            Put(end, "Deck Lamps", cold, k => { for (int i = 0; i < 40; i++) k.Box(new Vector3(-72f + i * 3.7f, 40f + 3f * Hash(i, 506), 1.6f), new Vector3(1f, 0.5f, 0.3f)); });
            // The town's roofs before it.
            var town = new Sculpt();
            for (int i = 0; i < 22; i++) { float s2 = i % 2 * 2f - 1f, x = s2 * (15f + i / 2 * 5.4f), h = 6f + 7f * Hash(i, 507), w = 2.8f; town.Box(new Vector3(x, -24f + h * 0.5f, -6f - i % 3 * 2f), new Vector3(w * 2f, h, 5f)).Face(new Vector3(x - w, -24f + h, -8.5f - i % 3 * 2f), new Vector3(x + w, -24f + h, -8.5f - i % 3 * 2f), new Vector3(x + 0.05f, -24f + h + 4f, -8.5f - i % 3 * 2f), new Vector3(x - 0.05f, -24f + h + 4f, -8.5f - i % 3 * 2f), Vector3.back); }
            Relief(end, town.Done("town below the minster"), Far(t => new Color(0.4f, 0.22f, 0.2f)), sun, 0.04f);
            Put(end, "Town Panes", small, k => { for (int i = 0; i < 22; i++) { float s2 = i % 2 * 2f - 1f, x = s2 * (15f + i / 2 * 5.4f); for (int c = 0; c < 2; c++) if (Hash(i * 2 + c, 508) > 0.4f) k.Box(new Vector3(x + (c - 0.5f) * 2f, -21f + 3f * Hash(i, 509), -8.7f - i % 3 * 2f), new Vector3(0.7f, 1.1f, 0.2f)); } });
            Veil air = Before(end);
            air.Glow(new Vector3(0f, -2f, 22f), new Vector3(120f, 100f, 1f), t => new Color(1f, 0.42f, 0.2f) * 0.32f);
            air.Glow(new Vector3(0f, 2f, -12f), new Vector3(44f, 52f, 1f), t => new Color(1f, 0.6f, 0.3f) * 0.22f);
            return end;
        }

        // ---------------------------------------------------------------- the weir

        /// <summary>The dam at the end of the canal: masonry with one arch through it, water going over the crest either side.</summary>
        async void Weir()
        {
            Transform g = Node("The Weir", Vector3.zero);
            Material stone = Masonry(0.95f, new Color(0.36f, 0.34f, 0.36f), 8f), dressed = Worn(t => new Color(0.5f, 0.5f, 0.52f), 0.1f, 6f), water = Solid(t => Color.Lerp(t.Accent, new Color(0.7f, 0.85f, 0.9f), 0.6f) * 0.55f, 0.24f), iron = Iron(0.4f), lamp = Shine(t => Gas * 1.8f);
            const float half = 15.2f, spring = 2f, foot = -17f, far = 12f;
            Vector2 Hole(int i)
            {
                // Down one side, along the sill, up the other and round the arch.
                float u = i / 40f;
                if (u <= 0.5f) { float a = u * 2f * Mathf.PI; return new Vector2(Mathf.Cos(a) * half, spring + Mathf.Sin(a) * half); }
                if (u <= 0.65f) return new Vector2(-half, Mathf.Lerp(spring, foot, (u - 0.5f) / 0.15f));
                if (u <= 0.85f) return new Vector2(Mathf.Lerp(-half, half, (u - 0.65f) / 0.2f), foot);
                return new Vector2(half, Mathf.Lerp(foot, spring, (u - 0.85f) / 0.15f));
            }
            Vector2 Rim(int i) { Vector2 p = Hole(i) - new Vector2(0f, -4f); float k = Mathf.Min(88f / Mathf.Max(0.01f, Mathf.Abs(p.x)), (p.y > 0f ? 28f : 66f) / Mathf.Max(0.01f, Mathf.Abs(p.y))); return p * k + new Vector2(0f, -4f); }
            await Slices.Breath;
            Part(g, "Dam", new Sculpt().With(s =>
            {
                for (int i = 0; i < 40; i++)
                {
                    Vector2 a = Hole(i), b = Hole(i + 1), c = Rim(i), d = Rim(i + 1), m = (a + b) * -1f;
                    s.Face(new Vector3(a.x, a.y, 0f), new Vector3(b.x, b.y, 0f), new Vector3(d.x, d.y, 0f), new Vector3(c.x, c.y, 0f), Vector3.back).Face(new Vector3(a.x, a.y, far), new Vector3(b.x, b.y, far), new Vector3(d.x, d.y, far), new Vector3(c.x, c.y, far), Vector3.forward);
                    s.Face(new Vector3(a.x, a.y, 0f), new Vector3(b.x, b.y, 0f), new Vector3(b.x, b.y, far), new Vector3(a.x, a.y, far), new Vector3(m.x, m.y - 8f, 0f)).Face(new Vector3(c.x, c.y, 0f), new Vector3(d.x, d.y, 0f), new Vector3(d.x, d.y, far), new Vector3(c.x, c.y, far), new Vector3(-m.x, -m.y, 0f));
                }
                for (int c = -3; c <= 3; c++) if (Mathf.Abs(c) > 1) s.Box(new Vector3(c * 14f, -20f, -1.4f), new Vector3(5f, 84f, 3.4f)).Box(new Vector3(c * 14f, -46f, -3f), new Vector3(6.4f, 44f, 6f));
            }).Done("weir"), stone, Vector3.zero, Vector3.zero, Vector3.one);
            await Slices.Breath;
            Part(g, "Voussoirs", new Sculpt().With(s =>
            {
                for (int i = 0; i < 19; i++) { float a = (i + 0.5f) / 19f * Mathf.PI, w = i == 9 ? 3.4f : 2.3f; s.Box(new Vector3(Mathf.Cos(a) * (half + 1.5f), spring + Mathf.Sin(a) * (half + 1.5f), -0.6f), new Vector3(w, 2.44f, 1.9f), Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg)); }
                for (int e = -1; e <= 1; e += 2) for (int k = 0; k < 8; k++) s.Box(new Vector3(e * (half + 1.4f + 0.3f * (k % 2)), spring - 1.2f - k * 2.4f, -0.5f), new Vector3(2.4f + 0.6f * (k % 2), 2.3f, 1.8f));
                s.Box(new Vector3(0f, 25.2f, 5f), new Vector3(178f, 2f, 15f)).Box(new Vector3(0f, 22f, -0.9f), new Vector3(176f, 0.8f, 2.4f));
                for (int k = -14; k <= 14; k++) s.Box(new Vector3(k * 6f, 27f, -1.6f), new Vector3(1f, 1.8f, 1f));
                s.Box(new Vector3(0f, 28.1f, -1.6f), new Vector3(174f, 0.5f, 1.4f));
            }).Done("weir dressings"), dressed, Vector3.zero, Vector3.zero, Vector3.one);
            // The falls, in tongues, each its own depth off the wall.
            await Slices.Breath;
            Part(g, "Falls", new Sculpt().With(s =>
            {
                for (int e = -1; e <= 1; e += 2)
                    for (int c = 0; c < 7; c++)
                    {
                        float x = e * (23f + c / 2 * 14f + c % 2 * 5f), w = 1.5f + 1.1f * Hash(c, 510 + e);
                        if (c / 2 * 14f + 23f > 80f) continue;
                        for (int k = 0; k < 7; k++) { float a = k / 7f, b = (k + 1f) / 7f; Vector3 P(float u, float q) => new Vector3(x + q * w * (1f + 0.5f * u + 0.1f * Mathf.Sin(u * 20f + c)), 24f - 92f * u * u - 3f * u, 13.4f + 6f * Mathf.Sqrt(u) + 0.3f * c - (q == 0f ? 0f : 0.7f)); s.Face(P(a, -1f), P(a, 0f), P(b, 0f), P(b, -1f), Vector3.forward).Face(P(a, 0f), P(a, 1f), P(b, 1f), P(b, 0f), Vector3.forward); }
                    }
            }).Done("weir falls"), water, Vector3.zero, Vector3.zero, Vector3.one);
            await Slices.Breath;
            Part(g, "Sluice Gear", new Sculpt().With(s => { for (int e = -1; e <= 1; e += 2) for (int k = 0; k < 2; k++) { float x = e * (21f + k * 14f); s.Beam(new Vector3(x - 1.6f, 25f, 3f), new Vector3(x - 1.6f, 34f, 3f), 0.6f).Beam(new Vector3(x + 1.6f, 25f, 3f), new Vector3(x + 1.6f, 34f, 3f), 0.6f).Box(new Vector3(x, 34.3f, 3f), new Vector3(5f, 0.9f, 2f)).Hoop(new Vector3(x, 31f, 1.6f), Vector3.right, Vector3.up, 2f, 0.2f, 16, 5).Rod(new Vector3(x, 26f, 3f), new Vector3(x, 36.4f, 3f), 0.3f, 6); } }).Done("sluice gear"), iron, Vector3.zero, Vector3.zero, Vector3.one);
            await Slices.Breath;
            Part(g, "Lamps", new Sculpt().With(s => { for (int e = -1; e <= 1; e += 2) for (int k = 0; k < 4; k++) s.Lump(new Vector3(e * (17.6f + k * 14f), k == 0 ? 3f : 20f, -2.2f), new Vector3(0.5f, 0.7f, 0.5f), Quaternion.identity, 0f, 6, 4); }).Done("weir lamps"), lamp, Vector3.zero, Vector3.zero, Vector3.one);
            await Slices.Breath;
            Portal(g, 0f);
        }

        // ---------------------------------------------------------------- the Levels

        /// <summary>A stack of flats 60 up and 76 down, its landings toward -x at x 0. Walls, concrete, iron, lit panes, washing.</summary>
        static Mesh Flats(int kind, int part) => MeshKit.Keep($"flats{kind}/{part}", () => Stacked(kind)[part]);
        static Mesh[] Stacked(int kind)
        {
            Sculpt wall = new Sculpt(), slab = new Sculpt(), iron = new Sculpt(), lit = new Sculpt(), cloth = new Sculpt();
            const float floor = 6.2f; const int from = -11, to = 9;
            wall.Box(new Vector3(7f, (from + to) * 0.5f * floor, 0f), new Vector3(12f, (to - from) * floor, 11.4f));
            for (int e = -1; e <= 1; e += 2) slab.Box(new Vector3(6f, (from + to) * 0.5f * floor, e * 6f), new Vector3(11.4f, (to - from) * floor + 3f, 0.9f));
            for (int f = from; f < to; f++)
            {
                int seed = kind * 40 + f + 20; float y = f * floor, o = 1.6f + 2.4f * Mathf.Floor(Hash(seed, 511) * 3f) * 0.5f;
                bool shut = Hash(seed, 512) < 0.24f;
                if (shut)
                {
                    // Built out by whoever lives there.
                    wall.Box(new Vector3(-o * 0.45f + 0.6f, y + 2.6f, 0.4f), new Vector3(o + 1f, 4.6f, 9.4f)); slab.Box(new Vector3(-o * 0.5f + 0.5f, y + 5.1f, 0.4f), new Vector3(o + 1.8f, 0.34f, 10f));
                    lit.Box(new Vector3(-o * 0.95f - 0.05f, y + 2.9f, -1.6f), new Vector3(0.24f, 1.8f, 2.6f));
                    iron.Rod(new Vector3(-o * 0.5f, y + 5.2f, 3f), new Vector3(-o * 0.5f, y + 7.2f, 3f), 0.2f, 5);
                    continue;
                }
                slab.Box(new Vector3(0.9f - o * 0.5f, y, 0f), new Vector3(o + 1.2f, 0.42f, 11f));
                iron.Beam(new Vector3(0.2f - o, y + 1.5f, -5.4f), new Vector3(0.2f - o, y + 1.5f, 5.4f), 0.14f);
                for (int c = 0; c < 3; c++) iron.Beam(new Vector3(0.2f - o, y, -5.2f + c * 5.2f), new Vector3(0.2f - o, y + 1.5f, -5.2f + c * 5.2f), 0.12f);
                for (int c = 0; c < 2; c++) if (Hash(seed * 3 + c, 513) > 0.5f) lit.Box(new Vector3(0.9f, y + 2.6f, -2.6f + c * 5f), new Vector3(0.3f, 2.4f, 2f));
                if (Hash(seed, 514) > 0.62f) for (int c = 0; c < 4; c++) { float z = -3.6f + c * 2f, h = 1.1f + 1f * Hash(seed + c, 515); cloth.Box(new Vector3(-0.3f - o, y + 3.8f - h * 0.5f, z), new Vector3(0.1f, h, 1.4f)); }
                if (Hash(seed, 514) > 0.62f) iron.Beam(new Vector3(-0.3f - o, y + 3.86f, -5f), new Vector3(-0.3f - o, y + 3.86f, 4.6f), 0.06f);
                if (Hash(seed, 516) > 0.6f) iron.Box(new Vector3(0.4f, y + 4.7f, 3.9f), new Vector3(1.3f, 1.1f, 1.7f));
            }
            // A stair in a cage up one end, and soil pipes.
            if (kind % 2 == 0) for (int f = from; f < to; f++) { float a = f % 2 == 0 ? 0f : 3f; iron.Beam(new Vector3(-0.4f - a, f * floor + 0.1f, 5.4f), new Vector3(-3.4f + a, (f + 1) * floor + 0.1f, 5.4f), 0.4f); }
            for (int c = 0; c < 2; c++) iron.Rod(new Vector3(0.66f, from * floor, -5f + c * 0.8f), new Vector3(0.66f, to * floor, -5f + c * 0.8f), 0.24f, 6);
            slab.Box(new Vector3(7f, to * floor + 1f, 0f), new Vector3(13f, 1.6f, 12.6f));
            return new[] { wall.Done("flats"), slab.Done("flats slabs"), iron.Done("flats iron"), lit.Done("flats lit"), cloth.Done("flats washing") };
        }

        async void Levels()
        {
            Material[] wall = { Rooms(t => new Color(0.2f, 0.23f, 0.33f), new Color(0.75f, 0.6f, 0.34f), 9f), Solid(t => new Color(0.25f, 0.25f, 0.33f), 0.08f, Surface.Plate, 6f), Rooms(t => new Color(0.16f, 0.25f, 0.29f), new Color(0.35f, 0.8f, 0.75f), 9f) };
            Material slab = Concrete(0.72f, 9f), iron = Iron(0.42f), shade = Concrete(0.45f, 9f), deep = Shine(t => t.Accent * 0.5f), under = Solid(t => Color.Lerp(t.Rock, t.Accent, 0.4f) * 0.7f, 0.2f, Surface.Plate, 5f);
            Material[] pane = { Shine(t => new Color(1f, 0.7f, 0.36f) * 0.95f), Shine(t => new Color(0.7f, 0.95f, 1f) * 0.7f), Shine(t => new Color(1f, 0.52f, 0.4f) * 0.8f) };
            Material[] cloth = { Felt(t => new Color(0.46f, 0.2f, 0.2f), 0.13f, 3f), Felt(t => new Color(0.4f, 0.43f, 0.4f), 0.13f, 3f), Felt(t => new Color(0.18f, 0.34f, 0.42f), 0.13f, 3f) };
            // The two cliffs, each stack standing out or back from its neighbour, with a second face behind the gaps.
            const int n = 17;
            for (int i = 0; i < n * 2; i++)
            {
                await Slices.Breath;
                float s = i % 2 * 2f - 1f; int kind = (i * 7 + i / 5) % 6;
                float x = 25.5f + 6f * Hash(i, 517), y = -6.2f * Mathf.Floor(3f * Hash(i, 518)) + 2f * Hash(i, 519);
                Transform t = Node("Flats", Vector3.zero), h = Joint(t, new Vector3(s * x, y, 0f));
                h.localRotation = Quaternion.Euler(0f, s > 0f ? 0f : 180f, 0f);
                Part(h, "Walls", Flats(kind, 0), wall[(i / 2 + kind) % 3], Vector3.zero, Vector3.zero, Vector3.one); Part(h, "Slabs", Flats(kind, 1), i % 3 == 0 ? shade : slab, Vector3.zero, Vector3.zero, Vector3.one); Part(h, "Iron", Flats(kind, 2), iron, Vector3.zero, Vector3.zero, Vector3.one);
                Part(h, "Panes", Flats(kind, 3), pane[(i * 5 + kind) % 3], Vector3.zero, Vector3.zero, Vector3.one); Part(h, "Washing", Flats(kind, 4), cloth[(i + kind) % 3], Vector3.zero, Vector3.zero, Vector3.one);
                Stream(t, new Vector3(0f, 0f, Back + (i / 2 + 0.5f + 0.02f * (i % 2)) * Span / n));
            }
            // Bridges over and under, well clear of the lane; the ones below are lit from beneath.
            float[] level = { -31f, -47f, 35.4f, -66f, 50f, -38f, 41f, -56f, 29.5f, -74f };
            for (int i = 0; i < 20; i++)
            {
                await Slices.Breath;
                float y = level[i % 10] + 2f * Hash(i, 520), tilt = 12f * (Hash(i, 521) - 0.5f), wide = 1.6f + 1.4f * Hash(i, 522); bool low = y < 0f; int id = i;
                Transform t = Node("Bridge", Vector3.zero), b = Joint(t, new Vector3(0f, y, 0f));
                b.localRotation = Quaternion.Euler(0f, 24f * (Hash(i, 523) - 0.5f), tilt * 0.3f);
                Put(b, "Deck", low ? under : slab, k => { k.Box(Vector3.zero, new Vector3(66f, 0.7f, wide * 2f)); for (int e = -1; e <= 1; e += 2) k.Beam(new Vector3(-33f, -0.8f, e * wide * 0.7f), new Vector3(33f, -0.8f, e * wide * 0.7f), 0.8f); });
                Put(b, "Rails", iron, k => { for (int e = -1; e <= 1; e += 2) { if (id % 3 == 0) Lattice(k, new Vector3(-32f, 2.2f, e * (wide - 0.5f)), new Vector3(32f, 2.2f, e * (wide - 0.5f)), 0.3f, 3.4f, 0.24f, 8); else { k.Beam(new Vector3(-32f, 1.6f, e * (wide - 0.3f)), new Vector3(32f, 1.6f, e * (wide - 0.3f)), 0.18f); for (int c = 0; c < 11; c++) k.Beam(new Vector3(-30f + c * 6f, 0.2f, e * (wide - 0.3f)), new Vector3(-30f + c * 6f, 1.6f, e * (wide - 0.3f)), 0.14f); } } });
                Put(b, "Lamps", pane[i % 3], k => { for (int c = 0; c < 5; c++) k.Box(new Vector3(-24f + c * 12f, low ? 2f : -1.5f, low ? wide : 0f), new Vector3(0.7f, 0.4f, 0.4f)); });
                Aim(Stream(t, new Vector3(0f, 0f, Back + (i + 0.5f) * Span / 20f)));
            }
            // The deep: a street of light so far down that only its colour gets here.
            await Slices.Breath;
            Loft("Lit Deep", Span * 0.5f, 12, r => { var o = new Vector2[7]; for (int i = 0; i < 7; i++) o[i] = new Vector2((i - 3f) * 7f, -92f + 3f * Mathf.Sin(r * Tunnel.TwoPi / 12f + i)); return o; }, new[] { deep }, (r, e) => 0, 1f, 6f);
        }

        /// <summary>The great lift, from the bottom of the city to the top, its stations lit and its cars on their way.</summary>
        Transform Riser()
        {
            Transform end = Node("The Riser", Vector3.zero);
            Material[] tone = Far(t => new Color(0.4f, 0.8f, 0.78f)), back = Far(t => new Color(0.24f, 0.38f, 0.55f));
            Material hot = Distant(t => new Color(0.75f, 1f, 0.94f) * 1.3f), warm = Distant(t => new Color(1f, 0.74f, 0.42f) * 1.15f), mid = Distant(t => new Color(0.36f, 0.85f, 0.78f) * 0.75f);
            var under = new Vector3(0.25f, -0.85f, -0.5f);
            var s = new Sculpt();
            // Four masts round a shaft, laced, and a station every sixteen.
            for (int e = -1; e <= 1; e += 2) for (int f = -1; f <= 1; f += 2) s.Beam(new Vector3(e * 8f, -62f, f * 5f), new Vector3(e * 8f, 62f, f * 5f), 2f);
            for (int k = 0; k < 14; k++) { float y = -56f + k * 8f; for (int e = -1; e <= 1; e += 2) s.Beam(new Vector3(-8f, y + (e > 0 ? 0f : 8f), -5f), new Vector3(8f, y + (e > 0 ? 8f : 0f), -5f), 0.8f); }
            s.Box(new Vector3(0f, 0f, 2f), new Vector3(7f, 124f, 6f));
            for (int k = -3; k <= 3; k++)
            {
                float y = k * 17f + 4f, r = 15f + 3f * (Mathf.Abs(k) % 2);
                s.Lathe(new[] { new Vector2(8f, y - 4f), new Vector2(r, y - 1f), new Vector2(r + 1f, y), new Vector2(r + 1f, y + 1.1f), new Vector2(8f, y + 1.3f) }, 20, new Vector3(0f, 0f, 0f), Quaternion.identity);
                s.Lathe(new[] { new Vector2(r * 0.8f, y + 5.6f), new Vector2(r * 0.86f, y + 6.4f), new Vector2(6f, y + 8f) }, 20, new Vector3(0f, 0f, 0f), Quaternion.identity);
                for (int e = -1; e <= 1; e += 2) { s.Box(new Vector3(e * (r + 26f), y, 5f), new Vector3(52f, 1.6f, 4f)); for (int c = 0; c < 6; c++) s.Beam(new Vector3(e * (r + c * 8f), y - 0.6f, 4f), new Vector3(e * (r + 4f + c * 8f), y - 4f, 4f), 0.5f).Beam(new Vector3(e * (r + 4f + c * 8f), y - 4f, 4f), new Vector3(e * (r + 8f + c * 8f), y - 0.6f, 4f), 0.5f); s.Beam(new Vector3(e * r, y - 4.1f, 4f), new Vector3(e * (r + 48f), y - 4.1f, 4f), 0.6f); }
            }
            Relief(end, s.Done("riser"), tone, under, 0.03f);
            Put(end, "Stations", warm, k => { for (int l = -3; l <= 3; l++) { float y = l * 17f + 4f, r = 15f + 3f * (Mathf.Abs(l) % 2); for (int c = 0; c < 13; c++) { float a = Mathf.PI * (1.04f + 0.92f * c / 12f); k.Box(new Vector3(Mathf.Cos(a) * r * 0.76f, y + 3.4f, Mathf.Sin(a) * r * 0.76f), new Vector3(1.4f, 3f, 0.3f), Quaternion.Euler(0f, -a * Mathf.Rad2Deg + 90f, 0f)); } } });
            Put(end, "Cars", hot, k => { for (int c = 0; c < 5; c++) k.Box(new Vector3((c % 2 - 0.5f) * 7f, -46f + c * 23f, -6.4f), new Vector3(4.4f, 5f, 0.5f)); });
            Put(end, "Running Light", mid, k => { for (int e = -1; e <= 1; e += 2) k.Box(new Vector3(e * 8f, 0f, -6.3f), new Vector3(0.4f, 122f, 0.3f)); });
            // The flats beyond, in the light from under them.
            var flats = new Sculpt();
            for (int i = 0; i < 16; i++) { float e = i % 2 * 2f - 1f, x = e * (30f + i / 2 * 6f); flats.Box(new Vector3(x, -14f + 20f * Hash(i, 524), 16f + 3f * (i % 3)), new Vector3(7f, 110f, 5f)); for (int f = 0; f < 12; f++) flats.Box(new Vector3(x, -58f + f * 9f + 3f * Hash(i, 525), 13f + 3f * (i % 3)), new Vector3(7.8f, 0.8f, 3f)); }
            Relief(end, flats.Done("flats beyond"), back, under, 0.03f);
            Put(end, "Flats' Panes", Distant(t => new Color(1f, 0.7f, 0.4f) * 0.7f), k => { for (int i = 0; i < 16; i++) { float e = i % 2 * 2f - 1f, x = e * (30f + i / 2 * 6f); for (int f = 0; f < 22; f++) if (Hash(i * 23 + f, 526) > 0.6f) k.Box(new Vector3(x + 4f * (Hash(i * 23 + f, 527) - 0.5f), -54f + f * 4.5f + 3f * Hash(i, 525) + 4f, 12.8f + 3f * (i % 3)), new Vector3(1f, 1.5f, 0.4f)); } });
            Veil air = Before(end);
            air.Glow(new Vector3(0f, -48f, 24f), new Vector3(190f, 110f, 1f), t => t.Accent * 0.5f);
            air.Glow(new Vector3(0f, -44f, -14f), new Vector3(120f, 66f, 1f), t => t.Accent * 0.3f);
            return end;
        }

        // ---------------------------------------------------------------- the collar

        /// <summary>The bedplate the city stands on, and the riveted collar let into it for whatever used to come up here.</summary>
        async void Collar()
        {
            Transform g = Node("The Collar", Vector3.zero);
            Material plate = Solid(t => Color.Lerp(t.Rock, new Color(0.3f, 0.33f, 0.35f), 0.6f) * 0.75f, 0.09f, Surface.Plate, 8f), bed = Concrete(0.62f, 16f), iron = Iron(0.5f), brass = Solid(t => new Color(0.46f, 0.36f, 0.2f), 0.12f, Surface.Plate, 4f), lamp = Shine(t => Day * 1.7f);
            const int round = 48;
            await Slices.Breath;
            Part(g, "Bedplate", new Sculpt().With(s =>
            {
                for (int i = 0; i < round; i++)
                {
                    float a = i * Tunnel.TwoPi / round, b = (i + 1f) * Tunnel.TwoPi / round; float Out(float q) => Builder.Edge(q, 92f, 70f, 70f);
                    s.Face(Around(a, 21.6f, 2f), Around(b, 21.6f, 2f), Around(b, Out(b), 2f), Around(a, Out(a), 2f), Vector3.back).Face(Around(a, 21.6f, 18f), Around(b, 21.6f, 18f), Around(b, Out(b), 18f), Around(a, Out(a), 18f), Vector3.forward);
                }
                // Ribs across it, up and over, deep ones and shallow.
                for (int k = -5; k <= 5; k++) { if (Mathf.Abs(k) < 2) { for (int e = -1; e <= 1; e += 2) s.Box(new Vector3(k * 13.4f, e * 47f, 0f), new Vector3(3f, 46f, 5f)); continue; } s.Box(new Vector3(k * 13.4f, 0f, 0f), new Vector3(3f, 138f, 5f)); }
                for (int k = -3; k <= 3; k++) if (Mathf.Abs(k) > 1) s.Box(new Vector3(0f, k * 16f, 0.8f), new Vector3(180f, 2.4f, 4.4f)); else for (int e = -1; e <= 1; e += 2) s.Box(new Vector3(e * 58f, k * 16f, 0.8f), new Vector3(66f, 2.4f, 4.4f));
            }).Done("bedplate"), bed, Vector3.zero, Vector3.zero, Vector3.one);
            await Slices.Breath;
            Part(g, "Collar", new Sculpt().With(s =>
            {
                var line = new[] { new Vector2(24f, 1f), new Vector2(23f, -3f), new Vector2(19.4f, -4.6f), new Vector2(17.6f, -3f), new Vector2(17f, 0f), new Vector2(17f, 17f), new Vector2(18f, 20f), new Vector2(23.4f, 20.6f), new Vector2(24.2f, 17f) };
                for (int i = 0; i < round; i++) for (int k = 0; k + 1 < line.Length; k++)
                    {
                        float a = i * Tunnel.TwoPi / round, b = (i + 1f) * Tunnel.TwoPi / round, m = (a + b) * 0.5f; Vector2 d = line[k + 1] - line[k]; var o = new Vector2(-d.y, d.x);
                        s.Face(Around(a, line[k].x, line[k].y), Around(b, line[k].x, line[k].y), Around(b, line[k + 1].x, line[k + 1].y), Around(a, line[k + 1].x, line[k + 1].y), new Vector3(Mathf.Cos(m) * -o.x, Mathf.Sin(m) * -o.x, -o.y));
                    }
            }).Done("collar"), plate, Vector3.zero, Vector3.zero, Vector3.one);
            await Slices.Breath;
            Part(g, "Bolts", new Sculpt().With(s => { for (int i = 0; i < 32; i++) { float a = i * Tunnel.TwoPi / 32f; s.Rod(Around(a, 21.6f, -3.2f), Around(a, 21.6f, -5.4f), 0.62f, 6); } for (int i = 0; i < 8; i++) { float a = (i + 0.5f) * Tunnel.TwoPi / 8f; Quaternion q = Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg); s.Box(Around(a, 26.4f, -1.6f), new Vector3(7f, 4.6f, 4.4f), q).Rod(Around(a, 23f, -4.6f), Around(a, 33f, -3f), 0.9f, 8); } }).Done("collar bolts"), brass, Vector3.zero, Vector3.zero, Vector3.one);
            await Slices.Breath;
            Part(g, "Mains", new Sculpt().With(s => { for (int e = -1; e <= 1; e += 2) for (int k = 0; k < 3; k++) { float x = e * (31f + k * 13.4f); s.Rod(new Vector3(x, -68f, -2.2f), new Vector3(x, 68f, -2.2f), 1.7f - k * 0.3f, 10); for (int j = -3; j <= 3; j++) s.Rod(new Vector3(x, j * 16f + 7f, -2.2f), new Vector3(x, j * 16f + 8.2f, -2.2f), 2.3f - k * 0.3f, 10); } }).Done("collar mains"), iron, Vector3.zero, Vector3.zero, Vector3.one);
            await Slices.Breath;
            Part(g, "Lamps", new Sculpt().With(s => { for (int i = 0; i < 16; i++) { float a = (i + 0.5f) * Tunnel.TwoPi / 16f; s.Lump(Around(a, 18.6f, -4.3f), Vector3.one * 0.42f, Quaternion.identity, 0f, 6, 4); } }).Done("collar lamps"), lamp, Vector3.zero, Vector3.zero, Vector3.one);
            await Slices.Breath;
            Portal(g, 0f);
        }

        // ---------------------------------------------------------------- the Footings

        async void Footings()
        {
            Material pile = Concrete(0.84f, 12f), shade = Concrete(0.6f, 12f), wet = Concrete(0.42f, 9f), iron = Iron(0.6f), rust = Solid(t => new Color(0.4f, 0.26f, 0.19f), 0.1f, Surface.Plate, 5f), weed = Felt(t => new Color(0.2f, 0.34f, 0.25f), 0.12f, 5f), lamp = Shine(t => t.Accent * 1.5f), lane = Solid(t => Color.Lerp(t.Fog, Color.white, 0.12f), 0.3f);
            Water(Lit, lane, 0.8f);
            // The piles: fluted, banded, spreading at the head into the ribs of the bed they carry.
            Mesh[] shaft = new Mesh[3], band = new Mesh[3];
            for (int v = 0; v < 3; v++)
            {
                await Slices.Breath;
                float r = 4.6f + v * 1.1f; int seed = v;
                shaft[v] = MeshKit.Keep("footing pile" + v, () => new Sculpt().With(s =>
                {
                    const int around = 24;
                    var line = new[] { new Vector2(2.2f, -4f), new Vector2(2f, 1.4f), new Vector2(1.5f, 2f), new Vector2(1.12f, 5f), new Vector2(1f, 7f), new Vector2(0.94f, 40f), new Vector2(1.1f, 47f), new Vector2(1.6f, 54f), new Vector2(2.6f, 60f), new Vector2(3.6f, 63f) };
                    Vector3 P(int i, int k) { float a = i * Tunnel.TwoPi / around, flute = k > 2 ? i % 2 * 0.09f : 0f; return new Vector3(Mathf.Cos(a) * r * (line[k].x - flute * line[k].x), line[k].y, Mathf.Sin(a) * r * (line[k].x - flute * line[k].x)); }
                    for (int i = 0; i < around; i++) for (int k = 0; k + 1 < line.Length; k++) { float a = (i + 0.5f) * Tunnel.TwoPi / around; s.Face(P(i, k), P(i + 1, k), P(i + 1, k + 1), P(i, k + 1), new Vector3(Mathf.Cos(a), k > 5 ? -0.5f : 0.1f, Mathf.Sin(a))); }
                }).Done("footing pile"));
                band[v] = MeshKit.Keep("footing band" + v, () => new Sculpt().With(s => { for (int k = 0; k < 3; k++) s.Lathe(new[] { new Vector2(r * 0.95f, 0f), new Vector2(r * 1.12f, 0.2f), new Vector2(r * 1.12f, 1.6f), new Vector2(r * 0.95f, 1.8f) }, 20, new Vector3(0f, 12f + k * 13f, 0f), Quaternion.identity); }).Done("footing band"));
            }
            for (int i = 0; i < 40; i++)
            {
                await Slices.Breath;
                int rank = i % 4 < 2 ? 0 : i % 8 < 4 ? 1 : 2; float s = i % 2 * 2f - 1f, x = rank == 0 ? 31f + 3f * Hash(i, 530) : rank == 1 ? 58f + 6f * Hash(i, 531) : 90f + 8f * Hash(i, 532); int v = (i * 5 + rank) % 3;
                Transform n = Node("Pile", Vector3.zero);
                Part(n, "Pile", shaft[v], rank == 0 ? pile : shade, new Vector3(s * x, Lit - 0.7f, 0f), new Vector3(0f, 40f * Hash(i, 533), 0f), Vector3.one);
                Part(n, "Bands", band[v], i % 3 == 0 ? rust : iron, new Vector3(s * x, Lit - 0.6f + 3f * Hash(i, 534), 0f), Vector3.zero, Vector3.one);
                if (rank == 0)
                {
                    float r = 4.6f + v * 1.1f; int seed = i;
                    // Tide marks, a gallery round it with a ladder, and pipes coming down out of the roof.
                    Put(n, "Weed", weed, k => { for (int c = 0; c < 9; c++) { float a = c * 0.7f + seed; k.Tube(new[] { new Vector3(s * x + Mathf.Cos(a) * r * 1.03f, Lit + 8f, Mathf.Sin(a) * r * 1.03f), new Vector3(s * x + Mathf.Cos(a) * r * 1.16f, Lit + 4.6f, Mathf.Sin(a) * r * 1.16f), new Vector3(s * x + Mathf.Cos(a) * r * 1.7f, Lit + 1f, Mathf.Sin(a) * r * 1.7f) }, new[] { 0.1f, 0.5f, 0.8f }, 5); } });
                    if (i % 3 != 1) Put(n, "Gallery", iron, k =>
                    {
                        float y = Lit + 19f + 7f * Hash(seed, 535);
                        for (int c = 0; c < 14; c++) { float a = c * Tunnel.TwoPi / 14f, b = (c + 1f) * Tunnel.TwoPi / 14f, o = r + 2.4f; Vector3 p = new Vector3(s * x + Mathf.Cos(a) * o, y, Mathf.Sin(a) * o), q = new Vector3(s * x + Mathf.Cos(b) * o, y, Mathf.Sin(b) * o), up = Vector3.up * 1.5f, into = new Vector3(s * x, y, 0f); k.Sheet(p, q, Vector3.Lerp(q, into, 0.3f), Vector3.Lerp(p, into, 0.3f)).Beam(p, q, 0.24f).Beam(p + up, q + up, 0.14f).Beam(p, p + up, 0.12f); if (c % 3 == 0) k.Beam(p, Vector3.Lerp(p, into, 0.3f) + Vector3.down * 2.6f, 0.26f); }
                        for (int e = -1; e <= 1; e += 2) k.Beam(new Vector3(s * (x - r - 0.8f), Lit + 1f, e * 0.45f), new Vector3(s * (x - r - 0.8f), y, e * 0.45f), 0.14f);
                    });
                    Put(n, "Gallery Lamps", lamp, k => { for (int c = 0; c < 3; c++) { float a = c * 2.1f + 1f + (s > 0f ? Mathf.PI * 0.5f : 0f); k.Lump(new Vector3(s * x + Mathf.Cos(a) * (r + 2.4f), Lit + 17.6f + 7f * Hash(seed, 535), Mathf.Sin(a) * (r + 2.4f)), Vector3.one * 0.36f, Quaternion.identity, 0f, 6, 4); } });
                }
                Stream(n, new Vector3(0f, 0f, Back + (i / 2 + 0.5f * (rank % 2) + 0.2f) * Span / 20f));
            }
            // The underside of the bed: ribs from pile to pile, and mains slung beneath them.
            for (int i = 0; i < 10; i++)
            {
                await Slices.Breath;
                Transform n = Node("Bed", Vector3.zero);
                Put(n, "Ribs", shade, k => { k.Box(new Vector3(0f, 44f, 0f), new Vector3(220f, 6f, 3.4f)); for (int c = -4; c <= 4; c++) k.Box(new Vector3(c * 24f + 12f, 45.4f, 11f), new Vector3(2.6f, 4f, 18.6f)); k.Box(new Vector3(0f, 50f, 11f), new Vector3(220f, 5f, 22.4f)); });
                Aim(Stream(n, new Vector3(0f, 0f, Back + i * Span / 10f)));
            }
            await Slices.Breath;
            for (int s = -1; s <= 1; s += 2)
                for (int k = 0; k < 2; k++)
                {
                    float x = s * (20f + k * 4.6f), y = 28f + k * 3f, r = 1.5f - 0.3f * k; int id = k;
                    Transform n = Node("Main", Vector3.zero);
                    Put(n, "Main", k == 0 ? rust : iron, c => { for (int j = 0; j < 5; j++) { float z = j * 11f; c.Rod(new Vector3(x, y, z), new Vector3(x, y, z + 11.02f), r, 10).Rod(new Vector3(x, y, z + 5f), new Vector3(x, y, z + 6f), r * 1.35f, 10); if (id == 0) c.Beam(new Vector3(x - 1.8f, y, z + 5.5f), new Vector3(x - 1.8f, 42f, z + 5.5f), 0.3f).Beam(new Vector3(x + 1.8f, y, z + 5.5f), new Vector3(x + 1.8f, 42f, z + 5.5f), 0.3f); } });
                    Strew(n, Span * 0.25f);
                }
            // Heads of rubble and old works in the water, and the punts of whoever tends them.
            for (int i = 0; i < 22; i++)
            {
                await Slices.Breath;
                float s = i % 2 * 2f - 1f, x = s * (21f + 26f * Hash(i, 536)); int seed = i;
                Transform n = Node("Old Works", Vector3.zero);
                Put(n, "Blocks", wet, k => { for (int c = 0; c < 4; c++) k.Pier(new Vector3(x + 3f * (Hash(seed * 4 + c, 537) - 0.5f), Lit - 2f, (c - 1.5f) * 2f), new[] { new Vector3(0f, 1.3f, 1.2f), new Vector3(2.8f + 2.6f * Hash(seed * 4 + c, 538), 1.1f, 1f) }, 0.4f, Quaternion.Euler(14f * (Hash(c, 539 + seed) - 0.5f), 90f * Hash(c, 540 + seed), 16f * (Hash(c, 541 + seed) - 0.5f))); });
                if (i % 4 == 0) Put(n, "Stakes", rust, k => { for (int c = 0; c < 5; c++) k.Beam(new Vector3(x - s * 2.6f + 0.4f * c, Lit - 1f, c * 1.6f - 6f), new Vector3(x - s * 2.6f + 0.4f * c + 0.5f, Lit + 4f + 2f * Hash(c, 542 + seed), c * 1.6f - 6f), 0.3f); });
                Stream(n, new Vector3(0f, 0f, Back + (i + 0.5f) * Span / 22f));
            }
        }

        /// <summary>The well that lets the day down: a round hole through the whole city, and what has grown where the light lands.</summary>
        Transform DayWell()
        {
            Transform end = Node("The Day Well", Vector3.zero);
            Material[] tone = Far(t => new Color(0.52f, 0.62f, 0.58f)), near = Far(t => new Color(0.3f, 0.42f, 0.36f));
            Material[] shaft = { Distant(t => Color.Lerp(t.Fog, Day, 0.42f)), Distant(t => Color.Lerp(t.Fog, Day, 0.66f)), Distant(t => Color.Lerp(t.Fog, Day, 0.86f) * 1.04f), Distant(t => Day * 1.12f) };
            var sun = new Vector3(0f, 0.9f, 0.1f);
            // The shaft, sleeve inside sleeve, wider as it comes down.
            for (int l = 0; l < 4; l++)
            {
                float top = 13f - l * 3f, foot = 24f - l * 5.4f, z = 14f - l * 1.2f;
                Put(end, "Daylight", shaft[l], k => k.Face(new Vector3(-top, 60f, z), new Vector3(top, 60f, z), new Vector3(foot, -27f, z), new Vector3(-foot, -27f, z), Vector3.back));
            }
            var s = new Sculpt();
            // The mouth, floor over floor going up, and the piles that stand round it.
            for (int k = 0; k < 5; k++) for (int i = 0; i < 24; i++)
                {
                    float a = i * Tunnel.TwoPi / 24f, b = (i + 1f) * Tunnel.TwoPi / 24f, r = 26f - k * 1.6f, y = 31f + k * 6f; Vector3 P(float q, float w, float h) => new Vector3(Mathf.Cos(q) * w, h + Mathf.Sin(q) * w * 0.16f, 14f + Mathf.Sin(q) * w * 0.5f);
                    s.Face(P(a, r, y), P(b, r, y), P(b, r + 40f, y + 1f), P(a, r + 40f, y + 1f), Vector3.down).Face(P(a, r, y), P(b, r, y), P(b, r, y + 3f), P(a, r, y + 3f), new Vector3(-Mathf.Cos(a), 0f, -Mathf.Sin(a)));
                }
            for (int i = 0; i < 10; i++)
            {
                float e = i % 2 * 2f - 1f, x = e * (30f + i / 2 * 11f), z = 10f - i / 2 * 3f, r = 3.2f + i / 2 * 0.4f;
                s.Tube(new[] { new Vector3(x, -28f, z), new Vector3(x, -22f, z), new Vector3(x, 18f, z), new Vector3(x, 28f, z), new Vector3(x, 38f, z) }, new[] { r * 1.9f, r, r * 0.94f, r * 1.5f, r * 3.4f }, 14);
            }
            Relief(end, s.Done("day well"), tone, sun, 0.05f);
            // An island of silt where it lands, and trees on it, the only ones down here.
            var isle = new Sculpt();
            isle.Lathe(new[] { new Vector2(27f, -28f), new Vector2(23f, -24.4f), new Vector2(15f, -22.4f), new Vector2(7f, -20.6f), new Vector2(0f, -20f) }, 22, new Vector3(0f, 0f, 4f), Quaternion.identity);
            for (int i = 0; i < 9; i++)
            {
                float x = (i - 4f) * 4.3f + 1.6f * (Hash(i, 543) - 0.5f), h = 8f + 8f * Hash(i, 544) - 0.5f * Mathf.Abs(i - 4f), y = -22f - Mathf.Abs(i - 4f) * 0.3f, z = 1f + 3f * Hash(i, 545);
                isle.Tube(new[] { new Vector3(x, y - 2f, z), new Vector3(x + 0.4f, y + h * 0.4f, z), new Vector3(x + 0.9f * (Hash(i, 546) - 0.5f), y + h * 0.8f, z) }, new[] { 0.6f, 0.42f, 0.2f }, 6);
                for (int c = 0; c < 6; c++) { float a = c * 1.05f, w = 1.7f + 1.3f * Hash(i * 6 + c, 547); isle.Lump(new Vector3(x + Mathf.Cos(a) * h * 0.2f, y + h * (0.68f + 0.07f * c) , z + Mathf.Sin(a) * 1.4f), new Vector3(w * 1.2f, w * 0.8f, w), Quaternion.Euler(0f, 60f * c, 12f), 0.22f, 8, 5); }
            }
            Relief(end, isle.Done("isle"), near, new Vector3(0.15f, 0.9f, -0.3f), 0.05f);
            // Water coming down through it from floor to floor.
            Put(end, "Fall", shaft[3], k => { for (int i = 0; i < 5; i++) { float x = -9f + i * 4.5f; k.Beam(new Vector3(x, 40f, 8f), new Vector3(x * 1.05f, -21f, 8f), 0.16f + 0.14f * Hash(i, 548)); } });
            Veil air = Before(end);
            air.Glow(new Vector3(0f, 6f, 24f), new Vector3(150f, 160f, 1f), t => Day * 0.24f);
            air.Glow(new Vector3(0f, -20f, -6f), new Vector3(100f, 36f, 1f), t => Day * 0.2f);
            return end;
        }
    }
}
