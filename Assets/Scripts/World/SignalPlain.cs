using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// A plain given over to listening and calling (RSG-T254). Stage 52, the Array: white dishes in ranks to the horizon, each on
    /// its own mount, that all slew together to a new bearing and hold it; ahead lies the Bowl, a dish laid in a crater with its
    /// receiver slung from three pylons. Stage 64, the Mast Forest: banded transmitter masts held up by fans of stay cable, their
    /// lamps lighting row by row away from you toward the Great Mast. The third part is the Yard between them, where the power
    /// comes in: geodesic radomes, transformers and busbars, and a radome a hundred metres high standing open.
    /// </summary>
    public sealed class SignalPlain : Parted
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() => Biomes.Add<SignalPlain>(Scenery.SignalPlain, new Biome
        {
            Stars = true, FogStart = 42f, FogEnd = 178f, Natural = Kin.Hull, Beams = Kin.Truss, Open = true, Room = 34f,
            Round = new Surrounds.Place { Banks = 20, Thick = 0.16f, Size = 30f, Tint = 0.1f, From = 200f, To = 340f }
        });

        const float Land = -20f;
        const int Beats = 6;

        protected override int PartOf(int stage) => stage == 64 ? 1 : 0;
        protected override Variant[] Variants() => new[]
        {
            new Variant { Name = "The Ranks", Rows = Ranks, Air = RanksAir, Landmark = Bowl, Moves = Slew },
            new Variant { Name = "The Masts", Rows = Masts, Air = MastsAir, Landmark = GreatMast, Moves = Blink },
            new Variant { Name = "The Yard", Rows = Yard, Air = YardAir, Landmark = OpenDome, Moves = Hum }
        };

        Material white, seam, steel, dark, stone, paint, pale, lamp, streak, dust, gravel, boulder;
        readonly Material[] beat = new Material[Beats];
        Material[] tones, bright;

        protected override void Mix()
        {
            // Painted metal, kept up: one clean white, a greyer one along the joints, and rust where the bolts have wept.
            white = Solid(t => Color.Lerp(t.Rock, Color.white, 0.72f) * 0.6f, 0.08f);
            white.SetFloat("_Smoothness", 0.42f);
            seam = Solid(t => Color.Lerp(t.Rock, Color.white, 0.4f) * 0.36f, 0.06f);
            streak = Solid(t => Color.Lerp(Color.Lerp(t.Rock, Color.white, 0.5f) * 0.5f, new Color(0.36f, 0.15f, 0.06f), 0.62f), 0.06f);
            dust = Solid(t => Color.Lerp(t.Rock, t.Fog, 0.2f) * 0.44f, 0.06f, Surface.Rock, 84f);
            dust.SetFloat("_Relief", 0.35f);
            gravel = Solid(t => Color.Lerp(t.Rock, t.Fog, 0.35f) * 0.4f, 0.05f, Surface.Sand, 60f);
            gravel.SetFloat("_Relief", 0.3f);
            gravel.SetFloat("_Calm", 3f);
            boulder = Solid(t => Color.Lerp(t.Rock, t.Fog, 0.15f) * 0.5f, 0.06f, Surface.Rock, 31f);
            steel = Solid(t => Color.Lerp(t.Rock, t.Fog, 0.25f) * 0.46f, 0.08f, Surface.Plate, 5f);
            dark = Solid(t => Color.Lerp(t.Rock, t.Fog, 0.6f) * 0.34f, 0.06f, Surface.Plate, 4f);
            stone = Solid(t => Color.Lerp(t.Rock, Color.gray, 0.4f) * 0.44f, 0.06f);
            paint = Solid(t => Color.Lerp(t.Rock * 0.7f, new Color(0.62f, 0.07f, 0.05f), 0.75f) * 0.75f, 0.16f, Surface.Plate, 6f);
            pale = Solid(t => Color.Lerp(t.Rock, Color.white, 0.4f) * 0.42f, 0.12f, Surface.Plate, 6f);
            lamp = Shine(t => t.Accent * 1.5f);
            for (int i = 0; i < Beats; i++) beat[i] = Shine(t => t.Accent * 1.5f);
            tones = Tones(7, (t, u) => Color.Lerp(Color.Lerp(t.Background, t.Fog, 0.55f), Color.Lerp(t.Rock, Color.white, 0.5f), u * u * 0.8f));
            bright = Tones(3, (t, u) => t.Accent * (0.7f + 0.8f * u));
        }

        // ---------------------------------------------------------------- the ranks

        sealed class Dish { public Item It; public Transform Head; public float Late; }
        readonly List<Dish> dishes = new List<Dish>();
        // The bearings they are sent to, one after another: which way round and how high.
        static readonly Vector2[] Bearings = { new Vector2(-16f, 40f), new Vector2(22f, 52f), new Vector2(6f, 32f), new Vector2(-30f, 58f), new Vector2(12f, 44f) };
        const float Hold = 6.5f, Turn = 2.6f, Hub = 3.2f;

        /// <summary>A paraboloid on its backing: shell in panels, ribs and hoops behind, a feed on four legs. Built looking along -z.</summary>
        Made Reflector(float r)
        {
            var c = new Cast();
            const int around = 24, deep = 5;
            float Depth(float f) => -0.3f * r * f * f;
            Vector3 P(float a, float f, float back = 0f) => new Vector3(Mathf.Cos(a) * f * r, Mathf.Sin(a) * f * r, Depth(f) + back);
            for (int k = 0; k < around; k++)
            {
                float a = k * Tunnel.TwoPi / around, b = (k + 1) * Tunnel.TwoPi / around;
                for (int i = 0; i < deep; i++)
                {
                    float f = i / (float)deep, g = (i + 1f) / deep;
                    c[white].Face(P(a, f), P(b, f), P(b, g), P(a, g), Vector3.back);
                    // The joint between this ring of panels and the next.
                    if (i > 0) c[seam].Face(P(a, f, -0.03f), P(b, f, -0.03f), P(b, f + 0.014f, -0.03f), P(a, f + 0.014f, -0.03f), Vector3.back);
                    c[steel].Face(P(a, f, 0.12f), P(b, f, 0.12f), P(b, g, 0.12f), P(a, g, 0.12f), Vector3.forward);
                }
                c[steel].Beam(P(a, 1f, 0.05f), P(b, 1f, 0.05f), 0.24f);
                // The ribs behind press through as faint lines, every other one a true joint.
                float half = k % 2 == 0 ? 0.012f : 0.006f;
                for (int i = 1; i < deep; i++) { float f = i / (float)deep, g = (i + 1f) / deep; c[seam].Face(P(a - half / f, f, -0.03f), P(a + half / f, f, -0.03f), P(a + half / g, g, -0.03f), P(a - half / g, g, -0.03f), Vector3.back); }
                if (k % 2 == 0) c[dark].Beam(P(a, 0.2f, 0.9f), P(a, 0.98f, 0.25f), 0.2f).Beam(P(a, 0.55f, 0.15f), P(a, 0.4f, 1.1f), 0.14f);
                c[dark].Beam(P(a, 0.6f, 0.62f), P(b, 0.6f, 0.62f), 0.16f);
            }
            // Rust run down from the bolts, by its own weight, tapering out.
            Vector3 On(float x, float y) => new Vector3(x, y, Depth(Mathf.Sqrt(x * x + y * y) / r) - 0.05f);
            for (int i = 0; i < 13; i++)
            {
                float a = Tunnel.TwoPi * (i + Hash(i, 81)) / 13f, f = (1f + i % 4) / deep, x = Mathf.Cos(a) * f * r, y = Mathf.Sin(a) * f * r, w = 0.05f + 0.09f * Hash(i, 82), long01 = Mathf.Min(0.6f + 2f * Hash(i, 83), Mathf.Max(0f, y + Mathf.Sqrt(Mathf.Max(0f, 0.94f * r * r - x * x))));
                c[streak].Face(On(x - w, y), On(x + w, y), On(x + w * 0.7f, y - long01 * 0.5f), On(x - w * 0.7f, y - long01 * 0.5f), Vector3.back).Face(On(x - w * 0.7f, y - long01 * 0.5f), On(x + w * 0.7f, y - long01 * 0.5f), On(x, y - long01), On(x, y - long01), Vector3.back);
            }
            var focus = new Vector3(0f, 0f, -0.82f * r);
            for (int k = 0; k < 4; k++) c[steel].Beam(P(k * Tunnel.TwoPi / 4f + 0.39f, 0.72f), focus, 0.17f);
            c[steel].Lathe(new[] { new Vector2(0f, 0.5f), new Vector2(0.13f * r, 0.35f), new Vector2(0.15f * r, 0f), new Vector2(0.06f * r, -0.5f), new Vector2(0f, -0.5f) }, 10, focus, Quaternion.Euler(90f, 0f, 0f));
            c[white].Lathe(new[] { new Vector2(0.1f * r, 0f), new Vector2(0.08f * r, 0.1f * r), new Vector2(0.03f * r, 0.2f * r), new Vector2(0f, 0.2f * r) }, 10, Vector3.zero, Quaternion.Euler(-90f, 0f, 0f));
            c[dark].Box(new Vector3(0f, 0f, 1.6f), new Vector3(2.6f, 2.4f, 2.6f)).Box(new Vector3(0f, -1.4f, 2.6f), new Vector3(3.4f, 1f, 1.6f));
            c[steel].Tube(new[] { new Vector3(-2.6f, 0f, 1.6f), new Vector3(2.6f, 0f, 1.6f) }, new[] { 0.62f, 0.62f }, 10);
            return c.Done("reflector", white);
        }

        /// <summary>The mount: footing, cabin, azimuth ring and the yoke that carries the reflector's axle. Its axle is at the origin.</summary>
        Made Mount(float high)
        {
            var c = new Cast();
            float foot = -high;
            c[stone].Lathe(new[] { new Vector2(4.6f, foot - 0.5f), new Vector2(4.4f, foot + 0.6f), new Vector2(3.1f, foot + 0.9f), new Vector2(2.5f, -4.2f), new Vector2(2.9f, -3.7f), new Vector2(0f, -3.6f) }, 14, Vector3.zero, Quaternion.identity);
            c[steel].Lathe(new[] { new Vector2(2.6f, -3.7f), new Vector2(3.2f, -3.5f), new Vector2(3.2f, -3f), new Vector2(2.3f, -2.8f), new Vector2(0f, -2.8f) }, 16, Vector3.zero, Quaternion.identity);
            for (int s = -1; s <= 1; s += 2)
            {
                c[steel].Beam(new Vector3(s * 1.9f, -3f, 1.6f), new Vector3(s * 2.3f, 0.5f, 1.6f), 0.8f);
                c[dark].Beam(new Vector3(s * 1.9f, -3f, -0.4f), new Vector3(s * 2.2f, -0.2f, 1.4f), 0.4f);
            }
            for (int i = 0; i < 9; i++) c[dark].Beam(new Vector3(-0.35f, Mathf.Lerp(foot + 1f, -4.4f, i / 8f), -3.2f), new Vector3(0.35f, Mathf.Lerp(foot + 1f, -4.4f, i / 8f), -3.2f), 0.1f);
            c[stone].Box(new Vector3(5.6f, foot + 1.1f, 2f), new Vector3(3.4f, 3f, 4f));
            c[dark].Box(new Vector3(5.6f, foot + 2.7f, 2f), new Vector3(3.8f, 0.3f, 4.4f)).Box(new Vector3(5.6f, foot + 3.2f, 1.2f), new Vector3(1.2f, 0.7f, 1.2f));
            c[lamp].Box(new Vector3(5.6f, foot + 1.9f, -0.06f), new Vector3(1.4f, 0.24f, 0.12f));
            return c.Done("mount");
        }

        async void Ranks()
        {
            Made near = Reflector(7.6f), far = Reflector(10.5f), low = Mount(10f), tall = Mount(13f);
            await Slices.Breath;
            for (int side = -1; side <= 1; side += 2)
                for (int row = 0; row < 4; row++)
                {
                    int n = row == 0 ? 7 : 6;
                    for (int i = 0; i < n; i++)
                    {
                        bool big = row > 1;
                        float x = side * (27f + row * 24f + (row > 0 ? 3f * (Hash(i, row) - 0.5f) : 0f)), y = Land + (big ? 13f : 10f) + 2.2f * Mathf.Max(0, row - 1);
                        Item it = Stand(big ? tall : low, new Vector3(x, y, (i + (row % 2) * 0.5f + (side > 0 ? 0.25f : 0f)) * Span / n), side > 0 ? 0f : 180f);
                        Transform head = Joint(it.T, Vector3.zero);
                        Raised(big ? far : near, head);
                        // Half of the mounts were turned about, so their heads are turned back.
                        dishes.Add(new Dish { It = it, Head = head, Late = 0.9f * Hash(i * 7 + row, side + 3) });
                    }
                }
            Road(15.5f, 9);
        }

        /// <summary>The ground: dust lying in long swells with a few worn hollows in it, and stone showing only where the wind has cleared it.</summary>
        void Plain()
        {
            const int rows = 26, across = 40;
            Smooth(Loft("Plain", Span * 0.5f, rows, r =>
            {
                var p = new Vector2[across + 1];
                float u = r * Tunnel.TwoPi / rows;
                for (int i = 0; i <= across; i++)
                {
                    float k = i / (across * 0.5f) - 1f, x = 135f * Mathf.Pow(Mathf.Abs(k), 1.4f) * Mathf.Sign(k), out01 = Ease(10f, 34f, Mathf.Abs(x));
                    float swell = 0.9f * Mathf.Sin(u * 2f + x * 0.09f) + 0.5f * Mathf.Sin(u * 5f - x * 0.16f + 1f) + 0.25f * Mathf.Sin(u * 7f + x * 0.4f);
                    float hollow = Mathf.Max(0f, Mathf.Sin(u * 3f + x * 0.12f + 2f) * Mathf.Sin(u + x * 0.19f)) - 0.4f;
                    p[i] = new Vector2(x, Land - 0.5f + out01 * (0.6f * swell - 1.4f * Mathf.Max(0f, hollow)) + 15f * Ease(66f, 135f, Mathf.Abs(x)) * (0.7f + 0.3f * Mathf.Sin(u * 2f + x)));
                }
                return p;
            }, new[] { dust, gravel }, (r, e) => Mathf.Abs(e - across / 2) < 4 ? 1 : 0, 1f));
            for (int i = 0; i < 16; i++)
            {
                // Outcrops: a few big stones shouldering out together, and what has split off them.
                var c = new Cast();
                float x = (i % 2 * 2 - 1) * (16f + 34f * Hash(i, 85) * Hash(i, 86));
                for (int k = 0; k < 7; k++)
                {
                    float r = (k < 2 ? 1.6f : 0.6f) * (0.6f + Hash(i, k + 87)), a = k * 2.4f, off = k * 0.7f;
                    c[boulder].Lump(new Vector3(Mathf.Cos(a) * off, Land - 0.2f, Mathf.Sin(a) * off * 1.6f), new Vector3(r * 1.3f, r * 0.8f, r), Quaternion.Euler(20f * Hash(k, i), 360f * Hash(i, k + 95), 24f * Hash(k, i + 3)), 0.24f, 7, 5);
                }
                Stand(c.Done("outcrop"), new Vector3(x, 0f, (i + Hash(i, 103)) * Span / 16f));
            }
        }

        /// <summary>The transporter track between the ranks: two pairs of rails on sleepers, with a cable trench beside them.</summary>
        void Road(float off, int posts)
        {
            Plain();
            Loft("Track Bed", Span / 4f, 12, r =>
            {
                float d = 0.2f * (Hash(r, 3) - 0.5f);
                return new[] { new Vector2(-11f, Land - 0.6f), new Vector2(-8.4f + d, Land + 0.35f), new Vector2(8.4f - d, Land + 0.35f), new Vector2(11f, Land - 0.6f) };
            }, new[] { stone }, (r, e) => 0, 1f);
            Transform one = Node("Rails", Vector3.zero);
            const float period = Span / 40f;
            foreach (float x in new[] { -6f, -2.6f, 2.6f, 6f })
                Block(one, steel, new Vector3(x, Land + 0.72f, period * 0.5f), new Vector3(0.3f, 0.34f, period + 0.02f));
            for (int s = -1; s <= 1; s += 2) Block(one, dark, new Vector3(s * 4.3f, Land + 0.45f, period * 0.5f), new Vector3(5f, 0.26f, 0.8f));
            Block(one, dark, new Vector3(10.4f, Land + 0.1f, period * 0.5f), new Vector3(1.4f, 0.5f, period - 0.3f));
            Strew(one, period);
            var post = new Cast();
            post[steel].Beam(new Vector3(0f, Land, 0f), new Vector3(0f, Land + 3.2f, 0f), 0.22f).Box(new Vector3(0f, Land + 0.2f, 0f), new Vector3(0.8f, 0.4f, 0.8f));
            post[lamp].Box(new Vector3(0f, Land + 3.3f, 0f), new Vector3(0.36f, 0.3f, 0.36f));
            Made done = post.Done("track-lamp");
            for (int i = 0; i < posts * 2; i++) Stand(done, new Vector3(i % 2 == 0 ? off : -off, 0f, i * Span / (posts * 2f)));
        }

        void Slew(float dt, float speed)
        {
            foreach (Dish d in dishes)
            {
                // All sent together; each takes up its own slack first, and settles without a wobble.
                float at = Mathf.Max(0f, Clock - d.Late) / Hold;
                int k = (int)at;
                float u = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((at - k) * Hold / Turn));
                Vector2 b = Vector2.Lerp(Bearings[k % Bearings.Length], Bearings[(k + 1) % Bearings.Length], u);
                bool about = d.It.Pos.x < 0f;
                d.Head.localRotation = Quaternion.Euler(0f, (about ? 180f : 0f) + b.x, 0f) * Quaternion.Euler(b.y, 0f, 0f);
            }
        }

        void RanksAir()
        {
            for (int i = 0; i < 16; i++)
                Wisp(false, i, new Vector3((i % 2 * 2 - 1) * (20f + 40f * Hash(i, 60)), Land + 1.5f, i * Span / 16f), default, new Vector2(16f, 2.6f), 0.14f, t => Color.Lerp(t.Fog, t.Rock, 0.4f), 1.05f);
        }

        /// <summary>The Bowl: a crater lined with panels, tipped a little toward you, and the receiver hung over it from three pylons.</summary>
        Transform Bowl()
        {
            Transform end = Node("The Bowl", Vector3.zero);
            var sun = new Vector3(-0.5f, 0.75f, -0.45f);
            const float r = 44f;
            Quaternion lean = Quaternion.Euler(-27f, 0f, 0f);
            var mid = new Vector3(0f, -12f, 0f);
            var dish = new MeshKit();
            const int around = 40, deep = 9;
            Vector3 P(int k, int i) { float a = k * Tunnel.TwoPi / around, f = i / (float)deep; return mid + lean * new Vector3(Mathf.Cos(a) * r * f, 15f * f * f - 15f, Mathf.Sin(a) * r * f); }
            for (int k = 0; k < around; k++) for (int i = 0; i < deep; i++) dish.Quad(P(k, i), P(k + 1, i), P(k + 1, i + 1), P(k, i + 1), lean * Vector3.up);
            Relief(end, dish.Build("bowl"), tones, sun, -0.05f);
            // The crater's own rim of broken rock round it, and the maintenance road along the lip.
            var rim = new Sculpt();
            for (int k = 0; k < around; k++)
            {
                float a = k * Tunnel.TwoPi / around, size = 3.4f + 3.6f * Hash(k, 4);
                rim.Lump(mid + lean * new Vector3(Mathf.Cos(a) * (r + 3.4f), -2.6f, Mathf.Sin(a) * (r + 3.4f)), new Vector3(size * 1.3f, size * 0.7f, size), Quaternion.Euler(0f, k * 40f, 10f), 0.28f, 7, 5);
                rim.Beam(P(k, deep), P(k + 1, deep), 0.9f);
            }
            Relief(end, rim.Done("crater"), tones, sun, 0.34f);
            var iron = new Sculpt();
            var hung = new Vector3(0f, 26f, -4f);
            for (int k = 0; k < 3; k++)
            {
                float a = Mathf.PI * 0.5f + k * Tunnel.TwoPi / 3f;
                Vector3 foot = mid + lean * new Vector3(Mathf.Cos(a) * (r + 2f), -2f, Mathf.Sin(a) * (r + 2f)), head = new Vector3(foot.x, 41f, foot.z);
                Lattice(iron, iron, foot, head, 6.4f, 3.4f, 4, 9, 0.7f);
                Vector3 corner = hung + new Vector3(Mathf.Cos(a) * 8f, 0f, Mathf.Sin(a) * 8f), next = hung + new Vector3(Mathf.Cos(a + Tunnel.TwoPi / 3f) * 8f, 0f, Mathf.Sin(a + Tunnel.TwoPi / 3f) * 8f);
                for (int s = -1; s <= 1; s += 2) Hang(iron, head + Vector3.right * s, corner + Vector3.right * s * 0.8f, 2f, 0.2f);
                Hang(iron, head, foot + (foot - mid).normalized * 24f + Vector3.down * 4f, 1.4f, 0.2f);
                iron.Beam(corner, next, 1.1f).Beam(corner + Vector3.up * 3f, next + Vector3.up * 3f, 0.8f).Beam(corner, corner + Vector3.up * 3f, 0.8f).Beam(corner, next + Vector3.up * 3f, 0.6f).Beam(corner + Vector3.up * 3f, hung + Vector3.up * 5f, 0.6f);
                Relief(end, new Sculpt().Lump(head + Vector3.up * 1.2f, Vector3.one * 0.9f, Quaternion.identity, 0f, 8, 5).Done("pylon lamp"), bright, Vector3.up);
            }
            iron.Lathe(new[] { new Vector2(0f, 1.6f), new Vector2(4f, 0.8f), new Vector2(5f, -1.4f), new Vector2(4f, -4f), new Vector2(1.6f, -5.6f), new Vector2(0.6f, -9f), new Vector2(0f, -9f) }, 16, hung, Quaternion.identity);
            Relief(end, iron.Done("receiver"), tones, sun, 0.16f);
            Relief(end, new Sculpt().Lathe(new[] { new Vector2(5.2f, 0f), new Vector2(5.2f, -0.7f) }, 16, hung, Quaternion.identity).Done("receiver light"), bright, Vector3.back);
            return end;
        }

        // ---------------------------------------------------------------- the masts

        readonly List<KeyValuePair<Item, MeshRenderer>> lamps = new List<KeyValuePair<Item, MeshRenderer>>();

        /// <summary>A transmitter mast, its stays fanned to three blocks: drums and horns up it, all of them aimed down the lane.</summary>
        Made Mast(float tall, float wide, int kind)
        {
            var c = new Cast();
            var foot = new Vector3(0f, Land, 0f);
            Vector3 head = foot + Vector3.up * tall;
            Lattice(c[paint], c[pale], foot, head, wide, wide * 0.55f, 3, Mathf.RoundToInt(tall / 4.2f), 0.26f);
            c[steel].Tube(new[] { foot, head + Vector3.up * 5f }, new[] { 0.16f, 0.1f }, 5);       // the feeder up the middle, run on as a whip
            c[stone].Box(foot + Vector3.up * 0.5f, new Vector3(wide * 1.7f, 1.6f, wide * 1.7f)).Box(foot + new Vector3(wide * 1.7f, 1.2f, 1f), new Vector3(2.6f, 2.8f, 3.4f));
            c[dark].Box(foot + new Vector3(wide * 1.7f, 2.7f, 1f), new Vector3(3f, 0.24f, 3.8f));
            for (int k = 0; k < 3; k++)
            {
                float a = k * Tunnel.TwoPi / 3f + 0.35f, reach = tall * 0.42f;
                var block = new Vector3(Mathf.Cos(a) * reach, Land + 0.5f, Mathf.Sin(a) * Mathf.Min(reach, 9f));
                c[stone].Box(block, new Vector3(2.2f, 1.6f, 2.2f), Quaternion.Euler(0f, a * -57f, 0f));
                for (int i = 1; i <= 3; i++) Hang(c[dark], foot + Vector3.up * (tall * i * 0.32f), block + Vector3.up * 0.7f, 0.5f + 0.3f * i, 0.07f, 5, 3);
            }
            for (int i = 0; i < 4; i++)
            {
                // Horns and drums in pairs, pointed the way you are going.
                float y = tall * (0.42f + 0.15f * i), x = (i % 2 * 2 - 1) * wide * 0.62f;
                Vector3 at = foot + new Vector3(x, y, 0.4f);
                if ((i + kind) % 2 == 0)
                {
                    c[pale].Lathe(new[] { new Vector2(0f, 0f), new Vector2(1.15f, 0f), new Vector2(1.25f, 0.3f), new Vector2(1.25f, 1.3f), new Vector2(0f, 1.5f) }, 12, at, Quaternion.Euler(90f, 0f, 0f));
                    c[dark].Beam(at, new Vector3(0f, at.y, 0f), 0.2f);
                }
                else
                {
                    for (int s = 0; s < 3; s++) c[pale].Lathe(new[] { new Vector2(0.18f, -0.8f), new Vector2(0.26f, 0f), new Vector2(0.7f, 1.4f) }, 8, at + Vector3.up * (s * 1.5f), Quaternion.Euler(90f, 0f, 0f));
                    c[dark].Beam(at + Vector3.down * 0.6f, at + Vector3.up * 3.6f, 0.2f);
                }
            }
            // Platforms where the lamps are.
            for (int i = 1; i <= 2; i++) c[steel].Lathe(new[] { new Vector2(0f, 0f), new Vector2(wide * 0.62f, 0f), new Vector2(wide * 0.62f, 0.2f), new Vector2(0f, 0.2f) }, 9, foot + Vector3.up * (tall * 0.5f * i), Quaternion.identity);
            return c.Done("mast");
        }

        async void Masts()
        {
            var kinds = new[] { Mast(38f, 2.6f, 0), Mast(50f, 3.2f, 1), Mast(66f, 4f, 0) };
            float[] talls = { 38f, 50f, 66f };
            await Slices.Breath;
            Mesh bulb = new Sculpt().Lump(Vector3.zero, Vector3.one * 0.5f, Quaternion.identity, 0f, 6, 4).Done("mast lamp");
            await Slices.Breath;
            for (int side = -1; side <= 1; side += 2)
                for (int row = 0; row < 4; row++)
                {
                    int n = 9 - row;
                    for (int i = 0; i < n; i++)
                    {
                        int k = Mathf.Min(2, row / 2 + (Hash(i, row + side) > 0.6f ? 1 : 0));
                        float x = side * (31f + row * 17f + 5f * (Hash(i, row * 3 + side) - 0.5f));
                        Item it = Stand(kinds[k], new Vector3(x, 0.8f * row, (i + 0.5f * (row % 2) + 0.6f * Hash(i, row + 20)) * Span / n), side > 0 ? 0f : 180f);
                        // Those on the left were turned about: their horns have to be brought round again by a second look. Lamps don't mind.
                        for (int h = 1; h <= 2; h++)
                            lamps.Add(new KeyValuePair<Item, MeshRenderer>(it, Part(it.T, "Lamp", bulb, beat[(i + row) % Beats], new Vector3(0f, Land + talls[k] * 0.5f * h + 0.8f, 0f), Vector3.zero, Vector3.one * (1f + 0.3f * row)).GetComponent<MeshRenderer>()));
                    }
                }
            // Strung from head to head over the lane, high up, with drums on the lines.
            var line = new Cast();
            await Slices.Breath;
            for (int s = -1; s <= 1; s += 2) Hang(line[dark], new Vector3(-34f, 27f, s * 0.7f), new Vector3(34f, 27f, s * 0.7f), 3.4f, 0.09f, 12, 3);
            await Slices.Breath;
            for (int i = -4; i <= 4; i++) { float x = i * 6.6f, y = 27f - 3.4f * (1f - x * x / 1156f); line[steel].Beam(new Vector3(x, y, -0.8f), new Vector3(x, y, 0.8f), 0.16f); if (i % 2 == 0) line[pale].Lathe(new[] { new Vector2(0f, 0f), new Vector2(0.5f, -0.1f), new Vector2(0.34f, -1.3f), new Vector2(0f, -1.4f) }, 8, new Vector3(x, y, 0f), Quaternion.identity); }
            await Slices.Breath;
            Made strung = line.Done("strung line");
            await Slices.Breath;
            for (int i = 0; i < 6; i++) Stand(strung, new Vector3(0f, 0f, (i + 0.4f) * Span / 6f));
            Road(14.6f, 7);
        }

        void Blink(float dt, float speed)
        {
            Color on = Shown.Accent * 1.7f, off = Shown.Accent * 0.16f;
            foreach (var kv in lamps)
            {
                // A long wave of light away from you, down the lane, then dark.
                float u = Mathf.Repeat(Clock * 0.5f - kv.Key.Pos.z / 150f, 1f), k = Ease(0f, 0.05f, u) * (1f - Ease(0.16f, 0.42f, u));
                Look.Fade(kv.Value, Color.Lerp(off, on, k), Color.black, 0.999f);
            }
            if (beacon != null) Lit(beacon, Shown.Accent, 0.12f + 0.75f * Mathf.Pow(Mathf.Max(0f, Mathf.Sin(Clock * 1.57f)), 3f));
        }

        void MastsAir()
        {
            for (int i = 0; i < 22; i++)
                Wisp(false, i, new Vector3((i % 2 * 2 - 1) * (17f + 38f * Hash(i, 61)), Land + 2f + 4f * Hash(i, 62), i * Span / 22f), default, new Vector2(18f, 4f), 0.24f, t => Color.Lerp(t.Fog, t.Accent, 0.12f), 1.1f);
        }

        MeshRenderer beacon;

        /// <summary>The Great Mast: as tall as the sky is, ringed with aerials, its stays coming down on both sides of the view.</summary>
        Transform GreatMast()
        {
            Transform end = Node("The Great Mast", Vector3.zero);
            var sun = new Vector3(0.7f, 0.3f, -0.6f);
            var iron = new Sculpt();
            var foot = new Vector3(0f, -24f, 0f);
            var head = new Vector3(0f, 66f, 0f);
            Lattice(iron, iron, foot, head, 13f, 3f, 4, 16, 0.95f);
            iron.Tube(new[] { foot, head + Vector3.up * 14f }, new[] { 1.1f, 0.2f }, 6);
            for (int i = 0; i < 4; i++)
            {
                float y = 4f + i * 17f, r = 9.5f - i * 1.6f;
                for (int k = 0; k < 16; k++)
                {
                    float a = k * Tunnel.TwoPi / 16f, b = (k + 1) * Tunnel.TwoPi / 16f;
                    Vector3 p = new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r), q = new Vector3(Mathf.Cos(b) * r, y, Mathf.Sin(b) * r);
                    iron.Beam(p, q, 0.6f).Beam(p + Vector3.up * 3f, q + Vector3.up * 3f, 0.4f);
                    if (k % 2 == 0) iron.Beam(p, p + Vector3.up * 5.4f, 0.4f).Beam(p, new Vector3(0f, y - 2f, 0f), 0.35f);
                }
            }
            for (int s = -1; s <= 1; s += 2)
                for (int i = 0; i < 5; i++) Hang(iron, new Vector3(0f, 2f + i * 15f, 0f), new Vector3(s * (34f + i * 9f), -25f, -6f + i), 1.5f + i * 0.5f, 0.22f, 8, 3);
            // Lesser ones to either side, seen thinner through the haze.
            Relief(end, iron.Done("great mast"), tones, sun, 0.1f);
            var less = new Sculpt();
            for (int i = 0; i < 8; i++)
            {
                float x = (i % 2 * 2 - 1) * (20f + i * 9f + 5f * Hash(i, 9)), tall = 44f - 3f * i + 12f * Hash(i, 10);
                Lattice(less, less, new Vector3(x, -25f, 10f + i), new Vector3(x, -25f + tall, 10f + i), 3.6f, 1.6f, 3, 8, 0.5f);
                for (int s = -1; s <= 1; s += 2) Hang(less, new Vector3(x, -27f + tall, 10f + i), new Vector3(x + s * tall * 0.4f, -25f, 10f + i), 1f, 0.12f, 4, 3);
            }
            Relief(end, less.Done("lesser masts"), tones, sun, 0.3f);
            Relief(end, new Sculpt().Lump(head + Vector3.up * 1f, new Vector3(1.6f, 1.8f, 1.6f), Quaternion.identity, 0f, 8, 5).Done("beacon"), bright, Vector3.back);
            beacon = Flare(end, head + new Vector3(0f, 1f, -3f), new Vector3(44f, 44f, 1f));
            return end;
        }

        // ---------------------------------------------------------------- the yard

        /// <summary>A geodesic radome on its drum, ribs over the panels, a door and a lightning spike.</summary>
        Made Radome(float r)
        {
            var c = new Cast();
            var mid = new Vector3(0f, Land + 3f + r * 0.72f, 0f);
            const int around = 14, rows = 8;
            c[white].Lump(mid, Vector3.one * r, Quaternion.identity, 0f, around, rows);
            Vector3 P(int i, int k) { float a = i * Mathf.PI / rows, b = (k + (i % 2) * 0.5f) * Tunnel.TwoPi / around; return mid + new Vector3(Mathf.Sin(a) * Mathf.Cos(b), Mathf.Cos(a), Mathf.Sin(a) * Mathf.Sin(b)) * (r * 1.004f); }
            for (int i = 1; i < 6; i++)
                for (int k = 0; k < around; k++)
                {
                    c[seam].Beam(P(i, k), P(i, k + 1), 0.13f);
                    c[seam].Beam(P(i, k), P(i + 1, i % 2 == 0 ? k : k + 1), 0.13f).Beam(P(i, k), P(i + 1, i % 2 == 0 ? k - 1 : k), 0.13f);
                }
            float w = r * 0.74f;
            c[stone].Lathe(new[] { new Vector2(w + 1f, Land - 0.4f), new Vector2(w + 0.8f, Land + 0.8f), new Vector2(w, Land + 1f), new Vector2(w, Land + 3.6f) }, 18, Vector3.zero, Quaternion.identity);
            c[dark].Lathe(new[] { new Vector2(w + 0.35f, Land + 3.1f), new Vector2(w + 0.45f, Land + 3.4f), new Vector2(w + 0.1f, Land + 3.8f) }, 18, Vector3.zero, Quaternion.identity).Box(new Vector3(-w, Land + 1.8f, 0f), new Vector3(0.5f, 2.4f, 1.8f));
            c[lamp].Box(new Vector3(-w - 0.3f, Land + 3.3f, 0f), new Vector3(0.14f, 0.2f, 1.6f));
            c[steel].Tube(new[] { mid + Vector3.up * r, mid + Vector3.up * (r + 3f) }, new[] { 0.14f, 0f }, 5);
            return c.Done("radome");
        }

        static void Insulator(Sculpt s, Vector3 foot, float tall, float r)
        {
            int n = Mathf.RoundToInt(tall / 0.5f);
            var line = new Vector2[n * 2 + 2];
            line[0] = new Vector2(r * 0.6f, 0f);
            for (int i = 0; i < n; i++) { line[1 + i * 2] = new Vector2(r, (i + 0.3f) * tall / n); line[2 + i * 2] = new Vector2(r * 0.5f, (i + 0.8f) * tall / n); }
            line[n * 2 + 1] = new Vector2(0f, tall);
            s.Lathe(line, 8, foot, Quaternion.identity);
        }

        /// <summary>A transformer in its bund: tank, radiator banks, conservator, three bushings and the bus over them.</summary>
        Made Transformer()
        {
            var c = new Cast();
            c[stone].Box(new Vector3(0f, Land + 0.3f, 0f), new Vector3(11f, 1.4f, 13f));
            c[steel].Box(new Vector3(0f, Land + 3.6f, 0f), new Vector3(5f, 5.2f, 8f)).Box(new Vector3(0f, Land + 6.4f, 0f), new Vector3(5.5f, 0.4f, 8.5f));
            for (int i = 0; i < 5; i++) c[dark].Box(new Vector3(0f, Land + 3.6f, -3.4f + i * 1.7f), new Vector3(5.3f, 5f, 0.24f));
            for (int s = -1; s <= 1; s += 2)
                for (int i = 0; i < 9; i++) c[pale].Box(new Vector3(s * 3.7f, Land + 3.4f, -3.4f + i * 0.85f), new Vector3(1.7f, 4f, 0.2f));
            c[steel].Tube(new[] { new Vector3(1.2f, Land + 8.2f, -3.6f), new Vector3(1.2f, Land + 8.2f, 3.6f) }, new[] { 0.85f, 0.85f }, 10);
            for (int i = 0; i < 3; i++)
            {
                var at = new Vector3(-1.3f, Land + 6.6f, -2.6f + i * 2.6f);
                Insulator(c[paint], at, 3.4f, 0.55f);
                c[steel].Beam(at + Vector3.up * 3.4f, at + new Vector3(0f, 7.4f, 0f), 0.12f);
            }
            c[steel].Tube(new[] { new Vector3(-1.3f, Land + 14f, -8f), new Vector3(-1.3f, Land + 14f, 8f) }, new[] { 0.2f, 0.2f }, 6);
            for (int e = -1; e <= 1; e += 2) { Lattice(c[steel], c[steel], new Vector3(-1.3f, Land, e * 7.4f), new Vector3(-1.3f, Land + 11.4f, e * 7.4f), 1.4f, 0.9f, 4, 5, 0.18f); Insulator(c[paint], new Vector3(-1.3f, Land + 11.4f, e * 7.4f), 2.5f, 0.42f); }
            c[lamp].Box(new Vector3(-2.6f, Land + 5.4f, -3.8f), new Vector3(0.12f, 0.24f, 0.8f));
            return c.Done("transformer");
        }

        /// <summary>A portal the lines come over on: two lattice legs, a lattice beam high above the lane, strings of insulators under it.</summary>
        Made Portal()
        {
            var c = new Cast();
            for (int s = -1; s <= 1; s += 2) Lattice(c[steel], c[steel], new Vector3(s * 27f, Land, 0f), new Vector3(s * 21f, 25f, 0f), 4.2f, 2f, 4, 9, 0.32f);
            Lattice(c[steel], c[steel], new Vector3(-29f, 25.6f, 0f), new Vector3(29f, 25.6f, 0f), 2.4f, 2.4f, 4, 16, 0.26f);
            for (int i = 0; i < 4; i++) { float x = -18f + i * 12f; Insulator(c[paint], new Vector3(x, 20.6f, 0f), 3.6f, 0.5f); c[dark].Box(new Vector3(x, 20.4f, 0f), new Vector3(0.6f, 0.3f, 1.2f)); }
            c[lamp].Box(new Vector3(-21f, 27.4f, 0f), Vector3.one * 0.5f).Box(new Vector3(21f, 27.4f, 0f), Vector3.one * 0.5f);
            return c.Done("portal");
        }

        async void Yard()
        {
            Made small = Radome(8f), large = Radome(14f), box = Transformer(), gate = Portal();
            for (int side = -1; side <= 1; side += 2)
            {
                await Slices.Breath;
                float yaw = side > 0 ? 0f : 180f;
                for (int i = 0; i < 5; i++) Stand(small, new Vector3(side * 31f, 0f, (i + (side > 0 ? 0.1f : 0.55f)) * Span / 5f), yaw);
                for (int i = 0; i < 5; i++) Stand(box, new Vector3(side * 25f, 0f, (i + (side > 0 ? 0.6f : 0.05f)) * Span / 5f), yaw);
                for (int i = 0; i < 5; i++) Stand(large, new Vector3(side * 62f, 1f, (i + 0.3f * side + 0.5f) * Span / 5f), yaw);
                for (int i = 0; i < 6; i++) Stand(box, new Vector3(side * 45f, 0.5f, (i + 0.4f) * Span / 6f), yaw + 180f);
            }
            const int gates = 5;
            await Slices.Breath;
            for (int i = 0; i < gates; i++) Stand(gate, new Vector3(0f, 0f, i * Span / gates));
            // The lines between the portals, laid along the rail so they join up.
            Transform lines = Node("Lines", Vector3.zero);
            var s = new Sculpt();
            await Slices.Breath;
            for (int i = 0; i < 4; i++) Hang(s, new Vector3(-18f + i * 12f, 20.3f, 0f), new Vector3(-18f + i * 12f, 20.3f, Span / gates), 2.2f, 0.1f, 12, 4);
            await Slices.Breath;
            MeshKit.Child(lines, "Lines", s.Done("lines"), dark, Vector3.zero, Vector3.zero);
            await Slices.Breath;
            Strew(lines, Span / gates);
            Road(15f, 8);
        }

        async void YardAir()
        {
            for (int i = 0; i < 10; i++)
                Wisp(true, i, new Vector3((i % 2 * 2 - 1) * 22f, Land + 2f, (i + 0.5f) * Span / 10f), new Vector3(90f, 0f, 0f), new Vector2(17f, 17f), 0.2f, t => t.Accent);
            await Slices.Breath;
            for (int i = 0; i < 12; i++)
                Wisp(false, i, new Vector3((i % 2 * 2 - 1) * (18f + 24f * Hash(i, 63)), Land + 1.4f, i * Span / 12f), default, new Vector2(14f, 2.4f), 0.16f, t => Color.Lerp(t.Fog, t.Accent, 0.08f), 1.05f);
        }

        void Hum(float dt, float speed) { if (heart != null) Lit(heart, Shown.Accent, 0.34f + 0.05f * Mathf.Sin(Clock * 0.9f)); }
        MeshRenderer heart;

        /// <summary>The great radome with its leaves run back, and the dish inside it looking out.</summary>
        Transform OpenDome()
        {
            Transform end = Node("The Open Dome", Vector3.zero);
            var sun = new Vector3(-0.6f, 0.6f, -0.5f);
            var mid = new Vector3(0f, -2f, 0f);
            const float r = 34f;
            const int around = 36, rows = 14;
            var outside = new MeshKit();
            var inside = new MeshKit();
            var ribs = new Sculpt();
            Vector3 P(int i, int k, float f = 1f) { float a = i * Mathf.PI / rows * 0.62f, b = -Mathf.PI * 0.5f + k * Tunnel.TwoPi / around; return mid + new Vector3(Mathf.Sin(a) * Mathf.Cos(b), Mathf.Cos(a), Mathf.Sin(a) * Mathf.Sin(b)) * (r * f); }
            for (int k = 0; k < around; k++)
            {
                int off = Mathf.Min(k, around - k);                     // how far round from the side toward you
                for (int i = 0; i < rows; i++)
                {
                    if (off + (k >= around / 2 ? -1 : 0) < 6 && i > 1) continue;
                    Vector3 o = P(i, k) - mid + P(i + 1, k + 1) - mid;
                    outside.Quad(P(i, k), P(i, k + 1), P(i + 1, k + 1), P(i + 1, k), o);
                    inside.Quad(P(i, k, 0.97f), P(i, k + 1, 0.97f), P(i + 1, k + 1, 0.97f), P(i + 1, k, 0.97f), -o);
                }
                if (k % 3 == 0 && (off >= 6)) for (int i = 0; i < rows; i++) ribs.Beam(P(i, k, 1.01f), P(i + 1, k, 1.01f), 0.9f);
            }
            foreach (int k in new[] { 6, around - 6 }) for (int i = 1; i < rows; i++) ribs.Beam(P(i, k, 1f), P(i + 1, k, 1f), 2.2f);
            ribs.Lathe(new[] { new Vector2(r + 3f, -23f), new Vector2(r + 2f, -14.5f), new Vector2(r - 1f, -13.5f), new Vector2(r - 3f, -13.5f) }, 36, Vector3.zero, Quaternion.identity);
            Relief(end, outside.Build("dome"), tones, sun, 0.02f);
            Relief(end, inside.Build("dome lining"), tones, sun, 0.44f);
            Relief(end, ribs.Done("dome ribs"), tones, sun, 0.22f);
            // The dish on its yoke, turned a little aside so that its depth shows.
            Quaternion look = Quaternion.Euler(28f, 16f, 0f);
            var at = new Vector3(0f, 0f, 2f);
            var dish = new MeshKit();
            const float wide = 16.5f;
            Vector3 D(int k, int i, float back = 0f) { float a = k * Tunnel.TwoPi / 32f, f = i / 6f; return at + look * new Vector3(Mathf.Cos(a) * wide * f, Mathf.Sin(a) * wide * f, -5.4f * f * f + back); }
            for (int k = 0; k < 32; k++) for (int i = 0; i < 6; i++) dish.Quad(D(k, i), D(k + 1, i), D(k + 1, i + 1), D(k, i + 1), look * Vector3.back);
            Relief(end, dish.Build("great dish"), tones, new Vector3(-0.7f, 0.5f, -0.6f), -0.08f);
            var frame = new Sculpt();
            Vector3 focus = at + look * new Vector3(0f, 0f, -15f);
            for (int k = 0; k < 32; k++) frame.Beam(D(k, 6), D(k + 1, 6), 0.7f);
            for (int k = 0; k < 4; k++) frame.Beam(D(4 + k * 8, 4), focus, 0.6f);
            frame.Lump(focus, new Vector3(1.9f, 1.9f, 1.4f), look, 0f, 10, 6);
            for (int s = -1; s <= 1; s += 2) frame.Beam(at + new Vector3(s * 12f, -16f, 6f), at + new Vector3(s * 5f, 0f, 5f), 3f);
            Relief(end, frame.Done("great dish frame"), tones, sun, 0.2f);
            heart = Flare(end, at + new Vector3(0f, -9f, 6f), new Vector3(52f, 34f, 1f));
            return end;
        }
    }
}
