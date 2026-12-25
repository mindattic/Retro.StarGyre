using System;
using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Stage 64, Mast Forest (RSG-T279), from its edge to its heart. The Plantation: red masts in rows on raw red ground, so new that
    /// the footings are still pale and the last of them stand half built, every one with its horns turned inward. Down through a
    /// cable portal to the Feed Halls under it, where the power goes round in bronze waveguides between banks of transformers. And out
    /// by the throat of a horn into the Crown: a cold bowl under a web of wire, and the one aerial that all the rest are aimed at.
    /// </summary>
    public sealed class MastForest : Wrought
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() => Biomes.Own<MastForest>(64);

        static readonly Color Warning = new Color(1f, 0.24f, 0.2f), Paint = new Color(0.62f, 0.1f, 0.075f), Bronze = new Color(0.5f, 0.35f, 0.19f), Cool = new Color(0.72f, 1f, 0.88f);
        const float Land = -21f;
        District rows, halls, crown;
        Transform cage;

        protected override District[] Course() => new[]
        {
            rows = new District
            {
                Name = "The Plantation",
                Look = t =>
                {
                    t.Rock = new Color(0.4f, 0.27f, 0.25f); t.Accent = Warning;
                    t.Fog = new Color(0.205f, 0.092f, 0.098f); t.Background = new Color(0.06f, 0.028f, 0.038f); t.FogStart = 40f; t.FogEnd = 182f;
                },
                Air = new Surrounds.Place { Banks = 26, Thick = 0.24f, Size = 34f, Tint = 0.12f, From = 195f, To = 345f },
                Build = Rows, Mark = Horizon, Up = 2f
            },
            halls = new District
            {
                Name = "The Feed Halls", From = 0.32f, Closed = true,
                Look = t =>
                {
                    t.Rock = new Color(0.36f, 0.42f, 0.39f); t.Accent = Cool;
                    t.Fog = new Color(0.115f, 0.165f, 0.15f); t.Background = new Color(0.045f, 0.07f, 0.065f); t.FogStart = 32f; t.FogEnd = 160f;
                },
                Air = new Surrounds.Place { Banks = 18, Thick = 0.18f, Size = 24f, Tint = 0.08f },
                Gate = Headwall, Build = Halls, Mark = Switchwall
            },
            crown = new District
            {
                Name = "The Crown", From = 0.63f,
                Look = t =>
                {
                    t.Rock = new Color(0.46f, 0.51f, 0.57f); t.Accent = new Color(0.72f, 0.86f, 1f);
                    t.Fog = new Color(0.215f, 0.275f, 0.34f); t.Background = new Color(0.1f, 0.14f, 0.19f); t.FogStart = 38f; t.FogEnd = 178f;
                },
                Air = new Surrounds.Place { Banks = 32, Thick = 0.28f, Size = 32f, Pale = 0.4f, From = 200f, To = 340f },
                Gate = Horn, Build = Crown, Mark = Aerial, Up = 2f
            }
        };

        protected override void Going(float dt)
        {
            // The aerial takes a bearing, holds it, and goes to the next.
            if (Marked == crown) { float u = Mathf.Repeat(Clock * 0.09f, 3f); int k = (int)u; float a = Bearing(k), b = Bearing((k + 1) % 3); cage.localRotation = Quaternion.Euler(0f, Mathf.Lerp(a, b, Ease(0.62f, 1f, u - k)), 0f); }
        }
        static float Bearing(int k) => k == 0 ? -16f : k == 1 ? 9f : 24f;

        // ---------------------------------------------------------------- what masts are made of

        /// <summary>A lattice mast on a pin, painted in broad bands, guyed in three directions at three heights.</summary>
        static void Mast(Func<Material, Sculpt> of, Material[] band, Material steel, Vector3 foot, float tall, float wide, int bays)
        {
            Slab(of(steel), foot + Vector3.up * 1.2f, new Vector3(wide * 0.7f, 2.4f, wide * 0.7f), 0.3f);
            for (int b = 0; b < bays; b++) Lattice(of(band[b % band.Length]), foot + Vector3.up * (2.4f + (tall - 2.4f) * b / bays), foot + Vector3.up * (2.4f + (tall - 2.4f) * (b + 1f) / bays), wide, wide * 0.13f, 3);
        }

        /// <summary>A horn and its feed, looking along -x: at the lane.</summary>
        static void Ear(Sculpt s, Sculpt dark, Vector3 at, float size, float down)
        {
            Quaternion q = Quaternion.Euler(0f, 0f, down);
            Vector3 P(float x, float y, float z) => at + q * new Vector3(x, y, z) * size;
            for (int k = 0; k < 4; k++)
            {
                float a = (k + 0.5f) * Mathf.PI * 0.5f, b = a + Mathf.PI * 0.5f;
                Vector3 C(float t, float r, float x) => P(x, Mathf.Sign(Mathf.Sin(t)) * r, Mathf.Sign(Mathf.Cos(t)) * r * 0.8f);
                s.Sheet(C(a, 1f, -1f), C(b, 1f, -1f), C(b, 0.3f, 0.7f), C(a, 0.3f, 0.7f));
                s.Beam(C(a, 1.04f, -1f), C(b, 1.04f, -1f), 0.16f * size);
            }
            dark.Box(P(0.72f, 0f, 0f), new Vector3(0.2f, 0.7f, 0.6f) * size, q);
            Slab(s, P(1.3f, 0f, 0f), new Vector3(1.2f, 1f, 0.9f) * size, 0.12f * size, q);
        }

        // ---------------------------------------------------------------- the Plantation

        void Rows()
        {
            Material earth = Finish.On(Solid(t => t.Rock * 0.5f, 0.07f, Surface.Sand, 19f), Finish.Kind.Asphalt, 0.05f), track = Finish.On(Solid(t => t.Rock * 0.36f, 0.07f, Surface.Sand, 9f), Finish.Kind.Asphalt, 0.08f), fresh = Finish.On(Solid(t => new Color(0.52f, 0.47f, 0.45f), 0.09f, Surface.Sand, 9f), Finish.Kind.Concrete, 0.12f);
            Material red = Solid(t => Paint * 0.86f, 0.13f, Surface.Plate, 5f), white = Solid(t => new Color(0.6f, 0.55f, 0.53f), 0.11f, Surface.Plate, 5f), steel = Solid(t => t.Rock * 0.44f, 0.08f, Surface.Plate, 5f), dark = Solid(t => t.Rock * 0.2f, 0.05f), hazard = Solid(t => new Color(0.54f, 0.42f, 0.14f), 0.1f, Surface.Hazard, 2f);
            Material lamp = Shine(t => Warning * 1.6f), work = Shine(t => new Color(1f, 0.8f, 0.6f) * 1.2f);
            const float Period = Span / 2f;
            const int Cuts = 24;
            // Bulldozed ground: a graded track down the middle, its drains, and beyond them the ridges it was planted along.
            float[] xs = { -120f, -96f, -78f, -63f, -51f, -42f, -35f, -29f, -24f, -19.5f, -16.5f, -14.6f, -13f, -11f, 0f, 11f, 13f, 14.6f, 16.5f, 19.5f, 24f, 29f, 35f, 42f, 51f, 63f, 78f, 96f, 120f };
            Length[] ground = Loft("Plantation Ground", Period, Cuts, r => Array.ConvertAll(xs, x =>
            {
                float far = Mathf.Abs(x), z = r * Tunnel.TwoPi / Cuts, y = Land - 1.2f;
                if (far > 13.5f && far < 16f) y -= 2f;
                if (far > 16f) y += 0.9f * Mathf.Sin(x * 0.42f + 0.5f * Mathf.Sin(z)) + 0.7f * Mathf.Sin(2f * z + x * 0.11f) + 0.05f * (far - 16f);
                return new Vector2(x, y + (far < 12f ? 0f : 0.25f * Mathf.Sin(3f * z + x)));
            }), new[] { earth, track }, (r, e) => Mathf.Abs(xs[e] + xs[e + 1]) < 30f ? 1 : 0, 1f);
            Modelled.Smooth(Array.ConvertAll(ground, l => l.Mesh));

            // The masts, four ways: whole, whole and taller, one still going up under its crane, one with its horns only half hung.
            var masts = new Transform[4];
            for (int n = 0; n < masts.Length; n++)
            {
                int kind = n;
                float tall = kind == 1 ? 82f : kind == 2 ? 33f : 66f;
                masts[n] = Model("Mast", of =>
                {
                    Vector3 foot = new Vector3(9f, Land - 1f, 0f);
                    Slab(of(fresh), foot + Vector3.up * 0.7f, new Vector3(8f, 2.4f, 8f), 0.5f); Slab(of(fresh), foot + Vector3.up * 2.4f, new Vector3(4.4f, 1.6f, 4.4f), 0.4f);
                    Mast(of, new[] { red, white }, steel, foot + Vector3.up * 3f, tall, 2.5f, kind == 2 ? 3 : kind == 1 ? 8 : 6);
                    for (int g = 0; g < 3; g++)
                    {
                        // Guys, and the block of new concrete each is tied down to. None of them comes toward the lane.
                        float a = (-80f + 80f * g) * Mathf.Deg2Rad;
                        Vector3 block = foot + new Vector3(Mathf.Cos(a) * 19f, 0.6f, Mathf.Sin(a) * 17f);
                        Slab(of(fresh), block, new Vector3(3f, 2f, 3f), 0.4f); of(hazard).Beam(block + Vector3.up * 0.8f, Vector3.Lerp(block, foot + Vector3.up * tall * 0.5f, 0.09f), 0.34f);
                        for (int k = 1; k <= (kind == 2 ? 1 : 3); k++) of(steel).Beam(block + Vector3.up * 0.8f, foot + Vector3.up * (tall * (kind == 2 ? 0.8f : 0.32f * k)), 0.17f);
                    }
                    // A bank of horns, looking in over the lane and down a little.
                    if (kind != 2)
                        for (int k = 0; k < (kind == 3 ? 2 : 4); k++)
                        {
                            float y = foot.y + 17f + 9.5f * k;
                            Ear(of(k % 2 == 0 ? white : red), of(dark), new Vector3(5.6f, y, 0f), 2.1f, 6f + 4f * k); of(steel).Beam(new Vector3(7.4f, y, 0f), new Vector3(9f, y + 0.6f, 0f), 0.7f);
                        }
                    else
                    {
                        // A climbing jib with the next length in its slings.
                        Lattice(of(hazard), foot + new Vector3(-2.6f, 24f, 0f), foot + new Vector3(-2.6f, 46f, 0f), 1.3f, 0.2f, 7); Lattice(of(hazard), foot + new Vector3(-5.6f, 46f, 0f), foot + new Vector3(12f, 49f, 0f), 1.2f, 0.18f, 6);
                        of(dark).Beam(foot + new Vector3(10f, 48f, 0f), foot + new Vector3(10f, 40f, 0f), 0.14f); Lattice(of(white), foot + new Vector3(10f, 28f, 0f), foot + new Vector3(10f, 40f, 0f), 2.4f, 0.3f, 3);
                        of(work).Box(foot + new Vector3(-2.6f, 47.6f, -0.9f), new Vector3(1.6f, 0.6f, 0.3f));
                    }
                    // Its feed box, the cable to it, and its lamps.
                    Slab(of(steel), foot + new Vector3(-4.6f, 2f, 3.6f), new Vector3(2.6f, 3.6f, 3f), 0.3f); of(dark).Tube(new[] { foot + new Vector3(-4.6f, 0.8f, 4f), foot + new Vector3(-7f, 0f, 5f), foot + new Vector3(-7.4f, 0f, 14f) }, new[] { 0.34f, 0.34f, 0.34f }, 7);
                    for (int k = 1; k <= (kind == 2 ? 1 : 3); k++) of(lamp).Box(foot + new Vector3(-1.6f, tall * 0.32f * k, -1.4f), Vector3.one * 0.7f);
                });
                if (kind != 2) for (int k = 1; k <= 3; k++) Lantern(masts[n], new Vector3(7.4f, Land + tall * 0.32f * k, -2.2f), 5.5f, Warning * 0.42f, 0f, 0f);
            }
            for (int i = 0; i < 16; i++) Beside(Again(masts, i % 8 == 5 ? 2 : i % 4 == 2 ? 0 : i), i % 2 == 0 ? 1f : -1f, 0f, 17.4f + 2f * Hash(i, 6500), (i / 2 + 0.5f * (i % 2)) * Span / 8f);
            for (int i = 16; i < 40; i++) Beside(Again(masts, i % 8 == 5 ? 2 : i % 4 == 2 ? 1 : i), i % 2 == 0 ? 1f : -1f, 1.5f, 48f + 26f * (i / 2 % 2) + 5f * Hash(i, 6501), (i / 2 + 0.25f + 0.5f * (i % 2)) * Span / 12f, 1.12f);

            // What is left lying about by people in a hurry: lengths of mast, drums of cable, forms round the next footing.
            Transform[] stores =
            {
                Model("Mast Lengths", of =>
                {
                    for (int k = 0; k < 5; k++) { float y = Land + 1.4f + 2.5f * (k / 3), x = 3f + 3.2f * (k % 3) + 1.6f * (k / 3); Lattice(of(k % 2 == 0 ? red : white), new Vector3(x, y, -8f), new Vector3(x, y, 8f), 2.3f, 0.28f, 5); }
                    for (int e = -1; e <= 1; e += 2) of(steel).Box(new Vector3(6f, Land + 0f, e * 5f), new Vector3(11f, 0.5f, 0.6f));
                }),
                Model("Cable Drums", of =>
                {
                    for (int k = 0; k < 3; k++)
                    {
                        Vector3 c = new Vector3(4f + 0.8f * k, Land + 2.7f, (k - 1f) * 6.4f);
                        for (int e = -1; e <= 1; e += 2) of(k == 1 ? hazard : white).Lathe(new[] { new Vector2(0f, -0.2f), new Vector2(2.7f, -0.2f), new Vector2(2.7f, 0.2f), new Vector2(0f, 0.2f) }, 16, c + Vector3.forward * e * 1.6f, Onward);
                        of(dark).Tube(new[] { c + Vector3.back * 1.5f, c + Vector3.forward * 1.5f }, new[] { 1.9f, 1.9f }, 14);
                    }
                }),
                Model("New Footing", of =>
                {
                    Slab(of(fresh), new Vector3(6f, Land + 0.4f, 0f), new Vector3(8f, 2.2f, 8f), 0.4f);
                    for (int k = 0; k < 16; k++) of(steel).Beam(new Vector3(3.4f + 1.7f * (k % 4), Land + 1.4f, -2.6f + 1.7f * (k / 4)), new Vector3(3.4f + 1.7f * (k % 4), Land + 4f + 0.6f * Hash(k, 6502), -2.6f + 1.7f * (k / 4)), 0.2f);
                    for (int e = -1; e <= 1; e += 2) { of(hazard).Box(new Vector3(6f, Land + 1.2f, e * 6.4f), new Vector3(9f, 0.7f, 0.24f)); for (int k = -1; k <= 1; k += 2) of(steel).Beam(new Vector3(6f + 4f * k, Land - 0.4f, e * 6.4f), new Vector3(6f + 4f * k, Land + 1.8f, e * 6.4f), 0.2f); }
                })
            };
            for (int i = 0; i < 12; i++) Beside(Pick(stores, i), i % 2 == 0 ? 1f : -1f, 0f, 16f + 12f * (i % 3 == 1 ? 1f : 0f), (i + 0.45f) * Span / 12f);
            Specks(50, Shine(t => Color.Lerp(t.Fog, t.Rock, 0.7f)), new Vector3(0.05f, 0.05f, 0.05f), Vector3.zero, 26f, 1.05f, 6510);
        }

        /// <summary>The landmark of the Plantation: masts to the horizon and over it, all leaning to one place, a red dawn behind.</summary>
        Transform Horizon()
        {
            Transform end = Node("The Forest", Vector3.zero);
            Material sky = Ramp(t => t.Background, t => t.Fog, t => Color.Lerp(t.Fog, new Color(0.72f, 0.24f, 0.14f), 0.55f), t => new Color(0.86f, 0.42f, 0.24f));
            // The light low behind them, in long level bands.
            var from = Modelling.Sheet("dawn", 36, 24, (i, j) => new Vector3((i - 18f) * 8.4f, -28f + j * 2.6f, 32f), Vector3.back);
            Modelling.Shade(end, from, sky, (v, n) =>
            {
                float up = Mathf.InverseLerp(-28f, 34f, v.y), side = Mathf.Exp(-(v.x - 18f) * (v.x - 18f) / 3800f), band = Modelling.Noise(new Vector3(v.x * 0.02f, v.y * 0.3f, 0f), 61f);
                return Mathf.Clamp01((1f - Mathf.SmoothStep(0f, 1f, up)) * (0.35f + 0.6f * side) + 0.22f * band * side * (1f - up));
            });
            Material[] far = Tones(3, t => Color.Lerp(t.Background, t.Fog, 0.75f), t => Color.Lerp(t.Fog, t.Rock, 0.3f)), mid = Tones(4, t => Color.Lerp(t.Background, t.Fog, 0.35f), t => Color.Lerp(t.Fog, Paint, 0.45f)), near = Tones(5, t => t.Background * 0.9f, t => Color.Lerp(t.Rock, Paint, 0.7f) * 0.95f);
            Material lamp = Distant(t => Warning * 1.15f);
            void Row(Sculpt s, int many, float gap, float ground, float tall, float wide, float z, int salt, bool guys)
            {
                for (int i = 0; i < many; i++)
                {
                    float x = (i - (many - 1) * 0.5f) * gap + gap * 0.5f * (Hash(i, salt) - 0.5f), h = tall * (0.75f + 0.5f * Hash(i, salt + 1));
                    // Each a little toward the middle: that is what they are for.
                    Vector3 a = new Vector3(x, ground, z), b = new Vector3(x * 0.975f, ground + h, z);
                    s.Beam(a, b, wide);
                    for (int k = 0; k < 3; k++) { float u = 0.5f + 0.17f * k; Vector3 p = Vector3.Lerp(a, b, u); s.Box(p + new Vector3(-Mathf.Sign(x) * wide * 1.5f, 0f, -0.4f), new Vector3(wide * 2.4f, wide * 2.2f, wide)); }
                    if (guys) for (int e = -1; e <= 1; e += 2) for (int k = 1; k <= 2; k++) s.Beam(Vector3.Lerp(a, b, 0.45f * k), a + new Vector3(e * h * 0.42f, 0f, -1f), 0.22f);
                }
            }
            Shape(end, "far masts", far, s => { Row(s, 60, 4.4f, -27f, 24f, 0.5f, 24f, 6520, false); Slab(s, new Vector3(0f, -38f, 26f), new Vector3(300f, 26f, 4f), 1f); });
            Shape(end, "middle masts", mid, s => { Row(s, 24, 10f, -32f, 44f, 0.9f, 14f, 6524, true); Slab(s, new Vector3(0f, -44f, 16f), new Vector3(300f, 26f, 4f), 1f); });
            // The Great Mast, on three legs, off to the right.
            Shape(end, "great mast", near, s =>
            {
                var top = new Vector3(30f, 58f, 0f);
                for (int k = 0; k < 3; k++) { Vector3 leg = new Vector3(30f + 17f * (k - 1), -38f, k == 1 ? -10f : 4f), knee = Vector3.Lerp(leg, new Vector3(30f, 20f, 0f), 0.9f); Lattice(s, leg, knee, 4f, 0.8f, 9); Slab(s, leg, new Vector3(8f, 5f, 6f), 1f); }
                Lattice(s, new Vector3(30f, 12f, 0f), top, 5.4f, 0.9f, 10); s.Beam(top, top + Vector3.up * 16f, 0.9f);
                for (int k = 0; k < 4; k++) { float y = 18f + 10f * k; Slab(s, new Vector3(30f, y, 0f), new Vector3(15f, 1.6f, 7f), 0.4f); for (int e = -1; e <= 1; e += 2) Ear(s, s, new Vector3(30f + e * 7.5f - 1f, y + 3.6f, -2f), 2.6f, 14f); }
                Slab(s, new Vector3(0f, -52f, 2f), new Vector3(300f, 26f, 14f), 2f);
            });
            Dressed(end, "Forest Lamps", of =>
            {
                for (int i = 0; i < 60; i += 2) of(lamp).Box(new Vector3((i - 29.5f) * 4.4f, -27f + 24f * (0.75f + 0.5f * Hash(i, 6521)), 22f), Vector3.one * 0.6f);
                for (int i = 0; i < 24; i++) of(lamp).Box(new Vector3((i - 11.5f) * 9.75f, -32f + 44f * (0.75f + 0.5f * Hash(i, 6525)), 12f), Vector3.one * 0.9f);
                for (int k = 0; k < 4; k++) for (int e = -1; e <= 1; e += 2) of(lamp).Box(new Vector3(30f + e * 7f, 19.4f + 10f * k, -4f), Vector3.one * 1.1f);
            });
            Lit(end, new Vector3(30f, 74f, -3f), 17f, 17f, Warning, 0.5f);
            return end;
        }

        // ---------------------------------------------------------------- the Feed Halls

        /// <summary>The way under: a concrete headwall cut into the bank, with every feed the forest has going in round the opening.</summary>
        void Headwall()
        {
            Material core = Finish.On(Solid(t => t.Rock * 0.26f, 0.06f, Surface.Sand, 9f), Finish.Kind.Concrete, 0.1f), wall = Finish.On(Solid(t => new Color(0.4f, 0.37f, 0.36f), 0.09f, Surface.Sand, 12f), Finish.Kind.Concrete, 0.12f), pale = Finish.On(Solid(t => new Color(0.5f, 0.47f, 0.45f), 0.1f, Surface.Sand, 12f), Finish.Kind.Concrete, 0.12f);
            Material bronze = Solid(t => Bronze * 0.85f, 0.1f, Surface.Plate, 5f), dark = Solid(t => t.Rock * 0.22f, 0.05f, Surface.Plate, 5f), red = Solid(t => Paint * 0.8f, 0.12f, Surface.Plate, 5f), lamp = Shine(t => Cool * 1.3f);
            Transform g = Node("Cable Portal", Vector3.zero);
            float Hole(float a) => Square(a, 16.4f, 15.6f, 9f);
            Mass(g, new[] { core }, (a, u) => Hole(a), -4f, 9f, 98f, 72f, 62f, 0f, (a, r, face) => 0, 48);
            Dressed(g, "Portal Works", of =>
            {
                // Poured in lifts, each set back from the one under it, buttressed.
                Cladding(of(wall), of(pale), a => Hole(a) + 2.4f, 94f, 64f, 58f, -4.4f, 16f, 9.5f, 6530, 0.24f);
                for (int s = -1; s <= 1; s += 2)
                {
                    for (int k = 0; k < 4; k++) { float x = s * (29f + 17f * k); Slab(of(pale), new Vector3(x, -14f, -9f), new Vector3(5f, 92f - 9f * k, 8f), 1f); }
                    Slab(of(pale), new Vector3(s * 19f, 0f, -6.4f), new Vector3(4.4f, 40f, 5f), 0.8f);
                    // Waveguides, rank on rank, bending in from the forest and through the wall beside the opening.
                    for (int k = 0; k < 6; k++)
                    {
                        float y = -15f + 5.6f * k, x = s * 23.4f;
                        Slab(of(bronze), new Vector3(x, y, -12f), new Vector3(3f, 1.9f, 15f), 0.3f); Slab(of(bronze), new Vector3(s * 47f, y, -18.4f), new Vector3(50f, 1.9f, 3f), 0.3f);
                        for (int f = 0; f < 3; f++) Slab(of(dark), new Vector3(x, y, -16f + 4.4f * f), new Vector3(3.6f, 2.5f, 0.6f), 0.14f); for (int f = 0; f < 5; f++) Slab(of(dark), new Vector3(s * (28f + 9f * f), y, -18.4f), new Vector3(0.6f, 2.5f, 3.6f), 0.14f);
                    }
                }
                Slab(of(pale), new Vector3(0f, 19f, -7f), new Vector3(44f, 5f, 7f), 1f); Slab(of(pale), new Vector3(0f, -18f, -6f), new Vector3(36f, 4f, 5f), 0.8f);
                Slab(of(red), new Vector3(0f, 19f, -10.8f), new Vector3(20f, 2.4f, 0.8f), 0.2f); for (int k = 0; k < 5; k++) of(lamp).Box(new Vector3((k - 2f) * 7f, 16f, -8.6f), new Vector3(2.6f, 0.3f, 0.8f));
            });
            Portal(g);
        }

        void Halls()
        {
            Material floor = Finish.On(Solid(t => t.Rock * 0.42f, 0.08f, Surface.Sand, 12f), Finish.Kind.Concrete, 0.3f), wall = Finish.On(Solid(t => t.Rock * 0.5f, 0.08f, Surface.Sand, 14f), Finish.Kind.Concrete, 0.12f), dado = Solid(t => new Color(0.16f, 0.25f, 0.22f), 0.09f, Surface.Plate, 8f), dark = Solid(t => t.Rock * 0.22f, 0.06f, Surface.Plate, 5f);
            Material bronze = Solid(t => Bronze * 0.92f, 0.11f, Surface.Plate, 5f), casing = Solid(t => new Color(0.3f, 0.38f, 0.35f), 0.09f, Surface.Plate, 6f), white = Solid(t => new Color(0.66f, 0.66f, 0.6f), 0.12f), copper = Solid(t => new Color(0.56f, 0.3f, 0.17f), 0.11f), hazard = Solid(t => new Color(0.52f, 0.42f, 0.15f), 0.1f, Surface.Hazard, 2f);
            Material tube = Shine(t => Cool * 1.2f), red = Shine(t => Warning * 1.3f);
            bronze.SetFloat("_Gloss", 0.5f);
            const float Bay = Span / 10f;
            // The hall: a sunk way down the middle, a plinth each side, a panelled wall and a shallow vault.
            Loft("Hall Floor", Bay, 2, r => new[] { new Vector2(-46f, -15.4f), new Vector2(-17f, -15.4f), new Vector2(-16.2f, -16.2f), new Vector2(-16.2f, -19.4f), new Vector2(-15.6f, -20f), new Vector2(15.6f, -20f), new Vector2(16.2f, -19.4f), new Vector2(16.2f, -16.2f), new Vector2(17f, -15.4f), new Vector2(46f, -15.4f) },
                new[] { floor, dado }, (r, e) => e == 2 || e == 6 ? 1 : 0, 1f);
            Sides("Hall Wall", Bay, 8, r => { float x = r < 2 ? 43f : 46f; return new[] { new Vector2(x, -15.4f), new Vector2(x, -7f), new Vector2(x + 0.4f, -6.4f), new Vector2(x + 0.4f, 22f), new Vector2(39f, 30f), new Vector2(24f, 35f), new Vector2(0f, 37f) }; },
                new[] { wall, dado, dark }, (r, e) => e < 2 ? 1 : e > 4 ? 2 : 0);

            // Each bay of it: the arch rib, trays of cable along the vault, and the strip light the walkway has.
            Transform iron = Node("Hall Iron", Vector3.zero);
            Dressed(iron, "Arch", of =>
            {
                for (int s = -1; s <= 1; s += 2)
                {
                    Slab(of(casing), new Vector3(s * 42.6f, 4f, 2.4f), new Vector3(2f, 40f, 2.4f), 0.4f); of(casing).Beam(new Vector3(s * 42.6f, 22f, 2.4f), new Vector3(s * 24f, 33f, 2.4f), 1.8f); of(casing).Beam(new Vector3(s * 24f, 33f, 2.4f), new Vector3(0f, 35.4f, 2.4f), 1.8f);
                    // The waveguides: three square mains on brackets, joint flanges at every bay.
                    for (int k = 0; k < 3; k++)
                    {
                        float y = 13.6f + 4f * k, x = s * (17.6f + 1.8f * k);
                        Slab(of(bronze), new Vector3(x, y, Bay * 0.5f), new Vector3(2.8f, 2f, Bay - 0.1f), 0.22f);
                        for (int f = 0; f < 2; f++) { Slab(of(copper), new Vector3(x, y, 1f + f * Bay * 0.5f), new Vector3(3.6f, 2.8f, 0.7f), 0.16f); for (int c = 0; c < 4; c++) of(dark).Box(new Vector3(x + (c % 2 - 0.5f) * 3f, y + (c / 2 - 0.5f) * 2.2f, 0.5f + f * Bay * 0.5f), new Vector3(0.3f, 0.3f, 0.5f)); }
                    }
                    of(dark).Beam(new Vector3(s * 22.8f, 24f, 2.4f), new Vector3(s * 22.8f, 11.6f, 2.4f), 0.5f); of(dark).Beam(new Vector3(s * 22.8f, 11.6f, 2.4f), new Vector3(s * 16.4f, 11.6f, 2.4f), 0.5f); of(dark).Beam(new Vector3(s * 22.8f, 24f, 2.4f), new Vector3(s * 30f, 32f, 2.4f), 0.5f);
                    for (int k = 0; k < 6; k++) of(k == 2 ? hazard : dark).Beam(new Vector3(s * (6f + 1.1f * k), 30.4f, 0f), new Vector3(s * (6f + 1.1f * k), 30.4f, Bay), 0.5f);
                    for (int k = 0; k < 4; k++) of(casing).Box(new Vector3(s * 8.8f, 29.8f, (k + 0.5f) * Bay / 4f), new Vector3(8f, 0.3f, 0.5f));
                    of(tube).Box(new Vector3(s * 16f, -18.3f, Bay * 0.5f), new Vector3(0.24f, 0.3f, Bay * 0.55f)); of(tube).Box(new Vector3(s * 12.4f, 28.6f, Bay * 0.5f), new Vector3(0.6f, 0.4f, Bay * 0.6f));
                    of(casing).Beam(new Vector3(s * 17.2f, -14f, 0f), new Vector3(s * 17.2f, -14f, Bay), 0.16f); for (int k = 0; k < 4; k++) of(casing).Beam(new Vector3(s * 17.2f, -15.4f, (k + 0.5f) * Bay / 4f), new Vector3(s * 17.2f, -14f, (k + 0.5f) * Bay / 4f), 0.14f);
                }
                for (int k = 0; k < 2; k++) of(hazard).Box(new Vector3(0f, -19.9f, (k + 0.25f) * Bay * 0.5f), new Vector3(1f, 0.1f, 4f));
            });
            Strew(iron, Bay);

            // What stands on the plinths.
            Transform[] plant =
            {
                Model("Transformer", of =>
                {
                    Slab(of(casing), new Vector3(8f, -7f, 0f), new Vector3(11f, 14f, 13f), 1f); Slab(of(dark), new Vector3(8f, -14.6f, 0f), new Vector3(13f, 1.8f, 15f), 0.4f); Slab(of(casing), new Vector3(8f, 0.8f, 0f), new Vector3(9f, 1.6f, 11f), 0.5f);
                    for (int k = 0; k < 11; k++) Slab(of(casing), new Vector3(1.8f, -7.4f, -5.4f + 1.08f * k), new Vector3(2.4f, 11f, 0.42f), 0.12f);
                    // Three porcelains, skirted, the busbar over them.
                    for (int k = 0; k < 3; k++)
                    {
                        var c = new Vector3(8f, 1.6f, (k - 1f) * 4f);
                        var line = new Vector2[13];
                        for (int i = 0; i < 12; i++) line[i] = new Vector2(i % 2 == 0 ? 0.6f : 1.25f - 0.03f * i, 0.52f * i);
                        line[12] = new Vector2(0.4f, 6.6f);
                        of(white).Lathe(line, 12, c, Quaternion.identity); of(copper).Rod(c + Vector3.up * 6.4f, c + Vector3.up * 8f, 0.3f, 8);
                    }
                    of(copper).Box(new Vector3(8f, 9.6f, 0f), new Vector3(0.5f, 1f, 12f)); of(dark).Rod(new Vector3(11f, 3.4f, -5f), new Vector3(11f, 3.4f, 5f), 1.5f, 14);
                    Slab(of(dark), new Vector3(2f, -4f, 6.9f), new Vector3(2.4f, 5f, 1f), 0.2f); of(red).Box(new Vector3(0.7f, -2.4f, 6.9f), new Vector3(0.2f, 0.4f, 0.4f)); Slab(of(hazard), new Vector3(1.2f, -14.9f, 0f), new Vector3(1.6f, 1.2f, 14f), 0.2f);
                }),
                Model("Tuning Coil", of =>
                {
                    for (int k = 0; k < 9; k++) of(copper).Hoop(new Vector3(8f, -11f + 1.7f * k, 0f), Vector3.right, Vector3.forward, 4.6f, 0.42f, 26, 7);
                    for (int k = 0; k < 6; k++) { float a = k * Tunnel.TwoPi / 6f; Vector3 p = new Vector3(8f + Mathf.Cos(a) * 4.6f, -14f, Mathf.Sin(a) * 4.6f); of(white).Beam(p, p + Vector3.up * 18.6f, 0.7f); }
                    Slab(of(dark), new Vector3(8f, -14.8f, 0f), new Vector3(13f, 1.6f, 13f), 0.4f); Slab(of(casing), new Vector3(8f, 5f, 0f), new Vector3(11f, 0.9f, 11f), 0.3f);
                    of(bronze).Rod(new Vector3(8f, -14f, 0f), new Vector3(8f, 3f, 0f), 1.4f, 14); of(copper).Tube(new[] { new Vector3(8f, 5f, 0f), new Vector3(8f, 9f, 0f), new Vector3(6f, 11f, 0f), new Vector3(4f, 11.4f, 0f) }, new[] { 0.5f, 0.5f, 0.5f, 0.5f }, 8);
                }),
                Model("Rectifiers", of =>
                {
                    for (int k = 0; k < 4; k++)
                    {
                        float z = (k - 1.5f) * 4.2f;
                        Slab(of(casing), new Vector3(6f, -6f, z), new Vector3(8f, 18f, 3.9f), 0.5f);
                        for (int i = 0; i < 6; i++) of(dark).Box(new Vector3(1.96f, -12.4f + 1.3f * i, z), new Vector3(0.2f, 0.7f, 2.8f));
                        of(dark).Box(new Vector3(1.94f, -1.2f, z), new Vector3(0.2f, 4f, 2.6f)); for (int i = 0; i < 3; i++) of(i == 0 && k == 2 ? red : tube).Box(new Vector3(1.8f, 0f - 1.1f * i, z + 0.7f * (i - 1)), new Vector3(0.14f, 0.24f, 0.5f));
                        of(copper).Rod(new Vector3(6f, 3f, z), new Vector3(6f, 12f, z), 0.4f, 8);
                    }
                })
            };
            for (int i = 0; i < 20; i++) Beside(Again(plant, i % 4 == 3 ? 0 : i), i % 2 == 0 ? 1f : -1f, 0f, 20f, (i / 2 + 0.3f + 0.5f * (i % 2)) * Span / 10f);
            for (int i = 0; i < 10; i++)
            {
                Transform t = Node("Hall Light", Vector3.zero);
                for (int s = -1; s <= 1; s += 2) { Lantern(t, new Vector3(s * 12.4f, 28f, 0f), 15f, Cool * 0.12f, 0f, 0f); Lantern(t, new Vector3(s * 24f, 3f, 0f), 34f, Cool * 0.05f, 0f, 0f); }
                Astride(t, (i + 0.5f) * Bay);
            }
        }

        /// <summary>The landmark of the Halls: a wall of switchgear as high as the hill over it, its slats open on what glows behind.</summary>
        Transform Switchwall()
        {
            Transform end = Node("The Switch Wall", Vector3.zero);
            Material[] near = Tones(6, t => t.Background * 0.8f, t => Color.Lerp(t.Rock, t.Fog, 0.15f)), metal = Tones(5, t => Bronze * 0.24f, t => Bronze * 1.05f);
            Material light = Ramp(t => t.Background * 0.7f, t => Color.Lerp(t.Fog, t.Accent, 0.18f), t => Color.Lerp(t.Fog, t.Accent, 0.5f));
            Modelling.Shade(end, Modelling.Sheet("glow", 30, 24, (i, j) => new Vector3((i - 15f) * 3.4f, (j - 12f) * 3.2f, 22f), Vector3.back), light, (v, n) => Mathf.Exp(-(v.x * v.x + (v.y - 6f) * (v.y - 6f)) / 900f) * (0.75f + 0.4f * Modelling.Noise(v * 0.12f, 71f)));
            Shape(end, "switch wall", near, s =>
            {
                for (int e = -1; e <= 1; e += 2)
                {
                    for (int k = 0; k < 3; k++) Slab(s, new Vector3(e * (45f + 17f * k), 0f, 14f - 3f * k), new Vector3(15f, 120f, 12f), 1.6f);
                    for (int i = 0; i < 14; i++) for (int k = 0; k < 2; k++) Slab(s, new Vector3(e * (41f + 9f * k), -34f + 5.4f * i, 6f), new Vector3(7.4f, 4f, 3f), 0.5f);
                }
                for (int k = 0; k < 9; k++) Slab(s, new Vector3((k - 4f) * 8.6f, 4f, 15f), new Vector3(1.8f, 84f, 5f), 0.5f);
                for (int k = 0; k < 9; k++) if (k != 4) Slab(s, new Vector3(0f, -30f + 9.5f * k, 16f), new Vector3(78f, 2.6f, 4f), 0.6f);
                Slab(s, new Vector3(0f, -41f, 6f), new Vector3(200f, 24f, 24f), 3f); Slab(s, new Vector3(0f, 52f, 8f), new Vector3(200f, 24f, 18f), 3f);
            });
            Shape(end, "feeds", metal, s =>
            {
                // The mains come together here and go up.
                for (int e = -1; e <= 1; e += 2)
                    for (int k = 0; k < 4; k++) { float x = e * (10f + 7f * k); Slab(s, new Vector3(x, 4f, 6f), new Vector3(4.4f, 92f, 4f), 0.7f); for (int i = 0; i < 7; i++) Slab(s, new Vector3(x, -30f + 12f * i + 2f * k, 5.6f), new Vector3(6f, 1.6f, 5.6f), 0.4f); }
                for (int k = 0; k < 3; k++) s.Hoop(new Vector3(0f, 6f, 3f - k), Vector3.right, Vector3.up, 17f + 2.4f * k, 1.2f, 44, 8);
            });
            return end;
        }

        // ---------------------------------------------------------------- the Crown

        /// <summary>The way out is by the throat of a horn: corrugated bronze, opening as you go.</summary>
        void Horn()
        {
            Material core = Finish.On(Solid(t => t.Rock * 0.3f, 0.06f, Surface.Sand, 9f), Finish.Kind.Concrete, 0.12f), clad = Solid(t => new Color(0.3f, 0.36f, 0.35f), 0.09f, Surface.Plate, 9f), pale = Solid(t => new Color(0.4f, 0.46f, 0.45f), 0.1f, Surface.Plate, 9f), bronze = Solid(t => Bronze * 0.8f, 0.11f, Surface.Plate, 5f), dark = Solid(t => Bronze * 0.3f, 0.06f, Surface.Plate, 5f), lamp = Shine(t => Cool * 1.3f);
            Transform g = Node("Horn Throat", Vector3.zero);
            float Hole(float a, float u) => Square(a, 16f + 13f * u * u, 15.4f + 9f * u * u, 5f);
            Mass(g, new[] { core, bronze }, Hole, -14f, 16f, 98f, 72f, 62f, 0f, (a, r, face) => face == 0 ? 1 : 0, 60);
            Dressed(g, "Horn Works", of =>
            {
                Cladding(of(clad), of(pale), a => 24f, 94f, 64f, 58f, -14.4f, 12f, 8.4f, 6550);
                // The flange it is bolted up by, and ribs down the throat, standing in from it no farther than the mouth does.
                void Frame(Sculpt s, float w, float h, float z, float thick, float deep) { for (int e = -1; e <= 1; e += 2) { Slab(s, new Vector3(e * (w + thick * 0.5f), 0f, z), new Vector3(thick, 2f * h + 2f * thick, deep), 0.3f); Slab(s, new Vector3(0f, e * (h + thick * 0.5f), z), new Vector3(2f * w, thick, deep), 0.3f); } }
                Frame(of(bronze), 16f, 15.4f, -16f, 5f, 4f); Frame(of(dark), 18.4f, 17.6f, -18.4f, 1.4f, 1.6f);
                for (int e = -1; e <= 1; e += 2)
                    for (int k = 0; k < 9; k++) { of(dark).Rod(new Vector3(e * 19.4f, -16f + 4f * k, -18f), new Vector3(e * 19.4f, -16f + 4f * k, -19.4f), 0.8f, 6); of(dark).Rod(new Vector3(-16f + 4f * k, e * 18.8f, -18f), new Vector3(-16f + 4f * k, e * 18.8f, -19.4f), 0.8f, 6); }
                for (int k = 0; k < 8; k++) { float u = (k + 0.5f) / 8f; Frame(of(k % 2 == 0 ? dark : bronze), 15.8f + 13f * u * u, 15.2f + 9f * u * u, -14f + 30f * u, 0.8f, 1f); }
                for (int e = -1; e <= 1; e += 2) { for (int k = 0; k < 3; k++) of(lamp).Box(new Vector3(e * 20.6f, -9f + 9f * k, -18.5f), new Vector3(0.7f, 3f, 0.3f)); for (int k = 0; k < 3; k++) Slab(of(bronze), new Vector3(e * 29f, 20f + 4f * k, -19f), new Vector3(3f, 2f, 9f), 0.3f); }
            });
            Portal(g);
        }

        void Crown()
        {
            Material bank = Finish.On(Solid(t => t.Rock * 0.5f, 0.09f, Surface.Sand, 21f), Finish.Kind.Asphalt, 0.06f), shade = Finish.On(Solid(t => t.Rock * 0.4f, 0.08f, Surface.Sand, 21f), Finish.Kind.Asphalt, 0.06f), kerb = Finish.On(Solid(t => t.Rock * 0.74f, 0.1f, Surface.Sand, 12f), Finish.Kind.Concrete, 0.12f);
            Material steel = Solid(t => t.Rock * 0.62f, 0.1f, Surface.Plate, 5f), white = Solid(t => new Color(0.62f, 0.66f, 0.7f), 0.12f, Surface.Plate, 5f), slate = Solid(t => t.Rock * 0.34f, 0.08f, Surface.Plate, 5f), wire = Solid(t => t.Rock * 0.5f, 0.1f), porcelain = Solid(t => new Color(0.66f, 0.68f, 0.68f), 0.13f), copper = Solid(t => new Color(0.32f, 0.42f, 0.4f), 0.1f);
            Material lamp = Shine(t => t.Accent * 1.1f);
            const float Period = Span / 4f;
            // The bowl: terraces of it, each with its kerb, rising away either side.
            const int Steps = 6;
            Vector2[] Side(int r)
            {
                var p = new List<Vector2> { new Vector2(0f, -23f), new Vector2(15f, -23f) };
                for (int k = 0; k < Steps; k++)
                {
                    float x = 16f + 11f * k + 1.4f * k * k, y = -22f + 3.2f * k + 0.9f * k * k;
                    p.Add(new Vector2(x, y - 0.8f)); p.Add(new Vector2(x + 0.4f, y + 0.9f)); p.Add(new Vector2(x + 1.8f, y + 0.9f)); p.Add(new Vector2(x + 2.2f, y + 0.2f));
                    p.Add(new Vector2(x + 7f + k, y + 0.5f + 0.35f * Mathf.Sin(r * Tunnel.TwoPi / 8f + k)));
                }
                return p.ToArray();
            }
            var cut = new Vector2[8][];
            for (int r = 0; r < 8; r++) { Vector2[] half = Side(r); var all = new Vector2[half.Length * 2 - 1]; for (int i = 0; i < half.Length; i++) { all[half.Length - 1 + i] = half[i]; all[half.Length - 1 - i] = new Vector2(-half[i].x, half[i].y); } cut[r] = all; }
            int middle = cut[0].Length / 2;
            Loft("Bowl", Period, 8, r => cut[r], new[] { bank, shade, kerb }, (r, e) => { int k = e >= middle ? e - middle : middle - 1 - e; if (k < 1) return 1; int at = (k - 1) % 5; return at >= 1 && at <= 3 ? 2 : k == 1 ? 1 : 0; }, 1f);
            // The counterpoise: wires laid over the floor from kerb to kerb and along it, on short posts.
            Transform net = Node("Ground Net", Vector3.zero);
            Dressed(net, "Ground Net", of =>
            {
                for (int i = 0; i < 9; i++) of(copper).Beam(new Vector3((i - 4f) * 3.4f, -21.8f, 0f), new Vector3((i - 4f) * 3.4f, -21.8f, Period), 0.14f);
                for (int k = 0; k < 8; k++) { float z = (k + 0.5f) * Period / 8f; of(copper).Beam(new Vector3(-15f, -21.7f, z), new Vector3(15f, -21.7f, z), 0.14f); for (int s = -1; s <= 1; s += 2) of(porcelain).Rod(new Vector3(s * 13.6f, -23f, z), new Vector3(s * 13.6f, -21.4f, z), 0.26f, 7); }
            });
            Strew(net, Period);

            // Masts round the rim of it, bone white and slender; between them hang the curtains, dipole over dipole on their wires.
            Transform[] curtains = new Transform[2];
            for (int n = 0; n < 2; n++)
            {
                int kind = n;
                curtains[n] = Model("Curtain", of =>
                {
                    const float Half = Span / 14f;
                    var foot = new Vector3(7f, -22f, -Half);
                    Slab(of(kerb), foot + Vector3.up * 1f, new Vector3(6f, 3f, 6f), 0.6f);
                    Mast(of, new[] { white, white, steel }, slate, foot + Vector3.up * 2f, 66f, 2f, 6);
                    for (int g = 0; g < 2; g++) for (int k = 1; k <= 3; k++) of(wire).Beam(foot + Vector3.up * 21f * k, foot + new Vector3(24f, 6f, (g * 2 - 1) * 9f), 0.13f);
                    for (int k = 0; k < 2; k++) of(steel).Beam(foot + new Vector3(0f, 58f - 34f * k, 0f), foot + new Vector3(-3.6f, 58f - 34f * k, 0f), 0.5f);
                    // One curtain, from this mast to where the next stands.
                    float x = 3.4f, y1 = 34f, y0 = 3f;
                    Slung(of(wire), new Vector3(x, y1 + 2f, -Half), new Vector3(x, y1 + 2f, Half), 1.4f, 0.15f, 8);
                    for (int c = 0; c < 6; c++)
                    {
                        float z = -Half + (c + 0.5f) * Half / 3f;
                        of(wire).Beam(new Vector3(x, y1 + 0.8f, z), new Vector3(x, y0, z), 0.1f);
                        for (int d = 0; d < 5; d++) { float y = y1 - 2.5f - 6.4f * d; of(white).Tube(new[] { new Vector3(x, y, z - 2.1f), new Vector3(x, y, z - 0.35f) }, new[] { 0.2f, 0.2f }, 6); of(white).Tube(new[] { new Vector3(x, y, z + 0.35f), new Vector3(x, y, z + 2.1f) }, new[] { 0.2f, 0.2f }, 6); of(porcelain).Lathe(new[] { new Vector2(0f, -0.6f), new Vector2(0.5f, -0.2f), new Vector2(0.5f, 0.2f), new Vector2(0f, 0.6f) }, 7, new Vector3(x, y, z), Quaternion.identity); }
                    }
                    if (kind == 1) { Slab(of(slate), new Vector3(5f, -19.6f, 0f), new Vector3(5f, 5f, 8f), 0.5f); of(lamp).Box(new Vector3(2.4f, -18.6f, 0f), new Vector3(0.2f, 0.5f, 5f)); for (int k = 0; k < 3; k++) of(porcelain).Rod(new Vector3(5f, -17f, (k - 1f) * 2.4f), new Vector3(5f, -14.6f, (k - 1f) * 2.4f), 0.4f, 8); }
                    of(lamp).Box(foot + new Vector3(-1.2f, 62f, -1.2f), Vector3.one * 0.7f);
                });
            }
            for (int i = 0; i < 14; i++) Beside(Pick(curtains, i), i % 2 == 0 ? 1f : -1f, 0f, 20.5f, (i / 2 + 0.5f) * Span / 7f);
            // The ranks behind, on the terraces, no more than masts by now.
            Transform[] behind =
            {
                Model("Rim Mast", of => { Mast(of, new[] { steel, white }, slate, new Vector3(9f, -9f, 0f), 58f, 2.2f, 4); for (int e = -1; e <= 1; e++) of(wire).Beam(new Vector3(9f, 40f, 0f), new Vector3(24f, -4f, e * 16f), 0.16f); Ear(of(steel), of(slate), new Vector3(5.8f, 26f, 0f), 2.6f, 16f); Ear(of(steel), of(slate), new Vector3(5.8f, 14f, 0f), 2.6f, 12f); })
            };
            for (int i = 0; i < 16; i++) Beside(Pick(behind, i), i % 2 == 0 ? 1f : -1f, 6f * (i / 2 % 2), 43f + 18f * (i / 2 % 2), (i / 2 + 0.3f + 0.3f * (i % 2)) * Span / 8f);
            // Far overhead the web that ties them all together.
            Transform[] web = { Model("Web", of => { for (int k = 0; k < 3; k++) Slung(of(wire), new Vector3(-24f, 37f, (k - 1f) * 9f), new Vector3(24f, 37f, (1f - k) * 9f), 5f, 0.16f, 12); of(porcelain).Lathe(new[] { new Vector2(0f, -1.6f), new Vector2(0.9f, -0.9f), new Vector2(0.9f, 0.9f), new Vector2(0f, 1.6f) }, 10, new Vector3(0f, 32f, 0f), Quaternion.identity); }) };
            for (int i = 0; i < 7; i++) Astride(Pick(web, i), (i + 0.5f) * Span / 7f);
            Specks(60, Shine(t => Color.Lerp(t.Fog, Color.white, 0.4f)), new Vector3(0.05f, 0.05f, 0.05f), Vector3.zero, 26f, 1f, 6560);
        }

        /// <summary>The landmark of the Crown: the great aerial, a cage of wire hung between three pylons over the bottom of the bowl.</summary>
        Transform Aerial()
        {
            Transform end = Node("The Great Aerial", Vector3.zero);
            Material[] pylon = Tones(6, t => Color.Lerp(t.Background, t.Fog, 0.35f), t => Color.Lerp(t.Rock, Color.white, 0.25f)), rim = Tones(4, t => Color.Lerp(t.Background, t.Fog, 0.75f), t => Color.Lerp(t.Fog, t.Rock, 0.5f));
            Material strand = Distant(t => Color.Lerp(t.Fog, t.Rock, 0.42f)), lamp = Distant(t => t.Accent * 1.05f);
            Shape(end, "bowl rim", rim, s =>
            {
                // The far side of the bowl, terrace over terrace, and its masts along the top.
                for (int k = 0; k < 5; k++) for (int i = -7; i <= 7; i++) { float x = i * 19f, y = -44f + 9f * k + 0.0011f * x * x; Slab(s, new Vector3(x, y, 16f + 4f * k), new Vector3(19.4f, 9f, 5f), 0.9f, Quaternion.Euler(0f, 0f, 0.0022f * x * Mathf.Rad2Deg)); }
                for (int i = 0; i < 34; i++) { float x = (i - 16.5f) * 7.4f, y = -4f + 0.0011f * x * x; s.Beam(new Vector3(x, y, 36f), new Vector3(x * 0.97f, y + 21f + 6f * Hash(i, 6570), 36f), 0.6f); }
            });
            Shape(end, "pylons", pylon, s =>
            {
                for (int k = 0; k < 3; k++)
                {
                    float x = (k - 1f) * 66f, z = k == 1 ? 26f : 2f, h = k == 1 ? 58f : 66f;
                    for (int e = -1; e <= 1; e += 2) Lattice(s, new Vector3(x + e * 9f, -40f, z), new Vector3(x + e * 2f, h, z), 3.4f, 0.8f, 11);
                    for (int i = 0; i < 4; i++) { float u = 0.2f + 0.2f * i, w = Mathf.Lerp(18f, 4f, u); Slab(s, new Vector3(x, Mathf.Lerp(-40f, h, u), z), new Vector3(w + 3f, 2f, 4f), 0.5f); }
                    Slab(s, new Vector3(x, h + 2f, z), new Vector3(9f, 5f, 6f), 1.2f); Slab(s, new Vector3(x, -42f, z), new Vector3(30f, 9f, 12f), 2f);
                }
            });
            cage = Joint(end, new Vector3(0f, 22f, 8f));
            // The cage: hoops one over another, narrow at top and bottom, strung with wires; high enough to leave the middle quiet.
            Shape(cage, "cage", pylon, s =>
            {
                for (int k = 0; k < 7; k++) { float u = k / 6f, r = 5f + 23f * Mathf.Sin(Mathf.PI * (0.12f + 0.76f * u)); s.Hoop(new Vector3(0f, -13f + 8.4f * k, 0f), Vector3.right, Vector3.forward * 0.6f, r, k % 6 == 0 ? 1.4f : 0.75f, 36, 6); }
                s.Tube(new[] { new Vector3(0f, -20f, 0f), new Vector3(0f, -13f, 0f), new Vector3(0f, 38f, 0f), new Vector3(0f, 44f, 0f) }, new[] { 0f, 1.9f, 1.9f, 0.8f }, 10);
            });
            Dressed(cage, "Cage Wires", of =>
            {
                for (int i = 0; i < 22; i++)
                {
                    float a = i * Tunnel.TwoPi / 22f;
                    Vector3 On(int k) { float u = k / 6f, r = 5f + 23f * Mathf.Sin(Mathf.PI * (0.12f + 0.76f * u)); return new Vector3(Mathf.Cos(a) * r, -13f + 8.4f * k, Mathf.Sin(a) * r * 0.6f); }
                    for (int k = 0; k < 6; k++) of(strand).Beam(On(k), On(k + 1), 0.3f);
                }
            });
            Dressed(end, "Halyards", of =>
            {
                for (int e = -1; e <= 1; e += 2) for (int k = 0; k < 3; k++) of(strand).Beam(new Vector3(e * 66f, 66f - 14f * k, 2f), new Vector3(e * (8f + 10f * k), 60f - 18f * k, 8f), 0.4f);
                of(lamp).Box(new Vector3(-66f, 72f, 0f), Vector3.one * 1.4f).Box(new Vector3(66f, 72f, 0f), Vector3.one * 1.4f);
            });
            // The day comes up cold behind it all.
            Lit(end, new Vector3(0f, -4f, 40f), 230f, 90f, new Color(0.55f, 0.7f, 0.88f), 0.2f);
            return end;
        }
    }
}
