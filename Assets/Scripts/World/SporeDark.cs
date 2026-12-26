using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Stage 35, Spore Dark (RSG-T270): the hollow asteroid, from where the growth stands thickest to where it broke the shell. The
    /// Gill Halls, a cave shelved from floor to roof with brackets as big as decks; the Survey Hulls, the long wreck the survey team
    /// left, flown from end to end between its bare ribs with the growth coming in through the plates; and the Rent, a low pale
    /// place of threads grown from floor to roof, under a crack that lets in the light of space. The stage's own fungal towers
    /// (FungalTowers) stand in all three.
    /// </summary>
    public sealed class SporeDark : Hollow
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() => Biomes.Own<SporeDark>(35);

        static readonly Color Flesh = new Color(0.62f, 0.55f, 0.52f), Growth = new Color(0.155f, 0.15f, 0.105f), Alarm = new Color(1f, 0.3f, 0.12f), Hull = new Color(0.36f, 0.42f, 0.48f);
        static Color Lit(Theme t) => t.Accent;
        static Color Haze(Theme t) => Color.Lerp(t.Fog * 1.9f, t.Accent, 0.07f);

        protected override District[] Stretch() => new[]
        {
            new District { Name = "The Gill Halls", Build = GillHalls, Mark = Crown, Up = 2f },
            new District
            {
                Name = "The Survey Hulls", From = 0.3f, Gate = Bulkhead, Build = SurveyHulls, Mark = SecondShip, Up = 4f,
                Look = t =>
                {
                    t.Rock = new Color(0.25f, 0.28f, 0.33f); t.Accent = new Color(0.55f, 0.88f, 1f);
                    t.Fog = new Color(0.055f, 0.085f, 0.12f); t.Background = new Color(0.018f, 0.028f, 0.045f);
                    t.FogStart = 34f; t.FogEnd = 165f;
                },
                Air = new Surrounds.Place { Banks = 14, Thick = 0.18f, Size = 24f, From = 200f, To = 340f, Tint = 0.1f }
            },
            new District
            {
                Name = "The Rent", From = 0.64f, Gate = MatWall, Build = Threadbed, Mark = Rent, Up = 5f,
                Look = t =>
                {
                    // The way ahead goes early to one lifted grey-green, so that the Bloom is the dark thing in it.
                    t.Rock = new Color(0.21f, 0.22f, 0.19f); t.Accent = new Color(0.62f, 1f, 0.72f);
                    t.Fog = new Color(0.19f, 0.25f, 0.225f); t.Background = new Color(0.15f, 0.2f, 0.18f);
                    t.FogStart = 24f; t.FogEnd = 118f;
                },
                Air = new Surrounds.Place { Banks = 44, Thick = 0.36f, Size = 30f, Pale = 0.3f, Tint = 0.08f }
            }
        };

        // ---------------------------------------------------------------- the Gill Halls

        async void GillHalls()
        {
            Material[] rock = Tones(t => t.Rock, 0.55f, 1.15f, Surface.Rock, 15f), flesh = Felts(t => Color.Lerp(Flesh, t.Rock, 0.4f), 0.32f, 0.52f, 5f, 3);
            Material gill = Shine(t => t.Accent * 0.2f), vein = Shine(t => t.Accent * 0.6f), mat = Felt(t => Color.Lerp(Growth, t.Rock, 0.35f) * 0.9f, 0.1f, 6f);
            // A high cave, its walls coming in over the shelves and going back under them.
            Shell("Hall", 31, 36, 212f, -32f, (a, u) =>
            {
                float shelf = 5f * Mathf.Abs(Mathf.Sin(a * 3.5f + 0.7f * Mathf.Sin(u))) + 2f * Mathf.Sin(u * 3f + a * 4f);
                return new Vector2(Mathf.Cos(a) * (60f - shelf), Mathf.Sin(a) * (Mathf.Sin(a) > 0f ? 47f - shelf + 4f * Mathf.Sin(u * 2f) : 34f));
            }, rock, (e, a) => Mathf.Clamp(2 - Mathf.RoundToInt(1.5f * Mathf.Sin(a)) + e % 2, 0, 3));
            Ground("Floor", 58f, 27, 36, (x, u) => -20.5f + 1.3f * Mathf.Sin(x * 0.19f + u * 2f) + 0.8f * Mathf.Sin(x * 0.4f - u * 3f) + 0.0028f * x * x, mat);

            // Brackets out of the walls, one over another, each a deck with its gills lit under it.
            for (int i = 0; i < 16; i++)
            {
                await Slices.Breath;
                float side = i % 2 * 2f - 1f;
                Transform t = Node("Brackets", Vector3.zero);
                Sculpt top = new Sculpt(), under = new Sculpt();
                var lights = new List<Vector3>();
                for (int k = 0; k < 4; k++)
                {
                    float big = 6.5f + 5.5f * Hash(i * 4 + k, 1), y = -14f + 12.5f * k + 4f * Hash(i * 4 + k, 2), x = side * (54f - 0.004f * y * y - big * 0.45f), z = 11f * (Hash(i * 4 + k, 3) - 0.5f);
                    Bracket(top, under, new Vector3(x, y, z), side, big, i * 4 + k);
                    lights.Add(new Vector3(x - side * big * 0.4f, y - 2.6f, z - 3f));
                }
                Part(t, "Tops", top.Done("bracket"), flesh[i % 3], Vector3.zero, Vector3.zero, Vector3.one);
                Part(t, "Gills", under.Done("bracket gills"), gill, Vector3.zero, Vector3.zero, Vector3.one);
                Glows(Set(t, i, 16, 0.6f * Hash(i, 4)), lights, 19f, Lit, 0.16f);
            }
            // Young growth crowding the foot of the way.
            for (int i = 0; i < 12; i++)
            {
                await Slices.Breath;
                float side = i % 2 * 2f - 1f;
                Transform t = Node("Young Caps", Vector3.zero);
                var stem = new Sculpt();
                var lights = new List<Vector3>();
                for (int k = 0; k < 4; k++)
                {
                    float size = 1.3f + 1.5f * Hash(i * 4 + k, 5), x = side * (15f + size + 9f * Hash(i * 4 + k, 6)), tall = size * (1.5f + Hash(i * 4 + k, 7));
                    Vector3 foot = new Vector3(x, -20.5f, 9f * (Hash(i * 4 + k, 8) - 0.5f)), head = foot + new Vector3(side * 0.4f * size, tall + 1f, 0f);
                    Limb(stem, foot, head, size * 0.42f, size * 0.22f, i * 4 + k, 0.3f, 4, 8);
                    int lobes = 6 + k % 3;
                    Part(t, "Cap", Forms.Hood(k + 1, lobes, 0.62f), flesh[(i + k) % 3], head, new Vector3(90f, 0f, 0f), Vector3.one * size);
                    Part(t, "Gills", Forms.Gills(16, 0.14f), gill, head, Vector3.zero, Vector3.one * size);
                    Part(t, "Veins", Forms.Veins(k + 1, lobes, 0.62f), vein, head, new Vector3(90f, 0f, 0f), Vector3.one * size);
                    lights.Add(head + new Vector3(0f, -size * 0.5f, -size));
                }
                Part(t, "Stems", stem.Done("cap stems"), flesh[1], Vector3.zero, Vector3.zero, Vector3.one);
                Weld(t);
                Glows(Set(t, i, 12), lights, 6f, Lit, 0.2f);
            }
            Motes(8, 34, 0.32f, 1.3f, 1f, 0.7f, Lit, 10);
            Lying(14, -18f, -15f, 40f, new Vector2(15f, 4f), 0.26f, Haze);
        }

        /// <summary>A half round shelf grown out of a wall: a skin in rings above, and blades of gill from the wall to the lip below.</summary>
        static void Bracket(Sculpt top, Sculpt under, Vector3 at, float side, float big, int seed)
        {
            const int wedges = 14, rings = 4;
            Vector3 On(int w, int r)
            {
                float a = Mathf.Lerp(-1.75f, 1.75f, w / (float)wedges), u = r / (float)rings, edge = big * (0.9f + 0.1f * Mathf.Sin(a * 5f + seed) + 0.06f * Hash(w, seed));
                return at + new Vector3(-side * Mathf.Cos(a) * edge * u, big * (0.34f * (1f - u * u) + 0.035f * (r % 2)), Mathf.Sin(a) * edge * u * 1.15f);
            }
            for (int w = 0; w < wedges; w++)
            {
                for (int r = 0; r < rings; r++) top.Face(On(w, r), On(w + 1, r), On(w + 1, r + 1), On(w, r + 1), Vector3.up);
                Vector3 a = On(w, rings), b = On(w + 1, rings), down = Vector3.down * (big * 0.09f);
                top.Face(a, b, b + down, a + down, (a + b) * 0.5f - at);
                Vector3 root = at + Vector3.down * (big * 0.42f);
                under.Sheet(at + down * 1.5f, a + down, Vector3.Lerp(a, root, 0.45f), root);
            }
            top.Lump(at + new Vector3(side * big * 0.1f, -big * 0.1f, 0f), new Vector3(big * 0.3f, big * 0.42f, big * 0.55f), Quaternion.identity, 0.08f, 10, 6);
        }

        /// <summary>The oldest cap of all, wider than a ship is long, standing over a floor that shines up into its gills.</summary>
        Transform Crown()
        {
            Transform end = Node("The Crown", Vector3.zero);
            Material[] skin = FarTones(t => Color.Lerp(Flesh, t.Accent, 0.3f) * 0.75f), gills = FarTones(t => Color.Lerp(t.Accent, Color.white, 0.15f) * 0.9f, 5);
            var cap = new Sculpt();
            const int round = 48, rings = 9;
            // Its rim hangs in slow folds, deeper on one side, and splits where it has torn.
            Vector3 Cap(int i, int j)
            {
                float a = i * Tunnel.TwoPi / round, u = j / (float)rings, fold = 1f + (0.05f * Mathf.Sin(a * 5f + 1f) + 0.035f * Mathf.Sin(a * 11f)) * u * u, w = Mathf.Sin(Mathf.Min(1f, u * 1.06f) * Mathf.PI * 0.5f) * fold;
                return new Vector3(Mathf.Cos(a) * 48f * w + 4f * (1f - u), 22f + 27f * Mathf.Cos(u * Mathf.PI * 0.5f) - u * u * u * (4f + 3.2f * Mathf.Sin(a * 3f + 0.6f) + 1.8f * Mathf.Sin(a * 8f)), Mathf.Sin(a) * 25f * w);
            }
            for (int i = 0; i < round; i++) for (int j = 0; j < rings; j++) { Vector3 m = (Cap(i, j) + Cap(i + 1, j + 1)) * 0.5f; cap.Face(Cap(i, j), Cap(i + 1, j), Cap(i + 1, j + 1), Cap(i, j + 1), m - new Vector3(4f, 18f, 0f)); }
            Relief(end, cap.Done("crown cap"), skin, new Vector3(-0.3f, -0.45f, -0.85f), 0.1f);
            Transform below = Joint(end, new Vector3(0f, 21f, 0f));
            below.localScale = new Vector3(46f, 40f, 24f);
            Relief(below, Forms.Gills(54, 0.12f), gills, new Vector3(0f, -0.4f, -1f), 0.1f);
            var stem = new Sculpt();
            for (int k = 0; k < 7; k++) { float a = k * Tunnel.TwoPi / 7f; stem.Tube(new[] { new Vector3(Mathf.Cos(a) * 17f, -44f, -Mathf.Sin(a) * 7f), new Vector3(Mathf.Cos(a + 0.5f) * 8f, -16f, -Mathf.Sin(a + 0.5f) * 5f), new Vector3(Mathf.Cos(a + 1f) * 5.5f, 4f, -Mathf.Sin(a + 1f) * 4f), new Vector3(Mathf.Cos(a + 1.5f) * 8f, 20f, -Mathf.Sin(a + 1.5f) * 4f) }, new[] { 8f, 4.6f, 3.4f, 4.6f }, 9); }
            Relief(end, stem.Done("crown stem"), skin, new Vector3(-0.7f, -0.1f, -0.7f));
            // Lesser ones round its foot, black against the light.
            var small = new Sculpt();
            foreach (float x in new[] { -46f, -33f, -24f, 27f, 38f, 52f })
            {
                float h = 9f + 14f * Hash((int)x, 9);
                small.Tube(new[] { new Vector3(x, -44f, -14f), new Vector3(x + 1f, -24f + h * 0.4f, -14f), new Vector3(x, -22f + h, -14f) }, new[] { 2.6f, 1.2f, 1.5f }, 8);
                small.Lathe(new[] { new Vector2(h * 0.42f, -1.6f), new Vector2(h * 0.38f, 0.4f), new Vector2(h * 0.24f, h * 0.17f), new Vector2(0f, h * 0.22f) }, 16, new Vector3(x, -22f + h, -14f), Quaternion.identity);
            }
            Relief(end, small.Done("small caps"), new[] { skin[0], skin[1], skin[2] }, new Vector3(0f, 0.8f, -0.4f));
            Veil v = Before(end);
            v.Glow(new Vector3(0f, -26f, -18f), new Vector3(120f, 44f, 1f), t => t.Accent * 0.42f);
            v.Glow(new Vector3(0f, 12f, -28f), new Vector3(84f, 40f, 1f), t => t.Accent * 0.16f);
            for (int k = 0; k < 4; k++) v.Cloud(Look.CloudCard(k), true, new Vector3((k - 1.5f) * 26f, -28f + 3f * (k % 2), -22f), new Vector3(24f, 7f, 1f), t => t.Accent * 0.12f);
            return end;
        }

        // ---------------------------------------------------------------- the Survey Hulls

        /// <summary>The wreck's end wall, square in the corners, its doors jammed back and growth out over the sill.</summary>
        async void Bulkhead()
        {
            Transform g = Node("Bulkhead", Vector3.zero);
            Material[] plate = { Solid(t => Hull * 0.34f, 0.08f, Surface.Plate, 8f), Solid(t => Hull * 0.5f, 0.08f, Surface.Plate, 5f), Solid(t => Hull * 0.72f, 0.08f, Surface.Plate, 5f) };
            float Square(float a, float r) => r / Mathf.Pow(Mathf.Pow(Mathf.Abs(Mathf.Cos(a)), 6f) + Mathf.Pow(Mathf.Abs(Mathf.Sin(a)), 6f), 1f / 6f);
            await Slices.Breath;
            Bored(g, "Bulkhead", Bore((a, u) => Square(a, 15.4f), a => 96f, -9f, 11f, 56, 0.6f, 3, (a, r, face) => face == 0 ? 1 : r < 22f ? 2 : (int)(r / 9f) % 2), plate);
            Put(g, "Frames", plate[2], s =>
            {
                for (int ring = 0; ring < 3; ring++)
                    for (int k = 0; k < 40; k++)
                    {
                        float a = k * Tunnel.TwoPi / 40f, b = (k + 1) * Tunnel.TwoPi / 40f, r = 17.4f + ring * 7f;
                        s.Beam(Around(a, Square(a, r), -11.4f - 0.5f * ring), Around(b, Square(b, r), -11.4f - 0.5f * ring), ring == 0 ? 1.6f : 0.9f);
                    }
                for (int k = 0; k < 20; k++) { float a = (k + 0.5f) * Tunnel.TwoPi / 20f; s.Beam(Around(a, Square(a, 18f), -11f), Around(a, 70f, -11f), 0.8f); }
            });
            // The two leaves of the door, run back into the wall and bent.
            await Slices.Breath;
            for (int s = -1; s <= 1; s += 2)
                Put(g, "Door", plate[1], d =>
                {
                    for (int k = 0; k < 5; k++) d.Box(new Vector3(s * (19.6f + 0.5f * k), -12f + 6f * k, -14.2f), new Vector3(7f, 5.7f, 1.3f), Quaternion.Euler(3f * k, s * (12f + 5f * k), s * 4f));
                });
            var flesh = new Sculpt();
            for (int k = 0; k < 30; k++)
            {
                await Slices.Breath;
                float a = -2.6f + 2.1f * Hash(k, 20), r = 18.5f + 12f * Hash(k, 21), big = 1.2f + 2.4f * Hash(k, 22);
                Boulder(flesh, Around(a, r, -13f - big * 0.3f), new Vector3(big, big * 0.4f, big), k, 0.07f, 12, 5);
            }
            await Slices.Breath;
            Part(g, "Growth", flesh.Done("growth"), Felt(t => Flesh * 0.38f, 0.12f, 4f), Vector3.zero, Vector3.zero, Vector3.one);
            await Slices.Breath;
            for (int k = 0; k < 4; k++) Light(g, new Vector3((k % 2 * 2 - 1) * 19f, (k / 2 * 2 - 1) * 19f, -13.4f), 0.8f, Alarm, 0.25f * k, 0.6f);
            await Slices.Breath;
            Portal(g);
        }

        async void SurveyHulls()
        {
            Material[] rock = Tones(t => t.Rock, 0.3f, 0.62f, Surface.Rock, 18f);
            Material iron = Solid(t => Hull * 0.42f, 0.08f, Surface.Plate, 5f), dark = Solid(t => Hull * 0.24f, 0.08f, Surface.Plate, 7f), pale = Solid(t => Hull * 0.66f, 0.08f, Surface.Plate, 6f), flesh = Felt(t => Flesh * 0.4f, 0.14f, 4f), gill = Shine(t => new Color(0.49f, 1f, 0.6f) * 0.5f);
            // The rock she lies in, a long way off through her side.
            Shell("Cave", 21, 27, 268f, -92f, (a, u) => { float r = 76f + 9f * Mathf.Sin(a * 3f + u) + 5f * Mathf.Sin(a * 7f - u * 2f); return new Vector2(Mathf.Cos(a) * r, Mathf.Sin(a) * r * 0.8f); }, rock, (e, a) => Bed(a));
            // Her skin: long strakes, a good half of them gone, torn off at the ribs.
            const int strakes = 24, frames = 24;
            var skin = new Vector2[strakes * 2];
            await Slices.Breath;
            for (int k = 0; k < strakes; k++)
                for (int e = 0; e < 2; e++) { float a = -(k + 0.03f + e * 0.94f) * Tunnel.TwoPi / strakes; skin[k * 2 + e] = Section(a, 32f + 0.35f * (k % 2)); }
            await Slices.Breath;
            Loft("Strakes", Period, frames, r => skin, new[] { dark, iron, pale }, (r, e) =>
            {
                int k = e / 2;
                if (e % 2 == 1 || Hash(r / 3 + k * 5, 30) < (Mathf.Abs(skin[e].y) < 14f ? 0.62f : 0.36f) || Hash(r, k + 31) < 0.06f) return -1;
                return Hash(k * 3 + r / 2, 32) < 0.2f ? 2 : k % 2;
            }, -1f);
            // Ribs, stringers and the keel she was built on.
            for (int i = 0; i < 20; i++)
            {
                await Slices.Breath;
                Transform t = Node("Rib", Vector3.zero);
                int gone = i * 7 % 24;
                Put(t, "Rib", i % 4 == 0 ? pale : iron, s =>
                {
                    for (int k = 0; k < 24; k++)
                    {
                        if (i % 3 == 1 && (k == gone || k == (gone + 1) % 24)) continue;
                        float a = k * Tunnel.TwoPi / 24f, b = (k + 1) * Tunnel.TwoPi / 24f;
                        Vector3 p = Section(a, 30.4f), q = Section(b, 30.4f), v = Section(a, 27.6f), w = Section(b, 27.6f);
                        s.Beam(p, q, 0.9f).Beam(v, w, 0.6f).Beam(k % 2 == 0 ? p : v, k % 2 == 0 ? w : q, 0.36f);
                    }
                });
                if (i % 4 == 2)
                {
                    // A deck beam still up on one side, its pipes and a light left burning.
                    float side = i % 8 == 2 ? 1f : -1f;
                    Put(t, "Deck", pale, s =>
                    {
                        Lattice(s, new Vector3(side * 28f, 4f, 0f), new Vector3(side * 17f, 2.6f, 0f), 2.4f, 1.6f, 0.34f, 4);
                        s.Box(new Vector3(side * 22.6f, 4.4f, 0f), new Vector3(11f, 0.3f, 6f), Quaternion.Euler(0f, 0f, side * 7f));
                        for (int k = 0; k < 3; k++) Cable(s, new Vector3(side * (18f + 3f * k), 2.4f, -1f + k), new Vector3(side * (24f + k), -16f, 2f), -2f, 0.22f);
                    });
                    Light(t, new Vector3(side * 17.4f, 4.2f, -3.2f), 0.55f, Alarm, Hash(i, 33), 0.35f);
                }
                Set(t, i, 20);
            }
            Transform keel = Node("Keel", Vector3.zero);
            Put(keel, "Keel", dark, s =>
            {
                for (int k = -2; k <= 2; k++) s.Box(new Vector3(k * 5.4f, -27.4f + 0.5f * k * k, Period / 24f), new Vector3(0.8f, 1.4f, Period / 12f));
                for (int k = 0; k < 2; k++) s.Box(new Vector3((k * 2 - 1) * 8f, -25.8f, Period / 24f), new Vector3(3.4f, 0.24f, Period / 13f));
            });
            await Slices.Breath;
            Strew(keel, Period / 12f);
            // What she carried and what came aboard: lockers and tanks torn loose, and growth pouring out of the airlocks.
            for (int i = 0; i < 9; i++)
            {
                await Slices.Breath;
                float side = i % 2 * 2f - 1f;
                Transform t = Node("Airlock", Vector3.zero);
                Vector3 at = new Vector3(side * 27.4f, -8f + 15f * Hash(i, 34), 0f);
                Put(t, "Lock", pale, s => s.Hoop(at, Vector3.up, Vector3.forward, 4.4f, 0.7f, 20, 6).Hoop(at - Vector3.right * side * 1.1f, Vector3.up, Vector3.forward, 3.7f, 0.35f, 20, 5));
                Sculpt mass = new Sculpt(), under = new Sculpt();
                for (int k = 0; k < 7; k++)
                {
                    float big = 1.3f + 1.7f * Hash(i * 7 + k, 35);
                    var p = new Vector3(side * (26f - 5.5f * Hash(i * 7 + k, 36)), at.y + 2f - 1.9f * k, 5f * (Hash(i * 7 + k, 37) - 0.5f));
                    Bracket(mass, under, Out(p, big * 1.3f), side, big, i * 7 + k);
                    if (k < 4) Limb(mass, p, at + new Vector3(side * 2f, 0f, 0f), 0.5f, 0.9f, i * 7 + k, 0.5f, 4, 6);
                }
                Part(t, "Growth", mass.Done("airlock growth"), flesh, Vector3.zero, Vector3.zero, Vector3.one);
                Part(t, "Gills", under.Done("airlock gills"), gill, Vector3.zero, Vector3.zero, Vector3.one);
                if (i % 3 == 0) Kitbash.Of("GalacticLeopard_Main_Hold").Fit(9f).Coat(iron).Put(t, new Vector3(-side * 20.5f, -21.5f, 6f), new Vector3(12f, 40f * i, side * 24f));
                else Kitbash.Of("Storage_Tank").Deep(8f).Coat(pale).Put(t, new Vector3(-side * 20f, -21.5f, 6f), new Vector3(20f, 35f * i, 70f));
                Item it = Set(t, i, 9, 0.25f);
                Glow(it, at + new Vector3(-side * 5f, -4f, -4f), new Vector2(17f, 19f), x => new Color(0.4f, 1f, 0.55f), 0.13f);
            }
            // Light from outside, coming in level where the strakes are off.
            for (int i = 0; i < 6; i++)
            {
                await Slices.Breath;
                float side = i % 2 * 2f - 1f;
                Glow(Set(Node("Shaft", Vector3.zero), i, 6, 0.8f), new Vector3(side * 34f, 20f, 0f), new Vector2(46f, 9f), Lit, 0.1f, new Vector3(0f, 0f, side * 38f));
            }
            Motes(6, 22, 0.22f, 0.35f, 1f, 0.55f, Lit, 40);
        }

        /// <summary>Her section: broad, a little flat above and below.</summary>
        static Vector2 Section(float a, float r) => new Vector2(Mathf.Cos(a) * r, Mathf.Sin(a) * r * (Mathf.Sin(a) > 0f ? 0.84f : 0.92f));

        /// <summary>The second survey ship, stood on her nose with her back broken, and one of the growths come up through her.</summary>
        Transform SecondShip()
        {
            Transform end = Node("The Second Ship", Vector3.zero);
            Material[] steel = FarTones(t => Color.Lerp(Hull, t.Accent, 0.4f) * 0.9f), pale = FarTones(t => Color.Lerp(Flesh, t.Accent, 0.15f) * 0.6f, 5);
            var sun = new Vector3(0.75f, 0.35f, -0.6f);
            Material[] wall = { steel[0], steel[1], steel[2] };
            FarWall(end, new Vector2(4f, 12f), a => 47f + 6f * Mathf.Sin(a * 3f + 1f), wall, p => 0.55f - 0.012f * Vector2.Distance(p, new Vector2(30f, 30f)), Distant(t => Color.Lerp(t.Fog, t.Accent, 0.12f)), 50);
            void Piece(Vector3 at, float lean, float tall, bool engines, int seed)
            {
                Transform t = Joint(end, at);
                t.localRotation = Quaternion.Euler(0f, 28f, lean);
                var s = new Sculpt();
                float wide = 7.5f;
                s.Tube(new[] { new Vector3(0f, 0f, 0f), new Vector3(0f, tall * 0.12f, 0f), new Vector3(0f, tall * 0.8f, 0f), new Vector3(0f, tall, 0f) }, new[] { wide * 0.8f, wide, wide, wide * (engines ? 0.8f : 0.92f) }, 10);
                for (int k = 0; k < 6; k++) s.Hoop(new Vector3(0f, tall * (0.1f + 0.15f * k), 0f), Vector3.right, Vector3.forward, wide * 1.04f, 0.5f, 20, 4);
                for (int k = 0; k < 8; k++) { float a = k * Tunnel.TwoPi / 8f; s.Beam(new Vector3(Mathf.Cos(a) * wide * 0.96f, -5f - 6f * Hash(k, seed), Mathf.Sin(a) * wide * 0.96f), new Vector3(Mathf.Cos(a) * wide * 0.96f, 2f, Mathf.Sin(a) * wide * 0.96f), 0.7f); }
                for (int k = -1; k <= 1; k += 2) s.Box(new Vector3(k * wide * 1.35f, tall * 0.55f, 0f), new Vector3(wide * 0.7f, tall * 0.42f, 4f)).Beam(new Vector3(k * wide, tall * 0.4f, 0f), new Vector3(k * wide * 1.9f, tall * 0.15f, 0f), 1.2f);
                if (engines) for (int k = 0; k < 3; k++) s.Lathe(new[] { new Vector2(1.6f, 0f), new Vector2(2.4f, 2f), new Vector2(3.4f, 6.5f) }, 14, new Vector3((k - 1) * 5.4f, tall - 0.5f, (k - 1) % 2 == 0 ? -2.5f : 2f), Quaternion.identity);
                Relief(t, s.Done("second ship"), steel, Quaternion.Inverse(t.localRotation) * sun);
            }
            Piece(new Vector3(-9f, -30f, -2f), -13f, 32f, false, 51);
            Piece(new Vector3(4f, 9f, -5f), -31f, 30f, true, 52);
            var grown = new Sculpt();
            for (int k = 0; k < 9; k++) { float a = k * 0.8f; grown.Tube(new[] { new Vector3(-34f + 8f * k + 5f * Hash(k, 57), -44f, -9f), new Vector3(-15f + 9f * Mathf.Sin(a * 1.7f), -20f + 5f * Mathf.Cos(a), -11.5f), new Vector3(-5f + 8f * Mathf.Sin(a + 1f), 1f + 6f * Mathf.Cos(a), -13f), new Vector3(-6f + 3f * k, 17f + 9f * Hash(k, 53), -11f) }, new[] { 1.5f, 1f, 0.75f, 0.4f }, 7); }
            for (int k = 0; k < 7; k++) { float big = 5f + 5f * Hash(k, 54); grown.Lathe(new[] { new Vector2(big, -1.5f), new Vector2(big * 0.92f, 0f), new Vector2(big * 0.55f, big * 0.36f), new Vector2(0f, big * 0.46f) }, 18, new Vector3(-6f + 3f * k, 17f + 9f * Hash(k, 53), -11f), Quaternion.Euler(10f * Hash(k, 55), 0f, 12f * (Hash(k, 56) - 0.5f))); }
            Relief(end, grown.Done("growth"), pale, new Vector3(-0.2f, -0.8f, -0.5f));
            Veil v = Before(end);
            v.Glow(new Vector3(-2f, 8f, -18f), new Vector3(52f, 38f, 1f), t => new Color(0.4f, 1f, 0.55f) * 0.16f);
            v.Glow(new Vector3(44f, 34f, -10f), new Vector3(110f, 80f, 1f), t => t.Accent * 0.16f);
            return end;
        }

        // ---------------------------------------------------------------- the Rent

        /// <summary>A wall of matted thread as thick as a house, worn through in one place.</summary>
        async void MatWall()
        {
            Transform g = Node("Mat Wall", Vector3.zero);
            Material[] mat = Felts(t => Growth, 0.7f, 1.25f, 5f, 3);
            await Slices.Breath;
            Bored(g, "Mat", Bore((a, u) => 15f + 1.5f * Mathf.Abs(Mathf.Sin(a * 6f + 3f * u)) + 2.5f * (0.5f + 0.5f * Mathf.Sin(a * 2f + 1f)) * u, a => 95f, -13f, 13f, 56, 4f, 3, (a, r, face) => face == 0 ? 1 : 0), mat);
            await Slices.Breath;
            for (int tone = 0; tone < 3; tone++)
                Put(g, "Threads", mat[2 - tone], s =>
                {
                    for (int k = tone; k < 45; k += 3)
                    {
                        float a = k * Tunnel.TwoPi / 45f, thick = 0.5f + 1.2f * Hash(k, 60), turn = 0.9f * (Hash(k, 61) - 0.5f);
                        s.Tube(new[] { Around(a, 17f + thick, 1f), Around(a, 18f + thick, -14.5f - thick), Around(a + turn * 0.3f, 30f, -17.5f - 2f * Hash(k, 62)), Around(a + turn * 0.8f, 48f, -18f), Around(a + turn, 76f, -15f) }, new[] { thick * 0.4f, thick * 0.8f, thick, thick * 1.4f, thick * 2.2f }, 7);
                    }
                });
            await Slices.Breath;
            Portal(g);
        }

        async void Threadbed()
        {
            Material[] rock = Tones(t => t.Rock, 0.5f, 0.95f, Surface.Rock, 14f), mat = Felts(t => Growth, 0.72f, 1.2f, 4.5f, 3), veil = Felts(t => Color.Lerp(Growth, t.Fog, 0.3f), 0.62f, 1f, 3f, 2);
            Material bead = Shine(t => Color.Lerp(t.Accent, Color.white, 0.2f) * 1.1f);
            // Low and very wide; the roof sags between the pillars.
            Shell("Low Roof", 29, 36, 190f, -10f, (a, u) => new Vector2(Mathf.Cos(a) * (66f + 4f * Mathf.Sin(u * 2f + a * 3f)), Mathf.Sin(a) * (31f + 3.5f * Mathf.Sin(a * 9f + u * 2f) + 2f * Mathf.Sin(u * 3f - a * 5f)) - 4f), rock, (e, a) => Bed(a));
            Ground("Mat", 68f, 31, 36, (x, u) => -19.2f - 2f * Mathf.Abs(Mathf.Sin(x * 0.13f + 0.8f * Mathf.Sin(u))) + 0.9f * Mathf.Sin(u * 3f + x * 0.3f) + 0.0012f * x * x, mat[1]);
            // Threads wound together from floor to roof, drawn in at the waist and spread wide at both ends.
            for (int i = 0; i < 18; i++)
            {
                await Slices.Breath;
                float side = i % 2 * 2f - 1f, x = side * (22f + (i / 2 % 3) * 10f + 5f * Hash(i, 70)), waist = -2f + 9f * Hash(i, 71), big = 0.7f + 0.5f * Hash(i, 72);
                Transform t = Node("Threads", Vector3.zero);
                for (int half = 0; half < 2; half++)
                    Put(t, "Threads", mat[1 + (i + half) % 2], s =>
                    {
                        for (int k = half; k < 12; k += 2)
                        {
                            float a = k * Tunnel.TwoPi / 12f + i, w = Hash(i * 12 + k, 73), foot = 5f + 5f * w, top = 4f + 6f * Hash(i * 12 + k, 74);
                            var p = new Vector3[9];
                            var r = new float[9];
                            for (int j = 0; j < 9; j++)
                            {
                                float u = j / 8f, y = Mathf.Lerp(-23f, 32f, u), from = (y - waist) / 27f, spread = 0.6f * big + (from < 0f ? foot : top) * Mathf.Pow(Mathf.Abs(from), 2.4f), turn = a + from * 1.6f;
                                r[j] = big * (0.34f + 0.3f * w) * (1f + 0.6f * from * from);
                                p[j] = Out(new Vector3(x + Mathf.Cos(turn) * spread, y, Mathf.Sin(turn) * spread), r[j]);
                            }
                            s.Tube(p, r, 6);
                        }
                    });
                Put(t, "Beads", bead, s => { for (int k = 0; k < 9; k++) { float a = k * 2.4f; s.Lump(Out(new Vector3(x + Mathf.Cos(a) * big * 1.5f, waist - 6f + 1.5f * k, Mathf.Sin(a) * big * 1.5f), 0.3f), Vector3.one * (0.16f + 0.14f * Hash(k, i)), Quaternion.identity, 0f, 6, 4); } });
                Item it = Set(t, i, 18, 0.7f * Hash(i, 75));
                Glow(it, new Vector3(x, waist, -big * 2f - 1f), new Vector2(11f, 20f), Lit, 0.11f);
            }
            // Shrouds: skins of it as thin as film, let down from the roof and gone to ribbons.
            for (int i = 0; i < 9; i++)
            {
                await Slices.Breath;
                float side = i % 2 * 2f - 1f;
                Transform t = Node("Shroud", Vector3.zero);
                for (int tone = 0; tone < 2; tone++)
                    Put(t, "Shroud", veil[tone], s =>
                    {
                        const int strips = 26, bits = 7;
                        const float wide = 25f / strips;
                        Vector3 At(float x, float down) => new Vector3(side * (20f + x), 31f - 0.16f * x - down, 1.7f * Mathf.Sin(x * 0.55f + i) + 0.09f * down * Mathf.Sin(x * 0.9f + down * 0.35f + i * 2f));
                        for (int k = tone; k < strips; k += 2)
                        {
                            // Whole at the roof; from its own height down each strip has torn from the next and frays to nothing.
                            int n = i * strips + k;
                            float mid = (k + 0.5f) * wide, tall = (6f + 10f * Mathf.Abs(Mathf.Sin(k * 0.31f + i * 1.7f))) * (0.55f + 0.9f * Hash(n, 80)), torn = tall * (0.3f + 0.45f * Hash(n, 81)), stray = 1.4f * (Hash(n, 82) - 0.5f);
                            float Half(float d) => wide * 0.5f * (d <= torn ? 1f : Mathf.Pow(Mathf.Clamp01(1f - (d - torn) / (tall - torn)), 0.55f) * (0.72f + 0.28f * Mathf.Sin(d * 2.3f + n)));
                            float Mid(float d) => mid + (d <= torn ? 0f : stray * (d - torn) / (tall - torn));
                            for (int j = 0; j < bits; j++)
                            {
                                float d = tall * j / bits, e = tall * (j + 1) / bits;
                                s.Sheet(At(Mid(d) - Half(d), d), At(Mid(d) + Half(d), d), At(Mid(e) + Half(e), e), At(Mid(e) - Half(e), e));
                            }
                        }
                    });
                Set(t, i, 9, 0.35f);
            }
            Motes(8, 30, 0.36f, 2.1f, 1f, 0.5f, Lit, 90);
            Lying(18, -18.5f, -14f, 50f, new Vector2(18f, 4.5f), 0.34f, Haze);
        }

        /// <summary>The crack in the shell: a tall split with the white light of space in it, and threads still holding across.</summary>
        Transform Rent()
        {
            Transform end = Node("The Rent", Vector3.zero);
            Material[] rock = FarTones(t => Color.Lerp(t.Rock, t.Accent, 0.22f) * 0.95f, 6, 0.9f);
            float Split(float a) => 1f / (Mathf.Abs(Mathf.Cos(a - 0.28f)) / 11f + Mathf.Abs(Mathf.Sin(a - 0.28f)) / 50f) * (1f + 0.14f * Mathf.Sin(a * 7f));
            var mid = new Vector2(0f, 14f);
            FarWall(end, mid, Split, rock, p =>
            {
                Vector2 d = p - mid;
                return 0.9f * Mathf.Exp(-Mathf.Abs(d.x - d.y * 0.25f) / 17f) * Mathf.Exp(-Mathf.Abs(d.y) / 70f) + (p.y < -10f ? 0.35f * Mathf.Exp(-Mathf.Abs(d.x) / 40f) : 0f);
            }, Distant(t => Color.Lerp(t.Fog * 1.5f, new Color(0.86f, 0.95f, 1f), 0.16f)), 100, 60);
            var hold = new Sculpt();
            for (int k = 0; k < 17; k++)
            {
                // None across the middle, where the Bloom hangs.
                if (k > 3 && k < 12) continue;
                float y = -26f + 5f * k, lean = 0.28f * (y - 14f), wide = 20f * (1f - Mathf.Abs(y - 14f) / 75f), to = y + 9f * (Hash(k, 101) - 0.5f), thick = 0.35f + 0.7f * Hash(k, 102);
                hold.Tube(new[] { new Vector3(lean - wide, y, -3f), new Vector3(lean - 3f, (y + to) * 0.5f - 2.5f, -2f), new Vector3(lean + 3f, (y + to) * 0.5f - 2.6f, -2f), new Vector3(lean + wide, to, -3f) }, new[] { thick * 2.4f, thick, thick * 0.9f, thick * 2.4f }, 6);
            }
            Relief(end, hold.Done("threads across"), new[] { rock[0], rock[1], rock[2] }, new Vector3(0f, 0.7f, -0.3f));
            Veil v = Before(end);
            v.Glow(new Vector3(0f, 14f, -8f), new Vector3(74f, 130f, 1f), t => new Color(0.75f, 0.92f, 0.95f) * 0.22f);
            v.Glow(new Vector3(-2f, -24f, -12f), new Vector3(130f, 24f, 1f), t => new Color(0.7f, 0.95f, 0.9f) * 0.2f);
            return end;
        }
    }
}
