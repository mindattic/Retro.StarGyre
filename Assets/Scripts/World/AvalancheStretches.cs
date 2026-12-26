using System;
using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Stage 43, Avalanche: one long slope, down off the shoulder of the ice world. The Shoulder, high open snow with the wind smoking off
    /// it, falling away on one hand into cloud. Through a snow shed, half buried, to the Icefall, where the slope breaks up into
    /// leaning towers of blue ice and the crawlers' road goes down between its markers and under the
    /// old cableway. And under a snow bridge to the Run-out,
    /// evening, roofs up to their eaves, and Dray's freighter down on the snow by the way, her ramp out and its lamps lit; ember and dusk, for Whiteout is the colour of the ice.
    /// </summary>
    public sealed class AvalancheStretches : LandPlace
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() => Biomes.Own<AvalancheStretches>(43);

        static readonly Color Ember = new Color(1f, 0.55f, 0.32f), LampLight = new Color(1f, 0.74f, 0.4f);

        protected override District[] Stretch() => new[]
        {
            new District
            {
                Name = "The Shoulder", Build = Shoulder, Up = 4f,
                Look = t =>
                {
                    t.Rock = new Color(0.62f, 0.7f, 0.8f); t.Accent = new Color(1f, 0.8f, 0.62f);
                    t.Fog = new Color(0.36f, 0.45f, 0.58f); t.Background = new Color(0.17f, 0.25f, 0.4f);
                    t.FogStart = 44f; t.FogEnd = 196f;
                },
                Air = new Surrounds.Place { Banks = 30, Thick = 0.28f, Size = 38f, Pale = 0.4f, From = 190f, To = 350f }
            },
            new District
            {
                Name = "The Icefall", From = 0.3f, Gate = SnowShed, Build = Icefall, Up = 0f,
                Look = t =>
                {
                    t.Rock = new Color(0.46f, 0.6f, 0.72f); t.Accent = new Color(0.72f, 0.92f, 1f);
                    t.Fog = new Color(0.215f, 0.315f, 0.42f); t.Background = new Color(0.085f, 0.14f, 0.225f);
                    t.FogStart = 32f; t.FogEnd = 166f;
                },
                Air = new Surrounds.Place { Banks = 30, Thick = 0.3f, Size = 32f, Pale = 0.3f, From = 190f, To = 345f }
            },
            new District
            {
                Name = "The Run-out", From = 0.62f, Gate = SnowBridge, Build = Runout, Up = 0f,
                Look = t =>
                {
                    t.Rock = new Color(0.45f, 0.42f, 0.5f); t.Accent = Ember;
                    t.Fog = new Color(0.25f, 0.165f, 0.18f); t.Background = new Color(0.115f, 0.085f, 0.135f);
                    t.FogStart = 38f; t.FogEnd = 178f;
                },
                Air = new Surrounds.Place { Banks = 30, Thick = 0.3f, Size = 36f, Tint = 0.12f, From = 190f, To = 350f }
            }
        };

        // ---------------------------------------------------------------- the slope

        /// <summary>The slope's lie across the way. What bounds and drives down it (Act05A's SlideFront) goes by the same.</summary>
        static float Lie(float x) => -20.5f + (x < 0f ? 0.0075f * x * x / (1f - 0.006f * x) : -0.004f * x * x);

        /// <summary>The snow, true to its lie where the crawlers go and broken up as rough away from them says.</summary>
        void Field(Material[] of, Func<int, int, int> tone, Func<float, float, float> rough, int rows = 40)
        {
            const int across = 40;
            Sweep("Snowfield", Half, rows, z =>
            {
                float w = Round(z);
                var p = new Vector2[across + 1];
                for (int i = 0; i <= across; i++)
                {
                    float k = i / (across * 0.5f) - 1f, x = 122f * Mathf.Pow(Mathf.Abs(k), 1.45f) * Mathf.Sign(k), off = Ease(17f, 30f, Mathf.Abs(x));
                    p[i] = new Vector2(x, Lie(x) + 0.3f * Mathf.Pow(1f - Mathf.Abs(Mathf.Sin(w * 7f + x * 0.33f + 1.4f * Mathf.Sin(w * 2f + x * 0.08f))), 2f) + off * rough(x, w));
                }
                return p;
            }, of, tone, 1f);
        }

        readonly List<(Item It, float High, float Rate, float Late)> falling = new List<(Item, float, float, float)>();
        readonly List<(Transform T, float Late)> cars = new List<(Transform, float)>();
        MeshRenderer[] lamps;
        Transform freighter;

        protected override void Stir(float dt)
        {
            foreach (var f in falling) if (f.It.T.gameObject.activeSelf) f.It.T.localPosition += new Vector3(1.5f * Mathf.Sin(Clock * 0.6f + f.Late * 9f), f.High * (0.5f - Mathf.Repeat(Clock * f.Rate + f.Late, 1f)), 0f);
            foreach (var c in cars) c.T.localRotation = Quaternion.Euler(0f, 0f, 5f * Mathf.Sin(Clock * 0.9f + c.Late));
            if (lamps == null) return;
            float up = Ease(130f, 70f, freighter.localPosition.z) * Ease(-16f, 6f, freighter.localPosition.z);
            // The ramp's lamps run up it, one row after another: this way, this way.
            for (int i = 0; i < lamps.Length; i++) { float lit = Mathf.Repeat(Clock * 0.7f - i / (float)lamps.Length, 1f); Look.Fade(lamps[i], LampLight * ((0.35f + 0.9f * Mathf.Pow(1f - lit, 3f)) * up), Color.black, 0.999f); }
        }

        Material Snow(float how) { Material m = Solid(t => Color.Lerp(t.Rock, Color.white, 0.12f) * how, 0.1f); m.SetFloat("_Smoothness", 0.15f); return m; }
        Material Ice(float how, float deep, float tile = 12f) => Solid(t => Color.Lerp(t.Rock, new Color(0.07f, 0.2f, 0.34f), deep) * how, 0.12f, Surface.Ice, tile);

        /// <summary>Snow blowing along low over the slope, and flakes in the air well out from the lane.</summary>
        void Spindrift(int many, float strength, Func<Theme, Color> mix)
        {
            for (int i = 0; i < many; i++) { float x = (i % 2 * 2f - 1f) * (6f + 40f * Hash(i, 1300)); Card(false, i, new Vector3(x, Lie(x) + 1.8f + 2f * Hash(i, 1301), (i + 0.5f) * Span / many), new Vector3(0f, 0f, x < 0f ? -10f : -7f), new Vector2(26f, 3.6f), strength, mix, 0.7f); }
            Flecks(Shine(t => Color.Lerp(t.Rock, Color.white, 0.35f) * 0.75f), 12, 30, 0.07f, 14.5f, 38f, 8f, 5f);
        }

        // ---------------------------------------------------------------- the Shoulder

        async void Shoulder()
        {
            Material sun = Snow(0.66f), lee = Snow(0.44f), blue = Ice(0.5f, 0.5f), rock = Solid(t => Color.Lerp(t.Rock, new Color(0.17f, 0.17f, 0.21f), 0.8f) * 0.6f, 0.05f, Surface.Rock, 9f);
            // Great whalebacks above, and on the other hand the snow rolling over into nothing.
            Field(new[] { lee, sun }, (r, e) => e < 13 ? 0 : 1, (x, w) => x < 0f ? 3.2f * Mathf.Sin(w * 2f + x * 0.07f) + 1.6f * Mathf.Sin(w * 5f - x * 0.12f) + 5f * Ease(-60f, -110f, x) : 1.2f * Mathf.Sin(w * 3f + x * 0.1f) - 26f * Ease(50f, 100f, x));
            var ribs = new Mesh[3][];
            for (int v = 0; v < 3; v++)
            {
                await Slices.Breath;
                // Rock coming through the snow in blades, drifts banked in their lee, and a lip of snow curling off the top.
                Sculpt[] s = Sculpts(3);
                float x0 = -27f - 7f * v;
                Fin(s, u => new Vector3(x0 - 16f * u, Lie(x0 - 16f * u) - 3f, 10f * u - 5f), u => Lie(x0 - 16f * u) + 6f + 13f * Mathf.Sin(u * 2.7f + 0.2f) + 2f * v, u => 2.6f, 12, 8, v + 1310, 0.8f);
                for (int k = 0; k < 9; k++) { float u = k / 8f, x = x0 - 16f * u, top = Lie(x) + 5.6f + 13f * Mathf.Sin(u * 2.7f + 0.2f) + 2f * v; s[2].Lump(new Vector3(x + 0.4f, top, 10f * u - 6f), new Vector3(2f, 0.9f, 2.3f), Quaternion.Euler(16f, 0f, 0f), 0.14f, 10, 5).Lump(new Vector3(x, Lie(x) + 0.8f, 10f * u - 1f), new Vector3(3f, 3.4f, 6f), Quaternion.identity, 0.12f, 12, 6); }
                ribs[v] = Cast("Rock Blade", true, s);
            }
            await Slices.Breath;
            for (int i = 0; i < 9; i++) Set("Rock Blade", ribs[(i * 2) % 3], new[] { rock, rock, sun }, (i + 0.5f) * Span / 9f);
            // Off the other side: cornices, and stacks of ice far down in the cloud.
            for (int i = 0; i < 9; i++)
            {
                await Slices.Breath;
                Transform t = Node("Cornice", Vector3.zero);
                float x = 25f + 9f * Hash(i, 1314);
                int id = i;
                Put(t, "Lip", sun, s => { for (int k = 0; k < 8; k++) s.Lump(new Vector3(x + 1.4f * Mathf.Sin(k * 0.9f + id), Lie(x) + 0.7f, -9f + 2.6f * k), new Vector3(4.2f, 1.7f, 2.5f), Quaternion.Euler(0f, 0f, -14f), 0.12f, 12, 6); });
                Put(t, "Under", blue, s => { for (int k = 0; k < 8; k++) { float z = -9f + 2.6f * k; s.Tube(new[] { new Vector3(x + 4.2f, Lie(x) - 0.6f, z), new Vector3(x + 4.4f, Lie(x) - 2f - 3.4f * Hash(k, id + 1315), z) }, new[] { 0.55f, 0f }, 6); } });
                foreach (Transform c in t) Smooth(0.2f, c.GetComponent<MeshFilter>().sharedMesh);
                Stand(t, 0f, 0f, Back + (i + 0.5f) * Span / 9f);
            }
            await Slices.Breath;
            for (int i = 0; i < 26; i++) { float x = (i % 3 == 0 ? 1f : -1f) * (15f + 30f * Hash(i, 1318)), big = 0.6f + 1.9f * Hash(i, 1319); Tumble("Snow Block", Crag(i % 4 + 3, 2), i % 4 == 0 ? blue : lee, new Vector3(x, Lie(x) + 0.3f * big, Back + (i + 0.5f) * Span / 26f), new Vector3(big, big * 0.8f, big), i, 0f); }
            Spindrift(20, 0.4f, t => Color.Lerp(t.Rock, Color.white, 0.3f));
            await Slices.Breath;
            for (int i = 0; i < 12; i++) Card(false, i, new Vector3(62f + 34f * Hash(i, 1320), -34f + 8f * Hash(i, 1321), (i + 0.5f) * Span / 12f), Vector3.zero, new Vector2(44f, 14f), 0.6f, t => Color.Lerp(t.Fog, t.Accent, 0.25f), 0.2f);
            await Slices.Breath;
            for (int i = 0; i < 7; i++) Card(true, i, new Vector3(-34f - 20f * Hash(i, 1322), 12f, (i + 0.5f) * Span / 7f), new Vector3(0f, 0f, -38f), new Vector2(14f, 90f), 0.12f, t => t.Accent, 0.2f);
        }

        // ---------------------------------------------------------------- the snow shed

        Material iceDark, iceMid, icePale, drift, concrete, steel, hazard;

        async void SnowShed()
        {
            Transform g = Hole("Snow Shed", new[] { concrete, concrete, drift }, (a, u) => 16.4f, a => Mathf.Sin(a) > 0f ? 40f + 40f * Mathf.Abs(Mathf.Cos(a)) : 78f, -12f, 12f, 0.2f, (a, r, face) => face == 0 ? 0 : r > 25f ? 2 : 1, false);
            Sculpt[] s = Sculpts(4);
            // Posts and beams down its open side, ribs overhead, the whole weight of the slope lying on its roof.
            for (int k = 0; k < 6; k++)
            {
                await Slices.Breath;
                float z = -12f + 4.8f * k;
                for (int i = 0; i < 26; i++) { float a = i * Tunnel.TwoPi / 26f; s[0].Beam(Around(a, 15.7f, z), Around(a + Tunnel.TwoPi / 26f, 15.7f, z), 1.3f); }
                for (int e = -1; e <= 1; e += 2) s[1].Box(Around(e > 0 ? 0.95f : Mathf.PI - 0.95f, 14.95f, z), new Vector3(0.7f, 0.24f, 0.5f), Quaternion.Euler(0f, 0f, e * 35f));
            }
            for (int e = -1; e <= 1; e += 2)
            {
                await Slices.Breath;
                float z = e * 12.6f;
                for (int i = 0; i < 26; i++) { float a = i * Tunnel.TwoPi / 26f; s[i % 2 == 0 ? 3 : 0].Beam(Around(a, 18f, z), Around(a + Tunnel.TwoPi / 26f, 18f, z), 1.8f); }
                for (int k = 0; k < 34; k++) { float a = Mathf.PI * (-0.1f + 1.2f * k / 33f), r = 24f + 5f * Hash(k, e + 1340); s[2].Lump(Around(a, r, z), new Vector3(5f + 3f * Hash(k, e + 1341), 3.4f, 4.6f), Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg - 90f), 0.14f, 12, 6); s[2].Lump(Around(a, r + 14f, z - e), new Vector3(9f, 7f, 5f), Quaternion.identity, 0.18f, 12, 6); }
                for (int k = 0; k < 15; k++) { float a = Mathf.PI * (0.12f + 0.05f * k); s[2].Tube(new[] { Around(a, 21.6f, z + e), Around(a, 21.6f, z + e) + Vector3.down * (1f + 2.6f * Hash(k, e + 1342)) }, new[] { 0.5f, 0f }, 6); }
            }
            On(g, concrete, s[0]);
            Material on = Shine(t => LampLight * 0.95f);
            On(g, on, s[1]);
            On(g, drift, s[2], true);
            On(g, hazard, s[3]);
            await Slices.Breath;
            Portal(g);
        }

        // ---------------------------------------------------------------- the Icefall

        /// <summary>A tower of the icefall: a leaning, squared mass split into courses, blue inside and white on top.</summary>
        static void Serac(Sculpt[] s, Vector3 foot, float wide, float tall, float lean, int seed)
        {
            int courses = 4 + (int)(3f * Hash(seed, 1350));
            float y = 0f;
            for (int k = 0; k < courses; k++)
            {
                float h = tall / courses * (0.8f + 0.4f * Hash(k, seed + 1)), w = wide * Mathf.Lerp(1f, 0.55f, k / (float)courses) * (0.88f + 0.3f * Hash(k, seed + 2));
                var c = foot + new Vector3(lean * (y + h * 0.5f), y + h * 0.5f, 0f);
                Quaternion q = Quaternion.Euler(5f * (Hash(k, seed + 3) - 0.5f), 50f * (Hash(k, seed + 4) - 0.5f), -Mathf.Atan(lean) * Mathf.Rad2Deg + 7f * (Hash(k, seed + 5) - 0.5f));
                Ashlar(s[k % 3 == 1 ? 0 : 1], c, new Vector3(w * 1.9f, h * 1.12f, w * 1.6f), q, seed + k * 3);
                if (k == courses - 1 || Hash(k, seed + 6) > 0.5f) s[2].Lump(c + q * new Vector3(0f, h * 0.55f, 0f), new Vector3(w * 0.95f, 0.8f, w * 0.8f), q, 0.12f, 12, 5);
                y += h * 0.94f;
            }
        }

        async void Icefall()
        {
            iceDark = Ice(0.42f, 0.75f); iceMid = Ice(0.56f, 0.45f); icePale = Ice(0.6f, 0.15f, 16f); drift = Snow(0.58f);
            concrete = Solid(t => Color.Lerp(t.Rock, new Color(0.36f, 0.36f, 0.36f), 0.7f) * 0.5f, 0.05f, Surface.Rock, 14f);
            steel = Solid(t => t.Rock * 0.24f, 0.05f, Surface.Plate, 5f);
            hazard = Solid(t => Color.Lerp(new Color(0.75f, 0.42f, 0.12f), t.Rock, 0.3f) * 0.5f, 0.07f, Surface.Hazard, 2.4f);
            Material lee = Snow(0.42f), light = Shine(t => LampLight * 1.05f), flag = Solid(t => new Color(0.62f, 0.2f, 0.1f), 0.12f);
            Field(new[] { lee, drift }, (r, e) => (r + e) % 9 < 3 ? 0 : 1, (x, w) => 2.4f * Mathf.Abs(Mathf.Sin(w * 4f + x * 0.13f)) + 1.8f * Mathf.Sin(w * 7f - x * 0.21f) * Ease(20f, 40f, Mathf.Abs(x)) + (x < 0f ? 9f * Ease(-46f, -100f, x) : 0f));
            var towers = new Mesh[4][];
            for (int v = 0; v < 4; v++)
            {
                await Slices.Breath;
                Sculpt[] s = Sculpts(3);
                float x = 25f + 3f * v;
                Serac(s, new Vector3(x + 3f, -24f, 0f), 5.4f + v, 24f + 7f * Hash(v, 1355), 0.07f * (v % 2 == 0 ? 1f : -0.4f), v * 9 + 1356);
                Serac(s, new Vector3(x + 13f, -26f, 7f), 7f, 33f + 6f * Hash(v, 1357), 0.12f, v * 9 + 1360);
                for (int k = 0; k < 5; k++) Ashlar(s[k % 2], new Vector3(x - 5f + 4f * Hash(k, v + 1364), -20.6f, -10f + 5f * k), Vector3.one * (1.8f + 2f * Hash(k, v + 1365)), Quaternion.Euler(40f * Hash(k, v), 90f * Hash(k, v + 1), 20f), k + v);
                towers[v] = Cast("Serac", false, s);
            }
            for (int i = 0; i < 14; i++)
            {
                await Slices.Breath;
                // They stand on the slope: up it on the one hand, down it on the other.
                float side = i % 2 * 2f - 1f, z = (i + 0.5f) * Span / 14f;
                Transform t = Node("Serac", Vector3.zero), j = Joint(t, new Vector3(side < 0f ? -4f : 0f, side < 0f ? 7f : -3f, 0f));
                j.localScale = new Vector3(side, 1f, 1f);
                for (int k = 0; k < 3; k++) Part(j, "Serac", towers[(i + i / 4) % 4][k], k == 0 ? iceDark : k == 1 ? (i % 3 == 0 ? icePale : iceMid) : drift, Vector3.zero, Vector3.zero, Vector3.one);
                Stand(t, 0f, 0f, Back + z);
            }
            // The crawlers' road: poles with lamps and flags either side of it, wind fences, the cut its tracks have left.
            for (int i = 0; i < 12; i++)
            {
                await Slices.Breath;
                float x = i % 2 == 0 ? -19f : 17f;
                Transform t = Node("Route Marker", Vector3.zero);
                float y = Lie(x);
                Put(t, "Pole", hazard, s => s.Tube(new[] { new Vector3(x, y - 1f, 0f), new Vector3(x + 0.2f, y + 5.2f, 0f) }, new[] { 0.17f, 0.13f }, 7));
                Put(t, "Flag", flag, s => s.Sheet(new Vector3(x + 0.2f, y + 5f, 0f), new Vector3(x + 2.1f, y + 4.8f, 0.4f), new Vector3(x + 2f, y + 3.9f, 0.5f), new Vector3(x + 0.2f, y + 4f, 0f)));
                Light(t, new Vector3(x + 0.2f, y + 5.6f, 0f), 0.42f, Ember, i * 0.17f, 0.55f);
                Stand(t, 0f, 0f, Back + (i + 0.5f) * Span / 12f);
            }
            for (int i = 0; i < 6; i++)
            {
                await Slices.Breath;
                Transform t = Node("Wind Fence", Vector3.zero);
                Put(t, "Slats", steel, s => { for (int k = 0; k < 7; k++) { float z = -9f + 3f * k, x = -23.6f + 0.5f * Mathf.Sin(k * 1.3f + i), y = Lie(x), lean = 0.6f * (Hash(k, i + 1370) - 0.5f); s.Beam(new Vector3(x, y - 1f, z), new Vector3(x + lean, y + 3.6f, z), 0.24f); if (k < 6 && Hash(k, i + 1371) > 0.2f) for (int b = 0; b < 4; b++) s.Beam(new Vector3(x + lean * 0.3f, y + 0.5f + 0.9f * b, z), new Vector3(x + lean * 0.3f, y + 0.5f + 0.9f * b, z + 3f), 0.16f); } });
                Put(t, "Bank", drift, s => { for (int k = 0; k < 8; k++) { float x = -25.6f; s.Lump(new Vector3(x, Lie(x) + 0.2f, -9f + 2.6f * k), new Vector3(3f, 1.7f, 2.4f), Quaternion.identity, 0.12f, 12, 6); } });
                Stand(t, 0f, 0f, Back + (i + 0.2f) * Span / 6f);
            }
            await Slices.Breath;
            for (int i = 0; i < 10; i++) Card(true, i, new Vector3((i % 2 * 2f - 1f) * 30f, -13f, (i + 0.5f) * Span / 10f), Vector3.zero, new Vector2(18f, 24f), 0.13f, t => t.Accent, 0.2f);
            Spindrift(18, 0.42f, t => Color.Lerp(t.Rock, Color.white, 0.25f));
        }

        // ---------------------------------------------------------------- the snow bridge

        Material duskSnow, duskLee, duskIce;

        async void SnowBridge()
        {
            Transform g = Hole("Snow Bridge", new[] { duskIce, duskSnow }, (a, u) => 15.2f + 2.4f * Uneven(a, u * 1.5f + 2f) + 2.5f * Mathf.Abs(2f * u - 1f), a => 76f, -11f, 11f, 2.8f, (a, r, face) => face == 0 ? 0 : 1);
            Sculpt[] s = Sculpts(2);
            for (int e = -1; e <= 1; e += 2)
            {
                await Slices.Breath;
                for (int k = 0; k < 24; k++) { float a = Mathf.PI * (-0.15f + 1.3f * k / 23f); s[0].Lump(Around(a, 24f + 6f * Hash(k, e + 1390), e * 11f), new Vector3(6f, 3.6f, 4f), Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg - 90f), 0.16f, 12, 6); }
                for (int k = 0; k < 18; k++) { float a = Mathf.PI * (0.14f + 0.042f * k); s[1].Tube(new[] { Around(a, 21f, e * 11.6f), Around(a, 20.4f, e * 12f), Around(a, 20f, e * 12f) + Vector3.down * (2f + 4f * Hash(k, e + 1391)) }, new[] { 1.2f, 0.7f, 0f }, 7); }
                for (int k = 0; k < 8; k++) Ashlar(s[1], new Vector3(-44f + 12.6f * k, -24f, e * 13f), new Vector3(8f, 7f, 6f), Quaternion.Euler(20f * Hash(k, e), 60f * Hash(k, e + 1392), 25f * (Hash(k, e + 1393) - 0.5f)), k);
            }
            On(g, duskSnow, s[0], true);
            On(g, duskIce, s[1]);
            await Slices.Breath;
            Portal(g);
            Cableway();
            Freighter();
        }

        /// <summary>The old cableway, over the way just before the bridge: a pylon either side, the cables between, and a car stopped at the near end.</summary>
        void Cableway()
        {
            Transform on = Node("The Cableway", Vector3.zero);
            Sculpt[] s = Sculpts(3);
            for (int e = -1; e <= 1; e += 2)
            {
                var foot = new Vector3(e * 38f, Lie(e * 38f) - 4f, 0f);
                var head = new Vector3(e * 34f, 38f, 0f);
                Lattice(s[0], foot, head, 4.4f, 4.4f, 0.5f, 9);
                s[1].Box(head + Vector3.up, new Vector3(3f, 1.4f, 9f));
                s[2].Lump(new Vector3(e * 38f, Lie(e * 38f) + 1f, 0f), new Vector3(6f, 3f, 6f), Quaternion.identity, 0.12f, 14, 6);
            }
            for (int e = -1; e <= 1; e += 2) Cable(s[0], new Vector3(-34f, 39.6f, e * 3.4f), new Vector3(34f, 39.6f, e * 3.4f), 6f, 0.26f, 16);
            On(on, steel, s[0]);
            On(on, hazard, s[1]);
            On(on, drift, s[2], true);
            Transform hang = Joint(on, new Vector3(-21f, 35.6f, -3.4f));
            Material pane = Shine(t => LampLight * 0.7f);
            MeshKit.Child(hang, "Car", new Sculpt().Beam(Vector3.zero, new Vector3(0f, -6f, 0f), 0.4f).Box(new Vector3(0f, -9f, 0f), new Vector3(4.2f, 4.6f, 7f)).Box(new Vector3(0f, -6.5f, 0f), new Vector3(4.8f, 0.5f, 7.6f)).Done("cable car"), concrete, Vector3.zero, Vector3.zero);
            MeshKit.Child(hang, "Windows", new Sculpt().Box(new Vector3(0f, -8.4f, 0f), new Vector3(4.3f, 1.3f, 5.8f)).Box(new Vector3(0f, -8.4f, 0f), new Vector3(3f, 1.3f, 7.1f)).Done("car windows"), pane, Vector3.zero, Vector3.zero);
            cars.Add((hang, 0f));
            Portal(on, -52f);
        }

        /// <summary>Dray's freighter, down on the snow by the way with her side open and the ramp let out towards you. She comes with the bridge and is passed once.</summary>
        void Freighter()
        {
            Transform on = freighter = Node("Dray's Freighter", Vector3.zero), ship = Joint(on, new Vector3(40f, -14.6f, 0f));
            ship.localRotation = Quaternion.Euler(0f, 90f, 0f);
            ship.localScale = Vector3.one * 0.5f;
            Material hull = Solid(t => Color.Lerp(t.Rock, new Color(0.5f, 0.38f, 0.32f), 0.6f) * 0.52f, 0.08f, Surface.Plate, 7f), hold = Shine(t => LampLight * 0.62f), dark = Solid(t => t.Background * 0.7f, 0.03f);
            Sculpt s = new Sculpt(), lit = new Sculpt(), load = new Sculpt();
            float[] x_ = { -46f, -42f, -26f, 10f, 26f, 36f, 40f }, up = { 9f, 13f, 14f, 14f, 11f, 5f, 1f }, down = { -3f, -7f, -8f, -8f, -8f, -5f, -2f }, deep = { 7f, 11f, 13f, 13f, 12f, 8f, 3f };
            Hull(s, 7, 12, (l, k) => { float a = (k + 0.5f) * Tunnel.TwoPi / 12f, cx = Mathf.Clamp(Mathf.Cos(a) * 1.35f, -1f, 1f), cy = Mathf.Clamp(Mathf.Sin(a) * 1.35f, -1f, 1f); return new Vector3(x_[l], cy > 0f ? up[l] * cy : -down[l] * cy, deep[l] * cx); });
            s.Box(new Vector3(27f, 15f, 0f), new Vector3(12f, 7f, 13f)).Box(new Vector3(-8f, 15.4f, 0f), new Vector3(34f, 3f, 15f));
            for (int e = -1; e <= 1; e += 2) s.Tube(new[] { new Vector3(-50f, 8f, e * 10f), new Vector3(-30f, 9f, e * 11f), new Vector3(-22f, 9f, e * 10f) }, new[] { 6f, 6.4f, 3f }, 16);
            for (int k = 0; k < 3; k++) s.Box(new Vector3(-32f + 28f * k, -14f, -7f), new Vector3(4f, 16f, 4f)).Box(new Vector3(-32f + 28f * k, -21f, -7f), new Vector3(8f, 2f, 8f));
            for (int k = 0; k < 9; k++) if (k < 4 || k > 6) s.Box(new Vector3(-38f + 7.4f * k, 3f, -13.2f), new Vector3(0.8f, 16f, 1f));
            // The hold, seen into: lit at the back, crates standing dark before it, and a frame round the opening.
            lit.Box(new Vector3(4f, -1f, -13.2f), new Vector3(19f, 11f, 0.4f));
            for (int k = 0; k < 6; k++) lit.Box(new Vector3(22.4f + 1.9f * k, 16f, -6.7f), new Vector3(1.2f, 1.2f, 0.3f));
            for (int k = 0; k < 4; k++) load.Box(new Vector3(-3f + 4.6f * k, -4.6f + k % 2, -14f), new Vector3(3.4f, 3.4f + k % 3, 1f));
            for (int e = -1; e <= 1; e += 2) { s.Box(new Vector3(4f + e * 10f, -1f, -14f), new Vector3(1.4f, 13f, 2f)).Box(new Vector3(4f, -1f + e * 6f, -14f), new Vector3(21f, 1.2f, 2f)); s.Beam(new Vector3(4f + e * 10f, -6.4f, -13.4f), new Vector3(6f + e * 14f, -15.4f, -40f), 1.1f); }
            s.Face(new Vector3(-6f, -6.8f, -13.4f), new Vector3(14f, -6.8f, -13.4f), new Vector3(20f, -15.8f, -40f), new Vector3(-8f, -15.8f, -40f), Vector3.up);
            MeshKit.Child(ship, "Hull", s.Done("freighter"), hull, Vector3.zero, Vector3.zero);
            MeshKit.Child(ship, "Hold", lit.Done("lit hold"), hold, Vector3.zero, Vector3.zero);
            MeshKit.Child(ship, "Load", load.Done("load"), dark, Vector3.zero, Vector3.zero);
            lamps = new MeshRenderer[7];
            Material soft = Look.Halo(Color.white, 1f);
            for (int i = 0; i < 7; i++)
            {
                // Up the edge of the ramp that is nearer to you; the cards are kept facing down the way.
                float u = i / 6f;
                lamps[i] = MeshKit.Child(ship, "Ramp Lamp", Look.HaloCard, soft, new Vector3(Mathf.Lerp(20.4f, 14.4f, u), Mathf.Lerp(-14.2f, -5.4f, u), Mathf.Lerp(-40f, -14f, u)), new Vector3(0f, -90f, 0f)).GetComponent<MeshRenderer>();
                lamps[i].transform.localScale = new Vector3(4.4f, 4.4f, 1f);
            }
            Portal(on, 42f);
        }

        // ---------------------------------------------------------------- the Run-out

        async void Runout()
        {
            duskSnow = Snow(0.5f); duskLee = Snow(0.34f); duskIce = Ice(0.42f, 0.45f);
            Material wall = Solid(t => Color.Lerp(t.Rock, new Color(0.3f, 0.21f, 0.17f), 0.7f) * 0.5f, 0.06f, Surface.Plate, 3.4f), dark = Solid(t => t.Background * 0.6f, 0.03f), lit = Shine(t => LampLight), trunk = Solid(t => t.Rock * 0.2f, 0.04f);
            // What has come down before now, in long tongues with their fronts frozen.
            Field(new[] { duskLee, duskSnow }, (r, e) => (r * 2 + e) % 11 < 4 ? 0 : 1, (x, w) => 3.4f * Mathf.Pow(Mathf.Abs(Mathf.Sin(w * 2.5f + x * 0.05f)), 0.6f) + 1.4f * Mathf.Sin(w * 9f + x * 0.4f) * Ease(20f, 34f, Mathf.Abs(x)));
            var houses = new Mesh[3][];
            for (int v = 0; v < 3; v++)
            {
                await Slices.Breath;
                // A lodge to its eaves in snow: gable towards you, deep roof, lamps on in some.
                Sculpt[] s = Sculpts(4);
                Quaternion q = Quaternion.Euler(4f * (Hash(v, 1400) - 0.5f), -34f + 24f * v, 6f * (Hash(v, 1401) - 0.5f));
                Vector3 c = new Vector3(0f, 0f, 0f);
                Vector3 P(float x, float y, float z) => c + q * new Vector3(x, y, z);
                float w = 5f + 1f * v, h = 5f, d = 8f;
                s[0].Box(P(0f, h * 0.5f - 2f, 0f), new Vector3(w * 2f, h + 2f, d * 2f), q);
                for (int e = -1; e <= 1; e += 2)
                {
                    s[0].Face(P(-w, h - 0.6f, e * d), P(w, h - 0.6f, e * d), P(0f, h + w * 0.86f, e * d), P(0f, h + w * 0.86f, e * d), q * new Vector3(0f, 0f, e));
                    s[1].Beam(P(0f, h + w * 0.9f, -d - 1.2f), P(e * (w + 1.6f), h - 1.7f, -d - 1.2f), 0.7f);
                    Vector3 mid = P(e * (w * 0.5f + 0.6f), h + w * 0.42f - 0.1f, 0f);
                    Quaternion slope = q * Quaternion.Euler(0f, 0f, e * -41f);
                    s[1].Box(mid, new Vector3(w * 1.62f, 0.5f, d * 2f + 2.6f), slope);
                    s[2].Lump(mid + slope * new Vector3(0f, 0.5f, 0f), new Vector3(w * 0.9f, 1f, d * 1.16f), slope, 0.08f, 14, 6);
                }
                for (int f = 0; f < 2; f++) for (int k = -1; k <= 1; k++) if (f == 0 || k == 0) (Hash(k + f * 3 + 4, v + 1402) > 0.35f ? s[3] : s[1]).Box(P(k * w * 0.56f, 2.4f + 3.6f * f, -d - 0.06f), new Vector3(1.4f, 1.6f, 0.16f), q);
                for (int k = -2; k <= 2; k++) (Hash(k + 9, v + 1403) > 0.5f ? s[3] : s[1]).Box(P(-w - 0.06f, 2.4f, k * 2.8f), new Vector3(0.16f, 1.6f, 1.2f), q);
                s[0].Box(P(w * 0.4f, h + w * 0.9f, d * 0.4f), new Vector3(1.4f, 4f, 1.4f), q);
                for (int k = 0; k < 8; k++) { float a = k * 0.785f; s[2].Lump(P(Mathf.Cos(a) * (w + 1.6f), -0.2f + 1.2f * Hash(k, v + 1404), Mathf.Sin(a) * (d + 1.4f)), new Vector3(4f, 2f, 4f), q, 0.12f, 12, 6); }
                houses[v] = new Mesh[4];
                for (int k = 0; k < 4; k++) houses[v][k] = s[k].Done("lodge");
                Smooth(0.3f, houses[v][2]);
            }
            Material[] of = { wall, dark, duskSnow, lit };
            for (int i = 0; i < 11; i++)
            {
                await Slices.Breath;
                float side = i % 2 * 2f - 1f, x = side * (29f + 17f * Hash(i, 1406));
                Transform t = Node("Buried Lodge", Vector3.zero), j = Joint(t, new Vector3(x, Lie(x) + 0.8f, 0f));
                if (side < 0f) j.localRotation = Quaternion.Euler(0f, 60f, 0f);
                for (int k = 0; k < 4; k++) Part(j, "Lodge", houses[i % 3][k], of[k], Vector3.zero, Vector3.zero, Vector3.one);
                Stand(t, 0f, 0f, Back + (i + 0.5f) * Span / 11f);
            }
            // Poles with their wires down, blocks of the slide as big as the houses.
            for (int i = 0; i < 9; i++)
            {
                await Slices.Breath;
                float x = i % 2 == 0 ? 20f : -21f, lean = 0.5f * (Hash(i, 1410) - 0.4f);
                Transform t = Node("Wire Pole", Vector3.zero);
                Put(t, "Pole", trunk, s => { float y = Lie(x); var top = new Vector3(x + 9f * lean, y + 9f, 0f); s.Tube(new[] { new Vector3(x, y - 1f, 0f), top }, new[] { 0.26f, 0.18f }, 7).Beam(top + new Vector3(-1.4f, -0.8f, 0f), top + new Vector3(1.4f, -0.8f, 0f), 0.2f); s.Beam(top + new Vector3(1.2f, -0.6f, 0f), new Vector3(x + 2.4f, y + 0.4f, 8f), 0.07f); });
                if (i % 2 == 0) Light(t, new Vector3(x + 9f * lean, Lie(x) + 8.6f, -0.3f), 0.36f, LampLight, i * 0.3f, 0.05f);
                Stand(t, 0f, 0f, Back + (i + 0.3f) * Span / 9f);
            }
            await Slices.Breath;
            for (int i = 0; i < 26; i++) { float x = (i % 2 * 2f - 1f) * (16f + 34f * Hash(i, 1412)), big = 0.8f + 3f * Hash(i, 1413) * Hash(i, 1414) + (Mathf.Abs(x) > 26f ? 1f : 0f); Tumble("Slide Block", Crag(i % 4 + 3, 2), i % 3 == 0 ? duskIce : duskLee, new Vector3(x, Lie(x) + 0.35f * big, Back + (i + 0.5f) * Span / 26f), new Vector3(big, big * 0.85f, big), i + 40, 0f); }
            await Slices.Breath;
            for (int i = 0; i < 8; i++) falling.Add((Stream(Part(transform, "Snowfall", Fall(i % 2), Shine(t => Color.Lerp(t.Rock, Color.white, 0.2f) * 0.8f), Vector3.zero, Vector3.zero, Vector3.one), new Vector3(0f, 0f, Back + (i + 0.5f) * Span / 8f)), 24f, 0.09f, Hash(i, 1416)));
            await Slices.Breath;
            for (int i = 0; i < 10; i++) Card(true, i, new Vector3((i % 2 * 2f - 1f) * 30f, -12f, (i + 0.5f) * Span / 10f), Vector3.zero, new Vector2(24f, 11f), 0.18f, t => LampLight, 0.2f);
            await Slices.Breath;
            for (int i = 0; i < 18; i++) { float x = (i % 2 * 2f - 1f) * (5f + 40f * Hash(i, 1418)); Card(false, i, new Vector3(x, Lie(x) + 2f, (i + 0.5f) * Span / 18f), Vector3.zero, new Vector2(28f, 4f), 0.36f, t => Color.Lerp(t.Fog, t.Rock, 0.4f), 0.4f); }
        }

        /// <summary>Flakes in the air out past the lane, in two stacked sheets so that they can go on falling.</summary>
        static Mesh Fall(int v)
        {
            var s = new Sculpt();
            for (int i = 0; i < 70; i++) { float x = (i % 2 * 2f - 1f) * (27f + 24f * Hash(i, v + 1420)), y = 40f * (Hash(i, v + 1421) - 0.5f); s.Lump(new Vector3(x, y, 26f * (Hash(i, v + 1422) - 0.5f)), Vector3.one * (0.07f + 0.07f * Hash(i, v + 1423)), Quaternion.identity, 0f, 4, 2); }
            return s.Done("snowfall");
        }
    }
}
