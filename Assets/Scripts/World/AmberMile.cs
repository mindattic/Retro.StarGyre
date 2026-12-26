using System;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Stage 91, The Amber Mile (RSG-T273): light that has thickened, in three ways. The Hanging Light, where it has run down
    /// in threads and tears as tall as towers, ships caught half in and half out of them; through a curtain of it to the Stopped
    /// Sea, a swell that was breaking over the lane when it slowed, its spray still in the air; and under the lip of a whirl to the
    /// Well, ring under ring going down to a dark bead, everything that was going round in it held where it was.
    /// The stage hangs its exploding warship to the right of the lane and swings slabs through the ring itself; nothing of this
    /// comes nearer than 19 but the gates. The last district is dark violet and brown, so that the old warship's amber shows.
    /// </summary>
    public sealed class AmberMile : CityPlace
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() => Biomes.Own<AmberMile>(91);

        static readonly Color Honey = new Color(0.86f, 0.47f, 0.12f), Pale = new Color(1f, 0.78f, 0.42f), Umber = new Color(0.36f, 0.15f, 0.05f), Bead = new Color(0.5f, 0.16f, 1f);

        protected override District[] Stretch() => new[]
        {
            new District
            {
                Name = "The Hanging Light", Build = Hanging, Mark = GreatTear, Up = 0f,
                Look = t =>
                {
                    t.Rock = new Color(0.62f, 0.34f, 0.1f); t.Accent = Pale;
                    t.Fog = new Color(0.17f, 0.082f, 0.024f); t.Background = new Color(0.05f, 0.022f, 0.01f);
                    t.FogStart = 30f; t.FogEnd = 165f;
                },
                Air = new Surrounds.Place { Banks = 32, Thick = 0.26f, Size = 38f, Tint = 0.35f }
            },
            new District
            {
                Name = "The Stopped Sea", From = 0.32f, Gate = Curtain, Build = StoppedSea, Mark = Breaker, Up = 0f,
                Look = t =>
                {
                    t.Rock = new Color(0.74f, 0.47f, 0.17f); t.Accent = Pale;
                    t.Fog = new Color(0.4f, 0.24f, 0.085f); t.Background = new Color(0.24f, 0.13f, 0.05f);
                    t.FogStart = 34f; t.FogEnd = 185f;
                },
                Air = new Surrounds.Place { Banks = 26, Thick = 0.2f, Size = 40f, Pale = 0.3f, Tint = 0.25f, From = 0f, To = 180f }
            },
            new District
            {
                Name = "The Well", From = 0.62f, Gate = Lip, Build = Well, Mark = DarkBead, Up = 0f, Closed = true,
                Look = t =>
                {
                    t.Rock = new Color(0.38f, 0.19f, 0.12f); t.Accent = new Color(0.72f, 0.5f, 1f);
                    t.Fog = new Color(0.075f, 0.036f, 0.07f); t.Background = new Color(0.022f, 0.01f, 0.028f);
                    t.FogStart = 34f; t.FogEnd = 160f;
                },
                Air = new Surrounds.Place { Banks = 18, Thick = 0.2f, Size = 30f, Tint = 0.3f }
            }
        };

        /// <summary>Amber: lit softly from in itself, brighter as it gets thinner.</summary>
        Material Resin(float how, float glow = 0.3f) => Solid(t => Color.Lerp(Umber, t.Rock * 1.25f, how), glow);
        Material Dead(float how) => Solid(t => Color.Lerp(new Color(0.2f, 0.17f, 0.16f), t.Rock, 0.25f) * how, 0.1f, Surface.Plate, 5f);

        static Mesh Rounded(Mesh m) { Smooth(-2f, m); return m; }

        /// <summary>A tear of light, hanging from its thread at y 0 down to -1; its belly is wide across at 0.8 of the way. seed gives its shape.</summary>
        static Mesh Tear(int seed) => MeshKit.Keep("amber tear" + seed, () =>
        {
            const int n = 19;
            var p = new Vector3[n]; var r = new float[n];
            float belly = 0.8f + 0.12f * Hash(seed, 400), waist = 0.06f + 0.07f * Hash(seed, 401), steep = 3.4f + 5f * Hash(seed, 402);
            for (int i = 0; i < n; i++)
            {
                float u = i / (n - 1f);
                float drop = u < belly ? Mathf.Pow(u / belly, steep) : Mathf.Sqrt(Mathf.Max(0f, 1f - Mathf.Pow((u - belly) / (1f - belly), 2f)));
                p[i] = new Vector3(0.05f * Mathf.Sin(u * 3f + seed) * (1f - u), -u, 0.05f * Mathf.Cos(u * 2.4f + seed) * (1f - u));
                r[i] = i == n - 1 ? 0f : 0.5f * Mathf.Max(waist * (1.6f - 1.3f * u), drop);
            }
            return Rounded(new Sculpt().With(s => s.Tube(p, r, 16)).Done("amber tear"));
        });

        // ---------------------------------------------------------------- the Hanging Light

        async void Hanging()
        {
            Material[] resin = { Resin(0.28f, 0.2f), Resin(0.6f, 0.3f), Resin(1f, 0.42f) };
            Material thread = Shine(t => Color.Lerp(t.Rock, t.Accent, 0.55f) * 0.8f), hull = Dead(1f), works = Dead(0.6f), house = Rooms(t => new Color(0.16f, 0.12f, 0.1f), new Color(1.2f, 0.75f, 0.3f), 8f), lamp = Shine(t => t.Accent * 1.4f);
            // Overhead it lies in a rolling ceiling, and everything hangs from that.
            const int rows = 20;
            await Slices.Breath;
            Length[] roof = Loft("Ceiling of Light", Span * 0.5f, rows, r =>
            {
                float u = r * Tunnel.TwoPi / rows;
                var o = new Vector2[23];
                for (int i = 0; i < 23; i++) { float x = (i - 11f) * 9.5f; o[i] = new Vector2(x, 45f + 0.004f * x * x + 5f * Mathf.Sin(x * 0.11f + 1.3f * Mathf.Sin(u)) * Mathf.Sin(u * 2f + x * 0.05f) + 3f * Mathf.Sin(u * 3f + x * 0.17f)); }
                return o;
            }, new[] { resin[0] }, (r, e) => 0, -1f);
            await Slices.Breath;
            Smooth(-2f, Array.ConvertAll(roof, l => l.Mesh));
            // Tears by the hundred feet: great ones well out, lesser ones nearer.
            for (int i = 0; i < 34; i++)
            {
                await Slices.Breath;
                float s = i % 2 * 2f - 1f, near = i % 4 < 2 ? 0f : 1f, wide = near > 0f ? 2.6f + 4f * Hash(i, 403) * Hash(i, 402) : 5f + 12f * Hash(i, 404) * Hash(i, 401), x = s * (20f + wide * 0.6f + (near > 0f ? 9f : 34f) * Hash(i, 405)), end = near > 0f ? 14f - 34f * Hash(i, 406) : 4f - 44f * Hash(i, 407), top = 47f;
                Transform n = Node("Tear", Vector3.zero);
                Part(n, "Tear", Tear(i % 6), resin[i % 3], new Vector3(x, top, 0f), new Vector3(0f, 60f * i, 0f), new Vector3(wide, top - end, wide));
                if (i % 3 == 0) Part(n, "Tear", Tear((i + 2) % 6), resin[(i + 1) % 3], new Vector3(x + s * wide * 0.7f, top, 4f), new Vector3(0f, 35f * i, 0f), new Vector3(wide * 0.45f, (top - end) * (0.5f + 0.3f * Hash(i, 408)), wide * 0.45f));
                Stream(n, new Vector3(0f, 0f, Back + (i + 0.5f * Hash(i, 409)) * Span / 34f));
            }
            // Over the lane only the short ones, high up; under it what fell off them, standing where it was when it slowed.
            await Slices.Breath;
            for (int i = 0; i < 12; i++) { float x = 30f * (Hash(i, 410) - 0.5f), l = 10f + 13f * Hash(i, 411); Stream("Tear", Tear(i % 6), resin[1 + i % 2], new Vector3(x, 46f, Back + (i + 0.5f) * Span / 12f), Vector3.zero, new Vector3(3.6f + 2f * Hash(i, 412), l, 3.6f + 2f * Hash(i, 412))); }
            await Slices.Breath;
            Mesh bead = MeshKit.Keep("amber bead", () => Rounded(new Sculpt().With(k => k.Lump(Vector3.zero, new Vector3(1f, 1.15f, 1f), Quaternion.identity, 0f, 12, 8)).Done("amber bead")));
            await Slices.Breath;
            for (int i = 0; i < 40; i++) { float size = 0.4f + 2.6f * Hash(i, 413) * Hash(i, 414), a = (200f + 140f * Hash(i, 415)) * Mathf.Deg2Rad; Stream("Bead", bead, resin[i % 3], Around(a, 17f + size + 24f * Hash(i, 416), Back + (i + 0.5f) * Span / 40f), Vector3.zero, Vector3.one * size); }
            // Threads, from the ceiling to nothing below, fine enough to be only light.
            for (int i = 0; i < 26; i++)
            {
                await Slices.Breath;
                float s = i % 2 * 2f - 1f, x = s * (18f + 40f * Hash(i, 417)), end = -36f + 30f * Hash(i, 418);
                Transform n = Node("Thread", Vector3.zero);
                Put(n, "Thread", thread, k => k.Tube(new[] { new Vector3(x, 46f, 0f), new Vector3(x + 0.6f, 12f, 0.5f), new Vector3(x, end, 0f) }, new[] { 0.2f, 0.09f, 0.05f }, 5).Lump(new Vector3(x, end - 0.3f, 0f), new Vector3(0.32f, 0.5f, 0.32f), Quaternion.identity, 0f, 7, 5));
                Stream(n, new Vector3(0f, 0f, Back + (i + 0.5f) * Span / 26f));
            }
            // Ships in the resin, bow and stern out of it on either side.
            for (int i = 0; i < 6; i++)
            {
                await Slices.Breath;
                float s = i % 2 * 2f - 1f, x = s * (40f + 9f * Hash(i, 419)), y = 13f - 26f * Hash(i, 420);
                Transform n = Node("Held Ship", Vector3.zero), h = Joint(n, new Vector3(x, y, 0f));
                h.localRotation = Quaternion.Euler(24f * (Hash(i, 421) - 0.5f), 90f + 60f * (Hash(i, 422) - 0.5f), 40f * (Hash(i, 423) - 0.5f));
                Float(h, i % 2, hull, works, house, lamp, new Vector3(0f, -4f, 0f), Quaternion.identity, 0.86f);
                Part(n, "Tear", Tear(i % 6), resin[1], new Vector3(x, 47f, 0f), Vector3.zero, new Vector3(17f, 47f - y + 9f, 17f));
                Stream(n, new Vector3(0f, 0f, Back + (i + 0.3f) * Span / 6f));
            }
        }

        /// <summary>The first and greatest of the tears, with a whole ship standing in the light of it.</summary>
        Transform GreatTear()
        {
            Transform end = Node("The Great Tear", Vector3.zero);
            Material[] tone = Far(t => new Color(0.95f, 0.5f, 0.14f)), dark = Far(t => new Color(0.22f, 0.09f, 0.035f));
            Material[] core = { Distant(t => new Color(1f, 0.62f, 0.2f) * 0.85f), Distant(t => new Color(1f, 0.76f, 0.36f) * 1f), Distant(t => new Color(1f, 0.88f, 0.58f) * 1.15f) };
            var sun = new Vector3(-0.35f, 0.3f, -0.9f);
            var drop = new Vector3[22]; var wide = new float[22];
            float Half(float y) { float u = Mathf.Clamp01((60f - y) / 96f); return u < 0.72f ? 1.4f + 27f * Mathf.Pow(u / 0.72f, 3.4f) : 28.4f * Mathf.Sqrt(Mathf.Max(0f, 1f - Mathf.Pow((u - 0.72f) / 0.28f, 2f))); }
            for (int i = 0; i < 22; i++) { float y = 60f - 96f * i / 21f; drop[i] = new Vector3(0f, y, 6f); wide[i] = i == 21 ? 0f : Half(y); }
            Relief(end, new Sculpt().With(s => s.Tube(drop, wide, 40, 0.5f)).Done("great tear"), tone, sun);
            // The light in it, layer on layer, and her against that.
            for (int l = 0; l < 3; l++)
            {
                float z = -10f - l * 0.9f, k0 = 0.84f - l * 0.17f;
                Put(end, "Heart", core[l], s => { for (int i = 0; i < 18; i++) { float a = Mathf.Lerp(30f, -35f, i / 18f), b = Mathf.Lerp(30f, -35f, (i + 1f) / 18f); float m = -10f; float A(float y) => Half(m + (y - m) / k0) * k0; s.Face(new Vector3(-A(a), a * k0 + m * (1f - k0), z), new Vector3(A(a), a * k0 + m * (1f - k0), z), new Vector3(A(b), b * k0 + m * (1f - k0), z), new Vector3(-A(b), b * k0 + m * (1f - k0), z), Vector3.back); } });
            }
            Transform ship = Joint(end, new Vector3(0f, -12f, -19f));
            ship.localRotation = Quaternion.Euler(-14f, 62f, 9f);
            ship.localScale = Vector3.one * 1.02f;
            foreach (Mesh m in Vessel(0)) Relief(ship, m, dark, Quaternion.Inverse(ship.localRotation) * sun, 0.12f);
            Material lit = Distant(t => new Color(1f, 0.9f, 0.6f) * 1.6f);
            Put(ship, "Her Lamps", lit, k => { for (int i = 0; i < 6; i++) k.Box(new Vector3(3.9f, 9f + i % 2 * 2.6f, -15.4f + i / 2 * 2.2f), new Vector3(0.3f, 0.9f, 1f)); });
            // Others like it, less, on both sides of it.
            var more = new Sculpt();
            for (int i = 0; i < 12; i++)
            {
                float x = (i % 2 * 2f - 1f) * (36f + i / 2 * 9.4f), w = 5f + 6f * Hash(i, 424), foot = 14f - 44f * Hash(i, 425);
                var p = new Vector3[11]; var r = new float[11];
                for (int j = 0; j < 11; j++) { float u = j / 10f; p[j] = new Vector3(x, Mathf.Lerp(64f, foot, u), 14f + i % 3 * 3f); r[j] = j == 10 ? 0f : u < 0.78f ? 0.6f + w * Mathf.Pow(u / 0.78f, 4f) : (w + 0.6f) * Mathf.Sqrt(1f - Mathf.Pow((u - 0.78f) / 0.22f, 2f)); }
                more.Tube(p, r, 14);
            }
            Relief(end, more.Done("lesser tears"), Far(t => new Color(0.6f, 0.29f, 0.08f)), sun);
            Veil air = Before(end);
            air.Glow(new Vector3(0f, -9f, 18f), new Vector3(150f, 150f, 1f), t => new Color(1f, 0.5f, 0.14f) * 0.4f);
            air.Glow(new Vector3(0f, -9f, -24f), new Vector3(66f, 80f, 1f), t => new Color(1f, 0.66f, 0.28f) * 0.16f);
            return end;
        }

        // ---------------------------------------------------------------- the curtain

        /// <summary>A fall of light right across the way, in folds, parted once.</summary>
        async void Curtain()
        {
            Transform g = Node("Curtain of Light", Vector3.zero);
            Material[] resin = { Resin(0.5f, 0.26f), Resin(0.8f, 0.36f), Resin(1.1f, 0.5f) };
            const int across = 96, down = 14;
            // The two sides of it, each hung in folds from a line overhead to the pool; the parting is drawn aside like cloth.
            for (int face = 0; face < 2; face++)
            {
                await Slices.Breath;
                float z0 = face == 0 ? -2.5f : 13f, way = face == 0 ? -1f : 1f;
                for (int side = -1; side <= 1; side += 2)
                {
                    var s = new Sculpt();
                    Vector3 P(int i, int j)
                    {
                        float v = j / (float)down, y = Mathf.Lerp(58f, -44f, v), free = y > 24f ? 0f : 17.6f + 3f * Mathf.Pow(Mathf.InverseLerp(-6f, -44f, y), 1.5f) - 17.6f * Mathf.Pow(Mathf.InverseLerp(12f, 24f, y), 2.2f);
                        if (y > -20f && y < 19.4f) free = Mathf.Max(free, 17.4f);
                        float u = i / (across * 0.5f), x = side * Mathf.Lerp(free, 84f, u), fold = Mathf.Sin(u * 46f + 0.6f * Mathf.Sin(v * 4f)) + 0.5f * Mathf.Sin(u * 19f + v * 2f);
                        return new Vector3(x, y, z0 + way * 1.7f * fold * Mathf.Clamp01(0.4f + v));
                    }
                    for (int i = 0; i < across / 2; i++) for (int j = 0; j < down; j++) s.Face(P(i, j), P(i + 1, j), P(i + 1, j + 1), P(i, j + 1), new Vector3(0f, 0f, way));
                    // The thickness of it, round the parting.
                    if (face == 0) for (int j = 0; j < down; j++) { Vector3 a = P(0, j), b = P(0, j + 1); if (Mathf.Abs(a.x) + Mathf.Abs(b.x) > 0.1f) s.Face(a, b, new Vector3(b.x, b.y, 13f), new Vector3(a.x, a.y, 13f), new Vector3(-side, 0f, 0f)); }
                    Part(g, "Curtain", Rounded(s.Done("curtain")), resin[face == 0 ? 1 : 0], Vector3.zero, Vector3.zero, Vector3.one);
                }
            }
            // Its hem, thick and bright, gathered up either side, and drips off the arch that never fell.
            var hem = new Sculpt();
            await Slices.Breath;
            for (int e = -1; e <= 1; e += 2) hem.Tube(new[] { new Vector3(e * 3f, 25f, 5f), new Vector3(e * 12f, 21.6f, 5f), new Vector3(e * 18f, 16f, 5f), new Vector3(e * 19.4f, 4f, 5f), new Vector3(e * 19.2f, -12f, 5f), new Vector3(e * 20.4f, -28f, 5f), new Vector3(e * 24f, -44f, 5f) }, new[] { 2.4f, 2.6f, 2.2f, 1.9f, 2.1f, 2.6f, 3.4f }, 12, 1.6f);
            await Slices.Breath;
            Part(g, "Hem", Rounded(hem.Done("curtain hem")), resin[2], Vector3.zero, Vector3.zero, Vector3.one);
            await Slices.Breath;
            for (int i = 0; i < 9; i++) { float x = (i - 4f) * 3.4f, l = 2.4f + 2.2f * Hash(i, 426), top = 25f - 0.02f * x * x; Part(g, "Drip", Tear(i % 6), resin[2], new Vector3(x, top, 5f), Vector3.zero, new Vector3(1.5f, l + 1f, 1.5f)); }
            await Slices.Breath;
            Portal(g, 0f);
        }

        // ---------------------------------------------------------------- the Stopped Sea

        async void StoppedSea()
        {
            Material deep = Resin(0.26f, 0.2f), low = Resin(0.44f, 0.24f), face = Resin(0.72f, 0.32f), thin = Resin(1.05f, 0.5f), foam = Solid(t => Color.Lerp(t.Rock, Pale, 0.7f) * 1.2f, 0.45f), hull = Dead(1.15f), works = Dead(0.7f), house = Rooms(t => new Color(0.24f, 0.18f, 0.14f), new Color(1.2f, 0.8f, 0.35f), 8f), lamp = Shine(t => t.Accent * 1.5f);
            const int rows = 24;
            const float period = Span * 0.5f;
            // On the left the wave stands over the lane and curls; on the right its back runs away in swells.
            Vector2[] Curl(int r)
            {
                float u = r % rows * Tunnel.TwoPi / rows, w = 0.86f + 0.24f * Mathf.Sin(u) + 0.08f * Mathf.Sin(u * 3f + 1f);
                var o = new Vector2[17];
                Vector2[] cut = { new Vector2(6f, -27f), new Vector2(-8f, -26f), new Vector2(-21f, -23.5f), new Vector2(-31f, -17f), new Vector2(-38f, -7f), new Vector2(-41f, 5f), new Vector2(-40f, 17f), new Vector2(-35f, 27f), new Vector2(-27f, 33.5f), new Vector2(-19f, 35f), new Vector2(-13f, 32f), new Vector2(-16f, 37f), new Vector2(-25f, 42f), new Vector2(-38f, 43f), new Vector2(-54f, 34f), new Vector2(-76f, 14f), new Vector2(-112f, -14f) };
                for (int i = 0; i < 17; i++)
                {
                    float k = Mathf.InverseLerp(3f, 9f, i);
                    // Where it is lower it has not come over so far.
                    o[i] = new Vector2(cut[i].x - (1f - Mathf.Min(1f, w)) * 34f * k, i < 3 ? cut[i].y : -25f + (cut[i].y + 25f) * Mathf.Max(0.72f, w));
                    if (i > 0) o[i] += new Vector2(0f, i < 12 ? 0.7f * Mathf.Sin(u * 5f + i * 1.1f) : 1.4f * Mathf.Sin(u * 2f + i));
                }
                return o;
            }
            // It gets thinner as it climbs, and lets more light through.
            await Slices.Breath;
            Length[] wave = Loft("Breaking Wave", period, rows, Curl, new[] { deep, low, face, thin }, (r, e) => e < 3 || e > 12 ? 0 : e < 5 ? 1 : e < 7 ? 2 : 3, -1f);
            await Slices.Breath;
            Smooth(-0.2f, Array.ConvertAll(wave, l => l.Mesh));
            await Slices.Breath;
            Length[] sea = Loft("Swell", period, rows, r =>
            {
                float u = r * Tunnel.TwoPi / rows;
                var o = new Vector2[17];
                for (int i = 0; i < 17; i++) { float k = i / 16f, x = 6f + 138f * Mathf.Pow(k, 1.25f), far = Mathf.InverseLerp(0f, 0.2f, k); o[i] = new Vector2(x, -27f + far * (5.4f * Mathf.Sin(x * 0.13f + 1.2f * Mathf.Sin(u) + u) + 2f * Mathf.Sin(u * 3f + x * 0.21f) + 0.06f * x)); }
                return o;
            }, new[] { deep }, (r, e) => 0, 1f);
            await Slices.Breath;
            Smooth(-2f, Array.ConvertAll(sea, l => l.Mesh));
            // The lip of it breaking: tongues and fingers thrown forward, and the spray off them hung in the air.
            await Slices.Breath;
            Mesh bead = MeshKit.Keep("amber bead", () => Rounded(new Sculpt().With(k => k.Lump(Vector3.zero, new Vector3(1f, 1.15f, 1f), Quaternion.identity, 0f, 12, 8)).Done("amber bead")));
            await Slices.Breath;
            for (int c = 0; c < 2; c++)
                for (int r = 0; r < rows; r++)
                {
                    Vector2 lip = Curl(r)[10];
                    Transform n = Node("Breaking Lip", Vector3.zero);
                    var s = new Sculpt(); var d = new Sculpt();
                    for (int i = 0; i < 6; i++)
                    {
                        float z = (i - 2.5f + 0.5f * Hash(r * 6 + i, 426)) * period / rows / 6f, l = 0.8f + 5.4f * Hash(r * 6 + i, 427) * Hash(r * 6 + i, 425), a = (-58f + 50f * Hash(r * 6 + i, 428)) * Mathf.Deg2Rad;
                        // It throws outward along the wave's own turn, but never into the lane.
                        Vector3 p = new Vector3(lip.x, lip.y + 0.4f, z), q = p + new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * l * 0.6f, t = p + new Vector3(Mathf.Cos(a - 0.4f), Mathf.Sin(a - 0.4f), 0f) * l;
                        if (((Vector2)t).magnitude < 20f) { t = p + Vector3.up * 2f; q = p + Vector3.up; }
                        s.Tube(new[] { p + Vector3.up * 1.4f, q, t }, new[] { 0.8f, 0.42f, 0.1f }, 6);
                        for (int j = 0; j < 3; j++) { float size = 0.14f + 0.5f * Hash(r * 12 + i * 3 + j, 429) * Hash(r + j, 430); Vector3 b = t + new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * (1f + 2.6f * j * Hash(r + i, 431)) + Vector3.forward * 1.2f * j; if (((Vector2)b).magnitude > 18f) d.Lump(b, Vector3.one * size, Quaternion.identity, 0f, 7, 5); }
                    }
                    Part(n, "Fingers", Rounded(s.Done("lip")), foam, Vector3.zero, Vector3.zero, Vector3.one); Part(n, "Spray", d.Done("spray"), foam, Vector3.zero, Vector3.zero, Vector3.one);
                    Stream(n, new Vector3(0f, 0f, Back + c * period + r * period / rows));
                }
            await Slices.Breath;
            for (int i = 0; i < 46; i++) { float a = (15f + 60f * Hash(i, 432) + (i % 3 == 0 ? 290f : 0f)) * Mathf.Deg2Rad, size = 0.25f + 1.2f * Hash(i, 433) * Hash(i, 434); Stream("Spray", bead, i % 3 == 0 ? face : foam, Around(a, 19f + 26f * Hash(i, 435), Back + (i + 0.5f) * Span / 46f), new Vector3(0f, 0f, 90f * Hash(i, 436)), new Vector3(size, size * (1f + 0.8f * Hash(i, 437)), size)); }
            // A convoy that met it: one climbing its face, others riding the back of the swell, one down by the head.
            for (int i = 0; i < 7; i++)
            {
                await Slices.Breath;
                bool climbing = i % 3 == 0;
                Transform n = Node("Convoy", Vector3.zero);
                if (climbing) Float(n, i % 2, hull, works, house, lamp, new Vector3(-38f, -8f, 0f), Quaternion.Euler(-16f, 14f, -62f), 0.62f);
                else Float(n, i % 2, hull, works, house, lamp, new Vector3(38f + 26f * Hash(i, 438), -23f + 3f * Hash(i, 439), 0f), Quaternion.Euler(-14f + 26f * Hash(i, 440), 150f + 60f * Hash(i, 441), 24f * (Hash(i, 442) - 0.5f)), 0.8f + 0.35f * Hash(i, 443));
                Stream(n, new Vector3(0f, 0f, Back + (i + 0.5f) * Span / 7f));
            }
        }

        /// <summary>The head of the wave, end on, with the sun that was behind it when it stopped still coming through.</summary>
        Transform Breaker()
        {
            Transform end = Node("The Breaker", Vector3.zero);
            Material[] tone = Far(t => new Color(0.92f, 0.52f, 0.16f)), low = Far(t => new Color(0.6f, 0.32f, 0.1f));
            Material[] sun = { Distant(t => new Color(1f, 0.7f, 0.3f)), Distant(t => new Color(1f, 0.83f, 0.5f) * 1.15f), Distant(t => new Color(1f, 0.94f, 0.75f) * 1.4f) };
            var way = new Vector3(0.7f, 0.15f, -0.6f);
            for (int l = 0; l < 3; l++) { float r = 19f - l * 5f; var c = new Vector3(9f, 5f, 18f - l); Put(end, "Sun", sun[l], k => k.Tube(new[] { c, c + Vector3.forward * 0.5f }, new[] { r, r }, 40)); }
            // The wave as a horn: rounds of it winding in to where it closes.
            const int turns = 60, sides = 12;
            var s = new Sculpt();
            Vector3 Ring(int i, int k)
            {
                float u = i / (float)turns, a = Mathf.Lerp(-1.75f, 3.7f, u), r = Mathf.Lerp(62f, 21f, Mathf.Pow(u, 0.7f)), thick = Mathf.Lerp(17f, 2.2f, Mathf.Pow(u, 0.8f)), b = k % sides * Tunnel.TwoPi / sides;
                var c = new Vector3(9f - Mathf.Cos(a) * r * 1.05f * -1f * -1f, 3f + Mathf.Sin(a) * r * 0.82f, 8f);
                Vector3 o = new Vector3(-Mathf.Cos(a), Mathf.Sin(a) * 0.82f, 0f).normalized;
                return c + o * (thick * Mathf.Cos(b)) + Vector3.forward * (thick * 0.55f * Mathf.Sin(b));
            }
            for (int i = 0; i < turns; i++) for (int k = 0; k < sides; k++) { Vector3 m = (Ring(i, k) + Ring(i + 1, k + 1)) * 0.5f, c = (Ring(i, 0) + Ring(i, sides / 2)) * 0.5f; s.Face(Ring(i, k), Ring(i + 1, k), Ring(i + 1, k + 1), Ring(i, k + 1), m - c); }
            for (int i = 0; i < 26; i++)
            {
                // Fingers off its inner edge.
                float u = 0.42f + 0.58f * i / 25f; Vector3 p = Ring(Mathf.Min(turns, (int)(u * turns)), sides / 2), to = (new Vector3(9f, 3f, 8f) - p).normalized;
                s.Tube(new[] { p - to, p + to * 2.4f + Vector3.down * 0.6f, p + to * (4f + 3f * Hash(i, 444)) + Vector3.down * 2.4f }, new[] { 1.4f, 0.8f, 0.1f }, 6).Lump(p + to * (7f + 3f * Hash(i, 445)) + Vector3.down * 3.4f, Vector3.one * (0.4f + 0.5f * Hash(i, 446)), Quaternion.identity, 0f, 6, 4);
            }
            Relief(end, s.Done("breaker"), tone, way);
            var sea = new Sculpt();
            for (int l = 0; l < 4; l++) for (int i = 0; i < 40; i++) { Vector3 P(int j) { float x = (j - 20f) * 5.6f; return new Vector3(x, -33f + l * 4.6f + 3.2f * Mathf.Sin(x * 0.12f + l * 2f) + 1.2f * Mathf.Sin(x * 0.31f + l), 2f + l * 3f); } sea.Face(P(i), P(i + 1), P(i + 1) + new Vector3(0f, -22f, -2f), P(i) + new Vector3(0f, -22f, -2f), new Vector3(0f, 0.3f * (l % 2), -1f)); }
            Relief(end, sea.Done("far swell"), low, new Vector3(0.2f, 0.9f, -0.2f), 0.06f);
            Transform ship = Joint(end, new Vector3(-13f, -21f, 1f));
            ship.localRotation = Quaternion.Euler(-26f, 70f, 6f); ship.localScale = Vector3.one * 0.62f;
            foreach (Mesh m in Vessel(0)) Relief(ship, m, Far(t => new Color(0.26f, 0.13f, 0.06f)), Vector3.up, 0.1f);
            Veil air = Before(end);
            air.Glow(new Vector3(9f, 5f, 24f), new Vector3(190f, 170f, 1f), t => new Color(1f, 0.62f, 0.24f) * 0.5f);
            air.Glow(new Vector3(9f, 5f, -12f), new Vector3(90f, 90f, 1f), t => new Color(1f, 0.76f, 0.4f) * 0.2f);
            return end;
        }

        // ---------------------------------------------------------------- the lip

        /// <summary>The top of the whirl: the sea turned down over an edge, wound in ridges round the hole it goes in by.</summary>
        async void Lip()
        {
            Transform g = Node("Lip of the Well", Vector3.zero);
            Material[] resin = { Resin(0.2f, 0.18f), Resin(0.42f, 0.24f), Resin(0.8f, 0.34f) };
            const int around = 100, rings = 24;
            var kits = new[] { new Sculpt(), new Sculpt() };
            Vector3 P(int i, int k)
            {
                float a = i % around * Tunnel.TwoPi / around, v = k / (rings - 1f), r = Mathf.Lerp(17.4f, 92f, Mathf.Pow(v, 1.7f)), arm = Mathf.Sin(a * 5f - 7f * Mathf.Log(r / 15f));
                return Around(a, r + (k == 0 ? 0.6f * (1f + arm) : 0f), 6f - 11f * Mathf.Pow(1f - v, 0.6f) * Mathf.Clamp01(v * 5f) + (k == 0 ? 4f : 0f) - 2.4f * arm * Mathf.Clamp01(v * 6f));
            }
            await Slices.Breath;
            for (int i = 0; i < around; i++)
                for (int k = 0; k + 1 < rings; k++)
                {
                    Vector3 n = Vector3.Cross(P(i + 1, k) - P(i, k), P(i, k + 1) - P(i, k));
                    kits[0].Face(P(i, k), P(i + 1, k), P(i + 1, k + 1), P(i, k + 1), n.z > 0f ? -n : n);
                }
            // The throat, and the back of it, which is seen as it goes by.
            for (int i = 0; i < around; i++)
            {
                await Slices.Breath;
                float a = (i + 0.5f) * Tunnel.TwoPi / around; var into = new Vector3(-Mathf.Cos(a), -Mathf.Sin(a), 0f);
                Vector3 T(int j, float z, float r) => Around(j % around * Tunnel.TwoPi / around, r, z);
                kits[1].Face(P(i, 0), P(i + 1, 0), T(i + 1, 22f, 18.6f), T(i, 22f, 18.6f), into).Face(T(i, 22f, 18.6f), T(i + 1, 22f, 18.6f), T(i + 1, 24f, 92f), T(i, 24f, 92f), Vector3.forward);
            }
            await Slices.Breath;
            Part(g, "Whirl", Rounded(kits[0].Done("whirl")), resin[1], Vector3.zero, Vector3.zero, Vector3.one);
            await Slices.Breath;
            Part(g, "Throat", kits[1].Done("whirl throat"), resin[0], Vector3.zero, Vector3.zero, Vector3.one);
            // Crests of its arms, and wreckage going round with them.
            var crest = new Sculpt(); var junk = new Sculpt();
            for (int arm = 0; arm < 5; arm++)
            {
                await Slices.Breath;
                var p = new Vector3[16]; var r = new float[16];
                for (int j = 0; j < 16; j++) { float far = Mathf.Lerp(18.8f, 74f, j / 15f), a = (arm * Tunnel.TwoPi + 0.5f * Mathf.PI + 7f * Mathf.Log(far / 15f)) / 5f; p[j] = Around(a, far, -6.6f + 5f * j / 15f); r[j] = j == 0 ? 0.5f : 1.3f * (1f - 0.5f * j / 15f); }
                crest.Tube(p, r, 8);
            }
            await Slices.Breath;
            for (int i = 0; i < 26; i++) { float a = i * 2.399f, r = 23f + 34f * Hash(i, 447); junk.Box(Around(a, r, -9f - 2f * Hash(i, 448)), new Vector3(0.8f + 3f * Hash(i, 449), 0.4f, 1.4f + 2f * Hash(i, 450)), Quaternion.Euler(80f * Hash(i, 451), 50f * i, a * Mathf.Rad2Deg)); }
            await Slices.Breath;
            Part(g, "Crests", Rounded(crest.Done("whirl crests")), resin[2], Vector3.zero, Vector3.zero, Vector3.one);
            await Slices.Breath;
            Part(g, "Wreckage", junk.Done("whirl wreckage"), Dead(0.8f), Vector3.zero, Vector3.zero, Vector3.one);
            await Slices.Breath;
            Portal(g, 0f);
        }

        // ---------------------------------------------------------------- the Well

        async void Well()
        {
            Material[] resin = { Resin(0.22f, 0.2f), Resin(0.45f, 0.26f), Resin(0.85f, 0.36f) };
            Material hull = Dead(0.95f), works = Dead(0.55f), house = Rooms(t => new Color(0.12f, 0.08f, 0.09f), new Color(1.1f, 0.6f, 0.25f), 8f), lamp = Shine(t => new Color(1f, 0.66f, 0.3f) * 1.3f), vein = Shine(t => t.Accent * 0.75f);
            const int bands = 7, per = 8, rows = bands * per, round = 40;
            const float period = Span * 0.5f;
            // Ring behind ring: each is a wave that was running in, steep on the side it ran toward, none of them quite round.
            Vector2[] Round(int r)
            {
                float u = r % rows / (float)per, f = u - Mathf.Floor(u); int b = (int)u % bands;
                float swell = Mathf.Pow(Mathf.Sin(Mathf.PI * Mathf.Pow(f, 0.62f)), 2f), deep = 9f + 6f * Hash(b, 452);
                var o = new Vector2[round + 1];
                for (int i = 0; i <= round; i++) { float a = i % round * Tunnel.TwoPi / round, wall = 45f + 3f * Mathf.Sin(a * 2f + b * 1.7f) - deep * swell * (0.8f + 0.3f * Mathf.Sin(a * 3f + b * 2.1f)); o[i] = new Vector2(Mathf.Cos(a) * wall, Mathf.Sin(a) * wall); }
                return o;
            }
            await Slices.Breath;
            Length[] tube = Loft("Rings", period, rows, Round, new[] { resin[0] }, (r, e) => 0, 1f);
            await Slices.Breath;
            Smooth(-2f, Array.ConvertAll(tube, l => l.Mesh));
            // The crest of each ring, thin enough to let the light in, with drops pulled off it.
            await Slices.Breath;
            for (int c = 0; c < 2; c++)
                for (int b = 0; b < bands; b++)
                {
                    Vector2[] line = Round(b * per + 3);
                    Transform n = Node("Crest", Vector3.zero);
                    var s = new Sculpt();
                    var p = new Vector3[round + 1]; var w = new float[round + 1];
                    for (int i = 0; i <= round; i++) { p[i] = (Vector3)(line[i] * 0.985f); w[i] = 0.5f + 0.35f * Mathf.Sin(i % round * 0.9f + b); }
                    s.Tube(p, w, 6);
                    for (int i = 0; i < 16; i++) { int at = (int)(Hash(b * 16 + i, 453) * round); Vector3 q = (Vector3)(line[at] * 0.98f), into = -q.normalized; float l = 1.6f + 4.6f * Hash(b * 16 + i, 454); s.Tube(new[] { q, q + into * l * 0.6f + Vector3.back * l * 0.4f, q + into * l + Vector3.back * l * 1.1f }, new[] { 0.9f, 0.4f, 0.12f }, 6).Lump(q + into * (l + 0.9f) + Vector3.back * (l * 1.1f + 1f), Vector3.one * (0.22f + 0.4f * Hash(i, 455)), Quaternion.identity, 0f, 6, 4); }
                    Part(n, "Crest", Rounded(s.Done("ring crest")), resin[b % 3 == 0 ? 2 : 1], Vector3.zero, Vector3.zero, Vector3.one);
                    Stream(n, new Vector3(0f, 0f, Back + c * period + (b * per + 3) * period / rows));
                }
            // What was going round: ships broadside to the fall, half sunk in a ring; hull plates and spars in their wakes.
            for (int i = 0; i < 9; i++)
            {
                await Slices.Breath;
                float a = i * 2.399f + 0.5f;
                Transform n = Node("Caught Ship", Vector3.zero), h = Joint(n, Around(a, 33.5f, 0f));
                h.localRotation = Quaternion.LookRotation(new Vector3(-Mathf.Sin(a), Mathf.Cos(a), 0.5f), new Vector3(-Mathf.Cos(a), -Mathf.Sin(a), 0f)) * Quaternion.Euler(0f, 0f, 26f * (Hash(i, 456) - 0.5f));
                Float(h, i % 2, hull, works, house, lamp, new Vector3(0f, -4.4f, 0f), Quaternion.identity, 0.5f + 0.2f * Hash(i, 457));
                Stream(n, new Vector3(0f, 0f, Back + (i + 0.5f) * Span / 9f));
            }
            await Slices.Breath;
            Mesh plate = MeshKit.Keep("caught plate", () => new Sculpt().With(k => { k.Box(Vector3.zero, new Vector3(2.6f, 0.16f, 1.8f)); for (int e = -1; e <= 1; e++) k.Box(new Vector3(e * 0.9f, 0.2f, 0f), new Vector3(0.14f, 0.3f, 1.9f)); k.Beam(new Vector3(1.2f, 0.1f, 0.6f), new Vector3(2.4f, 0.7f, 0.9f), 0.14f); }).Done("caught plate"));
            for (int i = 0; i < 54; i++)
            {
                await Slices.Breath;
                // Along a spiral, so that they lie in streams.
                float z = (i + 0.5f) * Span / 54f, a = z * Tunnel.TwoPi * 3f / Span + (i % 3) * 2.094f + 0.3f * (Hash(i, 458) - 0.5f), size = 0.4f + 1.1f * Hash(i, 459);
                Stream("Plate", plate, i % 2 == 0 ? hull : works, Around(a, 20.5f + 8f * Hash(i, 460), Back + z), new Vector3(90f * Hash(i, 461), 360f * Hash(i, 462), a * Mathf.Rad2Deg), Vector3.one * size);
            }
            // Lines of the bead's own light drawn down the walls.
            Transform v = Node("Veins", Vector3.zero);
            Put(v, "Veins", vein, k => { for (int l = 0; l < 3; l++) for (int j = 0; j < 40; j++) { Vector3 At(int q) { float u = q / 40f; return Around(u * Tunnel.TwoPi + l * 2.094f, 30.5f + 1.5f * Mathf.Sin(u * Tunnel.TwoPi * 3f + l), u * period); } if (Hash(j + l * 40, 463) > 0.3f) k.Beam(At(j), At(j + 1), 0.13f); } });
            await Slices.Breath;
            Strew(v, period);
        }

        /// <summary>The bottom of the Well: a black bead in a violet rim, and the light that is going into it standing round it in arcs.</summary>
        Transform DarkBead()
        {
            Transform end = Node("The Dark Bead", Vector3.zero);
            var at = new Vector3(0f, 2f, 0f);
            Material black = Distant(t => t.Background * 0.25f), rim = Distant(t => new Color(0.75f, 0.5f, 1f) * 1.5f), violet = Distant(t => Bead * 0.75f);
            Material[] gold = { Distant(t => new Color(0.4f, 0.16f, 0.1f)), Distant(t => new Color(0.66f, 0.3f, 0.12f)), Distant(t => new Color(0.95f, 0.52f, 0.2f)), Distant(t => new Color(1f, 0.74f, 0.4f) * 1.1f) };
            Material[] tone = Far(t => new Color(0.42f, 0.2f, 0.16f));
            Put(end, "Bead", black, k => k.Tube(new[] { at + Vector3.back * 9f, at + Vector3.back * 8.5f }, new[] { 11f, 11f }, 44));
            Put(end, "Rim", rim, k => k.Hoop(at + Vector3.back * 8.8f, Vector3.right, Vector3.up, 11.3f, 0.36f, 56, 5));
            Put(end, "Violet", violet, k => { k.Hoop(at + Vector3.back * 7.6f, Vector3.right, Vector3.up, 12.8f, 0.7f, 56, 5); for (int i = 0; i < 40; i++) { float a = i * Tunnel.TwoPi / 40f, l = 1f + 4f * Hash(i, 464); k.Tube(new[] { at + Around(a, 12.6f, -7.4f), at + Around(a + 0.1f, 13.6f + l * 0.5f, -7f), at + Around(a + 0.24f, 13.4f + l, -6.6f) }, new[] { 0.44f, 0.3f, 0f }, 4); } });
            // The disc it is drawing down, seen a little from above: arc after arc, broken, brightest near in.
            for (int h = 0; h < 4; h++)
                Put(end, "Arcs", gold[h], k =>
                {
                    for (int i = 0; i < 60; i++)
                    {
                        if (i % 4 != h) continue;
                        float u = (i / 4 + Hash(i, 465)) / 15f, r = Mathf.Lerp(52f - h * 9f, 15f + (3 - h) * 2.4f, u), from = Hash(i, 466) * Tunnel.TwoPi, sweep = 0.7f + 2f * Hash(i, 467), thick = 0.22f + 0.5f * Hash(i, 468);
                        int n = 18; Vector3 A(int j) { float a = from + sweep * j / n, q = r * (1f - 0.1f * j / n); return at + new Vector3(Mathf.Cos(a) * q, Mathf.Sin(a) * q * 0.34f + 0.2f * Mathf.Cos(a) * q + h * 0.95f, -3f - h * 0.5f + Mathf.Sin(a) * q * 0.5f); }
                        for (int j = 0; j < n; j++) k.Beam(A(j), A(j + 1), thick * (1f - Mathf.Abs(j / (float)n - 0.5f)));
                    }
                });
            // Rings of the Well closing in on it, dark, one inside another.
            var s = new Sculpt();
            for (int l = 0; l < 5; l++)
            {
                const int n = 48; float r = 34f + l * 13f, z = 34f - l * 5f;
                float In(int i) { float a = i % n * Tunnel.TwoPi / n; return r + 1.8f * Mathf.Sin(a * 3f + l * 2f) + 1f * Mathf.Sin(a * 7f + l); }
                for (int i = 0; i < n; i++)
                {
                    float a = i * Tunnel.TwoPi / n, b = (i + 1f) * Tunnel.TwoPi / n;
                    s.Face(at + Around(a, In(i), z), at + Around(b, In(i + 1), z), at + Around(b, In(i + 1) + 4f, z - 3.4f), at + Around(a, In(i) + 4f, z - 3.4f), Around(a, -0.8f, -1f)).Face(at + Around(a, In(i) + 4f, z - 3.4f), at + Around(b, In(i + 1) + 4f, z - 3.4f), at + Around(b, r + 17f, z + 1f), at + Around(a, r + 17f, z + 1f), Around(a, 0.7f, -1f));
                }
            }
            Relief(end, s.Done("rings below"), tone, new Vector3(-0.5f, 0.75f, -0.4f), 0.06f);
            Veil air = Before(end);
            air.Glow(at + Vector3.forward * 36f, new Vector3(110f, 110f, 1f), t => new Color(0.7f, 0.26f, 0.5f) * 0.5f);
            air.Glow(at + Vector3.back * 6f, new Vector3(76f, 44f, 1f), t => new Color(1f, 0.5f, 0.2f) * 0.2f);
            return end;
        }
    }
}
