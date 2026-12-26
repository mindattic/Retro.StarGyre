using System;
using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Stage 29, Rig Field: platforms still pumping over a sea that is draining away. The Standing Rigs, decks on tall legs in the last of
    /// a copper evening, flares alight. Through the shaft of a concrete base to the Dry Legs, the sea bed itself, with the water that is left
    /// going over its edges and the rigs standing up out of the mud. And by a hole in a grounded hull to the Slick, black water
    /// under grey smoke with fire on it well out to the sides; grey and cold in the middle, for the tanker is black and burning.
    /// </summary>
    public sealed class RigStretches : LandPlace
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() => Biomes.Own<RigStretches>(29);

        const float Water = -14f;
        static readonly Color Fire = new Color(1f, 0.5f, 0.17f);

        protected override District[] Stretch() => new[]
        {
            new District
            {
                Name = "The Standing Rigs", Build = Standing, Up = 0f,
                Look = t =>
                {
                    t.Rock = new Color(0.44f, 0.38f, 0.34f); t.Accent = new Color(1f, 0.66f, 0.3f);
                    t.Fog = new Color(0.31f, 0.185f, 0.13f); t.Background = new Color(0.155f, 0.098f, 0.095f);
                    t.FogStart = 42f; t.FogEnd = 205f;
                },
                Air = new Surrounds.Place { Banks = 26, Thick = 0.26f, Size = 44f, Tint = 0.25f, From = 190f, To = 350f }
            },
            new District
            {
                Name = "The Dry Legs", From = 0.3f, Gate = Shaft, Build = Dry, Up = 0f,
                Look = t =>
                {
                    t.Rock = new Color(0.4f, 0.36f, 0.29f); t.Accent = new Color(0.86f, 0.88f, 0.78f);
                    t.Fog = new Color(0.215f, 0.205f, 0.165f); t.Background = new Color(0.105f, 0.105f, 0.09f);
                    t.FogStart = 32f; t.FogEnd = 172f;
                },
                Air = new Surrounds.Place { Banks = 30, Thick = 0.32f, Size = 36f, Pale = 0.2f, From = 190f, To = 345f }
            },
            new District
            {
                Name = "The Slick", From = 0.62f, Gate = Hulk, Build = Slick, Up = 0f,
                Look = t =>
                {
                    t.Rock = new Color(0.33f, 0.35f, 0.39f); t.Accent = new Color(1f, 0.52f, 0.2f);
                    t.Fog = new Color(0.2f, 0.215f, 0.25f); t.Background = new Color(0.105f, 0.115f, 0.14f);
                    t.FogStart = 34f; t.FogEnd = 180f;
                },
                Air = new Surrounds.Place { Banks = 34, Thick = 0.36f, Size = 42f, From = 190f, To = 350f }
            }
        };

        // ---------------------------------------------------------------- what moves

        sealed class Flare { public Item It; public MeshRenderer[] Tongues; public Vector3 At; public float Size, Late; }
        readonly List<Flare> flares = new List<Flare>();
        readonly List<(Transform T, float Late, float Much)> jibs = new List<(Transform, float, float)>();
        readonly List<(Item It, float High, float Rate, float Late)> spill = new List<(Item, float, float, float)>();
        static Material flame;

        protected override void Stir(float dt)
        {
            foreach (Flare f in flares)
            {
                if (!f.It.T.gameObject.activeInHierarchy) continue;
                float near = Ease(Sight0, 120f, f.It.Pos.z) * Ease(-14f, 2f, f.It.Pos.z);
                for (int i = 0; i < f.Tongues.Length; i++)
                {
                    // Puffs that leave the burner, stream off down the wind, and go from yellow to red to nothing.
                    float u = Mathf.Repeat(Clock * 0.9f + (float)i / f.Tongues.Length + f.Late, 1f), wide = f.Size * (0.5f + 1.5f * u * (1.3f - u));
                    Transform t = f.Tongues[i].transform;
                    t.localPosition = f.At + new Vector3(f.Size * (2.6f * u * u + 0.3f * Mathf.Sin(Clock * 5f + i * 2f) * u), f.Size * 3f * u, 0f);
                    t.localScale = new Vector3(wide, wide * 1.25f, 1f);
                    Color c = Color.Lerp(new Color(1f, 0.74f, 0.36f), new Color(0.8f, 0.17f, 0.05f), u) * (0.62f * (1f - u) * Mathf.Min(1f, u * 8f) * near);
                    c.a = 1f;
                    Look.Fade(f.Tongues[i], c, Color.black, 0.999f);
                }
            }
            foreach (var j in jibs) j.T.localRotation = Quaternion.Euler(0f, j.Much * Mathf.Sin(Clock * 0.16f + j.Late), 0f);
            foreach (var s in spill) if (s.It.T.gameObject.activeSelf) s.It.T.localPosition += Vector3.down * (s.High * Mathf.Repeat(Clock * s.Rate + s.Late, 1f));
        }
        const float Sight0 = 175f;

        void Burn(Transform on, Item it, Vector3 at, float size, float late)
        {
            if (flame == null) flame = Look.Halo(Color.white, 1f);
            var r = new MeshRenderer[7];
            for (int i = 0; i < r.Length; i++) r[i] = Part(on, "Flame", Look.HaloCard, flame, at, Vector3.zero, Vector3.one).GetComponent<MeshRenderer>();
            flares.Add(new Flare { It = it, Tongues = r, At = at, Size = size, Late = late });
        }

        // ---------------------------------------------------------------- what a rig is made of

        Material steel, dull, rust, yellow, black, lamp;

        void Paints(float bright)
        {
            steel = Solid(t => t.Rock * (0.5f * bright), 0.07f, Surface.Plate, 5f);
            dull = Solid(t => t.Rock * (0.3f * bright), 0.05f, Surface.Plate, 6f);
            rust = Solid(t => Color.Lerp(t.Rock, new Color(0.42f, 0.19f, 0.1f), 0.65f) * (0.46f * bright), 0.06f, Surface.Plate, 7f);
            yellow = Solid(t => Color.Lerp(t.Rock, new Color(0.85f, 0.55f, 0.1f), 0.75f) * (0.5f * bright), 0.08f, Surface.Plate, 5f);
            black = Solid(t => t.Rock * (0.12f * bright), 0.03f);
            lamp = Shine(t => new Color(1f, 0.82f, 0.52f) * 1.05f);
        }

        /// <summary>
        /// One platform, its middle at c on the level of its lowest deck, foot where its legs go down to: steel, dull, rust, yellow, black, lamps.
        /// Its own +x is its outer side; the flare boom goes out that way and up.
        /// </summary>
        static void Platform(Sculpt[] s, Vector3 c, float half, float foot, int decks, int seed, bool derrick)
        {
            float deep = half * 0.85f;
            Vector3 P(float x, float y, float z) => c + new Vector3(x, y, z);
            // Legs, splayed a little, with braces from one to the next.
            var top = new Vector3[4];
            var end = new Vector3[4];
            for (int k = 0; k < 4; k++)
            {
                float x = k == 0 || k == 3 ? -1f : 1f, z = k < 2 ? -1f : 1f;
                top[k] = P(x * half * 0.72f, 0f, z * deep * 0.72f);
                end[k] = new Vector3(c.x + x * half * 0.95f, foot, c.z + z * deep * 0.95f);
                s[2].Tube(new[] { end[k], top[k] }, new[] { 1.15f, 0.95f }, 12);
                s[3].Tube(new[] { Vector3.Lerp(top[k], end[k], 0.02f), Vector3.Lerp(top[k], end[k], 0.12f) }, new[] { 1.12f, 1.14f }, 12);
            }
            int bays = Mathf.Max(1, Mathf.RoundToInt((c.y - foot) / 13f));
            for (int k = 0; k < 4; k++)
                for (int b = 0; b < bays; b++)
                {
                    int n = (k + 1) % 4;
                    float u = b / (float)bays, w = (b + 1f) / bays;
                    s[2].Tube(new[] { Vector3.Lerp(top[k], end[k], u), Vector3.Lerp(top[n], end[n], w) }, new[] { 0.42f, 0.42f }, 7).Tube(new[] { Vector3.Lerp(top[n], end[n], u), Vector3.Lerp(top[k], end[k], w) }, new[] { 0.42f, 0.42f }, 7).Tube(new[] { Vector3.Lerp(top[k], end[k], w), Vector3.Lerp(top[n], end[n], w) }, new[] { 0.36f, 0.36f }, 7);
                }
            // The wells going down in a bundle under the middle.
            for (int k = 0; k < 5; k++) s[1].Tube(new[] { new Vector3(c.x + (k - 2) * 0.9f, foot, c.z + (k % 2) * 1.4f - 0.7f), P((k - 2) * 0.9f, 0f, (k % 2) * 1.4f - 0.7f) }, new[] { 0.3f, 0.3f }, 7);
            for (int d = 0; d < decks; d++)
            {
                float y = d * 4.4f, w = half * (1f - 0.05f * d);
                s[0].Box(P(0f, y, 0f), new Vector3(w * 2f, 0.8f, deep * 2f));
                s[3].Box(P(0f, y + 0.1f, -deep), new Vector3(w * 2f, 0.36f, 0.2f)).Box(P(-w, y + 0.1f, 0f), new Vector3(0.2f, 0.36f, deep * 2f));
                for (int k = 0; k <= 6; k++) { float u = k / 3f - 1f; s[1].Beam(P(u * w, y + 0.4f, -deep), P(u * w, y + 1.7f, -deep), 0.12f).Beam(P(-w, y + 0.4f, u * deep), P(-w, y + 1.7f, u * deep), 0.12f); }
                s[1].Beam(P(-w, y + 1.7f, -deep), P(w, y + 1.7f, -deep), 0.13f).Beam(P(-w, y + 1.7f, -deep), P(-w, y + 1.7f, deep), 0.13f);
                if (d == decks - 1) break;
                for (int k = 0; k < 7; k++)
                {
                    float x = (Hash(k, seed + d) - 0.5f) * w * 1.6f, z = (Hash(k, seed + d + 5) - 0.5f) * deep * 1.6f, big = 1.4f + 1.8f * Hash(k, seed + d + 9);
                    if (k % 3 == 0) s[k % 2].Tube(new[] { P(x - big, y + 1.9f, z), P(x + big, y + 1.9f, z) }, new[] { 1.2f, 1.2f }, 12);
                    else if (k % 3 == 1) s[0].Box(P(x, y + 2f, z), new Vector3(big * 1.8f, 3.2f, big * 1.5f));
                    else s[1].Tube(new[] { P(x, y + 0.4f, z), P(x, y + 3.9f, z) }, new[] { 0.9f, 0.9f }, 12);
                }
                // Pipe runs along the faces you see, and the lights under the deck above.
                for (int k = 0; k < 3; k++) s[k == 1 ? 3 : 1].Tube(new[] { P(-w * 0.96f, y + 2.4f + 0.55f * k, -deep * 0.98f), P(w * 0.96f, y + 2.4f + 0.55f * k, -deep * 0.98f) }, new[] { 0.2f, 0.2f }, 6);
                for (int k = 0; k < 6; k++) if (Hash(k, seed + d + 12) > 0.3f) s[5].Box(P((k / 2.5f - 1f) * w * 0.9f, y + 3.8f, -deep - 0.05f), new Vector3(0.7f, 0.2f, 0.2f)).Box(P(-w - 0.05f, y + 3.8f, (k / 2.5f - 1f) * deep * 0.9f), new Vector3(0.2f, 0.2f, 0.7f));
            }
            float roof = (decks - 1) * 4.4f + 0.4f;
            // Quarters: rows of windows, a round deck to land on over the edge.
            Vector3 q = new Vector3(half * 0.5f, roof + 2.8f, deep * 0.3f);
            s[0].Box(P(q.x, q.y, q.z), new Vector3(half * 0.8f, 5.6f, deep * 0.9f)).Box(P(q.x, q.y + 3f, q.z), new Vector3(half * 0.86f, 0.4f, deep));
            for (int f = 0; f < 2; f++) for (int k = 0; k < 6; k++) (Hash(k + f * 6, seed + 20) > 0.45f ? s[5] : s[4]).Box(P(q.x + (k / 2.5f - 1f) * half * 0.34f, q.y - 1.1f + 2.3f * f, q.z - deep * 0.46f), new Vector3(0.62f, 0.8f, 0.12f));
            s[0].Lathe(new[] { new Vector2(0f, 0f), new Vector2(4.4f, 0f), new Vector2(4.4f, 0.4f), new Vector2(0f, 0.4f) }, 8, P(half * 0.75f, q.y + 4f, q.z), Quaternion.Euler(0f, 22.5f, 0f));
            s[1].Beam(P(half * 0.5f, q.y + 3f, q.z), P(half * 0.75f, q.y + 4f, q.z), 0.5f);
            if (derrick)
            {
                // Four legs drawn in to a crown, braced all the way up.
                Vector3 D(int k, float u) { float w = Mathf.Lerp(3.4f, 0.9f, u); return P(-half * 0.32f + (k == 0 || k == 3 ? -w : w), roof + 19f * u, -deep * 0.12f + (k < 2 ? -w : w)); }
                for (int k = 0; k < 4; k++)
                {
                    s[3].Beam(D(k, 0f), D(k, 1f), 0.42f);
                    for (int b = 0; b < 6; b++) { int n = (k + 1) % 4; s[1].Beam(D(k, b / 6f), D(n, (b + 1) / 6f), 0.2f).Beam(D(n, b / 6f), D(k, (b + 1) / 6f), 0.2f).Beam(D(k, b / 6f), D(n, b / 6f), 0.24f); }
                }
                s[0].Box(P(-half * 0.32f, roof + 19.2f, -deep * 0.12f), new Vector3(2.6f, 0.8f, 2.6f)).Tube(new[] { P(-half * 0.32f, roof, -deep * 0.12f), P(-half * 0.32f, roof + 18f, -deep * 0.12f) }, new[] { 0.24f, 0.24f }, 6);
                s[3].Box(P(-half * 0.32f, roof + 9f, -deep * 0.12f), new Vector3(1.4f, 2f, 1.4f));
            }
            Lattice(s[1], P(half * 0.9f, roof - 1f, -deep * 0.5f), P(half * 0.9f + 13f, roof + 9f, -deep * 0.5f), 1.5f, 1.5f, 0.24f, 8);
            s[1].Tube(new[] { P(half * 0.9f, roof - 0.4f, -deep * 0.5f), P(half * 0.9f + 13f, roof + 9.6f, -deep * 0.5f), P(half * 0.9f + 13.4f, roof + 11f, -deep * 0.5f) }, new[] { 0.3f, 0.3f, 0.45f }, 7);
        }
        static Vector3 Burner(Vector3 c, float half, int decks) => c + new Vector3(half * 0.9f + 13.4f, (decks - 1) * 4.4f + 11.8f, -half * 0.425f);

        /// <summary>A pedestal crane: the part that stands, and the part that swings.</summary>
        void Crane(Transform on, Vector3 at, float reach, float late)
        {
            Put(on, "Pedestal", yellow, s => s.Tube(new[] { at + Vector3.down * 5f, at }, new[] { 0.8f, 0.8f }, 10));
            Transform j = Joint(on, at), swing = Joint(j, Vector3.zero);
            Put(swing, "Jib", yellow, s => { s.Box(new Vector3(0f, 1.1f, 0.6f), new Vector3(2f, 2.2f, 2.6f)); Lattice(s, new Vector3(0f, 1f, -1f), new Vector3(0f, 6.5f, -reach), 1.1f, 1.1f, 0.18f, 9); });
            Put(swing, "Wires", black, s => s.Beam(new Vector3(0f, 2f, 1.4f), new Vector3(0f, 5.6f, 1f), 0.4f).Beam(new Vector3(0f, 5.6f, 1f), new Vector3(0f, 6.5f, -reach), 0.1f).Beam(new Vector3(0f, 6.5f, -reach), new Vector3(0f, -3f, -reach), 0.09f).Box(new Vector3(0f, -3.4f, -reach), new Vector3(0.7f, 0.9f, 0.5f)));
            jibs.Add((swing, late, 16f));
        }

        Mesh[] Made(Vector3 c, float half, float foot, int decks, int seed, bool derrick) { Sculpt[] s = Sculpts(6); Platform(s, c, half, foot, decks, seed, derrick); return Cast("Platform", false, s); }

        /// <summary>A sea of two swells crossing, each going its own pace.</summary>
        void Sea(Material a, Material b, float level, float high, float wide)
        {
            for (int n = 0; n < 2; n++)
            {
                int way = n;
                Length[] made = Loft("Sea", Half, 44, r =>
                {
                    float z = r * Half / 44f;
                    var line = new Vector2[31];
                    for (int k = 0; k < 31; k++)
                    {
                        float u = k / 15f - 1f, x = wide * u * (0.35f + 0.65f * Mathf.Abs(u)), w = Round(z);
                        line[k] = new Vector2(x, level + high * (way == 0 ? Mathf.Sin(w * 7f + x * 0.14f) + 0.5f * Mathf.Sin(w * 13f - x * 0.23f) : Mathf.Sin(w * 5f - x * 0.19f) + 0.6f * Mathf.Sin(w * 11f + x * 0.31f)) - (way == 0 ? 0f : high * 0.35f));
                    }
                    return line;
                }, new[] { way == 0 ? a : b }, (r, e) => 0, 1f, n == 0 ? -4f : 6f);
                var m = new Mesh[made.Length];
                for (int i = 0; i < m.Length; i++) m[i] = made[i].Mesh;
                Smooth(m);
            }
        }

        Material Wet(Func<Theme, Color> mix, float glow, float smooth) { Material m = Solid(mix, glow); m.SetFloat("_Smoothness", smooth); return m; }

        // ---------------------------------------------------------------- the Standing Rigs

        async void Standing()
        {
            Paints(1f);
            Sea(Wet(t => Color.Lerp(t.Background, new Color(0.13f, 0.12f, 0.12f), 0.6f) * 0.9f, 0.12f, 0.88f), Wet(t => Color.Lerp(t.Fog, t.Accent, 0.12f) * 0.42f, 0.12f, 0.8f), Water, 0.42f, 190f);
            var a = Made(new Vector3(33f, 1f, 0f), 11f, -20f, 3, 900, true);
            var b = Made(new Vector3(36f, 5f, 0f), 13f, -20f, 2, 910, false);
            Material[] of = { steel, dull, rust, yellow, black, lamp };
            for (int i = 0; i < 7; i++)
            {
                await Slices.Breath;
                bool tall = i % 3 != 2;
                float side = i % 2 * 2f - 1f, out_ = i % 4 < 2 ? 0f : 22f;
                Transform t = Node("Rig", Vector3.zero), j = Joint(t, new Vector3(side * out_, 0f, 0f));
                j.localScale = new Vector3(side, 1f, 1f);
                Mesh[] shape = tall ? a : b;
                for (int k = 0; k < 6; k++) Part(j, "Rig", shape[k], of[k], Vector3.zero, Vector3.zero, Vector3.one);
                Item it = Stand(t, 0f, 0f, Back + (i + 0.5f) * Span / 7f);
                Burn(j, it, tall ? Burner(new Vector3(33f, 1f, 0f), 11f, 3) : Burner(new Vector3(36f, 5f, 0f), 13f, 2), 3.2f, i * 0.37f);
                Crane(j, tall ? new Vector3(26f, 16.5f, -7f) : new Vector3(28f, 16f, -8f), 11f, i * 1.3f);
                if (i % 2 == 0) Light(j, tall ? new Vector3(29.5f, 30.6f, -1.1f) : new Vector3(42f, 21f, 3f), 0.6f, new Color(1f, 0.2f, 0.12f), i * 0.21f, 0.5f);
            }
            // Loading buoys and the pipes between rigs, lying along the water; a bridge from one to the next.
            for (int i = 0; i < 7; i++)
            {
                await Slices.Breath;
                float side = i % 2 * 2f - 1f, x = side * (17f + 4f * Hash(i, 920));
                Transform t = Node("Buoy", Vector3.zero);
                Put(t, "Float", i % 2 == 0 ? yellow : rust, s => { s.Lathe(new[] { new Vector2(0f, -1.4f), new Vector2(1.9f, -1.2f), new Vector2(2.1f, 0.2f), new Vector2(1.7f, 0.8f), new Vector2(0f, 0.8f) }, 14, new Vector3(x, Water, 0f), Quaternion.identity); for (int k = 0; k < 3; k++) { float r = k * 2.094f; s.Beam(new Vector3(x + Mathf.Cos(r) * 1.1f, Water + 0.8f, Mathf.Sin(r) * 1.1f), new Vector3(x + side * 0.3f, Water + 4.4f, 0f), 0.2f); } });
                Light(t, new Vector3(x + side * 0.3f, Water + 4.7f, 0f), 0.4f, new Color(1f, 0.6f, 0.2f), i * 0.31f, 0.45f);
                Stand(t, 0f, 0f, Back + (i + 0.1f) * Span / 7f);
            }
            await Slices.Breath;
            for (int i = 0; i < 10; i++) Card(true, i, new Vector3((i % 2 * 2f - 1f) * (30f + 12f * Hash(i, 924)), Water + 1.4f, (i + 0.5f) * Span / 10f), Vector3.zero, new Vector2(34f, 5f), 0.16f, t => Fire, 1.6f);
            await Slices.Breath;
            for (int i = 0; i < 16; i++) Card(false, i, new Vector3((i % 2 * 2f - 1f) * (8f + 44f * Hash(i, 926)), Water + 3f + 3f * Hash(i, 927), (i + 0.5f) * Span / 16f), Vector3.zero, new Vector2(30f, 5f), 0.3f, t => Color.Lerp(t.Fog, t.Accent, 0.16f), 0.4f);
        }

        // ---------------------------------------------------------------- down the shaft

        Material concrete, wet, slime;

        async void Shaft()
        {
            Transform g = Hole("Shaft", new[] { wet, concrete }, (a, u) => 16f + 0.5f * Mathf.Sin(u * 40f), a => 80f, -13f, 13f, 0.3f, (a, r, face) => face == 0 ? 0 : 1);
            Sculpt[] s = Sculpts(3);
            await Slices.Breath;
            for (int k = 0; k < 6; k++) { float z = -13f + 5.2f * k; s[0].Lathe(new[] { new Vector2(17.4f, -0.8f), new Vector2(15.1f, -0.6f), new Vector2(15.1f, 0.6f), new Vector2(17.4f, 0.8f) }, 40, new Vector3(0f, 0f, z), Quaternion.Euler(90f, 0f, 0f)); }
            await Slices.Breath;
            foreach (float a in new[] { 0.5f, 0.72f, 2.4f, 3.7f, 5.4f }) s[1].Tube(new[] { Around(a, 15.4f, -15f), Around(a, 15.4f, 15f) }, new[] { 0.55f, 0.55f }, 9);
            for (int e = -1; e <= 1; e += 2)
            {
                await Slices.Breath;
                // Its neighbours in the same block, stopped with plates, and the steel that stood on it.
                for (int k = 0; k < 7; k++) { float a = k * Tunnel.TwoPi / 7f + 0.3f; s[2].Lathe(new[] { new Vector2(9.6f, 0f), new Vector2(9.6f, 1.8f), new Vector2(8.2f, 1.8f), new Vector2(7.8f, 0.6f), new Vector2(0f, 0.9f) }, 24, Around(a, 33f, e * 13f), Quaternion.Euler(e * 90f, 0f, 0f)); s[0].Lathe(new[] { new Vector2(3f, 0.8f), new Vector2(3f, 1.6f), new Vector2(0f, 1.6f) }, 14, Around(a, 33f, e * 13f), Quaternion.Euler(e * 90f, 0f, 0f)); }
                for (int k = 0; k < 9; k++) s[1].Beam(new Vector3(-60f + 15f * k, 44f, e * 13.5f), new Vector3(-54f + 15f * k, -50f, e * 13.5f), 0.9f);
            }
            On(g, steel, s[0]);
            On(g, rust, s[1]);
            On(g, concrete, s[2]);
            await Slices.Breath;
            Portal(g);
        }

        // ---------------------------------------------------------------- the Dry Legs

        async void Dry()
        {
            Paints(0.92f);
            concrete = Solid(t => t.Rock * 0.46f, 0.07f, Surface.Rock, 24f);
            wet = Wet(t => t.Rock * 0.22f, 0.06f, 0.7f);
            slime = Solid(t => Color.Lerp(t.Rock, new Color(0.2f, 0.28f, 0.14f), 0.6f) * 0.36f, 0.05f, Surface.Hide, 7f);
            Material mud = Solid(t => t.Rock * 0.32f, 0.06f, Surface.Rock, 26f), pool = Wet(t => Color.Lerp(t.Fog, t.Rock, 0.2f) * 0.5f, 0.2f, 0.93f), white = Solid(t => Color.Lerp(t.Accent, t.Fog, 0.45f) * 0.62f, 0.24f), green = Wet(t => Color.Lerp(t.Fog, new Color(0.2f, 0.3f, 0.27f), 0.6f) * 0.7f, 0.12f, 0.85f);
            Sweep("Sea Bed", Half, 40, z =>
            {
                float w = Round(z);
                float[] x = { -70f, -52f, -38f, -27f, -18f, -10f, -3f, 4f, 11f, 19f, 28f, 39f, 52f, 70f };
                var p = new Vector2[x.Length];
                for (int k = 0; k < p.Length; k++) { float far = Mathf.Abs(x[k] - 5f * Mathf.Sin(w)); p[k] = new Vector2(x[k], -25f + 3.6f * Ease(5f, 21f, far) + 1.1f * Mathf.Sin(w * 4f + x[k] * 0.3f) * Ease(8f, 20f, far) + 0.9f * Mathf.Sin(w * 9f + k * 1.7f) * Ease(6f, 18f, far)); }
                return p;
            }, new[] { mud }, (r, e) => 0, 1f);
            Sweep("What Is Left", Half, 8, z => new[] { new Vector2(-22f, -23.7f), new Vector2(0f, -23.75f), new Vector2(22f, -23.7f) }, new[] { pool }, (r, e) => 0, 1f);
            // The sea stands off to either side yet, and comes down over its edge.
            for (int s = -1; s <= 1; s += 2)
            {
                await Slices.Breath;
                float side = s;
                Sweep("The Fall", Half, 72, z =>
                {
                    float w = Round(z), edge = 58f + 5f * Mathf.Sin(w * 2f + side) + 2f * Mathf.Sin(w * 5f), rope = 1.1f * Mathf.Sin(w * 17f) + 0.8f * Mathf.Sin(w * 31f + side);
                    return new[] { new Vector2(side * (edge - 7f + rope), -25f), new Vector2(side * (edge - 5.4f + rope), -14f), new Vector2(side * (edge - 3f + 0.8f * rope), -3f), new Vector2(side * edge, 2.6f + 0.2f * rope), new Vector2(side * (edge + 4f), 4f), new Vector2(side * (edge + 40f), 4.4f), new Vector2(side * 190f, 4.4f) };
                }, new[] { white, green }, (r, e) => e < 2 ? (r % 5 == 3 ? 1 : 0) : 1, side);
            }
            for (int i = 0; i < 24; i++)
            {
                await Slices.Breath;
                // Its spray, piling up at the foot.
                float side = i % 2 * 2f - 1f;
                Card(false, i, new Vector3(side * 47f, -20f, (i + 0.5f) * Span / 24f), Vector3.zero, new Vector2(26f, 13f), 0.42f, t => Color.Lerp(t.Fog, t.Accent, 0.4f), 0.6f);
            }
            // The rigs, seen from under: they go up out of sight on legs crusted as high as the water used to be.
            var a = Made(new Vector3(36f, 24f, 0f), 13f, -27f, 2, 970, false);
            Material[] of = { steel, dull, rust, yellow, black, lamp };
            Sculpt[] crust = Sculpts(2);
            for (int k = 0; k < 4; k++)
            {
                await Slices.Breath;
                float x = 36f + (k == 0 || k == 3 ? -1f : 1f) * 12.1f, z = (k < 2 ? -1f : 1f) * 10.3f;
                for (int i = 0; i < 9; i++) crust[i % 2].Lump(new Vector3(x, -24f + 2.7f * i, z), new Vector3(1.7f + 0.8f * Hash(i, k + 975), 1.9f, 1.7f + 0.8f * Hash(i, k + 976)), Quaternion.Euler(0f, 90f * Hash(i, k), 0f), 0.24f, 10, 6);
                crust[1].Box(new Vector3(x, -25f, z), new Vector3(6f, 3f, 6f));
            }
            Mesh[] shells = Cast("Crust", true, crust);
            for (int i = 0; i < 6; i++)
            {
                await Slices.Breath;
                float side = i % 2 * 2f - 1f;
                Transform t = Node("Dry Rig", Vector3.zero), j = Joint(t, Vector3.zero);
                j.localScale = new Vector3(side, 1f, 1f);
                for (int k = 0; k < 6; k++) Part(j, "Rig", a[k], of[k], Vector3.zero, Vector3.zero, Vector3.one);
                Part(j, "Crust", shells[0], slime, Vector3.zero, Vector3.zero, Vector3.one);
                Part(j, "Crust", shells[1], concrete, Vector3.zero, Vector3.zero, Vector3.one);
                Stand(t, 0f, 0f, Back + (i + 0.5f) * Span / 6f);
            }
            // What was on the bottom: pipelines on their saddles, wellheads, ribs of old boats, an anchor's chain.
            for (int i = 0; i < 10; i++)
            {
                await Slices.Breath;
                Transform t = Node("Pipeline", Vector3.zero);
                Put(t, "Pipe", rust, s => { for (int k = 0; k < 2; k++) s.Tube(new[] { new Vector3(-17f - 2.4f * k, -20.2f, -11f), new Vector3(-17.2f - 2.4f * k, -20.4f, 0f), new Vector3(-17f - 2.4f * k, -20.2f, 11.2f) }, new[] { 0.9f, 0.9f, 0.9f }, 10); });
                Put(t, "Saddle", concrete, s => s.Box(new Vector3(-18.2f, -21.8f, 0f), new Vector3(6f, 2f, 1.6f)));
                Stand(t, 0f, 0f, Back + i * Span / 10f);
            }
            for (int i = 0; i < 8; i++)
            {
                await Slices.Breath;
                float side = i % 3 == 0 ? -1f : 1f, x = side * (side < 0f ? 25f : 19f + 4f * Hash(i, 980));
                Transform t = Node(i % 2 == 0 ? "Wellhead" : "Old Ribs", Vector3.zero);
                if (i % 2 == 0) Put(t, "Tree", yellow, s => { s.Tube(new[] { new Vector3(x, -24f, 0f), new Vector3(x, -14.5f, 0f) }, new[] { 0.9f, 0.6f }, 10); for (int k = 0; k < 3; k++) { s.Beam(new Vector3(x - 1.9f, -20f + 2.2f * k, 0f), new Vector3(x + 1.9f, -20f + 2.2f * k, 0f), 0.6f); s.Lathe(new[] { new Vector2(0.9f, -0.15f), new Vector2(0.9f, 0.15f), new Vector2(0.6f, 0.15f) }, 12, new Vector3(x + 2.1f, -20f + 2.2f * k, 0f), Quaternion.Euler(0f, 0f, 90f)); } for (int k = 0; k < 4; k++) s.Beam(new Vector3(x + (k % 2 - 0.5f) * 5f, -23.6f, (k / 2 - 0.5f) * 5f), new Vector3(x, -18f, 0f), 0.3f); });
                else Put(t, "Ribs", rust, s => { s.Tube(new[] { new Vector3(x, -22.4f, -11f), new Vector3(x, -22.8f, 0f), new Vector3(x, -21f, 11f) }, new[] { 0.6f, 0.7f, 0.5f }, 7); for (int k = 0; k < 9; k++) for (int e = -1; e <= 1; e += 2) { float z = -10f + 2.4f * k, w = 3.6f * Mathf.Sin(Mathf.PI * (0.12f + 0.095f * k)), high = 4.5f * (0.4f + 0.6f * Hash(k, i + e + 984)); s.Tube(new[] { new Vector3(x, -22.6f, z), new Vector3(x + e * w * 0.8f, -21.4f, z), new Vector3(x + e * w, -22f + high, z) }, new[] { 0.34f, 0.3f, 0.16f }, 6); } });
                Stand(t, 0f, 0f, Back + (i + 0.35f) * Span / 8f);
            }
            await Slices.Breath;
            for (int i = 0; i < 16; i++) Card(false, i, new Vector3((i % 2 * 2f - 1f) * (3f + 26f * Hash(i, 986)), -20.6f, (i + 0.5f) * Span / 16f), Vector3.zero, new Vector2(20f, 4f), 0.3f, t => Color.Lerp(t.Fog, t.Accent, 0.2f), 0.4f);
            // Water still running out of the decks.
            var drip = new Sculpt();
            await Slices.Breath;
            for (int k = 0; k < 16; k++) drip.Lump(new Vector3(23f + 26f * Hash(k, 988), 3f * Hash(k, 989), 20f * (Hash(k, 990) - 0.5f)), new Vector3(0.07f, 1.1f, 0.07f), Quaternion.identity, 0f, 4, 3);
            await Slices.Breath;
            Mesh drops = drip.Done("drips");
            Material thread = Shine(t => Color.Lerp(t.Fog, t.Accent, 0.6f));
            for (int i = 0; i < 12; i++)
            {
                await Slices.Breath;
                float side = i % 2 * 2f - 1f;
                Transform t = Node("Drips", Vector3.zero), j = Joint(t, new Vector3(0f, 22f, 0f));
                j.localScale = new Vector3(side, 1f, 1f);
                Part(j, "Drips", drops, thread, Vector3.zero, Vector3.zero, Vector3.one);
                spill.Add((Stand(t, 0f, 0f, Back + (i / 2 * 2 + i % 2 + 0.5f) * Span / 6f % Span), 42f, 0.8f, Hash(i, 992)));
            }
        }

        // ---------------------------------------------------------------- through a grounded hull

        Material plate, red;

        async void Hulk()
        {
            Transform g = Hole("Hulk", new[] { black, plate, red }, (a, u) => 15.6f + 3f * Uneven(a, u * 2f + 5f), a => 82f, -9f, 9f, 0.8f, (a, r, face) => face == 0 ? 0 : Mathf.Sin(a) * r < -14f ? 2 : 1);
            Sculpt[] s = Sculpts(4);
            for (int e = -1; e <= 1; e += 2)
            {
                await Slices.Breath;
                // Her plates peeled back from the hole in strips, her frames cut through.
                for (int i = 0; i < 22; i++)
                {
                    float a = i * Tunnel.TwoPi / 22f + 0.1f * Hash(i, e + 1001), half = 0.09f + 0.05f * Hash(i, e + 1002), curl = 2f + 4.5f * Hash(i, e + 1003), z = e * 9.6f;
                    Vector3 p0 = Around(a - half, 22f, z), p1 = Around(a + half, 22f, z), q0 = Around(a - half * 0.8f, 18.4f, z + e * curl * 0.5f), q1 = Around(a + half * 0.8f, 18.4f, z + e * curl * 0.5f), r0 = Around(a - half * 0.3f, 18.8f + curl * 0.3f, z + e * curl * 1.3f), r1 = Around(a + half * 0.3f, 18.8f + curl * 0.3f, z + e * curl * 1.3f);
                    int tone = Mathf.Sin(a) < -0.6f ? 1 : 0;
                    s[tone].Sheet(p0, p1, q1, q0).Sheet(q0, q1, r1, r0);
                }
                for (int k = -5; k <= 5; k++) { s[2].Beam(new Vector3(k * 12f, -60f, e * 9.4f), new Vector3(k * 12f, 60f, e * 9.4f), 0.5f); s[2].Beam(new Vector3(-80f, k * 9f, e * 9.4f), new Vector3(80f, k * 9f, e * 9.4f), 0.4f); }
            }
            await Slices.Breath;
            for (int k = 0; k < 4; k++) { float z = -6f + 4f * k; for (int i = 0; i < 30; i++) if (Hash(i, k + 1005) > 0.25f) { float a = i * Tunnel.TwoPi / 30f; s[3].Beam(Around(a, 16.4f, z), Around(a + Tunnel.TwoPi / 30f, 16.4f, z), 0.8f); } }
            On(g, plate, s[0]);
            On(g, red, s[1]);
            On(g, dull, s[2]);
            On(g, rust, s[3]);
            await Slices.Breath;
            Portal(g);
        }

        // ---------------------------------------------------------------- the Slick

        async void Slick()
        {
            Paints(0.8f);
            plate = Solid(t => t.Rock * 0.32f, 0.05f, Surface.Plate, 9f);
            red = Solid(t => Color.Lerp(t.Rock, new Color(0.4f, 0.13f, 0.1f), 0.7f) * 0.42f, 0.05f, Surface.Plate, 9f);
            Sea(Wet(t => t.Background * 0.3f, 0.06f, 0.95f), Wet(t => Color.Lerp(t.Background, new Color(0.12f, 0.1f, 0.16f), 0.5f) * 0.5f, 0.08f, 0.95f), Water, 0.26f, 190f);
            // Fires standing on the water, no nearer than the wreckage they burn on, and their smoke leaning over the way.
            for (int i = 0; i < 10; i++)
            {
                await Slices.Breath;
                float side = i % 2 * 2f - 1f, x = side * (27f + 15f * Hash(i, 1010));
                Transform t = Node("Burning Wreckage", Vector3.zero);
                Put(t, "Wreckage", black, s => { for (int k = 0; k < 7; k++) s.Beam(new Vector3(x + 5f * (Hash(k, i + 1011) - 0.5f), Water - 1f, 7f * (Hash(k, i + 1012) - 0.5f)), new Vector3(x + 9f * (Hash(k, i + 1013) - 0.5f), Water + 1f + 4f * Hash(k, i + 1014), 9f * (Hash(k, i + 1015) - 0.5f)), 0.5f); s.Box(new Vector3(x, Water + 0.2f, 0f), new Vector3(9f, 0.9f, 7f), Quaternion.Euler(6f, 30f * i, 5f)); });
                Item it = Stand(t, 0f, 0f, Back + (i + 0.5f) * Span / 10f);
                for (int k = 0; k < 2; k++) Burn(t, it, new Vector3(x - 2f + 4f * k, Water + 1f, k), 2.6f + 1.5f * Hash(i + k, 1016), i * 0.3f + k * 0.45f);
                Card(true, i, new Vector3(x, Water + 1f, (i + 0.5f) * Span / 10f), Vector3.zero, new Vector2(36f, 7f), 0.3f, m => Fire, 2.2f);
                for (int k = 0; k < 3; k++) Card(false, i + k, new Vector3(x + side * 3f * k, -2f + 11f * k, (i + 0.5f) * Span / 10f + 2f), Vector3.zero, new Vector2(12f + 7f * k, 12f + 4f * k), 0.5f - 0.08f * k, m => Color.Lerp(m.Background * 0.55f, Fire, k == 0 ? 0.1f : 0f), 0.3f);
            }
            // Rigs heeled over and going down; a boom of floats somebody laid to hold it all in.
            var a = Made(new Vector3(0f, 0f, 0f), 12f, -30f, 3, 1020, true);
            Material[] of = { steel, dull, rust, yellow, black, lamp };
            for (int i = 0; i < 5; i++)
            {
                await Slices.Breath;
                float side = i % 2 * 2f - 1f;
                Transform t = Node("Heeled Rig", Vector3.zero), j = Joint(t, new Vector3(side * (43f + 9f * Hash(i, 1021)), -6f - 5f * Hash(i, 1022), 0f));
                j.localRotation = Quaternion.Euler(9f * (Hash(i, 1023) - 0.5f), 0f, side * -(9f + 13f * Hash(i, 1024)));
                j.localScale = new Vector3(side, 1f, 1f);
                for (int k = 0; k < 5; k++) Part(j, "Rig", a[k], of[k], Vector3.zero, Vector3.zero, Vector3.one);
                Stand(t, 0f, 0f, Back + (i + 0.2f) * Span / 5f);
            }
            for (int i = 0; i < 10; i++)
            {
                await Slices.Breath;
                float side = i % 2 * 2f - 1f;
                Transform t = Node("Boom", Vector3.zero);
                Put(t, "Floats", yellow, s => { for (int k = 0; k < 11; k++) { float z = -10f + 2f * k, x = side * (18.5f + 1.6f * Mathf.Sin(z * 0.28f)); s.Lump(new Vector3(x, Water + 0.35f, z), new Vector3(0.6f, 0.6f, 0.9f), Quaternion.identity, 0f, 9, 6); } });
                Stand(t, 0f, 0f, Back + (i + 0.5f) * Span / 10f);
            }
            await Slices.Breath;
            for (int i = 0; i < 18; i++) Card(false, i, new Vector3((i % 2 * 2f - 1f) * (4f + 34f * Hash(i, 1026)), Water + 2.6f, (i + 0.5f) * Span / 18f), Vector3.zero, new Vector2(26f, 4.6f), 0.36f, t => t.Fog * 1.1f, 0.4f);
        }
    }
}
