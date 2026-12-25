using System;
using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Stage 57, Stained Void (RSG-T280): a hall with no floor, walled in coloured glass. The Lancets, a nave of tall windows with
    /// the light coming down through them in shafts, and in the glass at its end a Relay cruiser, the Meridian. Through the
    /// tracery of a wheel to the Wheelwrights, where rose windows hang on chains and turn, one of them a pane short. And out by a
    /// hole in the wall to the Fallen Lights, frames standing empty in a pale mist; pale, for Sunlance is black.
    /// </summary>
    public sealed class StainedVoid : LandPlace
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() => Biomes.Own<StainedVoid>(57);

        protected override District[] Stretch() => new[]
        {
            new District
            {
                Name = "The Lancets", Build = Nave, Mark = EastWindow, Closed = true,
                Look = t =>
                {
                    t.Rock = new Color(0.38f, 0.31f, 0.4f); t.Accent = new Color(1f, 0.6f, 0.52f);
                    t.Fog = new Color(0.085f, 0.05f, 0.11f); t.Background = new Color(0.026f, 0.015f, 0.042f);
                    t.FogStart = 32f; t.FogEnd = 160f;
                },
                Air = new Surrounds.Place()
            },
            new District
            {
                Name = "The Wheelwrights", From = 0.3f, Gate = Tracery, Build = Wheels, Mark = GreatRose,
                Look = t =>
                {
                    t.Rock = new Color(0.27f, 0.33f, 0.42f); t.Accent = new Color(0.55f, 0.82f, 1f);
                    t.Fog = new Color(0.035f, 0.06f, 0.115f); t.Background = new Color(0.01f, 0.018f, 0.042f);
                    t.FogStart = 30f; t.FogEnd = 158f;
                },
                Air = new Surrounds.Place { Banks = 20, Thick = 0.22f, Size = 30f }
            },
            new District
            {
                Name = "The Fallen Lights", From = 0.62f, Gate = Breach, Build = Fallen, Mark = LastFrame, Up = 2f,
                Look = t =>
                {
                    t.Rock = new Color(0.46f, 0.42f, 0.48f); t.Accent = new Color(1f, 0.86f, 0.78f);
                    t.Fog = new Color(0.31f, 0.275f, 0.335f); t.Background = new Color(0.235f, 0.21f, 0.275f);
                    t.FogStart = 30f; t.FogEnd = 165f;
                },
                Air = new Surrounds.Place { Banks = 34, Thick = 0.3f, Size = 36f, Pale = 0.2f, From = 190f, To = 345f }
            }
        };

        // ---------------------------------------------------------------- glass

        // Deep pot colours and one that is nearly clear: rose, ruby, blue, night blue, gold, sea green, violet, clear.
        static readonly Color[] Pots =
        {
            new Color(0.72f, 0.2f, 0.3f), new Color(0.42f, 0.04f, 0.09f), new Color(0.1f, 0.27f, 0.68f), new Color(0.045f, 0.09f, 0.34f),
            new Color(0.78f, 0.48f, 0.13f), new Color(0.08f, 0.42f, 0.38f), new Color(0.33f, 0.13f, 0.5f), new Color(0.8f, 0.74f, 0.66f)
        };
        const int Clear_ = 7;

        /// <summary>The leads first, then the eight glasses.</summary>
        Material[] Panes(Material lead, float bright, float wash = 0f, bool far = false)
        {
            var m = new Material[Pots.Length + 1];
            m[0] = lead;
            for (int i = 0; i < Pots.Length; i++) { Color c = Pots[i]; Func<Theme, Color> mix = t => Color.Lerp(c, t.Fog, wash) * bright; m[i + 1] = far ? Distant(mix) : Shine(mix); }
            return m;
        }

        /// <summary>Half the width of a pointed light at a height: straight up to where it springs, then two arcs meeting.</summary>
        static float Light(float half, float spring, float y) => y <= spring ? half : Mathf.Max(0f, Mathf.Sqrt(Mathf.Max(0f, 4f * half * half - (y - spring) * (y - spring))) - half);
        static float Peak(float half, float spring) => spring + 1.732f * half;

        /// <summary>
        /// One pointed window, leaded: put sets a place in it, across and up, where it stands; face is the way it looks. pot picks each
        /// pane's glass, or -1 where there is none.
        /// </summary>
        static void Leaded(Sculpt[] s, float half, float foot, float spring, int across, int up, Func<float, float, Vector3> put, Vector3 face, int seed, float lead, Func<float, float, int, int> pot)
        {
            float top = Peak(half, spring);
            Vector2 At(int i, int j)
            {
                bool inside = i > 0 && i < across && j > 0 && j < up;
                float v = j / (float)up, y = Mathf.Lerp(foot, top, v) + (inside ? (Hash(i * 7 + j, seed) - 0.5f) * 0.55f * (top - foot) / up : 0f);
                return new Vector2((i / (float)across * 2f - 1f + (inside ? (Hash(i + j * 11, seed + 1) - 0.5f) * 0.9f / across : 0f)) * Light(half, spring, y), y);
            }
            Vector3 P(Vector2 p) => put(p.x, p.y);
            for (int i = 0; i < across; i++)
                for (int j = 0; j < up; j++)
                {
                    Vector2 a = At(i, j), b = At(i + 1, j), c = At(i + 1, j + 1), d = At(i, j + 1), mid = (a + b + c + d) * 0.25f;
                    int one = pot(mid.x, mid.y, i * 31 + j), two = Hash(i * 5 + j * 3, seed + 2) > 0.55f ? pot(mid.x + 0.01f, mid.y, i * 31 + j + 500) : one;
                    // Now and then a lead goes corner to corner, with another glass past it.
                    if (one >= 0) kitTri(s[one + 1], P(a), P(b), P(c), face);
                    if (two >= 0) kitTri(s[two + 1], P(a), P(c), P(d), face);
                    if (one < 0 && two < 0) continue;
                    if (one != two) s[0].Beam(P(a), P(c), lead * 0.8f);
                    if (j > 0) s[0].Beam(P(a), P(b), lead);
                    if (i > 0) s[0].Beam(P(a), P(d), lead);
                }
        }
        static void kitTri(Sculpt s, Vector3 a, Vector3 b, Vector3 c, Vector3 face) => s.Face(a, b, c, (a + c) * 0.5f, face);

        /// <summary>The stone round a pointed window.</summary>
        static void Frame(Sculpt s, float half, float foot, float spring, Func<float, float, Vector3> put, float thick, int bits = 9)
        {
            for (int e = -1; e <= 1; e += 2)
            {
                s.Beam(put(e * half, foot), put(e * half, spring), thick);
                for (int k = 0; k < bits; k++) { float a = k / (float)bits * Mathf.PI / 3f, b = (k + 1) / (float)bits * Mathf.PI / 3f; s.Beam(put(e * half * (2f * Mathf.Cos(a) - 1f), spring + 2f * half * Mathf.Sin(a)), put(e * half * (2f * Mathf.Cos(b) - 1f), spring + 2f * half * Mathf.Sin(b)), thick); }
            }
            s.Beam(put(-half, foot), put(half, foot), thick);
        }

        /// <summary>A rose window facing back up the rail: rings of panes between spokes, petals at the rim. gone is the pane it lacks.</summary>
        static void Rose(Sculpt[] s, float size, int spokes, int seed, float lead, int gone, int facing = -1)
        {
            float[] ring = { 0.12f, 0.3f, 0.52f, 0.74f, 0.94f };
            var face = new Vector3(0f, 0f, facing);
            int n = 0;
            for (int r = 0; r + 1 < ring.Length; r++)
            {
                int cut = r == 0 ? spokes : spokes * 2, bits = r == 0 ? 2 : 1;
                int first = (r * 2 + seed) % 7, second = (r * 2 + seed + 3) % 7;
                for (int k = 0; k < cut; k++)
                {
                    float a = k * Tunnel.TwoPi / cut, step = Tunnel.TwoPi / cut, lo = ring[r] * size, hi = ring[r + 1] * size;
                    int pot = r == 2 && k % 2 == 0 ? Clear_ : k % 2 == 0 ? first : second;
                    bool none = ++n == gone;
                    for (int b = 0; b < bits; b++)
                    {
                        float a0 = a + step * b / bits, a1 = a + step * (b + 1) / bits;
                        // A petal: its outer edge bows, and a small eye of other glass sits in the bow.
                        Vector3 p0 = Around(a0, lo, 0f), p1 = Around(a1, lo, 0f), q0 = Around(a0, hi, 0f), q1 = Around(a1, hi, 0f), m = Around((a0 + a1) * 0.5f, Mathf.Lerp(lo, hi, 0.62f), 0f);
                        if (!none)
                        {
                            s[pot + 1].Face(p0, p1, m, (p0 + m) * 0.5f, face);
                            s[pot + 1].Face(p0, m, q0, (p0 + q0) * 0.5f, face).Face(p1, q1, m, (p1 + m) * 0.5f, face);
                            s[(pot + 2) % 7 + 1].Face(m, q0, q1, (m + q1) * 0.5f, face);
                            s[0].Beam(m, q0, lead * 0.6f).Beam(m, q1, lead * 0.6f);
                        }
                        s[0].Beam(q0, q1, r == 3 ? lead * 2.4f : lead);
                        if (r == 0) s[0].Beam(p0, p1, lead * 1.4f);
                    }
                    s[0].Beam(Around(a, lo, 0f), Around(a, hi, 0f), k % 2 == 0 ? lead * 1.5f : lead);
                }
            }
            for (int k = 0; k < 48; k++) { float a = k * Tunnel.TwoPi / 48f; s[0].Beam(Around(a, size, 0f), Around(a + Tunnel.TwoPi / 48f, size, 0f), lead * 3.2f); }
            s[0].Lathe(new[] { new Vector2(0f, 0.6f), new Vector2(size * 0.07f, 0.5f), new Vector2(size * 0.12f, 0f), new Vector2(size * 0.07f, -0.5f), new Vector2(0f, -0.6f) }, 16, Vector3.zero, Quaternion.Euler(90f, 0f, 0f));
        }

        Material Walling(float how, float tile = 17f) => Solid(t => t.Rock * how, 0.08f, Surface.Rock, tile);

        readonly List<(Transform T, float Rate, float Late)> turning = new List<(Transform, float, float)>();
        readonly List<(Item It, float Late)> adrift = new List<(Item, float)>();

        protected override void Stir(float dt)
        {
            foreach (var w in turning) w.T.localRotation = Quaternion.Euler(0f, 0f, Clock * w.Rate + w.Late);
            foreach (var a in adrift) a.It.T.localPosition += new Vector3(0f, 1.4f * Mathf.Sin(Clock * 0.23f + a.Late), 0f);
        }

        // ---------------------------------------------------------------- the Lancets

        void Nave()
        {
            Material stone = Walling(0.4f), rib = Walling(0.54f, 9f), dark = Walling(0.2f), lead = Solid(t => t.Background * 0.7f, 0.02f);
            Material[] glass = Panes(lead, 0.95f);
            const float bay = Span / 10f;
            for (int s = -1; s <= 1; s += 2)
            {
                float side = s;
                Sweep("Nave", Half, 10, z => new[] { new Vector2(side * 26f, -80f), new Vector2(side * 26f, -21f), new Vector2(side * 26f, 20f), new Vector2(side * 23f, 26f), new Vector2(side * 14f, 33f), new Vector2(0f, 38f) }, new[] { dark }, (r, e) => 0, side, false);
            }
            Vector3 Put(float across, float up) => new Vector3(25f, up, across);
            var windows = new Mesh[3][];
            for (int v = 0; v < 3; v++)
            {
                int seed = v * 17 + 500;
                Sculpt[] s = Sculpts(Pots.Length + 1);
                for (int e = -1; e <= 1; e += 2)
                {
                    float mid = e * 3.7f;
                    // A border of one colour, medallions up the middle of another ground.
                    Leaded(s, 3.3f, -17f, 5.5f, 5, 17, (a, y) => Put(a + mid, y), Vector3.left, seed + e, 0.2f, (a, y, k) =>
                    {
                        float h = Hash(k, seed), rest = Mathf.Abs(Mathf.Repeat(y + 17f, 7.4f) - 3.7f);
                        if (Mathf.Abs(a) > 2f) return v == 0 ? (h > 0.75f ? 4 : 1) : v == 1 ? (h > 0.7f ? 7 : 3) : h > 0.7f ? 5 : 6;
                        if (rest < 1.7f) return h > 0.72f ? Clear_ : v == 1 ? 0 : 4;
                        return v == 0 ? (h > 0.6f ? 3 : 2) : v == 1 ? (h > 0.6f ? 6 : 2) : h > 0.55f ? 0 : 1;
                    });
                }
                // A small wheel in the head of the pair.
                Sculpt[] eye = s;
                for (int k = 0; k < 8; k++)
                {
                    float a = k * Mathf.PI / 4f, b = a + Mathf.PI / 4f;
                    Vector3 c = Put(0f, 13.6f), p = Put(Mathf.Cos(a) * 2.6f, 13.6f + Mathf.Sin(a) * 2.6f), q = Put(Mathf.Cos(b) * 2.6f, 13.6f + Mathf.Sin(b) * 2.6f);
                    kitTri(eye[(k % 2 == 0 ? 4 : v * 2) + 1], c, p, q, Vector3.left);
                    eye[0].Beam(c, p, 0.2f).Beam(p, q, 0.34f);
                }
                windows[v] = Cast("Lancets", false, s);
            }
            Sculpt[] w = Sculpts(2);
            for (int e = -1; e <= 1; e += 2) { float mid = e * 3.7f; Frame(w[1], 3.5f, -17f, 5.5f, (a, y) => Put(a + mid, y) + Vector3.left * 0.3f, 0.6f); }
            Frame(w[0], 8f, -18f, 6f, (a, y) => Put(a, y) + Vector3.left * 0.7f, 1.2f);
            w[0].Box(new Vector3(24.4f, -19.4f, 0f), new Vector3(3.4f, 1.4f, bay)).Box(new Vector3(24.8f, -21f, 0f), new Vector3(2.4f, 1.8f, bay));
            // Under the sill a blind arcade, going down out of the light.
            for (int k = -2; k <= 2; k++) { w[0].Tube(new[] { new Vector3(24.8f, -60f, k * 4.4f), new Vector3(24.8f, -28f, k * 4.4f) }, new[] { 0.6f, 0.6f }, 8); if (k < 2) { float at = (k + 0.5f) * 4.4f; Frame(w[0], 1.9f, -29f, -27.6f, (a, y) => new Vector3(24.8f, y, a + at), 0.5f, 5); } }
            Mesh[] masonry = Cast("Window Stone", false, w);
            for (int i = 0; i < 20; i++)
            {
                float side = i % 2 * 2f - 1f, z = (i / 2 + 0.5f) * bay;
                Set("Lancets", windows[(i / 2 + i % 2 * 2) % 3], glass, z, 0f, side < 0f);
                Set("Window Stone", masonry, new[] { stone, rib }, z, 0f, side < 0f);
            }
            // Piers of clustered shafts between them, and the ribs they throw across.
            Sculpt[] p2 = Sculpts(2);
            for (int e = -1; e <= 1; e += 2)
            {
                p2[0].Tube(new[] { new Vector3(e * 23.4f, -80f, 0f), new Vector3(e * 23.4f, 12f, 0f) }, new[] { 2f, 1.9f }, 12);
                for (int k = 0; k < 5; k++) { float a = Mathf.PI * (0.5f + k * 0.25f); Vector3 c = new Vector3(e * (23.4f + Mathf.Cos(a) * 2.2f), 0f, Mathf.Sin(a) * 2.2f); p2[1].Tube(new[] { c + Vector3.down * 80f, c + Vector3.up * 9.6f }, new[] { 0.52f, 0.5f }, 9); }
                p2[1].Lathe(new[] { new Vector2(2.6f, 9.2f), new Vector2(3f, 9.8f), new Vector2(2.7f, 10.4f), new Vector2(3.5f, 12f), new Vector2(3.5f, 12.6f), new Vector2(0f, 12.6f) }, 14, new Vector3(e * 23.4f, 0f, 0f), Quaternion.identity);
                foreach (float y in new[] { -8f, -20f, -34f }) p2[1].Lathe(new[] { new Vector2(2.5f, y), new Vector2(3f, y + 0.35f), new Vector2(3f, y + 0.8f), new Vector2(2.5f, y + 1.1f) }, 14, new Vector3(e * 23.4f, 0f, 0f), Quaternion.identity);
                // One straight over, and one each way to the crown of the next bay.
                for (int way = -1; way <= 1; way++)
                {
                    var line = new Vector3[11];
                    var fat = new float[11];
                    for (int k = 0; k <= 10; k++) { float a = k / 10f * 1.2f; line[k] = new Vector3(e * Mathf.Lerp(23.4f, 0f, k / 10f), 12f + 23f * Mathf.Sin(a) / Mathf.Sin(1.2f), way * bay * 0.5f * k / 10f); fat[k] = way == 0 ? 0.75f : 0.5f; }
                    p2[1].Tube(line, fat, 7);
                }
            }
            for (int e = -1; e <= 1; e += 2) p2[1].Lump(new Vector3(0f, 34.4f, e * bay * 0.5f), new Vector3(1.5f, 1.4f, 1.5f), Quaternion.identity, 0f, 10, 6);
            Mesh[] piers = Cast("Piers", true, p2);
            for (int i = 0; i < 10; i++) Set("Piers", piers, new[] { stone, rib }, i * bay);
            // The light, coming down slantwise from every window and going out in the drop.
            for (int i = 0; i < 20; i++)
            {
                float side = i % 2 * 2f - 1f;
                Color c = new[] { Pots[0], Pots[2], Pots[4], Pots[6] }[(i * 3 + i / 4) % 4];
                Card(true, i, new Vector3(side * 13f, -6f, (i / 2 + 0.5f) * bay), new Vector3(0f, 0f, side * -38f), new Vector2(11f, 48f), 0.2f, t => c * 1.2f, 0.25f);
            }
            for (int i = 0; i < 16; i++) { Color c = Pots[i % 2 == 0 ? 6 : 0]; Card(false, i, new Vector3((i % 2 * 2f - 1f) * (4f + 16f * Hash(i, 520)), -31f - 7f * Hash(i, 521), (i + 0.5f) * Span / 16f), Vector3.zero, new Vector2(22f, 8f), 0.42f, t => Color.Lerp(t.Fog, c, 0.16f), 0.4f); }
            Flecks(Shine(t => t.Accent * 0.55f), 8, 18, 0.05f, 14.5f, 22f, 2f);
        }

        Material Lit(Color of) => Ramp(t => Color.Lerp(t.Background, t.Fog, 0.4f) * 0.8f, t => Color.Lerp(t.Fog, of, 0.12f), t => Color.Lerp(t.Fog, of, 0.36f), t => Color.Lerp(t.Fog, of, 0.68f), t => of);

        /// <summary>What the Meridian looks like from her side, drawn in glass: long hull, tower aft, a prow that dips.</summary>
        static bool Meridian(float x, float y)
        {
            float u = Mathf.InverseLerp(-19f, 20f, x);
            if (u <= 0f || u >= 1f) return false;
            float up = u < 0.2f ? 2.6f : u < 0.42f ? 7.4f - 8f * Mathf.Abs(u - 0.31f) : Mathf.Lerp(3.2f, 0.4f, Mathf.InverseLerp(0.42f, 1f, u)), down = Mathf.Lerp(-3.6f, -0.6f, u * u);
            return y < up && y > down;
        }

        /// <summary>The landmark of the nave: five tall lights in the wall that ends it, and the ship across them.</summary>
        Transform EastWindow()
        {
            Transform on = Node("East Window", Vector3.zero);
            Material[] glass = Panes(Distant(t => t.Background * 0.8f), 1.05f, 0.1f, true);
            Sculpt[] s = Sculpts(Pots.Length + 1);
            var stone = new Sculpt();
            float[] x = { -19f, -9.6f, 0f, 9.6f, 19f }, springs = { 0f, 9f, 15f, 9f, 0f };
            for (int i = 0; i < 5; i++)
            {
                float at = x[i];
                int n = i;
                Leaded(s, 4.1f, -27f, springs[i], 6, 24, (a, y) => new Vector3(at + a, y, 0f), Vector3.back, i * 9 + 530, 0.24f, (a, y, k) =>
                {
                    float h = Hash(k, n + 540), wx = at + a, wy = y + 3f;
                    if (Meridian(wx, wy)) return h > 0.86f ? 4 : Clear_;
                    if (Mathf.Abs(a) > 3f) return h > 0.7f ? 4 : 1;
                    // Sea of blues below her, a rose sky and gold over.
                    return wy < 0f ? (h > 0.8f ? 5 : h > 0.4f ? 3 : 2) : wy < 12f ? (h > 0.6f ? 6 : h > 0.25f ? 0 : 1) : h > 0.55f ? 4 : 0;
                });
                Frame(stone, 4.5f, -28f, springs[i], (a, y) => new Vector3(at + a, y, -0.6f), 1.1f);
                stone.Tube(new[] { new Vector3(at - 4.8f, -90f, -1f), new Vector3(at - 4.8f, springs[i], -1f) }, new[] { 0.8f, 0.7f }, 9).Tube(new[] { new Vector3(at + 4.8f, -90f, -1f), new Vector3(at + 4.8f, springs[i], -1f) }, new[] { 0.8f, 0.7f }, 9);
            }
            stone.Box(new Vector3(0f, -29.5f, -1f), new Vector3(60f, 2f, 4f)).Box(new Vector3(0f, -62f, 1f), new Vector3(60f, 62f, 2f));
            for (int k = -6; k <= 6; k++) stone.Beam(new Vector3(4.6f * k, -90f, -0.4f), new Vector3(4.6f * k, -31f, -0.4f), 0.9f);
            // The wall above, stepped back from the heads of the lights.
            Mesh wall = Modelling.Sheet("east wall", 40, 8, (i, j) =>
            {
                float wx = Mathf.Lerp(-32f, 32f, i / 40f), low = -30f;
                for (int k = 0; k < 5; k++) { float a = Mathf.Abs(wx - x[k]); if (a < 4.5f) low = Mathf.Max(low, springs[k] + Mathf.Sqrt(Mathf.Max(0f, 81f - (a + 4.5f) * (a + 4.5f)))); }
                if (low < -20f) for (int k = 0; k < 5; k++) if (Mathf.Abs(wx - x[k]) < 5.4f) low = Mathf.Max(low, springs[k]);
                return new Vector3(wx, Mathf.Lerp(low, 48f, j / 8f), 1.4f);
            }, Vector3.back);
            Material ramp = Lit(new Color(0.42f, 0.33f, 0.42f));
            Rocky(Joint(on, Vector3.zero), wall, ramp, new Vector3(0f, 0.5f, -0.4f), p => -0.3f);
            Rocky(Joint(on, Vector3.zero), stone.Done("east tracery"), ramp, new Vector3(-0.6f, 0.6f, -0.5f));
            for (int i = 0; i < s.Length; i++) { Mesh m = s[i].Done("east glass"); if (m.vertexCount > 0) MeshKit.Child(on, "Glass", m, glass[i], Vector3.zero, Vector3.zero); }
            Veil v = Before(on);
            v.Glow(new Vector3(0f, 2f, -10f), new Vector3(64f, 70f, 1f), t => t.Accent * 0.16f);
            for (int i = 0; i < 5; i++) v.Cloud(Look.CloudCard(i), false, new Vector3(-24f + 12f * i, -36f, -12f), new Vector3(18f, 9f, 1f), t => { Color c = Color.Lerp(t.Fog, t.Accent, 0.12f); c.a = 0.75f; return c; });
            return on;
        }

        // ---------------------------------------------------------------- through a wheel's tracery

        Material[] cold;
        Material blue, bluer, iron;

        void Tracery()
        {
            Transform g = Hole("Tracery", new[] { bluer, blue }, (a, u) => 16.4f + 1.4f * Mathf.Abs(u - 0.5f), a => 78f, -5f, 5f, 0.1f, (a, r, face) => face == 0 ? 1 : 0, false);
            Sculpt[] s = Sculpts(Pots.Length + 1);
            var ribs = new Sculpt();
            const float z = -5.6f;
            for (int k = 0; k < 16; k++)
            {
                float a = k * Tunnel.TwoPi / 16f, step = Tunnel.TwoPi / 16f;
                // A petal between each two ribs, three panes long, drawn to a point.
                for (int j = 0; j < 3; j++)
                {
                    float lo = 19.5f + 5.4f * j, hi = lo + 5f, in0 = 0.1f, w0 = j == 2 ? 0.3f : in0;
                    Vector3 p = Around(a + step * in0, lo, z), q = Around(a + step * (1f - in0), lo, z), c = Around(a + step * (1f - w0), hi, z), d = Around(a + step * w0, hi, z);
                    s[new[] { 4, 2, k % 2 == 0 ? 6 : 0 }[j] + 1].Face(p, q, c, d, Vector3.back);
                    s[0].Beam(p, q, 0.3f).Beam(d, c, 0.3f).Beam(p, d, 0.3f).Beam(q, c, 0.3f).Beam(p, c, 0.2f);
                }
                ribs.Tube(new[] { Around(a, 17f, z - 0.4f), Around(a, 38f, z - 0.4f), Around(a, 52f, z) }, new[] { 0.9f, 1.1f, 1.6f }, 9);
                ribs.Lump(Around(a + step * 0.5f, 42f, z), new Vector3(3f, 3f, 1.2f), Quaternion.identity, 0f, 14, 6);
            }
            foreach (float r in new[] { 17.6f, 36.6f, 47f }) for (int k = 0; k < 48; k++) { float a = k * Tunnel.TwoPi / 48f; ribs.Beam(Around(a, r, z), Around(a + Tunnel.TwoPi / 48f, r, z), r < 20f ? 1.6f : 1.3f); }
            for (int i = 0; i < s.Length; i++) On(g, cold[i], s[i]);
            On(g, blue, ribs);
            Portal(g);
        }

        // ---------------------------------------------------------------- the Wheelwrights

        void Wheels()
        {
            blue = Walling(0.42f); bluer = Walling(0.24f);
            iron = Solid(t => t.Rock * 0.2f, 0.05f, Surface.Plate, 5f);
            cold = Panes(Solid(t => t.Background * 0.7f, 0.02f), 0.9f);
            // Far piers either side, going up and down out of sight, a buttress flying from each across the lane.
            Sculpt[] far = Sculpts(2);
            for (int e = -1; e <= 1; e += 2)
            {
                far[0].Box(new Vector3(e * 50f, -10f, 0f), new Vector3(7f, 130f, 9f)).Box(new Vector3(e * 47f, -40f, 0f), new Vector3(6f, 70f, 7f));
                for (int k = -1; k <= 1; k++) far[1].Tube(new[] { new Vector3(e * 46f, -70f, k * 2.6f), new Vector3(e * 46f, 24f, k * 2.6f) }, new[] { 0.9f, 0.8f }, 9);
                var line = new Vector3[11];
                var fat = new float[11];
                for (int k = 0; k <= 10; k++) { float a = k / 10f * Mathf.PI * 0.5f; line[k] = new Vector3(e * 46f * Mathf.Cos(a), 8f + 24f * Mathf.Sin(a), 0f); fat[k] = 1.5f - 0.05f * k; }
                far[1].Tube(line, fat, 9);
                far[0].Beam(new Vector3(e * 47f, 33f, 0f), new Vector3(0f, 36f, 0f), 1.8f);
                for (int k = 2; k < 9; k++) far[1].Beam(line[k], new Vector3(line[k].x, Mathf.Lerp(36f, 33f, Mathf.Abs(line[k].x) / 47f), 0f), 0.6f);
            }
            Mesh[] piers = Cast("Far Piers", false, far);
            for (int i = 0; i < 6; i++) Set("Far Piers", piers, new[] { bluer, blue }, (i + 0.5f) * Span / 6f);
            // Windows let into the dark between them.
            var lights = new Mesh[2][];
            for (int v = 0; v < 2; v++)
            {
                Sculpt[] s = Sculpts(Pots.Length + 1);
                Leaded(s, 7f, -26f, 6f, 6, 13, (a, y) => new Vector3(52f, y, a), Vector3.left, v + 560, 0.4f, (a, y, k) => { float h = Hash(k, v + 562); return h > 0.93f ? Clear_ : h > 0.6f ? 3 : h > 0.3f ? 2 : v == 0 ? 6 : 5; });
                Frame(s[0], 7.4f, -26f, 6f, (a, y) => new Vector3(51.6f, y, a), 1.2f);
                lights[v] = Cast("Far Light", false, s);
            }
            for (int i = 0; i < 12; i++) Set("Far Light", lights[i / 2 % 2], cold, i / 2 * Span / 6f, 0f, i % 2 == 1);

            // The wheels, on their chains.
            var roses = new Mesh[4][];
            for (int v = 0; v < 4; v++) { Sculpt[] s = Sculpts(Pots.Length + 1); Rose(s, 10f, 8 + v % 3 * 2, v * 2 + 1, 0.22f, v == 3 ? 27 : -1); roses[v] = new Mesh[s.Length]; for (int k = 0; k < s.Length; k++) roses[v][k] = s[k].Done("rose"); }
            for (int i = 0; i < 10; i++)
            {
                float side = i % 2 * 2f - 1f, big = i % 3 == 0 ? 1.25f : 0.8f + 0.3f * Hash(i, 570), x = side * (15.5f + 10f * big + 5f * Hash(i, 571)), y = -9f + 18f * Hash(i, 572), turn = side * (10f + 16f * Hash(i, 573));
                Transform t = Node("Rose Wheel", Vector3.zero);
                Put(t, "Chain", iron, s =>
                {
                    for (int e = -1; e <= 1; e += 2) for (int k = 0; k < 14; k++) { float y0 = y + big * 7.3f + k * 3.2f; s.Beam(new Vector3(x + e * big * 7.4f, y0, 0f), new Vector3(x + e * big * 7.4f, y0 + 2.7f, 0f), k % 2 == 0 ? 0.4f : 0.7f); }
                    s.Beam(new Vector3(x - 14f * big, y, 1.2f), new Vector3(x + 14f * big, y, 1.2f), 0.5f);
                    s.Tube(new[] { new Vector3(x, y, -1f), new Vector3(x, y, 2f) }, new[] { 0.7f, 0.7f }, 10);
                });
                Transform tilt = Joint(t, new Vector3(x, y, 0f));
                tilt.localRotation = Quaternion.Euler(0f, turn, 0f);
                Transform spin = Joint(tilt, Vector3.zero);
                spin.localScale = Vector3.one * big;
                for (int k = 0; k < cold.Length; k++) if (roses[i % 4][k].vertexCount > 0) Part(spin, "Glass", roses[i % 4][k], cold[k], Vector3.zero, Vector3.zero, Vector3.one);
                turning.Add((spin, side * (4f + 5f * Hash(i, 574)), 360f * Hash(i, 575)));
                Stand(t, 0f, 0f, Back + (i + 0.5f) * Span / 10f);
            }
            // Racks of uncut sheets and a glazier's bench on hung stagings.
            Sculpt[] rack = Sculpts(Pots.Length + 1);
            rack[0].Box(new Vector3(24f, -19f, 0f), new Vector3(9f, 0.7f, 17f));
            for (int e = -1; e <= 1; e += 2) for (int d = -1; d <= 1; d += 2) rack[0].Beam(new Vector3(24f + e * 4f, -19f, d * 8f), new Vector3(24f + e * 2f, 40f, d * 5f), 0.2f);
            for (int k = 0; k < 8; k++) { float z = -7f + 1.6f * k; rack[k % 7 + 1].Box(new Vector3(24.4f, -14.4f + 0.7f * Hash(k, 580), z), new Vector3(5f + 1.4f * Hash(k, 581), 8f, 0.12f), Quaternion.Euler(0f, 0f, 3f * (Hash(k, 582) - 0.5f))); rack[0].Box(new Vector3(24.4f, -17.6f, z + 0.6f), new Vector3(7.4f, 2f, 0.25f)); }
            rack[0].Box(new Vector3(23f, -16.4f, 6.6f), new Vector3(5f, 0.4f, 2.8f));
            Mesh[] stage = Cast("Glazier's Staging", false, rack);
            var paint = (Material[])cold.Clone();
            paint[0] = iron;
            for (int i = 0; i < 6; i++) Set("Glazier's Staging", stage, paint, (i + 0.25f) * Span / 6f, 0f, i % 2 == 0);
            for (int i = 0; i < 12; i++) { Color c = Pots[i % 3 == 0 ? 6 : 2]; Card(true, i, new Vector3((i % 2 * 2f - 1f) * 28f, 0f, (i + 0.5f) * Span / 12f), new Vector3(0f, 0f, (i % 2 * 2f - 1f) * -24f), new Vector2(15f, 62f), 0.16f, t => c * 1.2f, 0.3f); }
            for (int i = 0; i < 16; i++) Card(false, i, new Vector3((i % 2 * 2f - 1f) * (3f + 30f * Hash(i, 584)), -30f - 6f * Hash(i, 585), (i + 0.5f) * Span / 16f), Vector3.zero, new Vector2(26f, 8f), 0.4f, t => Color.Lerp(t.Fog, t.Accent, 0.12f), 0.4f);
        }

        /// <summary>The landmark of the wheelwrights: the great rose, whole but for one pane, and daylight of some kind coming in at it.</summary>
        Transform GreatRose()
        {
            Transform on = Node("Great Rose", Vector3.zero);
            Material[] glass = Panes(Distant(t => t.Background * 0.9f), 0.85f, 0.16f, true);
            Sculpt[] s = Sculpts(Pots.Length + 1);
            Rose(s, 37f, 12, 3, 0.7f, 41);
            for (int i = 0; i < s.Length; i++) { Mesh m = s[i].Done("great rose"); if (m.vertexCount > 0) MeshKit.Child(on, "Glass", m, glass[i], new Vector3(0f, 4f, 0f), Vector3.zero); }
            var stone = new Sculpt();
            for (int k = 0; k < 24; k++) { float a = k * Tunnel.TwoPi / 24f; stone.Tube(new[] { Around(a, 38f, 0f) + Vector3.up * 4f, Around(a, 44f, 1f) + Vector3.up * 4f, Around(a, 49f, 3f) + Vector3.up * 4f }, new[] { 1.6f, 1.2f, 1.6f }, 8); }
            foreach (float r in new[] { 39f, 48f }) for (int k = 0; k < 72; k++) { float a = k * Tunnel.TwoPi / 72f; stone.Beam(Around(a, r, 0.5f) + Vector3.up * 4f, Around(a + Tunnel.TwoPi / 72f, r, 0.5f) + Vector3.up * 4f, 2.2f); }
            for (int e = -1; e <= 1; e += 2)
            {
                stone.Box(new Vector3(e * 62f, 0f, 3f), new Vector3(15f, 190f, 8f)).Box(new Vector3(e * 90f, 0f, 8f), new Vector3(30f, 190f, 4f));
                for (int k = 0; k < 3; k++) stone.Tube(new[] { new Vector3(e * (57f + 5f * k), -95f, -1.4f), new Vector3(e * (57f + 5f * k), 80f, -1.4f) }, new[] { 1.3f, 1.2f }, 9);
            }
            Mesh wall = Modelling.Sheet("rose wall", 72, 4, (i, j) => { float a = i * Tunnel.TwoPi / 72f; Vector3 p = Around(a, 48f + 26f * j / 4f, 4f); return p + Vector3.up * 4f; }, Vector3.back);
            Material ramp = Lit(new Color(0.34f, 0.42f, 0.54f));
            Rocky(Joint(on, Vector3.zero), wall, ramp, new Vector3(-0.4f, 0.7f, -0.3f), p => -0.2f);
            Rocky(Joint(on, Vector3.zero), stone.Done("rose stone"), ramp, new Vector3(-0.6f, 0.6f, -0.5f), p => -0.08f);
            Veil v = Before(on);
            v.Glow(new Vector3(0f, 4f, -10f), new Vector3(110f, 110f, 1f), t => t.Accent * 0.13f);
            // Pane 41 stands at the start of the third ring.
            v.Glow(Around(4.5f * Tunnel.TwoPi / 24f, 0.63f * 37f, 6f) + Vector3.up * 4f, new Vector3(22f, 22f, 1f), t => new Color(1f, 0.96f, 0.88f) * 0.9f);
            for (int i = 0; i < 7; i++) v.Cloud(Look.CloudCard(i), false, new Vector3(-72f + 24f * i, -40f, -14f), new Vector3(28f, 10f, 1f), t => { Color c = Color.Lerp(t.Fog, t.Accent, 0.12f); c.a = 0.75f; return c; });
            return on;
        }

        // ---------------------------------------------------------------- the way out: a hole in the wall

        Material pale, paler;
        Material[] faded;

        void Breach()
        {
            Transform g = Hole("Breach", new[] { pale, paler }, (a, u) => 15.2f + 2.6f * Uneven(a, u + 8f), a => 80f, -6f, 6f, 2.4f, (a, r, face) => face == 0 ? 0 : 1);
            Sculpt[] s = Sculpts(3);
            for (int e = -1; e <= 1; e += 2)
            {
                // Courses of dressed stone broken off short round the hole, and leads left curling into it.
                for (int i = 0; i < 40; i++) { float a = i * 2.399f + e, r = 19.5f + 24f * Hash(i, e + 600), big = 2.4f + 2.4f * Hash(i, e + 601); Ashlar(s[i % 2], Around(a, r, e * (6.4f + Hash(i, e + 602))), new Vector3(big * 1.8f, big, 3f), Quaternion.Euler(9f * (Hash(i, e + 603) - 0.5f), 9f * (Hash(i, e + 604) - 0.5f), 14f * (Hash(i, e + 605) - 0.5f)), i * 3); }
                for (int i = 0; i < 18; i++) { float a = i * 0.349f + 0.2f * Hash(i, e + 606), r = 19f; s[2].Tube(new[] { Around(a, r + 4f, e * 7f), Around(a + 0.05f, r - 1.4f, e * 7.6f), Around(a + 0.16f, r - 3.4f, e * (8.6f + Hash(i, e + 607))) }, new[] { 0.3f, 0.24f, 0.08f }, 6); }
            }
            On(g, pale, s[0]);
            On(g, paler, s[1]);
            On(g, iron, s[2], true);
            Portal(g);
        }

        // ---------------------------------------------------------------- the Fallen Lights

        void Fallen()
        {
            pale = Walling(0.4f); paler = Walling(0.56f);
            Material dark = Solid(t => t.Rock * 0.22f, 0.04f);
            faded = Panes(dark, 0.72f, 0.42f);
            // Windows with the wall gone from round them: some glass left in the corners, leads hanging out of the rest.
            var stands = new Mesh[3][];
            var frames = new Mesh[3][];
            for (int v = 0; v < 3; v++)
            {
                int seed = v * 19 + 620;
                Sculpt[] s = Sculpts(Pots.Length + 1), f = Sculpts(2);
                float half = 7f + v, spring = 2f + 3f * v, x = 27f + 3f * v;
                // Turned a little to face the way you come.
                Vector3 Put(float a, float y) => new Vector3(x + a * 0.55f, y, a * 0.84f);
                Leaded(s, half, -20f, spring, 6, 13, Put, new Vector3(-0.84f, 0f, -0.55f), seed, 0.26f, (a, y, k) => { float whole = (y + 20f) / 40f - 0.22f * Mathf.Abs(a) / half + 0.5f * Hash(k, seed + 1); return whole > 0.62f ? -1 : new[] { 0, 2, 6, 5, 4, 3 }[(int)(Hash(k, seed + 2) * 5.99f)]; });
                Frame(f[1], half + 0.4f, -21f, spring, Put, 1.5f);
                Frame(f[0], half + 1.9f, -21f, spring, (a, y) => Put(a, y) + new Vector3(0.5f, 0f, 0.4f), 1.8f);
                f[1].Beam(Put(0f, -20f), Put(0.3f, spring - 5f * v - 3f), 0.8f);
                for (int e = -1; e <= 1; e += 2)
                {
                    f[0].Tube(new[] { Put(e * (half + 3f), -70f), Put(e * (half + 3f), spring + 4f * Hash(v, e + 630)) }, new[] { 2.2f, 1.7f }, 10);
                    // What is still joined on of the wall, in courses.
                    for (int k = 0; k < 6; k++) Ashlar(f[k % 2], Put(e * (half + 5f + 1.6f * Hash(k, seed + e)), -20f + 4f * k) + new Vector3(0.6f, 0f, 0.4f), new Vector3(3.4f, 3.6f, 2.6f + 2f * Hash(k, seed + e + 4)), Quaternion.Euler(0f, 33f, 5f * (Hash(k, seed + 5) - 0.5f)), seed + k);
                }
                f[0].Box(Put(0f, -23f), new Vector3(3.4f, 3f, 2f * half + 8f), Quaternion.Euler(0f, 33f, 0f));
                stands[v] = Cast("Old Glass", false, s);
                frames[v] = Cast("Empty Frame", true, f);
            }
            for (int i = 0; i < 9; i++)
            {
                float side = i % 2 * 2f - 1f, z = (i + 0.5f) * Span / 9f;
                // The left ones are the right ones seen in a glass, so that they too face the way you come.
                Transform t = Node("Fallen Light", Vector3.zero), j = Joint(t, new Vector3(0f, 4f * (Hash(i, 640) - 0.5f), 0f));
                j.localScale = new Vector3(side, 1f, 1f);
                j.localRotation = Quaternion.Euler(0f, 0f, side * -(2f + 5f * Hash(i, 641)));
                for (int k = 0; k < faded.Length; k++) if (stands[i % 3][k].vertexCount > 0) Part(j, "Glass", stands[i % 3][k], faded[k], Vector3.zero, Vector3.zero, Vector3.one);
                for (int k = 0; k < 2; k++) Part(j, "Frame", frames[i % 3][k], k == 0 ? pale : paler, Vector3.zero, Vector3.zero, Vector3.one);
                Stand(t, 0f, 0f, Back + z);
            }
            // Pieces of it hanging where they came to rest, each leaded still.
            for (int v = 0; v < 4; v++)
            {
                Sculpt[] s = Sculpts(3);
                int n = 5 + v % 3;
                var rim = new Vector3[n];
                for (int k = 0; k < n; k++) rim[k] = Around(k * Tunnel.TwoPi / n + 0.5f * Hash(k, v + 650), 1.1f + 1.3f * Hash(k, v + 651), 0f);
                for (int k = 0; k < n; k++) { Vector3 a = rim[k], b = rim[(k + 1) % n]; s[1 + k % 2].Sheet(Vector3.zero, a, b, b * 0.5f); s[0].Beam(a, b, 0.14f).Beam(Vector3.zero, a, 0.12f); }
                var made = new Mesh[3];
                for (int k = 0; k < 3; k++) made[k] = s[k].Done("shard");
                Material[] of = { dark, faded[1 + v], faded[1 + (v + 3) % 7] };
                for (int i = 0; i < 6; i++)
                {
                    int id = v * 6 + i;
                    Transform t = Node("Shard", Vector3.zero), j = Joint(t, Around(id * 2.399f, 16.5f + 13f * Hash(id, 653), 0f));
                    j.localScale = Vector3.one * (0.7f + 0.9f * Hash(id, 654));
                    j.localRotation = Quaternion.Euler(70f * Hash(id, 655), 360f * Hash(id, 656), 360f * Hash(id, 657));
                    for (int k = 0; k < 3; k++) Part(j, "Piece", made[k], of[k], Vector3.zero, Vector3.zero, Vector3.one);
                    adrift.Add((Stand(t, 0f, 0f, Back + (id + 0.5f) * Span / 24f), id));
                }
            }
            for (int i = 0; i < 12; i++) { Color c = Pots[new[] { 0, 4, 2, 6 }[i % 4]]; Card(true, i, new Vector3((i % 2 * 2f - 1f) * (24f + 10f * Hash(i, 660)), -2f, (i + 0.5f) * Span / 12f), new Vector3(0f, 0f, (i % 2 * 2f - 1f) * -30f), new Vector2(16f, 56f), 0.1f, t => Color.Lerp(c, t.Accent, 0.4f), 0.3f); }
            for (int i = 0; i < 20; i++) Card(false, i, new Vector3((i % 2 * 2f - 1f) * (5f + 40f * Hash(i, 662)), -26f - 5f * Hash(i, 663), (i + 0.5f) * Span / 20f), Vector3.zero, new Vector2(30f, 9f), 0.45f, t => Color.Lerp(t.Fog, t.Accent, 0.2f), 0.4f);
        }

        /// <summary>The landmark of the fallen lights: the frame of the greatest window of all, empty, with the pale beyond it.</summary>
        Transform LastFrame()
        {
            Transform on = Node("The Last Frame", Vector3.zero);
            Material ramp = Ramp(t => t.Background * 0.62f, t => Color.Lerp(t.Background, t.Fog, 0.5f) * 0.82f, t => t.Fog * 0.95f, t => Color.Lerp(t.Fog, t.Rock, 0.7f), t => Color.Lerp(t.Rock, t.Accent, 0.4f));
            Material[] glass = Panes(Distant(t => t.Background * 0.6f), 0.66f, 0.48f, true);
            Sculpt stone = new Sculpt();
            Vector3 Flat(float a, float y) => new Vector3(a, y, 0f);
            Frame(stone, 31f, -46f, 0f, Flat, 4f, 18);
            Frame(stone, 36f, -46f, 0f, (a, y) => new Vector3(a, y, 3f), 3f, 18);
            // Mullions that stop part way up, a ring of tracery with a third of it gone.
            foreach (float x in new[] { -19f, -7f, 7f, 19f }) stone.Tube(new[] { new Vector3(x, -60f, 0f), new Vector3(x, -34f + 11f * Hash((int)x + 30, 670) + 0.55f * Mathf.Abs(x), 0f) }, new[] { 1.5f, 1.2f }, 10);
            for (int k = 0; k < 40; k++) if (k < 8 || k > 21) { float a = k * Tunnel.TwoPi / 40f, b = a + Tunnel.TwoPi / 40f; stone.Beam(new Vector3(17f * Mathf.Cos(a), 29f + 17f * Mathf.Sin(a), 0f), new Vector3(17f * Mathf.Cos(b), 29f + 17f * Mathf.Sin(b), 0f), 1.8f); if (k % 5 == 0) stone.Beam(new Vector3(17f * Mathf.Cos(a), 29f + 17f * Mathf.Sin(a), 0f), new Vector3(11f * Mathf.Cos(a), 29f + 11f * Mathf.Sin(a), 0f), 1.2f); }
            for (int e = -1; e <= 1; e += 2)
                for (int n = 0; n < 4; n++)
                {
                    // Buttresses going down in steps from either shoulder, the outer ones snapped.
                    float x = e * (46f + 17f * n), top = 46f - 17f * n - 14f * Hash(n, e + 672);
                    stone.Box(new Vector3(x, top - 60f, 4f), new Vector3(8f, 120f, 9f)).Box(new Vector3(x, top - 26f, 1f), new Vector3(10f, 2f, 11f)).Box(new Vector3(x + e, top + 3f, 4f), new Vector3(5f, 8f, 6f), Quaternion.Euler(0f, 0f, e * 9f));
                    if (n < 3) { var line = new Vector3[8]; for (int k = 0; k < 8; k++) line[k] = new Vector3(x + e * 17f * k / 7f, top - 6f - 15f * Mathf.Pow(k / 7f, 0.6f), 4f); stone.Tube(line, new[] { 2f, 1.9f, 1.8f, 1.7f, 1.6f, 1.6f, 1.6f, 1.6f }, 9); }
                }
            Sculpt[] s = Sculpts(Pots.Length + 1);
            // What it has kept: glass only along its shoulders.
            Leaded(s, 30f, -44f, 0f, 14, 22, (a, y) => new Vector3(a, y, 1f), Vector3.back, 675, 0.5f, (a, y, k) => Mathf.Abs(a) / Mathf.Max(3f, Light(30f, 0f, y)) + 0.45f * Hash(k, 676) < 1.05f ? -1 : new[] { 0, 2, 6, 3, 5, 4 }[(int)(Hash(k, 677) * 5.99f)]);
            for (int i = 0; i < s.Length; i++) { Mesh m = s[i].Done("last glass"); if (m.vertexCount > 0) MeshKit.Child(on, "Glass", m, glass[i], Vector3.zero, Vector3.zero); }
            Rocky(Joint(on, Vector3.zero), stone.Done("last frame"), ramp, new Vector3(-0.65f, 0.55f, -0.5f), p => -0.06f);
            Veil v = Before(on);
            v.Glow(new Vector3(0f, 6f, 30f), new Vector3(120f, 130f, 1f), t => t.Accent * 0.26f);
            for (int i = 0; i < 9; i++) v.Cloud(Look.CloudCard(i), false, new Vector3(-96f + 24f * i, -36f + 4f * Hash(i, 680), -13f), new Vector3(30f, 11f, 1f), t => { Color c = Color.Lerp(t.Fog, t.Accent, 0.16f); c.a = 0.8f; return c; });
            return on;
        }
    }
}
