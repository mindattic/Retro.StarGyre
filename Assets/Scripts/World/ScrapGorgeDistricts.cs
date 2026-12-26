using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Stage 66's three districts (RSG-T253). The Sorted Walls are the gorge itself. Through the gutted hull that closes it lies
    /// the Press, the hall where what was sorted is crushed: great forging presses down both sides, each closing on a length of
    /// ship as you come. Its far doors stand open on the Breakers' Shore, where ships were run up a tidal flat and cut apart.
    /// </summary>
    public sealed partial class ScrapGorge
    {
        District[] run;

        District[] Stretch() => Settle(
            new District
            {
                Name = "The Sorted Walls", From = 0f,
                Build = Sorted, Mark = () => { Carcass(); return end; }
            },
            new District
            {
                Name = "The Press", From = 0.3f,
                Look = t =>
                {
                    t.Rock = new Color(0.4f, 0.44f, 0.47f); t.Accent = new Color(1f, 0.34f, 0.16f);
                    t.Fog = new Color(0.1f, 0.125f, 0.14f); t.Background = new Color(0.03f, 0.038f, 0.046f);
                    t.FogStart = 30f; t.FogEnd = 165f;
                },
                Air = new Surrounds.Place { Banks = 20, Thick = 0.22f, Size = 26f, Tint = 0.15f, From = 200f, To = 340f },
                Gate = Gutted, Build = Press, Mark = Jaw, Closed = true
            },
            new District
            {
                Name = "The Breakers' Shore", From = 0.62f,
                Look = t =>
                {
                    t.Rock = new Color(0.44f, 0.42f, 0.35f); t.Accent = new Color(0.98f, 0.87f, 0.6f);
                    t.Fog = new Color(0.3f, 0.35f, 0.32f); t.Background = new Color(0.15f, 0.2f, 0.2f);
                    t.FogStart = 34f; t.FogEnd = 172f;
                },
                Air = new Surrounds.Place { Banks = 26, Thick = 0.26f, Size = 40f, Tint = 0.1f, Pale = 0.25f, From = 190f, To = 350f },
                Gate = HallDoors, Build = Shore, Mark = Bow
            });

        /// <summary>A forging press: its ram goes down once, as you come up to it, and what lay in it is flat.</summary>
        sealed class Ram { public Item It; public Transform Platen, Load; public MeshRenderer Glow; public MeshRenderer[] Dust; public float Side, Gone = -1f; }
        /// <summary>Somebody's torch still at work on a cut end.</summary>
        sealed class Cutting { public Item It; public Vector3 At; public float Side, Seed; public MeshRenderer Glow; public Transform[] Bits; }

        readonly List<Ram> rams = new List<Ram>();
        readonly List<Cutting> cuttings = new List<Cutting>();
        readonly List<Soft> beams = new List<Soft>(), mist = new List<Soft>();
        Material frame, polished, sheet, floor, crushed, gutted, burnt, day, red, mud, wet, water, lead, topside, bare, rib;
        Transform jaw, prey;
        MeshRenderer jawLight, jawDust, sun, streak;

        const float Bench = -8f, Raised = 11f, Shut = Bench + 2.2f;

        // ---------------------------------------------------------------- shared by the two

        MeshRenderer Gleam(Transform on, string name, Vector3 at, float wide, float high, float roll = 0f)
            => Part(on, name, Look.HaloCard, ray, at, new Vector3(0f, 0f, roll), new Vector3(wide, high, 1f)).GetComponent<MeshRenderer>();

        /// <summary>A solid model for the horizon, its faces sorted into tones by how they stand to the light.</summary>
        static void Shaded(Transform on, string name, Mesh m, Material[] tone, Vector3 light, float add = 0f)
        {
            Vector3[] v = m.vertices;
            int[] t = m.triangles;
            var kit = new MeshKit[tone.Length];
            light.Normalize();
            for (int i = 0; i < t.Length; i += 3)
            {
                Vector3 a = v[t[i]], b = v[t[i + 1]], c = v[t[i + 2]], n = Vector3.Cross(b - a, c - a).normalized;
                if (n.z > 0.25f) continue;       // it looks away
                int at = Mathf.Clamp((int)((0.38f + 0.62f * Vector3.Dot(n, light) + add) * tone.Length), 0, tone.Length - 1);
                (kit[at] ??= new MeshKit()).Tri(a, b, c, n);
            }
            for (int i = 0; i < kit.Length; i++) if (kit[i] != null) MeshKit.Child(on, name, kit[i].Build(name), tone[i], Vector3.zero, Vector3.zero);
        }

        /// <summary>A casting: a block with all its edges cut back.</summary>
        static void Cut(Shears c, Material m, float x, float y, float z, float w, float h, float d, float cut)
        {
            Sculpt s = c.Of(m);
            Vector3 half = new Vector3(w, h, d) * 0.5f, in_ = half - Vector3.one * cut;
            Vector3 P(float a, float b, float e) => c.At(x + a, y + b, z + e);
            for (int e = -1; e <= 1; e += 2)
            {
                s.Face(P(e * half.x, -in_.y, -in_.z), P(e * half.x, in_.y, -in_.z), P(e * half.x, in_.y, in_.z), P(e * half.x, -in_.y, in_.z), new Vector3(c.S * e, 0f, 0f));
                s.Face(P(-in_.x, e * half.y, -in_.z), P(in_.x, e * half.y, -in_.z), P(in_.x, e * half.y, in_.z), P(-in_.x, e * half.y, in_.z), new Vector3(0f, e, 0f));
                s.Face(P(-in_.x, -in_.y, e * half.z), P(in_.x, -in_.y, e * half.z), P(in_.x, in_.y, e * half.z), P(-in_.x, in_.y, e * half.z), new Vector3(0f, 0f, e));
                for (int f = -1; f <= 1; f += 2)
                {
                    s.Face(P(e * half.x, f * in_.y, -in_.z), P(e * half.x, f * in_.y, in_.z), P(e * in_.x, f * half.y, in_.z), P(e * in_.x, f * half.y, -in_.z), new Vector3(c.S * e, f, 0f));
                    s.Face(P(e * half.x, -in_.y, f * in_.z), P(e * half.x, in_.y, f * in_.z), P(e * in_.x, in_.y, f * half.z), P(e * in_.x, -in_.y, f * half.z), new Vector3(c.S * e, 0f, f));
                    s.Face(P(-in_.x, e * half.y, f * in_.z), P(in_.x, e * half.y, f * in_.z), P(in_.x, e * in_.y, f * half.z), P(-in_.x, e * in_.y, f * half.z), new Vector3(0f, e, f));
                }
            }
        }

        void Elsewhere(float dt)
        {
            Theme hall = run[1].Seen, shore = run[2].Seen;
            Color dust = Color.Lerp(hall.Fog, hall.Rock, 0.4f);
            foreach (Ram r in rams)
            {
                float z = r.It.Pos.z, seen = Seen(z);
                if (z > 118f) r.Gone = -1f;
                else if (r.Gone < 0f && z < 84f) r.Gone = 0f;
                if (r.Gone >= 0f) r.Gone += dt;
                float t = r.Gone;
                // Down fast to touch it, then slowly through it in three heaves, a wait, and up.
                float touch = Ease(0f, 0.7f, t), heave = (Ease(0.8f, 1.1f, t) + Ease(1.25f, 1.6f, t) + Ease(1.75f, 2.2f, t)) / 3f, up = Ease(4.2f, 6.4f, t);
                float at = Mathf.Lerp(Mathf.Lerp(Raised, Bench + 9.4f, touch), Shut, heave), low = Mathf.Min(1f, (at - Bench) / 9.4f);
                r.Platen.localPosition = new Vector3(0f, Mathf.Lerp(at, Raised, up), 0f);
                r.Load.localScale = new Vector3(1f, low, 1f);
                Look.Fade(r.Glow, hall.Accent * ((0.16f + 0.3f * Ease(0f, 0.8f, t) * (1f - up)) * seen), Color.black, 0.999f);
                for (int k = 0; k < r.Dust.Length; k++)
                {
                    float d = t - 0.85f - 0.45f * k, age = Mathf.Clamp01(d / 1.8f);
                    r.Dust[k].transform.localPosition = new Vector3(r.Side * (18f - 0.6f * k), Bench + 1f + 2.6f * age, -7.6f + 5f * k - 3f * age);
                    r.Dust[k].transform.localScale = new Vector3(8f + 7f * age, 5f + 6f * age, 1f);
                    Tint(r.Dust[k], dust, d <= 0f ? 0f : 0.55f * Ease(0f, 0.12f, age) * Ease(1f, 0.3f, age) * seen);
                }
            }
            foreach (Soft s in beams) Look.Fade(s.R, Color.Lerp(hall.Rock, Color.white, 0.35f) * (s.Strength * Seen(s.It.Pos.z)), Color.black, 0.999f);
            Color low3 = Color.Lerp(shore.Fog, shore.Accent, 0.22f);
            foreach (Soft s in mist) Tint(s.R, s.It.Home == run[2] ? low3 : dust, s.Strength * Seen(s.It.Pos.z));
            foreach (Cutting c in cuttings)
            {
                float seen = Seen(c.It.Pos.z), on = Ease(-0.4f, -0.1f, Mathf.Sin(Clock * 0.6f + c.Seed)), flick = 0.75f + 0.25f * Mathf.Sin(Clock * 43f + c.Seed) * Mathf.Sin(Clock * 29f);
                Look.Fade(c.Glow, new Color(1f, 0.72f, 0.4f) * (1.1f * on * flick * seen), Color.black, 0.999f);
                for (int k = 0; k < c.Bits.Length; k++)
                {
                    float age = Mathf.Repeat(Clock * 0.7f + k * 0.618f, 1f);
                    c.Bits[k].localPosition = c.At + new Vector3(c.Side * 1.6f * Hash(k, 640) * age, -15f * age * age, -1.4f * Hash(k, 641) * age);
                    c.Bits[k].localScale = new Vector3(0.12f, 0.3f + 1.1f * age, 0.12f) * (on * (1f - 0.7f * age));
                }
            }

            // The great jaw, always closing on the same ship and always lifting off it again.
            const float round = 13f;
            float n = Mathf.Repeat(Clock, round), bite = Ease(1f, 4.4f, n) * Ease(11f, 8f, n);
            jaw.localPosition = new Vector3(0f, -17f * bite, 0f);
            prey.localScale = new Vector3(1f + 0.05f * bite, 1f - 0.5f * Ease(2f, 4.4f, n) * Ease(12.8f, 10.6f, n), 1f);
            float clear = Sight(run[1]);
            Look.Fade(jawLight, Color.Lerp(hall.Rock, Color.white, 0.4f) * (0.5f * clear), Color.black, 0.999f);
            Tint(jawDust, Color.Lerp(dust, hall.Accent, 0.12f), 0.6f * Ease(3.6f, 4.6f, n) * Ease(8.5f, 5.5f, n) * clear);
            float day3 = Sight(run[2]);
            Look.Fade(sun, shore.Accent * (0.42f * day3), Color.black, 0.999f);
            Look.Fade(streak, shore.Accent * ((0.24f + 0.03f * Mathf.Sin(Clock * 1.3f)) * day3), Color.black, 0.999f);
        }

        // ---------------------------------------------------------------- the way into the Press: a hull with nothing left in it

        async void Gutted()
        {
            Transform g = Node("Gutted Hull", Vector3.zero);
            await Slices.Breath;
            Mesh[] made = Bore((a, u) => 16.4f, a => 88f, -13f, 13f, 48, 2.6f, 3, (a, r, face) => face == 0 ? 2 : r < 26f ? 1 : 0);
            var mats = new[] { burnt, gutted, hollow };
            await Slices.Breath;
            for (int i = 0; i < 3; i++) if (made[i] != null) MeshKit.Child(g, "Hull", made[i], mats[i], Vector3.zero, Vector3.zero);
            Sculpt ribs = new Sculpt(), plates = new Sculpt();
            // Her frames, and the stringers that still hold them apart.
            await Slices.Breath;
            for (int k = 0; k < 7; k++)
                ribs.Lathe(new[] { new Vector2(17.2f, -0.55f), new Vector2(14.6f, -0.45f), new Vector2(14.6f, 0.45f), new Vector2(17.2f, 0.55f) }, 36, new Vector3(0f, 0f, -13.6f + 4.53f * k), Quaternion.Euler(90f, 0f, 0f));
            for (int k = 0; k < 14; k++)
            {
                await Slices.Breath;
                float a = (k + 0.5f) * Tunnel.TwoPi / 14f;
                ribs.Beam(Around(a, 15.7f, -13.8f), Around(a, 15.7f, 13.8f), 0.6f);
            }
            // Her skin, peeled back off both ends of her like a tin.
            await Slices.Breath;
            for (int e = -1; e <= 1; e += 2)
                for (int k = 0; k < 18; k++)
                {
                    float a = k * Tunnel.TwoPi / 18f, b = a + Tunnel.TwoPi / 18f * (0.72f + 0.2f * Hash(k, e + 600)), far = 5f + 7f * Hash(k, e + 602);
                    Vector3 P(float ang, float u) => Around(ang, 17.4f + far * u * u + 1f * u, e * (13.4f + 5.4f * Mathf.Sin(u * 2.3f)));
                    for (int j = 0; j < 4; j++) plates.Sheet(P(a, j / 4f), P(b, j / 4f), P(b, (j + 1) / 4f), P(a, (j + 1) / 4f));
                }
            await Slices.Breath;
            MeshKit.Child(g, "Frames", ribs.Done("hull frames"), frame, Vector3.zero, Vector3.zero);
            await Slices.Breath;
            MeshKit.Child(g, "Peeled Skin", plates.Done("peeled skin"), gutted, Vector3.zero, Vector3.zero);
            // What she was jammed into the wall with.
            for (int s = -1; s <= 1; s += 2)
            {
                await Slices.Breath;
                var c = new Shears(s);
                for (int k = 0; k < 11; k++)
                {
                    float y = -34f + 7f * k, x = Mathf.Sqrt(Mathf.Max(0f, 28f * 28f - y * y)) + 2f * Hash(k, s + 604);
                    foreach (float z in new[] { -14f, 14f }) Crush(c, k % 3 == 0 ? crushed : k % 3 == 1 ? burnt : gutted, Mathf.Max(x, 3f), y, z, new Vector3(13f, 8f, 8f), k * 7 + s, 0.24f, true);
                }
                c.On(g);
            }
            await Slices.Breath;
            Weld(g);
            await Slices.Breath;
            Portal(g);
        }

        // ---------------------------------------------------------------- the Press

        async void Press()
        {
            frame = Solid(t => t.Rock * 0.34f, 0.05f, Surface.Plate, 7f);
            polished = Solid(t => Color.Lerp(t.Rock, Color.white, 0.25f) * 0.62f, 0.09f);
            sheet = Solid(t => Color.Lerp(t.Rock * 0.26f, t.Background, 0.25f), 0.05f, Surface.Plate, 10f);
            floor = Solid(t => t.Rock * 0.24f, 0.05f, Surface.Stone, 12f);
            crushed = Solid(t => Color.Lerp(t.Rock, new Color(0.5f, 0.2f, 0.12f), 0.55f) * 0.5f, 0.07f, Surface.Plate, 6f);
            gutted = Solid(t => Color.Lerp(t.Rock, new Color(0.46f, 0.3f, 0.2f), 0.5f) * 0.42f, 0.06f, Surface.Plate, 8f);
            burnt = Solid(t => Color.Lerp(t.Rock * 0.2f, t.Background, 0.3f), 0.04f, Surface.Plate, 9f);
            Material stripes = Solid(t => Color.Lerp(new Color(0.9f, 0.66f, 0.2f), t.Rock, 0.4f) * 0.5f, 0.08f, Surface.Hazard, 2.4f);
            iron = Solid(t => t.Rock * 0.22f, 0.05f, Surface.Plate, 4f);
            hollow = Solid(t => t.Background * 0.5f, 0.02f);
            day = Shine(t => Color.Lerp(t.Rock, Color.white, 0.4f) * 0.85f);
            red = Shine(t => t.Accent * 1.5f);
            const int rows = 20;
            for (int s = -1; s <= 1; s += 2)
            {
                await Slices.Breath;
                float side = s;
                // Concrete to the crane rail, sheeting above it, a row of high windows, and the roof coming in over all.
                Loft("Hall Wall", Period, rows, r =>
                {
                    float pier = r % 4 == 0 ? 2f : 0f;
                    return new[]
                    {
                        new Vector2(side * (43f - pier), Bed - 1f), new Vector2(side * (43f - pier), -3f), new Vector2(side * (41f - pier), -2f), new Vector2(side * (41f - pier), 1f),
                        new Vector2(side * (44f - pier), 2f), new Vector2(side * (44f - pier), 19f), new Vector2(side * (44f - pier), 28f), new Vector2(side * 42f, 34f), new Vector2(side * 16f, 43f), new Vector2(side * 9f, 45f), new Vector2(0f, 46f)
                    };
                }, new[] { floor, frame, sheet, day }, (r, e) => e < 1 ? 0 : e < 4 ? 1 : e == 5 ? r % 4 == 0 || r % 4 == 3 ? 2 : 3 : e == 8 ? r % 2 == 0 ? 3 : 2 : 2, side);
            }
            // The floor: a conveyor let into the middle of it, on which the bales go out.
            await Slices.Breath;
            Loft("Hall Floor", 22f, 4, r => new[]
            {
                new Vector2(-44f, Bed), new Vector2(-11f, Bed), new Vector2(-9.6f, Bed + 0.8f), new Vector2(-8.4f, Bed + 0.8f), new Vector2(-8f, Bed - 0.7f),
                new Vector2(8f, Bed - 0.7f), new Vector2(8.4f, Bed + 0.8f), new Vector2(9.6f, Bed + 0.8f), new Vector2(11f, Bed), new Vector2(44f, Bed)
            }, new[] { floor, stripes, frame, burnt }, (r, e) => e == 1 || e == 7 ? 1 : e == 4 ? r % 2 == 0 ? 2 : 3 : e == 0 || e == 8 ? 0 : 2, 1f);
            var truss = Node("Roof Truss", Vector3.zero);
            var bars = new Sculpt();
            Vector3 Low(int k) => new Vector3(-42f + 7f * k, 32f + 4f * Mathf.Sin(k * Mathf.PI / 12f), 0f);
            Vector3 Top(int k) => new Vector3(-42f + 7f * k, Mathf.Lerp(33.6f, 44f, 1f - Mathf.Abs(k - 6) / 6f), 0f);
            await Slices.Breath;
            for (int k = 0; k < 12; k++) bars.Beam(Low(k), Low(k + 1), 0.8f).Beam(Top(k), Top(k + 1), 0.8f).Beam(k % 2 == 0 ? Low(k) : Top(k), k % 2 == 0 ? Top(k + 1) : Low(k + 1), 0.45f).Beam(Low(k + 1), Top(k + 1), 0.4f);
            await Slices.Breath;
            MeshKit.Child(truss, "Truss", bars.Done("roof truss"), frame, new Vector3(0f, 0f, 11f), Vector3.zero);
            await Slices.Breath;
            Strew(truss, 22f);
            await Slices.Breath;
            for (int i = 0; i < 8; i++) Stroke(i, stripes);
            await Slices.Breath;
            for (int i = 0; i < 8; i++) Stacked(i);
            await Slices.Breath;
            for (int i = 0; i < 12; i++) Bale(i);
            await Slices.Breath;
            for (int i = 0; i < 4; i++) Main(i);
            for (int i = 0; i < 10; i++)
            {
                await Slices.Breath;
                // Daylight let down through the roof, across the haze.
                float side = i % 2 * 2f - 1f;
                Transform t = Part(transform, "Daylight", Look.HaloCard, ray, Vector3.zero, new Vector3(0f, 0f, side * -16f), new Vector3(15f, 86f, 1f));
                beams.Add(new Soft { It = Stream(t, new Vector3(side * (13f + 8f * Hash(i, 610)), 13f, Back + (i + 0.5f) * Span / 10f)), R = t.GetComponent<MeshRenderer>(), Strength = 0.22f });
            }
            for (int i = 0; i < 16; i++)
            {
                await Slices.Breath;
                float size = 9f + 5f * Hash(i, 612);
                Transform t = Part(transform, "Dust", Look.CloudCard(i), cloud, Vector3.zero, new Vector3(0f, 0f, 30f * (Hash(i, 613) - 0.5f)), new Vector3(size, size * 0.4f, 1f));
                mist.Add(new Soft { It = Stream(t, new Vector3((i % 2 * 2f - 1f) * (12f + 16f * Hash(i, 614)), -17f + 5f * Hash(i, 615), Back + (i + 0.5f) * Span / 16f)), R = t.GetComponent<MeshRenderer>(), Strength = 0.3f });
            }
        }

        /// <summary>One press: a bed and a crown held together by four tie rods, and the ram between them.</summary>
        void Stroke(int i, Material stripes)
        {
            float side = i % 2 * 2f - 1f;
            Transform t = Node("Forging Press", Vector3.zero);
            var c = new Shears(side);
            Cut(c, frame, 26f, -15f, 0f, 19f, 14f, 16f, 1.4f);
            Cut(c, burnt, 26f, Bench - 0.4f, 0f, 14f, 1.2f, 12f, 0.4f);
            Cut(c, frame, 26f, 21f, 0f, 19f, 10f, 16f, 2f);
            Cut(c, sheet, 26f, 27.4f, 0f, 12f, 3.6f, 11f, 1f);
            for (int e = -1; e <= 1; e += 2)
                for (int f = -1; f <= 1; f += 2)
                {
                    float x = 26f + 7f * e, z = 5.8f * f;
                    c.Of(polished).Tube(new[] { c.At(x, -9f, z), c.At(x, 17f, z) }, new[] { 1.15f, 1.15f }, 12);
                    foreach (float y in new[] { -7.6f, 15.4f, 26.6f }) c.Of(frame).Tube(new[] { c.At(x, y - 0.9f, z), c.At(x, y + 0.9f, z) }, new[] { 1.95f, 1.95f }, 6);
                }
            // The cylinders on top of it, and their pipes going back to the wall.
            for (int f = -1; f <= 1; f++)
            {
                c.Of(sheet).Tube(new[] { c.At(26f, 28f, f * 3.6f), c.At(26f, 33f, f * 3.6f), c.At(26f, 34f, f * 3.6f) }, new[] { 1.6f, 1.6f, 0.9f }, 10);
                c.Of(polished).Tube(new[] { c.At(33f, 24f, f * 4f), c.At(38f, 25f, f * 4f), c.At(41f, 21f, f * 4f), c.At(41.4f, -14f, f * 4f) }, new[] { 0.5f, 0.5f, 0.5f, 0.5f }, 7);
            }
            c.Box(stripes, 16.3f, 17.4f, 0f, 0.3f, 1.1f, 11f).Box(stripes, 16.3f, -9.6f, 0f, 0.3f, 1.1f, 11f);
            foreach (float z in new[] { -5f, 5f }) c.Box(red, 16.2f, 21.4f, z, 0.5f, 1f, 1f);
            for (int k = 0; k < 5; k++) c.Bar(burnt, 16.6f, -20f, -6f + 3f * k, 16.6f, -11f, -6f + 3f * k, 0.5f);
            c.On(t);
            Weld(t);

            // What moves is modelled about its working face, level with the rail.
            Transform platen = Mover(t, "Platen", new Vector3(0f, Raised, 0f));
            var p = new Shears(side);
            Cut(p, frame, 26f, 1.9f, 0f, 16.4f, 2.6f, 14f, 0.6f);
            p.Box(stripes, 17.7f, 1.9f, 0f, 0.3f, 1.1f, 12f);
            for (int k = 0; k < 6; k++) p.Bar(burnt, 20f + 2.4f * k, 0.35f, -5f, 20f + 2.4f * k, 0.35f, 5f, 0.7f);
            p.Of(polished).Tube(new[] { p.At(26f, 3f, 0f), p.At(26f, 17f, 0f) }, new[] { 3f, 3f }, 16);
            p.On(platen);
            Weld(platen);
            Transform load = Mover(t, "Load", new Vector3(0f, Bench, 0f));
            var l = new Shears(side);
            Hulk(l, Matrix4x4.TRS(l.At(26f, 4.7f, 0f), Quaternion.Euler(0f, 6f * (Hash(i, 620) - 0.5f), 0f), Vector3.one), 6.4f, u => 4.9f - 0.8f * u * u * Hash(i, 621), 0.92f, 4, i % 3 == 0 ? gutted : crushed, burnt, i * 9 + 5, 0.12f);
            l.On(load);
            Weld(load);

            var one = new Ram { Platen = platen, Load = load, Side = side, Dust = new MeshRenderer[3] };
            one.Glow = Gleam(t, "Lamp", c.At(17.4f, 4f, -8.6f), 24f, 30f);
            for (int k = 0; k < 3; k++) one.Dust[k] = Part(t, "Dust", Look.CloudCard(k + i), cloud, Vector3.zero, new Vector3(0f, 0f, 50f * k), Vector3.one).GetComponent<MeshRenderer>();
            one.It = Aim(Stream(t, new Vector3(0f, 0f, Back + (i + 0.5f) * Span / 8f)));
            rams.Add(one);
        }

        /// <summary>Between the presses, what has been through them, stacked against the wall.</summary>
        void Stacked(int i)
        {
            float side = i % 2 * 2f - 1f;
            Transform t = Node("Pressed Bales", Vector3.zero);
            var c = new Shears(side);
            for (int k = 0; k < 7; k++)
            {
                int row = k < 3 ? 0 : k < 5 ? 1 : k - 3;
                Crush(c, k % 3 == 0 ? gutted : k % 3 == 1 ? crushed : burnt, 19f + 3.4f * row + 1.5f * Hash(i, k + 630) + (k < 3 ? 6.4f * k : k < 5 ? 6.4f * (k - 3) : 0f), Bed + 2.9f + 5.4f * row, 1.6f * (Hash(i, k + 631) - 0.5f), new Vector3(6.2f, 5.6f, 7.4f), i * 11 + k, 0.16f);
            }
            c.On(t);
            Weld(t);
            Aim(Stream(t, new Vector3(0f, 0f, Back + i * Span / 8f)));
        }

        /// <summary>One going out on the conveyor, a little faster than you are.</summary>
        void Bale(int i)
        {
            Transform t = Node("Bale", Vector3.zero);
            var c = new Shears(1f);
            var size = new Vector3(6f + 2f * Hash(i, 632), 3.4f + 1.2f * Hash(i, 633), 6.6f);
            Crush(c, i % 3 == 0 ? gutted : crushed, -size.x * 0.5f, 0f, 0f, size, i * 5 + 3, 0.2f);
            for (int e = -1; e <= 1; e += 2) c.Box(burnt, 0f, size.y * 0.46f, e * 1.7f, size.x, 0.2f, 0.5f);
            c.On(t);
            Weld(t);
            Aim(Stream(t, new Vector3(0f, Bed + 1.3f, Back + (i + 0.5f) * Span / 12f), default, 1.18f));
        }

        /// <summary>A hydraulic main carried across under the roof from one row of presses to the other.</summary>
        void Main(int i)
        {
            Transform t = Node("Hydraulic Main", Vector3.zero);
            Sculpt s = new Sculpt(), joint = new Sculpt();
            for (int e = -1; e <= 1; e += 2)
            {
                var line = new[] { new Vector3(-41f, 6f, 1.6f * e), new Vector3(-39f, 22f, 1.6f * e), new Vector3(-31f, 28.4f, 1.6f * e), new Vector3(0f, 29.4f, 1.6f * e), new Vector3(31f, 28.4f, 1.6f * e), new Vector3(39f, 22f, 1.6f * e), new Vector3(41f, 6f, 1.6f * e) };
                s.Tube(line, new[] { 0.95f, 0.95f, 0.95f, 0.95f, 0.95f, 0.95f, 0.95f }, 9);
                for (int k = -3; k <= 3; k++) joint.Tube(new[] { new Vector3(8.6f * k - 0.4f, 29.4f - 0.0011f * 74f * k * k, 1.6f * e), new Vector3(8.6f * k + 0.4f, 29.4f - 0.0011f * 74f * k * k, 1.6f * e) }, new[] { 1.4f, 1.4f }, 9);
            }
            for (int k = -2; k <= 2; k++) joint.Beam(new Vector3(12f * k, 28f, 0f), new Vector3(12f * k, 35f, 0f), 0.4f).Beam(new Vector3(12f * k, 28f, -3f), new Vector3(12f * k, 28f, 3f), 0.5f);
            MeshKit.Child(t, "Pipes", s.Done("hydraulic main"), polished, Vector3.zero, Vector3.zero);
            MeshKit.Child(t, "Flanges", joint.Done("main flanges"), frame, Vector3.zero, Vector3.zero);
            Aim(Stream(t, new Vector3(0f, 0f, Back + (i + 0.25f) * Span / 4f)));
        }

        static Material[] Far(System.Func<System.Func<Theme, Color>, Material> make, int n, System.Func<Theme, float, Color> mix)
        {
            var tone = new Material[n];
            for (int i = 0; i < n; i++) { float u = i / (n - 1f); tone[i] = make(t => mix(t, u)); }
            return tone;
        }

        /// <summary>The landmark of the Press: the one that takes whole ships, across the end of the hall with the daylight behind it.</summary>
        Transform Jaw()
        {
            Transform on = Node("The Jaw", Vector3.zero);
            Material[] steel = Far(Distant, 7, (t, u) => Color.Lerp(Color.Lerp(t.Background, t.Fog, 0.5f), Color.Lerp(t.Rock, Color.white, 0.12f), 0.05f + 0.62f * u * u));
            Material[] ship = Far(Distant, 6, (t, u) => Color.Lerp(Color.Lerp(t.Background, t.Fog, 0.3f), Color.Lerp(t.Rock, new Color(0.62f, 0.24f, 0.13f), 0.7f), 0.08f + 0.72f * u));
            Material sky = Distant(t => Color.Lerp(t.Rock, Color.white, 0.3f) * 0.8f), lamp = Distant(t => t.Accent * 1.5f), dark = Distant(t => t.Background * 0.9f);
            var light = new Vector3(-0.55f, 0.55f, -0.62f);
            // The end of the hall: its doors run back, and white sky in the gap.
            Sculpt wall = new Sculpt(), gap = new Sculpt(), lamps = new Sculpt(), body = new Sculpt();
            for (int k = 0; k < 9; k++)
                for (int e = -1; e <= 1; e += 2)
                {
                    float x = 43f + 8f * k;
                    wall.Box(new Vector3(e * x, 8f, 26f + (k % 2)), new Vector3(8.4f, 86f, 1f));
                }
            wall.Box(new Vector3(0f, 58f, 26f), new Vector3(150f, 14f, 1f));
            gap.Box(new Vector3(0f, 14f, 30f), new Vector3(92f, 84f, 0.5f));
            for (int k = -4; k <= 4; k++) wall.Box(new Vector3(9.6f * k, 46f, 27f), new Vector3(1f, 14f, 0.6f));
            wall.Box(new Vector3(0f, 39f, 27f), new Vector3(90f, 1.2f, 0.6f));
            MeshKit.Child(on, "End Wall", wall.Done("hall end"), steel[0], Vector3.zero, Vector3.zero);
            MeshKit.Child(on, "Open Sky", gap.Done("hall doors"), sky, Vector3.zero, Vector3.zero);
            // Bed, tie rods and crown.
            var c = new Shears(1f);
            Material key = steel[0];
            Cut(c, key, 0f, -21f, 0f, 78f, 14f, 14f, 3f);
            Cut(c, key, 0f, 46f, 0f, 82f, 17f, 15f, 4f);
            Cut(c, key, 0f, 58f, 0f, 46f, 9f, 11f, 3f);
            for (int e = -1; e <= 1; e += 2)
            {
                c.Of(key).Tube(new[] { new Vector3(e * 32f, -18f, 0f), new Vector3(e * 32f, 40f, 0f) }, new[] { 4.6f, 4.6f }, 20);
                foreach (float y in new[] { -12f, 36f }) c.Of(key).Tube(new[] { new Vector3(e * 32f, y - 2.4f, 0f), new Vector3(e * 32f, y + 2.4f, 0f) }, new[] { 7f, 7f }, 6);
                for (int k = 0; k < 4; k++) lamps.Box(new Vector3(e * (22f + 4f * k), 40f, -8.4f), new Vector3(1.4f, 1.4f, 0.4f));
                for (int k = 0; k < 7; k++) c.Of(key).Beam(new Vector3(e * 39f, -14f + 7.4f * k, -3f), new Vector3(e * 44f, -14f + 7.4f * k, -3f), 0.7f);
            }
            for (int k = -4; k <= 4; k++) c.Of(key).Beam(new Vector3(8.4f * k, 39f, -7.8f), new Vector3(8.4f * k, 53f, -7.8f), 1.4f);
            Shaded(on, "Frame", c.Of(key).Done("great press"), steel, light);
            MeshKit.Child(on, "Lamps", lamps.Done("press lamps"), lamp, Vector3.zero, Vector3.zero);
            // The ram: its working face stands at 22 when it is up.
            jaw = Mover(on, "Ram", Vector3.zero);
            var r = new Shears(1f);
            Cut(r, key, 0f, 26f, -1f, 56f, 8f, 13f, 2f);
            for (int k = -1; k <= 1; k++) r.Of(key).Tube(new[] { new Vector3(17f * k, 29f, 0f), new Vector3(17f * k, 56f, 1f) }, new[] { 4.4f, 4.4f }, 16);
            Shaded(jaw, "Ram", r.Of(key).Done("great ram"), steel, light, 0.06f);
            var teeth = new Sculpt();
            for (int k = 0; k < 11; k++) teeth.Beam(new Vector3(-25f + 5f * k, 21.6f, -7.5f), new Vector3(-25f + 5f * k, 21.6f, 4f), 1.6f);
            MeshKit.Child(jaw, "Teeth", teeth.Done("ram teeth"), dark, Vector3.zero, Vector3.zero);
            // The ship in it, end on across the bed, her bridge already flat.
            prey = Mover(on, "Ship", new Vector3(0f, -14f, -1f));
            const int along = 16, round = 12;
            Vector3 P(int k, int j)
            {
                float u = k * 2f / along - 1f, a = j * Tunnel.TwoPi / round, w = 10.5f * Mathf.Pow(Mathf.Max(0f, 1f - Mathf.Pow(Mathf.Abs(u), 3.4f)), 0.6f) * (1f - 0.12f * Hash(k * 13 + j % round, 650));
                return new Vector3(27f * u, 10.5f + Mathf.Sin(a) * w, Mathf.Cos(a) * w * 0.5f);
            }
            for (int k = 0; k < along; k++)
                for (int j = 0; j < round; j++)
                {
                    if (Hash(k * 17 + j, 651) < 0.1f) continue;
                    Vector3 mid = (P(k, j) + P(k + 1, j + 1)) * 0.5f;
                    body.Face(P(k, j), P(k + 1, j), P(k + 1, j + 1), P(k, j + 1), new Vector3(0f, mid.y - 10.5f, mid.z * 2f));
                }
            Shaded(prey, "Ship", body.Done("pressed ship"), ship, light);
            var inside = new Sculpt();
            inside.Lump(new Vector3(0f, 10.2f, 0.4f), new Vector3(24f, 8.6f, 3.6f), Quaternion.identity, 0f, 14, 8);
            MeshKit.Child(prey, "Inside", inside.Done("ship's dark"), dark, Vector3.zero, Vector3.zero);
            jawLight = Gleam(on, "Daylight", new Vector3(0f, 14f, 22f), 150f, 120f);
            jawDust = Part(on, "Dust", Look.CloudCard(2), cloud, new Vector3(0f, -9f, -10f), Vector3.zero, new Vector3(46f, 13f, 1f)).GetComponent<MeshRenderer>();
            return on;
        }

        // ---------------------------------------------------------------- the way out: the hall's far doors

        async void HallDoors()
        {
            Transform g = Node("Hall Doors", Vector3.zero);
            // Square-shouldered, as a doorway is.
            float Way(float a) => 14.8f / Mathf.Max(0.8f, Mathf.Max(Mathf.Abs(Mathf.Cos(a)), Mathf.Abs(Mathf.Sin(a))));
            Material concrete = Solid(t => t.Rock * 0.38f, 0.05f, Surface.Stone, 13f), stained = Solid(t => Color.Lerp(t.Rock, new Color(0.4f, 0.24f, 0.15f), 0.5f) * 0.34f, 0.05f, Surface.Stone, 9f);
            await Slices.Breath;
            Mesh[] made = Bore((a, u) => Way(a), a => 88f, -8f, 8f, 64, 0.3f, 2, (a, r, face) => face == 0 || r < 22f ? 1 : 0);
            if (made[0] != null) MeshKit.Child(g, "Gable", made[0], concrete, Vector3.zero, Vector3.zero);
            if (made[1] != null) MeshKit.Child(g, "Gable", made[1], stained, Vector3.zero, Vector3.zero);
            for (int s = -1; s <= 1; s += 2)
            {
                await Slices.Breath;
                var c = new Shears(s);
                foreach (float z in new[] { -9.6f, 9.6f })
                {
                    float way = Mathf.Sign(z);
                    // A leaf of the door run back on its rail, corrugated and rusted through at the foot.
                    for (int k = 0; k < 9; k++) c.Box(k % 4 == 1 ? bare : lead, 21.4f + 2.7f * k, -1f, z + 0.5f * way * (k % 2), 2.8f, 40f, 0.9f);
                    foreach (float y in new[] { -15f, 0f, 14f }) c.Box(rib, 32f, y, z + way * 1.2f, 25f, 1.2f, 0.7f);
                    c.Bar(rib, 20.2f, -17f, z + way * 1.3f, 43f, 15f, z + way * 1.3f, 0.7f);
                    c.Box(rib, 28f, 21f, z + way * 0.6f, 56f, 1.6f, 2.2f);
                    for (int k = 0; k < 4; k++) c.Of(rib).Tube(new[] { c.At(23f + 6.4f * k, 21.8f, z + way * 2f), c.At(23f + 6.4f * k, 21.8f, z + way * 3f) }, new[] { 1.2f, 1.2f }, 10);
                    for (int k = 0; k < 3; k++) Cut(c, concrete, 50f + 14f * k, -4f, z, 4f, 60f, 5f, 0.8f);
                }
                c.On(g);
            }
            await Slices.Breath;
            Weld(g);
            await Slices.Breath;
            Portal(g);
        }

        // ---------------------------------------------------------------- the Breakers' Shore

        /// <summary>
        /// A point of a ship's side: u from her stem to where she is sawn through, v from the keel to the rail, both 0 to 1.
        /// x is half her breadth, 1 amidships; y goes 0 to 1, and higher at the bow; z is how far aft, 0 to 1.
        /// </summary>
        static Vector3 Strake(float u, float v)
        {
            float full = Mathf.Clamp01(u / (0.46f - 0.24f * v)), wide = Mathf.Sin(full * Mathf.PI * 0.5f) * Mathf.Pow(Mathf.Clamp01(v * 1.02f + 0.02f), 0.22f + 0.5f * (1f - full));
            return new Vector3(Mathf.Max(0.012f, wide) * (1f + 0.06f * v), v * (1f + 0.17f * Mathf.Pow(1f - u, 3f)), u + (1f - v) * 0.16f * (1f - u) * (1f - u));
        }

        async void Shore()
        {
            mud = Solid(t => t.Rock * 0.42f, 0.05f, Surface.Sand, 16f);
            wet = Solid(t => Color.Lerp(t.Rock * 0.3f, t.Fog, 0.4f), 0.1f, Surface.Sand, 22f);
            water = Solid(t => Color.Lerp(t.Fog, t.Accent, 0.24f) * 0.8f, 0.4f);
            lead = Solid(t => Color.Lerp(t.Rock, new Color(0.5f, 0.15f, 0.09f), 0.72f) * 0.52f, 0.06f, Surface.Plate, 9f);
            topside = Solid(t => Color.Lerp(t.Rock * 0.3f, new Color(0.08f, 0.11f, 0.13f), 0.6f), 0.05f, Surface.Plate, 9f);
            bare = Solid(t => Color.Lerp(t.Rock, new Color(0.5f, 0.28f, 0.15f), 0.6f) * 0.46f, 0.06f, Surface.Plate, 7f);
            rib = Solid(t => Color.Lerp(t.Rock * 0.24f, new Color(0.2f, 0.12f, 0.08f), 0.5f), 0.05f, Surface.Plate, 5f);
            hollow = Solid(t => t.Background * 0.32f, 0.02f);
            Material hot = Shine(t => new Color(1f, 0.74f, 0.42f) * 1.9f);
            const int rows = 44;
            // The flat, ribbed by the tide, with what is left of the water lying in its channels.
            await Slices.Breath;
            Loft("Tidal Flat", Period, rows, r =>
            {
                float u = r * Tunnel.TwoPi / rows, a = 4f * Mathf.Sin(u) + 1.4f * Mathf.Sin(u * 3f), b = 7f * Mathf.Sin(u + 2f) + 2f * Mathf.Sin(u * 4f), d = 6f * Mathf.Sin(u * 2f + 4f), k = 0.35f * Mathf.Sin(u * 11f);
                return new[]
                {
                    new Vector2(-150f, Bed + 1f), new Vector2(-74f + d, Bed + 1.4f), new Vector2(-66f + d, Bed), new Vector2(-50f + b, Bed), new Vector2(-46f + b, Bed + 1.1f + k), new Vector2(-24f + d * 0.5f, Bed + 1.3f - k),
                    new Vector2(-11f + a, Bed + 0.6f), new Vector2(-6.4f + a - Hash(r, 660), Bed), new Vector2(5f + a + 1.5f * Hash(r, 661), Bed), new Vector2(9f + a, Bed + 0.7f + k), new Vector2(23f - d * 0.5f, Bed + 1.2f + k),
                    new Vector2(43f - b, Bed + 1f), new Vector2(47f - b, Bed), new Vector2(64f + d, Bed), new Vector2(70f + d, Bed + 1.4f), new Vector2(150f, Bed + 1f)
                };
            }, new[] { mud, wet, water }, (r, e) => e == 2 || e == 7 || e == 12 ? 2 : e == 1 || e == 3 || e == 6 || e == 8 || e == 11 || e == 13 ? 1 : 0, 1f);
            await Slices.Breath;
            for (int i = 0; i < 6; i++) Beached(i, hot);
            await Slices.Breath;
            for (int i = 0; i < 5; i++) Stripped(i);
            await Slices.Breath;
            for (int i = 0; i < 6; i++) Screw(i);
            await Slices.Breath;
            for (int i = 0; i < 14; i++) Litter(i);
            for (int i = 0; i < 22; i++)
            {
                await Slices.Breath;
                float size = 13f + 8f * Hash(i, 662);
                Transform t = Part(transform, "Sea Mist", Look.CloudCard(i), cloud, Vector3.zero, new Vector3(0f, 0f, 16f * (Hash(i, 663) - 0.5f)), new Vector3(size, size * 0.24f, 1f));
                mist.Add(new Soft { It = Stream(t, new Vector3(Mathf.Lerp(-50f, 50f, Hash(i, 664)), Bed + 2.6f + 2f * Hash(i, 665), Back + (i + 0.5f) * Span / 22f)), R = t.GetComponent<MeshRenderer>(), Strength = 0.34f });
            }
        }

        /// <summary>
        /// A ship where she was run ashore: red lead below, black above, streaked and holed. Every other one has been cut back
        /// from the stern as far as her holds, and shows you her decks.
        /// </summary>
        void Beached(int i, Material hot)
        {
            float side = i % 2 * 2f - 1f, high = 25f + 7f * Hash(i, 670), wide = 8.6f + 1.6f * Hash(i, 671);
            const float length = 48f;
            bool sawn = i % 4 > 1;
            const int stations = 14, strakes = 9;
            Transform t = Node("Beached Ship", Vector3.zero);
            // She lies with her near end toward you: nothing of her reaches much past the place she is moved by.
            Matrix4x4 at = Matrix4x4.TRS(new Vector3(side * (sawn ? 30f : 22f), Bed - 1.6f, -40f), Quaternion.Euler(0f, side * (sawn ? 9f : 17f), -side * (2f + 4f * Hash(i, 672))), Vector3.one);
            Vector3 P(float u, float v, float s, float k = 1f)
            {
                Vector3 p = Strake(u, v);
                return at.MultiplyPoint3x4(new Vector3(s * p.x * wide * k, p.y * high, (sawn ? 1f - p.z : p.z) * length));
            }
            Sculpt under = new Sculpt(), over = new Sculpt(), old = new Sculpt(), dark = new Sculpt(), bones = new Sculpt();
            for (int s = -1; s <= 1; s += 2)
                for (int a = 0; a < stations; a++)
                    for (int b = 0; b < strakes; b++)
                    {
                        float u0 = a / (float)stations, u1 = (a + 1f) / stations, v0 = b / (float)strakes, v1 = (b + 1f) / strakes, h = Hash(a * 31 + b + s * 7, i + 673);
                        u0 *= u0 * 0.35f + 0.65f; u1 *= u1 * 0.35f + 0.65f;
                        Vector3 p = P(u0, v0, s), q = P(u1, v1, s), o = (p + q) * 0.5f - at.MultiplyPoint3x4(new Vector3(0f, high * 0.7f, length * 0.5f));
                        o = at.MultiplyVector(new Vector3(s, -0.3f, 0f)) + new Vector3(0f, 0f, 0.02f * o.z);
                        // Plates gone, more of them the nearer the saw.
                        if (h < 0.05f + 0.22f * Mathf.Max(0f, u1 - 0.6f) && b > 2)
                        {
                            dark.Face(P(u0, v0, s, 0.9f), P(u1, v0, s, 0.9f), P(u1, v1, s, 0.9f), P(u0, v1, s, 0.9f), o);
                            bones.Beam((P(u0, v0, s) + P(u1, v0, s)) * 0.5f, (P(u0, v1, s) + P(u1, v1, s)) * 0.5f, 0.35f);
                            continue;
                        }
                        (h > 0.82f ? old : b < 4 ? under : over).Face(p, P(u1, v0, s), q, P(u0, v1, s), o);
                    }
            // Her rail, a rubbing strake, and the deck.
            for (int a = 0; a < stations; a++)
            {
                float u0 = a / (float)stations, u1 = (a + 1f) / stations;
                for (int s = -1; s <= 1; s += 2) bones.Beam(P(u0, 1f, s), P(u1, 1f, s), 0.55f).Beam(P(u0, 0.45f, s, 1.01f), P(u1, 0.45f, s, 1.01f), 0.4f);
                dark.Face(P(u0, 0.95f, -1f, 0.97f), P(u1, 0.95f, -1f, 0.97f), P(u1, 0.95f, 1f, 0.97f), P(u0, 0.95f, 1f, 0.97f), Vector3.up);
            }
            // Sawn through: four decks, her pillars, and the dark going back between them.
            Vector3 back = at.MultiplyVector(new Vector3(0f, 0f, sawn ? -1f : 1f));
            for (int b = 0; b < strakes; b++) dark.Face(P(0.93f, b / (float)strakes, -1f, 0.98f), P(0.93f, b / (float)strakes, 1f, 0.98f), P(0.93f, (b + 1f) / strakes, 1f, 0.98f), P(0.93f, (b + 1f) / strakes, -1f, 0.98f), back);
            for (int d = 0; d < 5; d++)
            {
                float v = 0.12f + 0.2f * d;
                bones.Beam(P(1f, v, -1f, 0.98f), P(1f, v, 1f, 0.98f), 0.75f);
                old.Face(P(0.93f, v, -1f, 0.97f), P(0.93f, v, 1f, 0.97f), P(1f, v, 1f, 0.97f), P(1f, v, -1f, 0.97f), Vector3.up);
                if (d < 4) for (int k = -2; k <= 2; k++) if (Hash(d * 5 + k, i + 674) > 0.25f) bones.Beam(P(1f, v, Mathf.Sign(k + 0.1f), Mathf.Abs(k) * 0.33f), P(1f, v + 0.2f, Mathf.Sign(k + 0.1f), Mathf.Abs(k) * 0.33f), 0.38f);
            }
            for (int b = 0; b < strakes; b++) for (int s = -1; s <= 1; s += 2) bones.Beam(P(1f, b / (float)strakes, s), P(1f, (b + 1f) / strakes, s), 0.7f);
            // Mast and derricks, and an anchor chain down into the mud.
            Vector3 heel = P(0.5f, 0.95f, 1f, 0f), head = heel + at.MultiplyVector(Vector3.up * 13f);
            bones.Tube(new[] { heel, head }, new[] { 0.7f, 0.4f }, 8).Beam(heel + Vector3.up * 2f, P(0.3f, 0.95f, 1f, 0.6f) + Vector3.up * 8f, 0.4f).Beam(heel + Vector3.up * 2f, P(0.74f, 0.95f, -1f, 0.5f) + Vector3.up * 9f, 0.4f);
            if (!sawn)
            {
                Vector3 pipe = P(0.1f, 0.86f, -side), last = pipe;
                for (int k = 1; k <= 12; k++)
                {
                    float u = k / 12f;
                    Vector3 p = new Vector3(pipe.x + side * 1.4f * u, Mathf.Lerp(pipe.y, Bed + 0.8f, u), pipe.z - 9f * u * u);
                    bones.Beam(last, p, k % 2 == 0 ? 0.62f : 0.4f);
                    last = p;
                }
            }
            foreach (var kv in new[] { new KeyValuePair<Sculpt, Material>(under, lead), new KeyValuePair<Sculpt, Material>(over, topside), new KeyValuePair<Sculpt, Material>(old, bare), new KeyValuePair<Sculpt, Material>(dark, hollow), new KeyValuePair<Sculpt, Material>(bones, rib) })
                MeshKit.Child(t, "Ship", kv.Key.Done("beached ship"), kv.Value, Vector3.zero, Vector3.zero);
            Item it = Aim(Stream(t, new Vector3(0f, 0f, Back + (i + 0.5f) * Span / 6f)));
            if (!sawn) return;
            var one = new Cutting { It = it, Side = side, Seed = i * 2.3f, At = P(1f, 0.72f, -side, 0.8f) + Vector3.back * 0.6f, Bits = new Transform[8] };
            one.Glow = Gleam(t, "Torch", one.At + Vector3.back * 0.5f, 11f, 11f);
            for (int k = 0; k < one.Bits.Length; k++) one.Bits[k] = Part(t, "Spark", MeshKit.Octa(0.5f, 0.5f, 0.5f), hot, one.At, Vector3.zero, Vector3.zero);
            cuttings.Add(one);
        }

        /// <summary>One they have finished with: the keel, and her frames standing up out of the mud.</summary>
        void Stripped(int i)
        {
            float side = i % 2 * 2f - 1f, x = side * (29f + 5f * Hash(i, 680));
            Transform t = Node("Stripped Frames", Vector3.zero);
            Sculpt s = new Sculpt(), keel = new Sculpt();
            for (int k = 0; k < 9; k++)
            {
                float z = 5f - 3.4f * k, big = 0.75f + 0.25f * Mathf.Sin((k + 1f) * Mathf.PI / 10f);
                for (int e = -1; e <= 1; e += 2)
                {
                    float stands = 0.45f + 0.55f * Hash(i * 9 + k, e + 681);
                    var line = new Vector3[6];
                    var fat = new float[6];
                    for (int j = 0; j < 6; j++) { float a = j / 5f * stands * 1.75f; line[j] = new Vector3(x + e * 8f * big * Mathf.Sin(Mathf.Min(a, 1.5f)), Bed + 0.4f + 15f * big * (1f - Mathf.Cos(a)) + 1.5f * a, z); fat[j] = 0.55f - 0.06f * j; }
                    s.Tube(line, fat, 5);
                }
            }
            keel.Beam(new Vector3(x, Bed + 0.9f, 6f), new Vector3(x, Bed + 0.9f, -25f), 1.5f);
            for (int e = -1; e <= 1; e += 2) keel.Beam(new Vector3(x + e * 5.4f, Bed + 4.6f, 5f), new Vector3(x + e * 5.2f, Bed + 4.4f, -14f), 0.5f);
            MeshKit.Child(t, "Frames", s.Done("ship's frames"), rib, Vector3.zero, Vector3.zero);
            MeshKit.Child(t, "Keel", keel.Done("ship's keel"), bare, Vector3.zero, Vector3.zero);
            Aim(Stream(t, new Vector3(0f, 0f, Back + (i + 0.2f) * Span / 5f)));
        }

        /// <summary>A propeller, let down where it could be got at and never fetched.</summary>
        void Screw(int i)
        {
            float side = i % 2 * 2f - 1f, big = 3.4f + 1.4f * Hash(i, 690);
            Transform t = Node("Propeller", Vector3.zero);
            var s = new Sculpt();
            s.Tube(new[] { new Vector3(0f, 0f, -1.6f), new Vector3(0f, 0f, -0.9f), new Vector3(0f, 0f, 1.2f) }, new[] { 0.3f, 0.95f, 1.1f }, 12);
            for (int b = 0; b < 4; b++)
            {
                float a = b * Mathf.PI * 0.5f;
                Vector3 P(float r, float e)
                {
                    // Broad past the middle, rounded at the tip, and twisted from root to tip.
                    float w = 0.42f * big * Mathf.Sqrt(Mathf.Max(0f, Mathf.Sin(Mathf.Clamp01(r * 0.92f + 0.06f) * Mathf.PI))), ang = a + e * w / Mathf.Max(0.6f, r * big);
                    return new Vector3(Mathf.Cos(ang) * r * big, Mathf.Sin(ang) * r * big, e * w * Mathf.Lerp(0.9f, 0.3f, r));
                }
                for (int k = 0; k < 6; k++) for (int j = -1; j < 1; j++) s.Sheet(P(0.12f + 0.147f * k, j), P(0.12f + 0.147f * (k + 1), j), P(0.12f + 0.147f * (k + 1), j + 1), P(0.12f + 0.147f * k, j + 1));
            }
            MeshKit.Child(t, "Propeller", s.Done("propeller"), bare, new Vector3(side * (17.5f + 4f * Hash(i, 691)), Bed + big * 0.45f, 0f), new Vector3(-28f - 20f * Hash(i, 692), side * 24f, 40f * i));
            Aim(Stream(t, new Vector3(0f, 0f, Back + (i + 0.75f) * Span / 6f)));
        }

        /// <summary>Plate, pipe and bent frame, half sunk.</summary>
        void Litter(int i)
        {
            float side = i % 2 * 2f - 1f;
            Transform t = Node("Litter", Vector3.zero);
            var c = new Shears(side);
            for (int k = 0; k < 4; k++)
            {
                float x = 15f + 12f * Hash(i * 5 + k, 700), z = 9f * (Hash(i * 5 + k, 701) - 0.5f), big = 1.6f + 2.4f * Hash(i * 5 + k, 702);
                if (k == 0) Crush(c, i % 2 == 0 ? bare : lead, x, Bed + big * 0.4f, z, new Vector3(big * 1.8f, big, big * 1.5f), i * 7, 0.3f);
                else if (k == 1) c.Of(rib).Tube(new[] { c.At(x, Bed, z), c.At(x + big, Bed + big * 1.1f, z + 1f), c.At(x + big * 2f, Bed + 0.3f, z + 2f) }, new[] { 0.36f, 0.36f, 0.36f }, 6);
                else c.Box(k == 2 ? topside : bare, x, Bed + 0.8f, z, big * 1.6f, 0.24f, big * 1.2f, 26f * (Hash(i, k + 703) - 0.5f), 60f * Hash(i, k + 704), 30f * (Hash(i, k + 705) - 0.3f));
            }
            c.On(t);
            Weld(t);
            Aim(Stream(t, new Vector3(0f, 0f, Back + (i + 0.5f) * Span / 14f)));
        }

        /// <summary>The landmark of the shore: the greatest of them, her bow standing over the flat with the low sun beside it.</summary>
        Transform Bow()
        {
            Transform on = Node("The Bow", Vector3.zero);
            Material[] red_ = Far(Distant, 7, (t, u) => Color.Lerp(Color.Lerp(t.Background, t.Fog, 0.25f), Color.Lerp(t.Rock, new Color(0.62f, 0.2f, 0.12f), 0.62f), 0.12f + 0.78f * u));
            Material[] black = Far(Distant, 7, (t, u) => Color.Lerp(Color.Lerp(t.Background, new Color(0.04f, 0.06f, 0.07f), 0.5f), Color.Lerp(t.Rock, t.Accent, 0.3f), 0.04f + 0.6f * u * u));
            Material[] haze_ = { Distant(t => Color.Lerp(t.Background, t.Fog, 0.55f)), Distant(t => Color.Lerp(t.Background, t.Fog, 0.75f)) };
            Material shine = Distant(t => Color.Lerp(t.Fog, t.Accent, 0.4f)), hole = Distant(t => t.Background * 0.4f);
            var light = new Vector3(-0.82f, 0.22f, -0.45f);
            Transform ship = Mover(on, "Ship", new Vector3(7f, -25f, 2f));
            Quaternion yaw = Quaternion.Euler(0f, 31f, -2f);
            Vector3 P(float u, float v, float s, float k = 1f)
            {
                Vector3 p = Strake(u, v), q = yaw * new Vector3(s * p.x * 21f * k, p.y * 70f, p.z * 130f);
                q.z *= 0.2f;       // she would reach far beyond where a landmark can
                return q;
            }
            Sculpt under = new Sculpt(), over = new Sculpt(), dark = new Sculpt();
            const int stations = 20, strakes = 15;
            for (int s = -1; s <= 1; s += 2)
                for (int a = 0; a < stations; a++)
                    for (int b = 0; b < strakes; b++)
                    {
                        float u0 = a / (float)stations, u1 = (a + 1f) / stations, v0 = b / (float)strakes, v1 = (b + 1f) / strakes;
                        u0 *= u0 * 0.6f + 0.4f; u1 *= u1 * 0.6f + 0.4f;
                        float gap = 0.02f / strakes * (Hash(a * 5 + b, 710) > 0.5f ? 1f : 6f);
                        (b < 6 ? under : over).Face(P(u0, v0 + gap, s), P(u1, v0 + gap, s), P(u1, v1, s), P(u0, v1, s), yaw * new Vector3(s, 0f, -0.35f));
                        dark.Face(P(u0, v0, s, 0.985f), P(u1, v0, s, 0.985f), P(u1, v1, s, 0.985f), P(u0, v1, s, 0.985f), yaw * new Vector3(s, 0f, -0.35f));
                    }
            Shaded(ship, "Red Lead", under.Done("great bow foot"), red_, light, 0.04f);
            Shaded(ship, "Topsides", over.Done("great bow"), black, light, 0.05f);
            MeshKit.Child(ship, "Seams", dark.Done("bow seams"), hole, new Vector3(0f, 0f, 0.5f), Vector3.zero);
            // Rail, bridge front and masts, a hawse with its anchor still up, and the marks on her stem.
            Sculpt fittings = new Sculpt(), bright = new Sculpt();
            for (int s = -1; s <= 1; s += 2)
                for (int a = 0; a < 12; a++) { float u0 = a / 12f, u1 = (a + 1f) / 12f; fittings.Beam(P(u0, 1.03f, s), P(u1, 1.03f, s), 0.6f).Beam(P(u0, 1f, s), P(u0, 1.03f, s), 0.5f); }
            Vector3 deck = P(0.62f, 1f, 1f, 0f);
            fittings.Box(deck + new Vector3(0f, 8f, 0f), new Vector3(23f, 17f, 2f)).Box(deck + new Vector3(0f, 18f, 0f), new Vector3(31f, 4.4f, 2f)).Tube(new[] { deck + Vector3.up * 19f, deck + Vector3.up * 38f }, new[] { 1.1f, 0.5f }, 8).Beam(deck + new Vector3(-7f, 31f, 0f), deck + new Vector3(7f, 31f, 0f), 0.7f);
            Vector3 fore = P(0.24f, 1f, 1f, 0f);
            fittings.Tube(new[] { fore, fore + Vector3.up * 27f }, new[] { 1f, 0.5f }, 8).Beam(fore + new Vector3(-5f, 19f, 0f), fore + new Vector3(5f, 19f, 0f), 0.6f).Beam(fore + Vector3.up * 26f, deck + Vector3.up * 34f, 0.18f);
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 hawse = P(0.12f, 0.8f, s) + Vector3.back * 0.8f;
                fittings.Lump(hawse, new Vector3(1.9f, 1.9f, 0.7f), Quaternion.identity, 0f, 12, 6).Beam(hawse, hawse + Vector3.down * 7f, 1f).Beam(hawse + new Vector3(-3f, -5.4f, -0.2f), hawse + new Vector3(0f, -7.4f, -0.2f), 1.1f).Beam(hawse + new Vector3(3f, -5.4f, -0.2f), hawse + new Vector3(0f, -7.4f, -0.2f), 1.1f);
            }
            for (int k = 0; k < 9; k++) bright.Box(P(0.05f, 0.1f + 0.034f * k, -1f) + Vector3.back * 0.7f, new Vector3(1.4f, 0.55f, 0.2f));
            MeshKit.Child(ship, "Fittings", fittings.Done("bow fittings"), black[1], Vector3.zero, Vector3.zero);
            MeshKit.Child(ship, "Draught Marks", bright.Done("draught marks"), shine, Vector3.zero, Vector3.zero);
            // Others along the tide line, and the sheerlegs over them.
            for (int n = 0; n < 5; n++)
            {
                float x = new[] { -58f, -88f, 88f, 62f, -116f }[n], big = new[] { 23f, 31f, 34f, 18f, 24f }[n], way = n % 2 == 0 ? 1f : -1f;
                var s = new Sculpt();
                var line = new[] { new Vector2(-1.1f, 1.16f), new Vector2(-0.95f, 0.5f), new Vector2(-0.85f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0.94f), new Vector2(-0.5f, 0.98f) };
                Vector3 F(int k) => new Vector3(x + way * line[k].x * big, -25f + line[k].y * big * 0.8f, (x > 0f ? 33f : 16f) + n);
                s.Face(F(0), F(1), F(4), F(5), Vector3.back).Face(F(1), F(2), F(3), F(4), Vector3.back);
                s.Box(F(4) + new Vector3(-way * big * 0.3f, big * 0.24f, 0.2f), new Vector3(big * 0.4f, big * 0.5f, 0.6f)).Beam(F(5), F(5) + new Vector3(way * big * 0.2f, big * 0.7f, 0f), 0.6f);
                MeshKit.Child(on, "Far Ship", s.Done("far ship"), haze_[n % 2], Vector3.zero, Vector3.zero);
            }
            var legs = new Sculpt();
            foreach (float x in new[] { -72f, 74f }) legs.Beam(new Vector3(x - 9f, -25f, 14f), new Vector3(x, 30f, 14f), 1f).Beam(new Vector3(x + 9f, -25f, 14f), new Vector3(x, 30f, 14f), 1f).Beam(new Vector3(x - 5f, 0f, 14f), new Vector3(x + 5f, 0f, 14f), 0.6f).Beam(new Vector3(x, 30f, 14f), new Vector3(x, 4f, 14f), 0.3f);
            MeshKit.Child(on, "Sheerlegs", legs.Done("sheerlegs"), haze_[0], Vector3.zero, Vector3.zero);
            sun = Gleam(on, "Low Sun", new Vector3(-37f, 3f, 24f), 150f, 92f);
            streak = Gleam(on, "On The Wet Sand", new Vector3(-30f, -25f, -16f), 26f, 26f);
            return on;
        }
    }
}
