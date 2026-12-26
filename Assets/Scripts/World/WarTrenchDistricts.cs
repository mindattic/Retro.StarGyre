using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Stage 12's three districts (RSG-T252). The Revetment is the trench as it was dug. A mine has gone up under the cross wall at
    /// its end, and through the breach the walls are gone: the Craters, shelled earth, bent frames and fires, with a dreadnought
    /// down across the skyline. Beyond them an armoured lock lets into the Steel Line, the enemy's own works, in blown sleet.
    /// </summary>
    public sealed partial class WarTrench
    {
        const float SetBack = 4.4f;     // the steel stands this much farther out here: stage 12 hangs its own batteries before it

        District[] Course() => Settle(
            new District
            {
                Name = "The Revetment", From = 0f,
                Build = () => { Paint(); Shelled(); Smoke(); }, Mark = () => End(true)
            },
            new District
            {
                Name = "The Craters", From = 0.3f,
                Look = t =>
                {
                    t.Rock = new Color(0.42f, 0.36f, 0.35f); t.Accent = new Color(1f, 0.5f, 0.2f);
                    t.Fog = new Color(0.23f, 0.12f, 0.09f); t.Background = new Color(0.075f, 0.045f, 0.055f);
                    t.FogStart = 30f; t.FogEnd = 158f;
                },
                Air = new Surrounds.Place { Banks = 44, Thick = 0.36f, Size = 34f, Tint = 0.3f, From = 190f, To = 350f },
                Gate = Breach, Build = Craters, Mark = Dreadnought
            },
            new District
            {
                Name = "The Steel Line", From = 0.62f,
                Look = t =>
                {
                    t.Rock = new Color(0.44f, 0.48f, 0.54f); t.Accent = new Color(0.66f, 0.88f, 1f);
                    t.Fog = new Color(0.1f, 0.135f, 0.175f); t.Background = new Color(0.04f, 0.056f, 0.085f);
                    t.FogStart = 36f; t.FogEnd = 165f;
                },
                Air = new Surrounds.Place { Banks = 18, Thick = 0.18f, Size = 24f, From = 230f, To = 310f },
                Gate = Lock, Build = SteelLine, Mark = () => End(false)
            });

        sealed class Fire { public Item It; public MeshRenderer Glow, Heart; public MeshRenderer[] Puffs; public float Seed, Size; }
        sealed class Lamp2 { public Item It; public Transform Turn; public MeshRenderer Beam; public float Seed, Side; }
        readonly List<Fire> fires = new List<Fire>();
        readonly List<Lamp2> lights = new List<Lamp2>();
        readonly List<MeshRenderer> hullFires = new List<MeshRenderer>();
        static readonly float[] hullLight = { 0.34f, 0.8f, 0.3f, 0.3f, 0.3f };       // behind her, in the break, along her decks, and the whole sky beyond
        Material puff, blaze;

        /// <summary>A gate's body: its outline cut square, higher than the walls that run up to it.</summary>
        void Across(Transform on, Material[] mats, System.Func<float, float, float> inner, float near, float far, float high, float ragged, float rough, System.Func<float, float, int, int> tone)
        {
            Mesh[] made = Bore(inner, a =>
            {
                float c = Mathf.Max(0.02f, Mathf.Abs(Mathf.Cos(a))), s = Mathf.Sin(a), top = high - ragged * Hash(Mathf.RoundToInt(a * 9f), 610);
                return Mathf.Min(62f / c, (s > 0f ? top : 27f) / Mathf.Max(0.02f, Mathf.Abs(s)));
            }, near, far, 56, rough, mats.Length, tone);
            for (int i = 0; i < made.Length; i++) if (made[i] != null) MeshKit.Child(on, "Wall", made[i], mats[i], Vector3.zero, Vector3.zero);
        }

        // ---------------------------------------------------------------- the breach

        async void Breach()
        {
            Transform g = Node("Breach", Vector3.zero);
            // Coursed stone, burnt round the hole that was blown in it, with the rubble core showing in the thickness.
            Across(g, new[] { earth, block[0], stone[0], stone[1] }, (a, u) => 14.3f + 3.8f * Hash(Mathf.RoundToInt(a * 9f), 611) + 2.4f * Mathf.Abs(u - 0.4f), -8f, 8f, 31f, 7f, 0.7f, (a, r, face) =>
                face == 0 ? (Hash((int)(a * 9f), 612) > 0.5f ? 1 : 0) : r < 21f ? 0 : Hash((int)(a * 9f), (int)(r * 0.4f) + 613) > 0.78f ? 1 : Mathf.Cos(a) > 0f ? 3 : 2);
            var c = new Chisel(1f);
            // Buttresses either side, bars and beams torn out of it, and what fell.
            await Slices.Breath;
            foreach (float x in new[] { -39f, -27f, 27f, 39f })
                for (int k = 0; k < 4; k++) c.Panel(stone[x > 0f ? 1 : 0], x - 2f, -15f + k * 9.6f, -9f, 9.2f, 3.6f + 0.5f * (3 - k), 5f, 0.5f).Box(block[1], x, -15f + k * 9.6f, -10f + 0.4f * k, 4.6f, 9f, 3.6f - 0.6f * k);
            for (int i = 0; i < 22; i++)
            {
                await Slices.Breath;
                float a = i * Tunnel.TwoPi / 22f + 0.2f * Hash(i, 620), near = 14f + 1.6f * Hash(i, 621), z = Mathf.Lerp(-7f, 6f, Hash(i, 622)), off = 0.16f * (Hash(i, 623) - 0.5f);
                c.Bar(iron, Mathf.Cos(a) * 21f, Mathf.Sin(a) * 21f, z, Mathf.Cos(a + off) * near, Mathf.Sin(a + off) * near, z - 1.6f * Hash(i, 624), 0.2f);
            }
            for (int i = 0; i < 24; i++)
            {
                await Slices.Breath;
                float size = 0.8f + 2.1f * Hash(i, 625) * Hash(i, 626), x = 40f * (Hash(i, 627) - 0.5f), y = -19.4f + 0.02f * x * x;
                c.Of(i % 3 == 0 ? block[1] : stone[1]).Box(new Vector3(x, y, i % 2 == 0 ? -12f - 7f * Hash(i, 628) : 11f + 7f * Hash(i, 628)), new Vector3(size * 1.6f, size, size * 1.9f), Quaternion.Euler(60f * (Hash(i, 629) - 0.5f), 360f * Hash(i, 630), 40f * (Hash(i, 631) - 0.5f)));
            }
            c.Bar(wood, -21f, -15f, -11f, -15.5f, 7f, -10f, 0.9f).Bar(wood, 23f, -17f, -11.5f, 16.5f, 5f, -9.6f, 0.9f).Bar(iron, 26f, 12f, -10f, 15f, 15f, -9.5f, 0.6f);
            c.On(g);
            await Slices.Breath;
            Portal(g);
        }

        // ---------------------------------------------------------------- the Craters

        // The torn bank, foot to lip and out over the field beyond.
        static readonly Vector2[] Bank =
        {
            new Vector2(15.8f, -20.4f), new Vector2(17.4f, -15.5f), new Vector2(18.8f, -11f), new Vector2(20f, -6f), new Vector2(21.2f, -1f), new Vector2(23.4f, 4f), new Vector2(27.5f, 8f),
            new Vector2(33f, 9.6f), new Vector2(41f, 7f), new Vector2(54f, 9f), new Vector2(76f, 5f)
        };

        async void Craters()
        {
            Paint();
            puff = Look.Cloud(Color.white, false);
            blaze = Look.Halo(Color.white, 1f);
            const int rows = 44;
            float step = Period / rows;
            for (int s = -1; s <= 1; s += 2)
            {
                await Slices.Breath;
                float side = s;
                int salt = s + 640;
                Loft("Bank", Period, rows, r =>
                {
                    float z = r * step, u = z / Period * Tunnel.TwoPi, bite = 0f;
                    // Shell holes in the lip: the bank drops and draws back.
                    foreach (float at in side > 0f ? new[] { 20f, 71f } : new[] { 44f, 97f }) { float d = Mathf.Repeat(z - at + Period * 0.5f, Period) - Period * 0.5f; bite = Mathf.Max(bite, Mathf.Exp(-d * d / 60f)); }
                    var p = new Vector2[Bank.Length];
                    for (int k = 0; k < p.Length; k++)
                    {
                        float up = k / (p.Length - 1f), rough = 0.5f + 1.3f * up;
                        p[k] = new Vector2(side * (Bank[k].x + 1.5f * Hash(r * 13 + k, salt) * rough + 7f * bite * Ease(1f, 5f, k) + 1.4f * (1f + Mathf.Sin(u * 3f + side + k * 0.3f)) * Mathf.Min(1f, k * 0.3f)),
                            Bank[k].y + 2f * (Hash(r * 7 + k, salt + 1) - 0.5f) * rough - 11f * bite * Ease(4f, 7f, k));
                    }
                    return p;
                }, new[] { earth, mud, block[s < 0 ? 0 : 1] }, (r, e) => Hash(r * 3 + e, salt + 2) > 0.86f ? 2 : Hash(r + e * 5, salt + 3) > (e > 5 ? 0.65f : 0.4f) ? 1 : 0, side);
            }
            // The bottom of it: hole beside hole, water lying in the deepest.
            float Pit(float x, float z)
            {
                float all = 0f;
                for (int i = 0; i < 6; i++)
                {
                    float at = (i % 2 * 2 - 1) * (4f + 6f * Hash(i, 650)), dz = Mathf.Repeat(z - (i + 0.5f) * Period / 6f + Period * 0.5f, Period) - Period * 0.5f, way = Mathf.Atan2(dz, x - at), d = new Vector2(x - at, dz).magnitude / ((6f + 3f * Hash(i, 651)) * (1f + 0.16f * Mathf.Sin(way * 3f + i) + 0.11f * Mathf.Sin(way * 5f - i * 2f)));
                    all += d < 1f ? -3.4f * (1f - d * d) : d < 1.5f ? 1.1f * (1.5f - d) * 2f : 0f;
                }
                return all;
            }
            await Slices.Breath;
            Loft("Ground", Period, 40, r =>
            {
                var p = new Vector2[14];
                for (int i = 0; i < 14; i++) { float x = (i - 6.5f) * 3.1f; p[i] = new Vector2(x, Mathf.Min(-17.2f, Floor - 0.9f + Pit(x, r * Period / 40f) + 0.6f * Hash(r, i + 652))); }
                return p;
            }, new[] { mud, earth }, (r, e) => Hash(r, e + 653) > 0.55f ? 0 : 1, 1f);
            Material water = Solid(t => t.Background * 0.3f, 0.05f);
            await Slices.Breath;
            Loft("Water", Period, 10, r => new[] { new Vector2(-15f, -22.1f), new Vector2(15f, -22.1f) }, new[] { water }, (r, e) => 0, 1f);

            await Slices.Breath;
            for (int s = -1; s <= 1; s += 2)
                for (int b = 0; b < Bays; b++)
                {
                    int k = (b + (s > 0 ? 0 : 2)) % 5;
                    if (k == 0) Stand("Hull Frames", s, b, Frames);
                    else if (k == 1 || k == 3) Stand("Stub Wall", s, b, Stub);
                    else if (k == 2) Stand("Snapped Mast", s, b, Mast);
                    else Stand("Crater Rubble", s, b, Fallen);
                    if (k == 1 || k == 4) Burning(s, b);
                }
            for (int i = 0; i < 12; i++)
            {
                await Slices.Breath;
                Transform t = Part(transform, "Smoke", Look.CloudCard(i), puff, Vector3.zero, Vector3.zero, new Vector3(13f + 7f * Hash(i, 655), 3f + 2f * Hash(i, 656), 1f));
                now.Smoke.Add(new KeyValuePair<Item, MeshRenderer>(Stream(t, new Vector3((Hash(i, 657) - 0.5f) * 34f, -17f + 2f * Hash(i, 658), Back + (i + 0.5f) * Span / 12f), default, 0.95f), t.GetComponent<MeshRenderer>()));
            }
        }

        void Fallen(Chisel c, Transform root)
        {
            int i = c.Side;
            for (int k = 0; k < 26; k++)
            {
                float far = Mathf.Lerp(16.5f, 30f, Hash(k, 660)), size = Mathf.Lerp(0.6f, 2.3f, Hash(k, 661) * Hash(k, 662)), y = Mathf.Lerp(-18.6f, 8f, Mathf.InverseLerp(16.5f, 28f, far));
                Vector3 at = c.At(far + (y > -14f && y < 14f ? 2.4f : 0f), y, Mathf.Lerp(-10f, 10f, Hash(k, 663)));
                Quaternion q = Quaternion.Euler(360f * Hash(k, 664), 360f * Hash(k, 665), 0f);
                if (k % 3 == 0) c.Of(stone[i]).Box(at, new Vector3(size * 1.6f, size * 0.8f, size * 2.1f), q);
                else c.Of(block[i]).Lump(at, new Vector3(size, size * 0.75f, size * 1.1f), q, 0.22f, 7, 5);
            }
            Wire(c, 27f, 10f, -9f, 9f);
        }

        /// <summary>A stretch of the old wall still on its feet, or nearly.</summary>
        void Stub(Chisel c, Transform root)
        {
            Fallen(c, root);
            int i = c.Side;
            for (int k = 0; k < 4; k++)
            {
                float z = -7f + k * 4.5f, high = 9f + 10f * Hash(k, 670), lean = 7f + 9f * Hash(k, 671);
                c.Box(k % 2 == 0 ? stone[i] : block[i], 21.8f + 0.09f * high, -17f + high * 0.5f, z, 2.2f, high, 4f, lean);
                // Its courses, and its broken top.
                for (float y = 2.2f; y < high; y += 2.4f) c.Box(iron, 20.7f + 0.09f * high + (y - high * 0.5f) * Mathf.Tan(lean * Mathf.Deg2Rad), -17f + y, z, 0.24f, 0.16f, 4.1f, lean);
                c.Box(block[i], 22.4f + 0.2f * high, -16.6f + high, z + 0.7f, 1.8f, 1.7f, 1.7f, lean + 20f, 30f).Bar(iron, 22f + 0.2f * high, -17.4f + high, z - 1f, 21.4f + 0.24f * high, -13.6f + high, z - 1.6f, 0.18f);
            }
            for (int k = 0; k < 3; k++) c.Bar(wood, 18f + k, -18.5f, -6f + k * 5f, 24f, -3f + 2f * k, -3f + k * 4f, 0.6f);
        }

        /// <summary>The frames of a ship that came down here: bent ribs with the stringers still on them and a few plates.</summary>
        void Frames(Chisel c, Transform root)
        {
            int i = c.Side;
            const int ribs = 6, along = 9;
            var at = new Vector3[ribs, along];
            for (int n = 0; n < ribs; n++)
            {
                var p = new Vector3[along];
                var r = new float[along];
                float bent = 2.5f * (Hash(n, 680) - 0.3f), tall = n == 1 || n == 4 ? 0.72f : 1f;
                for (int k = 0; k < along; k++)
                {
                    float u = k / (along - 1f) * tall, a = Mathf.Lerp(-1.25f, 1.45f, u);
                    // An arc whose hollow side is toward the lane, leaning with the wreck.
                    p[k] = at[n, k] = new Vector3(c.S * (12.8f + 9f * Mathf.Cos(a) + 0.4f * bent * u), -5f + 17f * Mathf.Sin(a), -9f + n * 3.5f + bent * u * u + 3f * u);
                    r[k] = 0.62f - 0.3f * u;
                }
                c.Of(iron).Tube(p, r, 6, 0.55f);
            }
            for (int k = 1; k < along - 1; k++)
                for (int n = 0; n + 1 < ribs; n++)
                {
                    if (Hash(n * 5 + k, 681) < 0.24f) continue;
                    c.Of(iron).Beam(at[n, k], at[n + 1, k], 0.24f);
                    if (Hash(n * 7 + k, 682) < 0.52f) continue;
                    // Plate still riveted across from rib to rib, on the outer side.
                    Vector3 a = at[n, k], b = at[n + 1, k], d = at[n + 1, k + 1], e = at[n, k + 1], off = new Vector3(c.S * 0.5f, 0f, 0f);
                    c.Of(k % 2 == 0 ? plate[i] : dark[i]).Sheet(a + off, b + off, d + off, e + off);
                }
            for (int k = 0; k < 7; k++) c.Box(k % 2 == 0 ? plate[i] : dark[i], 18f + 1.7f * k, -18.4f + 1.2f * k, -8f + 2.6f * k, 3.4f, 0.24f, 2.8f, 40f * Hash(k, 683), 70f * Hash(k, 684), 24f * Hash(k, 685));
            c.Pipe(iron, 0.7f, new Vector3(19f, -17f, -8f), new Vector3(20f, -13f, -2f), new Vector3(20.5f, -13.6f, 5f), new Vector3(23f, -11f, 9f));
        }

        /// <summary>A signal mast shot through and folded over, its stays hanging.</summary>
        void Mast(Chisel c, Transform root)
        {
            Fallen(c, root);
            void Lattice(Vector3 a, Vector3 b, float w0, float w1, int bays)
            {
                for (int n = 0; n < bays; n++)
                    for (int k = 0; k < 4; k++)
                    {
                        Vector3 On(int corner, float u) { float w = Mathf.Lerp(w0, w1, u); return Vector3.Lerp(a, b, u) + new Vector3((corner == 0 || corner == 3 ? -1f : 1f) * w, 0f, (corner < 2 ? -1f : 1f) * w); }
                        float u0 = n / (float)bays, u1 = (n + 1f) / bays;
                        c.Of(iron).Beam(On(k, u0), On(k, u1), 0.26f).Beam(On(k, u0), On((k + 1) % 4, n % 2 == 0 ? u1 : u0), 0.14f);
                    }
            }
            Vector3 foot = c.At(26f, -4f, 0f), snap = c.At(25.4f, 17f, -1.5f), tip = c.At(31f, 7f, 9f);
            Lattice(foot, snap, 1.5f, 1f, 8); Lattice(snap, tip, 1f, 0.5f, 5);
            c.Of(iron).Beam(snap + new Vector3(-2.6f, -0.4f, 0f), snap + new Vector3(2.6f, 0.5f, 0f), 0.3f);
            c.Pipe(iron, 0.08f, new Vector3(25.4f, 16f, -1.5f), new Vector3(23.4f, 6f, -5f), new Vector3(21.8f, -4f, -9f)).Pipe(iron, 0.08f, new Vector3(25.4f, 16f, -1.5f), new Vector3(28f, 10f, -6f), new Vector3(33f, 9f, -10f));
        }

        /// <summary>Something still burning in the bank, and the smoke going up from it.</summary>
        void Burning(float side, int bay)
        {
            Transform t = Node("Fire", Vector3.zero);
            float size = 1f + 0.7f * Hash(bay, 690 + (int)side);
            var f = new Fire { Seed = Hash(bay, 691 + (int)side) * 9f, Size = size, Puffs = new MeshRenderer[5] };
            var at = new Vector3(side * 18.8f, -6.5f, -2f);
            f.Glow = Part(t, "Glow", Look.HaloCard, blaze, at, Vector3.zero, new Vector3(24f, 19f, 1f) * size).GetComponent<MeshRenderer>();
            f.Heart = Part(t, "Heart", Look.HaloCard, blaze, at + new Vector3(0f, 0f, -0.4f), Vector3.zero, new Vector3(6f, 8f, 1f) * size).GetComponent<MeshRenderer>();
            for (int k = 0; k < 5; k++) f.Puffs[k] = Part(t, "Smoke", Look.CloudCard(k), puff, at, Vector3.zero, Vector3.one).GetComponent<MeshRenderer>();
            f.It = Stream(t, new Vector3(0f, 0f, Back + (bay + 0.55f) * Bay));
            fires.Add(f);
        }

        /// <summary>The landmark of the Craters: a dreadnought down across the skyline with her back broken, both ends of her in the air.
        /// By the break her plating is gone, and the frames, the decks and the snapped keel stand out against the fires in her.</summary>
        Transform Dreadnought()
        {
            Transform end = Node("Fallen Dreadnought", Vector3.zero);
            const int tones = 7;
            var paint = new Material[tones];
            for (int i = 0; i < tones; i++)
            {
                float u = i / (tones - 1f);
                paint[i] = Distant(t => Color.Lerp(t.Background * 0.32f, Color.Lerp(t.Rock, t.Accent, 0.12f) * 0.56f, Mathf.Pow(u, 1.5f)));
            }
            Material black = Distant(t => t.Background * 0.22f), ember = Distant(t => Color.Lerp(t.Background, t.Accent, 0.42f) * 0.85f), lit = Distant(t => t.Accent * 1.3f);
            Sculpt steel = new Sculpt(), bones = new Sculpt(), core = new Sculpt(), fire = new Sculpt(), ports = new Sculpt();

            // One side of a section, deck to keel: how high and how far toward you, in halves of her depth and her beam.
            var section = new[]
            {
                new Vector2(1f, 0f), new Vector2(0.94f, 0.72f), new Vector2(0.62f, 0.86f), new Vector2(0.56f, 1f), new Vector2(0.02f, 1.04f), new Vector2(-0.06f, 0.9f), new Vector2(-0.55f, 0.66f), new Vector2(-0.9f, 0.26f), new Vector2(-1f, 0f)
            };
            Quaternion turned = Quaternion.Euler(0f, -21f, 0f);
            // s runs from the break outward, so the bow half goes off to the left and the after half to the right.
            Half(new Vector3(-6.5f, 3f, 0f), -1f, 19f, 58f); Half(new Vector3(6.5f, 4.5f, 0f), 1f, 13f, 47f);

            void Half(Vector3 o, float dir, float pitch, float length)
            {
                bool bow = dir < 0f;
                Quaternion q = turned * Quaternion.Euler(0f, 0f, dir * pitch);
                Vector3 P(float s, float y, float z) => o + q * new Vector3(dir * s, y, z);
                // Deep amidships; a long clipper bow with a ram, or a full stern.
                float Deep(float s) { float u = s / length; return 8.6f * (bow ? Mathf.Sqrt(Mathf.Max(0.004f, 1f - Mathf.Pow(u, 3.4f))) : 1f - 0.2f * Ease(0.6f, 1f, u)); }
                float Beam(float s) { float u = s / length; return 7.4f * (bow ? Mathf.Max(0.05f, 1f - Mathf.Pow(u, 2.1f)) : 1f - 0.25f * Ease(0.7f, 1f, u)); }
                // The forefoot rakes: she is longer at the deck than at the keel.
                Vector3 On(float s, int k, float swell = 1f, float side = -1f)
                {
                    Vector2 c = section[k];
                    float rake = bow ? 5f * (c.x + 0.2f) * Ease(0.6f, 1f, s / length) : 0f, lift = bow ? 2.4f * Ease(0.35f, 1f, s / length) * Mathf.Max(0f, c.x) : 0f;
                    return P(s + rake, c.x * Deep(s) * swell + lift, side * c.y * Beam(s) * swell);
                }
                const int stations = 26;
                float step = length / stations;
                for (int n = 0; n < stations; n++)
                {
                    float a = n * step, b = a + step - 0.14f, u = a / length;
                    for (int k = 0; k + 1 < section.Length; k++)
                    {
                        // Torn away by the break, less and less as you go from it, and never the armour belt first.
                        float torn = 1.25f - u * 3.4f - (k == 3 ? 0.25f : 0f);
                        if (Hash(n * 9 + k, bow ? 700 : 701) < torn) continue;
                        float proud = 1f + 0.012f * (Hash(n / 2, k + 702) > 0.5f ? 1f : 0f);
                        Vector3 p = On(a, k, proud), r = On(b, k + 1, proud);
                        steel.Face(p, On(b, k, proud), r, On(a, k + 1, proud), (p + r) * 0.5f - P((a + b) * 0.5f, 0f, 0f));
                        if (k == 0) steel.Face(On(a, 0), On(b, 0), On(b, 1, 1f, 1f), On(a, 1, 1f, 1f), q * Vector3.up);
                        if (u > 0.3f) core.Face(On(a, k, 0.97f), On(b + 0.14f, k, 0.97f), On(b + 0.14f, k + 1, 0.97f), On(a, k + 1, 0.97f), (p + r) * 0.5f - P((a + b) * 0.5f, 0f, 0f));
                    }
                    // Casemates along the belt, and a few scuttles with fire behind them.
                    if (u > 0.36f && n % 3 == 0 && Beam(a) > 3f) { Vector3 at = Vector3.Lerp(On(a, 3), On(a, 4), 0.35f); core.Box(at, new Vector3(1.9f, 1.3f, 0.7f), q); steel.Beam(at, at + q * new Vector3(dir * 1.8f, 0.3f, -2.4f), 0.4f); }
                    if (u > 0.3f && Hash(n, bow ? 703 : 704) > 0.55f) ports.Box(Vector3.Lerp(On(a, 1), On(a, 2), 0.6f), new Vector3(0.8f, 0.3f, 0.3f), q);
                }

                // Her frames, both sides of them, wherever the plating may be gone.
                for (int n = 0; n < 13; n++)
                {
                    float s = n * step * 0.75f, spread = 1f + (n < 3 ? 0.05f * (3 - n) : 0f), stop = n < 5 ? 0.35f + 0.65f * Hash(n, bow ? 705 : 706) : 1f;
                    for (int side = -1; side <= 1; side += 2)
                    {
                        // From the keel up: those nearest the break end short.
                        int last = section.Length - 1, many = Mathf.Max(4, Mathf.RoundToInt(last * stop)) + 1;
                        var p = new Vector3[many];
                        var r = new float[many];
                        for (int k = 0; k < many; k++) { p[k] = On(s + (n < 5 ? -0.12f * k * Hash(n, k + 707) : 0f), last - k, 0.95f * spread, side); r[k] = 0.42f; }
                        bones.Tube(p, r, 5);
                    }
                }
                foreach (int k in new[] { 2, 4, 6 }) bones.Beam(On(-1.5f - k * 0.3f, k, 0.95f), On(length * 0.36f, k, 0.95f), 0.34f);
                // Decks, broken off at different lengths, and what burns between them.
                for (int k = 0; k < 4; k++)
                {
                    float y = 5.6f - 3.7f * k, from = -2.6f * Hash(k, bow ? 708 : 709), to = length * 0.36f, wide = 5.6f - 0.7f * Mathf.Abs(k - 1);
                    steel.Box((P(from, y, 0f) + P(to, y, 0f)) * 0.5f, new Vector3(to - from, 0.45f, wide * 2f), q);
                    for (int n = 0; n < 5; n++) steel.Box(P(from + 1f + n * 3.6f, y - 1.8f, -wide * 0.5f), new Vector3(0.4f, 3.3f, 0.4f), q);
                }
                fire.Face(P(0.5f, -6.5f, 2.6f), P(length * 0.33f, -5f, 2.6f), P(length * 0.33f, 4.4f, 2.6f), P(0.5f, 5f, 2.6f), Vector3.back);
                // The keel, thicker than anything else in her: sprung upward on one side of the break and hanging on the other.
                Vector3[] spine = bow
                    ? new[] { P(length * 0.8f, -Deep(length * 0.8f), 0f), P(length * 0.3f, -8.7f, -0.4f), P(1f, -8.4f, -0.6f), P(-3f, -6.4f, -0.8f), P(-5.2f, -2.8f, -1f), P(-6f, -0.4f, -1f) }
                    : new[] { P(length * 0.9f, -7f, 0f), P(length * 0.3f, -8.7f, -0.4f), P(1f, -8.8f, -0.6f), P(-2.6f, -10f, -0.8f), P(-4.4f, -12.4f, -1f) };
                var thick = new float[spine.Length];
                for (int k = 0; k < thick.Length; k++) thick[k] = 1.15f;
                bones.Tube(spine, thick, 6);
                for (int k = 0; k < 4; k++) { Vector3 at = Vector3.Lerp(spine[spine.Length - 2], spine[spine.Length - 1], 0.4f + 0.2f * k); bones.Beam(at, at + q * new Vector3(-dir * (1f + Hash(k, 710)), 1.6f * (Hash(k, 711) - 0.3f), -0.4f), 0.3f); }

                if (bow)
                {
                    // Two triple turrets, stepped, each on its barbette; the after one's guns have dropped.
                    Turret(24f, 1.2f, 1.6f); Turret(34f, 0f, 9f);
                    steel.Tube(new[] { P(47f, Deep(47f) + 1.4f, 0f), P(47.4f, Deep(47f) + 7f, 0f) }, new[] { 0.24f, 0.08f }, 5);
                    return;
                }
                // The conning tower: three blocks of raked armour, one long slit in each, a director on top and one bent mast.
                Wedge(15.5f, 8.4f, 15f, 5.2f, 5.6f, 0.78f); Wedge(14.6f, 13.6f, 9.6f, 4.2f, 4.2f, 0.72f); Wedge(14.2f, 17.8f, 5.6f, 2.4f, 2.8f, 0.8f);
                steel.Box(P(14.2f, 21f, 0f), new Vector3(8.4f, 1f, 1.4f), q).Tube(new[] { P(15f, 20f, 0f), P(15.4f, 26f, 0f), P(17.6f, 29.6f, 0f) }, new[] { 0.42f, 0.3f, 0.1f }, 6);
                for (int k = 0; k < 2; k++) { float s = 26.5f + 5.4f * k; steel.Tube(new[] { P(s, 8f, 0f), P(s + 1f, 13.2f - k, 0f), P(s + 1.1f, 13.7f - k, 0f) }, new[] { 2.1f, 1.8f, 2.1f }, 10); }
                Turret(40f, 0f, -4f);
                // Her drives: three great bells, and the fins that carried them.
                for (int k = 0; k < 3; k++)
                {
                    float y = 4.6f - 4.6f * k;
                    steel.Tube(new[] { P(length - 1f, y, -0.6f), P(length + 1.4f, y, -0.6f), P(length + 2.2f, y, -0.6f), P(length + 5.4f, y, -0.6f) }, new[] { 2f, 1.5f, 1.6f, 2.5f }, 12);
                }
                steel.Face(P(length - 9f, 7f, 0f), P(length + 1f, 7f, 0f), P(length + 6f, 17f, 0f), P(length + 1f, 17f, 0f), new Vector3(0f, 0f, -1f));

                void Wedge(float s, float y, float along, float high, float deep, float top)
                {
                    Vector3 C(float x, float up, float z) { float w = Mathf.Lerp(1f, top, up); return P(s + x * along * 0.5f * w, y + up * high, z * deep * w); }
                    steel.Face(C(-1f, 0f, -1f), C(1f, 0f, -1f), C(1f, 1f, -1f), C(-1f, 1f, -1f), q * Vector3.back).Face(C(-1f, 1f, -1f), C(1f, 1f, -1f), C(1f, 1f, 1f), C(-1f, 1f, 1f), q * Vector3.up);
                    foreach (float x in new[] { -1f, 1f }) steel.Face(C(x, 0f, -1f), C(x, 0f, 1f), C(x, 1f, 1f), C(x, 1f, -1f), q * new Vector3(dir * x, 0f, 0f));
                    core.Face(C(-0.8f, 0.58f, -1.03f), C(0.8f, 0.58f, -1.03f), C(0.8f, 0.7f, -1.03f), C(-0.8f, 0.7f, -1.03f), q * Vector3.back);
                }
                void Turret(float s, float up, float elevate)
                {
                    float y = Deep(s) * 0.98f + up + (bow ? 2.4f * Ease(0.35f, 1f, s / length) : 0f);
                    steel.Tube(new[] { P(s, y - 1.5f, 0f), P(s, y + 0.5f, 0f) }, new[] { 2.8f, 2.8f }, 12);
                    Quaternion was = q;
                    Vector3 T(float x, float h, float z) => P(s + x, y + 0.5f + h, z);
                    // A low house, its face raked back.
                    steel.Face(T(3f, 0f, -2.6f), T(-3f, 0f, -2.6f), T(-2.6f, 2f, -2f), T(1.8f, 2f, -2f), was * Vector3.back).Face(T(3f, 0f, -2.6f), T(3f, 0f, 2.6f), T(1.8f, 2f, 2f), T(1.8f, 2f, -2f), was * new Vector3(dir, 0.6f, 0f)).Face(T(1.8f, 2f, -2f), T(-2.6f, 2f, -2f), T(-2.6f, 2f, 2f), T(1.8f, 2f, 2f), was * Vector3.up);
                    for (int k = -1; k <= 1; k++)
                    {
                        float e = (elevate + 2f * k) * Mathf.Deg2Rad, far = 9.4f;
                        steel.Tube(new[] { T(2.2f, 1f, k * 1.3f), T(2.2f + Mathf.Cos(e) * 4f, 1f + Mathf.Sin(e) * 4f, k * 1.3f), T(2.2f + Mathf.Cos(e) * far, 1f + Mathf.Sin(e) * far, k * 1.3f) }, new[] { 0.52f, 0.4f, 0.3f }, 7);
                    }
                }
            }

            // The furrow she lies in: thrown earth and pieces of her, low, so that the break stands clear.
            var earthworks = new Sculpt();
            for (int i = 0; i < 40; i++)
            {
                float x = 118f * (Hash(i, 720) - 0.5f), size = 2.5f + 4.5f * Hash(i, 721);
                earthworks.Lump(new Vector3(x, -19f + 0.05f * Mathf.Abs(x) - 2f * Hash(i, 722), -12f + 14f * Hash(i, 723)), new Vector3(size * 1.7f, size * 0.8f, size), Quaternion.Euler(0f, 360f * Hash(i, 724), 24f * (Hash(i, 725) - 0.5f)), 0.2f, 9, 5);
            }
            for (int i = 0; i < 9; i++)
            {
                var foot = new Vector3(70f * (Hash(i, 726) - 0.5f), -17f, -13f);
                bones.Beam(foot, foot + new Vector3(5f * (Hash(i, 727) - 0.5f), 4f + 4f * Hash(i, 728), 0f), 0.4f);
            }
            var sun = new Vector3(0.35f, 0.8f, -0.45f);
            Relief(end, steel.Done("dreadnought"), paint, sun, 0.08f);
            Relief(end, bones.Done("frames"), paint, sun, 0.22f);
            Relief(end, earthworks.Done("furrow"), paint, sun, 0.3f);
            MeshKit.Child(end, "Core", core.Done("core"), black, Vector3.zero, Vector3.zero);
            MeshKit.Child(end, "Embers", fire.Done("embers"), ember, Vector3.zero, Vector3.zero);
            MeshKit.Child(end, "Ports", ports.Done("ports"), lit, Vector3.zero, Vector3.zero);
            Material light = Look.Halo(Color.white, 1f);
            foreach (Vector4 f in new[] { new Vector4(0f, 6f, 46f, 40f), new Vector4(0f, -3f, 15f, 20f), new Vector4(-19f, 6f, 26f, 17f), new Vector4(24f, 12f, 26f, 18f), new Vector4(4f, 2f, 170f, 58f) })
                hullFires.Add(Part(end, "Fire", Look.HaloCard, light, new Vector3(f.x, f.y, hullFires.Count == 0 || hullFires.Count == 4 ? 11f : 1.5f), Vector3.zero, new Vector3(f.z, f.w, 1f)).GetComponent<MeshRenderer>());
            return end;
        }

        // ---------------------------------------------------------------- the lock and the Steel Line

        /// <summary>A bulkhead of armour across the way, with the lock's collars standing in it.</summary>
        async void Lock()
        {
            Transform g = Throat();
            g.name = "Lock";
            Across(g, new[] { deep, dark[0], plate[0], plate[1], trim[1] }, (a, u) => 15.6f, -2.6f, 9f, 33f, 0f, 0f, (a, r, face) =>
                face == 0 ? 0 : r < 20f ? 1 : Hash((int)(a * 9f), (int)(r * 0.3f) + 720) > 0.86f ? 4 : Hash((int)(a * 9f), (int)(r * 0.3f) + 721) > 0.6f ? 1 : Mathf.Cos(a) > 0f ? 3 : 2);
            var c = new Chisel(1f);
            // Ribs up its face, a walk along its head, guns on it, and a lamp at either hand.
            foreach (float x in new[] { -47f, -37f, -27f, 27f, 37f, 47f })
            {
                await Slices.Breath;
                int i = x > 0f ? 1 : 0;
                c.Box(plate[i], x, 3f, -4.6f, 2.6f, 60f, 3.4f).Box(trim[i], x, 3f, -6.5f, 1.2f, 58f, 0.6f);
                for (int k = 0; k < 7; k++) c.Box(iron, x, -21f + k * 8f, -6.4f, 3.2f, 0.8f, 1f);
            }
            c.Box(plate[1], 0f, 33.4f, 1f, 112f, 1.4f, 15f).Box(dark[1], 0f, 31.6f, -4f, 112f, 1.6f, 2.4f).Box(glow, 0f, 29.8f, -3.2f, 70f, 0.3f, 0.2f);
            await Slices.Breath;
            for (int k = 0; k < 13; k++) c.Panel(k % 2 == 0 ? plate[1] : trim[1], -50f + k * 8f, 35.4f, -4f, 3f, 5f, 4f, 0.4f);
            for (int s = -1; s <= 1; s += 2)
            {
                await Slices.Breath;
                c.Box(dark[1], s * 21f, 24f, -5f, 6.4f, 4.4f, 5f).Box(iron, s * 21f, 26.8f, -5.6f, 7.4f, 0.9f, 6f);
                for (int k = -1; k <= 1; k += 2) c.Of(iron).Tube(new[] { new Vector3(s * 21f + k * 1.2f, 24f, -7f), new Vector3(s * 20.4f + k * 1.2f, 23.4f, -13f) }, new[] { 0.5f, 0.42f }, 8);
            }
            c.On(g);
            await Slices.Breath;
            Portal(g);
        }

        async void SteelLine()
        {
            Paint();
            const int rows = 20;
            back = SetBack;
            const float wall = Steel + SetBack;
            for (int s = -1; s <= 1; s += 2)
            {
                await Slices.Breath;
                float side = s;
                Loft("Wall", Period, rows, r => new[]
                {
                    new Vector2(side * wall, Floor - 1f), new Vector2(side * wall, -4f), new Vector2(side * wall, 10f), new Vector2(side * wall, 23f), new Vector2(side * (wall + 12f), 23.5f)
                }, new[] { dark[s < 0 ? 0 : 1], deep }, (r, e) => Opens(side, r / 4) && r % 4 > 0 && r % 4 < 3 ? -1 : e == 0 ? 1 : 0, side);
                for (int b = 0; b < Bays; b++)
                {
                    int k = b % 5;
                    if (Opens(side, b)) Stand("Side Trench", side, b, SideTrench);
                    else if (k == 0 || k == 3) Stand("Battery", side, b, Battery);
                    else if (k == (s > 0 ? 1 : 2)) Stand("Hoist", side, b, Hoist);
                    else if (k == (s > 0 ? 4 : 1)) Stand("Gun Slits", side, b, Slits);
                    else Stand("Blast Door", side, b, BlastDoor);
                }
            }
            back = 0f;
            // The bed, broader than elsewhere, with rails let into it for the shell cars.
            var bed = new[]
            {
                new Vector2(-24.5f, -17.6f), new Vector2(-16.4f, -17.6f), new Vector2(-15.8f, Floor), new Vector2(-6.4f, Floor), new Vector2(-5.8f, -19.8f),
                new Vector2(5.8f, -19.8f), new Vector2(6.4f, Floor), new Vector2(15.8f, Floor), new Vector2(16.4f, -17.6f), new Vector2(24.5f, -17.6f)
            };
            await Slices.Breath;
            Loft("Bed", 22f, 4, r => bed, new[] { deep, dark[0], dark[1] }, (r, e) => e == 0 || e == 8 || e == 4 ? 0 : (r + e) % 2 == 0 ? 1 : 2, 1f);
            await Slices.Breath;
            Loft("Rail", 22f, 2, r => new[] { new Vector2(-3.4f, -19.5f), new Vector2(-2.9f, -19.5f), new Vector2(2.9f, -19.5f), new Vector2(3.4f, -19.5f) }, new[] { trim[1] }, (r, e) => e == 1 ? -1 : 0, 1f);

            await Slices.Breath;
            for (int i = 0; i < 3; i++) Walkway(Back + (i * 3 + 1.95f) * Bay, 17f + 2.5f * (i % 2));
            await Slices.Breath;
            for (int i = 0; i < 6; i++) Searchlight(i);
            Smoke();
            // Sleet, driving down the trench and a little across it.
            Material ice = Shine(t => Color.Lerp(t.Fog, t.Accent, 0.4f) * 0.9f);
            for (int i = 0; i < 90; i++)
            {
                await Slices.Breath;
                float r = Mathf.Lerp(12.5f, 24f, Hash(i, 730)), a = Hash(i, 731) * Tunnel.TwoPi;
                Stream("Sleet", MeshKit.Octa(1f, 1f, 1f), ice, Around(a, r, Back + (i + Hash(i, 732)) * Span / 90f), new Vector3(7f, -5f, 0f), new Vector3(0.035f, 0.035f, 1.1f + 1.3f * Hash(i, 733)), default, 1.7f + 0.7f * Hash(i, 734));
            }
        }

        /// <summary>A lattice walk from wall to wall, high over the lane.</summary>
        void Walkway(float z, float y)
        {
            Transform t = Node("Walkway", Vector3.zero);
            var c = new Chisel(1f);
            const float half = 24f;
            for (int n = 0; n < 12; n++)
            {
                float x0 = -half + n * half / 6f, x1 = x0 + half / 6f;
                for (int k = -1; k <= 1; k += 2)
                {
                    c.Bar(iron, x0, y, k * 1.7f, x1, y, k * 1.7f, 0.4f).Bar(iron, x0, y + 3f, k * 1.7f, x1, y + 3f, k * 1.7f, 0.3f);
                    c.Bar(iron, x0, n % 2 == 0 ? y : y + 3f, k * 1.7f, x1, n % 2 == 0 ? y + 3f : y, k * 1.7f, 0.22f).Bar(iron, x0, y, k * 1.7f, x0, y + 3f, k * 1.7f, 0.24f);
                }
                c.Box(dark[1], (x0 + x1) * 0.5f, y + 0.25f, 0f, x1 - x0 - 0.12f, 0.16f, 3.2f);
                if (n % 3 == 1) c.Box(glow, (x0 + x1) * 0.5f, y - 0.1f, -1.95f, 0.8f, 0.24f, 0.12f);
            }
            for (int s = -1; s <= 1; s += 2) c.Box(plate[s < 0 ? 0 : 1], s * 21.5f, y + 1.4f, 0f, 4f, 5f, 5f).Bar(iron, s * 23f, y - 6f, 0f, s * 16.6f, y, 0f, 0.7f);
            c.On(t);
            Aim(Stream(t, new Vector3(0f, 0f, z)));
        }

        /// <summary>A lamp on the parapet, its beam going slowly over the sky.</summary>
        void Searchlight(int i)
        {
            float side = i % 2 * 2f - 1f;
            Transform t = Node("Searchlight", Vector3.zero);
            var c = new Chisel(side);
            c.Box(dark[1], 27f, 24.6f, 0f, 3f, 2.4f, 3f).Bar(iron, 27f, 25f, -1.3f, 27f, 28f, -1.3f, 0.4f).Bar(iron, 27f, 25f, 1.3f, 27f, 28f, 1.3f, 0.4f);
            c.On(t);
            Transform turn = Joint(t, c.At(27f, 28f, 0f));
            Part(turn, "Drum", new Sculpt().Tube(new[] { new Vector3(0f, -1.1f, 0f), new Vector3(0f, 0.9f, 0f), new Vector3(0f, 1.2f, 0f) }, new[] { 0.9f, 1.3f, 1.45f }, 12).Done("drum"), iron, Vector3.zero, Vector3.zero, Vector3.one);
            Part(turn, "Lens", MeshKit.Prism(12, 1f, 1f), glow, new Vector3(0f, 1.2f, 0f), new Vector3(90f, 0f, 0f), new Vector3(1.2f, 1.2f, 0.2f));
            Transform beam = Part(turn, "Beam", Look.HaloCard, Look.Halo(Color.white, 1f), new Vector3(0f, 26f, 0f), Vector3.zero, new Vector3(5f, 62f, 1f));
            lights.Add(new Lamp2 { It = Aim(Stream(t, new Vector3(0f, 0f, Back + (i + 0.5f) * Span / 6f))), Turn = turn, Beam = beam.GetComponent<MeshRenderer>(), Seed = 0.37f * i, Side = side });
        }

        // ---------------------------------------------------------------- motion

        /// <summary>The fires, on the bank and in the wreck, and the lamps of the Steel Line.</summary>
        void Burn()
        {
            District craters = now.Run[1], steel = now.Run[2];
            Color flame = Color.Lerp(craters.Seen.Accent, new Color(1f, 0.3f, 0.08f), 0.35f), soot = Color.Lerp(craters.Seen.Background, craters.Seen.Fog, 0.45f);
            foreach (Fire f in fires)
            {
                float z = f.It.Pos.z, seen = Ease(116f, 74f, z) * Ease(-14f, 6f, z);
                bool on = seen > 0f && f.It.T.gameObject.activeSelf;
                if (!on) { if (f.Glow.enabled) Lit(f, false); continue; }
                if (!f.Glow.enabled) Lit(f, true);
                float lick = 0.72f + 0.28f * Mathf.PerlinNoise(Clock * 5f, f.Seed);
                Look.Fade(f.Glow, flame * (0.34f * lick * seen), Color.black, 0.999f);
                Look.Fade(f.Heart, Color.Lerp(flame, new Color(1f, 0.85f, 0.5f), 0.4f) * (0.9f * lick * lick * seen), Color.black, 0.999f);
                Vector3 foot = f.Glow.transform.localPosition;
                for (int k = 0; k < f.Puffs.Length; k++)
                {
                    float t = Mathf.Repeat(Clock * 0.16f + f.Seed + k / (float)f.Puffs.Length, 1f);
                    Transform p = f.Puffs[k].transform;
                    // Up, and over with the wind, spreading as it goes.
                    p.localPosition = foot + new Vector3(Mathf.Sign(foot.x) * 9f * t * t, 1f + 32f * t, 0.6f + 0.3f * k);
                    p.localScale = new Vector3(2.4f + 8f * t, 2.8f + 6.5f * t, 1f) * f.Size;
                    Color c = Color.Lerp(flame * 0.5f, soot, Ease(0f, 0.22f, t));
                    c.a = 0.62f * seen * Ease(0f, 0.1f, t) * (1f - Ease(0.55f, 1f, t));
                    Look.Fade(f.Puffs[k], c, Color.black, 0.999f);
                }
            }
            float far = Sight(craters);
            for (int i = 0; i < hullFires.Count; i++) Look.Fade(hullFires[i], flame * (far * Thinned * hullLight[i] * (0.7f + 0.3f * Mathf.PerlinNoise(Clock * 3f, i * 7f))), Color.black, 0.999f);
            foreach (Lamp2 l in lights)
            {
                // Held on one piece of sky, then swung to the next.
                l.Turn.localRotation = Quaternion.Euler(0f, 0f, -l.Side * (6f + 34f * Poses(Clock, l.Seed, 4.2f, 1.6f)));
                Look.Fade(l.Beam, steel.Seen.Accent * (0.2f * Ease(116f, 70f, l.It.Pos.z) * Ease(-14f, 4f, l.It.Pos.z)), Color.black, 0.999f);
            }

            static void Lit(Fire f, bool on)
            {
                f.Glow.enabled = f.Heart.enabled = on;
                foreach (MeshRenderer p in f.Puffs) p.enabled = on;
            }
        }
    }
}
