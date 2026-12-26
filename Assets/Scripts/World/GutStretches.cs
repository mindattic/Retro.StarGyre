using System;
using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Stage 28, Long Gut: inside a living thing the size of a moon. The Red Road, a vault of muscle in long folds that swells and
    /// draws in as a wave goes down it, with an escape pod lodged in the wall and its beacon still going. Past the leaves of a valve
    /// the Breathing Halls, dark and high, held up on pillars of sinew, with trees of vessels standing in the pool and lights at their tips. And through a throat of gristle to the
    /// Ribs, pale arches under a spine, and the heart hung in among them, beating as you go by; cool and misty, for the parasite is dark and brown.
    /// </summary>
    public sealed class GutStretches : LandPlace
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() => Biomes.Own<GutStretches>(28);

        static readonly Color Gold = new Color(1f, 0.8f, 0.42f);

        protected override District[] Stretch() => new[]
        {
            new District
            {
                Name = "The Red Road", Build = Road, Closed = true,
                Look = t =>
                {
                    t.Rock = new Color(0.52f, 0.2f, 0.19f); t.Accent = new Color(1f, 0.66f, 0.38f);
                    t.Fog = new Color(0.13f, 0.038f, 0.034f); t.Background = new Color(0.04f, 0.011f, 0.012f);
                    t.FogStart = 24f; t.FogEnd = 142f;
                },
                Air = new Surrounds.Place()
            },
            new District
            {
                Name = "The Breathing Halls", From = 0.3f, Gate = OpenValve, Build = Halls, Closed = true,
                Look = t =>
                {
                    t.Rock = new Color(0.36f, 0.25f, 0.42f); t.Accent = Gold;
                    t.Fog = new Color(0.062f, 0.036f, 0.09f); t.Background = new Color(0.017f, 0.009f, 0.03f);
                    t.FogStart = 28f; t.FogEnd = 154f;
                },
                Air = new Surrounds.Place()
            },
            new District
            {
                Name = "The Ribs", From = 0.62f, Gate = Gristle, Build = Ribs, Closed = true,
                Look = t =>
                {
                    t.Rock = new Color(0.4f, 0.38f, 0.45f); t.Accent = new Color(0.98f, 0.6f, 0.5f);
                    t.Fog = new Color(0.155f, 0.145f, 0.2f); t.Background = new Color(0.075f, 0.068f, 0.105f);
                    t.FogStart = 30f; t.FogEnd = 156f;
                },
                Air = new Surrounds.Place()
            }
        };

        // ---------------------------------------------------------------- alive

        /// <summary>A wall that gives as the wave goes by: which way each point of it goes.</summary>
        sealed class Skin { public Length L; public Vector2[] Out; public float Much; }
        readonly List<Skin> skins = new List<Skin>();
        readonly List<(Item It, float Wide, float Much)> borne = new List<(Item, float, float)>();
        readonly List<(Transform T, Quaternion Still, float Late)> swaying = new List<(Transform, Quaternion, float)>();
        Transform heart, hanging;
        MeshRenderer kindling;
        District ribs;

        /// <summary>How far the wall has drawn back at z: it only ever goes outward from where it was built.</summary>
        float Swell(float z) { float s = 0.5f + 0.5f * Mathf.Sin(z * 0.055f + Clock * 1.15f); return s * s; }

        /// <summary>Two strokes close together, then a long rest.</summary>
        static float Beat(float t) { t = Mathf.Repeat(t, 1f); float One(float at, float much) { float u = (t - at) / 0.16f; return u <= 0f || u >= 1f ? 0f : much * Mathf.Sin(u * Mathf.PI) * (1f - 0.4f * u); } return One(0f, 1f) + One(0.17f, 0.65f); }

        protected override void Stir(float dt)
        {
            foreach (Skin s in skins)
            {
                if (s.L.On != null && !s.L.On.activeSelf) continue;
                Vector3[] now = s.L.Now;
                float last = float.NaN, much = 0f;
                for (int i = 0; i < now.Length; i++)
                {
                    Vector3 v = now[i];
                    if (v.y < -150f) continue;
                    if (v.z != last) { last = v.z; much = s.Much * Swell(v.z); }
                    now[i] = new Vector3(v.x + s.Out[i].x * much, v.y + s.Out[i].y * much, v.z);
                }
                s.L.Mesh.SetVertices(now, 0, now.Length, UnityEngine.Rendering.MeshUpdateFlags.DontRecalculateBounds);
            }
            foreach (var b in borne)
            {
                if (!b.It.T.gameObject.activeSelf) continue;
                float k = 1f + b.Much * Swell(b.It.Pos.z) / b.Wide;
                b.It.T.localScale = new Vector3(k, k, 1f);
            }
            foreach (var s in swaying) s.T.localRotation = Quaternion.Euler(2.2f * Mathf.Sin(Clock * 0.5f + s.Late), 0f, 2.6f * Mathf.Sin(Clock * 0.37f + s.Late * 2f)) * s.Still;
            if (heart == null) return;
            float beat = Beat(Clock * 0.42f);
            heart.localScale = new Vector3(1f + 0.035f * beat, 1f - 0.02f * beat, 1f + 0.05f * beat);
            Look.Fade(kindling, ribs.Seen.Accent * ((0.05f + 0.2f * beat) * Ease(150f, 90f, hanging.localPosition.z) * Ease(-12f, 14f, hanging.localPosition.z)), Color.black, 0.999f);
        }

        /// <summary>A long living wall, all the way round.</summary>
        void Wall(string name, int rows, int round, Func<float, float, float> far, Material[] of, Func<int, int, int> tone, float much)
        {
            Length[] made = Loft(name, Half, rows, r =>
            {
                var line = new Vector2[round + 1];
                for (int k = 0; k <= round; k++) { float a = (k % round) * Tunnel.TwoPi / round; line[k] = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * far(a, r * Half / rows); }
                return line;
            }, of, tone, 1f);
            var m = new Mesh[made.Length];
            for (int i = 0; i < m.Length; i++) m[i] = made[i].Mesh;
            Smooth(-0.2f, m);
            foreach (Length l in made)
            {
                var out_ = new Vector2[l.Rest.Length];
                for (int i = 0; i < out_.Length; i++) out_[i] = new Vector2(l.Rest[i].x, l.Rest[i].y).normalized;
                skins.Add(new Skin { L = l, Out = out_, Much = much });
            }
        }

        void Bear(Item it, float wide, float much) => borne.Add((it, wide, much));

        Material Flesh(float how, float tile = 9f, float glow = 0.1f) { Material m = Solid(t => t.Rock * how, glow, Surface.Hide, tile); m.SetFloat("_Smoothness", 0.42f); return m; }

        // ---------------------------------------------------------------- the Red Road

        /// <summary>Deep folds running with the way and winding slowly round it, high overhead, never two alike.</summary>
        static float Road(float a, float z)
        {
            float w = Round(z), turn = a + 0.35f * Mathf.Sin(w), fold = Mathf.Abs(Mathf.Sin(turn * 4.5f + 0.5f * Mathf.Sin(w * 2f)));
            float high = Mathf.Max(0f, Mathf.Sin(a));
            return 16.4f + 5.2f * Mathf.Sqrt(fold) + 9f * high * high + 1.6f * (1f + Mathf.Sin(a * 2f + w)) + 0.7f * (1f + Mathf.Sin(w * 6f + 3f * a));
        }

        async void Road()
        {
            Material deep = Flesh(0.26f), mid = Flesh(0.42f), high = Flesh(0.56f), vein = Solid(t => Color.Lerp(t.Rock, new Color(0.34f, 0.1f, 0.2f), 0.6f) * 0.6f, 0.12f), pale = Solid(t => Color.Lerp(t.Rock, new Color(0.85f, 0.68f, 0.52f), 0.6f) * 0.5f, 0.1f, Surface.Hide, 6f);
            const int round = 44;
            Wall("Muscle", 30, round, Road, new[] { deep, mid, high }, (r, e) => { float f = Road((e + 0.5f) * Tunnel.TwoPi / round, r * Half / 30f) - 9f * Mathf.Pow(Mathf.Max(0f, Mathf.Sin((e + 0.5f) * Tunnel.TwoPi / round)), 2f); return f > 23.4f ? 0 : f > 20.6f ? 1 : 2; }, 3f);
            // Vessels lying in the folds, each dividing as it goes.
            for (int v = 0; v < 4; v++)
            {
                await Slices.Breath;
                var s = new Sculpt();
                for (int n = 0; n < 4; n++)
                {
                    float a = Tunnel.TwoPi * (n + 0.7f * Hash(n, v + 800)) / 4f, fat = 0.5f + 0.4f * Hash(n, v + 801);
                    var line = new Vector3[9];
                    var wide = new float[9];
                    for (int k = 0; k < 9; k++) { float u = k / 8f, b = a + 0.25f * Mathf.Sin(u * 5f + n); line[k] = Around(b, Mathf.Max(15f, Road(b, 40f * v + 26f * u) - 0.5f), -13f + 27f * u); wide[k] = fat * Mathf.Sin(Mathf.PI * (0.06f + 0.88f * u)); }
                    s.Tube(line, wide, 7);
                    for (int f = 0; f < 3; f++)
                    {
                        int k = 2 + f * 2;
                        float b = Mathf.Atan2(line[k].y, line[k].x), way = f % 2 == 0 ? 1f : -1f;
                        var twig = new Vector3[5];
                        for (int j = 0; j < 5; j++) twig[j] = j == 0 ? line[k] : Around(b + way * 0.09f * j, Mathf.Max(15f, Road(b + way * 0.09f * j, 40f * v + 13f + line[k].z) - 0.35f), line[k].z + 1.4f * j);
                        s.Tube(twig, new[] { fat * 0.5f, fat * 0.42f, fat * 0.32f, fat * 0.2f, 0f }, 6);
                    }
                }
                Mesh[] made = Cast("Vessels", true, s);
                for (int i = 0; i < 2; i++) Bear(Set("Vessels", made, new[] { vein }, 40f * v + 13f + i * Half), 20f, 3f);
            }
            // Cords stretched over the hollows, from fold to fold.
            for (int v = 0; v < 3; v++)
            {
                await Slices.Breath;
                var s = new Sculpt();
                for (int n = 0; n < 5; n++)
                {
                    float a = Tunnel.TwoPi * (n + Hash(n, v + 804)) / 5f, b = a + 0.5f + 0.4f * Hash(n, v + 805), z = 11f * (Hash(n, v + 806) - 0.5f);
                    Vector3 p = Around(a, 25f, z - 3f), q = Around(b, 25f, z + 4f), m = Around((a + b) * 0.5f, 19.5f, z);
                    s.Tube(new[] { p, Vector3.Lerp(p, m, 0.6f), m, Vector3.Lerp(q, m, 0.6f), q }, new[] { 1.5f, 0.55f, 0.34f, 0.55f, 1.5f }, 8);
                }
                Mesh[] made = Cast("Cords", true, s);
                for (int i = 0; i < 3; i++) Bear(Set("Cords", made, new[] { pale }, (i * 3 + v + 0.4f) * Span / 9f, 0f, i % 2 == 1), 20f, 3f);
            }
            Pod();
            await Slices.Breath;
            for (int i = 0; i < 12; i++) { float a = i * 2.399f; Card(true, i, Around(a, 20f, (i + 0.5f) * Span / 12f), Vector3.zero, new Vector2(20f, 20f), 0.12f, t => t.Accent, 0.35f); }
            await Slices.Breath;
            for (int i = 0; i < 12; i++) Card(false, i, new Vector3((i % 2 * 2f - 1f) * (3f + 10f * Hash(i, 808)), -17f, (i + 0.5f) * Span / 12f), Vector3.zero, new Vector2(15f, 4f), 0.3f, t => Color.Lerp(t.Fog, t.Rock, 0.3f), 0.4f);
            Flecks(Shine(t => t.Accent * 0.5f), 10, 18, 0.05f, 14.5f, 20f, 3f);
        }

        /// <summary>The one he launched to mark the way: a Relay escape pod, sunk to its waist in the wall, hatch shut, beacon on.</summary>
        void Pod()
        {
            Material shell = Solid(t => new Color(0.36f, 0.38f, 0.38f), 0.08f, Surface.Plate, 2.4f), dark = Solid(t => new Color(0.05f, 0.055f, 0.06f), 0.03f), mark = Solid(t => new Color(0.46f, 0.24f, 0.08f), 0.08f), grown = Flesh(0.5f, 5f);
            Transform t = Node("Escape Pod", Vector3.zero), j = Joint(t, new Vector3(17.6f, -4f, 0f));
            j.localRotation = Quaternion.Euler(-14f, -24f, 38f);
            Put(j, "Shell", shell, s => s.Lathe(new[] { new Vector2(0f, 3.4f), new Vector2(0.7f, 3.2f), new Vector2(1.7f, 2f), new Vector2(2.1f, 0.4f), new Vector2(2.1f, -1.6f), new Vector2(1.7f, -2.6f), new Vector2(1.9f, -3.2f), new Vector2(0f, -3.2f) }, 20, Vector3.zero, Quaternion.identity));
            Put(j, "Fittings", dark, s =>
            {
                s.Lathe(new[] { new Vector2(0.8f, 0.1f), new Vector2(0.8f, 0.26f), new Vector2(0f, 0.26f) }, 16, new Vector3(-1.25f, 1.6f, -1.05f), Quaternion.FromToRotation(Vector3.up, new Vector3(-0.7f, 0.4f, -0.6f)));
                for (int k = 0; k < 6; k++) { float a = k * Tunnel.TwoPi / 6f; s.Beam(new Vector3(Mathf.Cos(a) * 2.14f, -1.6f, Mathf.Sin(a) * 2.14f), new Vector3(Mathf.Cos(a) * 2.14f, 0.5f, Mathf.Sin(a) * 2.14f), 0.16f); }
                s.Tube(new[] { new Vector3(0f, 3.2f, 0f), new Vector3(0f, 4.6f, 0f) }, new[] { 0.09f, 0.05f }, 6);
            });
            Put(j, "Band", mark, s => s.Lathe(new[] { new Vector2(2.13f, -0.9f), new Vector2(2.16f, -0.8f), new Vector2(2.16f, -0.3f), new Vector2(2.13f, -0.2f) }, 20, Vector3.zero, Quaternion.identity));
            // The wall has closed round it.
            Transform g = Put(t, "Wall", grown, s => { for (int k = 0; k < 9; k++) { float a = k * Tunnel.TwoPi / 9f; s.Lump(new Vector3(20.6f + 0.5f * Hash(k, 812), -5.4f + Mathf.Sin(a) * 3f, Mathf.Cos(a) * 3.2f), new Vector3(2.4f, 1.8f, 1.9f), Quaternion.Euler(0f, 0f, 50f * Hash(k, 813)), 0.12f, 12, 8); } });
            Smooth(0.2f, g.GetComponent<MeshFilter>().sharedMesh);
            Light(j, new Vector3(0f, 4.7f, 0f), 0.42f, new Color(0.35f, 0.95f, 1f), 0.2f, 0.7f);
            Bear(Stand(t, 0f, 0f, Back + 96f), 20f, 3f);
        }

        // ---------------------------------------------------------------- the valve, open

        Material dusk, duskier, sinew, lamp;

        async void OpenValve()
        {
            Transform g = Hole("Open Valve", new[] { duskier, dusk }, (a, u) => 14.8f + 6f * (2f * u - 1f) * (2f * u - 1f) + 1.8f * Mathf.Abs(Mathf.Sin(a * 1.5f)), a => 74f, -11f, 11f, 1.6f, (a, r, face) => face == 0 ? 1 : 0);
            Sculpt[] s = Sculpts(2);
            await Slices.Breath;
            for (int e = -1; e <= 1; e += 2)
                for (int l = 0; l < 3; l++)
                {
                    // Its leaves laid back against the wall, and the cords that hold them.
                    float mid = Mathf.PI * 0.5f + l * Tunnel.TwoPi / 3f;
                    for (int k = -5; k <= 5; k++)
                    {
                        float a = mid + k * 0.17f, deep = Mathf.Cos(k * 0.28f);
                        s[0].Tube(new[] { Around(a, 17.6f, e * 10f), Around(a, 21f, e * (12f + 3f * deep)), Around(a, 28f, e * (13f + 4f * deep)), Around(a, 36f, e * 12f) }, new[] { 1.7f, 2f, 2.3f, 2.6f }, 9);
                        if (k % 2 == 0) s[1].Tube(new[] { Around(a, 20f, e * (13f + 3f * deep)), Around(mid + k * 0.09f, 27f, e * 21f), Around(mid + k * 0.05f, 38f, e * 25f) }, new[] { 0.28f, 0.34f, 1f }, 7);
                    }
                }
            On(g, dusk, s[0], true);
            On(g, sinew, s[1], true);
            await Slices.Breath;
            Portal(g);
        }

        // ---------------------------------------------------------------- the Breathing Halls

        async void Halls()
        {
            dusk = Flesh(0.4f, 8f); duskier = Flesh(0.24f, 12f);
            sinew = Solid(t => Color.Lerp(t.Rock, new Color(0.72f, 0.58f, 0.6f), 0.55f) * 0.46f, 0.09f, Surface.Hide, 5f);
            lamp = Shine(t => t.Accent * 0.95f);
            Material bead = Solid(t => Color.Lerp(t.Rock, t.Accent, 0.3f) * 0.42f, 0.34f), sail = Solid(t => Color.Lerp(t.Rock, new Color(0.45f, 0.2f, 0.36f), 0.6f) * 0.38f, 0.16f, Surface.Hide, 12f), water = Solid(t => Color.Lerp(t.Background, t.Rock, 0.1f), 0.2f);
            water.SetFloat("_Smoothness", 0.92f);
            Wall("Hall", 20, 32, (a, z) => { float w = Round(z); return 45f + 6f * Mathf.Sin(a * 3f + w) + 3f * Mathf.Sin(a * 7f - w * 2f) + 2f * Mathf.Sin(w * 4f + a * 2f); }, new[] { duskier }, (r, e) => 0, 5f);
            Sweep("Still Pool", Half, 6, z => new[] { new Vector2(-46f, -25f), new Vector2(0f, -25.1f), new Vector2(46f, -25f) }, new[] { water }, (r, e) => 0, 1f);
            // Pillars: drawn out thin in the middle and spreading into roots at both ends.
            var pillars = new Mesh[3][];
            for (int v = 0; v < 3; v++)
            {
                await Slices.Breath;
                Sculpt[] s = Sculpts(3);
                float x = 23f + 5f * v, thin = 1.5f + 0.4f * v, lean = 3f * (Hash(v, 830) - 0.5f);
                s[0].Tube(new[] { new Vector3(x + 2f, -30f, 0f), new Vector3(x + 1f, -18f, 0f), new Vector3(x + lean, -4f, 1f), new Vector3(x + lean, 9f, 0f), new Vector3(x - 0.5f, 22f, 0f), new Vector3(x - 1f, 40f, 0f) }, new[] { thin * 3f, thin * 1.7f, thin, thin * 1.05f, thin * 1.8f, thin * 3.2f }, 14);
                for (int k = 0; k < 9; k++)
                {
                    float a = k * Tunnel.TwoPi / 9f + v, far = 7f + 5f * Hash(k, v + 832);
                    int up = k % 2 == 0 ? 1 : -1;
                    float y0 = up > 0 ? 12f : -9f, y1 = up > 0 ? 34f : -29f;
                    var foot = new Vector3(x + Mathf.Cos(a) * far, y1, Mathf.Sin(a) * far);
                    var from = new Vector3(x + lean, y0, 0f);
                    s[k % 3 == 0 ? 1 : 0].Tube(new[] { from, Vector3.Lerp(from, foot, 0.35f) + Vector3.up * up * 2.5f, Vector3.Lerp(from, foot, 0.7f) + Vector3.up * up * 2f, foot }, new[] { thin * 0.6f, thin * 0.42f, thin * 0.5f, thin * 0.9f }, 8);
                }
                // Lights that grow in clusters up it.
                for (int k = 0; k < 14; k++) { float a = k * 2.399f, y = -14f + 2f * k + Hash(k, v + 835); s[2].Lump(new Vector3(x + lean + Mathf.Cos(a) * thin * 1.15f, y, Mathf.Sin(a) * thin * 1.15f), Vector3.one * (0.16f + 0.2f * Hash(k, v + 836)), Quaternion.identity, 0f, 8, 5); }
                pillars[v] = Cast("Sinew Pillar", true, s);
            }
            await Slices.Breath;
            for (int i = 0; i < 12; i++) Set("Sinew Pillar", pillars[(i / 2 + i) % 3], new[] { dusk, sinew, lamp }, (i + 0.5f) * Span / 12f, 0f, i % 2 == 1);
            // Sails of thin tissue between them, their vessels showing, moving as the hall breathes.
            for (int v = 0; v < 2; v++)
            {
                await Slices.Breath;
                int seed = v;
                Vector3 P(float u, float w) => new Vector3(Mathf.Lerp(0f, 17f, u) + 2.6f * Mathf.Sin(w * 2.6f + seed), Mathf.Lerp(9f, -19f, w) + 5f * u * (1f - w) + 3f * Mathf.Sin(u * 3f) * w, 2.6f * Mathf.Sin(u * 4f + w * 3f + seed));
                Mesh skin = Modelling.Sheet("sail", 14, 16, (i, j) => P(i / 14f, j / 16f), Vector3.back);
                var net = new Sculpt();
                for (int n = 0; n < 5; n++)
                {
                    float u = 0.1f + 0.2f * n;
                    var line = new Vector3[8];
                    var fat = new float[8];
                    for (int k = 0; k < 8; k++) { float w = k / 7f; line[k] = P(Mathf.Clamp01(u + 0.06f * Mathf.Sin(w * 6f + n)), w) + Vector3.back * 0.12f; fat[k] = 0.3f * (1f - 0.8f * w); }
                    net.Tube(line, fat, 6);
                    for (int k = 1; k < 6; k += 2) net.Tube(new[] { line[k], P(Mathf.Clamp01(u + 0.1f), (k + 0.9f) / 7f) + Vector3.back * 0.12f, P(Mathf.Clamp01(u + 0.16f), (k + 1.6f) / 7f) + Vector3.back * 0.1f }, new[] { 0.16f, 0.1f, 0f }, 5);
                }
                Mesh veins = net.Done("sail vessels");
                for (int i = 0; i < 4; i++)
                {
                    float side = (i + v) % 2 * 2f - 1f;
                    Transform t = Node("Sail", Vector3.zero), j = Joint(t, new Vector3(side * 21f, 8f, 0f));
                    j.localRotation = Quaternion.Euler(0f, side * 14f, 0f);
                    j.localScale = new Vector3(side, 1f, 1f);
                    Part(j, "Skin", skin, sail, Vector3.zero, Vector3.zero, Vector3.one);
                    Part(j, "Vessels", veins, bead, Vector3.zero, Vector3.zero, Vector3.one);
                    swaying.Add((j, j.localRotation, i * 1.7f + v));
                    Stand(t, 0f, 0f, Back + (i * 2 + v + 0.1f) * Span / 8f);
                }
            }
            // Beds of round chambers along the wall, each lit a little from inside.
            Sculpt[] bed = Sculpts(1);
            await Slices.Breath;
            for (int k = 0; k < 22; k++) { float a = k * 2.399f, r = 1.9f * Mathf.Sqrt(k), big = 1.3f + 1.7f * Hash(k, 840); bed[0].Lump(new Vector3(39f - 0.05f * r * r * 0.6f, -7f + Mathf.Sin(a) * r * 1.3f, Mathf.Cos(a) * r * 1.2f), Vector3.one * big, Quaternion.identity, 0f, 14, 9); }
            Mesh[] beds = Cast("Chambers", true, bed);
            await Slices.Breath;
            for (int i = 0; i < 8; i++) Bear(Set("Chambers", beds, new[] { bead }, (i + 0.25f) * Span / 8f, i % 3 * 24f - 14f, i % 2 == 0), 40f, 4f);
            await Slices.Breath;
            for (int i = 0; i < 12; i++) Card(true, i, new Vector3((i % 2 * 2f - 1f) * (24f + 12f * Hash(i, 842)), -4f, (i + 0.5f) * Span / 12f), Vector3.zero, new Vector2(22f, 34f), 0.12f, t => t.Accent, 0.3f);
            await Slices.Breath;
            for (int i = 0; i < 14; i++) Card(false, i, new Vector3((i % 2 * 2f - 1f) * (4f + 26f * Hash(i, 844)), -23f, (i + 0.5f) * Span / 14f), Vector3.zero, new Vector2(20f, 4f), 0.34f, t => Color.Lerp(t.Fog, t.Rock, 0.3f), 0.4f);
            Flecks(Shine(t => t.Accent * 0.8f), 11, 14, 0.07f, 15f, 32f, 3f);
            Trees();
        }

        void Branch(Sculpt s, Sculpt tips, Vector3 from, Vector3 way, float len, float fat, int left, int seed)
        {
            Vector3 side = Vector3.Cross(way, Vector3.back).normalized, end = from + way * len + side * (len * 0.3f * (Hash(seed, 850) - 0.5f));
            s.Tube(new[] { from, Vector3.Lerp(from, end, 0.5f) + side * (len * 0.12f * (Hash(seed, 851) - 0.5f)), end }, new[] { fat, fat * 0.8f, fat * 0.64f }, left > 2 ? 10 : 6);
            if (left == 0) { tips.Lump(end, Vector3.one * (0.35f + 0.35f * Hash(seed, 852)), Quaternion.identity, 0f, 6, 4); return; }
            int many = left > 3 ? 3 : 2;
            for (int k = 0; k < many; k++)
            {
                float turn = (many == 3 ? (k - 1) * 44f : (k * 2 - 1) * 27f) + 16f * (Hash(seed * 3 + k, 853) - 0.5f);
                Vector3 next = Quaternion.AngleAxis(turn, Vector3.forward) * way;
                next.z += 0.5f * (Hash(seed * 3 + k, 854) - 0.6f);
                Branch(s, tips, end, next.normalized, len * (0.7f + 0.12f * Hash(seed + k, 855)), fat * 0.62f, left - 1, seed * 3 + k + 1);
            }
        }

        /// <summary>What everything here is fed by: vessels standing up out of the pool to either side, dividing till they are too fine to see, a light at every tip.</summary>
        void Trees()
        {
            Material bark = Solid(t => Color.Lerp(t.Rock, new Color(0.56f, 0.38f, 0.6f), 0.7f) * 0.6f, 0.2f), tip = Shine(t => t.Accent * 0.95f);
            const float small = 0.56f;
            var made = new Mesh[2][];
            for (int v = 0; v < 2; v++)
            {
                Sculpt[] s = Sculpts(2);
                Vector3 foot = new Vector3(35f, -26f, 0f);
                Branch(s[0], s[1], foot, Vector3.up, 17f * small, 3.6f * small, 6, 1 + v * 40);
                for (int k = 0; k < 9; k++) { float a = k * Tunnel.TwoPi / 9f; var way = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)); s[0].Tube(new[] { foot + Vector3.up * 5f, foot + way * 3.4f + Vector3.up * 1.6f, foot + way * 8f + Vector3.down }, new[] { 1.2f, 0.9f, 0.3f }, 8); }
                made[v] = Cast("Vessel Tree", false, s);
                Smooth(0.3f, made[v][0]);
            }
            // Between one pillar and the next, so that each stands clear.
            for (int i = 0; i < 4; i++)
            {
                Set("Vessel Tree", made[i / 2], new[] { bark, tip }, i * Span / 4f, 0f, i % 2 == 0);
                Card(true, i, new Vector3((i % 2 * 2f - 1f) * 35f, 2f, i * Span / 4f), Vector3.zero, new Vector2(34f, 30f), 0.1f, t => t.Accent, 0.25f);
            }
        }

        // ---------------------------------------------------------------- a throat of gristle

        Material bone, bonier, veil;

        async void Gristle()
        {
            Transform g = Hole("Gristle", new[] { veil, veil }, (a, u) => 16.8f + 0.8f * Mathf.Sin(a * 3f), a => 72f, -14f, 14f, 1.2f, (a, r, face) => face);
            Sculpt[] s = Sculpts(2);
            for (int k = 0; k < 7; k++)
            {
                await Slices.Breath;
                // Hoops that do not quite close, as a windpipe's do not.
                float z = -14.5f + 4.9f * k, gap = 1.5f * Mathf.PI + 0.3f * (Hash(k, 860) - 0.5f);
                var line = new Vector3[37];
                var fat = new float[37];
                for (int i = 0; i < 37; i++) { float a = gap + 0.28f + (Tunnel.TwoPi - 0.56f) * i / 36f; line[i] = Around(a, 16.4f + 0.7f * Mathf.Sin(a * 2f + k), z + 0.5f * Mathf.Sin(a * 3f + k)); fat[i] = 1.25f * Mathf.Pow(Mathf.Sin(Mathf.PI * (0.05f + 0.9f * i / 36f)), 0.3f); }
                s[k % 2].Tube(line, fat, 9);
            }
            await Slices.Breath;
            for (int e = -1; e <= 1; e += 2) for (int i = 0; i < 20; i++) { float a = i * Tunnel.TwoPi / 20f; s[i % 2].Tube(new[] { Around(a, 18f, e * 15f), Around(a + 0.05f, 30f, e * 17f), Around(a + 0.02f, 50f, e * 15f) }, new[] { 0.9f, 1.7f, 2.4f }, 8); }
            On(g, bone, s[0], true);
            On(g, bonier, s[1], true);
            await Slices.Breath;
            Portal(g);
            Heart();
        }

        // ---------------------------------------------------------------- the Ribs

        async void Ribs()
        {
            bone = Solid(t => Color.Lerp(t.Rock, new Color(0.72f, 0.66f, 0.56f), 0.7f) * 0.52f, 0.09f, Surface.Hide, 16f);
            bonier = Solid(t => Color.Lerp(t.Rock, new Color(0.78f, 0.72f, 0.62f), 0.75f) * 0.66f, 0.1f, Surface.Hide, 16f);
            veil = Solid(t => Color.Lerp(t.Rock, new Color(0.38f, 0.22f, 0.28f), 0.6f) * 0.42f, 0.09f, Surface.Hide, 15f);
            Material web = Solid(t => Color.Lerp(t.Rock, new Color(0.42f, 0.26f, 0.32f), 0.6f) * 0.55f, 0.1f, Surface.Hide, 9f);
            // The hide between the ribs hangs in, and gives as it breathes.
            Wall("Hide", 40, 30, (a, z) => 37f + 3f * Mathf.Cos(z / 22f * Tunnel.TwoPi) + 6f * Mathf.Max(0f, -Mathf.Sin(a)) + 1.5f * Mathf.Sin(a * 5f + Round(z)), new[] { veil }, (r, e) => 0, 4f);
            Sculpt[] s = Sculpts(3);
            for (int e = -1; e <= 1; e += 2)
            {
                await Slices.Breath;
                // From the spine out, round and under, thinning to a point short of the middle.
                var line = new Vector3[19];
                var fat = new float[19];
                for (int k = 0; k < 19; k++) { float u = k / 18f, a = Mathf.PI * (0.5f - 0.86f * u); line[k] = new Vector3(e * Mathf.Cos(a) * (31f + 2.4f * Mathf.Sin(u * 3f)), Mathf.Sin(a) * 27f + 1f, -9f * Mathf.Sin(u * 1.8f) + 4f); fat[k] = Mathf.Lerp(2.1f, 0.5f, u * u) * (1f + 0.18f * Mathf.Sin(u * 9f)); }
                s[0].Tube(line, fat, 12, 0.72f);
                s[1].Lump(line[0] + new Vector3(e * 2.4f, -0.4f, 0f), new Vector3(2.7f, 2.1f, 2.4f), Quaternion.identity, 0.08f, 12, 8);
                for (int k = 3; k < 15; k += 3) s[2].Tube(new[] { line[k], line[k] + new Vector3(e * 1.6f, 0f, 7f), line[k + 1] + new Vector3(e * 2f, 0f, 14f) }, new[] { 0.8f, 0.34f, 0.7f }, 7);
            }
            // One bone of the spine, its wings and its keel.
            s[1].Lathe(new[] { new Vector2(0f, -4.6f), new Vector2(3.6f, -4.4f), new Vector2(3.1f, -2.4f), new Vector2(2.7f, 0f), new Vector2(3.1f, 2.4f), new Vector2(3.6f, 4.4f), new Vector2(0f, 4.6f) }, 18, new Vector3(0f, 29f, 0f), Quaternion.Euler(90f, 0f, 0f));
            s[0].Tube(new[] { new Vector3(0f, 26.6f, 1f), new Vector3(0f, 23.4f, -1f), new Vector3(0f, 21f, -4.4f) }, new[] { 1.6f, 1f, 0.3f }, 9);
            await Slices.Breath;
            for (int e = -1; e <= 1; e += 2) s[0].Tube(new[] { new Vector3(e * 2f, 29f, 0f), new Vector3(e * 6f, 31f, -1f), new Vector3(e * 10f, 30f, -4f) }, new[] { 1.5f, 1f, 0.4f }, 9);
            Mesh[] rib = Cast("Ribs", true, s);
            await Slices.Breath;
            for (int i = 0; i < 10; i++) Set("Ribs", rib, new[] { bone, bonier, web }, i * 22f);
            Mesh[] nub = { null, null };
            { Sculpt[] n = Sculpts(1); n[0].Lathe(new[] { new Vector2(0f, -4.2f), new Vector2(3.4f, -4f), new Vector2(2.5f, 0f), new Vector2(3.4f, 4f), new Vector2(0f, 4.2f) }, 18, new Vector3(0f, 29f, 0f), Quaternion.Euler(90f, 0f, 0f)).Tube(new[] { new Vector3(0f, 26.8f, 1f), new Vector3(0f, 23.6f, -2.4f) }, new[] { 1.3f, 0.3f }, 8); nub = Cast("Spine", true, n); }
            await Slices.Breath;
            for (int i = 0; i < 10; i++) Set("Spine", nub, new[] { bonier }, i * 22f + 11f);
            await Slices.Breath;
            for (int i = 0; i < 18; i++) Card(false, i, new Vector3((i % 2 * 2f - 1f) * (4f + 24f * Hash(i, 870)), -24f + 3f * Hash(i, 871), (i + 0.5f) * Span / 18f), Vector3.zero, new Vector2(22f, 6f), 0.42f, t => Color.Lerp(t.Fog, t.Rock, 0.35f), 0.4f);
            await Slices.Breath;
            for (int i = 0; i < 10; i++) Card(true, i, new Vector3((i % 2 * 2f - 1f) * 27f, 6f, (i + 0.5f) * Span / 10f), new Vector3(0f, 0f, (i % 2 * 2f - 1f) * -16f), new Vector2(12f, 46f), 0.09f, t => Color.Lerp(t.Rock, Color.white, 0.4f), 0.3f);
        }

        /// <summary>The heart, hung among its vessels inside the ribs, close by the lane: it comes with the gate, and is passed once.</summary>
        void Heart()
        {
            Transform on = hanging = Node("The Heart", Vector3.zero), hung = Joint(on, new Vector3(-26f, 1f, 0f));
            hung.localScale = Vector3.one * 0.44f;
            ribs = Making;
            Material muscle = Solid(t => Color.Lerp(t.Rock, new Color(0.6f, 0.3f, 0.36f), 0.7f) * 0.62f, 0.12f, Surface.Hide, 9f), cord = Solid(t => Color.Lerp(t.Rock, new Color(0.62f, 0.48f, 0.56f), 0.6f) * 0.6f, 0.12f, Surface.Hide, 7f);
            muscle.SetFloat("_Smoothness", 0.5f);
            heart = Joint(hung, Vector3.zero);
            // Broad at the head and drawn to a blunt point below and to one side, in bands of muscle that wind down it.
            var s = new Sculpt();
            Hull(s, 34, 40, (l, k) =>
            {
                float u = l / 33f, a = k * Tunnel.TwoPi / 40f, wide = 21f * Mathf.Pow(Mathf.Sin(Mathf.PI * Mathf.Pow(Mathf.Clamp(u, 0.012f, 0.988f), 0.72f)), 0.62f);
                float band = 0.035f * Mathf.Sin(a * 5f + u * 9f) + 0.02f * Mathf.Sin(a * 11f + u * 16f), cleft = -0.13f * Mathf.Exp(-Mathf.Pow(Mathf.DeltaAngle(a * Mathf.Rad2Deg, 255f + 50f * u) / 13f, 2f));
                float r = wide * (1f + band + cleft + 0.06f * Modelling.Noise(new Vector3(Mathf.Cos(a), u * 4f, Mathf.Sin(a)), 33f));
                return new Vector3(6f * u * u - 2f + Mathf.Cos(a) * r, 17f - 38f * u, Mathf.Sin(a) * r * 0.75f);
            });
            Mesh body = s.Done("heart");
            Smooth(0f, body);
            MeshKit.Child(heart, "Heart", body, muscle, Vector3.zero, Vector3.zero);
            var pipes = new Sculpt();
            pipes.Tube(new[] { new Vector3(-3f, 11f, -2f), new Vector3(-4f, 21f, -3f), new Vector3(2f, 28f, -3f), new Vector3(12f, 27f, -1f), new Vector3(17f, 18f, 4f), new Vector3(18f, -10f, 12f) }, new[] { 6f, 5.4f, 5.2f, 5f, 4.6f, 4.2f }, 18);
            pipes.Tube(new[] { new Vector3(6f, 11f, -6f), new Vector3(3f, 18f, -8f), new Vector3(-8f, 22f, -5f), new Vector3(-26f, 23f, 2f) }, new[] { 4.6f, 4f, 3.6f, 3f }, 16);
            pipes.Tube(new[] { new Vector3(-12f, 8f, 0f), new Vector3(-15f, 20f, 1f), new Vector3(-15f, 48f, 3f) }, new[] { 4.4f, 3.8f, 3.6f }, 16);
            for (int k = 0; k < 3; k++) pipes.Tube(new[] { new Vector3(1f + 5f * k, 30f, -3f), new Vector3(0f + 6f * k, 38f, -3f), new Vector3(-2f + 9f * k, 52f, 0f) }, new[] { 2.2f, 1.8f, 1.6f }, 12);
            // Small vessels lying over it.
            for (int k = 0; k < 7; k++) { float a = Mathf.PI * (1.08f + 0.13f * k); var line = new Vector3[7]; for (int i = 0; i < 7; i++) { float u = 0.16f + 0.1f * i, w = 21.6f * Mathf.Pow(Mathf.Sin(Mathf.PI * Mathf.Pow(u, 0.72f)), 0.62f), b = a + 0.1f * Mathf.Sin(i * 1.3f + k); line[i] = new Vector3(6f * u * u - 2f + Mathf.Cos(b) * w, 17f - 38f * u, Mathf.Sin(b) * w * 0.75f); } pipes.Tube(line, new[] { 1f, 0.9f, 0.75f, 0.6f, 0.45f, 0.3f, 0.1f }, 7); }
            Mesh vessels = pipes.Done("great vessels");
            Smooth(0.2f, vessels);
            MeshKit.Child(heart, "Great Vessels", vessels, cord, Vector3.zero, Vector3.zero);
            Material soft = Look.Halo(Color.white, 1f);
            kindling = MeshKit.Child(hung, "Kindling", Look.HaloCard, soft, new Vector3(1f, -2f, -16f), Vector3.zero).GetComponent<MeshRenderer>();
            kindling.transform.localScale = new Vector3(52f, 52f, 1f);
            Portal(on, 42f);
        }
    }
}
