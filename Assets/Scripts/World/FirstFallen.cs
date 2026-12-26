using System;
using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Stage 96, First to Fall (RSG-T282): what the machine called before it called anyone else, dead so long that it is country.
    /// The Range is out along one of them, its backbone a line of hills and its ribs going over the lane like the arches of a bridge,
    /// polished by the light that falls here. The Marrow is through the inside of a bone, a red-lit sponge of struts. The Bed is the
    /// hollow the first and largest made when it came down, dark, the rest lying in heaps where they fell on it; the Progenitor has not
    /// quite left it.
    /// </summary>
    public sealed class FirstFallen : Parted
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() => Biomes.Own<FirstFallen>(96);

        protected override int PartOf(int stage) => 0;
        protected override Variant[] Variants() => new[]
        {
            new Variant
            {
                Name = "The Range", Rows = Range, Air = RangeAir, Moves = Shift,
                Look = t => { t.Rock = new Color(0.5f, 0.43f, 0.36f); t.Accent = new Color(1f, 0.66f, 0.44f); t.Fog = new Color(0.2f, 0.115f, 0.105f); t.Background = new Color(0.09f, 0.05f, 0.058f); t.FogStart = 40f; t.FogEnd = 194f; }
            },
            new Variant
            {
                Name = "The Marrow", Rows = Marrow, Air = MarrowAir, Moves = Shift, Closed = true, Gate = Socket,
                Look = t => { t.Rock = new Color(0.52f, 0.32f, 0.24f); t.Accent = new Color(1f, 0.42f, 0.24f); t.Fog = new Color(0.15f, 0.046f, 0.034f); t.Background = t.Fog * 0.92f; t.FogStart = 28f; t.FogEnd = 156f; }
            },
            new Variant
            {
                Name = "The Bed", Rows = Bed, Air = BedAir, Moves = Shift, Gate = Snapped,
                Look = t => { t.Rock = new Color(0.3f, 0.235f, 0.27f); t.Accent = new Color(0.86f, 0.3f, 0.34f); t.Fog = new Color(0.07f, 0.034f, 0.054f); t.Background = new Color(0.024f, 0.012f, 0.021f); t.FogStart = 32f; t.FogEnd = 176f; }
            }
        };

        Material bone, worn, old, dust, spongy, red, ember, mote;

        protected override void Mix()
        {
            // Polished: broad plain surfaces, the grain left only where it is broken.
            bone = Solid(t => Color.Lerp(t.Rock, new Color(0.7f, 0.62f, 0.5f), 0.25f) * 0.78f, 0.09f);
            bone.SetFloat("_Smoothness", 0.62f);
            worn = Solid(t => t.Rock * 0.62f, 0.08f, Surface.Sand, 21f);
            worn.SetFloat("_Relief", 0.4f);
            old = Solid(t => Color.Lerp(t.Rock, t.Fog, 0.42f) * 0.6f, 0.1f);
            dust = Solid(t => Color.Lerp(t.Rock, t.Fog, 0.4f) * 0.62f, 0.08f, Surface.Sand, 34f);
            dust.SetFloat("_Relief", 0.5f);
            spongy = Solid(t => Color.Lerp(t.Rock, new Color(0.5f, 0.16f, 0.1f), 0.35f) * 0.7f, 0.16f);
            spongy.SetFloat("_Smoothness", 0.5f);
            red = Solid(t => Color.Lerp(t.Accent, new Color(0.5f, 0.05f, 0.04f), 0.55f) * 0.42f, 0.62f);
            ember = Shine(t => Color.Lerp(t.Accent, new Color(1f, 0.5f, 0.3f), 0.3f) * 0.95f);
            mote = Shine(t => Color.Lerp(t.Rock, t.Accent, 0.5f) * 0.9f);
        }

        // ---------------------------------------------------------------- bones

        /// <summary>One joint of a backbone about c, size across the half of its drum, its way along q's z: drum, arch, horns, wings and the high spine.</summary>
        static void Joint(Sculpt s, Sculpt rough, Vector3 c, Quaternion q, float size, int seed)
        {
            Vector3 P(float x, float y, float z) => c + q * (new Vector3(x, y, z) * size);
            s.Lathe(new[] { new Vector2(0f * size, 0.8f * size), new Vector2(0.72f * size, 0.84f * size), new Vector2(1f * size, 0.74f * size), new Vector2(0.96f * size, 0.56f * size), new Vector2(0.74f * size, 0f * size), new Vector2(0.96f * size, -0.56f * size), new Vector2(1f * size, -0.74f * size), new Vector2(0.72f * size, -0.84f * size), new Vector2(0f * size, -0.8f * size) }, 20, c, q * Quaternion.Euler(90f, 0f, 0f));
            float R(float r) => r * size;
            for (int e = -1; e <= 1; e += 2)
            {
                s.Tube(new[] { P(e * 0.62f, 0.62f, 0f), P(e * 0.7f, 1.1f, 0.06f), P(e * 0.42f, 1.6f, 0.12f), P(0f, 1.78f, 0.16f) }, new[] { R(0.34f), R(0.25f), R(0.28f), R(0.34f) }, 9, 1.3f);
                s.Tube(new[] { P(e * 0.62f, 1.2f, 0.05f), P(e * 1.4f, 1.34f, 0.2f), P(e * 2.2f, 1.2f, 0.46f), P(e * 2.7f, 0.92f, 0.62f) }, new[] { R(0.34f), R(0.22f), R(0.2f), R(0.27f) }, 9, 0.7f);
                s.Tube(new[] { P(e * 0.46f, 1.5f, 0f), P(e * 0.56f, 1.66f, -0.66f), P(e * 0.5f, 1.8f, -1.15f) }, new[] { R(0.24f), R(0.2f), R(0.05f) }, 8);
                (rough ?? s).Lump(P(e * 2.74f, 0.9f, 0.64f), Vector3.one * R(0.32f), q, 0.08f, 10, 7);
            }
            bool broken = Hash(seed, 3) < 0.24f;
            float tall = broken ? 2.5f : 3.7f + 0.7f * Hash(seed, 4);
            s.Tube(new[] { P(0f, 1.6f, 0.1f), P(0f, 2.3f, 0.4f), P(0f, tall * 0.84f, 0.86f), P(0f, tall, 1.05f) }, new[] { R(0.5f), R(0.4f), R(0.42f), R(broken ? 0.24f : 0.16f) }, 10, 0.34f);
        }

        /// <summary>A rib along the points given: thick and round at the head, broad and flat along the shaft, thin at the point or snapped.</summary>
        static void Rib(Sculpt s, Func<float, Vector3> at, float thick, float upto = 1f, int cuts = 22, int sides = 10)
        {
            var p = new Vector3[cuts + 1];
            var r = new float[cuts + 1];
            for (int i = 0; i <= cuts; i++) { float u = upto * i / cuts; p[i] = at(u); r[i] = thick * (0.8f + 0.42f * Mathf.Exp(-u * 16f) - 0.62f * Mathf.Pow(u, 3f)) * (upto >= 1f && i == cuts ? 0f : 1f); }
            s.Tube(p, r, sides, 0.52f);
            if (upto < 1f) for (int k = 0; k < 4; k++) s.Tube(new[] { p[cuts] + new Vector3(0.3f * (k % 2 * 2 - 1), 0f, 0.35f * (k / 2 * 2 - 1)) * thick, p[cuts] + (p[cuts] - p[cuts - 1]).normalized * thick * (0.8f + 1.4f * Hash(k, (int)(upto * 100f))) + new Vector3(0.4f * (k % 2 * 2 - 1), 0f, 0.4f * (k / 2 * 2 - 1)) * thick }, new[] { thick * 0.42f, 0f }, 5);
        }

        static Vector3 Along(Vector3[] p, float u)
        {
            float f = Mathf.Clamp01(u) * (p.Length - 1);
            int i = Mathf.Min((int)f, p.Length - 2);
            Vector3 a = p[Mathf.Max(i - 1, 0)], b = p[i], c = p[i + 1], d = p[Mathf.Min(i + 2, p.Length - 1)];
            float t = f - i;
            return 0.5f * (2f * b + (c - a) * t + (2f * a - 5f * b + 4f * c - d) * t * t + (3f * b - a - 3f * c + d) * t * t * t);
        }

        // ---------------------------------------------------------------- what moves

        sealed class Rocking { public Transform T; public float Late, Far; public Vector3 About; }
        readonly List<Rocking> rocking = new List<Rocking>();

        void Shift(float dt, float speed)
        {
            foreach (Rocking r in rocking)
            {
                if (!r.T.gameObject.activeInHierarchy) continue;
                // It lies still, takes a breath's worth of strain, and lies still again.
                float u = Mathf.Repeat(Clock / 9f + r.Late, 1f), k = Mathf.SmoothStep(0f, 1f, u / 0.18f) - Mathf.SmoothStep(0f, 1f, (u - 0.4f) / 0.45f);
                r.T.localRotation = Quaternion.AngleAxis(r.Far * k, r.About);
            }
        }

        // ---------------------------------------------------------------- the range

        // From the backbone on the right, up over the lane and down into the dust on the left.
        static readonly Vector3[] Vaulting = { new Vector3(47f, -8f, 0f), new Vector3(45f, 10f, -2f), new Vector3(33f, 29f, -5f), new Vector3(10f, 39f, -8f), new Vector3(-13f, 35f, -10f), new Vector3(-28f, 18f, -11f), new Vector3(-32f, -5f, -10f), new Vector3(-28f, -30f, -8f) };

        async void Range()
        {
            Dunes(-21f, 3.2f, 10);
            const int joints = 13;
            var kinds = new Made[3];
            float[] upto = { 1f, 0.62f, 1f, 0.36f };
            var arch = new Made[4];
            await Slices.Breath;
            for (int i = 0; i < 4; i++) { int n = i; var c = new Cast(); Rib(c[bone], u => Along(Vaulting, u) + new Vector3(n == 2 ? -2f * u : 0f, n == 2 ? 3f * Mathf.Sin(u * 3f) : 0f, 0f), 2.5f + 0.3f * n, upto[i], 26, 12); arch[i] = c.Done("arching rib", bone); }
            await Slices.Breath;
            for (int i = 0; i < 3; i++) { var c = new Cast(); Joint(c[bone], c[worn], Vector3.zero, Quaternion.identity, 7.4f, i * 5 + 1); kinds[i] = c.Done("hill bone", bone); }
            for (int i = 0; i < joints; i++)
            {
                await Slices.Breath;
                float z = (i + 0.5f) * Span / joints;
                Item at = Stand(new Made { Name = "Backbone" }, new Vector3(0f, 0f, z));
                Transform hill = Joint(at.T, new Vector3(53f, -13f + 1.6f * Mathf.Sin(i * 1.9f), 0f));
                hill.localRotation = Quaternion.Euler(4f * (Hash(i, 11) - 0.5f), 0f, 8f + 7f * (Hash(i, 12) - 0.5f));
                Raised(kinds[i % 3], hill);
                Item over = Stand(new Made { Name = "Rib" }, new Vector3(0f, 0f, z));
                Transform hinge = Joint(over.T, new Vector3(47f, -8f, 0f)), turn = Joint(hinge, Vector3.zero), rib = Joint(turn, new Vector3(-47f, 8f, 0f));
                Raised(arch[(i * 3 + i / 4) % 4], rib);
                rocking.Add(new Rocking { T = turn, Late = i / (float)joints, Far = -1.7f, About = Vector3.forward });
            }
            // On the left it is open, out to others lying farther off, one ridge of them behind another.
            var far = new Made[2];
            for (int i = 0; i < 2; i++)
            {
                await Slices.Breath;
                var c = new Cast();
                for (int k = 0; k < 5; k++) Joint(c[old], c[old], new Vector3(0f, 2.4f * Mathf.Sin(k * 0.8f + i), (k - 2) * 9.6f), Quaternion.Euler(4f * Mathf.Cos(k * 0.8f + i), 0f, 6f * Mathf.Sin(k * 1.7f + i)), 5f, k + i * 7);
                for (int k = 0; k < 4; k++) { float z = (k - 1.5f) * 11f, lean = 3f * Mathf.Sin(k * 2f + i); Rib(c[old], u => new Vector3(4f + 26f * Mathf.Sin(u * 2.5f), 4f + 34f * Mathf.Sin(u * 1.9f) - 26f * u * u, z + lean * u), 1.7f, Hash(k, i + 13) > 0.5f ? 1f : 0.55f, 16, 8); }
                far[i] = c.Done("far bones", old);
            }
            for (int i = 0; i < 9; i++)
            {
                await Slices.Breath;
                int row = i % 3;
                Item it = Stand(new Made { Name = "Far Skeleton" }, new Vector3(-58f - 22f * row, -14f, (i + 0.5f) * Span / 9f), 0f);
                Transform t = Joint(it.T, Vector3.zero);
                t.localScale = Vector3.one * (0.9f + 0.45f * row);
                t.localRotation = Quaternion.Euler(0f, 26f * (Hash(i, 14) - 0.5f), 0f);
                Raised(far[(i + row) % 2], t);
            }
            Litter(16, -20f, 20f, 20);
        }

        /// <summary>Drifts of dust lying across the way, right out to both sides.</summary>
        void Dunes(float y, float high, int seed)
        {
            const int rows = 36, across = 40;
            Length[] ground = Loft("Drifts", Span * 0.5f, rows, r =>
            {
                float u = r * Tunnel.TwoPi / rows;
                var p = new Vector2[across + 1];
                for (int i = 0; i <= across; i++)
                {
                    float k = i / (float)across * 2f - 1f, x = Mathf.Sign(k) * Mathf.Pow(Mathf.Abs(k), 1.4f) * 140f, h = Mathf.Repeat(x * 0.034f + 0.32f * Mathf.Sin(u + x * 0.02f + seed) + 0.14f * Mathf.Sin(u * 3f + x * 0.09f), 1f);
                    // Each drift goes up slowly from the left and falls away on the right.
                    p[i] = new Vector2(x, y + high * (h < 0.78f ? Mathf.SmoothStep(0f, 1f, h / 0.78f) : Mathf.SmoothStep(1f, 0f, (h - 0.78f) / 0.22f)) * Mathf.InverseLerp(6f, 26f, Mathf.Abs(x)) + 0.03f * Mathf.Abs(x) * Mathf.Sin(u * 2f + x * 0.05f));
                }
                return p;
            }, new[] { dust }, (r, e) => 0, 1f);
            Smooth(0.2f, Array.ConvertAll(ground, l => l.Mesh));
        }

        /// <summary>Loose bones half sunk in what they lie on: long ones, joints and lengths of rib.</summary>
        void Litter(int count, float y, float near, int seed)
        {
            var kinds = new Made[4];
            for (int i = 0; i < 4; i++)
            {
                var c = new Cast();
                if (i == 0)
                {
                    c[bone].Tube(new[] { new Vector3(-6f, 0f, 0f), new Vector3(-5f, 0.2f, 0f), new Vector3(-2f, 0.3f, 0.1f), new Vector3(2.4f, 0.1f, 0f), new Vector3(5f, 0f, 0f), new Vector3(6f, 0f, 0f) }, new[] { 1.1f, 1.2f, 0.7f, 0.66f, 1.1f, 0.9f }, 12);
                    foreach (var p in new[] { new Vector3(-6.2f, 0.1f, 0.8f), new Vector3(-6.2f, 0f, -0.8f), new Vector3(6.2f, 0.3f, 0.6f), new Vector3(6.1f, -0.1f, -0.7f) }) c[bone].Lump(p, new Vector3(1.1f, 1f, 1f), Quaternion.identity, 0.03f, 12, 8);
                }
                else if (i == 1) Joint(c[bone], c[worn], Vector3.zero, Quaternion.Euler(8f, 0f, 64f), 1.7f, 9);
                else Rib(c[bone], u => new Vector3(-7f + 14f * u, 5f * Mathf.Sin(u * 2.7f) - 1.6f, 1.4f * Mathf.Sin(u * 4f)), 0.7f, i == 2 ? 1f : 0.6f, 14, 8);
                // The dust that has run up against it.
                c[dust].Lump(new Vector3(0.4f, -1.3f, 0.3f), new Vector3(7.4f, 0.9f, 2.8f), Quaternion.identity, 0.05f, 16, 6);
                kinds[i] = c.Done("loose bone", bone, dust);
            }
            for (int i = 0; i < count; i++)
            {
                float s = i % 2 * 2f - 1f, x = s * (near + 16f * Hash(i, seed) * Hash(i, seed + 1));
                Item it = Stand(kinds[(i + i / 4) % 4], new Vector3(x, y + 1f, (i + Hash(i, seed + 2)) * Span / count), 360f * Hash(i, seed + 3));
                it.T.localScale = Vector3.one * (0.8f + 0.8f * Hash(i, seed + 4));
            }
        }

        void Falling(int n, float pace)
        {
            for (int i = 0; i < n; i++)
                Stream("Mote", MeshKit.Octa(0.05f, 0.05f, 0.5f), mote, Around(i * 2.39996f, 11.5f + 8f * Hash(i, 30), Back + (i + Hash(i, 31)) * Span / n), new Vector3(14f, 0f, 0f), Vector3.one * (0.6f + 0.9f * Hash(i, 32)), default, pace + 0.4f * Hash(i, 33));
        }

        async void RangeAir()
        {
            for (int i = 0; i < 16; i++)
                Wisp(false, i, new Vector3(-60f + 100f * Hash(i, 34), -17f, i * Span / 16f), default, new Vector2(52f, 9f), 0.34f, t => Color.Lerp(t.Fog, t.Rock, 0.4f));
            await Slices.Breath;
            for (int i = 0; i < 12; i++)
                // The light that falls here, coming in between the ribs from the open side.
                Wisp(true, i, new Vector3(-20f - 8f * Hash(i, 35), 12f, (i + 0.5f) * Span / 12f), new Vector3(0f, 0f, 38f), new Vector2(9f, 64f), 0.15f, t => t.Accent);
            Falling(34, 1.1f);
        }

        // ---------------------------------------------------------------- the marrow

        const int Cells = 13, Rings = 4;
        const float Bay = Span / 10f;

        /// <summary>
        /// One length of the sponge: two skins of knots round the lane, thick where the struts meet and thin between. Its first ring of knots
        /// is the same for every kind and stands where the last one's next would, so any length runs on into any other.
        /// </summary>
        Made Sponge(int kind)
        {
            var c = new Cast();
            Vector3 Knot(int skin, int ring, int k)
            {
                k = (k % Cells + Cells) % Cells;
                int salt = ring % Rings == 0 ? 0 : kind * 17 + ring;
                float h = Hash(k + skin * 40, salt + 50), a = (k + 0.5f * (ring % 2) + 0.6f * (Hash(k + skin * 40, salt + 51) - 0.5f)) * Tunnel.TwoPi / Cells, r = skin == 0 ? 16.8f + 2f * h : 22.4f + 2.8f * h;
                return new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, (ring + 0.5f * (Hash(k + skin * 40, salt + 52) - 0.5f)) * Bay / Rings - Bay * 0.5f);
            }
            void Strut(Vector3 a, Vector3 b, float thick, int salt, Material m)
            {
                Vector3 mid = (a + b) * 0.5f, o = new Vector3(mid.x, mid.y, 0f).normalized;
                Vector3 bow = o * (0.8f + 0.9f * Hash(salt, 53));
                c[m].Tube(new[] { a, Vector3.Lerp(a, b, 0.24f) + bow * 0.6f, mid + bow, Vector3.Lerp(a, b, 0.76f) + bow * 0.6f, b }, new[] { thick, thick * 0.5f, thick * 0.36f, thick * 0.5f, thick }, 7);
            }
            for (int g = 0; g < Rings; g++)
                for (int k = 0; k < Cells; k++)
                {
                    int salt = g * 40 + k + kind * 200;
                    for (int skin = 0; skin < 2; skin++)
                    {
                        Material m = skin == 0 ? spongy : worn;
                        Vector3 a = Knot(skin, g, k);
                        float thick = skin == 0 ? 0.95f : 1.4f;
                        if (Hash(salt, skin + 54) > (skin == 0 ? 0.24f : 0.06f)) Strut(a, Knot(skin, g, k + 1), thick, salt, m);
                        Strut(a, Knot(skin, g + 1, k), thick, salt + 1, m);
                        if (Hash(salt, skin + 56) > 0.5f) Strut(a, Knot(skin, g + 1, k + (g % 2 == 0 ? -1 : 1)), thick * 0.8f, salt + 2, m);
                    }
                    if (Hash(salt, 58) > 0.35f) Strut(Knot(0, g, k), Knot(1, g, k), 0.9f, salt + 3, spongy);
                }
            return c.Done("marrow struts", spongy, worn);
        }

        async void Marrow()
        {
            Made[] kinds = { Sponge(0), Sponge(1), Sponge(2) };
            await Slices.Breath;
            for (int i = 0; i < 10; i++) Stand(kinds[i % 3], new Vector3(0f, 0f, (i + 0.5f) * Bay));
            // The wall of the bone outside it all, thin enough for the day to come through red.
            const int around = 44, rows = 24;
            float Thin(int k, int r) => Mathf.Sin(k * Tunnel.TwoPi / around * 3f + r * Tunnel.TwoPi / rows) + Mathf.Sin(k * Tunnel.TwoPi / around * 5f - 2f * r * Tunnel.TwoPi / rows + 1f);
            await Slices.Breath;
            Length[] wall = Loft("Bone Wall", Span * 0.5f, rows, r =>
            {
                var p = new Vector2[around + 1];
                for (int k = 0; k <= around; k++) { float a = k % around * Tunnel.TwoPi / around, f = 31f + 1.3f * Thin(k % around, r) + 1.2f * Hash(k % around, r + 60); p[k] = new Vector2(Mathf.Cos(a) * f, Mathf.Sin(a) * f); }
                return p;
            }, new[] { red }, (r, e) => 0, 1f);
            await Slices.Breath;
            Smooth(0.1f, Array.ConvertAll(wall, l => l.Mesh));
            // Drops of what was in it, still on the struts.
            Made bead = Bead();
            await Slices.Breath;
            for (int i = 0; i < 24; i++) { Item it = Stand(bead, Around(i * 2.39996f, 17.6f + 3f * Hash(i, 61), 0f) + Vector3.forward * (i + 0.5f) * Span / 24f); it.T.localScale = Vector3.one * (0.5f + 0.6f * Hash(i, 62)); }
        }

        Made Bead()
        {
            var c = new Cast();
            c[ember].Lump(Vector3.zero, new Vector3(0.6f, 0.75f, 0.6f), Quaternion.identity, 0.03f, 10, 7).Lump(new Vector3(0.7f, 0.5f, 0.2f), Vector3.one * 0.3f, Quaternion.identity, 0.03f, 8, 6);
            return c.Done("marrow bead", ember);
        }

        async void MarrowAir()
        {
            for (int i = 0; i < 24; i++)
                Wisp(true, i, Around(i * 2.4f, 25.5f, i * Span / 24f), new Vector3(0f, 0f, i * 57f), new Vector2(21f, 17f), 0.2f, t => t.Accent);
            await Slices.Breath;
            for (int i = 0; i < 10; i++)
                Wisp(false, i, Around(i * 2.4f + 1f, 20f, (i + 0.5f) * Span / 10f), default, new Vector2(24f, 10f), 0.24f, t => t.Fog * 1.5f);
            Falling(20, 1.05f);
        }

        // ---------------------------------------------------------------- the bed

        async void Bed()
        {
            Dunes(-30f, 4.4f, 70);
            // Ribs of the first one, still standing where it settled: they come up from under the drifts wide of the lane and lean in over it.
            var tall = new Made[4];
            for (int i = 0; i < 4; i++)
            {
                await Slices.Breath;
                int n = i;
                var c = new Cast();
                Rib(c[bone], u => new Vector3(27f + 15f * Mathf.Sin(u * 2.5f) - 21f * u * u, -40f + 104f * u, 9f * Mathf.Sin(u * 2f + n)), 3f + 0.4f * n, i == 1 ? 0.5f : i == 3 ? 0.7f : 1f, 26, 12);
                tall[i] = c.Done("standing rib", bone);
            }
            const int bays = 11;
            await Slices.Breath;
            for (int i = 0; i < bays; i++)
                for (int s = -1; s <= 1; s += 2)
                {
                    int seed = i * 2 + (s > 0 ? 1 : 0);
                    Item it = Stand(new Made { Name = "Standing Rib" }, new Vector3(0f, 0f, (i + (s > 0 ? 0.5f : 0.1f)) * Span / bays), s > 0 ? 0f : 180f);
                    Transform foot = Joint(it.T, new Vector3(2f + 5f * Hash(seed, 71), -40f, 0f)), turn = Joint(foot, Vector3.zero);
                    Raised(tall[(i * 3 + (s > 0 ? 0 : 2)) % 4], Joint(turn, new Vector3(0f, 40f, 0f)));
                    rocking.Add(new Rocking { T = turn, Late = seed * 0.17f, Far = 1.1f, About = Vector3.forward });
                }
            // The rest came down on top of it. They lie in heaps.
            Made[] heap = { Heap(0), Heap(1), Heap(2) };
            for (int i = 0; i < 18; i++)
            {
                await Slices.Breath;
                float s = i % 2 * 2f - 1f;
                Item it = Stand(heap[i % 3], new Vector3(s * (25f + 22f * (i / 2 % 3) * 0.7f), -29f + 3f * (i / 2 % 3), (i + 0.5f) * Span / 18f), 137f * i);
                it.T.localScale = Vector3.one * (0.9f + 0.4f * Hash(i, 72));
            }
            // And some have not come down yet.
            var down = new Cast();
            await Slices.Breath;
            for (int k = 0; k < 6; k++) Joint(down[old], down[old], new Vector3(1.6f * Mathf.Sin(k * 0.7f), 1.2f * Mathf.Cos(k * 0.6f), (k - 2.5f) * 3.5f), Quaternion.Euler(7f * Mathf.Sin(k * 0.6f), 9f * Mathf.Cos(k * 0.7f), 5f * k), 1.8f, k);
            await Slices.Breath;
            for (int k = 0; k < 5; k++) for (int e = -1; e <= 1; e += 2) { float z = (k - 2f) * 3.5f; int side = e; Rib(down[old], u => new Vector3(side * (1.4f + 6.4f * Mathf.Sin(u * 2.6f)), 0.6f - 10f * u, z + 2f * u), 0.5f, Hash(k * 2 + e, 73) > 0.3f ? 1f : 0.5f, 10, 6); }
            await Slices.Breath;
            Made falling = down.Done("falling bones", old);
            for (int i = 0; i < 6; i++)
            {
                await Slices.Breath;
                Transform t = Raised(falling);
                t.localRotation = Quaternion.Euler(360f * Hash(i, 74), 360f * Hash(i, 75), 0f);
                Stream(t, Around(0.5f + 2.1f * (i % 2) + 0.3f * Hash(i, 76), 32f + 9f * Hash(i, 77), Back + (i + 0.5f) * Span / 6f), new Vector3(4f, 3f, 5f) * (Hash(i, 78) - 0.3f), 1.05f);
            }
        }

        /// <summary>A heap of bones: joints, ribs and long ones thrown together, the dust between them.</summary>
        Made Heap(int seed)
        {
            var c = new Cast();
            c[dust].Lump(new Vector3(0f, -2f, 0f), new Vector3(10f, 5f, 8f), Quaternion.identity, 0.08f, 20, 9);
            for (int i = 0; i < 9; i++)
            {
                float a = i * 2.4f + seed, d = 7.4f * Mathf.Sqrt((i + 0.5f) / 9f);
                var at = new Vector3(Mathf.Cos(a) * d, 2.8f - 0.05f * d * d, Mathf.Sin(a) * d * 0.85f);
                Quaternion q = Quaternion.Euler(50f * (Hash(i, seed + 80) - 0.5f), 360f * Hash(i, seed + 81), 60f * (Hash(i, seed + 82) - 0.5f));
                Sculpt s = c[i % 3 == 0 ? bone : old];
                if (i % 3 == 0) Joint(s, null, at, q, 1.15f, i + seed);
                else if (i % 3 == 1) { int k = i; Rib(s, u => at + q * new Vector3(-6f + 12f * u, 4.4f * Mathf.Sin(u * 2.8f) - 0.6f, 0.8f * Mathf.Sin(u * 5f + k)), 0.52f, Hash(i, seed + 83) > 0.4f ? 1f : 0.6f, 11, 7); }
                else
                {
                    s.Tube(new[] { at + q * Vector3.left * 4.4f, at + q * Vector3.left * 3.4f, at, at + q * Vector3.right * 3.4f, at + q * Vector3.right * 4.4f }, new[] { 0.8f, 0.7f, 0.42f, 0.7f, 0.85f }, 9);
                    s.Lump(at + q * new Vector3(4.6f, 0f, 0.5f), Vector3.one * 0.74f, Quaternion.identity, 0f, 9, 6).Lump(at + q * new Vector3(-4.6f, 0f, -0.4f), Vector3.one * 0.7f, Quaternion.identity, 0f, 9, 6);
                }
            }
            // What light there is comes up from under them.
            c[ember].Lump(new Vector3(6.6f, 0.2f, 3f), new Vector3(0.5f, 0.3f, 0.9f), Quaternion.identity, 0.1f, 8, 5).Lump(new Vector3(-5f, 1.2f, -4.6f), new Vector3(0.7f, 0.3f, 0.4f), Quaternion.identity, 0.1f, 8, 5);
            return c.Done("bone heap", bone, old, dust);
        }

        async void BedAir()
        {
            for (int i = 0; i < 18; i++)
                Wisp(true, i, new Vector3((i % 2 * 2 - 1) * (24f + 20f * Hash(i, 90)), -24f, i * Span / 18f), default, new Vector2(34f, 13f), 0.2f, t => t.Accent);
            await Slices.Breath;
            for (int i = 0; i < 14; i++)
                Wisp(false, i, new Vector3(-50f + 100f * Hash(i, 91), -25f, (i + 0.5f) * Span / 14f), default, new Vector2(56f, 11f), 0.4f, t => t.Fog * 1.5f);
            Falling(44, 1.2f);
        }

        // ---------------------------------------------------------------- the ways between

        /// <summary>The broken end of a bone as wide as a hill: its hard rim round the canal, the sponge open to the air outside that, and the outer wall.</summary>
        void End(Transform g, Cast c, int seed, float ragged)
        {
            var mats = new[] { bone, red, worn };
            Mesh[] made = Bore((a, u) => 14.8f + ragged * Mathf.Abs(Mathf.Sin(a * 6.5f + seed)) + 1.1f * Mathf.Abs(u * 2f - 1f), a => 95f, -5f, 5f, 78, ragged * 0.6f, 3, (a, r, face) => face == 0 || r < 18f ? 0 : r < 36f ? 1 : 2);
            for (int i = 0; i < made.Length; i++) if (made[i] != null) MeshKit.Child(g, "Bone End", made[i], mats[i], Vector3.zero, Vector3.zero);
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 Knot(int ring, int k) { int n = 20 + 4 * ring; k = (k % n + n) % n; float a = (k + 0.5f * (ring % 2) + 0.5f * (Hash(k + 60 * ring, seed + s + 110) - 0.5f)) * Tunnel.TwoPi / n, r = 18.6f + 4.6f * ring + 1.4f * (Hash(k + 60 * ring, seed + s + 112) - 0.5f); return new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, s * (5.6f + 0.9f * Hash(k + 60 * ring, seed + s + 114))); }
                void Strut(Vector3 a, Vector3 b) => c[spongy].Tube(new[] { a, Vector3.Lerp(a, b, 0.3f), Vector3.Lerp(a, b, 0.7f), b }, new[] { 0.85f, 0.42f, 0.42f, 0.85f }, 6);
                for (int ring = 0; ring < 4; ring++)
                {
                    int n = 20 + 4 * ring;
                    for (int k = 0; k < n; k++) { if (Hash(k + 60 * ring, seed + 116) > 0.14f) Strut(Knot(ring, k), Knot(ring, k + 1)); Strut(Knot(ring, k), Knot(ring + 1, Mathf.RoundToInt((k + 0.5f * (ring % 2)) * (n + 4f) / n))); }
                }
                // The outer wall of it, standing proud and rounded over.
                for (int k = 0; k < 40; k++)
                {
                    float a = k * Tunnel.TwoPi / 40f, b = (k + 1) * Tunnel.TwoPi / 40f;
                    Vector3 P(float t, float r, float z) => new Vector3(Mathf.Cos(t) * r, Mathf.Sin(t) * r, s * z);
                    float[] r0 = { 36f, 36.8f, 40f, 47f, 58f, 95f }, z0 = { 5f, 8.4f, 10.4f, 10f, 7.4f, 5f };
                    for (int i = 0; i < 5; i++) c[bone].Face(P(a, r0[i], z0[i]), P(b, r0[i], z0[i]), P(b, r0[i + 1], z0[i + 1]), P(a, r0[i + 1], z0[i + 1]), P((a + b) * 0.5f, z0[i] - z0[i + 1], r0[i + 1] - r0[i]));
                }
            }
        }

        async void Socket()
        {
            Transform g = Node("Bone Mouth", Vector3.zero);
            var c = new Cast();
            End(g, c, 1, 0.3f);
            await Slices.Breath;
            Raised(c.Done("bone mouth", bone, spongy), g);
            await Slices.Breath;
            Portal(g);
        }

        /// <summary>The other end, where it snapped: long splinters all round standing out along the way.</summary>
        async void Snapped()
        {
            Transform g = Node("Snapped End", Vector3.zero);
            var c = new Cast();
            End(g, c, 5, 1.6f);
            await Slices.Breath;
            for (int s = -1; s <= 1; s += 2)
                for (int k = 0; k < 26; k++)
                {
                    float a = (k + 0.5f * Hash(k, s + 120)) * Tunnel.TwoPi / 26f, len = 5f + 11f * Hash(k, s + 121) * Hash(k, s + 122), r = 17.8f + 1.6f * Hash(k, s + 123);
                    Quaternion q = Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg);
                    c[worn].Tube(new[] { q * new Vector3(r, 0f, s * 3f), q * new Vector3(r + 0.4f, 0.2f, s * (5f + len * 0.5f)), q * new Vector3(r + 1.4f, 0.6f, s * (5f + len)) }, new[] { 1.9f, 1.2f, 0f }, 6, 0.4f);
                }
            await Slices.Breath;
            Raised(c.Done("snapped end", bone, spongy), g);
            await Slices.Breath;
            Portal(g);
        }
    }
}
