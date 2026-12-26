using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Stage 60's three districts (RSG-T253). The Choir is the chamber itself. Behind its carved screen is the Pipe Loft, where the
    /// voice is made: a dim timber hall crowded with ranks of standing pipes, light falling through the dust between them, and the
    /// Great Case over the far end. One of the horns lets out through its own throat on to the Array: the roof of the halls, open
    /// to the stars, dishes on their mounts all turned one way, to the Captive Star in its cage.
    /// </summary>
    public sealed partial class TransmitterNave
    {
        District[] Course() => Settle(
            new District
            {
                Name = "The Choir", From = 0f,
                Build = Chamber, Mark = Mouth
            },
            new District
            {
                Name = "The Pipe Loft", From = 0.3f, Closed = true,
                Look = t =>
                {
                    t.Rock = Color.Lerp(t.Rock, new Color(0.5f, 0.4f, 0.36f), 0.6f); t.Accent = new Color(1f, 0.76f, 0.44f);
                    t.Fog = new Color(0.1f, 0.062f, 0.06f); t.Background = new Color(0.04f, 0.024f, 0.028f);
                    t.FogStart = 30f; t.FogEnd = 152f;
                },
                Air = new Surrounds.Place { Banks = 16, Thick = 0.18f, Size = 22f, Tint = 0.16f },
                Gate = ChoirScreen, Build = PipeLoft, Mark = GreatCase
            },
            new District
            {
                Name = "The Array", From = 0.62f, Up = -4f,
                Look = t =>
                {
                    t.Rock = Color.Lerp(t.Rock, new Color(0.42f, 0.45f, 0.56f), 0.7f); t.Accent = new Color(1f, 0.62f, 0.26f);
                    t.Fog = new Color(0.036f, 0.034f, 0.058f); t.Background = new Color(0.01f, 0.01f, 0.022f);
                    t.FogStart = 48f; t.FogEnd = 190f;
                },
                Air = new Surrounds.Place { Banks = 8, Thick = 0.1f, Size = 30f, Tint = 0.2f, From = 200f, To = 340f },
                Gate = HornThroat, Build = Array, Mark = CaptiveStarRise
            });

        sealed class Tracking { public Item It; public Transform T; public Quaternion Rest; public float Seed; }
        readonly List<Tracking> dishes = new List<Tracking>();
        MeshRenderer caseLight, caseGlow, corona, coronaWide, starGround;
        readonly Transform[] hoops = new Transform[4];
        Material tin, chest, plating, panel;
        static readonly Quaternion Along = Quaternion.Euler(90f, 0f, 0f);

        void Mass(Transform on, Mesh[] tones, params Material[] mats) { for (int i = 0; i < tones.Length; i++) if (tones[i] != null) MeshKit.Child(on, "Mass", tones[i], mats[i], Vector3.zero, Vector3.zero); }
        static Vector3 Pole(float r, float a, float z) => new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, z);

        Material surface;

        void Beyond(float beat)
        {
            float loft = Sight(now.Run[1]), roof = Sight(now.Run[2]), speak = Mathf.Exp(-beat * 2.2f);
            Color warm = Flame(now.Run[1].Seen), star = now.Run[2].Seen.Accent;
            Look.Fade(caseLight, warm * ((0.16f + 0.14f * speak) * loft), Color.black, 0.999f);
            Look.Fade(caseGlow, warm * ((0.3f + 0.5f * speak) * loft), Color.black, 0.999f);
            surface.SetColor("_Lane", Color.Lerp(star, new Color(0.7f, 0.14f, 0.02f), 0.82f) * 0.55f);
            surface.SetColor("_Grain", Color.Lerp(star, new Color(1f, 0.46f, 0.1f), 0.6f) * 0.8f);
            surface.SetColor("_Hot", Color.Lerp(star, Color.white, 0.4f) * 0.95f);
            surface.SetColor("_Blaze", Color.Lerp(star, new Color(1f, 0.8f, 0.5f), 0.5f) * 1.6f);
            surface.SetFloat("_Shown", roof);
            Look.Fade(corona, star * ((0.75f + 0.05f * Mathf.Sin(Clock * 1.3f)) * roof), Color.black, 0.999f);
            Look.Fade(coronaWide, star * (0.24f * roof), Color.black, 0.999f);
            Look.Fade(starGround, star * (0.36f * roof), Color.black, 0.999f);
            for (int i = 0; i < hoops.Length; i++) hoops[i].localRotation = Quaternion.Euler(0f, 0f, 24f + i * 41f) * Quaternion.Euler(62f + 9f * i, 0f, 0f) * Quaternion.Euler(0f, 0f, Clock * (i % 2 == 0 ? 3f : -2.4f));
            foreach (Tracking d in dishes) d.T.localRotation = d.Rest * Quaternion.Euler(2.4f * Mathf.Sin(Clock * 0.31f + d.Seed), 3f * Mathf.Sin(Clock * 0.23f + d.Seed * 2f), 0f);
        }

        // ---------------------------------------------------------------- the choir's screen

        async void ChoirScreen()
        {
            Transform g = Node("Choir Screen", Vector3.zero);
            await Slices.Breath;
            Mass(g, Bore((a, u) => 15.2f + 0.8f * Mathf.Abs(Mathf.Sin(a * 6f)), a => 95f, -9f, 9f, 72, 0.3f, 3, (a, r, face) => face == 0 ? 2 : r < 22f ? 1 : 0), sawn, timber, slabs);
            var ring = new Sculpt();
            var iron2 = new Sculpt();
            var gilt = new Sculpt();
            var lights = new Sculpt();
            // A rose with its middle left out: mouldings, twelve lobes and the wheel of tracery round them.
            ring.Lathe(new[] { new Vector2(16.6f, 1f), new Vector2(15.4f, -0.4f), new Vector2(15.8f, -1.8f), new Vector2(17.4f, -2.2f), new Vector2(17.8f, 0f) }, 72, new Vector3(0f, 0f, -9.6f), Along);
            await Slices.Breath;
            for (int k = 0; k < 3; k++) { float r = 21f + 9f * k; iron2.Lathe(new[] { new Vector2(r, 0.8f), new Vector2(r, -0.9f), new Vector2(r + 1f, -1.3f), new Vector2(r + 1.4f, 0.8f) }, 72, new Vector3(0f, 0f, -10f), Along); }
            for (int k = 0; k < 24; k++)
            {
                await Slices.Breath;
                float a = k * Tunnel.TwoPi / 24f;
                iron2.Beam(Pole(17.6f, a, -10.6f), Pole(39f, a, -10.6f), 0.8f);
                gilt.Lathe(new[] { new Vector2(0f, -1f), new Vector2(0.8f, -0.7f), new Vector2(1.1f, 0f) }, 10, Pole(21.6f, a, -11.4f), Along);
                float b = a + Tunnel.TwoPi / 48f;
                for (int j = 0; j < 10; j++)
                {
                    // Cusped rings in each panel.
                    float p = j * Tunnel.TwoPi / 10f, q = (j + 1f) * Tunnel.TwoPi / 10f;
                    iron2.Beam(Pole(26f, b, -10.4f) + Pole(2.5f, p, 0f), Pole(26f, b, -10.4f) + Pole(2.5f, q, 0f), 0.42f);
                    if (k % 2 == 0) iron2.Beam(Pole(35f, a + Tunnel.TwoPi / 24f, -10.4f) + Pole(3f, p, 0f), Pole(35f, a + Tunnel.TwoPi / 24f, -10.4f) + Pole(3f, q, 0f), 0.42f);
                }
                if (k % 2 == 1) lights.Lathe(new[] { new Vector2(0f, -0.7f), new Vector2(0.4f, 0f), new Vector2(0f, 0.6f) }, 8, Pole(19.6f, a, -12f), Quaternion.identity);
            }
            await Slices.Breath;
            for (int s = -1; s <= 1; s += 2)
                for (int k = 0; k < 3; k++) ring.Box(new Vector3(s * (42f + k * 9f), 0f, -11f), new Vector3(3.4f, 90f, 4f)).Box(new Vector3(s * (42f + k * 9f), 10f, -12f), new Vector3(4.6f, 2f, 5f));
            Put(g, "Mouldings", ring, sawn); Put(g, "Tracery", iron2, iron); Put(g, "Bosses", gilt, brass); Put(g, "Screen Lamps", lights, flame);
            await Slices.Breath;
            Portal(g);
        }

        // ---------------------------------------------------------------- the Pipe Loft

        async void PipeLoft()
        {
            Palette();
            tin = Finish.On(Solid(t => Color.Lerp(t.Rock, new Color(0.62f, 0.6f, 0.58f), 0.6f) * 0.46f, 0.12f, Surface.Plate, 7f), Finish.Kind.Steel, 0.75f);
            chest = Finish.On(Solid(t => Color.Lerp(t.Rock, new Color(0.24f, 0.11f, 0.06f), 0.8f) * 0.42f, 0.1f, Surface.Plate, 11f), Finish.Kind.Wood, 0.3f);
            Vector2[] boards = { new Vector2(-46f, Floor), new Vector2(-15.4f, Floor), new Vector2(-15f, Floor + 0.4f), new Vector2(-13.8f, Floor + 0.4f), new Vector2(-13.4f, Floor), new Vector2(13.4f, Floor), new Vector2(13.8f, Floor + 0.4f), new Vector2(15f, Floor + 0.4f), new Vector2(15.4f, Floor), new Vector2(46f, Floor) };
            await Slices.Breath;
            Loft("Loft Floor", Period, Rows / 2, r => boards, new[] { chest, brass }, (r, e) => e == 2 || e == 6 ? 1 : 0, 1f);
            Vector2[] wall = { new Vector2(46f, Floor), new Vector2(45.2f, Floor + 0.4f), new Vector2(45.2f, -13f), new Vector2(46f, -12.4f), new Vector2(46f, 6f), new Vector2(44.8f, 6.6f), new Vector2(44.8f, 8f), new Vector2(46f, 8.6f), new Vector2(46f, 29f), new Vector2(0f, 52f) };
            for (int s = -1; s <= 1; s += 2)
            {
                await Slices.Breath;
                float side = s;
                Vector2[] mine = System.Array.ConvertAll(wall, p => new Vector2(p.x * side, p.y));
                Loft("Panelled Wall", Period, Rows / 2, r => mine, new[] { timber, chest, iron }, (r, e) => e == 8 ? 1 : e == 5 ? 2 : r % 5 == 0 ? 1 : 0, side);
            }
            // Hammer beams: posts down the walls, brackets out from them, braces up to a collar under the ridge.
            Transform d = Node("Hammer Beams", Vector3.zero);
            var beams = new Sculpt();
            var straps = new Sculpt();
            for (int b = 0; b < 5; b++)
            {
                await Slices.Breath;
                float z = (b + 0.5f) * Period / 5f;
                for (int s = -1; s <= 1; s += 2)
                {
                    Vector3 V(float x, float y) => new Vector3(s * x, y, z);
                    beams.Box(V(44.6f, 5f), new Vector3(1.8f, 48f, 2f)).Beam(V(45f, 25f), V(28f, 25f), 1.6f).Beam(V(44f, 13f), V(36f, 21f), 1.1f).Beam(V(36f, 21f), V(29f, 24.4f), 1.1f);
                    beams.Beam(V(29f, 25f), V(29f, 37f), 1.4f).Beam(V(45f, 29f), V(0f, 51f), 1.5f).Beam(V(29f, 31f), V(22f, 38f), 1f).Beam(V(22f, 38f), V(11f, 41f), 1f);
                    straps.Box(V(28.4f, 25f), new Vector3(1.6f, 2.2f, 2.2f)).Box(V(44.4f, 25f), new Vector3(2.2f, 2.4f, 2.4f)).Lathe(new[] { new Vector2(0f, -3f), new Vector2(0.7f, -2f), new Vector2(0.4f, -1f), new Vector2(0.9f, 0f) }, 10, V(28.6f, 24.2f), Quaternion.identity);
                }
                beams.Beam(new Vector3(-20f, 40.6f, z), new Vector3(20f, 40.6f, z), 1.5f);
            }
            // Trackers: rods and rollers that run from the keys to every pipe, in sheets along both sides of the way.
            await Slices.Breath;
            for (int s = -1; s <= 1; s += 2)
                for (int k = 0; k < 9; k++) beams.Beam(new Vector3(s * (14f + k * 0.14f), Floor + 0.8f + k * 0.28f, 0f), new Vector3(s * (14f + k * 0.14f), Floor + 0.8f + k * 0.28f, Period), 0.12f);
            await Slices.Breath;
            for (int k = 0; k < 22; k++) for (int s = -1; s <= 1; s += 2) straps.Beam(new Vector3(s * 13.9f, Floor + 0.4f, k * 5f), new Vector3(s * 15.2f, Floor + 3.4f, k * 5f), 0.2f);
            Put(d, "Timbers", beams, timber); Put(d, "Straps", straps, brass);
            await Slices.Breath;
            Strew(d, Period);
            await Slices.Breath;
            for (int i = 0; i < 20; i++) Rank(i);
            await Slices.Breath;
            for (int i = 0; i < 8; i++) Trumpets(i);
            for (int i = 0; i < 8; i++)
            {
                await Slices.Breath;
                Transform t = Node("Loft Lamp", Vector3.zero);
                float x = (i % 2 * 2f - 1f) * (15f + 4f * Hash(i, 150));
                Hang(Stand(t, (i + 0.8f) * Span / 8f), GreatLamp(t, new Vector3(x, 41f, 0f), 41f - (17f + 4f * Hash(i, 151)), 1.5f));
            }
            for (int i = 0; i < 12; i++)
            {
                await Slices.Breath;
                // Light through the louvres of the roof, solid with dust.
                float side = i % 2 * 2f - 1f, x = side * (6f + 14f * Hash(i, 152));
                Transform t = Node("Dusty Light", Vector3.zero);
                MeshRenderer shaft = Part(t, "Light", Look.HaloCard, ray, new Vector3(x, 8f, 0f), new Vector3(0f, 0f, side * 13f), new Vector3(6.5f, 74f, 1f)).GetComponent<MeshRenderer>();
                Hang(Stand(t, (i + 0.4f) * Span / 12f), new Hung { Halo = shaft, Glow = 0.2f });
                MeshRenderer motes = Part(t, "Dust", Modelled.Cards("dust", 34, k => Matrix4x4.TRS(new Vector3(x, 8f, 0f) + Quaternion.Euler(0f, 0f, side * 13f) * new Vector3(4.4f * (Hash(k, 153 + i) - 0.5f), 50f * (Hash(k, 154 + i) - 0.5f), 0f) + Vector3.back * 6f * Hash(k, 155), Quaternion.identity, Vector3.one * 0.2f)), ray, Vector3.zero, Vector3.zero, Vector3.one).GetComponent<MeshRenderer>();
                Hang(Items[Items.Count - 1], new Hung { Halo = motes, Glow = 0.7f });
            }
        }

        /// <summary>One organ pipe standing at a foot: a cone up to the mouth, the mouth cut and lipped, and the long body over it.</summary>
        static void Pipe(Sculpt body, Sculpt dark, Vector3 foot, float r, float tall, float face, bool wood)
        {
            float toe = r * 2.4f;
            var way = new Vector3(Mathf.Sin(face), 0f, Mathf.Cos(face));
            Quaternion q = Quaternion.LookRotation(way, Vector3.up);
            if (wood)
            {
                body.Box(foot + Vector3.up * (toe + tall) * 0.5f, new Vector3(r * 1.8f, tall + toe * 0.6f, r * 2.1f), q);
                for (int k = 0; k < 3; k++) dark.Box(foot + Vector3.up * (toe * 0.8f + tall * (0.3f + 0.3f * k)), new Vector3(r * 1.96f, r * 0.24f, r * 2.26f), q);
            }
            else body.Lathe(new[] { new Vector2(r * 0.2f, 0f), new Vector2(r * 0.98f, toe), new Vector2(r, toe + 0.02f), new Vector2(r, toe + tall), new Vector2(r * 0.86f, toe + tall), new Vector2(r * 0.8f, toe + tall - r) }, 14, foot, Quaternion.identity);
            dark.Box(foot + Vector3.up * (toe + r * 0.5f) + way * r * 0.94f, new Vector3(r * 1.25f, r * 0.62f, r * 0.3f), q);
            body.Box(foot + Vector3.up * (toe + r * 1.1f) + way * r * 0.98f, new Vector3(r * 1.36f, r * 0.7f, r * 0.14f), q * Quaternion.Euler(9f, 0f, 0f)).Box(foot + Vector3.up * (toe - r * 0.1f) + way * r * 0.95f, new Vector3(r * 1.36f, r * 0.5f, r * 0.16f), q);
        }

        /// <summary>A rank on its wind chest: great pipes at the back, small ones to the front, rising and falling in a line.</summary>
        void Rank(int i)
        {
            float side = i % 2 * 2f - 1f, inward = -side * Mathf.PI * 0.5f - side * 0.6f, near = 17f + 5f * Hash(i, 160);
            bool wood = i % 5 == 3;
            Transform t = Node("Pipe Rank", Vector3.zero);
            var pipes = new Sculpt();
            var dark = new Sculpt();
            var box = new Sculpt();
            var rail = new Sculpt();
            box.Box(new Vector3(side * (near + 11f), Floor + 1.6f, 0f), new Vector3(22f, 3.2f, 17f)).Box(new Vector3(side * (near + 11f), Floor + 3.4f, 0f), new Vector3(23f, 0.5f, 18f));
            for (int k = 0; k < 5; k++) box.Box(new Vector3(side * (near - 0.1f), Floor + 1.6f, (k - 2f) * 3.6f), new Vector3(0.5f, 2.6f, 2.6f));
            for (int row = 0; row < 4; row++)
            {
                int many = 9 - row * 2;
                float r = 0.62f + 0.42f * row, x = near + 1.8f + row * 4.2f + row * row * 0.5f;
                for (int k = 0; k < many; k++)
                {
                    float u = many > 1 ? k / (many - 1f) : 0.5f, wave = i % 3 == 0 ? Mathf.Abs(2f * u - 1f) : i % 3 == 1 ? u : 1f - Mathf.Abs(2f * u - 1f);
                    float tall = (6f + 7f * row) * (0.62f + 0.5f * wave) + 1.5f * Hash(i * 31 + row * 9 + k, 161);
                    Pipe(pipes, dark, new Vector3(side * x, Floor + 3.6f, (u - 0.5f) * 14.6f), r, tall, inward, wood && row > 1);
                }
                // The rack that keeps them upright.
                float y = Floor + 3.6f + (6f + 7f * row) * 0.5f;
                rail.Box(new Vector3(side * (x - r - 0.2f), y, 0f), new Vector3(0.3f, 0.6f, 16f));
                for (int s = -1; s <= 1; s += 2) rail.Beam(new Vector3(side * x, Floor + 3.4f, s * 8f), new Vector3(side * x, y, s * 8f), 0.36f);
            }
            Put(t, "Pipes", pipes, wood ? timber : i % 4 == 1 ? brass : tin); Put(t, "Mouths", dark, black); Put(t, "Wind Chest", box, chest); Put(t, "Racks", rail, timber);
            Stand(t, (i / 2 * 2 + 1f + 0.5f * Hash(i, 162)) * Span / 20f);
        }

        /// <summary>Trumpets laid level out of the wall over the ranks, their bells toward the way.</summary>
        void Trumpets(int i)
        {
            float side = i % 2 * 2f - 1f, y = 14f + 5f * Hash(i, 165);
            Transform t = Node("Trumpets", Vector3.zero);
            var bells = new Sculpt();
            var mount = new Sculpt();
            for (int k = 0; k < 9; k++)
            {
                float z = (k - 4f) * 2.3f, l = 15f + 5f * (1f - Mathf.Abs(k - 4f) / 4f);
                Horn(bells, mount, new Vector3(side * (18f + l + 1f), y + 0.12f * Mathf.Abs(k - 4f), z), Quaternion.FromToRotation(Vector3.up, new Vector3(-side, 0.1f, -0.12f).normalized), l, 1.05f, 12);
            }
            mount.Box(new Vector3(side * 40.5f, y - 1.2f, 0f), new Vector3(9f, 3.6f, 22f)).Beam(new Vector3(side * 44f, y - 10f, -8f), new Vector3(side * 37f, y - 2f, -8f), 0.8f).Beam(new Vector3(side * 44f, y - 10f, 8f), new Vector3(side * 37f, y - 2f, 8f), 0.8f);
            mount.Box(new Vector3(side * 28f, y - 0.8f, 0f), new Vector3(0.5f, 0.6f, 21f));
            for (int s = -1; s <= 1; s += 2) mount.Beam(new Vector3(side * 28f, y - 0.8f, s * 10f), new Vector3(side * 37f, y - 2f, s * 8f), 0.4f);
            Put(t, "Bells", bells, brass); Put(t, "Mounts", mount, timber);
            Stand(t, (i + 0.5f) * Span / 8f);
        }

        /// <summary>The Great Case: towers and flats of shining pipes in carved timber, higher toward the middle, and a round of trumpets at its heart.</summary>
        Transform GreatCase()
        {
            Transform end = Node("The Great Case", Vector3.zero);
            Material[] pipe = Tones(t => Color.Lerp(t.Background, t.Fog, 0.8f), t => Color.Lerp(Color.Lerp(t.Rock, Color.white, 0.25f), Flame(t), 0.5f) * 0.95f), wood = Tones(t => t.Background * 0.7f, t => Color.Lerp(t.Rock, Flame(t), 0.35f) * 0.6f);
            Material fire = Distant(t => Flame(t) * 1.5f), dark = Distant(t => t.Background * 0.5f), back = Distant(t => Color.Lerp(t.Background, t.Fog, 0.65f));
            var metal = new Sculpt();
            var frame = new Sculpt();
            var mouths = new Sculpt();
            var lamps = new Sculpt();
            const float sill = -9f;
            // From the middle out: a round tower, a flat, a tower, a flat, a tower, each lower than the last.
            float[] at = { 0f, 15f, 28f, 41f, 55f }, wide = { 9f, 7f, 7f, 7f, 8f }, high = { 52f, 30f, 41f, 23f, 32f };
            for (int s = -1; s <= 1; s += 2)
                for (int b = s < 0 ? 1 : 0; b < at.Length; b++)
                {
                    bool tower = b % 2 == 0;
                    int many = tower ? 7 : 9;
                    float x0 = s * at[b];
                    for (int k = 0; k < many; k++)
                    {
                        float u = (k + 0.5f) / many * 2f - 1f, x = x0 + u * wide[b], z = tower ? -7f * Mathf.Sqrt(1f - u * u) : -1f, r = wide[b] / many * 0.94f;
                        float foot = sill + (tower ? 2.6f * Mathf.Abs(u) : 0f) + 4f, tall = high[b] * (tower ? 1f - 0.16f * Mathf.Abs(u) : 0.74f + 0.26f * (b == 1 ? 0.5f - 0.5f * s * u : 0.5f + 0.5f * u * u)) - 6f;
                        var line = new[] { new Vector2(r * 0.2f, -4f), new Vector2(r, 0f), new Vector2(r, tall), new Vector2(r * 0.8f, tall) };
                        metal.Lathe(line, 12, new Vector3(x, foot, z), Quaternion.identity);
                        mouths.Box(new Vector3(x, foot + r * 0.6f, z - r), new Vector3(r * 1.2f, r * 0.7f, 0.4f)).Tube(new[] { new Vector3(x, foot + r * 0.9f, z - r * 0.96f), new Vector3(x, foot + r * 2.6f, z - r * 0.96f) }, new[] { r * 0.6f, 0f }, 4, 0.2f);
                    }
                    // Uprights, sill, and a cornice over each with a carved crest.
                    for (int w = -1; w <= 1; w += 2) frame.Box(new Vector3(x0 + w * (wide[b] + 0.7f), sill + high[b] * 0.5f - 1f, 0f), new Vector3(1.6f, high[b] + 10f, 4f));
                    float top = sill + high[b] + 3.5f;
                    if (tower) for (int k = 0; k < 9; k++) { float a = Mathf.PI * (k + 0.5f) / 9f; frame.Box(new Vector3(x0 + Mathf.Cos(a) * (wide[b] + 0.6f), top, -Mathf.Sin(a) * 8f), new Vector3(3.6f, 2.6f, 3f), Quaternion.Euler(0f, 0f, 0f)).Box(new Vector3(x0 + Mathf.Cos(a) * (wide[b] + 0.6f), sill - 1f, -Mathf.Sin(a) * 8f), new Vector3(3.6f, 3f, 3f)); }
                    else frame.Box(new Vector3(x0, top, -1f), new Vector3(wide[b] * 2f + 3f, 2.2f, 5f));
                    frame.Lathe(new[] { new Vector2(tower ? wide[b] * 0.7f : 2f, 0f), new Vector2(tower ? wide[b] * 0.45f : 1.4f, 2.6f), new Vector2(1.5f, 3.6f), new Vector2(2f, 5f), new Vector2(0.6f, 7f), new Vector2(0f, 9f) }, 12, new Vector3(x0, top + 1f, -1f), Quaternion.identity);
                }
            // Below: panels, and the doors standing dark between lamps.
            frame.Box(new Vector3(0f, sill - 12f, 1f), new Vector3(134f, 20f, 4f)).Box(new Vector3(0f, sill - 1.6f, -2f), new Vector3(136f, 2f, 7f)).Box(new Vector3(0f, sill - 23f, -4f), new Vector3(150f, 4f, 12f));
            for (int k = -9; k <= 9; k++) { frame.Box(new Vector3(k * 7f, sill - 12f, -1.6f), new Vector3(1.2f, 18f, 1.6f)); if (k % 2 != 0) lamps.Lathe(new[] { new Vector2(0f, -1f), new Vector2(0.6f, 0f), new Vector2(0f, 1f) }, 8, new Vector3(k * 7f, sill - 8f, -4f), Quaternion.identity); }
            Modelled.Relief(end, "Pipes", metal.Done("case pipes"), pipe, new Vector3(0.62f, 0.25f, -0.72f), 0.06f);
            Modelled.Relief(end, "Case", frame.Done("case timber"), wood, new Vector3(0.4f, 0.75f, -0.5f), 0.08f);
            Put(end, "Pipe Mouths", mouths, dark);
            Put(end, "Case Lamps", lamps, fire);
            var horns = new Sculpt();
            var mounts = new Sculpt();
            for (int ring = 0; ring < 2; ring++)
                for (int k = 0; k < 10 + ring * 6; k++) { float a = (k + ring * 0.5f) * Tunnel.TwoPi / (10f + ring * 6f); Horn(horns, mounts, new Vector3(0f, sill + 3f, -8f) + Pole(2f + ring * 3f, a, 0f), Quaternion.FromToRotation(Vector3.up, Pole(0.9f, a, -0.7f + 0.2f * ring).normalized), 9f - ring, 1.9f, 12); }
            Modelled.Relief(end, "Trumpets", horns.Done("case trumpets"), pipe, new Vector3(0.3f, 0.6f, -0.7f), 0f);
            var wall = new Sculpt();
            wall.Box(new Vector3(0f, 16f, 8f), new Vector3(200f, 120f, 1f));
            Put(end, "End Wall", wall, back);
            caseLight = Halo(end, new Vector3(0f, 14f, -16f), new Vector2(170f, 100f));
            caseGlow = Halo(end, new Vector3(0f, sill + 3f, -20f), new Vector2(46f, 46f));
            return end;
        }

        // ---------------------------------------------------------------- the horn's throat

        async void HornThroat()
        {
            Transform g = Node("Horn Throat", Vector3.zero);
            // In at the driver and out at the bell: it opens slowly, then all at once.
            await Slices.Breath;
            Mass(g, Bore((a, u) => 14.6f + 9f * u * u * u, a => 95f, -17f, 15f, 60, 0.4f, 3, (a, r, face) => face == 0 ? 2 : face < 0 && r < 26f ? 1 : 0), slabs, iron, brass);
            var ring = new Sculpt();
            var bolt = new Sculpt();
            var stay = new Sculpt();
            ring.Lathe(new[] { new Vector2(15f, 1f), new Vector2(14.5f, -1f), new Vector2(15.4f, -2.4f), new Vector2(18.6f, -2.4f), new Vector2(19.6f, -1f), new Vector2(19.6f, 1f) }, 64, new Vector3(0f, 0f, -17f), Along);
            await Slices.Breath;
            for (int k = 0; k < 4; k++) { float u = (k + 0.6f) / 5f, r = 14.6f + 9f * u * u * u; ring.Lathe(new[] { new Vector2(r + 0.2f, -0.6f), new Vector2(r - 0.45f, -0.3f), new Vector2(r - 0.45f, 0.3f), new Vector2(r + 0.2f, 0.6f) }, 64, new Vector3(0f, 0f, -17f + 32f * u), Along); }
            await Slices.Breath;
            for (int k = 0; k < 26; k++) bolt.Lathe(new[] { new Vector2(0f, -1f), new Vector2(0.6f, -1f), new Vector2(0.75f, 0f) }, 6, Pole(17f, k * Tunnel.TwoPi / 26f, -19.4f), Along);
            await Slices.Breath;
            for (int k = 0; k < 12; k++) { float a = (k + 0.5f) * Tunnel.TwoPi / 12f; stay.Beam(Pole(19.4f, a, -18f), Pole(46f, a, -17.6f), 1.8f).Box(Pole(30f, a, -18f), new Vector3(1.6f, 6f, 3f), Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg)); }
            await Slices.Breath;
            for (int k = 0; k < 2; k++) for (int j = 0; j < 48; j++) stay.Beam(Pole(28f + 12f * k, j * Tunnel.TwoPi / 48f, -18.4f), Pole(28f + 12f * k, (j + 1f) * Tunnel.TwoPi / 48f, -18.4f), 1.1f);
            Put(g, "Rings", ring, brass); Put(g, "Bolts", bolt, iron); Put(g, "Stays", stay, black);
            await Slices.Breath;
            Portal(g);
        }

        // ---------------------------------------------------------------- the Array

        /// <summary>The roof falls away to either side, as the top of a dome does.</summary>
        static float RoofY(float x) => -16.8f - Mathf.Max(0f, Mathf.Abs(x) - 14f) * Mathf.Max(0f, Mathf.Abs(x) - 14f) * 0.0022f;

        async void Array()
        {
            Palette();
            plating = Finish.On(Solid(t => t.Rock * 0.42f, 0.1f, Surface.Stone, 20f), Finish.Kind.Concrete, 0.45f, 0.7f);
            panel = Finish.On(Solid(t => Color.Lerp(t.Rock, new Color(0.7f, 0.72f, 0.78f), 0.5f) * 0.5f, 0.14f, Surface.Plate, 12f), Finish.Kind.Steel, 0.45f);
            // Sheets of the roof lapped one on another toward the ridge, gullies between them, a duct down each side of the way.
            var line = new List<Vector2>();
            var kind = new List<int>();
            for (int k = -9; k < 9; k++)
            {
                await Slices.Breath;
                float x = k * 11f, y0 = RoofY(x + 0.6f), y1 = RoofY(x + 10.4f);
                line.Add(new Vector2(x + 0.6f, y0)); kind.Add(0);
                line.Add(new Vector2(x + 10.4f, y1)); kind.Add(1);
                line.Add(new Vector2(x + 10.5f, y1 - 1.4f)); kind.Add(1);
                line.Add(new Vector2(x + 11.5f, RoofY(x + 11.6f) - 1.4f)); kind.Add(1);
            }
            Vector2[] flat = line.ToArray(), low = System.Array.ConvertAll(flat, p => new Vector2(p.x, p.y - 0.5f));
            await Slices.Breath;
            Loft("Roof", Period, Rows, r => r % 8 == 0 ? low : flat, new[] { plating, iron }, (r, e) => kind[e] == 1 ? 1 : 0, 1f);
            for (int s = -1; s <= 1; s += 2)
            {
                await Slices.Breath;
                // Wave guides as thick as a man is tall, ringed, running the length of the roof.
                Transform d = Node("Wave Guides", Vector3.zero);
                var tube = new Sculpt();
                var rings = new Sculpt();
                for (int q = 0; q < 2; q++)
                {
                    float x = s * (17f + 3.4f * q), y = RoofY(x) + 1.7f;
                    tube.Tube(new[] { new Vector3(x, y, 0f), new Vector3(x, y, Period) }, new[] { 1.05f, 1.05f }, 12);
                    for (int k = 0; k < 20; k++) rings.Lathe(new[] { new Vector2(1.05f, -0.24f), new Vector2(1.3f, -0.2f), new Vector2(1.3f, 0.2f), new Vector2(1.05f, 0.24f) }, 12, new Vector3(x, y, (k + 0.5f) * Period / 20f), Along);
                    for (int k = 0; k < 10; k++) rings.Box(new Vector3(x, y - 1.3f, (k + 0.25f) * Period / 10f), new Vector3(2.4f, 1.1f, 0.8f));
                }
                Put(d, "Guides", tube, brass); Put(d, "Rings", rings, iron);
                Strew(d, Period);
            }
            await Slices.Breath;
            for (int i = 0; i < 12; i++) Dish(i);
            await Slices.Breath;
            for (int i = 0; i < 8; i++) Mast(i);
            await Slices.Breath;
            for (int i = 0; i < 9; i++) Watchers(i);
            for (int i = 0; i < 18; i++)
            {
                await Slices.Breath;
                // The star's light lying along the sheets toward you.
                float x = (Hash(i, 180) * 2f - 1f) * 40f;
                Transform t = Node("Starlight", Vector3.zero);
                MeshRenderer r = Part(t, "Light", Look.HaloCard, ray, new Vector3(x, RoofY(x) + 0.3f, 0f), new Vector3(90f, 0f, 0f), new Vector3(3f + 4f * Hash(i, 181), 26f, 1f)).GetComponent<MeshRenderer>();
                Hang(Stand(t, (i + 0.5f) * Span / 18f), new Hung { Halo = r, Glow = 0.26f });
            }
        }

        /// <summary>A dish on its turning mount: a bowl of panels on ribs, a horn held at its focus, all of it looking at the star.</summary>
        void Dish(int i)
        {
            float side = i % 2 * 2f - 1f, big = 8.5f + 5f * Hash(i, 185), x = side * (18f + big + 16f * Hash(i, 186)), foot = RoofY(x), hub = foot + big * 0.9f + 4f;
            Transform t = Node("Dish", Vector3.zero), h = Joint(t, new Vector3(x, hub, 0f));
            var stand = new Sculpt();
            var yoke = new Sculpt();
            stand.Lathe(new[] { new Vector2(big * 0.62f, 0f), new Vector2(big * 0.62f, 1f), new Vector2(big * 0.5f, 1.4f), new Vector2(big * 0.42f, 2.6f), new Vector2(big * 0.46f, 3f), new Vector2(0f, 3.1f) }, 20, new Vector3(x, foot, 0f), Quaternion.identity);
            for (int s = -1; s <= 1; s += 2)
            {
                stand.Beam(new Vector3(x + s * big * 0.36f, foot + 2.8f, 2.4f), new Vector3(x + s * big * 0.3f, hub, 0.8f), 1f).Beam(new Vector3(x + s * big * 0.36f, foot + 2.8f, -2f), new Vector3(x + s * big * 0.3f, hub, 0.8f), 0.8f);
                stand.Lathe(new[] { new Vector2(0f, -0.8f), new Vector2(1.5f, -0.8f), new Vector2(1.5f, 0.8f), new Vector2(0f, 0.8f) }, 14, new Vector3(x + s * big * 0.32f, hub, 0.8f), Quaternion.Euler(0f, 0f, 90f));
            }
            stand.Beam(new Vector3(x - big * 0.36f, foot + 2.8f, 2.4f), new Vector3(x + big * 0.3f, hub - 1f, 0.8f), 0.36f).Beam(new Vector3(x + big * 0.36f, foot + 2.8f, 2.4f), new Vector3(x - big * 0.3f, hub - 1f, 0.8f), 0.36f);
            Put(t, "Mount", stand, iron);
            // The bowl opens along +y before it is turned: both faces, and the ribs behind.
            var bowl = new Sculpt();
            var ribs = new Sculpt();
            var feed = new Sculpt();
            var bead = new Sculpt();
            const int rings = 7;
            float Deep(float r) => r * r / (big * 2.9f);
            var inner = new Vector2[rings + 1];
            var outer = new Vector2[rings + 1];
            for (int k = 0; k <= rings; k++) { float r = big * k / rings; inner[rings - k] = new Vector2(r, Deep(r)); outer[k] = new Vector2(r, Deep(r) - 0.35f); }
            bowl.Lathe(inner, 32, Vector3.zero, Quaternion.identity).Lathe(outer, 32, Vector3.zero, Quaternion.identity);
            for (int k = 0; k < 16; k++)
            {
                float a = k * Tunnel.TwoPi / 16f;
                Vector3 P(float r, float off) => new Vector3(Mathf.Cos(a) * r, Deep(r) - off, Mathf.Sin(a) * r);
                ribs.Beam(P(1f, 2.4f), P(big * 0.55f, 1.6f), 0.3f).Beam(P(big * 0.55f, 1.6f), P(big, 0.4f), 0.24f).Beam(P(big * 0.55f, 1.6f), P(big * 0.6f, 0.3f), 0.2f);
                float b = (k + 1f) * Tunnel.TwoPi / 16f;
                ribs.Beam(P(big * 1.01f, 0.1f), new Vector3(Mathf.Cos(b) * big * 1.01f, Deep(big) - 0.1f, Mathf.Sin(b) * big * 1.01f), 0.34f);
                ribs.Beam(P(big * 0.55f, 1.6f), new Vector3(Mathf.Cos(b) * big * 0.55f, Deep(big * 0.55f) - 1.6f, Mathf.Sin(b) * big * 0.55f), 0.22f);
            }
            float focus = big * 0.74f;
            for (int k = 0; k < 3; k++) { float a = k * Tunnel.TwoPi / 3f + 0.5f; ribs.Beam(new Vector3(Mathf.Cos(a) * big * 0.8f, Deep(big * 0.8f), Mathf.Sin(a) * big * 0.8f), Vector3.up * (focus + 1.2f), 0.24f); }
            Horn(feed, feed, Vector3.up * (focus + 2f), Quaternion.Euler(180f, 0f, 0f), 1.9f, 0.9f, 12);
            bead.Lathe(new[] { new Vector2(0f, 0.6f), new Vector2(0.3f, 0.3f), new Vector2(0f, 0f) }, 8, Vector3.up * (focus + 3f), Quaternion.identity);
            Transform dish = Joint(h, Vector3.zero);
            dish.localPosition = Vector3.zero;
            Put(dish, "Bowl", bowl, panel); Put(dish, "Ribs", ribs, i % 3 == 0 ? brass : iron); Put(dish, "Feed", feed, brass); Put(dish, "Beacon", bead, flame);
            // Turned up the way to the star, and a little to the middle.
            Quaternion rest = Quaternion.FromToRotation(Vector3.up, new Vector3(-side * 0.34f, 0.42f + 0.16f * Hash(i, 187), 1f).normalized);
            dish.localRotation = rest;
            Item it = Stand(t, (i + 0.5f) * Span / 12f);
            dishes.Add(new Tracking { It = it, T = dish, Rest = rest, Seed = 9f * Hash(i, 188) });
        }

        /// <summary>A guyed mast, whip aerials and small horns up it, a lamp at its head.</summary>
        void Mast(int i)
        {
            float side = i % 2 * 2f - 1f, x = side * (24f + 26f * Hash(i, 190)), foot = RoofY(x), top = 24f + 20f * Hash(i, 191);
            Transform t = Node("Mast", Vector3.zero);
            var pole = new Sculpt();
            var guys = new Sculpt();
            var horns = new Sculpt();
            var lights = new Sculpt();
            const float w = 0.8f;
            int bays = Mathf.RoundToInt((top - foot) / 3f);
            for (int k = 0; k < bays; k++)
            {
                float y0 = Mathf.Lerp(foot, top, k / (float)bays), y1 = Mathf.Lerp(foot, top, (k + 1f) / bays);
                for (int c = 0; c < 3; c++)
                {
                    float a = c * Tunnel.TwoPi / 3f, b = (c + 1f) * Tunnel.TwoPi / 3f;
                    Vector3 P(float q, float y) => new Vector3(x + Mathf.Cos(q) * w, y, Mathf.Sin(q) * w);
                    pole.Beam(P(a, y0), P(a, y1), 0.24f).Beam(P(a, y0), P(b, y1), 0.12f).Beam(P(a, y0), P(b, y0), 0.12f);
                }
            }
            for (int c = 0; c < 3; c++)
            {
                float a = c * Tunnel.TwoPi / 3f + (side > 0f ? 0f : Mathf.PI);
                for (int k = 1; k <= 2; k++) { float gx = x + Mathf.Cos(a) * 9f; guys.Beam(new Vector3(x, Mathf.Lerp(foot, top, 0.45f * k), 0f), new Vector3(gx, RoofY(gx), Mathf.Sin(a) * 9f), 0.09f); }
                pole.Tube(new[] { new Vector3(x + Mathf.Cos(a) * 0.4f, top, Mathf.Sin(a) * 0.4f), new Vector3(x + Mathf.Cos(a) * 1.6f, top + 6f, Mathf.Sin(a) * 1.6f) }, new[] { 0.12f, 0.03f }, 4);
            }
            for (int k = 0; k < 4; k++) Horn(horns, guys, new Vector3(x, Mathf.Lerp(foot, top, 0.5f + 0.12f * k), 0f), Quaternion.FromToRotation(Vector3.up, new Vector3(Mathf.Cos(k * 1.7f), 0.1f, Mathf.Sin(k * 1.7f)).normalized), 2.6f, 1f, 10);
            lights.Lathe(new[] { new Vector2(0f, 0f), new Vector2(0.4f, 0.5f), new Vector2(0f, 1.2f) }, 8, new Vector3(x, top, 0f), Quaternion.identity);
            Put(t, "Lattice", pole, iron); Put(t, "Guys", guys, black); Put(t, "Horns", horns, brass); Put(t, "Masthead", lights, flame);
            Hang(Stand(t, (i + 0.2f) * Span / 8f), new Hung { Halo = Halo(t, new Vector3(x, top + 0.6f, -1f), Vector2.one * 6f), Glow = 0.5f });
        }

        /// <summary>The Called out on the roof, kneeling in rows with their lamps, faces to the star.</summary>
        void Watchers(int i)
        {
            float side = i % 2 * 2f - 1f;
            Transform t = Node("The Called", Vector3.zero);
            var body = new Sculpt();
            var lights = new Sculpt();
            for (int k = 0; k < 14; k++) { float x = side * (24f + 2.1f * (k % 7)); Called(body, lights, new Vector3(x, RoofY(x), (k / 7) * 3f + 0.8f * Hash(k, 195 + i)), 1.9f + 0.4f * Hash(k, 196 + i), 0f); }
            Put(t, "Robes", body, robe);
            MeshRenderer f = MeshKit.Child(t, "Lamps", lights.Done("watchers' lamps"), flame, Vector3.zero, Vector3.zero).GetComponent<MeshRenderer>();
            Hang(Stand(t, (i + 0.7f) * Span / 9f), new Hung { Flame = f, Halo = Halo(t, new Vector3(side * 30f, RoofY(30f) + 1.4f, -1.5f), new Vector2(20f, 6f)), Glow = 0.3f });
        }

        /// <summary>The Captive Star close to: its face mottled and darker at the limb, hoops of the cage turning before it, the towers that hold them black along the roof's edge.</summary>
        Transform CaptiveStarRise()
        {
            Transform end = Node("The Captive Star", Vector3.zero);
            const float size = 25f;
            var heart = new Vector3(0f, 13f, 0f);
            Shader fire = Resources.Load<Shader>("Shaders/StarSurface");
            Color Plain(Theme t) => Color.Lerp(t.Accent, new Color(1f, 0.93f, 0.72f), 0.6f) * 1.1f;
            surface = fire != null && fire.isSupported ? SkyDome.Landmark(new Material(fire) { name = "StarSurface" }) : Distant(Plain);
            surface.SetFloat("_Ball", size);
            surface.SetFloat("_Size", 1.9f);
            surface.SetFloat("_Period", 400f);
            surface.SetFloat("_Haze", 0f);
            surface.SetVector("_SpotA", new Vector4(-9f, 7f, 4.2f, 0f));
            surface.SetVector("_SpotB", new Vector4(-14f, 3.5f, 2.2f, 0f));
            surface.SetVector("_SpotC", new Vector4(12f, -9f, 3.1f, 0f));
            // A disc to the eye, but each point knows where on the ball it is, so the grains crowd together toward the limb.
            const int rings = 20, around = 96;
            var skin = new Vector3[(rings + 1) * (around + 1)];
            var uv = new Vector2[skin.Length];
            var idx = new int[rings * around * 6];
            for (int r = 0, i = 0, k = 0; r <= rings; r++)
                for (int a = 0; a <= around; a++, i++)
                {
                    float turn = a * Tunnel.TwoPi / around, off = r / (float)rings * Mathf.PI * 0.5f;
                    skin[i] = heart + Pole(size * Mathf.Sin(off), turn, 2f);
                    uv[i] = (Vector2)Pole(size * off, turn, 0f);
                    if (r == rings || a == around) continue;
                    int m = i + around + 1;
                    idx[k++] = i; idx[k++] = i + 1; idx[k++] = m;
                    idx[k++] = i + 1; idx[k++] = m + 1; idx[k++] = m;
                }
            var face = new Mesh { name = "star face", vertices = skin, uv = uv, triangles = idx };
            face.RecalculateNormals();
            if (face.normals[0].z > 0f) { System.Array.Reverse(idx); face.triangles = idx; face.RecalculateNormals(); }
            face.RecalculateBounds();
            MeshKit.Child(end, "Star", face, surface, Vector3.zero, Vector3.zero);
            // Loops of it standing off the limb.
            var loops = new Sculpt();
            for (int k = 0; k < 7; k++)
            {
                float a = k * 0.93f + 0.4f, w = 0.1f + 0.09f * Hash(k, 210), h = 3f + 6f * Hash(k, 211);
                var p = new Vector3[9];
                var r = new float[9];
                for (int j = 0; j < 9; j++) { float u = j / 8f * 2f - 1f; p[j] = heart + Pole(size - 0.6f + h * (1f - u * u), a + u * w, 2.4f); r[j] = 0.24f + 0.2f * (1f - Mathf.Abs(u)); }
                loops.Tube(p, r, 5);
            }
            Put(end, "Loops", loops, Distant(t => Color.Lerp(t.Accent, new Color(1f, 0.55f, 0.2f), 0.6f) * 1.1f));
            // The cage: four hoops, each a girder ring, on trunnions between the towers.
            Material[] steel = Tones(t => t.Background * 0.8f, t => Color.Lerp(t.Rock, t.Accent, 0.6f) * 0.7f);
            for (int i = 0; i < hoops.Length; i++)
            {
                hoops[i] = Joint(end, heart + Vector3.back * 6f);
                float r = size + 4.5f + 2.1f * i;
                var hoop = new Sculpt();
                for (int k = 0; k < 60; k++)
                {
                    float a = k * Tunnel.TwoPi / 60f, b = (k + 1f) * Tunnel.TwoPi / 60f;
                    hoop.Beam(Pole(r, a, -0.9f), Pole(r, b, -0.9f), 0.62f).Beam(Pole(r, a, 0.9f), Pole(r, b, 0.9f), 0.62f).Beam(Pole(r, a, -0.9f), Pole(r, b, 0.9f), 0.34f);
                    if (k % 15 == 7) hoop.Box(Pole(r, a, 0f), new Vector3(2.4f, 3.4f, 3f), Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg));
                }
                Modelled.Relief(hoops[i], "Hoop", hoop.Done("cage hoop"), new[] { steel[0], steel[0], steel[1], steel[3] }, new Vector3(0.2f, 0.4f, 0.85f), 0.1f);
            }
            var towers = new Sculpt();
            for (int s = -1; s <= 1; s += 2)
            {
                float x = s * 41f;
                for (int c = 0; c < 2; c++) towers.Beam(new Vector3(x + s * (c * 16f - 3f), -30f, -8f), new Vector3(x - s * 2f, 13f, -8f), 2.2f);
                for (int k = 0; k < 6; k++) { float u = k / 6f, v = (k + 1f) / 6f; Vector3 P(int c, float w) => Vector3.Lerp(new Vector3(x + s * (c * 16f - 3f), -30f, -8f), new Vector3(x - s * 2f, 13f, -8f), w); towers.Beam(P(0, u), P(1, v), 0.8f).Beam(P(1, u), P(0, v), 0.8f).Beam(P(0, u), P(1, u), 0.8f); }
                towers.Lathe(new[] { new Vector2(0f, -3f), new Vector2(3.4f, -3f), new Vector2(3.8f, 0f), new Vector2(3.4f, 3f), new Vector2(0f, 3f) }, 16, new Vector3(x - s * 2f, 13f, -8f), Along);
                for (int k = 0; k < 8; k++)
                {
                    // Dishes far off along the edge, all but side on.
                    float dx = s * (56f + 10f * k), r = 3f + 3f * Hash(k, 212 + s);
                    towers.Lathe(new[] { new Vector2(r, r * 0.4f), new Vector2(r * 0.6f, r * 0.14f), new Vector2(0f, 0f), new Vector2(r * 0.6f, -0.3f), new Vector2(r, r * 0.4f - 0.3f) }, 14, new Vector3(dx, -17f + r, -10f), Quaternion.Euler(20f, 0f, s * 50f)).Beam(new Vector3(dx, -30f, -10f), new Vector3(dx, -17f + r, -10f), 1f);
                }
            }
            towers.Box(new Vector3(0f, -31f, -9f), new Vector3(240f, 14f, 3f));
            for (int k = 0; k < 30; k++) towers.Box(new Vector3((k - 14.5f) * 8f, -23.6f, -9f), new Vector3(3f + 3f * Hash(k, 214), 1.4f + 3f * Hash(k, 215), 3f));
            Put(end, "Towers", towers, steel[0]);
            var sky = new Sculpt();
            for (int k = 0; k < 170; k++)
            {
                float x = (Hash(k, 216) - 0.5f) * 230f, y = -14f + 110f * Hash(k, 217), s = 0.12f + 0.22f * Hash(k, 218) * Hash(k, 219);
                if (((Vector2)(new Vector3(x, y, 0f) - heart)).magnitude > size + 16f) sky.Box(new Vector3(x, y, 20f), new Vector3(s, s, 0.02f), Quaternion.Euler(0f, 0f, 45f));
            }
            Put(end, "Stars", sky, Distant(t => new Color(0.8f, 0.86f, 1f)));
            corona = Halo(end, heart + Vector3.forward * 6f, Vector2.one * size * 4.2f);
            coronaWide = Halo(end, heart + Vector3.back * 14f, new Vector2(230f, 150f));
            starGround = Halo(end, new Vector3(0f, -22f, -20f), new Vector2(180f, 26f));
            return end;
        }
    }
}
