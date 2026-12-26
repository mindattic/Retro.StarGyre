using System;
using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Stage 89, The Eye: dead calm in the middle of the storm, bright and silent, everything in it still falling. The Still, just inside
    /// the wall, where the first pieces of the city hang over a floor of cloud with the rain stopped between them. Under a viaduct to the
    /// Hanging Streets, whole roads of houses rolled up round the way with their roofs pointing in and their lamps lit. And under a
    /// stopped clock and down an
    /// arcade of iron and glass to the Held Moment, deep blue, where everything was bursting when the time ran out of it; dark, for Argus.
    /// </summary>
    public sealed class EyeStretches : LandPlace
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() => Biomes.Own<EyeStretches>(89);

        static readonly Color Glow = new Color(1f, 0.8f, 0.5f);

        protected override District[] Stretch() => new[]
        {
            new District
            {
                Name = "The Still", Build = Still, Up = 0f,
                Look = t =>
                {
                    t.Rock = new Color(0.62f, 0.65f, 0.7f); t.Accent = new Color(1f, 0.96f, 0.86f);
                    t.Fog = new Color(0.39f, 0.46f, 0.55f); t.Background = new Color(0.24f, 0.33f, 0.46f);
                    t.FogStart = 55f; t.FogEnd = 240f;
                },
                Air = new Surrounds.Place { Banks = 22, Thick = 0.24f, Size = 46f, Pale = 0.5f, From = 200f, To = 345f }
            },
            new District
            {
                Name = "The Hanging Streets", From = 0.3f, Gate = Viaduct, Build = Streets, Up = 0f,
                Look = t =>
                {
                    t.Rock = new Color(0.55f, 0.54f, 0.56f); t.Accent = new Color(1f, 0.88f, 0.68f);
                    t.Fog = new Color(0.3f, 0.32f, 0.39f); t.Background = new Color(0.2f, 0.235f, 0.32f);
                    t.FogStart = 40f; t.FogEnd = 195f;
                },
                Air = new Surrounds.Place { Banks = 26, Thick = 0.26f, Size = 42f, Pale = 0.3f, From = 195f, To = 345f }
            },
            new District
            {
                Name = "The Held Moment", From = 0.62f, Gate = Arcade, Build = Held, Up = 2f,
                Look = t =>
                {
                    t.Rock = new Color(0.4f, 0.45f, 0.58f); t.Accent = new Color(0.78f, 0.88f, 1f);
                    t.Fog = new Color(0.085f, 0.115f, 0.195f); t.Background = new Color(0.035f, 0.05f, 0.1f);
                    t.FogStart = 40f; t.FogEnd = 185f;
                },
                Air = new Surrounds.Place { Banks = 20, Thick = 0.22f, Size = 44f, From = 200f, To = 345f }
            }
        };

        // ---------------------------------------------------------------- all but still

        /// <summary>One thing hung in the air: it turns through a few degrees and back, over minutes.</summary>
        sealed class Hung { public Transform T; public Quaternion Still; public Vector3 About; public float Much, Late; }
        readonly List<Hung> hung = new List<Hung>();
        readonly List<(Transform T, Vector3 From, Vector3 Way, float Late)> flung = new List<(Transform, Vector3, Vector3, float)>();

        void Hang(Transform t, int seed, float much) => hung.Add(new Hung { T = t, Still = t.localRotation, About = new Vector3(Hash(seed, 1100) - 0.5f, Hash(seed, 1101) - 0.5f, Hash(seed, 1102) - 0.5f).normalized, Much = much, Late = seed * 1.7f });

        protected override void Stir(float dt)
        {
            foreach (Hung h in hung) h.T.localRotation = h.Still * Quaternion.AngleAxis(h.Much * Mathf.Sin(Clock * 0.13f + h.Late), h.About);
            // Outward so slowly that you have to look twice; it never gets there.
            foreach (var f in flung) f.T.localPosition = f.From + f.Way * (2.6f * (1f - Mathf.Exp(-Clock * 0.014f)) + 0.15f * Mathf.Sin(Clock * 0.2f + f.Late));
        }

        // ---------------------------------------------------------------- what the city was made of

        // Tones for its pieces: walls, trim, slates, dark panes, lit panes, road.
        const int Wall_ = 0, Trim = 1, Slate = 2, Pane = 3, Lit_ = 4, Road_ = 5;

        Material[] City(float bright, Func<Theme, Color> wall)
        {
            var m = new[]
            {
                Solid(t => wall(t) * (0.46f * bright), 0.08f, Surface.Stone, 5f), Solid(t => Color.Lerp(t.Rock, Color.white, 0.2f) * (0.56f * bright), 0.09f),
                Solid(t => Color.Lerp(t.Rock, new Color(0.24f, 0.27f, 0.34f), 0.7f) * (0.5f * bright), 0.07f, Surface.Plate, 3f), Solid(t => Color.Lerp(t.Background, t.Rock, 0.12f) * 0.55f, 0.1f),
                Shine(t => Glow * (0.9f * Mathf.Min(1f, bright))), Solid(t => Color.Lerp(t.Rock, new Color(0.2f, 0.2f, 0.23f), 0.7f) * (0.46f * bright), 0.06f, Surface.Rock, 9f)
            };
            m[Pane].SetFloat("_Smoothness", 0.9f);
            ShipMirror.Sheen(m[Pane], 0.6f);
            return m;
        }

        /// <summary>
        /// A town house standing at the origin of put, wide along z and deep along x, its front to -x: bays of windows with sills and heads, a
        /// door and steps, a cornice, a pitched roof and its chimneys.
        /// </summary>
        static void House(Sculpt[] s, Vector3 at, float wide, float deep, int floors, int seed)
        {
            const float high = 3.3f;
            float top = floors * high + 0.6f;
            Vector3 P(float x, float y, float z) => at + new Vector3(x, y, z);
            s[Wall_].Box(P(0f, top * 0.5f, 0f), new Vector3(deep, top, wide));
            s[Trim].Box(P(0f, 0.3f, 0f), new Vector3(deep + 0.3f, 0.6f, wide + 0.02f)).Box(P(0f, top, 0f), new Vector3(deep + 0.7f, 0.45f, wide + 0.1f)).Box(P(0f, high + 0.4f, 0f), new Vector3(deep + 0.24f, 0.24f, wide + 0.02f));
            int bays = Mathf.Max(2, Mathf.RoundToInt(wide / 2.5f));
            int doorAt = (int)(Hash(seed, 1110) * bays * 0.99f);
            for (int f = 0; f < floors; f++)
                for (int b = 0; b < bays; b++)
                {
                    float z = ((b + 0.5f) / bays - 0.5f) * wide * 0.94f, y = 0.6f + high * (f + 0.52f);
                    for (int face = -1; face <= 1; face += 2)
                    {
                        if (f == 0 && b == doorAt && face < 0)
                        {
                            s[Pane].Box(P(-deep * 0.5f, 1.6f, z), new Vector3(0.16f, 2.4f, 1.1f));
                            s[Trim].Box(P(-deep * 0.5f - 0.1f, 2.95f, z), new Vector3(0.6f, 0.24f, 1.7f)).Box(P(-deep * 0.5f - 0.5f, 0.2f, z), new Vector3(1.1f, 0.4f, 1.6f));
                            continue;
                        }
                        bool lit = Hash(f * 13 + b * 3 + face, seed + 1) > 0.72f;
                        s[lit ? Lit_ : Pane].Box(P(face * deep * 0.5f, y, z), new Vector3(0.14f, 1.75f, 0.95f));
                        s[Trim].Box(P(face * (deep * 0.5f + 0.08f), y - 1f, z), new Vector3(0.34f, 0.16f, 1.25f)).Box(P(face * (deep * 0.5f + 0.05f), y + 1f, z), new Vector3(0.26f, 0.2f, 1.2f)).Box(P(face * (deep * 0.5f + 0.09f), y, z), new Vector3(0.06f, 1.75f, 0.08f));
                    }
                }
            // Roof: two slopes and their gables, a dormer, chimneys with pots.
            float ridge = top + deep * 0.36f, hx = deep * 0.5f + 0.35f, hz = wide * 0.5f;
            for (int e = -1; e <= 1; e += 2)
            {
                s[Slate].Face(P(e * hx, top + 0.2f, -hz), P(e * hx, top + 0.2f, hz), P(0f, ridge, hz), P(0f, ridge, -hz), new Vector3(e, 1f, 0f));
                s[Wall_].Face(P(-hx, top + 0.2f, e * hz), P(hx, top + 0.2f, e * hz), P(0f, ridge, e * hz), P(0f, ridge, e * hz), new Vector3(0f, 0f, e));
                s[Wall_].Box(P(0f, ridge + 0.4f, e * (hz - 0.5f)), new Vector3(2.2f, 2.4f, 0.9f));
                for (int k = 0; k < 3; k++) s[Trim].Tube(new[] { P(-0.7f + 0.7f * k, ridge + 1.6f, e * (hz - 0.5f)), P(-0.7f + 0.7f * k, ridge + 2.4f, e * (hz - 0.5f)) }, new[] { 0.22f, 0.17f }, 6);
            }
            s[Wall_].Box(P(-deep * 0.27f, top + deep * 0.17f, 0f), new Vector3(1.8f, 1.7f, 1.7f));
            s[Hash(seed, 1112) > 0.5f ? Lit_ : Pane].Box(P(-deep * 0.27f - 0.92f, top + deep * 0.18f, 0f), new Vector3(0.1f, 1.1f, 1f));
        }

        /// <summary>
        /// A piece of street where the ground came up with it, road level at y 0 and long along z: houses down its outer side, kerb, lamps, tracks,
        /// and under it the earth, its pipes torn off short.
        /// </summary>
        static void Street(Sculpt[] s, Sculpt earth, Sculpt pipes, float half, int houses, int seed, bool both)
        {
            s[Road_].Box(new Vector3(-1f, -0.5f, 0f), new Vector3(9f, 1f, half * 2f));
            for (int e = -1; e <= 1; e += 2)
            {
                if (e < 0 && !both) { s[Trim].Box(new Vector3(-6f, -0.35f, 0f), new Vector3(1.4f, 1f, half * 1.8f)); continue; }
                s[Trim].Box(new Vector3(-1f + e * 5.8f, -0.32f, 0f), new Vector3(2.8f, 1.1f, half * 1.98f));
            }
            for (int k = -1; k <= 1; k += 2) s[Trim].Box(new Vector3(-1f + k * 0.75f, 0.03f, 0f), new Vector3(0.12f, 0.08f, half * 1.96f));
            float z = -half + 0.4f;
            for (int i = 0; i < houses; i++)
            {
                float wide = (half * 2f - 0.8f) / houses * (0.94f + 0.05f * Hash(i, seed));
                House(s, new Vector3(9.4f, 0.1f, z + wide * 0.5f), wide, 7.4f, 2 + (int)(2.99f * Hash(i, seed + 1)), seed * 7 + i);
                z += (half * 2f - 0.8f) / houses;
            }
            s[Trim].Box(new Vector3(9.4f, -0.4f, 0f), new Vector3(8.6f, 1f, half * 1.98f));
            for (int k = -1; k <= 1; k++)
            {
                var foot = new Vector3(4.2f, 0f, k * half * 0.62f);
                pipes.Tube(new[] { foot, foot + Vector3.up * 4.6f, foot + new Vector3(-0.6f, 5.3f, 0f), foot + new Vector3(-1.4f, 5.2f, 0f) }, new[] { 0.14f, 0.1f, 0.09f, 0.08f }, 6);
                s[Lit_].Lump(foot + new Vector3(-1.4f, 4.95f, 0f), new Vector3(0.26f, 0.32f, 0.26f), Quaternion.identity, 0f, 7, 5);
            }
            for (int i = 0; i < 22; i++) { float u = i / 21f, x = -5f + 17f * Hash(i, seed + 3), deep = 1.6f + 3.4f * Hash(i, seed + 4) * Mathf.Sin(Mathf.PI * Mathf.Clamp(u, 0.12f, 0.88f)); earth.Lump(new Vector3(x, -1.2f - deep * 0.4f, Mathf.Lerp(-half * 0.95f, half * 0.95f, u)), new Vector3(3.2f, deep, 2.6f), Quaternion.Euler(0f, 90f * Hash(i, seed + 5), 0f), 0.2f, 10, 6); }
            for (int k = 0; k < 4; k++) { float x = -4f + 4.4f * k; int e = k % 2 * 2 - 1; pipes.Tube(new[] { new Vector3(x, -1.8f, 0f), new Vector3(x, -1.8f, e * half), new Vector3(x + 0.4f, -2.6f - Hash(k, seed + 6), e * (half + 2f)) }, new[] { 0.42f, 0.42f, 0.36f }, 8); }
        }

        static void Tram(Sculpt[] s, Vector3 at, Quaternion q)
        {
            Vector3 P(float x, float y, float z) => at + q * new Vector3(x, y, z);
            s[Slate].Box(P(0f, 0.9f, 0f), new Vector3(2.4f, 1.1f, 9f), q).Box(P(0f, 3.4f, 0f), new Vector3(2.5f, 0.35f, 9.2f), q).Box(P(0f, 3.8f, 0f), new Vector3(1.4f, 0.5f, 6.4f), q);
            s[Pane].Box(P(0f, 2.3f, 0f), new Vector3(2.2f, 1.8f, 8.7f), q);
            for (int k = 0; k <= 6; k++) for (int e = -1; e <= 1; e += 2) s[Trim].Box(P(e * 1.13f, 2.3f, -4.35f + 1.45f * k), new Vector3(0.12f, 1.8f, 0.2f), q);
            s[Trim].Box(P(0f, 1.42f, 0f), new Vector3(2.5f, 0.14f, 9.1f), q);
            for (int k = -1; k <= 1; k += 2) { s[Lit_].Lump(P(0.7f, 1f, k * 4.55f), Vector3.one * 0.2f, q, 0f, 7, 5); for (int e = -1; e <= 1; e += 2) s[Pane].Lathe(new[] { new Vector2(0f, -0.14f), new Vector2(0.46f, -0.14f), new Vector2(0.46f, 0.14f), new Vector2(0f, 0.14f) }, 12, P(e * 0.9f, 0.4f, k * 2.8f), q * Quaternion.Euler(0f, 0f, 90f)); }
        }

        Material earthy, iron, cloud;
        Mesh[][] streets;

        void Pieces(int many, float half)
        {
            streets = new Mesh[many][];
            for (int v = 0; v < many; v++)
            {
                Sculpt[] s = Sculpts(8);
                Street(s, s[6], s[7], half, 3 + v % 2, v * 11 + 1120, v % 2 == 0);
                if (v == 1) Tram(s, new Vector3(-1f, 0.5f, 2f), Quaternion.Euler(0f, 0f, 0f));
                streets[v] = new Mesh[8];
                for (int k = 0; k < 8; k++) { streets[v][k] = s[k].Done("street"); if (k == 6) Smooth(0.2f, streets[v][k]); }
            }
        }

        /// <summary>Hang one of them, its road looking in at the way: angle round it, how far out the road is, and how it is tipped.</summary>
        Transform Piece(Mesh[] shape, Material[] of, float z, float angle, float far, Quaternion tip, int seed, float much)
        {
            Transform t = Node("Hung Street", Vector3.zero), j = Joint(t, Around(angle, far, 0f));
            j.localRotation = Quaternion.Euler(0f, 0f, angle * Mathf.Rad2Deg + 90f) * tip;
            for (int k = 0; k < shape.Length; k++) if (shape[k].vertexCount > 0) Part(j, "Street", shape[k], of[k], Vector3.zero, Vector3.zero, Vector3.one);
            Hang(j, seed, much);
            Stand(t, 0f, 0f, Back + z);
            return j;
        }

        /// <summary>Rain that has stopped where it was, and panes on their way to the ground: rings of them out past the lane.</summary>
        void Stopped(int rings, int each, Material[] glass)
        {
            for (int v = 0; v < 3; v++)
            {
                Sculpt rain = new Sculpt(), panes = new Sculpt(), edges = new Sculpt();
                for (int i = 0; i < each; i++)
                {
                    float a = i * 2.399f + v, r = 14.6f + 17f * Hash(i, v + 1130), z = (Hash(i, v + 1131) - 0.5f) * 2f * Span / rings / 1.2f;
                    rain.Lump(Around(a, r, z), new Vector3(0.09f, 0.13f, 0.09f) * (0.7f + Hash(i, v + 1132)), Quaternion.identity, 0f, 6, 4);
                    if (i % 6 != 0) continue;
                    Quaternion q = Quaternion.Euler(360f * Hash(i, v + 1133), 360f * Hash(i, v + 1134), 0f);
                    Vector3 c = Around(a + 0.4f, r + 1.5f, z), x = q * Vector3.right * (0.5f + 0.7f * Hash(i, v + 1135)), y = q * Vector3.up * (0.6f + 0.9f * Hash(i, v + 1136));
                    // A pane with a corner gone, and the corner beside it.
                    panes.Sheet(c - x - y, c + x - y, c + x + y * 0.3f, c - x + y).Sheet(c + x * 1.2f + y * 0.6f, c + x * 1.3f + y * 1.2f, c - x * 0.5f + y * 1.4f, c - x * 0.4f + y * 1.25f);
                    edges.Beam(c - x - y, c + x - y, 0.05f).Beam(c + x - y, c + x + y * 0.3f, 0.05f).Beam(c + x + y * 0.3f, c - x + y, 0.05f).Beam(c - x + y, c - x - y, 0.05f);
                }
                Mesh[] made = { rain.Done("stopped rain"), panes.Done("falling panes"), edges.Done("pane edges") };
                for (int i = v; i < rings; i += 3) Set("Stopped Rain", made, glass, (i + 0.5f) * Span / rings);
            }
        }

        Material[] Glazing(float bright)
        {
            Material pane = Solid(t => Color.Lerp(t.Fog, t.Accent, 0.25f) * 0.75f, 0.25f);
            pane.SetFloat("_Smoothness", 0.95f);
            ShipMirror.Sheen(pane, 0.6f);
            return new[] { Shine(t => Color.Lerp(t.Fog, t.Accent, 0.75f) * bright), pane, Shine(t => t.Accent * bright) };
        }

        void CloudFloor(float y, float high)
        {
            cloud = Solid(t => Color.Lerp(t.Fog, t.Accent, 0.2f) * 0.72f, 0.3f);
            cloud.SetFloat("_Smoothness", 0f);
            Sweep("Cloud Floor", Half, 40, z =>
            {
                float w = Round(z);
                var p = new Vector2[25];
                for (int k = 0; k < 25; k++) { float u = k / 12f - 1f, x = 170f * u * (0.4f + 0.6f * Mathf.Abs(u)); p[k] = new Vector2(x, y + high * (Mathf.Sin(w * 2f + x * 0.05f) + 0.7f * Mathf.Sin(w * 5f - x * 0.11f) + 0.5f * Mathf.Abs(Mathf.Sin(w * 9f + x * 0.21f))) + 0.0012f * x * x); }
                return p;
            }, new[] { cloud }, (r, e) => 0, 1f);
        }

        // ---------------------------------------------------------------- the Still

        async void Still()
        {
            Material[] city = City(1f, t => Color.Lerp(t.Rock, new Color(0.62f, 0.52f, 0.46f), 0.5f));
            earthy = Solid(t => Color.Lerp(t.Rock, new Color(0.3f, 0.25f, 0.21f), 0.7f) * 0.44f, 0.06f, Surface.Rock, 6f);
            iron = Solid(t => t.Rock * 0.2f, 0.05f, Surface.Plate, 4f);
            Pieces(3, 11f);
            Material[] of = { city[0], city[1], city[2], city[3], city[4], city[5], earthy, iron };
            CloudFloor(-30f, 1.6f);
            for (int i = 0; i < 11; i++)
            {
                await Slices.Breath;
                // Any way up, and well apart: each alone in a great deal of air.
                float side = i % 2 * 2f - 1f, a = (side > 0f ? 0f : Mathf.PI) + (Hash(i, 1140) - 0.4f) * 1.5f * side, far = 40f + 24f * Hash(i, 1141);
                Piece(streets[i % 3], of, (i + 0.5f) * Span / 11f, a, far, Quaternion.Euler(50f * (Hash(i, 1142) - 0.5f), 360f * Hash(i, 1143), 50f * (Hash(i, 1144) - 0.5f)), i, 7f);
            }
            // Smaller things that were in the road.
            for (int v = 0; v < 3; v++)
            {
                await Slices.Breath;
                Sculpt[] s = Sculpts(8);
                if (v == 0) Tram(s, new Vector3(0f, -2f, 0f), Quaternion.identity);
                else if (v == 1) { s[7].Tube(new[] { new Vector3(0f, -3f, 0f), new Vector3(0f, 2.2f, 0f), new Vector3(-0.8f, 3f, 0f) }, new[] { 0.16f, 0.11f, 0.08f }, 7); s[Lit_].Lump(new Vector3(-0.9f, 2.7f, 0f), Vector3.one * 0.3f, Quaternion.identity, 0f, 8, 5); s[Trim].Box(new Vector3(0f, -3.2f, 0f), new Vector3(1f, 0.5f, 1f)); }
                else { s[Trim].Box(new Vector3(0f, 0f, 0f), new Vector3(0.7f, 0.12f, 2.6f)).Box(new Vector3(0.4f, 0.7f, 0f), new Vector3(0.1f, 0.6f, 2.6f)); for (int e = -1; e <= 1; e += 2) s[7].Beam(new Vector3(-0.2f, -0.7f, e), new Vector3(0.4f, 1f, e), 0.12f); }
                var made = new Mesh[8];
                for (int k = 0; k < 8; k++) made[k] = s[k].Done("loose thing");
                for (int i = 0; i < 6; i++)
                {
                    int id = v * 6 + i;
                    Transform t = Node("Loose Thing", Vector3.zero), j = Joint(t, Around(id * 2.399f, 20.5f + 9f * Hash(id, 1147), 0f));
                    j.localRotation = Quaternion.Euler(360f * Hash(id, 1148), 360f * Hash(id, 1149), 0f);
                    for (int k = 0; k < 8; k++) if (made[k].vertexCount > 0) Part(j, "Thing", made[k], of[k], Vector3.zero, Vector3.zero, Vector3.one);
                    Hang(j, id + 30, 12f);
                    Stand(t, 0f, 0f, Back + (id + 0.5f) * Span / 18f);
                }
            }
            Stopped(9, 46, Glazing(0.85f));
            await Slices.Breath;
            for (int i = 0; i < 10; i++) Card(true, i, new Vector3((i % 2 * 2f - 1f) * (26f + 20f * Hash(i, 1152)), 14f, (i + 0.5f) * Span / 10f), new Vector3(0f, 0f, 24f), new Vector2(14f, 90f), 0.1f, t => t.Accent, 0.1f);
            await Slices.Breath;
            for (int i = 0; i < 16; i++) Card(false, i, new Vector3((i % 2 * 2f - 1f) * (5f + 46f * Hash(i, 1154)), -25f + 3f * Hash(i, 1155), (i + 0.5f) * Span / 16f), Vector3.zero, new Vector2(32f, 7f), 0.4f, t => Color.Lerp(t.Fog, t.Accent, 0.4f), 0.15f);
        }

        // ---------------------------------------------------------------- under the viaduct

        Material[] town;
        Material ground;

        async void Viaduct()
        {
            Transform g = Hole("Viaduct", new[] { town[Wall_], town[Trim] }, (a, u) => 16f, a => Mathf.Sin(a) > 0.1f ? Mathf.Min(74f, 29f / Mathf.Sin(a)) : 74f, -7f, 7f, 0.1f, (a, r, face) => 0, false);
            Sculpt[] s = Sculpts(8);
            for (int e = -1; e <= 1; e += 2)
            {
                await Slices.Breath;
                // Cut stones round the arch, the next arches' piers, string course and parapet.
                for (int k = 0; k < 36; k++) { float a = k * Tunnel.TwoPi / 36f; s[Trim].Box(Around(a, 17.4f, e * 7.1f), new Vector3(k % 3 == 0 ? 3.6f : 2.8f, 2.7f, 1.2f), Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg)); }
                s[Trim].Box(new Vector3(0f, 25f, e * 7.4f), new Vector3(150f, 1.4f, 1.6f)).Box(new Vector3(0f, 31.4f, e * 7f), new Vector3(150f, 1f, 1.4f));
                for (int k = 0; k < 30; k++) s[Wall_].Box(new Vector3(-72.5f + 5f * k, 29.4f, e * 7f), new Vector3(3.6f, 3.2f, 0.9f));
                for (int d = -1; d <= 1; d += 2)
                {
                    s[Trim].Box(new Vector3(d * 25f, -14f, e * 7.6f), new Vector3(5f, 78f, 1.6f));
                    for (int k = 0; k < 14; k++) { float a = Mathf.PI * k / 13f; s[Trim].Box(new Vector3(d * 50f + 16.6f * Mathf.Cos(a), 2f + 16.6f * Mathf.Sin(a), e * 7.1f), new Vector3(2.8f, 3.4f, 1.2f), Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg)); }
                    s[Pane].Box(new Vector3(d * 50f, -24f, e * 6.95f), new Vector3(30f, 52f, 0.5f));
                    for (int k = 0; k < 9; k++) { float w = 15f * Mathf.Sin(Mathf.Acos(k / 9f)); s[Pane].Box(new Vector3(d * 50f, 2.8f + 1.67f * k, e * 6.95f), new Vector3(w * 2f, 1.7f, 0.5f)); }
                    s[7].Tube(new[] { new Vector3(d * 25f, 31f, e * 7f), new Vector3(d * 25f, 38f, e * 7f), new Vector3(d * 25f, 39f, e * 8.4f) }, new[] { 0.24f, 0.18f, 0.12f }, 7);
                    s[Lit_].Lump(new Vector3(d * 25f, 38.6f, e * 8.6f), Vector3.one * 0.6f, Quaternion.identity, 0f, 8, 6);
                }
                s[Trim].Box(new Vector3(0f, 21.4f, e * 7.6f), new Vector3(3.6f, 6f, 2f));
            }
            Tram(s, new Vector3(-32f, 27.2f, 0f), Quaternion.Euler(0f, 90f, 0f));
            await Slices.Breath;
            for (int k = 0; k < 8; k++) On(g, k == 6 ? ground : k == 7 ? iron : town[k], s[k]);
            await Slices.Breath;
            Portal(g);
        }

        // ---------------------------------------------------------------- the Hanging Streets

        async void Streets()
        {
            town = City(0.95f, t => Color.Lerp(t.Rock, new Color(0.56f, 0.4f, 0.33f), 0.6f));
            ground = Solid(t => Color.Lerp(t.Rock, new Color(0.3f, 0.24f, 0.2f), 0.7f) * 0.42f, 0.06f, Surface.Rock, 6f);
            iron = Solid(t => t.Rock * 0.2f, 0.05f, Surface.Plate, 4f);
            // Straighter and closer now: five or six roads going along with you, over, under and beside, each a little out of true with the last.
            Pieces(4, 12.4f);
            Material[] of = { town[0], town[1], town[2], town[3], town[4], town[5], ground, iron };
            await Slices.Breath;
            for (int row = 0; row < 8; row++)
                for (int k = 0; k < 5; k++)
                {
                    int id = row * 5 + k;
                    if (Hash(id, 1160) < 0.24f) continue;
                    float a = k * Tunnel.TwoPi / 5f + 0.35f * Mathf.Sin(row * Tunnel.TwoPi / 8f) + 0.16f * (Hash(id, 1161) - 0.5f) - 0.9f;
                    // Houses are 20 high at the most from the road.
                    Piece(streets[(row * 3 + k) % 4], of, (row + 0.5f) * Span / 8f + 4f * (Hash(id, 1162) - 0.5f), a, 34.5f + 6f * Hash(id, 1163), Quaternion.Euler(7f * (Hash(id, 1164) - 0.5f), 5f * (Hash(id, 1165) - 0.5f) + (id % 2 == 0 ? 180f : 0f), 12f * (Hash(id, 1166) - 0.5f)), id + 60, 2.5f);
                }
            // Wires that still go from one road to another, washing out on some of them.
            for (int v = 0; v < 2; v++)
            {
                await Slices.Breath;
                Sculpt wire = new Sculpt(), cloths = new Sculpt();
                for (int n = 0; n < 2; n++)
                {
                    float a = 1.1f + 2.6f * n + v;
                    Vector3 p = Around(a, 26f, 0f), q = Around(a + 1.15f, 26f, 3f);
                    Vector3 last = p;
                    for (int k = 1; k <= 10; k++) { Vector3 at = Vector3.Lerp(p, q, k / 10f); at += Vector3.down * (1.2f * Mathf.Sin(Mathf.PI * k / 10f)); wire.Beam(last, at, 0.07f); if (n == 0 && k > 1 && k < 9) cloths.Sheet(at, last, last + new Vector3(0.1f, -1.5f - Hash(k, v + 1170), 0.7f), at + new Vector3(0.1f, -1.5f - Hash(k, v + 1170), 0.9f)); last = at; }
                }
                Mesh[] made = Cast("Washing", false, wire, cloths);
                for (int i = 0; i < 4; i++) Set("Washing", made, new[] { iron, town[Trim] }, (i * 2 + v) * Span / 8f, 90f * i);
            }
            Stopped(9, 40, Glazing(0.8f));
            await Slices.Breath;
            for (int i = 0; i < 12; i++) Card(true, i, Around(i * 2.399f, 25f, (i + 0.5f) * Span / 12f), Vector3.zero, new Vector2(24f, 24f), 0.11f, t => Glow, 0.15f);
            await Slices.Breath;
            for (int i = 0; i < 14; i++) Card(false, i, Around(i * 2.399f + 1f, 24f + 14f * Hash(i, 1172), (i + 0.5f) * Span / 14f), Vector3.zero, new Vector2(26f, 9f), 0.26f, t => Color.Lerp(t.Fog, t.Accent, 0.25f), 0.15f);
        }

        // ---------------------------------------------------------------- down the arcade

        Material[] night;
        Material[] glaze;

        async void Arcade()
        {
            Transform g = Hole("Arcade", new[] { night[Wall_], night[Trim] }, (a, u) => 18.6f, a => 74f, -13f, 13f, 0.1f, (a, r, face) => face == 0 ? 1 : 0, false);
            Sculpt[] s = Sculpts(4);
            for (int k = 0; k < 6; k++)
            {
                await Slices.Breath;
                float z = -14f + 5.6f * k;
                for (int i = 0; i < 28; i++)
                {
                    float a = i * Tunnel.TwoPi / 28f, b = a + Tunnel.TwoPi / 28f;
                    s[0].Beam(Around(a, 16.6f, z), Around(b, 16.6f, z), 0.6f).Beam(Around(a, 17.9f, z), Around(b, 17.9f, z), 0.3f);
                    if (i % 2 == 0) s[0].Beam(Around(a, 16.6f, z), Around(b, 17.9f, z), 0.2f);
                    if (k == 5) continue;
                    if (i % 2 == 0) s[0].Beam(Around(a, 17.2f, z), Around(a, 17.2f, z + 5.6f), 0.26f);
                    // The glass between, whole, or slipped out of its bars and stopped.
                    float h = Hash(k * 28 + i, 1200);
                    if (h < 0.3f) continue;
                    float slip = h > 0.8f ? -1.6f * Hash(k * 28 + i, 1201) : 0f, turn = slip < 0f ? 0.05f : 0f;
                    s[1 + (i + k) % 2].Sheet(Around(a + 0.01f, 17.3f + slip, z + 0.3f), Around(b - 0.01f + turn, 17.3f + slip * 0.6f, z + 0.3f), Around(b - 0.01f + turn, 17.3f + slip * 0.6f, z + 5.3f), Around(a + 0.01f, 17.3f + slip, z + 5.3f));
                }
            }
            await Slices.Breath;
            for (int e = -1; e <= 1; e += 2) for (int i = 0; i < 14; i++) { float a = i * Tunnel.TwoPi / 14f; s[0].Beam(Around(a, 18f, e * 14f), Around(a, 32f, e * 14f), 0.5f); s[3].Lump(Around(a + 0.22f, 24f, e * 14.4f), Vector3.one * 0.5f, Quaternion.identity, 0f, 9, 6); foreach (float r in new[] { 22f, 27f, 32f }) s[0].Beam(Around(a, r, e * 14f), Around(a + Tunnel.TwoPi / 14f, r, e * 14f), 0.4f); }
            On(g, iron, s[0]);
            On(g, glaze[1], s[1]);
            On(g, night[Slate], s[2]);
            On(g, night[Lit_], s[3]);
            // The clock over the way in, stopped like the rest.
            Sculpt stone = new Sculpt(), dark = new Sculpt(), dial = new Sculpt();
            var mid = new Vector3(0f, 31f, -18f);
            stone.Box(mid + new Vector3(0f, 0f, 2.6f), new Vector3(17f, 17f, 5f)).Box(mid + new Vector3(0f, -9f, 1.8f), new Vector3(20f, 1.6f, 7f)).Box(mid + new Vector3(0f, 9f, 1.8f), new Vector3(20f, 1.4f, 7f));
            stone.Face(mid + new Vector3(-10f, 9.6f, -1f), mid + new Vector3(10f, 9.6f, -1f), mid + new Vector3(0f, 16f, -1f), mid + new Vector3(0f, 16f, -1f), Vector3.back);
            await Slices.Breath;
            for (int e = -1; e <= 1; e += 2) stone.Beam(mid + new Vector3(e * 10.6f, 9.4f, 1f), mid + new Vector3(0f, 16.6f, 1f), 1.4f).Box(mid + new Vector3(e * 8f, 0f, 0f), new Vector3(2f, 16f, 2f));
            dial.Lathe(new[] { new Vector2(0f, 0f), new Vector2(5.8f, 0f) }, 40, mid, Quaternion.Euler(-90f, 0f, 0f));
            await Slices.Breath;
            for (int k = 0; k < 40; k++) { float a = k * Tunnel.TwoPi / 40f; stone.Beam(mid + Around(a, 6.2f, -0.3f), mid + Around(a + Tunnel.TwoPi / 40f, 6.2f, -0.3f), 0.9f); }
            await Slices.Breath;
            for (int k = 0; k < 12; k++) { float a = k * Tunnel.TwoPi / 12f; dark.Beam(mid + Around(a, 4.4f, -0.2f), mid + Around(a, 5.4f, -0.2f), k % 3 == 0 ? 0.5f : 0.3f); }
            dark.Beam(mid + Vector3.back * 0.4f, mid + Around(1.9f, 4.6f, -0.4f), 0.36f).Beam(mid + Vector3.back * 0.4f, mid + Around(0.2f, 3f, -0.4f), 0.54f);
            On(g, night[Trim], stone);
            On(g, night[Pane], dark);
            On(g, night[Lit_], dial);
            await Slices.Breath;
            Portal(g);
        }

        // ---------------------------------------------------------------- the Held Moment

        async void Held()
        {
            night = City(0.62f, t => Color.Lerp(t.Rock, new Color(0.4f, 0.38f, 0.44f), 0.5f));
            glaze = Glazing(0.6f);
            iron = Solid(t => t.Rock * 0.22f, 0.05f, Surface.Plate, 4f);
            ground = Solid(t => Color.Lerp(t.Rock, new Color(0.22f, 0.2f, 0.22f), 0.6f) * 0.4f, 0.06f, Surface.Rock, 6f);
            CloudFloor(-34f, 1.4f);
            // Masonry thrown out from whatever is ahead, every piece with its trail of dust still on it, pointing back the way it came.
            Material dust = Solid(t => Color.Lerp(t.Fog, t.Rock, 0.45f) * 0.62f, 0.12f);
            for (int v = 0; v < 4; v++)
            {
                await Slices.Breath;
                Sculpt[] s = Sculpts(3);
                Quaternion q = Quaternion.Euler(30f * v, 50f, 20f);
                Ashlar(s[0], Vector3.zero, new Vector3(4.6f, 3f, 3.8f), q, v + 1210);
                s[1].Box(q * new Vector3(0f, 1.7f, 0f), new Vector3(5f, 0.6f, 4.2f), q);
                if (v % 2 == 0) s[1].Tube(new[] { q * new Vector3(-1f, 1.5f, 0f), q * new Vector3(-1f, 7.5f, 0.4f) }, new[] { 0.8f, 0.7f }, 12); else for (int k = 0; k < 4; k++) s[0].Box(q * new Vector3(2f + 1.3f * k, -1f + k, 1f - k), new Vector3(1.4f, 0.8f, 1.1f), q * Quaternion.Euler(20f * k, 0f, 30f));
                for (int k = 0; k < 13; k++) { float u = k / 12f; s[2].Lump(new Vector3((Hash(k, v + 1213) - 0.5f) * 2.4f * (1f - u), (Hash(k, v + 1214) - 0.5f) * 2.4f * (1f - u), 2f + 11f * u), Vector3.one * (0.62f * (1f - u) + 0.1f), Quaternion.identity, 0.2f, 7, 5); }
                Mesh[] made = new Mesh[3];
                for (int k = 0; k < 3; k++) made[k] = s[k].Done("flung stone");
                for (int i = 0; i < 6; i++)
                {
                    int id = v * 6 + i;
                    float a = id * 2.399f, r = 24f + 20f * Hash(id, 1216), big = 0.7f + 0.8f * Hash(id, 1217);
                    Transform t = Node("Flung Stone", Vector3.zero), j = Joint(t, Around(a, r, 0f));
                    Vector3 way = (Around(a, 1f, 0f) + Vector3.back * 1.4f).normalized;
                    j.localRotation = Quaternion.LookRotation(-way);
                    j.localScale = Vector3.one * big;
                    Part(j, "Stone", made[0], night[Wall_], Vector3.zero, Vector3.zero, Vector3.one);
                    Part(j, "Stone", made[1], night[Trim], Vector3.zero, Vector3.zero, Vector3.one);
                    Part(j, "Dust", made[2], dust, Vector3.zero, Vector3.zero, Vector3.one);
                    flung.Add((j, j.localPosition, Around(a, 1f, 0f), id));
                    Stand(t, 0f, 0f, Back + (id + 0.5f) * Span / 24f);
                }
            }
            Pieces(2, 11f);
            Material[] of = { night[0], night[1], night[2], night[3], night[4], night[5], ground, iron };
            await Slices.Breath;
            for (int i = 0; i < 7; i++) Piece(streets[i % 2], of, (i + 0.5f) * Span / 7f, (i % 2 == 0 ? 0.1f : Mathf.PI - 0.1f) + 0.9f * (Hash(i, 1220) - 0.5f), 44f + 16f * Hash(i, 1221), Quaternion.Euler(40f * (Hash(i, 1222) - 0.5f), 360f * Hash(i, 1223), 34f * (Hash(i, 1224) - 0.5f)), i + 160, 4f);
            Stopped(9, 52, glaze);
            await Slices.Breath;
            for (int i = 0; i < 10; i++) Card(true, i, new Vector3((i % 2 * 2f - 1f) * 34f, 6f, (i + 0.5f) * Span / 10f), new Vector3(0f, 0f, 20f), new Vector2(12f, 80f), 0.09f, t => t.Accent, 0.1f);
            await Slices.Breath;
            for (int i = 0; i < 14; i++) Card(false, i, new Vector3((i % 2 * 2f - 1f) * (5f + 40f * Hash(i, 1226)), -28f, (i + 0.5f) * Span / 14f), Vector3.zero, new Vector2(32f, 7f), 0.36f, t => Color.Lerp(t.Fog, t.Rock, 0.35f), 0.15f);
        }
    }
}
