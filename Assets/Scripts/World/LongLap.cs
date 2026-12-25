using System;
using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Stage 86, The Long Lap (RSG-T279): Lastlight's defence circuit, once round the rim of a dead moon. The Flight Line, a graded
    /// run between revetments where the city's last interceptors stand ready. Through a cutting to the Rim Terraces, where the people
    /// live who mind the lights: their decks go up the cliff on one hand, and on the other the ground stops and the storm goes round
    /// far below. And through the inner lock to the Storm Gate, armour both sides, chained down against the wind, its great leaves shut.
    /// The stage's own pylons (LapPylons) stand from the ground up to the guide rails overhead and its watch towers (RimWatch) along
    /// both edges of the run: nothing here comes nearer than 26 to either side, and ground and rails lie just past the pylons' ends.
    /// </summary>
    public sealed class LongLap : Wrought
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() => Biomes.Own<LongLap>(86);

        static readonly Color Beacon = new Color(1f, 0.52f, 0.28f), Window = new Color(1f, 0.72f, 0.42f), Storm = new Color(0.42f, 0.74f, 0.9f);
        const float Floor = -17.3f, Rails = 19.2f, Way = 26.5f, Roof = 17.2f;
        District line, terraces, gate;

        protected override District[] Course() => new[]
        {
            line = new District
            {
                Name = "The Flight Line",
                Look = t =>
                {
                    t.Rock = new Color(0.42f, 0.36f, 0.52f); t.Accent = Beacon;
                    t.Fog = new Color(0.165f, 0.11f, 0.26f); t.Background = new Color(0.045f, 0.03f, 0.095f); t.FogStart = 42f; t.FogEnd = 190f;
                },
                Air = new Surrounds.Place { Banks = 20, Thick = 0.18f, Size = 36f, Pale = 0.12f, From = 200f, To = 340f },
                Build = Line, Mark = Lastlight, Up = 2f
            },
            terraces = new District
            {
                Name = "The Rim Terraces", From = 0.3f,
                Look = t =>
                {
                    t.Rock = new Color(0.4f, 0.37f, 0.46f); t.Accent = Window;
                    t.Fog = new Color(0.115f, 0.14f, 0.245f); t.Background = new Color(0.036f, 0.047f, 0.1f); t.FogStart = 40f; t.FogEnd = 184f;
                },
                Air = new Surrounds.Place { Banks = 30, Thick = 0.28f, Size = 40f, Pale = 0.2f, From = 150f, To = 260f },
                Gate = Cutting, Build = Terraces, Mark = Below, Up = 2f
            },
            gate = new District
            {
                Name = "The Storm Gate", From = 0.63f,
                Look = t =>
                {
                    t.Rock = new Color(0.31f, 0.4f, 0.43f); t.Accent = Storm;
                    t.Fog = new Color(0.115f, 0.19f, 0.225f); t.Background = new Color(0.042f, 0.075f, 0.095f); t.FogStart = 34f; t.FogEnd = 170f;
                },
                Air = new Surrounds.Place { Banks = 34, Thick = 0.3f, Size = 30f, Pale = 0.25f },
                Gate = Lock, Build = Approach, Mark = Leaves
            }
        };

        protected override void Going(float dt)
        {
            // What gets round the leaves of the gate comes and goes with the wind behind it.
            if (Marked == gate) { Color c = Color.Lerp(gate.Seen.Fog, Storm, 0.45f + 0.2f * Mathf.PerlinNoise(Clock * 0.8f, 3f)) * Sight(gate); c.a = 1f; Look.Fade(seamLight, c * 0.3f, Color.black, 0.999f); }
        }
        MeshRenderer seamLight;

        // ---------------------------------------------------------------- what all three have

        /// <summary>The guide rails over the run that the pylons are fixed to: two girders tied to each other, ice hanging off them.</summary>
        void Guides(Material steel, Material dark, Material ice)
        {
            const float Bay = Span / 12f;
            Transform t = Node("Guide Rails", Vector3.zero);
            Dressed(t, "Guide Rails", of =>
            {
                for (int s = -1; s <= 1; s += 2) { Lattice(of(steel), new Vector3(s * 5f, Rails, 0f), new Vector3(s * 5f, Rails, Bay), 2f, 0.36f, 4); of(dark).Box(new Vector3(s * 5f, Rails - 1.4f, Bay * 0.5f), new Vector3(1f, 0.5f, Bay)); }
                Lattice(of(steel), new Vector3(-5f, Rails, 1f), new Vector3(5f, Rails, 1f), 1.4f, 0.28f, 4);
                for (int k = 0; k < 5; k++) { float x = (k % 2 * 2 - 1) * (4.4f + 1.2f * Hash(k, 8600)), z = (k + 0.5f) * Bay / 5f; of(ice).Lump(new Vector3(x, Rails - 1.5f, z), new Vector3(0.9f, 0.55f, 1.6f), Quaternion.identity, 0.16f, 7, 4); }
            });
            Strew(t, Bay);
        }

        /// <summary>An arch over the run that carries the guide rails.</summary>
        Transform Arch(Material steel, Material pale, Material dark, Material lamp) => Model("Arch", of =>
        {
            for (int s = -1; s <= 1; s += 2)
            {
                Lattice(of(steel), new Vector3(s * (Way + 2.6f), Floor - 2f, 0f), new Vector3(s * (Way + 2.6f), 25f, 0f), 3f, 0.5f, 9); Lattice(of(steel), new Vector3(s * (Way + 2.6f), 25f, 0f), new Vector3(s * 5f, 27.4f, 0f), 2.6f, 0.42f, 7);
                Slab(of(dark), new Vector3(s * (Way + 2.8f), Floor + 0.4f, 0f), new Vector3(5f, 3.4f, 6f), 0.9f); Slab(of(pale), new Vector3(s * (Way + 2.6f), 25.6f, 0f), new Vector3(4.4f, 4.4f, 4.4f), 1f);
                of(steel).Beam(new Vector3(s * 5f, 26.4f, 0f), new Vector3(s * 5f, Rails + 0.8f, 0f), 0.7f);
                for (int k = 0; k < 3; k++) of(lamp).Box(new Vector3(s * (Way + 0.9f), -8f + 11f * k, -1.7f), new Vector3(0.6f, 2.2f, 0.3f));
            }
            Lattice(of(steel), new Vector3(-5f, 27.4f, 0f), new Vector3(5f, 27.4f, 0f), 2.6f, 0.42f, 4);
        });

        /// <summary>Ground along the run: level where the pylons stand, then as beyond has it from Way outward (each from the run's edge out).</summary>
        Length[] Ground(string name, float period, int rows, Func<int, Vector2[]> left, Func<int, Vector2[]> right, Material[] mats, Func<int, int> beyond)
        {
            float[] flat = { -Way, -21f, -14f, -9.6f, -8.8f, 0f, 8.8f, 9.6f, 14f, 21f, Way };
            int lead = left(0).Length;
            return Loft(name, period, rows, r =>
            {
                var p = new List<Vector2>();
                Vector2[] l = left(r), g = right(r);
                for (int i = lead - 1; i >= 0; i--) p.Add(l[i]);
                foreach (float x in flat) { float far = Mathf.Abs(x), z = r * Tunnel.TwoPi / rows; p.Add(new Vector2(x, Floor - (far > 9f && far < 9.7f ? 0.3f : 0f) + (far > 12f ? 0.22f * Mathf.Sin(2f * z + x) : 0f))); }
                p.AddRange(g);
                return p.ToArray();
            }, mats, (r, e) => { int k = e - lead; return k >= 0 && k < flat.Length - 1 ? (k >= 3 && k <= 6 ? 1 : 0) : beyond(k < 0 ? -k - 1 : k - flat.Length + 1); }, 1f);
        }

        // ---------------------------------------------------------------- the Flight Line

        void Line()
        {
            Material regolith = Finish.On(Solid(t => t.Rock * 0.48f, 0.08f, Surface.Sand, 23f), Finish.Kind.Asphalt, 0.05f), run = Finish.On(Solid(t => t.Rock * 0.34f, 0.07f, Surface.Sand, 12f), Finish.Kind.Concrete, 0.16f), bank = Finish.On(Solid(t => t.Rock * 0.62f, 0.09f, Surface.Sand, 14f), Finish.Kind.Concrete, 0.1f), ice = Solid(t => Color.Lerp(t.Rock, new Color(0.8f, 0.86f, 1f), 0.45f) * 0.62f, 0.14f, Surface.Ice, 8f);
            Material steel = Solid(t => t.Rock * 0.6f, 0.09f, Surface.Plate, 5f), dark = Solid(t => t.Rock * 0.24f, 0.06f, Surface.Plate, 4f), pale = Solid(t => t.Rock * 0.95f, 0.1f, Surface.Plate, 6f), hazard = Solid(t => new Color(0.5f, 0.38f, 0.14f), 0.1f, Surface.Hazard, 2f), hose = Solid(t => t.Rock * 0.16f, 0.05f), lamp = Shine(t => Beacon * 1.4f), white = Shine(t => new Color(0.95f, 0.92f, 1f) * 1.2f);
            const float Period = Span / 3f;
            Vector2[] Bank(int r, int s)
            {
                float z = r * Tunnel.TwoPi / 20f;
                // A kerb, the hardstanding behind it a storey up, and ridges of the old crater wall.
                return new[]
                {
                    new Vector2(s * (Way + 1f), Floor + 0.4f), new Vector2(s * (Way + 3.4f), Floor + 6.4f), new Vector2(s * (Way + 4.6f), Floor + 7f), new Vector2(s * 58f, Floor + 7.2f), new Vector2(s * 66f, Floor + 11f + 2f * Mathf.Sin(z + s)),
                    new Vector2(s * 78f, Floor + 22f + 5f * Mathf.Sin(z * 2f + s) + 2f * Mathf.Sin(z * 3f)), new Vector2(s * 90f, Floor + 27f + 6f * Mathf.Sin(z + 2f * s) + 2.4f * Mathf.Sin(z * 4f)), new Vector2(s * 120f, Floor + 14f)
                };
            }
            Length[] ground = Ground("Flight Line", Period, 20, r => Bank(r, -1), r => Bank(r, 1), new[] { regolith, run, bank }, k => k < 2 ? 2 : 0);
            foreach (Length l in ground) if (l.On.GetComponent<MeshRenderer>().sharedMaterial == regolith) Smooth(l.Mesh);

            Transform marks = Node("Run Lights", Vector3.zero);
            Dressed(marks, "Run Lights", of =>
            {
                for (int k = 0; k < 8; k++)
                {
                    float z = (k + 0.5f) * Period / 8f;
                    for (int s = -1; s <= 1; s += 2) { of(lamp).Box(new Vector3(s * 9.2f, Floor + 0.02f, z), new Vector3(0.34f, 0.2f, 1.5f)); of(dark).Box(new Vector3(s * (Way + 0.6f), Floor + 0.6f, z), new Vector3(0.7f, 1.2f, 1f)); }
                    of(white).Box(new Vector3(0f, Floor + 0.02f, z), new Vector3(0.3f, 0.1f, 3.6f));
                }
            });
            Strew(marks, Period);
            Guides(steel, dark, ice);
            Transform[] arch = { Arch(steel, pale, dark, lamp) };
            for (int i = 0; i < 4; i++) Astride(Pick(arch, i), (i + 0.5f) * Span / 4f);

            // The interceptors, nose out over the run, each between its blast walls with its crew's gear round it.
            const float Pad = Floor + 7.1f;
            for (int i = 0; i < 16; i++)
            {
                float s = i % 2 == 0 ? 1f : -1f, z = (i / 2 + 0.25f + 0.5f * (i % 2)) * Span / 8f;
                Transform t = Model("Revetment", of =>
                {
                    for (int e = -1; e <= 1; e += 2) { Slab(of(bank), new Vector3(s * 9f, 2.8f, e * 8f), new Vector3(17f, 6f, 1.8f), 0.6f); Slab(of(pale), new Vector3(s * 9f, 6f, e * 8f), new Vector3(17.6f, 0.8f, 2.6f), 0.3f); Slab(of(hazard), new Vector3(s * 0.3f, 2.4f, e * 8f), new Vector3(0.8f, 4.4f, 2f), 0.24f); }
                    Slab(of(bank), new Vector3(s * 18f, 4f, 0f), new Vector3(2.4f, 8.4f, 17.6f), 0.7f);
                    // The deflector behind her drives, leaning; a bowser with its hose out; the ladder.
                    Slab(of(dark), new Vector3(s * 15.8f, 2.6f, 0f), new Vector3(0.7f, 6f, 9f), 0.2f, Quaternion.Euler(0f, 0f, -s * 28f));
                    Slab(of(pale), new Vector3(s * 10f, 1.5f, -5.4f), new Vector3(5f, 2f, 2f), 0.5f); of(dark).Box(new Vector3(s * 10f, 0.5f, -5.4f), new Vector3(4.4f, 0.8f, 1.6f)); of(hose).Tube(new[] { new Vector3(s * 9f, 1f, -4.4f), new Vector3(s * 8.4f, 0.3f, -3.4f), new Vector3(s * 8f, 0.3f, -2.2f), new Vector3(s * 8f, 1.6f, -1.2f) }, new[] { 0.16f, 0.16f, 0.16f, 0.16f }, 6);
                    for (int k = 0; k < 2; k++) Slab(of(hazard), new Vector3(s * (4f + 2.2f * k), 0.6f, 5.6f), new Vector3(1.7f, 1f, 1.7f), 0.2f);
                    of(white).Box(new Vector3(s * 16.8f, 7f, 0f), new Vector3(0.2f, 0.6f, 7f));
                });
                Transform craft = Fleet.Make(t, i % 5 == 3 ? "HyperFalcon" : "StarSparrow", i, Livery.Blue, 9.4f, 1.2f);
                if (craft != null) { craft.localPosition = new Vector3(s * 8f, 2.7f, 0f); craft.localRotation = Quaternion.Euler(0f, -s * 90f, 0f); }
                else Dressed(t, "Interceptor", of => Hulk(of(pale), of(dark), new Vector3(s * 8f, 2.7f, 0f), Quaternion.Euler(0f, -s * 90f, 0f), 9.4f, i));
                Lantern(t, new Vector3(s * 14f, 6.6f, 0f), 17f, new Color(0.8f, 0.8f, 1f) * 0.22f, 0f, 0f);
                t.localRotation = Quaternion.identity;
                Aim(Stream(t, new Vector3(s * (Way + 6f), Pad, Back + z)));
            }
            // Behind them the line's own buildings, and lights on masts.
            Transform[] back =
            {
                Model("Hangar", of =>
                {
                    for (int k = 0; k < 9; k++) { float a = Mathf.PI * (k + 0.5f) / 9f; Slab(of(k % 4 == 1 ? steel : bank), new Vector3(12f - Mathf.Cos(a) * 12f, Mathf.Sin(a) * 12f, 0f), new Vector3(1.4f, 4.6f, 22f), 0.4f, Quaternion.Euler(0f, 0f, 90f - a * Mathf.Rad2Deg + 90f)); }
                    for (int e = -1; e <= 1; e += 2) { Slab(of(dark), new Vector3(12f, 4f, e * 9f), new Vector3(20f, 10f, 1f), 0.3f); of(white).Box(new Vector3(6f, 7.6f, e * 9.7f), new Vector3(3f, 0.5f, 0.2f)); }
                    Slab(of(hazard), new Vector3(1f, 1.2f, 0f), new Vector3(1.4f, 2.6f, 23f), 0.4f);
                }),
                Model("Flight Tower", of =>
                {
                    of(bank).Lathe(new[] { new Vector2(4f, -2f), new Vector2(3f, 1f), new Vector2(2.3f, 14f), new Vector2(3.6f, 16f), new Vector2(5f, 16.6f), new Vector2(5f, 17.4f), new Vector2(4.2f, 17.6f) }, 14, new Vector3(6f, 0f, 0f), Quaternion.identity);
                    of(lamp).Lathe(new[] { new Vector2(4.2f, 17.9f), new Vector2(4.7f, 20f) }, 14, new Vector3(6f, 0f, 0f), Quaternion.identity); of(dark).Lathe(new[] { new Vector2(5.4f, 20f), new Vector2(5.4f, 20.6f), new Vector2(2f, 21.8f), new Vector2(0f, 22f) }, 14, new Vector3(6f, 0f, 0f), Quaternion.identity);
                    for (int k = 0; k < 14; k++) { float a = k * Tunnel.TwoPi / 14f; of(dark).Beam(new Vector3(6f + Mathf.Cos(a) * 4.3f, 17.6f, Mathf.Sin(a) * 4.3f), new Vector3(6f + Mathf.Cos(a) * 4.8f, 20.2f, Mathf.Sin(a) * 4.8f), 0.24f); }
                    Lattice(of(steel), new Vector3(6f, 21.6f, 0f), new Vector3(6f, 33f, 0f), 1f, 0.16f, 8); of(lamp).Box(new Vector3(6f, 33.4f, 0f), Vector3.one * 0.7f); Slab(of(bank), new Vector3(8f, 1.4f, 9f), new Vector3(9f, 5f, 9f), 0.8f);
                }),
                Model("Light Mast", of => { Lattice(of(steel), new Vector3(1f, -1f, 0f), new Vector3(1f, 30f, 0f), 1.3f, 0.2f, 10); Slab(of(dark), new Vector3(0.4f, 31f, 0f), new Vector3(1.4f, 3f, 7f), 0.3f); for (int k = 0; k < 8; k++) of(white).Box(new Vector3(-0.4f, 30.3f + 1.4f * (k / 4), (k % 4 - 1.5f) * 1.6f), new Vector3(0.16f, 0.8f, 1f)); })
            };
            Lantern(back[2], new Vector3(-0.8f, 31f, -0.8f), 20f, new Color(0.85f, 0.85f, 1f) * 0.34f, 0f, 0f);
            for (int i = 0; i < 18; i++) Beside(Again(back, i % 5 == 4 ? 2 : i), i % 2 == 0 ? 1f : -1f, Pad, i % 3 == 2 ? 54f : 56f, (i + 0.5f) * Span / 18f);
            Specks(60, Shine(t => Color.Lerp(t.Fog, Color.white, 0.45f)), new Vector3(0.05f, 0.05f, 0.4f), Vector3.zero, 17f, 1.1f, 8610);
        }

        /// <summary>A dead moon: craters over craters, their near walls dark and their far walls lit.</summary>
        static void Moon(Transform on, Vector3 at, float r, Material ramp, Vector3 sun, int salt)
        {
            const int Bowls = 46;
            var mid = new Vector3[Bowls];
            var wide = new float[Bowls];
            for (int k = 0; k < Bowls; k++) { float y = Hash(k, salt) * 1.8f - 0.9f, a = Mathf.PI * (1f + Hash(k, salt + 1)), w = Mathf.Sqrt(1f - y * y); mid[k] = new Vector3(Mathf.Cos(a) * w, y, Mathf.Sin(a) * w); wide[k] = 0.07f + 0.3f * Mathf.Pow(Hash(k, salt + 2), 3f); }
            Mesh m = Modelling.Sheet("dead moon", 120, 84, (i, j) => { float a = Mathf.PI * i / 120f, b = Mathf.PI * (j / 84f - 0.5f); return new Vector3(-Mathf.Cos(a) * Mathf.Cos(b), Mathf.Sin(b), -0.4f * Mathf.Sin(a) * Mathf.Cos(b)) * r; }, Vector3.back);
            Modelling.Shade(Joint(on, at), m, ramp, (v, n) =>
            {
                Vector3 p = new Vector3(v.x, v.y, v.z / 0.4f) / r, lean = p;
                float tone = 0f;
                for (int k = 0; k < Bowls; k++)
                {
                    Vector3 d = p - mid[k];
                    float u = d.magnitude / wide[k];
                    if (u > 1.4f) continue;
                    Vector3 way = d / Mathf.Max(d.magnitude, 1e-4f);
                    lean += way * (u < 1f ? -0.85f * u * u : 0.6f * (1.4f - u) / 0.4f);
                    if (u < 0.75f) tone -= 0.05f;
                }
                float lit = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-0.05f, 1.05f, Vector3.Dot(lean.normalized, sun)));
                return 0.05f + lit * (0.74f + 0.24f * Modelling.Noise(p * 3.1f, 17f) + 0.14f * Modelling.Noise(p * 9f, 43f)) + tone * lit;
            });
        }

        /// <summary>The landmark of the Flight Line: Lastlight, on the moon's own horizon, every light in it burning.</summary>
        Transform Lastlight()
        {
            Transform end = Node("Lastlight", Vector3.zero);
            Moon(end, new Vector3(34f, 40f, 40f), 27f, Ramp(t => t.Background * 0.9f, t => Color.Lerp(t.Background, t.Fog, 0.9f), t => t.Rock * 0.95f, t => new Color(0.74f, 0.68f, 0.82f)), new Vector3(-0.75f, 0.45f, -0.35f).normalized, 8620);
            Material[] land = Tones(6, t => t.Background * 0.9f, t => Color.Lerp(t.Fog, t.Rock, 0.7f)), town = Tones(6, t => Color.Lerp(t.Background, t.Fog, 0.4f), t => Color.Lerp(t.Rock, Color.white, 0.12f));
            Material lit = Distant(t => Window * 0.95f), hot = Distant(t => Beacon * 1.1f);
            Shape(end, "far rim", land, s =>
            {
                for (int i = 0; i < 40; i++) { float x = (i - 19.5f) * 7f; s.Lump(new Vector3(x, -27f - 0.0022f * x * x, 14f + 6f * Hash(i, 8630)), new Vector3(7f + 4f * Hash(i, 8631), 9f + 6f * Hash(i, 8632), 6f), Quaternion.Euler(0f, 0f, 30f * (Hash(i, 8633) - 0.5f)), 0.16f, 11, 7); }
                Slab(s, new Vector3(0f, -46f, 18f), new Vector3(300f, 40f, 10f), 2f);
            });
            Shape(end, "city", town, s =>
            {
                for (int i = 0; i < 46; i++)
                {
                    float x = -14f + (i - 22.5f) * 1.9f, near = Mathf.Exp(-(x + 14f) * (x + 14f) / 420f), h = 5f + 40f * near * (0.35f + 0.65f * Hash(i, 8634)), w = 1.7f + 1.7f * Hash(i, 8635);
                    Slab(s, new Vector3(x, -22f + h * 0.5f, 6f + 6f * Hash(i, 8636)), new Vector3(w, h, w), 0.4f); if (i % 3 == 0) { Slab(s, new Vector3(x, -22f + h * 0.36f, 5f + 6f * Hash(i, 8636)), new Vector3(w * 1.7f, h * 0.5f, w * 1.5f), 0.4f); s.Beam(new Vector3(x, -22f + h, 8f), new Vector3(x, -14f + h, 8f), 0.3f); }
                }
                // The wall it stands behind.
                for (int i = 0; i < 15; i++) Slab(s, new Vector3(-14f + (i - 7f) * 6.4f, -18f, 2f), new Vector3(5.6f, 9f + 3f * (i % 3 == 0 ? 1f : 0f), 4f), 0.8f);
            });
            Dressed(end, "City Lights", of =>
            {
                for (int i = 0; i < 46; i++) { float x = -14f + (i - 22.5f) * 1.9f, near = Mathf.Exp(-(x + 14f) * (x + 14f) / 420f), h = 5f + 40f * near * (0.35f + 0.65f * Hash(i, 8634)), z = 4.4f + 6f * Hash(i, 8636) - 0.6f * (1.7f + 1.7f * Hash(i, 8635)); for (int k = 0; k < 9; k++) if (Hash(i * 9 + k, 8637) > 0.5f && k * 4f < h - 4f) of(lit).Box(new Vector3(x + 0.8f * (Hash(i * 9 + k, 8638) - 0.5f), -11.5f + 3.8f * k, z), new Vector3(0.7f, 0.5f, 0.2f)); }
                for (int i = 0; i < 15; i += 3) of(hot).Box(new Vector3(-14f + (i - 7f) * 6.4f, -11.4f, -0.4f), new Vector3(1f, 0.8f, 0.4f));
            });
            Lit(end, new Vector3(-14f, 0f, 10f), 90f, 54f, Beacon, 0.16f);
            return end;
        }

        // ---------------------------------------------------------------- the Rim Terraces

        /// <summary>Hewn rock over the face of a gate, in big soft-cornered pieces.</summary>
        static void Crags(Sculpt a, Sculpt b, Func<float, float> hole, float z, int many, int salt)
        {
            for (int i = 0; i < many; i++)
            {
                float an = i * 2.399963f, r = 24f + 74f * Mathf.Sqrt((i + 0.5f) / many), size = 7f + 7f * Hash(i, salt);
                if (Mathf.Abs(Mathf.Sin(an)) * r > 74f) continue;
                Vector3 at = Around(an, Mathf.Max(r, hole(an) + size * 1.15f), z);
                (i % 4 == 0 ? b : a).Lump(at, new Vector3(size, size * (0.7f + 0.4f * Hash(i, salt + 1)), 3f + 3f * Hash(i, salt + 2)), Quaternion.Euler(0f, 0f, 360f * Hash(i, salt + 3)), 0.12f, 11, 7);
            }
        }
        static float Slot(float a) => Square(a, Way + 1f, Roof, 5f);

        /// <summary>The cutting: where the run goes through a spur of the rim, shored with steel, ice in every joint.</summary>
        void Cutting()
        {
            Material rock = Finish.On(Solid(t => t.Rock * 0.36f, 0.07f, Surface.Sand, 19f), Finish.Kind.Asphalt, 0.06f), face = Finish.On(Solid(t => t.Rock * 0.5f, 0.08f, Surface.Sand, 17f), Finish.Kind.Asphalt, 0.06f), ice = Solid(t => Color.Lerp(t.Rock, new Color(0.78f, 0.86f, 1f), 0.5f) * 0.6f, 0.14f, Surface.Ice, 8f), steel = Solid(t => t.Rock * 0.62f, 0.09f, Surface.Plate, 6f), hazard = Solid(t => new Color(0.5f, 0.38f, 0.14f), 0.1f, Surface.Hazard, 2.6f), lamp = Shine(t => Beacon * 1.4f);
            Transform g = Node("The Cutting", Vector3.zero);
            Mass(g, new[] { rock }, (a, u) => Slot(a) + 0.8f, -6f, 26f, 100f, 74f, 60f, 1.6f, (a, r, side) => 0, 60);
            Dressed(g, "Cutting Works", of =>
            {
                Crags(of(face), of(ice), Slot, -6f, 64, 8640);
                for (int f = 0; f < 4; f++)
                {
                    // Portal frames set one behind another through it.
                    float z = -9f + 10f * f;
                    for (int s = -1; s <= 1; s += 2) { Slab(of(steel), new Vector3(s * (Way + 2.4f), 0f, z), new Vector3(3.4f, 37f, 3f), 0.7f); Slab(of(steel), new Vector3(s * (Way - 1f), Roof + 1.6f, z), new Vector3(9f, 1.8f, 2.8f), 0.6f, Quaternion.Euler(0f, 0f, -s * 9f)); if (f == 0) for (int k = 0; k < 3; k++) of(lamp).Box(new Vector3(s * (Way + 2.4f), -9f + 9f * k, z - 1.7f), new Vector3(1f, 2.4f, 0.3f)); }
                    Slab(of(f == 0 ? hazard : steel), new Vector3(0f, Roof + 1.6f, z), new Vector3(2f * Way - 6f, 2f, 2.8f), 0.5f);
                }
                for (int k = 0; k < 11; k++) of(ice).Tube(new[] { new Vector3((k - 5f) * 5f, Roof + 1.2f, -10.6f), new Vector3((k - 5f) * 5f + 0.3f, Roof - 0.6f - 1.2f * Hash(k, 8646), -10.6f) }, new[] { 0.7f, 0f }, 7);
            });
            Portal(g);
        }

        void Terraces()
        {
            Material regolith = Finish.On(Solid(t => t.Rock * 0.44f, 0.08f, Surface.Sand, 23f), Finish.Kind.Asphalt, 0.05f), run = Finish.On(Solid(t => t.Rock * 0.33f, 0.07f, Surface.Sand, 12f), Finish.Kind.Concrete, 0.16f), wall = Finish.On(Solid(t => t.Rock * 0.6f, 0.09f, Surface.Sand, 13f), Finish.Kind.Concrete, 0.1f), under = Finish.On(Solid(t => t.Rock * 0.24f, 0.06f, Surface.Sand, 13f), Finish.Kind.Concrete, 0.1f), ice = Solid(t => Color.Lerp(t.Rock, new Color(0.74f, 0.86f, 1f), 0.5f) * 0.62f, 0.14f, Surface.Ice, 8f), cloud = Solid(t => Color.Lerp(t.Fog, Storm, 0.12f) * 1.05f, 0.35f);
            Material steel = Solid(t => t.Rock * 0.62f, 0.09f, Surface.Plate, 5f), dark = Solid(t => t.Rock * 0.24f, 0.06f, Surface.Plate, 4f), pale = Solid(t => t.Rock * 0.95f, 0.1f, Surface.Plate, 6f), coat = Solid(t => new Color(0.2f, 0.17f, 0.2f), 0.12f), coat2 = Solid(t => new Color(0.34f, 0.2f, 0.15f), 0.12f), green = Solid(t => new Color(0.14f, 0.24f, 0.16f), 0.12f);
            Material lit = Shine(t => Window * 0.95f), dim = Shine(t => Color.Lerp(t.Fog, Window, 0.22f)), lamp = Shine(t => Beacon * 1.4f);
            const float Period = Span / 5f, Storey = 8f;
            const int Cuts = 16, Floors = 6;
            // On the left the ground comes to an end: a broken lip, and then nothing until the cloud.
            Vector2[] Lip(int r) { float z = r * Tunnel.TwoPi / Cuts; return new[] { new Vector2(-28.4f, Floor + 0.9f + 0.5f * Mathf.Sin(2f * z)), new Vector2(-30.6f + 0.7f * Mathf.Sin(3f * z), Floor - 1.4f), new Vector2(-31.6f, Floor - 9f), new Vector2(-34f + Mathf.Sin(z), Floor - 26f), new Vector2(-37f, Floor - 60f) }; }
            // On the right the decks go up: parapet, promenade, and the lit rooms back in the shade of the floor over them.
            Vector2[] Decks(int r)
            {
                var p = new List<Vector2>();
                for (int f = 0; f < Floors; f++)
                {
                    float x = Way + 1.2f + 2.6f * f, y = Floor + Storey * f;
                    p.Add(new Vector2(x, y + 0.2f)); p.Add(new Vector2(x, y + 2.6f)); p.Add(new Vector2(x + 0.5f, y + 2.6f)); p.Add(new Vector2(x + 0.6f, y + 1.6f)); p.Add(new Vector2(x + 5f, y + 1.6f)); p.Add(new Vector2(x + 5f, y + 2.6f)); p.Add(new Vector2(x + 5f, y + 6.4f)); p.Add(new Vector2(x + 2.4f, y + 7.4f));
                }
                p.Add(new Vector2(48f, Floor + Storey * Floors + 9f + 3f * Mathf.Sin(r * Tunnel.TwoPi / Cuts))); p.Add(new Vector2(90f, Floor + Storey * Floors + 20f));
                return p.ToArray();
            }
            bool Rooms(int r) => r % 4 != 0;
            // Windows by the room: a pier between, and here and there a household asleep.
            float[] flat = { -Way, -21f, -14f, -9.6f, -8.8f, 0f, 8.8f, 9.6f, 14f, 21f, Way };
            Loft("Terraces", Period, Cuts, r =>
            {
                var p = new List<Vector2>();
                Vector2[] l = Lip(r);
                for (int i = l.Length - 1; i >= 0; i--) p.Add(l[i]);
                foreach (float x in flat) p.Add(new Vector2(x, Floor));
                p.AddRange(Decks(r));
                return p.ToArray();
            }, new[] { regolith, run, wall, under, lit, dim, ice }, (r, e) =>
            {
                int k = e - 5;
                if (k < -1) return k < -3 ? 0 : 6;
                if (k < 0) return 6;
                if (k < flat.Length - 1) return k >= 3 && k <= 6 ? 1 : 0;
                k -= flat.Length;
                if (k < 0) return 2;
                int f = k / 8, b = k % 8;
                if (f >= Floors) return 0;
                return b == 5 ? (Rooms(r) ? (Hash(f * 7 + r / 4, 8650) > 0.34f ? 4 : 5) : 2) : b == 6 ? 3 : 2;
            }, 1f);
            // The storm's upper deck, a long way down, going the other way.
            Length[] sea = Loft("Storm Tops", Span / 2f, 14, r =>
            {
                var p = new Vector2[15];
                for (int i = 0; i < p.Length; i++) { float x = -230f + i * 14f, z = r * Tunnel.TwoPi / 14f; p[i] = new Vector2(x, -66f + 6f * Mathf.Sin(z + i * 0.9f) + 4f * Mathf.Sin(2f * z - i * 0.6f) + 3f * Mathf.Sin(3f * z + i * 1.7f)); }
                return p;
            }, new[] { cloud }, (r, e) => 0, 1f, -16f);
            foreach (Length l in sea) Smooth(l.Mesh);

            Transform edge = Node("Rim Rail", Vector3.zero);
            Dressed(edge, "Rim Rail", of =>
            {
                for (int k = 0; k < 6; k++) { float z = (k + 0.5f) * Period / 6f; Slab(of(dark), new Vector3(-Way - 0.4f, Floor + 0.4f, z), new Vector3(0.9f, 1.2f, 1.2f), 0.2f); of(steel).Beam(new Vector3(-Way - 0.4f, Floor + 0.8f, z), new Vector3(-Way - 1f, Floor + 3.2f, z), 0.22f); if (k % 3 == 1) of(lamp).Box(new Vector3(-Way - 1f, Floor + 3.4f, z), new Vector3(0.4f, 0.4f, 0.6f)); }
                for (int k = 0; k < 3; k++) of(steel).Beam(new Vector3(-Way - 0.6f - 0.18f * k, Floor + 1.6f + 0.7f * k, 0f), new Vector3(-Way - 0.6f - 0.18f * k, Floor + 1.6f + 0.7f * k, Period), 0.12f);
                for (int k = 0; k < 8; k++) for (int s = -1; s <= 1; s += 2) of(lamp).Box(new Vector3(s * 9.2f, Floor + 0.2f, (k + 0.5f) * Period / 8f), new Vector3(0.34f, 0.2f, 1.4f));
            });
            Strew(edge, Period);
            Guides(steel, dark, ice);
            Transform[] arch = { Arch(steel, pale, dark, lamp) };
            for (int i = 0; i < 3; i++) Astride(Pick(arch, i), (i + 0.7f) * Span / 3f);

            // The life on the decks: people at the parapets, their lines of washing, tubs of green under a lamp, stairs from one to the next.
            var life = new Transform[3];
            for (int n = 0; n < 3; n++)
            {
                int kind = n;
                life[n] = Model("Deck Life", of =>
                {
                    for (int f = 0; f < Floors - 1; f++)
                    {
                        float x = 2.6f * f, y = Floor + Storey * f + 1.6f;
                        for (int k = 0; k < 9; k++)
                        {
                            int seed = k + 11 * f + 70 * kind;
                            if (Hash(seed, 8651) > 0.62f) continue;
                            float z = -13f + 3f * k + 1.6f * Hash(seed, 8652), h = 1.5f + 0.4f * Hash(seed, 8653), at = x + 1.3f + 0.5f * Hash(seed, 8654);
                            Sculpt s = of(seed % 3 == 0 ? coat2 : coat);
                            s.Tube(new[] { new Vector3(at, y, z), new Vector3(at, y + h * 0.55f, z), new Vector3(at - 0.05f, y + h * 0.8f, z) }, new[] { 0.2f, 0.3f, 0.2f }, 6).Lump(new Vector3(at - 0.08f, y + h, z), new Vector3(0.17f, 0.2f, 0.17f), Quaternion.identity, 0f, 7, 5);
                            if (seed % 4 == 0) s.Beam(new Vector3(at - 0.1f, y + h * 0.8f, z), new Vector3(at - 0.9f, y + h * 1.05f, z + 0.3f), 0.14f);
                        }
                        if ((f + kind) % 3 == 0) { Slab(of(wall), new Vector3(x + 4f, y + 0.4f, 6f), new Vector3(1.4f, 0.9f, 7f), 0.2f); for (int k = 0; k < 7; k++) of(green).Lump(new Vector3(x + 4f, y + 1.3f + 0.3f * Hash(k, 8655), 3.2f + k), new Vector3(0.6f, 0.7f, 0.7f), Quaternion.identity, 0.24f, 7, 5); }
                        if ((f + kind) % 3 == 1) { of(steel).Beam(new Vector3(x + 1f, y + 3.4f, -10f), new Vector3(x + 1f, y + 3.2f, 0f), 0.08f); for (int k = 0; k < 5; k++) of(k % 2 == 0 ? coat2 : pale).Box(new Vector3(x + 1f, y + 2.5f, -8.8f + 1.9f * k), new Vector3(0.06f, 1.5f, 1.1f), Quaternion.Euler(7f * (Hash(k, 8656) - 0.5f), 0f, 0f)); }
                        if ((f + kind) % 3 == 2) Lattice(of(steel), new Vector3(x + 1.2f, y - 0.4f, -9f), new Vector3(x + 3.8f, y + Storey, -1f), 1.1f, 0.16f, 6);
                        of(lamp).Box(new Vector3(x + 2.8f, y + 5f, 8f - 5f * (f % 3)), new Vector3(0.4f, 0.3f, 1.2f));
                    }
                });
            }
            for (int i = 0; i < 3; i += 2) Lantern(life[i], new Vector3(6f, 2f, 0f), 44f, Window * 0.09f, 0f, 0f);
            for (int i = 0; i < 7; i++) { Transform t = Pick(life, i); t.localRotation = Quaternion.identity; Aim(Stream(t, new Vector3(Way + 1.2f, 0f, Back + (i + 0.5f) * Span / 7f))); }
            // Lightning a long way under the lip.
            for (int i = 0; i < 4; i++) { Transform t = Node("Sheet Lightning", Vector3.zero); Lantern(t, Vector3.zero, 90f, Storm * 0.16f, 0.27f * i, 0.19f + 0.05f * i); Aim(Stream(t, new Vector3(-86f, -52f, Back + (i + 0.5f) * Span / 4f))); }
            Specks(60, Shine(t => Color.Lerp(t.Fog, Color.white, 0.45f)), new Vector3(0.05f, 0.05f, 0.4f), Vector3.zero, 17f, 1.1f, 8660);
        }

        /// <summary>The landmark of the Terraces: the storm from above, turning round a dark middle, and the rim going away round it.</summary>
        Transform Below()
        {
            Transform end = Node("The Storm Below", Vector3.zero);
            Material cloud = Ramp(t => t.Background * 0.7f, t => Color.Lerp(t.Background, t.Fog, 0.8f), t => Color.Lerp(t.Fog, Storm, 0.3f), t => Color.Lerp(t.Fog, Storm, 0.72f));
            const float Radius = 112f;
            Transform disc = Joint(end, new Vector3(-14f, -22f, 34f));
            disc.localScale = new Vector3(1f, 0.3f, 1f);
            Mesh sheet = Modelling.Sheet("storm", 110, 34, (i, j) => { float r = Mathf.Pow(j / 34f, 1.2f) * Radius; return Around(i / 110f * Tunnel.TwoPi, Mathf.Max(0.1f, r), 0f); }, Vector3.back);
            Modelling.Shade(disc, sheet, cloud, (v, n) =>
            {
                float r = new Vector2(v.x, v.y).magnitude, a = Mathf.Atan2(v.y, v.x), arm = 0.5f + 0.5f * Mathf.Sin(3f * a + 5.5f * Mathf.Log(1f + r / 9f)), torn = Modelling.Noise(new Vector3(v.x * 0.06f, v.y * 0.06f, 0f), 91f) + 0.6f * Modelling.Noise(new Vector3(v.x * 0.17f, v.y * 0.17f, 0f), 29f);
                // Out at its edge it is lost in the haze it stands in.
                float own = 0.03f + Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(8f, 26f, r)) * (0.24f + 0.55f * arm * Mathf.Exp(-r / 70f) + 0.3f * torn);
                return Mathf.Lerp(0.36f, own, Mathf.InverseLerp(Radius, Radius * 0.62f, r));
            });
            Material[] land = Tones(6, t => t.Background * 0.8f, t => Color.Lerp(t.Rock, Color.white, 0.08f) * 0.95f);
            Material lit = Distant(t => Window * 1.02f);
            // The rim itself swings round from the right and off behind, a bead of light at every tower on it.
            Vector3 Rim(float u) => new Vector3(Mathf.Lerp(86f, -96f, u), Mathf.Lerp(4f, 11f, u) - 13f * Mathf.Sin(u * Mathf.PI), Mathf.Lerp(-8f, 40f, Mathf.Sin(u * Mathf.PI * 0.5f)));
            Shape(end, "rim", land, s =>
            {
                for (int i = 0; i < 44; i++) { float u = i / 43f, k = Mathf.Lerp(1.5f, 0.5f, u); Vector3 p = Rim(u); s.Lump(p + new Vector3(0f, -7f * k, 0f), new Vector3(5.6f * k, (7f + 2.4f * Hash(i, 8670)) * k, 5f * k), Quaternion.Euler(0f, 0f, 24f * (Hash(i, 8671) - 0.5f)), 0.14f, 10, 7); if (i % 3 == 0) { s.Beam(p, p + Vector3.up * 9f * k, 0.9f * k); Slab(s, p + Vector3.up * 9f * k, new Vector3(4f, 1.6f, 3f) * k, 0.3f * k); } }
            });
            Dressed(end, "Rim Lights", of => { for (int i = 0; i < 44; i++) { float u = i / 43f, k = Mathf.Lerp(1.5f, 0.5f, u); Vector3 p = Rim(u) + Vector3.back * 6f * k; if (i % 3 == 0) of(lit).Box(p + Vector3.up * 10.6f * k, new Vector3(1.8f, 1f, 0.4f) * k); else for (int q = 0; q < 2; q++) of(lit).Box(p + new Vector3(3f * (Hash(i, 8672 + q) - 0.5f), -3f - 3f * q, 0f) * k, new Vector3(1.1f, 0.6f, 0.3f) * k); } });
            return end;
        }

        // ---------------------------------------------------------------- the Storm Gate

        /// <summary>The inner lock: a bulkhead between moon and storm, its shutter hauled up into its housing.</summary>
        void Lock()
        {
            Material core = Solid(t => t.Rock * 0.2f, 0.06f, Surface.Plate, 5f), clad = Solid(t => new Color(0.23f, 0.28f, 0.33f), 0.09f, Surface.Plate, 10f), pale = Solid(t => new Color(0.32f, 0.37f, 0.42f), 0.1f, Surface.Plate, 10f), hazard = Solid(t => new Color(0.52f, 0.4f, 0.13f), 0.1f, Surface.Hazard, 3.4f), bright = Solid(t => new Color(0.5f, 0.54f, 0.58f) * 0.85f, 0.1f, Surface.Plate, 6f), lamp = Shine(t => Beacon * 1.4f);
            Transform g = Node("Inner Lock", Vector3.zero);
            Mass(g, new[] { core }, (a, u) => Slot(a) + 0.4f, -6f, 14f, 100f, 74f, 60f, 0f, (a, r, side) => 0, 60);
            Dressed(g, "Lock Works", of =>
            {
                Cladding(of(clad), of(pale), a => Square(a, Way + 7f, Roof + 6f, 4f), 96f, 68f, 56f, -6.4f, 14f, 9f, 8680);
                Slab(of(hazard), new Vector3(0f, Roof + 2.4f, -9f), new Vector3(2f * Way + 12f, 4f, 5f), 1f); Slab(of(pale), new Vector3(0f, Roof + 14f, -9f), new Vector3(2f * Way + 18f, 17f, 7f), 2f);
                for (int k = 0; k < 9; k++) Slab(of(clad), new Vector3((k - 4f) * 7f, Roof + 14f, -13f), new Vector3(3f, 15f, 2.6f), 0.7f);
                for (int s = -1; s <= 1; s += 2)
                {
                    // Guide columns, and the screws the shutter goes up and down on.
                    Slab(of(pale), new Vector3(s * (Way + 5.6f), 0f, -9f), new Vector3(8f, 42f, 7f), 1.4f); of(bright).Rod(new Vector3(s * (Way + 5f), Floor, -14.4f), new Vector3(s * (Way + 5f), 40f, -14.4f), 1.4f, 14);
                    for (int k = 0; k < 14; k++) of(core).Hoop(new Vector3(s * (Way + 5f), -15f + 4f * k, -14.4f), Vector3.right, Vector3.forward, 1.5f, 0.3f, 16, 5);
                    for (int k = 0; k < 3; k++) of(lamp).Box(new Vector3(s * (Way + 9f), -9f + 9f * k, -12.8f), new Vector3(1f, 3f, 0.3f)); Slab(of(clad), new Vector3(s * (Way + 5.6f), 43f, -11f), new Vector3(11f, 9f, 11f), 2f);
                }
            });
            Portal(g);
        }

        void Approach()
        {
            Material floor = Solid(t => t.Rock * 0.4f, 0.08f, Surface.Plate, 14f), run = Solid(t => t.Rock * 0.28f, 0.07f, Surface.Plate, 9f), armour = Solid(t => t.Rock * 0.55f, 0.09f, Surface.Plate, 13f), dark = Solid(t => t.Rock * 0.22f, 0.06f, Surface.Plate, 5f), pale = Solid(t => t.Rock * 0.86f, 0.1f, Surface.Plate, 7f), steel = Solid(t => t.Rock * 0.62f, 0.09f, Surface.Plate, 5f), ice = Solid(t => Color.Lerp(t.Rock, new Color(0.78f, 0.92f, 1f), 0.5f) * 0.6f, 0.14f, Surface.Ice, 7f), hazard = Solid(t => new Color(0.5f, 0.4f, 0.14f), 0.1f, Surface.Hazard, 2.4f);
            Material lamp = Shine(t => Beacon * 1.2f), cold = Shine(t => Storm * 0.9f);
            const float Period = Span / 6f;
            // Armour leaning in over the run on both hands, stepped, a shadowed gallery half way up it.
            Vector2[] Wall(int s) => new[] { new Vector2(s * (Way + 0.6f), Floor + 0.8f), new Vector2(s * (Way + 5f), Floor + 3f), new Vector2(s * (Way + 7.6f), -4f), new Vector2(s * (Way + 11f), -3f), new Vector2(s * (Way + 11.4f), 3f), new Vector2(s * (Way + 7f), 4f), new Vector2(s * (Way + 6.4f), 24f), new Vector2(s * (Way + 2f), 33f), new Vector2(s * (Way + 20f), 48f), new Vector2(s * 110f, 52f) };
            Ground("Approach", Period, 4, r => Wall(-1), r => Wall(1), new[] { floor, run, armour, dark }, k => k == 3 || k == 4 || k == 5 ? 3 : 2);
            Guides(steel, dark, ice);
            Transform[] arch = { Arch(steel, pale, dark, lamp) };
            for (int i = 0; i < 4; i++) Astride(Pick(arch, i), (i + 0.5f) * Span / 4f);

            // Buttresses, with the storm anchors that hold the whole of it down: links as thick as the ship, iced where they do not move.
            Transform[] stays =
            {
                Model("Buttress", of =>
                {
                    Slab(of(armour), new Vector3(6f, 0f, 0f), new Vector3(8f, 38f, 6f), 1.4f); Slab(of(pale), new Vector3(4.4f, -13f, 0f), new Vector3(8f, 9f, 8f), 1.4f); Slab(of(pale), new Vector3(3.6f, 24f, 0f), new Vector3(9f, 7f, 8f), 1.6f); Slab(of(dark), new Vector3(1.8f, 4f, 0f), new Vector3(1.2f, 20f, 3f), 0.4f);
                    of(steel).Rod(new Vector3(2.6f, 22f, -5f), new Vector3(2.6f, 22f, 5f), 2f, 14); for (int k = 0; k < 3; k++) of(cold).Box(new Vector3(1.1f, -2f + 5f * k, 0f), new Vector3(0.2f, 2.6f, 0.5f));
                    for (int k = 0; k < 5; k++) of(ice).Tube(new[] { new Vector3(0.4f + 1.4f * k, 20.8f, -3.4f + 0.4f * k), new Vector3(0.5f + 1.4f * k, 18.6f - 2f * Hash(k, 8690), -3.4f + 0.4f * k) }, new[] { 0.6f, 0f }, 7);
                }),
                Model("Battery", of =>
                {
                    // A quad mount in its ring of armour, laid out past the gate.
                    of(armour).Lathe(new[] { new Vector2(7f, -2f), new Vector2(7f, 0.6f), new Vector2(6f, 1.4f), new Vector2(5.4f, 1.2f), new Vector2(5.4f, 0f), new Vector2(0f, 0f) }, 22, new Vector3(7.4f, 4.6f, 0f), Quaternion.identity); Slab(of(pale), new Vector3(7.4f, 7f, -0.6f), new Vector3(5f, 4f, 6.4f), 1f);
                    for (int k = 0; k < 4; k++) { Vector3 b = new Vector3(6.2f + 2.4f * (k % 2), 6.4f + 1.5f * (k / 2), 2f); of(steel).Tube(new[] { b, b + new Vector3(0f, 1.4f, 5f), b + new Vector3(0f, 1.5f, 5.2f), b + new Vector3(0f, 2.7f, 9.6f) }, new[] { 0.6f, 0.56f, 0.36f, 0.3f }, 9); }
                    Slab(of(dark), new Vector3(7.4f, 1.4f, 0f), new Vector3(8f, 4f, 8f), 1.2f); for (int e = -1; e <= 1; e += 2) Slab(of(hazard), new Vector3(3f, 3f, e * 6.4f), new Vector3(3f, 1.4f, 1.4f), 0.3f); of(lamp).Box(new Vector3(4.8f, 7.6f, -2f), new Vector3(0.2f, 0.4f, 1.4f));
                })
            };
            for (int i = 0; i < 24; i++) Beside(Pick(stays, i), i % 2 == i / 2 % 2 ? 1f : -1f, 0f, Way + 1.6f, (i + 0.4f) * Span / 24f);
            for (int s = -1; s <= 1; s += 2)
            {
                Transform chain = Node("Storm Anchor", Vector3.zero);
                Dressed(chain, "Storm Anchor", of =>
                {
                    const int Links = 8;
                    for (int k = 0; k < Links; k++)
                    {
                        float z = (k + 0.5f) * Period / Links, half = Period / Links * 0.82f;
                        Vector3 side = k % 2 == 0 ? Vector3.right : Vector3.up, c = new Vector3(s * (Way + 2.6f), 26.5f, z);
                        for (int e = -1; e <= 1; e += 2) { of(steel).Beam(c + side * e * 1.2f + Vector3.back * half * 0.6f, c + side * e * 1.2f + Vector3.forward * half * 0.6f, 0.8f); of(steel).Beam(c + side * e * 1.2f + Vector3.forward * half * 0.6f, c + Vector3.forward * half, 0.8f).Beam(c + side * e * 1.2f + Vector3.back * half * 0.6f, c + Vector3.back * half, 0.8f); }
                        if (k % 2 == 0) of(ice).Lump(c + Vector3.up * 0.7f, new Vector3(1.5f, 0.5f, 1.6f), Quaternion.identity, 0.16f, 8, 5);
                    }
                    for (int k = 0; k < 6; k++) of(k % 3 == 0 ? hazard : dark).Box(new Vector3(s * 9.2f, Floor + 0.1f, (k + 0.5f) * Period / 6f), new Vector3(0.6f, 0.3f, 3f));
                });
                Strew(chain, Period);
            }
            // Sleet, driven at you the length of the way.
            Specks(170, Shine(t => Color.Lerp(t.Fog, Storm, 0.7f)), new Vector3(0.045f, 0.045f, 1.3f), Vector3.zero, 24f, 1.45f, 8700);
        }

        /// <summary>The landmark of the last stretch: the gate, two leaves as high as the moon's wall, shut; the storm shows only round them.</summary>
        Transform Leaves()
        {
            Transform end = Node("The Storm Gate", Vector3.zero);
            // Teal and close in tone, so that crimson stands off it.
            Material[] leaf = Tones(6, t => Color.Lerp(t.Background, t.Fog, 0.22f), t => Color.Lerp(t.Fog, t.Rock, 0.6f)), frame = Tones(6, t => t.Background * 0.85f, t => Color.Lerp(t.Rock, t.Accent, 0.22f));
            Material seam = Distant(t => Color.Lerp(t.Fog, Storm, 0.62f));
            const float High = 46f, Wide = 44f;
            float Arc(float y) => Wide * Mathf.Sqrt(Mathf.Clamp01(1f - Mathf.Pow(Mathf.Max(0f, y - 6f) / (High - 6f), 2.4f)));
            Dressed(end, "Storm Light", of => { for (int k = 0; k < 32; k++) { float y = -45f + 3f * k; if (Arc(y) > 0.5f) of(seam).Box(new Vector3(0f, y, 16f), new Vector3(2f * Arc(y) + 5f, 3.1f, 0.4f)); } });
            Shape(end, "gate leaves", leaf, s =>
            {
                for (int e = -1; e <= 1; e += 2)
                {
                    // Built up of courses, each a little proud of the last, with uprights over them and the hub of its lock.
                    for (int k = 0; k < 10; k++) { float y = -39f + 8.4f * k, w = Arc(y + 4f) - 1.6f; if (w > 3f) Slab(s, new Vector3(e * (0.9f + w * 0.5f), y, 12f - 0.35f * (k % 2)), new Vector3(w, 8.2f, 5f), 1f); }
                    for (int k = 0; k < 4; k++) { float x = 7f + 10f * k, top = 4f + (High - 9f) * Mathf.Pow(1f - Mathf.Pow(x / Wide, 2f), 0.42f); Slab(s, new Vector3(e * x, (top - 44f) * 0.5f, 8.6f), new Vector3(2.6f, top + 44f, 3f), 0.7f); }
                    for (int k = 0; k < 3; k++) Slab(s, new Vector3(e * 21f, -24f + 19f * k, 8f), new Vector3(36f, 3f, 3f), 0.7f);
                }
            }, 0.12f);
            Shape(end, "gate frame", frame, s =>
            {
                for (int i = 0; i < 17; i++)
                {
                    float a = Mathf.PI * i / 16f;
                    Slab(s, new Vector3(Mathf.Cos(a) * (Wide + 9f), 6f + Mathf.Sin(a) * (High + 3f), 8f), new Vector3(12f, 11f, 14f), 2f, Quaternion.Euler(0f, 0f, Mathf.Atan2(Mathf.Sin(a) * (High + 3f), Mathf.Cos(a) * (Wide + 9f)) * Mathf.Rad2Deg));
                }
                for (int e = -1; e <= 1; e += 2)
                {
                    for (int k = 0; k < 6; k++) Slab(s, new Vector3(e * (Wide + 9f), -42f + 8.6f * k, 8f), new Vector3(12f, 8.4f, 14f), 1.8f);
                    // Towers either side, and the arms that shut it.
                    for (int k = 0; k < 3; k++) Slab(s, new Vector3(e * (Wide + 27f + 13f * k), -14f + 6f * k, 14f + 4f * k), new Vector3(16f, 100f - 6f * k, 14f), 2.6f);
                    s.Tube(new[] { new Vector3(e * (Wide + 24f), 12f, 2f), new Vector3(e * 34f, 2f, 3f) }, new[] { 3.4f, 2.2f }, 12); s.Tube(new[] { new Vector3(e * (Wide + 24f), -18f, 2f), new Vector3(e * 34f, -8f, 3f) }, new[] { 3.4f, 2.2f }, 12); Slab(s, new Vector3(e * 32f, -3f, 4f), new Vector3(8f, 18f, 5f), 1.6f);
                }
                Slab(s, new Vector3(0f, -46f, 4f), new Vector3(260f, 14f, 26f), 3f);
            }, 0.08f);
            Material warn = Distant(t => Beacon * 0.95f);
            Dressed(end, "Gate Lamps", of => { for (int e = -1; e <= 1; e += 2) for (int k = 0; k < 4; k++) of(warn).Box(new Vector3(e * (Wide + 9f), -34f + 17f * k, 0.6f), new Vector3(2.4f, 1.6f, 0.4f)); });
            seamLight = Lit(end, new Vector3(0f, 34f, 18f), 150f, 80f, Color.white, 1f);
            return end;
        }
    }
}
