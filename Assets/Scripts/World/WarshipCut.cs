using System;
using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Stage 69, No Stopping (RSG-T271): the cut to the Citadel, made for warships at full burn. The Cut is sheer, three times as deep
    /// as it is wide, all of it drawn out along the way: mains, rails, joints. Between two halves of a broken bow it opens on the
    /// Roll, where the names of every ship the Cordon has claimed stand in ranks of black tablets, lit from their feet. Under a flame
    /// wall begins the Burn, a trough of scorched vanes where the exhaust goes, and the Citadel against its own fire at the end.
    /// </summary>
    public sealed class WarshipCut : CordonWorks
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() => Biomes.Own<WarshipCut>(69);

        static readonly Color Red = new Color(1f, 0.2f, 0.15f), Candle = new Color(1f, 0.8f, 0.5f), Ember = new Color(1f, 0.42f, 0.13f);

        sealed class Plume { public MeshRenderer R; public float Seed; }
        readonly List<Plume> plumes = new List<Plume>();
        readonly Material[] chase = new Material[4];
        District cut, burn;

        protected override District[] Course() => new[]
        {
            cut = new District
            {
                Name = "The Cut",
                Look = t =>
                {
                    t.Rock = new Color(0.49f, 0.52f, 0.59f); t.Accent = Red;
                    t.Fog = new Color(0.135f, 0.15f, 0.185f); t.Background = new Color(0.05f, 0.056f, 0.074f); t.FogStart = 34f; t.FogEnd = 172f;
                },
                Air = new Surrounds.Place { Banks = 18, Thick = 0.2f, Size = 22f, From = 235f, To = 305f },
                Build = Cut, Mark = Slot
            },
            new District
            {
                Name = "The Roll", From = 0.32f,
                Look = t =>
                {
                    t.Rock = new Color(0.4f, 0.385f, 0.39f); t.Accent = Candle;
                    t.Fog = new Color(0.215f, 0.175f, 0.15f); t.Background = new Color(0.085f, 0.07f, 0.072f); t.FogStart = 36f; t.FogEnd = 178f;
                },
                Air = new Surrounds.Place { Banks = 30, Thick = 0.3f, Size = 28f, Pale = 0.25f, From = 205f, To = 335f },
                Gate = BrokenBow, Build = Roll, Mark = Monument, Up = 1f
            },
            burn = new District
            {
                Name = "The Burn", From = 0.64f,
                Look = t =>
                {
                    t.Rock = new Color(0.5f, 0.43f, 0.4f); t.Accent = Ember;
                    t.Fog = new Color(0.31f, 0.125f, 0.075f); t.Background = new Color(0.13f, 0.05f, 0.042f); t.FogStart = 38f; t.FogEnd = 176f;
                },
                Air = new Surrounds.Place { Banks = 30, Thick = 0.28f, Size = 34f, Tint = 0.3f, From = 200f, To = 340f },
                Gate = FlameWall, Build = Burn, Mark = Citadel, Up = 2f
            }
        };

        protected override void Live(float dt, float speed)
        {
            // The floor lights run on ahead of you, faster than you fly.
            for (int i = 0; i < chase.Length; i++) chase[i].SetColor("_BaseColor", Red * (0.25f + 1.35f * Mathf.Pow(Mathf.Max(0f, Mathf.Cos((Clock * 1.7f - i / 4f) * Tunnel.TwoPi)), 3f)));
            if (Marked == burn) foreach (Plume p in plumes) Look.Fade(p.R, Ember * ((0.72f + 0.14f * Mathf.Sin(Clock * 9f + p.Seed * 3f) + 0.1f * Mathf.Sin(Clock * 21f + p.Seed)) * Sight(burn)), Color.black, 0.999f);
        }

        // ---------------------------------------------------------------- the Cut

        async void Cut()
        {
            Material wall = Solid(t => t.Rock * 0.54f, 0.09f, Surface.Plate, 14f), dark = Solid(t => t.Rock * 0.28f, 0.07f, Surface.Plate, 7f), pale = Solid(t => t.Rock * 0.88f, 0.1f, Surface.Plate, 9f), iron = Solid(t => t.Rock * 0.4f, 0.08f, Surface.Plate, 5f), warn = Solid(t => new Color(0.52f, 0.17f, 0.13f), 0.1f, Surface.Plate, 5f);
            Material stop = Shine(t => t.Accent * 1.4f), lamp = Shine(t => new Color(0.86f, 0.93f, 1f) * 1.2f);
            await Slices.Breath;
            for (int i = 0; i < chase.Length; i++) chase[i] = Shine(t => t.Accent);
            const float Period = Span / 4f;
            // The walls: a shelf at the foot, one long bulge of armour, a gutter cut back over it, and then sheer to a lip against the sky.
            Sides("Cut Wall", Period, 10, r =>
            {
                float joint = r == 0 ? 0.9f : 0f;
                return new[] { new Vector2(15f, -25f), new Vector2(16.4f, -21f), new Vector2(18.4f + joint, -20f), new Vector2(18.6f + joint, -13f), new Vector2(16.6f + joint, -10.4f), new Vector2(16.2f + joint, 5.4f), new Vector2(18.4f + joint, 8f), new Vector2(23.4f, 9f), new Vector2(23.4f, 14.4f), new Vector2(18.6f + joint, 15.6f), new Vector2(19.6f + joint, 36f), new Vector2(17.6f + joint, 38.4f), new Vector2(18f + joint, 43f), new Vector2(40f, 46f) };
            }, new[] { wall, dark, pale, iron }, (r, e) => r == 0 || r == 9 ? 1 : e == 4 || e == 11 ? 2 : e == 7 || e == 6 || e == 8 ? 1 : e == 9 ? (r < 5 ? 0 : 3) : e == 2 ? 3 : 0);
            await Slices.Breath;
            Loft("Cut Floor", Period, 10, r => new[] { new Vector2(-15f, -25f), new Vector2(-9f, -25.8f), new Vector2(-8f, -24.6f), new Vector2(-5f, -24.6f), new Vector2(-4f, -26.6f), new Vector2(4f, -26.6f), new Vector2(5f, -24.6f), new Vector2(8f, -24.6f), new Vector2(9f, -25.8f), new Vector2(15f, -25f) }, new[] { wall, dark, iron }, (r, e) => e == 4 ? 1 : e == 2 || e == 6 ? 2 : r % 5 == 0 ? 1 : 0, 1f);
            // Everything on them runs the way you are going: mains in the gutter, rails on the bulge, and the lights in the floor.
            Transform run = Node("Mains", Vector3.zero);
            for (int s = -1; s <= 1; s += 2)
            {
                await Slices.Breath;
                for (int k = 0; k < 3; k++) Part(run, "Main", new Sculpt().Tube(new[] { new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, Period) }, new[] { 1f, 1f }, 9).Done("main"), k == 1 ? pale : iron, new Vector3(s * (21.8f - 0.7f * (k % 2)), 10f + 1.7f * k, 0f), Vector3.zero, new Vector3(0.74f, 0.74f, 1f));
                for (int k = 0; k < 5; k++) { Block(run, dark, new Vector3(s * 21.4f, 11.7f, (k + 0.5f) * Period / 5f), new Vector3(3.4f, 6f, 0.8f)); Block(run, lamp, new Vector3(s * 16.3f, -2.4f, (k + 0.5f) * Period / 5f), new Vector3(0.2f, 0.3f, 8f)); }
                for (int k = 0; k < 8; k++) Block(run, chase[k % 4], new Vector3(s * 6.5f, -24.5f, (k + 0.5f) * Period / 8f), new Vector3(1.5f, 0.24f, 5.4f));
                Block(run, pale, new Vector3(s * 16.1f, -6.6f, Period * 0.5f), new Vector3(0.7f, 0.6f, Period)); Block(run, pale, new Vector3(s * 16.1f, 1.8f, Period * 0.5f), new Vector3(0.7f, 0.6f, Period));
            }
            await Slices.Breath;
            Strew(run, Period);

            // What breaks the run of it: housings the wall blocks come out of, a buttress the full height, and a bank of vents.
            var works = new Transform[3];
            for (int n = 0; n < works.Length; n++)
            {
                await Slices.Breath;
                int kind = n;
                works[n] = Model("Wall Works", of =>
                {
                    if (kind == 0)
                    {
                        Slab(of(warn), new Vector3(1.4f, -2.4f, 0f), new Vector3(3f, 15f, 15f), 1f); Slab(of(dark), new Vector3(1.1f, -2.4f, 0f), new Vector3(3f, 12f, 12f), 0.7f);
                        for (int i = 0; i < 3; i++) for (int k = 0; k < 2; k++) Slab(of(pale), new Vector3(0.7f, -6.2f + 3.8f * i, -2.9f + 5.8f * k), new Vector3(2.4f, 3.4f, 5.2f), 0.7f);
                        of(stop).Box(new Vector3(-0.2f, 6f, 0f), new Vector3(0.3f, 0.7f, 11f)).Box(new Vector3(-0.2f, -10.8f, 0f), new Vector3(0.3f, 0.7f, 11f)); for (int e = -1; e <= 1; e += 2) of(iron).Tube(new[] { new Vector3(1.6f, 6f, e * 5f), new Vector3(3.4f, 15f, e * 5f) }, new[] { 0.9f, 0.9f }, 10);
                    }
                    else if (kind == 1)
                    {
                        for (int k = 0; k < 5; k++) { Slab(of(k % 2 == 0 ? wall : pale), new Vector3(3f + 0.35f * k, -16f + 13.4f * k, 0f), new Vector3(6f, 13f, 6.4f - 0.6f * k), 1.5f); Slab(of(dark), new Vector3(3.2f + 0.35f * k, -9.4f + 13.4f * k, 0f), new Vector3(6f, 1.2f, 5.4f - 0.6f * k), 0.3f); }
                        for (int k = 0; k < 4; k++) of(lamp).Box(new Vector3(0.1f + 0.35f * k, -15f + 13.4f * k, -1.9f), new Vector3(0.24f, 5f, 0.4f));
                    }
                    else
                    {
                        Slab(of(iron), new Vector3(2.6f, 24.6f, 0f), new Vector3(4f, 13f, 21f), 1.2f); for (int i = 0; i < 7; i++) { Slab(of(dark), new Vector3(1.2f, 24.6f, (i - 3f) * 2.8f), new Vector3(2.6f, 10.6f, 1.9f), 0.5f); Slab(of(pale), new Vector3(0.5f, 29f, (i - 3f) * 2.8f), new Vector3(1.6f, 0.8f, 2.2f), 0.2f); }
                        for (int k = 0; k < 2; k++) of(iron).Tube(new[] { new Vector3(1.4f, -20f, -4f + 8f * k), new Vector3(1.4f, -13f, -4f + 8f * k), new Vector3(1f, -11f, -4f + 8f * k) }, new[] { 1.2f, 1.2f, 0.9f }, 10);
                    }
                });
            }
            await Slices.Breath;
            for (int i = 0; i < 18; i++) Beside(Pick(works, i), (i + i / 3) % 2 == 0 ? 1f : -1f, 0f, i % 3 == 2 ? 17.2f : 14.9f, (i + 0.5f) * Span / 18f);
            // Struts that keep the walls apart, high over the lane.
            Transform[] strut =
            {
                Model("Strut", of =>
                {
                    Slab(of(iron), new Vector3(0f, 33f, 0f), new Vector3(38f, 4.4f, 5f), 1.6f); Slab(of(pale), new Vector3(0f, 30.6f, 0f), new Vector3(28f, 1f, 3f), 0.4f);
                    for (int e = -1; e <= 1; e += 2) { Slab(of(dark), new Vector3(e * 17.4f, 32f, 0f), new Vector3(5f, 10f, 9f), 1.6f); of(iron).Beam(new Vector3(e * 9f, 32f, 0f), new Vector3(e * 18f, 21f, 0f), 1.5f); } of(stop).Box(new Vector3(0f, 32f, -2.6f), new Vector3(12f, 0.5f, 0.3f));
                })
            };
            await Slices.Breath;
            for (int i = 0; i < 5; i++) Astride(Pick(strut, i), (i + 0.8f) * Span / 5f);
            Specks(70, Shine(t => new Color(0.75f, 0.85f, 1f) * 0.7f), new Vector3(0.03f, 0.03f, 1.6f), Vector3.zero, 15.4f, 1.7f, 6900);
        }

        /// <summary>The landmark of the Cut: its far end, a slot of cold light as tall as the walls, and what waits past it standing in it.</summary>
        Transform Slot()
        {
            Transform end = Node("The Slot", Vector3.zero);
            Material[] tones = Tones(6, t => t.Background * 0.8f, t => Color.Lerp(t.Fog, t.Rock, 0.55f)), far = Tones(3, t => t.Fog * 0.9f, t => Color.Lerp(t.Fog, t.Rock, 0.5f));
            Material[] sky = { Distant(t => Color.Lerp(t.Fog, new Color(0.6f, 0.72f, 0.9f), 0.12f)), Distant(t => Color.Lerp(t.Fog, new Color(0.6f, 0.72f, 0.9f), 0.35f)), Distant(t => Color.Lerp(t.Fog, new Color(0.7f, 0.8f, 0.95f), 0.62f)) };
            Material stop = Distant(t => Red * 1.2f);
            Dressed(end, "Slot Light", of => { for (int k = 0; k < 3; k++) { float w = 19f - 5.4f * k; of(sky[k]).Face(new Vector3(-w, -26f, 16f - k), new Vector3(w, -26f, 16f - k), new Vector3(w * 0.9f, 78f - 14f * k, 16f - k), new Vector3(-w * 0.9f, 78f - 14f * k, 16f - k), Vector3.back); } });
            Shape(end, "far citadel", far, s => { for (int i = -3; i <= 3; i++) { float h = 44f - 7f * Mathf.Abs(i) + 6f * Hash(i + 9, 6910); Slab(s, new Vector3(i * 4.4f, -26f + h * 0.5f, 10f), new Vector3(3.8f, h, 4f), 0.8f); s.Beam(new Vector3(i * 4.4f, -26f + h, 10f), new Vector3(i * 4.4f, -20f + h, 10f), 0.4f); } });
            Shape(end, "slot walls", tones, s =>
            {
                for (int e = -1; e <= 1; e += 2)
                    for (int k = 0; k < 4; k++)
                    {
                        float x = e * (19f + 11f * k), z = 8f - 3.4f * k;
                        for (int i = 0; i < 6; i++) Slab(s, new Vector3(x + e * 5f, -22f + 17f * i, z), new Vector3(11f, 16.4f, 6f), 1.4f);
                        Slab(s, new Vector3(x - e * 0.4f, 3f, z - 2f), new Vector3(2.4f, 13f, 5f), 0.8f); Slab(s, new Vector3(x - e * 0.4f, 40f, z - 2f), new Vector3(2.4f, 22f, 5f), 0.8f);
                    }
            }, 0.16f);
            Dressed(end, "Slot Lamps", of => { for (int e = -1; e <= 1; e += 2) for (int k = 0; k < 4; k++) of(stop).Box(new Vector3(e * (18.4f + 11f * k), 11.6f, 4.6f - 3.4f * k), new Vector3(0.9f, 1.8f, 0.4f)).Box(new Vector3(e * (2f + 1.6f * k), -25.6f, 9f - 2f * k), new Vector3(0.8f + 0.4f * k, 0.4f, 1f)); });
            return end;
        }

        // ---------------------------------------------------------------- the Roll

        async void BrokenBow()
        {
            Material[] mats = { Solid(t => t.Rock * 0.3f, 0.06f, Surface.Plate, 5f), Solid(t => t.Rock * 0.58f, 0.08f, Surface.Plate, 9f), Solid(t => t.Rock * 0.86f, 0.08f, Surface.Plate, 12f) };
            Material lamp = Shine(t => Candle * 1.2f);
            Transform g = Node("Broken Bow", Vector3.zero);
            // The wall of the memorial, with the way through it cut to a point like the bow that is set either side of it.
            Mass(g, mats, (a, u) => { float s = Mathf.Sin(a); return Mathf.Min(60f, Mathf.Max(14.6f, 15f / Mathf.Max(0.36f, Mathf.Abs(Mathf.Cos(a)) + (s > 0f ? 0.42f * s : 0.92f * -s)))); }, -5f, 8f, 84f, 74f, 58f, 0f, (a, r, face) => face == 0 ? 0 : r < 24f ? 2 : 1, 80);
            Dressed(g, "Bow Halves", of =>
            {
                for (int s = -1; s <= 1; s += 2)
                {
                    // Half a dreadnought's bow on each hand, stood on end and split down the stem: strakes, frames, and the hawse hole.
                    Vector3 On(float u, float v) { float w = Mathf.Pow(1f - v, 0.62f); return new Vector3(s * (19.4f + 25f * u * (0.25f + 0.75f * w) + 1.5f * v), -36f + 96f * v, -8f - 15f * w * Mathf.Sin(u * Mathf.PI * 0.5f)); }
                    for (int i = 0; i < 6; i++)
                        for (int k = 0; k < 12; k++)
                        {
                            if (k > 8 && Hash(i + 6 * k, 6920 + s) > 0.8f) continue;
                            Vector3 a = On(i / 6f, k / 12f), b = On((i + 1f) / 6f, k / 12f), c = On((i + 1f) / 6f, (k + 1f) / 12f), d = On(i / 6f, (k + 1f) / 12f); of(mats[(i + k / 2) % 3 == 0 ? 0 : (i + k / 2) % 3]).Sheet(a, b, c, d);
                        }
                    for (int k = 0; k < 12; k++) { of(mats[0]).Beam(On(0f, k / 12f) + Vector3.back * 0.3f, On(1f, k / 12f) + Vector3.back * 0.3f, 0.6f); of(mats[2]).Beam(On(0f, k / 12f), On(0f, (k + 1f) / 12f), 1.4f); }
                    of(mats[0]).Tube(new[] { On(0.55f, 0.42f) + Vector3.forward, On(0.55f, 0.42f) + Vector3.back * 1.2f }, new[] { 2.6f, 2.9f }, 14); of(lamp).Box(new Vector3(s * 23f, -20f, -26f), new Vector3(6f, 0.4f, 1.4f));
                }
            });
            await Slices.Breath;
            Portal(g);
        }

        async void Roll()
        {
            Material black = Solid(t => t.Rock * 0.42f, 0.05f, Surface.Plate, 20f), stone = Solid(t => t.Rock * 0.95f, 0.08f, Surface.Plate, 12f), step = Solid(t => t.Rock * 0.68f, 0.07f, Surface.Plate, 14f), bronze = Solid(t => new Color(0.42f, 0.31f, 0.19f), 0.09f, Surface.Plate, 5f);
            Material lit = Shine(t => t.Accent * 0.7f), dim = Shine(t => t.Accent * 0.36f), flame = Shine(t => Candle * 1.6f), wash = Shine(t => t.Accent * 0.6f);
            const float Period = Span / 5f;
            // Broad steps up on either hand, and still water between them.
            await Slices.Breath;
            Loft("Steps", Period, 4, r =>
            {
                var p = new List<Vector2>();
                for (int k = 5; k >= 0; k--) { p.Add(new Vector2(-(20f + 17f * (k + 1)), -23f + 4.6f * (k + 1))); p.Add(new Vector2(-(20f + 17f * k), -23f + 4.6f * (k + 1))); }
                p.Add(new Vector2(-20f, -23f)); p.Add(new Vector2(-15f, -23f)); p.Add(new Vector2(-14.4f, -25f)); p.Add(new Vector2(14.4f, -25f)); p.Add(new Vector2(15f, -23f)); p.Add(new Vector2(20f, -23f));
                for (int k = 0; k < 6; k++) { p.Add(new Vector2(20f + 17f * k, -23f + 4.6f * (k + 1))); p.Add(new Vector2(20f + 17f * (k + 1), -23f + 4.6f * (k + 1))); }
                return p.ToArray();
            }, new[] { step, stone, Solid(t => Color.Lerp(t.Background, t.Fog, 0.4f), 0.2f) }, (r, e) => e == 14 ? 2 : e < 12 ? (e % 2 == 1 ? 1 : 0) : e > 16 ? (e % 2 == 1 ? 1 : 0) : 1, 1f);

            // The tablets. Rank by rank up the steps, each row of letters a ship: her name, and in small beside it when and where.
            var ranks = new Transform[4];
            for (int n = 0; n < ranks.Length; n++)
            {
                await Slices.Breath;
                int kind = n;
                ranks[n] = Model("Tablets", of =>
                {
                    for (int rank = 0; rank < 3; rank++)
                    {
                        float x = 4.6f + 17f * rank, foot = -18.6f + 4.6f * rank, tall = 34f + 5f * Hash(kind * 3 + rank, 6930) + 5f * rank;
                        // It leans back a little from the lane and is turned toward whoever is coming.
                        Quaternion q = Quaternion.Euler(0f, 26f, 0f) * Quaternion.Euler(4f, 0f, 0f);
                        Vector3 At(float a, float y, float d) => new Vector3(x, foot, 0f) + q * new Vector3(a, y, d);
                        bool cracked = kind == 2 && rank == 0;
                        float top = cracked ? tall * 0.7f : tall;
                        Slab(of(black), At(0f, top * 0.5f, 0f), new Vector3(9f, top, 1.8f), 0.5f, q);
                        if (cracked) Slab(of(black), At(5.6f, 1.2f, -5f), new Vector3(9f, tall * 0.28f, 1.8f), 0.5f, q * Quaternion.Euler(80f, 14f, 0f));
                        Slab(of(stone), At(0f, 0.7f, 0f), new Vector3(11.4f, 2.2f, 4.4f), 0.6f, q);
                        // A name is one or two words of thin strokes, ragged at the end; the ones further back are only lines.
                        float pitch = rank == 0 ? 1.15f : 2.3f;
                        for (int row = 0; 4f + row * pitch < top - 2f; row++)
                        {
                            float y = 4f + row * pitch, at = -3.7f;
                            if (Hash(row, 6929 + kind + 5 * rank) > 0.93f) continue;
                            for (int word = 0; word < 1 + (int)(1.8f * Hash(row, 6933 + kind)); word++) { float w = 1f + 1.9f * Hash(word + 3 * row, 6931 + kind + 7 * rank); of(row * pitch < 13f ? lit : dim).Box(At(at + w * 0.5f, y, -0.94f), new Vector3(w, 0.26f, 0.1f), q); at += w + 0.4f; }
                            if (rank == 0) of(dim).Box(At(3.2f, y, -0.94f), new Vector3(0.8f, 0.14f, 0.1f), q);
                        }
                        of(flame).Box(At(0f, 1.94f, -1.7f), new Vector3(7f, 0.24f, 0.4f), q);
                    }
                    // Between two tablets, a ship's bell in its frame, or a lamp somebody has left.
                    if (kind % 2 == 0)
                    {
                        for (int e = -1; e <= 1; e += 2) of(stone).Beam(new Vector3(2.4f, -23f, 7f + e * 2f), new Vector3(2.4f, -14.4f, 7f + e * 1.6f), 0.6f); Slab(of(stone), new Vector3(2.4f, -14.2f, 7f), new Vector3(1.2f, 0.9f, 5f), 0.3f);
                        of(bronze).Lathe(new[] { new Vector2(0f, -14.8f), new Vector2(0.7f, -15f), new Vector2(0.9f, -16.4f), new Vector2(1.5f, -17.9f), new Vector2(1.3f, -17.9f) }, 14, new Vector3(2.4f, 0f, 7f), Quaternion.identity);
                    }
                    else for (int k = 0; k < 7; k++) { var c = new Vector3(0.8f + 3.4f * Hash(k, 6940 + kind), -22.9f, 5f + 6f * Hash(k, 6941 + kind)); of(bronze).Tube(new[] { c, c + Vector3.up * 0.7f }, new[] { 0.36f, 0.3f }, 6); of(flame).Tube(new[] { c + Vector3.up * 0.72f, c + Vector3.up * 1.3f }, new[] { 0.16f, 0f }, 5); }
                });
            }
            for (int i = 0; i < 20; i++)
            {
                await Slices.Breath;
                Item it = Beside(Pick(ranks, i), i % 2 == 0 ? 1f : -1f, 0f, 16.6f, (i / 2 + (i % 2 == 0 ? 0.25f : 0.6f)) * Span / 10f);
                if (i % 4 < 2) Lit(it.T, new Vector3(4.6f, -15f, -4f), 15f, 13f, Candle, 0.42f);
            }
            // Anchor cable hung across the sky between masts, from the ships there was nothing else left of.
            Transform[] span =
            {
                Model("Anchor Cable", of =>
                {
                    for (int e = -1; e <= 1; e += 2) { of(bronze).Tube(new[] { new Vector3(e * 36f, -20f, 0f), new Vector3(e * 36f, 36f, 0f) }, new[] { 1.3f, 0.7f }, 10); Slab(of(stone), new Vector3(e * 36f, -14f, 0f), new Vector3(5f, 6f, 5f), 1.2f); }
                    for (int i = 0; i < 36; i++) { float u = (i + 0.5f) / 36f, y = 36f - 44f * u * (1f - u), slope = Mathf.Atan2(-44f * (1f - 2f * u), 72f) * Mathf.Rad2Deg; Slab(of(bronze), new Vector3(-36f + 72f * u, y, 0f), i % 2 == 0 ? new Vector3(2.5f, 1.3f, 0.4f) : new Vector3(2.5f, 0.4f, 1.3f), 0.18f, Quaternion.Euler(0f, 0f, slope)); }
                })
            };
            await Slices.Breath;
            for (int i = 0; i < 4; i++) Astride(Pick(span, i), (i + 0.5f) * Span / 4f);
            // The light lies on the water.
            Transform shine = Node("Water Light", Vector3.zero);
            await Slices.Breath;
            for (int k = 0; k < 9; k++) Block(shine, k % 3 == 0 ? wash : dim, new Vector3((Hash(k, 6950) - 0.5f) * 23f, -24.93f, (k + 0.5f) * Period / 9f), new Vector3(1.6f + 3.4f * Hash(k, 6951), 0.04f, 0.18f));
            await Slices.Breath;
            Strew(shine, Period);
            Specks(60, Shine(t => t.Accent * 1.1f), new Vector3(0.05f, 0.05f, 0.05f), Vector3.zero, 28f, 0.96f, 6955);
        }

        /// <summary>The landmark of the Roll: a dreadnought's whole bow stood upright on the highest step, with all the ranks below it.</summary>
        Transform Monument()
        {
            Transform end = Node("The Monument", Vector3.zero);
            Material[] tones = Tones(7, t => t.Background * 0.8f, t => Color.Lerp(t.Fog, t.Rock, 0.9f) * 1.3f);
            Material flame = Distant(t => Candle * 1f), dim = Distant(t => Candle * 0.5f);
            Shape(end, "tablet field", tones, s =>
            {
                for (int k = 0; k < 6; k++) { Slab(s, new Vector3(0f, -29f + 3.4f * k, 2f + 3.4f * k), new Vector3(190f - 26f * k, 3.4f, 8f), 0.5f); for (int i = 0; i < 26; i++) { float x = (i - 12.5f) * (7f - 0.8f * k); if (Mathf.Abs(x) > 15f) Slab(s, new Vector3(x, -22f + 3.4f * k, 1f + 3.4f * k), new Vector3(2.4f, 10f, 1f), 0.3f); } }
            }, 0.24f);
            Shape(end, "upright bow", tones, s =>
            {
                Vector3 On(int e, float v) { float w = 15f * Mathf.Pow(Mathf.Max(0f, 1f - v), 0.62f) + 0.2f, a = e * Mathf.PI / 5f; return new Vector3(Mathf.Cos(a) * w * (e == 0 || e == 5 ? 1f : 1f), -10f + 78f * v, 14f - Mathf.Sin(a) * w * 1.1f); }
                for (int k = 0; k < 12; k++) for (int e = 0; e < 5; e++) { Vector3 a = On(e, k / 12f), b = On(e + 1, k / 12f), c = On(e + 1, (k + 1f) / 12f), d = On(e, (k + 1f) / 12f); s.Face(a, b, c, d, (a + d) * 0.5f + (b + c) * 0.5f - new Vector3(0f, a.y + d.y, 28f)); if (k % 2 == 0) s.Beam(a + Vector3.back * 0.2f, b + Vector3.back * 0.2f, 0.7f); }
                for (int k = 0; k < 12; k++) s.Beam(new Vector3(0f, -10f + 78f * k / 12f, 13.4f - 16.5f * Mathf.Pow(1f - k / 12f, 0.62f)), new Vector3(0f, -10f + 78f * (k + 1f) / 12f, 13.4f - 16.5f * Mathf.Pow(1f - (k + 1f) / 12f, 0.62f)), 1.5f);
                for (int e = -1; e <= 1; e += 2) { s.Tube(new[] { new Vector3(e * 8.4f, 9f, 3f), new Vector3(e * 9.4f, 9f, -1f) }, new[] { 2.4f, 2.8f }, 12); s.Beam(new Vector3(e * 9.4f, 9f, -1.4f), new Vector3(e * 11f, -8f, -1f), 0.8f); s.Beam(new Vector3(e * 7.4f, -8f, -1.4f), new Vector3(e * 14.4f, -8f, -1.4f), 1.1f); }
            }, 0.04f);
            Dressed(end, "Field Lights", of => { for (int k = 0; k < 6; k++) for (int i = 0; i < 26; i++) { float x = (i - 12.5f) * (7f - 0.8f * k); if (Mathf.Abs(x) > 15f) of(Hash(i, 6960 + k) > 0.5f ? flame : dim).Box(new Vector3(x, -26.4f + 3.4f * k, 0f + 3.4f * k), new Vector3(2.6f, 0.4f, 0.3f)); } of(flame).Box(new Vector3(0f, -10.6f, -4f), new Vector3(20f, 0.7f, 0.4f)); });
            Lit(end, new Vector3(0f, -4f, -5f), 46f, 38f, Candle, 0.4f);
            return end;
        }

        // ---------------------------------------------------------------- the Burn

        async void FlameWall()
        {
            Material[] mats = { Solid(t => t.Rock * 0.2f, 0.07f, Surface.Plate, 5f), Solid(t => t.Rock * 0.4f, 0.09f, Surface.Plate, 9f), Solid(t => new Color(0.4f, 0.31f, 0.36f), 0.09f, Surface.Plate, 11f) };
            Material hot = Shine(t => Ember * 1.4f);
            Transform g = Node("Flame Wall", Vector3.zero);
            Mass(g, mats, (a, u) => 14.8f + 6f * Mathf.Pow(1f - u, 2.2f) + (Mathf.Repeat(a * 24f / Tunnel.TwoPi, 1f) < 0.5f ? 0f : 0.9f), -10f, 7f, 84f, 74f, 58f, 0f, (a, r, face) => face == 0 ? (Mathf.Repeat(a * 24f / Tunnel.TwoPi, 1f) < 0.5f ? 1 : 0) : r < 30f ? 2 : 1, 96);
            Dressed(g, "Deflectors", of =>
            {
                // Curved vanes one over another, each throwing the fire up and out; behind each the slot it goes through still glows.
                for (int k = 0; k < 4; k++)
                    for (int i = 0; i < 12; i++)
                    {
                        float a = (i + 0.5f * (k % 2)) * Tunnel.TwoPi / 12f, b = a + Tunnel.TwoPi / 12f * 0.94f, r = 23f + 8.6f * k;
                        Vector3 last0 = Around(a, r, -10.6f), last1 = Around(b, r, -10.6f);
                        for (int n = 1; n <= 4; n++) { float u = n / 4f; Vector3 p0 = Around(a, r + 7f * u, -10.6f - 6f * u * u), p1 = Around(b, r + 7f * u, -10.6f - 6f * u * u); of(mats[n < 3 ? 1 : 2]).Sheet(last0, last1, p1, p0); last0 = p0; last1 = p1; }
                        of(mats[0]).Beam(last0, last1, 0.8f); if (Hash(i, 6970 + k) > 0.3f) of(hot).Beam(Around(a + 0.05f, r + 7.7f, -10.4f), Around(b - 0.05f, r + 7.7f, -10.4f), 0.4f);
                    }
            });
            await Slices.Breath;
            Portal(g);
        }

        async void Burn()
        {
            Material scorch = Solid(t => t.Rock * 0.3f, 0.08f, Surface.Plate, 12f), blue = Solid(t => new Color(0.33f, 0.33f, 0.45f), 0.1f, Surface.Plate, 12f), straw = Solid(t => new Color(0.55f, 0.41f, 0.26f), 0.11f, Surface.Plate, 12f), iron = Solid(t => t.Rock * 0.5f, 0.09f, Surface.Plate, 6f), dark = Solid(t => t.Rock * 0.18f, 0.06f, Surface.Plate, 5f);
            Material hot = Shine(t => t.Accent * 1.3f), white = Shine(t => new Color(1f, 0.78f, 0.45f) * 1.5f), dull = Shine(t => new Color(0.6f, 0.14f, 0.05f));
            const float Period = Span / 5f;
            // One smooth trough, tempered in bands by the heat that goes down it: straw, then blue, then black where it is worst.
            await Slices.Breath;
            Length[] trough = Loft("Trough", Period, 12, r =>
            {
                const int n = 24;
                var p = new Vector2[n + 1];
                float swell = 0.8f * Mathf.Cos(r * Tunnel.TwoPi / 12f);
                for (int i = 0; i <= n; i++) { float a = Mathf.Lerp(Mathf.PI * 1.11f, Mathf.PI * -0.11f, i / (float)n) * -1f; p[i] = new Vector2(-Mathf.Cos(a) * (43f + swell), Mathf.Sin(a) * -1f); p[i] = new Vector2((43f + swell) * -Mathf.Cos(i * Mathf.PI / n), -(29f + swell) * Mathf.Sin(i * Mathf.PI / n) + 3f); }
                return p;
            }, new[] { scorch, blue, straw }, (r, e) => { float d = Mathf.Abs(e - 11.5f); return d < 3f ? 0 : d < 5f ? 1 : d < 7f ? 2 : d < 9f ? 1 : 0; }, 1f);
            await Slices.Breath;
            foreach (Length l in trough) Smooth(l.Mesh);
            // Seams in its bed that have not cooled.
            Transform seams = Node("Seams", Vector3.zero);
            await Slices.Breath;
            for (int s = -1; s <= 1; s += 2) for (int k = 0; k < 4; k++) Block(seams, k % 2 == 0 ? hot : dull, new Vector3(s * 5.7f, -25.1f, (k + 0.5f) * Period / 4f), new Vector3(0.7f, 0.5f, 9f));
            await Slices.Breath;
            for (int k = 0; k < 2; k++) Block(seams, k == 0 ? dull : hot, new Vector3(0f, -25.6f, (k + 0.5f) * Period / 2f), new Vector3(1.1f, 0.5f, 15f));
            await Slices.Breath;
            Strew(seams, Period);

            // Vanes: blades rooted in the rim that curl in over the trough, in ranks, their edges eaten and still glowing.
            var vanes = new Transform[3];
            for (int n = 0; n < vanes.Length; n++)
            {
                await Slices.Breath;
                int kind = n;
                vanes[n] = Model("Vane", of =>
                {
                    const int parts = 9;
                    // Its spine goes from the rim out and up, then over; it is a wing in section.
                    Vector3 Spine(float u) => new Vector3(27f - 24f * Mathf.Pow(u, 1.7f) + 3f * Mathf.Sin(u * Mathf.PI), -6f + 38f * Mathf.Sin(u * 1.7f), 7f * u * u);
                    for (int k = 0; k < parts; k++)
                    {
                        float u0 = k / (float)parts, u1 = (k + 1f) / parts, c0 = Mathf.Lerp(8f, 3f, u0), c1 = Mathf.Lerp(8f, 3f, u1), t0 = Mathf.Lerp(1.5f, 0.35f, u0), t1 = Mathf.Lerp(1.5f, 0.35f, u1);
                        if (kind == 2 && k > 5) break;       // burnt through
                        Vector3 a = Spine(u0), b = Spine(u1), n0 = Vector3.Cross((b - a).normalized, Vector3.forward).normalized;
                        Vector3 A(float s, float w) => a + Vector3.forward * c0 * s + n0 * t0 * w;
                        Vector3 B(float s, float w) => b + Vector3.forward * c1 * s + n0 * t1 * w;
                        Material m = k < 3 ? iron : k < 5 ? straw : k < 7 ? blue : scorch;
                        for (int w = -1; w <= 1; w += 2) { of(m).Face(A(-0.5f, 0f), A(-0.1f, w), B(-0.1f, w), B(-0.5f, 0f), n0 * w + Vector3.back * 0.4f); of(m).Face(A(-0.1f, w), A(0.5f, 0f), B(0.5f, 0f), B(-0.1f, w), n0 * w + Vector3.forward * 0.2f); }
                        if (k > 3) of(kind == 1 ? dull : hot).Beam(A(-0.52f, 0f), B(-0.52f, 0f), 0.28f);
                        if (k == 5 && kind == 2) of(hot).Beam(B(-0.5f, 0f), B(0.5f, 0f), 0.5f);
                    }
                    Slab(of(dark), new Vector3(29f, -8f, 0f), new Vector3(9f, 11f, 12f), 2.4f); for (int e = -1; e <= 1; e += 2) of(iron).Tube(new[] { new Vector3(33f, -2f, e * 4f), new Vector3(27f, 8f, e * 2f) }, new[] { 1.1f, 0.9f }, 9);
                });
            }
            await Slices.Breath;
            for (int i = 0; i < 20; i++) Beside(Pick(vanes, i), i % 2 == 0 ? 1f : -1f, 0f, 16.4f, (i / 2 + 0.5f) * Span / 10f);

            // Burners let into the bed between the vanes, big as ships' engines, idling.
            Transform[] burner =
            {
                Model("Burner", of =>
                {
                    Quaternion q = Quaternion.Euler(0f, 0f, 52f) * Quaternion.Euler(-16f, 0f, 0f);
                    of(iron).Lathe(new[] { new Vector2(5f, -5f), new Vector2(3f, -2.4f), new Vector2(3.4f, 0f), new Vector2(5.2f, 3.6f), new Vector2(4.8f, 3.8f), new Vector2(2.8f, 0.4f) }, 18, new Vector3(6f, 0f, 0f), q); of(hot).Lathe(new[] { new Vector2(2.9f, 0.3f), new Vector2(1.5f, 0f) }, 16, new Vector3(6f, 0f, 0f), q); of(white).Lathe(new[] { new Vector2(1.5f, 0f), new Vector2(0f, -0.1f) }, 14, new Vector3(6f, 0f, 0f), q);
                    for (int k = 0; k < 6; k++) { float a = k * Tunnel.TwoPi / 6f; of(dark).Beam(new Vector3(6f, 0f, 0f) + q * new Vector3(Mathf.Cos(a) * 3.4f, 0f, Mathf.Sin(a) * 3.4f), new Vector3(6f, 0f, 0f) + q * new Vector3(Mathf.Cos(a) * 6f, -5f, Mathf.Sin(a) * 6f), 0.8f); }
                })
            };
            await Slices.Breath;
            for (int i = 0; i < 10; i++) { Item it = Beside(Pick(burner, i), i % 2 == 0 ? 1f : -1f, -16.4f, 21f, (i / 2 + (i % 2 == 0 ? 0f : 0.5f)) * Span / 5f); Lit(it.T, new Vector3(4.6f, 1.6f, -2.4f), 17f, 17f, Ember, 0.62f); }
            Specks(130, Shine(t => t.Accent * 1.6f), new Vector3(0.05f, 0.05f, 0.4f), new Vector3(20f, 12f, 0f), 28f, 1.25f, 6980);
        }

        /// <summary>The landmark of the Burn: the Citadel, black on its own fire, spire behind spire, its gate a red line at the foot.</summary>
        Transform Citadel()
        {
            Transform end = Node("The Citadel", Vector3.zero);
            Material[] tones = Tones(6, t => t.Background * 0.45f, t => Color.Lerp(t.Background, t.Rock, 0.5f)), back = Tones(3, t => t.Fog * 0.62f, t => t.Fog * 0.95f);
            Material port = Distant(t => new Color(1f, 0.62f, 0.3f)), stop = Distant(t => Red * 1.35f);
            void Spired(Sculpt s, float x, float z, float w, float foot, float h, int seed)
            {
                // Eight-sided stages, each narrower and turned from the last, with collars where they meet and a mast.
                float y = foot;
                for (int k = 0; k < 4; k++) { float r = w * (1f - 0.21f * k), up = h * (0.36f - 0.06f * k); s.Tube(new[] { new Vector3(x, y, z), new Vector3(x, y + up, z) }, new[] { r, r * 0.94f }, 8); s.Tube(new[] { new Vector3(x, y + up - 0.8f, z), new Vector3(x, y + up + 0.6f, z) }, new[] { r * 1.08f, r * 1.02f }, 8); y += up; }
                s.Tube(new[] { new Vector3(x, y, z), new Vector3(x, y + h * 0.3f, z) }, new[] { w * 0.1f, w * 0.05f }, 6);
                for (int e = -1; e <= 1; e += 2) s.Beam(new Vector3(x + e * w * 1.9f, foot, z), new Vector3(x + e * w * 0.7f, foot + h * (0.4f + 0.2f * Hash(seed, 6990)), z), w * 0.26f);
            }
            Shape(end, "far spires", back, s => { for (int i = 0; i < 13; i++) { float x = (i - 6f) * 12f + 5f * Hash(i, 6991); Spired(s, x, 24f, 3.4f, -24f, 40f + 22f * Hash(i, 6992) - 0.18f * Mathf.Abs(x), i); } });
            Shape(end, "spires", tones, s =>
            {
                Spired(s, 0f, 6f, 11f, -24f, 72f, 40);
                for (int e = -1; e <= 1; e += 2) { Spired(s, e * 21f, 4f, 6.6f, -26f, 50f, 41 + e); Spired(s, e * 38f, 3f, 5.4f, -26f, 37f, 44 + e); Spired(s, e * 55f, 1f, 6f, -26f, 27f, 47 + e); s.Beam(new Vector3(e * 9f, 5f, 5f), new Vector3(e * 20f, 2f, 4f), 1.8f); s.Beam(new Vector3(e * 20f, -4f, 4f), new Vector3(e * 38f, -7f, 3f), 1.6f); }
                for (int i = -9; i <= 9; i++) { Slab(s, new Vector3(i * 9f, -25f + 0.05f * i * i, -1f), new Vector3(8.6f, 15f, 8f), 1.6f); Slab(s, new Vector3(i * 9f, -16.4f + 0.05f * i * i, -2f), new Vector3(3f, 4f, 8f), 0.8f); }
            }, 0.18f);
            Dressed(end, "Citadel Lights", of =>
            {
                for (int i = 0; i < 90; i++) { int t = (int)(Hash(i, 6995) * 6.99f) - 3; float x = t == 0 ? 0f : Mathf.Sign(t) * new[] { 21f, 38f, 55f }[Mathf.Abs(t) - 1], w = t == 0 ? 11f : new[] { 6.6f, 5.4f, 6f }[Mathf.Abs(t) - 1], h = t == 0 ? 72f : new[] { 50f, 37f, 27f }[Mathf.Abs(t) - 1], v = Hash(i, 6996); of(port).Box(new Vector3(x + (Hash(i, 6997) - 0.5f) * w * (1f - 0.6f * v), -14f + h * 0.7f * v, 5.4f - Mathf.Abs(t) - w * 0.98f), new Vector3(0.5f, 0.8f, 0.3f)); }
                of(stop).Box(new Vector3(0f, -19f, -5.4f), new Vector3(13f, 0.9f, 0.4f)).Box(new Vector3(0f, -24f, -5.4f), new Vector3(1f, 9f, 0.4f));
            });
            for (int i = 0; i < 3; i++) plumes.Add(new Plume { R = Lit(end, new Vector3((i - 1f) * 34f, -8f, 28f), 92f, 74f, Color.white, 1f), Seed = i * 1.7f });
            return end;
        }
    }
}
