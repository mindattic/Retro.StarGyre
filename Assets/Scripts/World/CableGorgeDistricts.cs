using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Stage 72's three districts (RSG-T253). The Strands are the gorge of cable. It ends at a reel, and through the hub of that
    /// lies the Winding House, where the cable is paid out over ranks of turning sheaves under green machine light. An anchorage
    /// of concrete closes the house; beyond it the lines go on alone, from pylon to pylon over cloud, in a dusk with a storm in it.
    /// </summary>
    public sealed partial class CableGorge
    {
        District[] run;

        District[] Course() => Settle(
            new District
            {
                Name = "The Strands", From = 0f,
                Build = Strands, Mark = () => { Drum(); return end; }
            },
            new District
            {
                Name = "The Winding House", From = 0.3f,
                Look = t =>
                {
                    t.Rock = new Color(0.36f, 0.42f, 0.4f); t.Accent = new Color(0.56f, 1f, 0.8f);
                    t.Fog = new Color(0.05f, 0.105f, 0.092f); t.Background = new Color(0.012f, 0.028f, 0.026f);
                    t.FogStart = 26f; t.FogEnd = 150f;
                },
                Air = new Surrounds.Place { Banks = 16, Thick = 0.16f, Size = 22f, Tint = 0.2f, From = 210f, To = 330f },
                Gate = Hub, Build = House, Mark = Headframe
            },
            new District
            {
                Name = "The Span", From = 0.62f,
                Look = t =>
                {
                    t.Rock = new Color(0.44f, 0.43f, 0.5f); t.Accent = new Color(1f, 0.66f, 0.4f);
                    t.Fog = new Color(0.235f, 0.18f, 0.215f); t.Background = new Color(0.06f, 0.064f, 0.11f);
                    t.FogStart = 44f; t.FogEnd = 195f;
                },
                Air = new Surrounds.Place { Banks = 44, Thick = 0.34f, Size = 44f, Tint = 0.12f, Pale = 0.2f, From = 200f, To = 340f },
                Gate = Anchorage, Build = Aloft, Mark = LastPylon
            });

        sealed class Wheel { public Transform T; public float Speed; }
        sealed class Weight { public Item It; public Transform T; public Vector3 At; public float Seed; }
        sealed class Car { public Item It; public Cable On; public Length L; public Transform T; }

        readonly List<Wheel> wheels = new List<Wheel>();
        readonly List<Weight> weights = new List<Weight>();
        readonly List<Car> cars = new List<Car>();
        readonly List<KeyValuePair<Item, MeshRenderer>> pools = new List<KeyValuePair<Item, MeshRenderer>>();
        readonly List<Soft> cloudSea = new List<Soft>();
        readonly List<Transform> bigWheels = new List<Transform>();
        MeshRenderer houseGlow, dusk, sheet;
        Material frame, sooty, painted, concrete, stain, line, beacon;
        float storm, stormNext = 3f;

        // ---------------------------------------------------------------- shared by the two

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

        /// <summary>A lattice leg or mast: four corners tapering from one end to the other, laced on every face.</summary>
        static void Lattice(Sculpt s, Vector3 a, Vector3 b, float wide0, float wide1, int cells, float bar)
        {
            Vector3 x = Vector3.right, z = Vector3.forward;
            if (Mathf.Abs(b.x - a.x) > Mathf.Abs(b.y - a.y)) x = Vector3.up;
            Vector3 On(int cell, int c)
            {
                float u = cell / (float)cells, w = Mathf.Lerp(wide0, wide1, u);
                c %= 4;
                return Vector3.Lerp(a, b, u) + x * (c == 0 || c == 3 ? -w : w) + z * (c < 2 ? -w : w);
            }
            for (int k = 0; k < cells; k++)
                for (int c = 0; c < 4; c++)
                {
                    s.Beam(On(k, c), On(k + 1, c), bar);
                    if ((k + c) % 2 == 0) s.Beam(On(k, c), On(k + 1, c + 1), bar * 0.55f); else s.Beam(On(k, c + 1), On(k + 1, c), bar * 0.55f);
                    if (k % 2 == 0) s.Beam(On(k, c), On(k, c + 1), bar * 0.55f);
                }
        }

        void Elsewhere(float dt)
        {
            foreach (Wheel w in wheels) w.T.localRotation = Quaternion.Euler(-Clock * w.Speed, 0f, 0f);
            foreach (Weight w in weights)
            {
                // Hauled up steadily, held, and let down again; it settles at each end.
                float t = Mathf.Repeat(Clock * 0.11f + w.Seed, 1f), up = Ease(0f, 0.38f, t) * Ease(0.92f, 0.54f, t);
                w.T.localPosition = w.At + Vector3.up * (19f * up);
            }
            foreach (Car c in cars)
            {
                float into = Mathf.Repeat(c.It.Pos.z - Back + c.L.Off, Period);
                Vector3 at = c.On.At(into);
                c.It.Pos = new Vector3(at.x, at.y, c.It.Pos.z);
                c.T.localRotation = Quaternion.Euler(3f * Mathf.Sin(Clock * 0.9f + at.x), 0f, 4f * Mathf.Sin(Clock * 0.7f + c.It.Pos.x));
            }
            foreach (var kv in pools) Glow(kv.Value, kv.Key.Home.Seen.Accent, 0.26f * Seen(kv.Key.Pos.z));
            foreach (Soft s in cloudSea)
            {
                Color c = Color.Lerp(s.It.Home.Seen.Fog, s.It.Home.Seen.Accent, 0.2f) * 1.15f;
                c.a = s.Strength * Seen(s.It.Pos.z);
                Look.Fade(s.R, c, Color.black, 0.999f);
            }
            for (int i = 0; i < bigWheels.Count; i++) bigWheels[i].localRotation = Quaternion.Euler(0f, 0f, (i % 2 == 0 ? 11f : -11f) * Clock);
            Glow(houseGlow, run[1].Seen.Accent, 0.16f * Sight(run[1]));
            Glow(dusk, run[2].Seen.Accent, 0.34f * Sight(run[2]));
            stormNext -= dt;
            if (stormNext < 0f) { stormNext = 2.5f + 5f * Random.value; storm = 1f; }
            storm = Mathf.Max(0f, storm - 1.7f * dt);
            Glow(sheet, new Color(0.75f, 0.8f, 1f), 0.5f * storm * (0.6f + 0.4f * Mathf.Sin(storm * 24f)) * Sight(run[2]));
        }

        // ---------------------------------------------------------------- the way in: through the hub of a reel

        async void Hub()
        {
            Transform g = Node("Hub", Vector3.zero);
            // The eye it turns on, worn bright, in a flange of riveted plate.
            await Slices.Breath;
            Mesh[] made = Bore((a, u) => 14.6f + 1.6f * Mathf.Abs(u - 0.5f), a => 92f, -7f, 7f, 60, 0f, 3, (a, r, face) => face == 0 ? 2 : r < 19f ? 2 : r > 47f ? 1 : 0);
            var mats = new[] { frame, sooty, painted };
            await Slices.Breath;
            for (int i = 0; i < 3; i++) if (made[i] != null) MeshKit.Child(g, "Flange", made[i], mats[i], Vector3.zero, Vector3.zero);
            Sculpt spoke = new Sculpt(), bolt = new Sculpt(), wound = new Sculpt();
            foreach (float z in new[] { -8f, 8f })
            {
                await Slices.Breath;
                float way = Mathf.Sign(z);
                for (int k = 0; k < 14; k++)
                {
                    float a = k * Tunnel.TwoPi / 14f;
                    Vector3 On(float r, float off) => new Vector3(Mathf.Cos(a + off) * r, Mathf.Sin(a + off) * r, z);
                    // Each spoke is two flanges drawing together outward, laced between.
                    for (int e = -1; e <= 1; e += 2) spoke.Beam(On(19f, e * 0.13f), On(46f, e * 0.035f), 1.5f);
                    for (int j = 0; j < 4; j++) { float r0 = 20f + 6.4f * j, r1 = r0 + 6.4f, e = j % 2 * 2f - 1f; spoke.Beam(On(r0, e * Mathf.Lerp(0.12f, 0.04f, j / 4f)), On(r1, -e * Mathf.Lerp(0.12f, 0.04f, (j + 1) / 4f)), 0.7f); }
                    for (int j = 0; j < 3; j++) bolt.Lump(On(17.4f, 0.15f * j) + Vector3.forward * (way * -0.6f), Vector3.one * 0.62f, Quaternion.identity, 0f, 6, 4);
                }
                // The turns of cable lying on it, seen edge on.
                for (int w = 0; w < 4; w++)
                {
                    const int n = 48;
                    var p = new Vector3[n + 1];
                    var r = new float[n + 1];
                    for (int k = 0; k <= n; k++) { float a = k * Tunnel.TwoPi / n; p[k] = new Vector3(Mathf.Cos(a) * (49f + 3.4f * w), Mathf.Sin(a) * (49f + 3.4f * w), z - way * 0.8f); r[k] = 1.8f; }
                    wound.Tube(p, r, 8);
                }
            }
            await Slices.Breath;
            MeshKit.Child(g, "Spokes", spoke.Done("hub spokes"), frame, Vector3.zero, Vector3.zero);
            await Slices.Breath;
            MeshKit.Child(g, "Bolts", bolt.Done("hub bolts"), painted, Vector3.zero, Vector3.zero);
            await Slices.Breath;
            MeshKit.Child(g, "Wound Cable", wound.Done("hub cable"), line, Vector3.zero, Vector3.zero);
            await Slices.Breath;
            Portal(g);
        }

        // ---------------------------------------------------------------- the Winding House

        const float SheaveX = 18.4f, SheaveY = -4f, Sheave = 9.4f;

        async void House()
        {
            frame = Solid(t => t.Rock * 0.36f, 0.05f, Surface.Plate, 8f);
            sooty = Solid(t => Color.Lerp(t.Rock * 0.22f, t.Background, 0.3f), 0.05f, Surface.Plate, 6f);
            painted = Solid(t => Color.Lerp(t.Rock, new Color(0.72f, 0.56f, 0.24f), 0.6f) * 0.46f, 0.07f, Surface.Plate, 6f);
            line = Solid(t => Color.Lerp(t.Rock, new Color(0.5f, 0.42f, 0.34f), 0.5f) * 0.5f, 0.07f, Surface.Plate, 4f);
            steel = Solid(t => Color.Lerp(t.Rock, new Color(0.44f, 0.45f, 0.46f), 0.65f) * 0.5f, 0.07f, Surface.Plate, 7f);
            rubbed = Solid(t => Color.Lerp(t.Rock, new Color(0.8f, 0.82f, 0.84f), 0.7f) * 0.7f, 0.1f);
            rubbed.SetFloat("_Smoothness", 0.7f);
            pitted = Solid(t => Color.Lerp(t.Rock, new Color(0.3f, 0.17f, 0.1f), 0.6f) * 0.42f, 0.05f, Surface.Plate, 5f);
            tallow = Solid(t => Color.Lerp(new Color(0.045f, 0.035f, 0.025f), t.Background, 0.3f), 0.03f);
            tallow.SetFloat("_Smoothness", 0.85f);
            beacon = Shine(t => Color.Lerp(t.Accent, Color.white, 0.25f) * 1.4f);
            Material pane = Shine(t => t.Accent * 0.34f);
            for (int s = -1; s <= 1; s += 2)
            {
                await Slices.Breath;
                float side = s;
                // A long shed: pit, walkway, a plated wall set back behind the machines, one band of dirty glass, and the roof.
                Loft("House", Period, 20, r =>
                {
                    float pier = r % 4 == 0 ? 1.4f : 0f;
                    return new[]
                    {
                        new Vector2(side * 14f, -28f), new Vector2(side * 14.6f, -22f), new Vector2(side * 24f, -21.6f), new Vector2(side * 24.4f, -17f), new Vector2(side * (38f - pier), -16.6f),
                        new Vector2(side * (38f - pier), 14f), new Vector2(side * 38f, 21f), new Vector2(side * (37f - pier), 27f), new Vector2(side * 20f, 39f), new Vector2(0f, 43f)
                    };
                }, new[] { frame, sooty, pane }, (r, e) => e == 5 && r % 4 != 0 && r % 4 != 3 ? 2 : e == 0 || e == 3 || e >= 7 ? 1 : 0, side);
                // The cable itself, over one wheel after another: out along the top of them, home along the bottom.
                foreach (int e in new[] { 1, -1 })
                    for (int pair = 0; pair < 2; pair++)
                    {
                        float back = pair * 11f, r = pair == 0 ? Sheave : 12.4f, y = pair == 0 ? SheaveY : 7f;
                        Hang("Running Cable", Rope(new List<Cable> { new Cable { Side = side, X = SheaveX + back, Y = y + e * (r + 0.2f), R = 0.62f, Turns = 1 } }, 3.4f, 4, 16f), line, e * 7f, 0f);
                    }
                for (int i = 0; i < 6; i++) for (int pair = 0; pair < 2; pair++) Rank(side, i, pair);
            }
            await Slices.Breath;
            Loft("Pit", Period, 10, r => new[] { new Vector2(-14f, -28f), new Vector2(0f, -28.4f), new Vector2(14f, -28f) }, new[] { sooty }, (r, e) => 0, 1f);
            await Slices.Breath;
            for (int i = 0; i < 10; i++) Crossbeam(i);
            await Slices.Breath;
            for (int i = 0; i < 12; i++) Counterweight(i);
            for (int i = 0; i < 12; i++)
            {
                await Slices.Breath;
                Transform t = Part(transform, "Oil Haze", Look.CloudCard(i), cloud, Vector3.zero, new Vector3(0f, 0f, 30f * (Hash(i, 200) - 0.5f)), new Vector3(11f + 6f * Hash(i, 201), 3.6f, 1f));
                cloudSea.Add(new Soft { R = t.GetComponent<MeshRenderer>(), Strength = 0.16f, It = Stream(t, new Vector3(24f * (Hash(i, 202) - 0.5f), i % 3 == 0 ? 26f : -19f, Back + (i + 0.5f) * Span / 12f)) });
            }
        }

        Material steel, rubbed, pitted, tallow;

        /// <summary>
        /// The wheel itself, made once for each row: a cast rim with a deep groove, its lips worn bright, rust where nothing rubs,
        /// old grease thrown out from the boss, and the rope lying in the groove, three strands laid round one another.
        /// </summary>
        KeyValuePair<Material, Mesh>[] Cast(int pair, float r)
        {
            Quaternion lie = Quaternion.Euler(0f, 0f, 90f);
            Sculpt rim = new Sculpt(), web = new Sculpt(), bright = new Sculpt(), black = new Sculpt(), rope = new Sculpt();
            rim.Lathe(new[] { new Vector2(r - 1.9f, -0.35f), new Vector2(r - 1.7f, -0.75f), new Vector2(r - 0.5f, -0.95f), new Vector2(r + 0.75f, -1.3f), new Vector2(r + 0.95f, -1.15f) }, 48, Vector3.zero, lie);
            rim.Lathe(new[] { new Vector2(r + 0.95f, 1.15f), new Vector2(r + 0.75f, 1.3f), new Vector2(r - 0.5f, 0.95f), new Vector2(r - 1.7f, 0.75f), new Vector2(r - 1.9f, 0.35f), new Vector2(r - 1.9f, -0.35f) }, 48, Vector3.zero, lie);
            for (int e = -1; e <= 1; e += 2)
            {
                bright.Lathe(new[] { new Vector2(r + 0.78f, e * 1.33f), new Vector2(r + 0.99f, e * 1.17f), new Vector2(r + 0.96f, e * 1f), new Vector2(r + 0.7f, e * 0.86f) }, 48, Vector3.zero, lie);
                black.Lathe(new[] { new Vector2(r + 0.7f, e * 0.86f), new Vector2(r - 0.1f, e * 0.6f), new Vector2(r - 0.45f, 0f) }, 48, Vector3.zero, lie);
                // Two bolted rings on the web, and the boss with its cap.
                web.Lathe(new[] { new Vector2(r * 0.3f, e * 0.3f), new Vector2(r * 0.3f, e * 0.62f), new Vector2(r * 0.22f, e * 0.8f), new Vector2(r * 0.1f, e * 0.8f) }, 24, Vector3.zero, lie);
                rim.Lathe(new[] { new Vector2(1.7f, 0f), new Vector2(1.7f, e * 1.35f), new Vector2(1.35f, e * 1.6f), new Vector2(0f, e * 1.6f) }, 20, Vector3.zero, lie);
                black.Lathe(new[] { new Vector2(2.3f, e * 0.84f), new Vector2(1.72f, e * 1.02f), new Vector2(1.72f, e * 0.8f) }, 20, Vector3.zero, lie);
            }
            int spokes = pair == 0 ? 6 : 8;
            Vector3 On(float rad, float a, float x = 0f) => new Vector3(x, Mathf.Cos(a) * rad, Mathf.Sin(a) * rad);
            for (int k = 0; k < spokes; k++)
            {
                float a = k * Tunnel.TwoPi / spokes;
                // Ribbed arms: a flat of plate and a flange standing up on both faces of it, spreading into the rim.
                for (int e = -1; e <= 1; e += 2)
                {
                    web.Tube(new[] { On(1.4f, a, e * 0.4f), On(r * 0.5f, a, e * 0.3f), On(r - 1.8f, a, e * 0.4f) }, new[] { 0.5f, 0.3f, 0.42f }, 6);
                    web.Face(On(1.5f, a - 0.42f, e * 0.16f), On(1.5f, a + 0.42f, e * 0.16f), On(r * 0.5f, a + 0.11f, e * 0.16f), On(r * 0.5f, a - 0.11f, e * 0.16f), new Vector3(e, 0f, 0f));
                    web.Face(On(r * 0.5f, a - 0.11f, e * 0.16f), On(r * 0.5f, a + 0.11f, e * 0.16f), On(r - 1.8f, a + 0.2f, e * 0.16f), On(r - 1.8f, a - 0.2f, e * 0.16f), new Vector3(e, 0f, 0f));
                    float far = r * (0.32f + 0.3f * Hash(k, e + 260));
                    black.Tube(new[] { On(1.6f, a + 0.16f, e * 0.72f), On(far * 0.7f, a + 0.05f, e * 0.6f), On(far, a + 0.02f, e * 0.5f) }, new[] { 0.42f, 0.3f, 0f }, 6);
                    for (int b = 0; b < 3; b++) rim.Lump(On(r - 1.15f, a + (b - 1) * 0.16f, e * 0.9f), Vector3.one * 0.2f, Quaternion.identity, 0f, 6, 4);
                }
            }
            const int steps = 96;
            int turns = pair == 0 ? 16 : 21;
            for (int s = 0; s < 3; s++)
            {
                var line3 = new Vector3[steps + 1];
                var fat = new float[steps + 1];
                for (int k = 0; k <= steps; k++)
                {
                    float a = k * Tunnel.TwoPi / steps, b = a * turns + s * Tunnel.TwoPi / 3f;
                    line3[k] = On(r + 0.24f + 0.29f * Mathf.Cos(b), a, 0.29f * Mathf.Sin(b));
                    fat[k] = 0.33f;
                }
                rope.Tube(line3, fat, 5);
            }
            return new[]
            {
                new KeyValuePair<Material, Mesh>(steel, rim.Done("sheave rim")), new KeyValuePair<Material, Mesh>(pitted, web.Done("sheave web")), new KeyValuePair<Material, Mesh>(rubbed, bright.Done("sheave lips")),
                new KeyValuePair<Material, Mesh>(tallow, black.Done("sheave grease")), new KeyValuePair<Material, Mesh>(line, rope.Done("sheave rope"))
            };
        }
        readonly KeyValuePair<Material, Mesh>[][] sheaves = new KeyValuePair<Material, Mesh>[2][];

        /// <summary>A sheave on its bearings: pair 0 is one of the near row, 1 one of the greater row behind it.</summary>
        void Rank(float side, int i, int pair)
        {
            Transform t = Node("Sheave", Vector3.zero);
            Sculpt stand = new Sculpt(), trim = new Sculpt();
            float x = side * (SheaveX + pair * 11f), y = pair == 0 ? SheaveY : 7f, r = pair == 0 ? Sheave : 12.4f;
            var hub = new Vector3(x, y, 0f);
            Transform turn = Joint(t, hub);
            turn.name = "Sheave";
            foreach (var kv in sheaves[pair] ??= Cast(pair, r)) Part(turn, "Wheel", kv.Value, kv.Key, Vector3.zero, Vector3.zero, Vector3.one);
            wheels.Add(new Wheel { T = turn, Speed = 7f / r * Mathf.Rad2Deg });
            // It stands between two trestles, the lane-side one low and open.
            for (int e = -1; e <= 1; e += 2)
            {
                float at = x + e * 2.3f, foot = pair == 0 ? -22f : -17f;
                for (int f = -1; f <= 1; f += 2) stand.Beam(new Vector3(at, y, 0f), new Vector3(at, foot, f * (4f + pair * 2f)), 1f);
                stand.Beam(new Vector3(at, Mathf.Lerp(foot, y, 0.4f), -3f), new Vector3(at, Mathf.Lerp(foot, y, 0.4f), 3f), 0.6f);
                trim.Box(new Vector3(at, y, 0f), new Vector3(1.4f, 2.4f, 2.4f));
            }
            MeshKit.Child(t, "Trestles", stand.Done("sheave trestles"), sooty, Vector3.zero, Vector3.zero);
            MeshKit.Child(t, "Bearings", trim.Done("sheave bearings"), frame, Vector3.zero, Vector3.zero);
            Aim(Stream(t, new Vector3(0f, 0f, Back + Mathf.Repeat(i + (side > 0f ? 0.25f : 0.75f) + pair * 0.5f, 6f) * Span / 6f)));
        }

        /// <summary>A roof girder with a travelling hoist parked on it, and its two lamps.</summary>
        void Crossbeam(int i)
        {
            Transform t = Node("Girder", Vector3.zero);
            Sculpt s = new Sculpt(), trim = new Sculpt(), lamp2 = new Sculpt();
            Lattice(s, new Vector3(-37f, 28.6f, 0f), new Vector3(37f, 28.6f, 0f), 1.8f, 1.8f, 16, 0.55f);
            for (int e = -1; e <= 1; e += 2)
            {
                Lattice(s, new Vector3(e * 36.4f, -16f, 0f), new Vector3(e * 36.4f, 27f, 0f), 1.1f, 1.1f, 9, 0.5f);
                trim.Lathe(new[] { new Vector2(0.2f, 1f), new Vector2(0.6f, 0.6f), new Vector2(1.7f, 0f) }, 12, new Vector3(e * 14f, 23.6f, 0f), Quaternion.identity);
                s.Beam(new Vector3(e * 14f, 27f, 0f), new Vector3(e * 14f, 24.4f, 0f), 0.16f);
                lamp2.Lump(new Vector3(e * 14f, 23.6f, 0f), new Vector3(0.8f, 0.4f, 0.8f), Quaternion.identity, 0f, 9, 5);
            }
            float x = 16f * (Hash(i, 210) - 0.5f);
            trim.Box(new Vector3(x, 26f, 0f), new Vector3(4f, 1.8f, 3f)).Tube(new[] { new Vector3(x - 1f, 25.4f, -1.6f), new Vector3(x + 1f, 25.4f, -1.6f) }, new[] { 0.9f, 0.9f }, 9);
            MeshKit.Child(t, "Girder", s.Done("house girder"), sooty, Vector3.zero, Vector3.zero);
            MeshKit.Child(t, "Hoist", trim.Done("house hoist"), painted, Vector3.zero, Vector3.zero);
            MeshKit.Child(t, "Lamps", lamp2.Done("house lamps"), beacon, Vector3.zero, Vector3.zero);
            Item it = Aim(Stream(t, new Vector3(0f, 0f, Back + (i + 0.5f) * Span / 10f)));
            for (int e = -1; e <= 1; e += 2) pools.Add(new KeyValuePair<Item, MeshRenderer>(it, Part(t, "Lamp Light", Look.HaloCard, ray, new Vector3(e * 14f, 19f, -0.6f), Vector3.zero, new Vector3(13f, 17f, 1f)).GetComponent<MeshRenderer>()));
        }

        /// <summary>A stack of iron on guides, keeping the cable tight: up as the load goes out, and down again.</summary>
        void Counterweight(int i)
        {
            float side = i % 2 * 2f - 1f, x = side * 23.8f;
            Transform t = Node("Counterweight", Vector3.zero);
            var s = new Sculpt();
            for (int e = -1; e <= 1; e += 2) s.Beam(new Vector3(x, -21f, e * 2.3f), new Vector3(x, 25f, e * 2.3f), 0.7f);
            for (int k = 0; k < 5; k++) s.Beam(new Vector3(x + side * 0.6f, -18f + 10f * k, -2.3f), new Vector3(x + side * 0.6f, -18f + 10f * k, 2.3f), 0.4f);
            MeshKit.Child(t, "Guides", s.Done("weight guides"), frame, Vector3.zero, Vector3.zero);
            Transform load = Joint(t, new Vector3(x, -16f, 0f));
            Sculpt iron2 = new Sculpt(), rope = new Sculpt();
            for (int k = 0; k < 6; k++) iron2.Box(new Vector3(0f, 1.1f * k, 0f), new Vector3(2.7f - 0.2f * (k % 2), 0.95f, 3.7f));
            rope.Beam(new Vector3(0f, 6f, 0f), new Vector3(0f, 7.6f, 0f), 0.9f).Beam(new Vector3(-0.4f, 7.6f, 0f), new Vector3(-0.4f, 21f, 0f), 0.16f).Beam(new Vector3(0.4f, 7.6f, 0f), new Vector3(0.4f, 21f, 0f), 0.16f);
            Part(load, "Iron", iron2.Done("counterweight"), sooty, Vector3.zero, Vector3.zero, Vector3.one);
            Part(load, "Rope", rope.Done("weight rope"), painted, Vector3.zero, Vector3.zero, Vector3.one);
            weights.Add(new Weight { T = load, At = load.localPosition, Seed = 0.27f * i, It = Aim(Stream(t, new Vector3(0f, 0f, Back + (i + 0.02f) * Span / 12f))) });
        }

        /// <summary>The landmark of the Winding House: a headframe with two great wheels in it, turning against each other.</summary>
        Transform Headframe()
        {
            Transform on = Node("Headframe", Vector3.zero);
            const int tones = 7;
            var tone = new Material[tones];
            for (int i = 0; i < tones; i++) { float u = i / (tones - 1f); tone[i] = Distant(t => Color.Lerp(Color.Lerp(t.Background, t.Fog, 0.6f), Color.Lerp(Color.Lerp(t.Rock, new Color(0.72f, 0.56f, 0.24f), 0.35f), t.Accent, 0.3f), 0.05f + 0.85f * u * u)); }
            Material lampFar = Distant(t => Color.Lerp(t.Accent, Color.white, 0.3f) * 1.5f);
            var light = new Vector3(-0.3f, 0.9f, -0.35f);
            Sculpt legs = new Sculpt(), lamps = new Sculpt(), ropes = new Sculpt();
            Quaternion toUs = Quaternion.Euler(90f, 0f, 0f);
            for (int e = -1; e <= 1; e += 2)
            {
                const float r = 23f;
                // The rim is round and can stand still, so its light does; the spokes are what is seen to turn.
                Transform still = Joint(on, new Vector3(e * 26f, 24f, 0f)), wheel = Joint(still, Vector3.zero);
                wheel.name = "Great Wheel";
                bigWheels.Add(wheel);
                Sculpt rim = new Sculpt(), web = new Sculpt();
                rim.Lathe(new[] { new Vector2(r - 3f, 0f), new Vector2(r - 2.4f, 1.6f), new Vector2(r - 0.6f, 1.6f), new Vector2(r, 0.6f), new Vector2(r + 1f, 1.2f), new Vector2(r + 1.2f, -0.6f) }, 56, Vector3.zero, Quaternion.Inverse(toUs));
                rim.Lathe(new[] { new Vector2(0f, 2.6f), new Vector2(3.4f, 2.4f), new Vector2(4.4f, 0f) }, 24, Vector3.zero, Quaternion.Inverse(toUs));
                for (int k = 0; k < 12; k++)
                {
                    float a = k * Tunnel.TwoPi / 12f;
                    Vector3 P(float rad, float off) => new Vector3(Mathf.Cos(a + off) * rad, Mathf.Sin(a + off) * rad, 0f);
                    for (int f = -1; f <= 1; f += 2) web.Beam(P(3.4f, f * 0.5f), P(r - 2.4f, f * 0.05f), 0.9f);
                    web.Box(P(r - 1.5f, Mathf.PI / 12f) + Vector3.back * 1.8f, Vector3.one * 1f, Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg));
                }
                Shaded(still, "Rim", rim.Done("great wheel rim"), tone, light, 0.12f);
                MeshKit.Child(wheel, "Spokes", web.Done("great wheel spokes"), tone[4], Vector3.zero, Vector3.zero);
                // An A of lattice before each and behind it.
                for (int f = -1; f <= 1; f += 2) Lattice(legs, new Vector3(e * 26f + f * 27f, -34f, -4f), new Vector3(e * 26f + f * 2.4f, 27f, -4f), 2.4f, 1.2f, 11, 0.9f);
                legs.Box(new Vector3(e * 26f, 24f, -5.4f), new Vector3(7f, 5f, 2f));
                for (int k = 0; k < 3; k++) ropes.Beam(new Vector3(e * (26f - r - 0.6f) + e * k * 0.9f, 24f, 1f), new Vector3(e * (1.6f + 0.9f * k), -36f, 1f), 0.5f);
                ropes.Beam(new Vector3(e * (26f + r + 0.6f), 24f, 1f), new Vector3(e * 78f, -30f, 6f), 0.7f);
                for (int k = 0; k < 5; k++) lamps.Box(new Vector3(e * (52f - 5.3f * k), -31f + 13f * k, -5.4f), new Vector3(0.9f, 0.9f, 0.3f));
            }
            // The bridge between, its cabin lit, and the roof lost above.
            legs.Box(new Vector3(0f, 49f, 2f), new Vector3(110f, 3f, 2f)).Box(new Vector3(0f, -8f, -4f), new Vector3(58f, 1.6f, 1.4f)).Box(new Vector3(0f, -4.6f, -4.6f), new Vector3(13f, 5.4f, 2f)).Box(new Vector3(0f, -1.4f, -4.6f), new Vector3(15f, 0.9f, 3f));
            for (int k = 0; k < 4; k++) lamps.Box(new Vector3(-4.6f + 3.1f * k, -4.2f, -5.8f), new Vector3(2.3f, 1.7f, 0.2f));
            Shaded(on, "Frame", legs.Done("headframe"), tone, light, -0.16f);
            MeshKit.Child(on, "Ropes", ropes.Done("headframe ropes"), tone[3], Vector3.zero, Vector3.zero);
            MeshKit.Child(on, "Lamps", lamps.Done("headframe lamps"), lampFar, Vector3.zero, Vector3.zero);
            houseGlow = Part(on, "House Light", Look.HaloCard, ray, new Vector3(0f, 12f, 18f), Vector3.zero, new Vector3(170f, 130f, 1f)).GetComponent<MeshRenderer>();
            return on;
        }

        // ---------------------------------------------------------------- the way out: the anchorage

        async void Anchorage()
        {
            Transform g = Node("Anchorage", Vector3.zero);
            await Slices.Breath;
            Mesh[] made = Bore((a, u) =>
            {
                // Eight-sided, as it was cast, flaring to the far side.
                float k = Mathf.Repeat(a + Mathf.PI / 8f, Mathf.PI / 4f) - Mathf.PI / 8f;
                return (14.4f + 4f * u * u) / Mathf.Cos(k);
            }, a => 90f, -14f, 14f, 48, 0.5f, 3, (a, r, face) => face == 0 ? 1 : r < 22f ? 1 : 0);
            var mats = new[] { concrete, stain, frame };
            await Slices.Breath;
            for (int i = 0; i < 3; i++) if (made[i] != null) MeshKit.Child(g, "Block", made[i], mats[i], Vector3.zero, Vector3.zero);
            Sculpt cast = new Sculpt(), splay = new Sculpt(), shoe = new Sculpt();
            for (int s = -1; s <= 1; s += 2)
            {
                await Slices.Breath;
                // It steps back in lifts, near side and far.
                for (int k = 0; k < 4; k++)
                    foreach (float z in new[] { -15f, 15f }) cast.Box(new Vector3(s * (39f + 5f * k), -26f + 15f * k, z), new Vector3(24f, 14.6f, 7f - 1.4f * k));
                // Each line comes apart into strands, and every strand has its own shoe in the face.
                for (int c = 0; c < 3; c++)
                {
                    var root = new Vector3(s * (24f + 8f * c), 18f - 13f * c, 34f);
                    shoe.Box(root, new Vector3(3f, 3f, 2.4f));
                    for (int k = 0; k < 6; k++)
                    {
                        float a = k * Tunnel.TwoPi / 6f;
                        var foot = new Vector3(s * (28f + 9f * c) + 4f * Mathf.Cos(a), 18f - 13f * c + 4f * Mathf.Sin(a), 15f);
                        splay.Tube(new[] { root, foot }, new[] { 0.3f, 0.42f }, 6);
                        shoe.Box(foot, new Vector3(1.5f, 1.5f, 2f));
                    }
                }
            }
            cast.Box(new Vector3(0f, 31f, -14f), new Vector3(50f, 6f, 5f)).Box(new Vector3(0f, 31f, 14f), new Vector3(50f, 6f, 5f));
            await Slices.Breath;
            MeshKit.Child(g, "Lifts", cast.Done("anchorage lifts"), concrete, Vector3.zero, Vector3.zero);
            await Slices.Breath;
            MeshKit.Child(g, "Splay", splay.Done("anchorage strands"), line, Vector3.zero, Vector3.zero);
            await Slices.Breath;
            MeshKit.Child(g, "Shoes", shoe.Done("anchorage shoes"), frame, Vector3.zero, Vector3.zero);
            await Slices.Breath;
            Portal(g);
        }

        // ---------------------------------------------------------------- the Span

        const float Bays = Period * 0.5f;       // from pylon to pylon; the lines hang twice to a period

        async void Aloft()
        {
            frame = Solid(t => Color.Lerp(t.Rock, t.Background, 0.25f) * 0.4f, 0.05f, Surface.Plate, 7f);
            concrete = Solid(t => t.Rock * 0.42f, 0.06f, Surface.Stone, 13f);
            stain = Solid(t => Color.Lerp(t.Rock * 0.3f, t.Background, 0.25f), 0.05f, Surface.Stone, 9f);
            line = Solid(t => Color.Lerp(t.Background, t.Rock, 0.35f) * 0.7f, 0.08f);
            painted = Solid(t => Color.Lerp(t.Rock, new Color(0.75f, 0.24f, 0.14f), 0.7f) * 0.5f, 0.12f);
            beacon = Shine(t => new Color(1f, 0.3f, 0.2f) * 1.5f);
            Material rock = Solid(t => Color.Lerp(t.Rock, t.Background, 0.45f) * 0.4f, 0.05f, Surface.Rock, 16f);
            Material far = Solid(t => Color.Lerp(t.Rock, t.Fog, 0.5f) * 0.4f, 0.05f, Surface.Rock, 20f);
            for (int s = -1; s <= 1; s += 2)
            {
                await Slices.Breath;
                float side = s;
                // Ridges a long way down on either hand, with nothing but cloud between.
                Loft("Ridge", Period, 32, r =>
                {
                    float u = r * Tunnel.TwoPi / 32f, crest = 7f * Mathf.Abs(Mathf.Sin(u * 1.5f + s)) + 5f * Mathf.Abs(Mathf.Sin(u * 4f)) + 3f * Hash(r, s + 220);
                    return new[] { new Vector2(side * 20f, -78f), new Vector2(side * (31f + 4f * Mathf.Sin(u * 3f)), -52f + 0.4f * crest), new Vector2(side * (44f + 4f * Mathf.Sin(u * 2f + 1f)), -40f + crest), new Vector2(side * (58f + 5f * Mathf.Sin(u * 2f)), -46f + 0.6f * crest), new Vector2(side * (88f + 6f * Mathf.Sin(u)), -26f + 1.6f * crest), new Vector2(side * 150f, -40f) };
                }, new[] { rock, far }, (r, e) => e < 3 ? 0 : 1, side);
                var high = new List<Cable>();
                var low = new List<Cable>();
                for (int k = 0; k < 3; k++)
                {
                    high.Add(new Cable { Side = side, X = 17.5f + 7f * k, Y = 14f, Sag = 6.6f, R = 0.24f, Turns = 2 });
                    low.Add(new Cable { Side = side, X = 27f + 6f * k, Y = -5f, Sag = 7.4f, R = 0.24f, Turns = 2 });
                }
                var ground = new Cable { Side = side, X = 12f, Y = 36.4f, Sag = 3.4f, R = 0.14f, Turns = 2 };
                high.Add(ground);
                Length above = Hang("Line", Rope(high, 3.4f, 0, 1f), line, 0f, 0f);
                Hang("Line", Rope(low, 3.4f, 0, 1f), line, 0f, 0f);
                Markers(high[1], side);
                for (int i = 0; i < 2; i++) Travel(high[i == 0 ? 0 : 2], above, i + (s > 0 ? 2 : 0));
            }
            await Slices.Breath;
            for (int i = 0; i < 4; i++) Pylon(i);
            for (int i = 0; i < 34; i++)
            {
                await Slices.Breath;
                float x = Mathf.Lerp(-70f, 70f, Hash(i, 230)), size = 15f + 10f * Hash(i, 231);
                Transform t = Part(transform, "Cloud Below", Look.CloudCard(i), cloud, Vector3.zero, new Vector3(0f, 0f, 14f * (Hash(i, 232) - 0.5f)), new Vector3(size, size * 0.42f, 1f));
                cloudSea.Add(new Soft { R = t.GetComponent<MeshRenderer>(), Strength = 0.55f, It = Stream(t, new Vector3(x, -37f - 9f * Hash(i, 233), Back + (i + 0.5f) * Span / 34f)) });
            }
            Mesh streak = MeshKit.Octa(0.5f, 0.5f, 0.5f);
            await Slices.Breath;
            for (int i = 0; i < 46; i++)
                Stream("Rain", streak, line, Around(6.283f * Hash(i, 240), 15f + 13f * Hash(i, 241), Back + (i + Hash(i, 242)) * Span / 46f), new Vector3(24f, 10f, 0f), new Vector3(0.045f, 0.045f, 2.6f + 2f * Hash(i, 243)), default, 1.8f + 0.5f * Hash(i, 244));
        }

        /// <summary>Marker balls along a line, which hang where the line does.</summary>
        void Markers(Cable on, float side)
        {
            Transform t = Node("Markers", Vector3.zero);
            var s = new Sculpt();
            for (int k = 0; k < 4; k++) s.Lump(on.At(7f + 13.7f * k), Vector3.one * 0.95f, Quaternion.identity, 0f, 10, 7);
            MeshKit.Child(t, "Balls", s.Done("line markers"), painted, Vector3.zero, Vector3.zero);
            Strew(t, Bays);
        }

        /// <summary>An inspection car riding a line, going on ahead or being left behind.</summary>
        void Travel(Cable on, Length l, int i)
        {
            Transform t = Node("Line Car", Vector3.zero);
            Transform hang = Joint(t, Vector3.zero);
            Sculpt s = new Sculpt(), lit = new Sculpt();
            for (int e = -1; e <= 1; e += 2)
            {
                s.Lathe(new[] { new Vector2(0f, -0.18f), new Vector2(0.6f, -0.2f), new Vector2(0.5f, 0f), new Vector2(0.6f, 0.2f), new Vector2(0f, 0.18f) }, 12, new Vector3(0f, 0.55f, e * 1.3f), Quaternion.Euler(0f, 0f, 90f));
                s.Beam(new Vector3(0.35f, 0.5f, e * 1.3f), new Vector3(0.2f, -2f, e * 0.8f), 0.16f).Beam(new Vector3(-0.6f, -3.9f, e * 1.7f), new Vector3(0.6f, -3.9f, e * 1.7f), 0.14f);
                lit.Box(new Vector3(0f, -3.2f, e * 1.76f), new Vector3(0.7f, 0.22f, 0.1f));
            }
            s.Box(new Vector3(0f, -2.2f, 0f), new Vector3(1.4f, 0.2f, 3.4f)).Box(new Vector3(0f, -4.2f, 0f), new Vector3(1.5f, 1f, 3.4f)).Box(new Vector3(0f, -3.2f, 0f), new Vector3(1.1f, 1.2f, 1.1f));
            Part(hang, "Car", s.Done("line car"), painted, Vector3.zero, Vector3.zero, Vector3.one);
            Part(hang, "Lamps", lit.Done("car lamps"), beacon, Vector3.zero, Vector3.zero, Vector3.one);
            cars.Add(new Car { On = on, L = l, T = hang, It = Aim(Stream(t, new Vector3(0f, 0f, Back + (i + 0.4f) * Span / 4f), default, i % 2 == 0 ? 0.86f : 1.12f)) });
        }

        /// <summary>A pylon astride the lane, its feet on piers down in the cloud, the lines hung from it on strings of glass.</summary>
        void Pylon(int i)
        {
            Transform t = Node("Pylon", Vector3.zero);
            Sculpt s = new Sculpt(), glass = new Sculpt(), pier = new Sculpt(), lit = new Sculpt();
            for (int e = -1; e <= 1; e += 2)
            {
                Lattice(s, new Vector3(e * 34f, -58f, 0f), new Vector3(e * 21.5f, 26f, 0f), 3.4f, 1.3f, 13, 0.6f);
                Lattice(s, new Vector3(e * 21.5f, 26f, 0f), new Vector3(e * 11f, 41f, 0f), 1.3f, 0.5f, 4, 0.45f);
                // The lower arm, tapering outward, tied back from above.
                Lattice(s, new Vector3(e * 24f, 7f, 0f), new Vector3(e * 41f, 6.4f, 0f), 1.2f, 0.3f, 6, 0.36f);
                s.Beam(new Vector3(e * 23f, 17f, 0f), new Vector3(e * 40f, 6.8f, 0f), 0.3f);
                pier.Tube(new[] { new Vector3(e * 34f, -110f, 0f), new Vector3(e * 34f, -58f, 0f) }, new[] { 7f, 5f }, 10);
                for (int k = 0; k < 3; k++) { Strings(new Vector3(e * (17.5f + 7f * k), 26f, 0f), 5f); Strings(new Vector3(e * (27f + 6f * k), 6.2f, 0f), 3.4f); }
                lit.Lump(new Vector3(e * 11f, 41.8f, 0f), Vector3.one * 0.6f, Quaternion.identity, 0f, 8, 5).Lump(new Vector3(e * 41.4f, 6.8f, 0f), Vector3.one * 0.5f, Quaternion.identity, 0f, 8, 5);
            }
            Lattice(s, new Vector3(-36f, 27.4f, 0f), new Vector3(36f, 27.4f, 0f), 1.3f, 1.3f, 18, 0.42f);
            void Strings(Vector3 from, float drop)
            {
                for (int k = 0; k < 7; k++) glass.Lathe(new[] { new Vector2(0.12f, 0.2f), new Vector2(0.52f, 0f), new Vector2(0.12f, -0.1f) }, 9, from + Vector3.down * (0.4f + (drop - 0.6f) * k / 6f), Quaternion.identity);
            }
            MeshKit.Child(t, "Lattice", s.Done("pylon"), frame, Vector3.zero, Vector3.zero);
            MeshKit.Child(t, "Glass", glass.Done("pylon glass"), painted, Vector3.zero, Vector3.zero);
            MeshKit.Child(t, "Piers", pier.Done("pylon piers"), concrete, Vector3.zero, Vector3.zero);
            MeshKit.Child(t, "Lamps", lit.Done("pylon lamps"), beacon, Vector3.zero, Vector3.zero);
            Aim(Stream(t, new Vector3(0f, 0f, Back + i * Bays)));
        }

        /// <summary>The landmark of the Span: the last pylon, twice the height of the others, broken at the waist and held up by its own lines.</summary>
        Transform LastPylon()
        {
            Transform on = Node("The Last Pylon", Vector3.zero);
            const int tones = 6;
            var tone = new Material[tones];
            for (int i = 0; i < tones; i++) { float u = i / (tones - 1f); tone[i] = Distant(t => Color.Lerp(Color.Lerp(t.Background, t.Fog, 0.25f), Color.Lerp(t.Rock, t.Accent, 0.55f), 0.03f + 0.8f * u * u)); }
            Material red = Distant(t => new Color(1f, 0.3f, 0.2f) * 1.4f), ridge = Distant(t => Color.Lerp(t.Fog, t.Background, 0.35f)), pale = Distant(t => Color.Lerp(t.Fog, t.Accent, 0.12f));
            var light = new Vector3(0.8f, 0.15f, -0.5f);
            Sculpt s = new Sculpt(), lines = new Sculpt(), lamps = new Sculpt();
            Vector3 waist = new Vector3(-6f, 32f, 0f), head = new Vector3(27f, 55f, 0f);
            for (int e = -1; e <= 1; e += 2) Lattice(s, new Vector3(-6f + e * 21f, -34f, 0f), waist + new Vector3(e * 3.4f, 0f, 0f), 3.2f, 1.6f, 11, 1.1f);
            for (int k = 0; k < 3; k++) { float y = -14f + 18f * k, w = Mathf.Lerp(16f, 4.6f, (y + 34f) / 66f); s.Beam(new Vector3(-6f - w, y, 0f), new Vector3(-6f + w, y, 0f), 1.2f); }
            // Above the break it lies over to the right, arms and all.
            Quaternion over = Quaternion.LookRotation(Vector3.forward, (head - waist).normalized);
            Vector3 Up(float x, float y) => waist + over * new Vector3(x, y, 0f);
            for (int e = -1; e <= 1; e += 2) for (int k = 0; k < 7; k++)
                {
                    float y0 = 1.5f + 6f * k, y1 = y0 + 6f, w0 = Mathf.Lerp(4f, 1f, k / 7f), w1 = Mathf.Lerp(4f, 1f, (k + 1) / 7f);
                    s.Beam(Up(e * w0, y0), Up(e * w1, y1), 1f).Beam(Up(e * w0, y0), Up(-e * w1, y1), 0.55f);
                }
            float[] arms = { 12f, 24f, 35f }, reach = { 21f, 17f, 12f };
            for (int k = 0; k < 3; k++)
                for (int e = -1; e <= 1; e += 2)
                {
                    s.Beam(Up(0f, arms[k]), Up(e * reach[k], arms[k] - 0.6f), 0.9f).Beam(Up(0f, arms[k] + 4f), Up(e * reach[k], arms[k] - 0.4f), 0.6f);
                    for (int j = 1; j < 4; j++) s.Beam(Up(e * reach[k] * j / 4f, arms[k]), Up(e * reach[k] * j / 4f, arms[k] + 4f * (1f - j / 4f)), 0.4f);
                    // What it still holds: long slack lines going off to either side, and one parted, hanging straight down.
                    Vector3 tip = Up(e * reach[k], arms[k] - 1f);
                    if (k == 1 && e > 0) { lines.Tube(new[] { tip, tip + new Vector3(0.6f, -14f, 0f), tip + new Vector3(-0.5f, -33f, 0f), tip + new Vector3(1.6f, -52f, 0f) }, new[] { 0.3f, 0.3f, 0.3f, 0.2f }, 5); continue; }
                    var p = new Vector3[11];
                    var r = new float[11];
                    var to = new Vector3(e * 135f, 30f + 9f * k, -14f);
                    for (int j = 0; j < 11; j++) { float u = j / 10f; p[j] = Vector3.Lerp(tip, to, u) + Vector3.down * (30f * 4f * u * (1f - u) * 0.7f); r[j] = 0.3f; }
                    lines.Tube(p, r, 5);
                }
            // Bent steel at the break.
            for (int k = 0; k < 9; k++) { float a = 0.7f * k; s.Beam(waist + new Vector3(3f * Mathf.Cos(a), 0f, 0f), waist + new Vector3(5.5f * Mathf.Cos(a) + 1.5f, 3f + 3f * Mathf.Sin(a * 1.7f), -1f), 0.6f); }
            lamps.Lump(Up(0f, 44f), Vector3.one * 1f, Quaternion.identity, 0f, 8, 5).Lump(new Vector3(-6f, 32f, -3f), Vector3.one * 0.8f, Quaternion.identity, 0f, 8, 5);
            Shaded(on, "Pylon", s.Done("last pylon"), tone, light);
            MeshKit.Child(on, "Lines", lines.Done("last lines"), tone[1], Vector3.zero, Vector3.zero);
            MeshKit.Child(on, "Lamps", lamps.Done("last lamps"), red, Vector3.zero, Vector3.zero);
            // Ranges behind it, each paler than the one before, and small pylons marching over them.
            for (int layer = 0; layer < 2; layer++)
            {
                var k = new MeshKit();
                const int n = 60;
                float Top(int i) { float u = i * 0.21f + layer * 4f; return -30f + 9f * layer + 13f * Mathf.Abs(Mathf.Sin(u)) + 6f * Mathf.Abs(Mathf.Sin(u * 2.7f)) + 3f * Hash(i, layer + 250); }
                for (int i = 0; i < n; i++) { float x0 = -180f + 6f * i, z = 12f + 8f * layer; k.Quad(new Vector3(x0, -70f, z), new Vector3(x0 + 6f, -70f, z), new Vector3(x0 + 6f, Top(i + 1), z), new Vector3(x0, Top(i), z), Vector3.back); }
                MeshKit.Child(on, "Range", k.Build("far range"), layer == 0 ? ridge : pale, Vector3.zero, Vector3.zero);
            }
            var small = new Sculpt();
            foreach (float x in new[] { -98f, -70f, -46f, 58f, 84f, 116f })
            {
                float h = 19f + 7f * Hash((int)x, 252), y = -22f;
                for (int e = -1; e <= 1; e += 2) small.Beam(new Vector3(x + e * 3.4f, y, 9f), new Vector3(x + e * 0.4f, y + h, 9f), 0.6f).Beam(new Vector3(x, y + h * 0.78f, 9f), new Vector3(x + e * 5.4f, y + h * 0.76f, 9f), 0.5f).Beam(new Vector3(x, y + h * 0.58f, 9f), new Vector3(x + e * 6.8f, y + h * 0.56f, 9f), 0.5f);
            }
            MeshKit.Child(on, "Far Pylons", small.Done("far pylons"), tone[1], Vector3.zero, Vector3.zero);
            dusk = Part(on, "Dusk", Look.HaloCard, ray, new Vector3(24f, 4f, 30f), Vector3.zero, new Vector3(230f, 90f, 1f)).GetComponent<MeshRenderer>();
            sheet = Part(on, "Sheet Lightning", Look.HaloCard, ray, new Vector3(-58f, 44f, 31f), Vector3.zero, new Vector3(150f, 100f, 1f)).GetComponent<MeshRenderer>();
            return on;
        }
    }
}
