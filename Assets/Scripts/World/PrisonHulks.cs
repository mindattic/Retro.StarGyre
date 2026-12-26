using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Stage 15, The Prison Hulks (RSG-T253): down the line of them, from the moorings to where they have got loose. The Moorings,
    /// dead warships in chains bow to stern over and under the lane, and the gaol they belong to ahead; through one that has
    /// broken in half to the Cell Stacks, tier on tier of cells with a lit one here and there; and out under a raised grille to
    /// the Dragging Ground, a dead moon's plain that the hulks are ploughing with their anchors.
    /// The stage's own hulks (HulkLine, CellDecks) go by at 13 to 50 either side of the lane and within 25 of its height, faster
    /// or slower than the scenery: nothing of this stands there but what is within 21, which they clear.
    /// </summary>
    public sealed class PrisonHulks : StagePlace
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() => Biomes.Own<PrisonHulks>(15);

        static readonly Color Red = new Color(1f, 0.2f, 0.1f), Warm = new Color(1f, 0.68f, 0.32f), Sodium = new Color(1f, 0.74f, 0.28f), Signal = new Color(0.78f, 1f, 0.36f);

        protected override District[] Stretch() => new[]
        {
            new District { Name = "The Moorings", Build = Moorings, Mark = Gaol, Up = 4f, Air = new Surrounds.Place { Banks = 30, Thick = 0.26f, Size = 44f } },
            new District
            {
                Name = "The Cell Stacks", From = 0.3f, Gate = BrokenHull, Build = Stacks, Mark = Watch, Up = 0f,
                Look = t =>
                {
                    t.Rock = new Color(0.45f, 0.44f, 0.38f);
                    t.Accent = Sodium;
                    t.Fog = new Color(0.13f, 0.125f, 0.075f);
                    t.Background = new Color(0.042f, 0.043f, 0.032f);
                    t.FogStart = 28f; t.FogEnd = 158f;
                },
                Air = new Surrounds.Place { Banks = 30, Thick = 0.28f, Size = 24f, Tint = 0.15f }
            },
            new District
            {
                Name = "The Dragging Ground", From = 0.62f, Gate = Grille, Build = DraggingGround, Mark = LooseLine, Up = 2f,
                Look = t =>
                {
                    t.Rock = new Color(0.46f, 0.45f, 0.47f);
                    t.Accent = new Color(0.98f, 0.86f, 0.66f);
                    t.Fog = new Color(0.125f, 0.125f, 0.15f);
                    t.Background = new Color(0.034f, 0.038f, 0.056f);
                    t.FogStart = 46f; t.FogEnd = 192f;
                },
                Air = new Surrounds.Place { Banks = 30, Thick = 0.34f, Size = 26f, From = 205f, To = 335f, Pale = 0.25f }
            }
        };

        Material Hull(float how, float rust = 0f) => Solid(t => Color.Lerp(t.Rock, new Color(0.5f, 0.27f, 0.17f), rust) * how, 0.08f, Surface.Plate, 7f);

        // ---------------------------------------------------------------- the ships

        const float Bow = 18f;

        /// <summary>
        /// A dead warship, bow toward +z and 36 long: a knuckled hull, armour belts, turrets with their guns cut off, and
        /// deckhouses made over into cells. Kind 1 is broken off astern to its frames; kind 2 has its forepart stove in.
        /// Meshes: hull, fittings, lit ports.
        /// </summary>
        static Mesh[] Warship(int kind)
        {
            // Stations along it: where, half its beam, its deck and its keel.
            float[,] at = { { -18f, 3f, 3.4f, -1.6f }, { -13f, 5.2f, 3.2f, -3.4f }, { -3f, 6.4f, 2.6f, -4.6f }, { 7f, 5.8f, 2.8f, -4.4f }, { 13f, 3.6f, 3.6f, -3.2f }, { 18f, 0.4f, 4.8f, -0.6f } };
            int first = kind == 1 ? 1 : 0, last = kind == 2 ? 4 : 5;
            var k = new MeshKit();
            Vector3 P(int s, int e)
            {
                float z = at[s, 0], w = at[s, 1], up = at[s, 2], down = at[s, 3], side = e < 4 ? 1f : -1f;
                int i = e < 4 ? e : 7 - e;
                Vector3 p = i == 0 ? new Vector3(w * 0.84f, up, z) : i == 1 ? new Vector3(w, up * 0.35f, z) : i == 2 ? new Vector3(w * 0.86f, down * 0.55f, z) : new Vector3(w * 0.26f, down, z);
                p.x *= side;
                if (kind == 2 && s >= 4) p += new Vector3(0.9f * Hash(e, 3) - 1.6f, -0.6f + 1.2f * Hash(e, 4), -2.2f * Hash(e, 5));
                return p;
            }
            for (int s = first; s < last; s++)
                for (int e = 0; e < 8; e++)
                {
                    Vector3 a = P(s, e), b = P(s, (e + 1) % 8), c = P(s + 1, (e + 1) % 8), d = P(s + 1, e);
                    k.Quad(a, b, c, d, (a + b + c + d) * 0.25f - new Vector3(0f, 0f, (at[s, 0] + at[s + 1, 0]) * 0.5f));
                }
            for (int end = 0; end < 2; end++)
            {
                int s = end == 0 ? first : last;
                for (int e = 1; e < 7; e++) k.Tri(P(s, 0), P(s, e), P(s, e + 1), end == 0 ? Vector3.back : Vector3.forward);
            }
            Sculpt f = new Sculpt(), l = new Sculpt();
            for (int side = -1; side <= 1; side += 2)
            {
                f.Box(new Vector3(side * 6f, 0f, -1f), new Vector3(1f, 2.4f, 17f), Quaternion.Euler(0f, 0f, side * -8f)).Box(new Vector3(side * 4.2f, -3.4f, 1f), new Vector3(0.8f, 0.6f, 15f));
                for (int i = 0; i < 4; i++) f.Box(new Vector3(side * 6.4f, 0f, -7f + i * 4.2f), new Vector3(1.1f, 2.9f, 0.4f));
                // A rail of cage along the deck's edge.
                for (int i = 0; i < 9; i++) f.Box(new Vector3(side * 4.9f, 3.7f, -10f + i * 2.4f), new Vector3(0.18f, 2f, 0.18f));
                f.Box(new Vector3(side * 4.9f, 4.7f, -0.4f), new Vector3(0.18f, 0.18f, 19.6f));
            }
            // Cell houses along the deck, one course on another, with their ports.
            for (int i = 0; i < 3; i++)
            {
                float z = -9f + i * 6.4f, w = 6.6f - 1f * (i % 2), h = 3.2f + 1.7f * ((i + kind) % 3);
                f.Box(new Vector3(0f, 2.8f + h * 0.5f, z), new Vector3(w, h, 5f)).Box(new Vector3(0f, 3f + h, z), new Vector3(w + 0.7f, 0.35f, 5.6f));
                f.Rod(new Vector3(1.4f, 3f + h, z + 1f), new Vector3(1.4f, 4.6f + h, z + 1f), 0.5f, 7);
                for (int side = -1; side <= 1; side += 2)
                    for (int c = 0; c < 6; c++) if (Hash(c + i * 6 + kind * 18, side + 5) < 0.3f) l.Box(new Vector3(side * (w * 0.5f + 0.04f), 3.6f + c / 3 * 1.4f, z + (c % 3 - 1) * 1.5f), new Vector3(0.1f, 0.6f, 0.7f));
                for (int c = 0; c < 3; c++) if (Hash(c + i * 3, kind + 25) < 0.4f) l.Box(new Vector3((c - 1) * 1.6f, 4f, z - 2.54f), new Vector3(0.7f, 0.6f, 0.1f));
            }
            // Turrets fore and aft, the barrels burned off short.
            for (int i = 0; i < 2; i++)
            {
                if (kind == 1 && i == 0 || kind == 2 && i == 1) continue;
                float z = i == 0 ? -13.4f : 10.6f;
                f.Rod(new Vector3(0f, 3f, z), new Vector3(0f, 4.4f, z), 2.3f, 9, 1.9f);
                for (int side = -1; side <= 1; side += 2) f.Rod(new Vector3(side * 0.7f, 3.9f, z + (i == 0 ? -1.4f : 1.4f)), new Vector3(side * 0.7f, 4.1f, z + (i == 0 ? -3f : 3.2f) - 0.6f * side), 0.3f, 6);
            }
            if (kind == 1)
                for (int i = 0; i < 4; i++)
                {
                    // Bare frames astern of the break, fewer strakes on each.
                    float z = -14f - i * 1.7f, w = 5f - i * 0.5f;
                    for (int e = 0; e < 6; e++)
                    {
                        if (Hash(e, i + 12) < 0.12f + 0.16f * i) continue;
                        float a = (e - 0.5f) * Tunnel.TwoPi / 6f, b = (e + 0.5f) * Tunnel.TwoPi / 6f;
                        f.Beam(new Vector3(Mathf.Cos(a) * w, Mathf.Sin(a) * w * 0.72f - 0.4f, z), new Vector3(Mathf.Cos(b) * w, Mathf.Sin(b) * w * 0.72f - 0.4f, z), 0.4f);
                        if (i < 3) f.Beam(new Vector3(Mathf.Cos(a) * w, Mathf.Sin(a) * w * 0.72f - 0.4f, z + 1.2f), new Vector3(Mathf.Cos(a) * w, Mathf.Sin(a) * w * 0.72f - 0.4f, z - 1.7f), 0.3f);
                    }
                }
            else for (int side = -1; side <= 1; side += 2) f.Rod(new Vector3(side * 1.6f, 0.8f, -17.4f), new Vector3(side * 1.6f, 0.8f, -20f), 1.1f, 9, 1.5f);
            return new[] { k.Build("warship-hull-" + kind), f.Done("warship-fittings-" + kind), l.Done("warship-ports-" + kind) };
        }

        static Mesh[][] fleet;
        static Mesh[][] Fleet => fleet ??= new[] { Warship(0), Warship(1), Warship(2) };

        static Transform Ship(Transform on, int kind, Material hull, Material iron, Material port, Vector3 at, Quaternion turn, float size)
        {
            Transform t = Joint(on, at);
            t.localRotation = turn;
            t.localScale = Vector3.one * size;
            Material[] m = { hull, iron, port };
            for (int i = 0; i < 3; i++) Part(t, "Hulk", Fleet[kind][i], m[i], Vector3.zero, Vector3.zero, Vector3.one);
            return t;
        }

        /// <summary>A ship's anchor, its crown at the middle and its shank up y: stock, shank, ring and two flukes. 9 high.</summary>
        static void Anchor(Sculpt s, Vector3 at, Quaternion q, float size)
        {
            Vector3 P(float x, float y, float z = 0f) => at + q * new Vector3(x, y, z) * size;
            s.Beam(P(0f, 0f), P(0f, 8f), 0.9f * size).Beam(P(-2.8f, 6.8f), P(2.8f, 6.8f), 0.6f * size);
            s.Hoop(P(0f, 8.8f), q * Vector3.right, q * Vector3.up, 0.8f * size, 0.3f * size, 10, 4);
            for (int k = -1; k <= 1; k += 2)
            {
                s.Beam(P(0f, 0f), P(k * 2.2f, 0.5f), 1f * size).Beam(P(k * 2.2f, 0.5f), P(k * 3.6f, 2.4f), 0.8f * size);
                s.Face(P(k * 2.9f, 0.9f, -1.1f), P(k * 2.9f, 0.9f, 1.1f), P(k * 4.4f, 4.2f), P(k * 4.4f, 4.2f), q * new Vector3(k, -0.4f, 0f));
                s.Face(P(k * 2.9f, 0.9f, -1.1f), P(k * 2.9f, 0.9f, 1.1f), P(k * 4.4f, 4.2f), P(k * 4.4f, 4.2f), q * new Vector3(-k, 0.4f, 0f));
            }
        }

        // ---------------------------------------------------------------- the Moorings

        async void Moorings()
        {
            Material[] hull = { Hull(0.52f), Hull(0.46f, 0.45f), Hull(0.38f) };
            Material iron = Hull(0.36f), link = Solid(t => t.Rock * 0.62f, 0.08f), port = Shine(t => Warm * 1.5f);
            (float x, float y, float size)[] lines = { (-11f, -37f, 1.05f), (25f, -49f, 1.15f), (13f, 41f, 1f), (-27f, 51f, 1.15f), (-76f, 4f, 1.4f), (78f, -12f, 1.4f) };
            const int ships = 5;
            const float apart = Span / ships;
            await Slices.Breath;
            for (int n = 0; n < lines.Length; n++)
                for (int i = 0; i < ships; i++)
                {
                    var at = lines[n];
                    int kind = (i + n) % 3;
                    Transform t = Node("Moored Hulk", Vector3.zero);
                    float roll = (Hash(i, n) - 0.5f) * 34f;
                    Ship(t, kind, hull[(i * 2 + n) % 3], iron, port, Vector3.zero, Quaternion.Euler(0f, 0f, roll), at.size);
                    Put(t, "Chain", link, s =>
                    {
                        // Its own bow to the stern of the one ahead, slack enough to swing.
                        Chain(s, new Vector3(0f, 0f, Bow * at.size - 4f), new Vector3(0f, 0f, apart - Bow * at.size + 4f), 2.4f, 1.7f);
                        // Below it, for the ones underneath and off to the side, its anchor on a taut chain.
                        if (at.y < 30f && i % 2 == n % 2) { Chain(s, new Vector3(0f, -4f, 8f), new Vector3(-2f, -34f, 2f), 0f, 1.7f); Anchor(s, new Vector3(-2f, -48f, 2f), Quaternion.Euler(0f, i * 50f, 6f), 1.5f); }
                    });
                    Light(t, Quaternion.Euler(0f, 0f, roll) * new Vector3(1.4f, 9.6f, -8f) * at.size, 0.7f, Red, i * 0.21f + n * 0.13f, 0.35f);
                    Stand(t, at.x, at.y, Back + (i + 0.16f * n) * apart);
                }
            // What has come off them, over and under: plate and pipe, turning slowly.
            Material rust = Hull(0.5f, 0.6f);
            Mesh[] scrap = { Scrap(0), Scrap(1), Scrap(2) };
            for (int i = 0; i < 30; i++)
            {
                await Slices.Breath;
                float a = (i % 2 == 0 ? 0.5f : 1.5f) * Mathf.PI + (Hash(i, 30) - 0.5f) * 1.5f;
                Tumble("Scrap", scrap[i % 3], i % 3 == 0 ? iron : rust, Around(a, 17f + 14f * Hash(i, 31), Back + (i + 0.5f) * Span / 30f), Vector3.one * (0.5f + 0.9f * Hash(i, 32)), i, 14f);
            }
        }

        static Mesh Scrap(int kind)
        {
            var s = new Sculpt();
            if (kind == 0) { s.Box(Vector3.zero, new Vector3(3.4f, 0.2f, 2.2f)); for (int i = 0; i < 3; i++) s.Box(new Vector3(i - 1f, 0.25f, 0.1f * i), new Vector3(0.2f, 0.4f, 2.3f)); s.Box(new Vector3(2.2f, 0.5f, 0.3f), new Vector3(1.4f, 0.2f, 1.7f), Quaternion.Euler(0f, 12f, 38f)); }
            else if (kind == 1) { s.Tube(new[] { new Vector3(-2.4f, 0f, 0f), new Vector3(0f, 0.2f, 0f), new Vector3(1.6f, 1.1f, 0.3f) }, new[] { 0.5f, 0.5f, 0.45f }, 8).Box(new Vector3(-1f, 0f, 0f), new Vector3(0.3f, 1.4f, 1.4f)).Beam(new Vector3(-1f, 0f, 0f), new Vector3(0.4f, -1.6f, 0.8f), 0.24f); }
            else { Lattice(s, new Vector3(-2.6f, 0f, 0f), new Vector3(2.2f, 0.4f, 0f), 0.9f, 0.9f, 0.2f, 4); s.Box(new Vector3(2.4f, 0.4f, 0f), new Vector3(0.2f, 1.6f, 1.4f), Quaternion.Euler(0f, 0f, 20f)); }
            return s.Done("scrap");
        }

        Material[] Tones(System.Func<Theme, Color> lit) => new[]
        {
            Distant(t => Color.Lerp(t.Background, t.Fog, 0.4f) * 0.85f), Distant(t => Color.Lerp(t.Fog, lit(t), 0.1f)), Distant(t => Color.Lerp(t.Fog, lit(t), 0.26f)),
            Distant(t => Color.Lerp(t.Fog, lit(t), 0.48f)), Distant(t => Color.Lerp(t.Fog, lit(t), 0.8f))
        };

        static void ShipShape(Transform on, int kind, Material[] tone, Material port, Vector3 sun, Vector3 at, Quaternion turn, float size)
        {
            Transform t = Joint(on, at);
            t.localRotation = turn;
            t.localScale = Vector3.one * size;
            Vector3 from = Quaternion.Inverse(turn) * sun;
            Relief(t, Fleet[kind][0], tone, from);
            Relief(t, Fleet[kind][1], tone, from);
            MeshKit.Child(t, "Ports", Fleet[kind][2], port, Vector3.zero, Vector3.zero);
        }

        /// <summary>The gaol: hulks made fast in tiers on both sides of a guard tower, bows out, gangways between, and the lamp at the head of it.</summary>
        Transform Gaol()
        {
            Transform end = Node("The Gaol", Vector3.zero);
            Material[] tone = Tones(t => Color.Lerp(t.Rock, new Color(0.7f, 0.8f, 0.9f), 0.35f));
            Material port = Distant(t => Warm * 1.3f);
            var sun = new Vector3(-0.55f, 0.65f, -0.55f);
            Sculpt s = new Sculpt(), l = new Sculpt();
            // The tower: a stem of blocks each a little narrower, flying galleries, the lamp room.
            float y = -46f;
            for (int i = 0; i < 7; i++)
            {
                float w = 17f - i * 1.5f, h = 13f - i * 0.4f;
                s.Box(new Vector3(0f, y + h * 0.5f, 0f), new Vector3(w, h, w)).Box(new Vector3(0f, y + h, 0f), new Vector3(w + 3.4f, 1f, w + 3.4f));
                for (int k = -1; k <= 1; k += 2) s.Box(new Vector3(k * w * 0.4f, y + h * 0.5f, -w * 0.5f - 0.5f), new Vector3(1.4f, h, 1.4f));
                for (int k = 0; k < 6; k++) if (Hash(k, i + 40) < 0.5f) l.Box(new Vector3((k % 3 - 1) * w * 0.2f, y + 3.5f + k / 3 * 4.4f, -w * 0.5f - 0.2f), new Vector3(1.4f, 0.8f, 0.3f));
                y += h;
            }
            s.Rod(new Vector3(0f, y, 0f), new Vector3(0f, y + 3f, 0f), 7f, 10).Rod(new Vector3(0f, y + 7f, 0f), new Vector3(0f, y + 9f, 0f), 6.6f, 10, 2f).Beam(new Vector3(0f, y + 9f, 0f), new Vector3(0f, y + 18f, 0f), 0.7f);
            var lampRoom = new Sculpt().Rod(new Vector3(0f, y + 3f, 0f), new Vector3(0f, y + 7f, 0f), 5f, 10);
            MeshKit.Child(end, "Lamp Room", lampRoom.Done("gaol lamp"), Distant(t => Color.Lerp(Signal, Color.white, 0.4f) * 1.7f), Vector3.zero, Vector3.zero);
            for (int tier = 0; tier < 4; tier++)
                for (int k = -1; k <= 1; k += 2)
                {
                    float at = -32f + tier * 17f, reach = 15f + 5f * Hash(tier, k + 44), size = 1.35f - 0.1f * tier;
                    // Broadside on, made fast by the stern; a second one beyond it lower down.
                    for (int n = 0; n < (tier < 2 ? 2 : 1); n++)
                    {
                        float x = k * (reach + Bow * size + n * (Bow * 2f * size + 5f));
                        ShipShape(end, (tier + n + (k > 0 ? 1 : 0)) % 3, tone, port, sun, new Vector3(x, at + n * 3f, 2f * tier), Quaternion.Euler((Hash(tier, n + 46) - 0.5f) * 14f * -k, 0f, 0f) * Quaternion.Euler(0f, k * 90f, 0f), size);
                    }
                    Lattice(s, new Vector3(k * 7f, at + 5f, -2f), new Vector3(k * (reach + 6f), at + 5f, -2f), 2f, 2f, 0.5f, 5);
                    Cable(s, new Vector3(k * 6f, at + 26f, -2f), new Vector3(k * (reach + 34f), at + 7f, -2f), 3f, 0.4f, 8);
                }
            Relief(end, s.Done("gaol"), tone, sun);
            MeshKit.Child(end, "Lights", l.Done("gaol lights"), port, Vector3.zero, Vector3.zero);
            Veil v0 = Before(end);
            v0.Glow(new Vector3(0f, y + 5f, -14f), new Vector3(34f, 34f, 1f), t => Signal * 0.55f);
            v0.Glow(new Vector3(0f, y + 5f, -15f), new Vector3(130f, 9f, 1f), t => Signal * 0.2f);
            return end;
        }

        // ---------------------------------------------------------------- the ship you fly through

        /// <summary>A hulk that has parted amidships: you go in at the break, down the empty shell of it, and out where its bow was.</summary>
        async void BrokenHull()
        {
            Transform g = Node("Broken Hull", Vector3.zero);
            const int around = 16, frames = 8;
            const float r = 17.2f, step = 3.7f;
            Vector3 At(int i, float out01, float z) => Around((i + 0.5f) * Tunnel.TwoPi / around, r + out01, z);
            Put(g, "Frames", Hull(0.4f, 0.2f), s =>
            {
                for (int f = 0; f < frames; f++)
                    for (int i = 0; i < around; i++)
                    {
                        if ((f == 0 || f == frames - 1) && Hash(i, f + 60) < 0.3f) continue;
                        s.Beam(At(i, 0f, f * step), At(i + 1, 0f, f * step), f % 3 == 0 ? 1.5f : 0.9f);
                    }
                for (int i = 0; i < around; i += 2) s.Beam(At(i, 0.4f, -1.5f - 3f * Hash(i, 62)), At(i, 0.4f, (frames - 1) * step + 3f * Hash(i, 63)), 0.7f);
            });
            Material[] skin = { Hull(0.55f), Hull(0.5f, 0.5f) };
            for (int m = 0; m < 2; m++)
            {
                await Slices.Breath;
                int which = m;
                Put(g, "Shell", skin[m], s =>
                {
                    for (int i = 0; i < around; i++)
                        for (int f = -1; f < frames; f++)
                        {
                            float gone = f < 0 || f == frames - 1 ? 0.55f : 0.2f, h = Hash(i + 20, f + 65);
                            if (h < gone || (Hash(i, f + 70) < 0.35f ? 1 : 0) != which) continue;
                            // At the ends what is left of a plate is torn to a point, and curls out.
                            bool torn = f < 0 || f == frames - 1;
                            float z0 = f * step, z1 = z0 + step, curl = torn ? 1.6f * h : 0f;
                            if (f < 0) s.Sheet(Vector3.Lerp(At(i, 1f + curl, z0), At(i + 1, 1f + curl, z0), h), Vector3.Lerp(At(i, 1f + curl, z0), At(i + 1, 1f + curl, z0), h + 0.12f), At(i + 1, 1f, z1), At(i, 1f, z1));
                            else if (torn) s.Sheet(At(i, 1f, z0), At(i + 1, 1f, z0), Vector3.Lerp(At(i, 1f + curl, z1), At(i + 1, 1f + curl, z1), h + 0.1f), Vector3.Lerp(At(i, 1f + curl, z1), At(i + 1, 1f + curl, z1), h));
                            else s.Sheet(At(i, 1f, z0), At(i + 1, 1f, z0), At(i + 1, 1f, z1), At(i, 1f, z1));
                        }
                });
            }
            // What stands on it and hangs under it: cell houses over, and a keel below. Nothing out to the sides, where the others pass.
            Put(g, "Upperworks", Hull(0.46f), s =>
            {
                for (int i = 0; i < 3; i++)
                {
                    float z = 3f + i * 8.5f, h = 5f + 4f * (i % 2);
                    s.Box(new Vector3(0f, 18.6f + h * 0.5f, z), new Vector3(17f - 3f * i, h, 7.4f)).Box(new Vector3(0f, 19f + h, z), new Vector3(18.4f - 3f * i, 0.6f, 8.2f));
                    s.Rod(new Vector3(-3f, 19f + h, z), new Vector3(-3.4f, 25f + h, z), 1.5f, 9, 1.2f);
                }
                s.Box(new Vector3(0f, -21f, 13f), new Vector3(4f, 6f, 25f)).Box(new Vector3(0f, -24.6f, 14f), new Vector3(2f, 3f, 19f));
                for (int k = -1; k <= 1; k += 2) s.Box(new Vector3(k * 11f, -16.8f, 13f), new Vector3(1.4f, 5f, 21f), Quaternion.Euler(0f, 0f, k * 34f));
            });
            Put(g, "Chains", Solid(t => t.Rock * 0.62f, 0.08f), s =>
            {
                for (int k = -1; k <= 1; k += 2)
                {
                    Chain(s, new Vector3(k * 7f, 20f, 0f), new Vector3(k * 15f, 78f, -8f), 0f, 3f);
                    Chain(s, new Vector3(k * 3f, -23f, 4f), new Vector3(k * 19f, -84f, 2f), 0f, 3f);
                }
            });
            Put(g, "Ports", Shine(t => Warm * 1.6f), s => { for (int i = 0; i < 12; i++) if (i % 5 != 1) s.Box(new Vector3((i % 6 - 2.5f) * 2.5f, 20.4f + i / 6 * 1.7f, -0.76f), new Vector3(1.1f, 0.7f, 0.1f)); });
            await Slices.Breath;
            for (int i = 0; i < 6; i++) Light(g, At(i * 2 + i / 3 * 2, -0.6f, 1f + i * 4f), 0.6f, i % 2 == 0 ? Sodium : Red, i * 0.17f, i % 2 == 0 ? 0.9f : 0.4f);
            await Slices.Breath;
            Portal(g);
        }

        // ---------------------------------------------------------------- the Cell Stacks

        async void Stacks()
        {
            Material block = Hull(0.5f), old = Hull(0.44f, 0.5f), iron = Hull(0.3f), lit = Shine(t => Sodium * 1.5f), cold = Shine(t => new Color(0.6f, 0.78f, 0.9f) * 0.9f), dark = Solid(t => t.Background * 0.8f, 0.02f);
            Material[] mats = { block, old, iron, lit, cold, dark };
            const int bays = 8;
            const float bay = Span / bays;
            Mesh[][] under = { Tier(bay, 0), Tier(bay, 1), Tier(bay, 2) }, over = { Racks(bay, 0), Racks(bay, 1) }, side = { Terrace(bay, 0), Terrace(bay, 1) };
            for (int i = 0; i < bays; i++)
            {
                await Slices.Breath;
                Transform t = Node("Cell Stacks", Vector3.zero);
                Hangs(t, under[i % 3]);
                Transform r = Node("Hanging Cells", Vector3.zero);
                Hangs(r, over[i % 2]);
                for (int k = -1; k <= 1; k += 2)
                {
                    Transform w = Joint(t, Vector3.zero);
                    w.localRotation = Quaternion.Euler(0f, k > 0 ? 0f : 180f, 0f);
                    Hangs(w, side[(i + (k > 0 ? 1 : 0)) % 2]);
                }
                for (int k = -1; k <= 1; k += 2) Part(t, "Glow", Look.HaloCard, Look.Halo(Sodium, 0.2f), new Vector3(k * 5f, -24f, 0f), Vector3.zero, new Vector3(13f, 9f, 1f));
                Light(r, i % 2 == 0 ? new Vector3(-14f, 26.7f, -5f) : new Vector3(3f, 25.7f, 3f), 0.7f, Red, i * 0.3f, 0.5f);
                Stand(t, 0f, 0f, Back + (i + 0.5f) * bay);
                Stand(r, 0f, 0f, Back + (i + 0.5f) * bay);
            }
            void Hangs(Transform on, Mesh[] m) { for (int k = 0; k < mats.Length; k++) if (m[k].vertexCount > 0) Part(on, "Cells", m[k], mats[k], Vector3.zero, Vector3.zero, Vector3.one); }
        }

        /// <summary>The front of a cell, looking along way: a dark mouth or a lit one, and its bars before it.</summary>
        static void Cell(Sculpt[] s, Vector3 at, Vector3 way, float wide, float high, float chance)
        {
            Quaternion q = Quaternion.LookRotation(way);
            s[chance < 0.2f ? 3 : chance < 0.26f ? 4 : 5].Box(at + way * 0.03f, new Vector3(wide, high, 0.06f), q);
            for (int i = 0; i < 4; i++) s[2].Box(at + q * new Vector3((i - 1.5f) * wide * 0.25f, 0f, 0.16f), new Vector3(0.12f, high, 0.12f), q);
        }

        static Sculpt[] Six() { var s = new Sculpt[6]; for (int i = 0; i < 6; i++) s[i] = new Sculpt(); return s; }
        static Mesh[] All(Sculpt[] s, string name) { var m = new Mesh[s.Length]; for (int i = 0; i < m.Length; i++) m[i] = s[i].Done(name + "-" + i); return m; }

        /// <summary>A bay of the stacks below: two terraces of cells with a deep yard down the middle, whose walls are cell doors. Its roofs lie at -20 and under.</summary>
        static Mesh[] Tier(float bay, int kind)
        {
            Sculpt[] s = Six();
            const float yard = 8.5f, foot = -45f;
            for (int k = -1; k <= 1; k += 2)
            {
                for (int row = 0; row < 3; row++)
                {
                    // Blocks set side by side going out, no two rows of one height.
                    float x = k * (yard + 6f + row * 14f), top = -20.6f - 1.9f * ((row + kind) % 3), z = 0f;
                    for (int n = 0; n < 2; n++)
                    {
                        float high = top - (Hash(row * 2 + n, kind + k + 3) < 0.4f ? 1.3f : 0f), deep = bay * 0.5f - 0.9f;
                        z = (n - 0.5f) * bay * 0.5f;
                        Sculpt skin = s[Hash(row + n * 3, kind * 2 + k + 7) < 0.4f ? 1 : 0];
                        skin.Box(new Vector3(x, (high + foot) * 0.5f, z), new Vector3(12f, high - foot, deep));
                        // The roof: a raised lip, hatches, a vent, a duct across.
                        for (int e = -1; e <= 1; e += 2) s[2].Box(new Vector3(x + e * 5.8f, high + 0.25f, z), new Vector3(0.4f, 0.6f, deep)).Box(new Vector3(x, high + 0.25f, z + e * (deep * 0.5f - 0.2f)), new Vector3(12f, 0.6f, 0.4f));
                        for (int h = 0; h < 4; h++) s[2].Box(new Vector3(x + (h % 2 - 0.5f) * 6f, high + 0.2f, z + (h / 2 - 0.5f) * 5.4f), new Vector3(2.2f, 0.5f, 2.2f));
                        skin.Rod(new Vector3(x + 1f, high, z), new Vector3(x + 1f, high + 1.3f, z), 0.8f, 8).Box(new Vector3(x - 1.6f, high + 0.4f, z), new Vector3(0.9f, 0.8f, deep));
                        // Cells on the ends that look down the lane.
                        for (int c = 0; c < 6; c++) Cell(s, new Vector3(x + (c % 3 - 1) * 3.7f, high - 2.2f - c / 3 * 3.6f, z - deep * 0.5f), Vector3.back, 2.4f, 2.2f, Hash(c + row * 6 + n * 18, kind + k + 10));
                    }
                }
                // The yard's wall: four floors of doors, a gallery along each with its rail, and a stair.
                for (int f = 0; f < 4; f++)
                {
                    float y = -25.6f - f * 4.6f;
                    s[2].Box(new Vector3(k * (yard - 0.8f), y - 1.7f, 0f), new Vector3(1.8f, 0.25f, bay)).Box(new Vector3(k * (yard - 1.6f), y - 0.5f, 0f), new Vector3(0.1f, 0.1f, bay));
                    for (int c = 0; c < 9; c++)
                    {
                        float z = (c - 4f) * bay / 9f;
                        Cell(s, new Vector3(k * yard, y, z), Vector3.left * k, 1.7f, 2.7f, Hash(c + f * 9, kind * 2 + k + 20) * 0.8f);
                        s[2].Box(new Vector3(k * (yard - 1.6f), y - 1.1f, z), new Vector3(0.12f, 1.2f, 0.12f));
                    }
                }
            }
            s[1].Box(new Vector3(0f, foot + 0.5f, 0f), new Vector3(18f, 1f, bay));
            // A catwalk over the yard, and wire across.
            float at = (kind - 1) * bay * 0.25f;
            s[2].Box(new Vector3(0f, -21.6f, at), new Vector3(17f, 0.3f, 2f));
            for (int e = -1; e <= 1; e += 2) s[2].Box(new Vector3(0f, -20.5f, at + e), new Vector3(17f, 0.12f, 0.12f)).Box(new Vector3(0f, -21f, at + e), new Vector3(17f, 0.1f, 0.1f));
            for (int i = 0; i < 5; i++) s[2].Box(new Vector3(0f, -22.2f, (i - 2f) * bay / 5f), new Vector3(17f, 0.08f, 0.08f));
            for (int i = 0; i < 3; i++) s[3].Box(new Vector3((i - 1f) * 5f, -21.9f, at), new Vector3(1.4f, 0.2f, 0.5f));
            return All(s, "tier");
        }

        /// <summary>A bay of what hangs over the lane: a pair of girders with their cross rails, and cells slung from them on chains.</summary>
        static Mesh[] Racks(float bay, int kind)
        {
            Sculpt[] s = Six();
            for (int k = -1; k <= 1; k += 2)
            {
                Lattice(s[2], new Vector3(k * 15f, 42f, -bay * 0.5f), new Vector3(k * 15f, 42f, bay * 0.5f), 3f, 4.4f, 0.7f, 6);
                Lattice(s[2], new Vector3(k * 40f, 46f, -bay * 0.5f), new Vector3(k * 40f, 46f, bay * 0.5f), 3f, 4.4f, 0.7f, 6);
            }
            Lattice(s[2], new Vector3(-58f, 47f, 0f), new Vector3(58f, 47f, 0f), 3.4f, 4f, 0.8f, 22);
            (float x, float y, float z)[] hung = kind == 0 ? new[] { (-14f, 31f, -5f), (15f, 33f, 6f), (-40f, 36f, 4f) } : new[] { (3f, 30f, 3f), (-17f, 34f, -7f), (40f, 37f, -4f) };
            for (int i = 0; i < hung.Length; i++)
            {
                var h = new Vector3(hung[i].x, hung[i].y, hung[i].z);
                Quaternion q = Quaternion.Euler(0f, 6f * (i - 1), 3f * (1 - i));
                s[i % 2].Box(h, new Vector3(11f, 7f, 10f), q);
                for (int e = 0; e < 4; e++)
                {
                    var corner = new Vector3((e % 2 * 2 - 1) * 5.4f, 0f, (e / 2 * 2 - 1) * 4.9f);
                    s[2].Box(h + q * corner, new Vector3(0.9f, 7.6f, 0.9f), q);
                    Vector3 eye = h + q * (corner + Vector3.up * 3.8f);
                    s[2].Beam(eye, new Vector3(h.x + corner.x * 0.3f, 45f, h.z + corner.z * 0.4f), 0.34f);
                }
                for (int c = 0; c < 6; c++)
                {
                    float how = Hash(c + i * 6, kind + 30);
                    Cell(s, h + q * new Vector3((c % 3 - 1) * 3.3f, 1.6f - c / 3 * 3.3f, -5f), q * Vector3.back, 2.2f, 2.2f, how);
                }
                // The floor of it is a grating with a lamp in it, which is what is seen from below.
                for (int c = 0; c < 6; c++) s[2].Box(h + q * new Vector3((c - 2.5f) * 1.8f, -3.7f, 0f), new Vector3(0.3f, 0.5f, 10f), q);
                s[3].Box(h + q * new Vector3(0f, -3.6f, 0f), new Vector3(1.2f, 0.2f, 4f), q);
            }
            return All(s, "racks");
        }

        /// <summary>A bay of the far wall on the right: seven floors of cells between piers, standing well out beyond where the hulks go by.</summary>
        static Mesh[] Terrace(float bay, int kind)
        {
            Sculpt[] s = Six();
            const float x = 60f;
            s[0].Box(new Vector3(x + 7f, 2f, 0f), new Vector3(13f, 100f, bay));
            for (int e = -1; e <= 1; e += 2) s[1].Box(new Vector3(x - 0.4f, 2f, e * bay * 0.5f), new Vector3(3f, 100f, 1.8f));
            for (int f = 0; f < 10; f++)
            {
                float y = -34f + f * 7.4f;
                s[2].Box(new Vector3(x - 0.8f, y - 2.7f, 0f), new Vector3(3.4f, 0.5f, bay));
                for (int c = 0; c < 4; c++) Cell(s, new Vector3(x + 0.4f, y, (c - 1.5f) * bay * 0.22f), Vector3.left, 3.8f, 4.2f, Hash(c + f * 4, kind + 34));
            }
            return All(s, "terrace");
        }

        /// <summary>The watch: a round of cells seven floors high, all of them open to one dark tower in the middle, and its lamp.</summary>
        Transform Watch()
        {
            Transform end = Node("The Watch", Vector3.zero);
            Material[] tone = Tones(t => Color.Lerp(t.Rock, t.Accent, 0.3f));
            Sculpt wall = new Sculpt(), s = new Sculpt(), l = new Sculpt(), dim = new Sculpt();
            const int sides = 26, floors = 9;
            Vector3 On(float i, float r, float y) { float a = Mathf.Lerp(-1.35f, 1.35f, i / sides); return new Vector3(Mathf.Sin(a) * r * 1.25f, y, Mathf.Cos(a) * r - 30f); }
            for (int f = 0; f <= floors; f++)
                for (int i = 0; i < sides; i++)
                {
                    float y = -42f + f * 10f;
                    Vector3 p = On(i, 60f, y), q = On(i + 1, 60f, y), m = On(i + 0.5f, 60f, y + 5f);
                    // The floor's edge, then the cell behind it and the pier between it and the next.
                    wall.Beam(p, q, 1.6f);
                    if (f == floors) continue;
                    wall.Beam(p, p + Vector3.up * 10f, 1.4f);
                    Vector3 back = new Vector3(0f, 0f, 3f);
                    wall.Face(p + back, q + back, q + back + Vector3.up * 10f, p + back + Vector3.up * 10f, Vector3.back);
                    float on = Hash(i, f + 80);
                    if (on < 0.3f) (on < 0.17f ? l : dim).Box(m + Vector3.forward, new Vector3((q - p).magnitude * 0.5f, 4.6f, 0.4f), Quaternion.LookRotation(Vector3.Cross(Vector3.up, q - p)));
                }
            // The tower: a stem, a fighting top, a slit all the way round it.
            s.Rod(new Vector3(0f, -60f, -16f), new Vector3(0f, 14f, -16f), 7f, 12, 5f);
            for (int i = 0; i < 8; i++) { Vector3 o = Quaternion.Euler(0f, i * 45f, 0f) * Vector3.forward; s.Beam(new Vector3(0f, 2f, -16f) + o * 5f, new Vector3(0f, 14f, -16f) + o * 11f, 1f); }
            s.Rod(new Vector3(0f, 14f, -16f), new Vector3(0f, 18f, -16f), 11.5f, 12).Rod(new Vector3(0f, 21f, -16f), new Vector3(0f, 24f, -16f), 12f, 12, 9f).Rod(new Vector3(0f, 24f, -16f), new Vector3(0f, 30f, -16f), 5f, 12, 3.6f).Beam(new Vector3(0f, 30f, -16f), new Vector3(0f, 44f, -16f), 0.7f);
            for (int i = 0; i < 5; i++) s.Hoop(new Vector3(0f, -48f + i * 11f, -16f), Vector3.right, Vector3.forward, 7.4f - i * 0.2f, 0.7f, 18, 4);
            Lattice(s, new Vector3(-6f, -8f, -16f), On(3f, 58f, -8f), 2.4f, 2.4f, 0.6f, 12);
            Lattice(s, new Vector3(6f, -18f, -16f), On(sides - 4f, 58f, -18f), 2.4f, 2.4f, 0.6f, 12);
            Relief(end, wall.Done("watch wall"), new[] { tone[0], tone[1], tone[2], tone[2] }, new Vector3(0f, 0.75f, -0.6f), 0.12f);
            Relief(end, s.Done("watch tower"), new[] { tone[0], tone[0], tone[1], tone[3] }, new Vector3(0.7f, 0.6f, 0.2f), 0.05f);
            MeshKit.Child(end, "Lit Cells", l.Done("watch cells"), Distant(t => t.Accent * 1.35f), Vector3.zero, Vector3.zero);
            MeshKit.Child(end, "Dim Cells", dim.Done("watch dim cells"), Distant(t => Color.Lerp(t.Fog, t.Accent, 0.35f)), Vector3.zero, Vector3.zero);
            MeshKit.Child(end, "Slit", new Sculpt().Rod(new Vector3(0f, 18f, -16f), new Vector3(0f, 21f, -16f), 10.4f, 12).Done("watch slit"), Distant(t => Color.Lerp(Signal, Color.white, 0.4f) * 1.8f), Vector3.zero, Vector3.zero);
            Veil v0 = Before(end);
            v0.Glow(new Vector3(0f, 19.5f, -32f), new Vector3(120f, 14f, 1f), t => Signal * 0.32f);
            v0.Glow(new Vector3(0f, 19.5f, -33f), new Vector3(36f, 30f, 1f), t => Signal * 0.4f);
            v0.Glow(new Vector3(0f, -26f, -31f), new Vector3(140f, 60f, 1f), t => t.Accent * 0.12f);
            return end;
        }

        // ---------------------------------------------------------------- the grille

        /// <summary>The way out of the prison: two gate towers, a guardroom between their heads, and the grille drawn up over it.</summary>
        async void Grille()
        {
            Transform g = Node("Grille", Vector3.zero);
            Material plate = Solid(t => new Color(0.24f, 0.25f, 0.25f), 0.08f, Surface.Plate, 7f), iron = Solid(t => new Color(0.13f, 0.135f, 0.15f), 0.08f, Surface.Plate, 5f), rust = Solid(t => new Color(0.24f, 0.15f, 0.11f), 0.08f, Surface.Plate, 5f);
            Put(g, "Towers", plate, s =>
            {
                for (int k = -1; k <= 1; k += 2)
                {
                    s.Box(new Vector3(k * 17.8f, -6f, 4f), new Vector3(4.6f, 92f, 12f)).Box(new Vector3(k * 18.3f, 42f, 4f), new Vector3(6.6f, 5f, 14f));
                    for (int i = 0; i < 9; i++) s.Box(new Vector3(k * 17.9f, -46f + i * 10.6f, 4f), new Vector3(5.2f, 0.9f, 12.8f));
                }
                s.Box(new Vector3(0f, 21.4f, 3f), new Vector3(32f, 5.6f, 9f)).Box(new Vector3(0f, 24.7f, 3f), new Vector3(33f, 0.8f, 10.4f)).Box(new Vector3(0f, -22f, 4f), new Vector3(32f, 4f, 12f));
            });
            Put(g, "Bars", iron, s =>
            {
                // Drawn up behind the guardroom, in its slots, with its points just showing under.
                for (int i = 0; i < 13; i++) { float x = (i - 6f) * 2.45f; s.Beam(new Vector3(x, 18.4f, 9.2f), new Vector3(x, 47f, 9.2f), 0.75f); s.Rod(new Vector3(x, 18.6f, 9.2f), new Vector3(x, 16.9f, 9.2f), 0.5f, 4, 0.05f); }
                for (int i = 0; i < 6; i++) s.Beam(new Vector3(-15.5f, 20f + i * 5.2f, 9.2f), new Vector3(15.5f, 20f + i * 5.2f, 9.2f), 0.9f);
                for (int k = -1; k <= 1; k += 2) s.Rod(new Vector3(k * 10f, 49f, 4f), new Vector3(k * 14.6f, 49f, 4f), 2.6f, 12).Beam(new Vector3(k * 12f, 49f, 6.6f), new Vector3(k * 12f, 45f, 9.2f), 0.6f);
                Lattice(s, new Vector3(-17f, 49f, 4f), new Vector3(17f, 49f, 4f), 3f, 3f, 0.6f, 9);
            });
            Put(g, "Boom Chains", rust, s =>
            {
                for (int k = -1; k <= 1; k += 2)
                {
                    Chain(s, new Vector3(k * 19f, 40f, -4f), new Vector3(k * 62f, 86f, -6f), 0f, 3.4f);
                    Chain(s, new Vector3(k * 19f, -30f, -4f), new Vector3(k * 66f, -50f, -8f), 3f, 3.4f);
                }
            });
            Put(g, "Guardroom", Shine(t => Warm * 1.6f), s => { for (int i = 0; i < 9; i++) if (i != 2 && i != 6) s.Box(new Vector3((i - 4f) * 3.1f, 21.6f, -1.56f), new Vector3(1.9f, 1.3f, 0.1f)); for (int k = -1; k <= 1; k += 2) for (int i = 0; i < 6; i++) if (Hash(i, k + 90) < 0.6f) s.Box(new Vector3(k * 17.6f, -26f + i * 11f, -2.05f), new Vector3(1.2f, 1.6f, 0.1f)); });
            for (int k = -1; k <= 1; k += 2)
            {
                await Slices.Breath;
                Light(g, new Vector3(k * 17.6f, 12f, -3f), 1f, Signal, 0.25f + 0.25f * k, 0.6f);
                Light(g, new Vector3(k * 17.6f, -10f, -3f), 1f, Signal, 0.25f + 0.25f * k, 0.6f);
                Light(g, new Vector3(k * 18.3f, 46f, -3f), 0.9f, Red, 0.5f, 0.4f);
            }
            await Slices.Breath;
            Portal(g);
        }

        // ---------------------------------------------------------------- the Dragging Ground

        static readonly float[] Furrow = { -13f, 4f, 15f, -61f, 63f };
        readonly List<(MeshRenderer R, Item It, float Late, float Strong)> puffs = new List<(MeshRenderer, Item, float, float)>();
        District ground;

        /// <summary>The height of the plain across the lane, a way along it.</summary>
        static float Land(float x, float u)
        {
            float out01 = Mathf.Max(0f, Mathf.Abs(x) - 70f), y = -23.4f + 0.7f * Mathf.Sin(x * 0.21f + u * Tunnel.TwoPi) + 0.5f * Mathf.Sin(x * 0.47f - u * Tunnel.TwoPi * 3f) + 0.012f * out01 * out01 * (0.7f + 0.3f * Mathf.Sin(u * Tunnel.TwoPi * 2f + Mathf.Sign(x)));
            for (int i = 0; i < Furrow.Length; i++)
            {
                // A trench, and what was turned out of it heaped along both lips.
                float wide = i > 2 ? 4.4f : 2.3f, d = Mathf.Abs(x - Furrow[i]) / wide;
                if (d < 1f) y -= wide * 0.9f * (1f - d * d);
                else if (d < 2.2f) y += wide * 0.42f * Mathf.Sin((d - 1f) / 1.2f * Mathf.PI) * (0.7f + 0.3f * Mathf.Sin(u * Tunnel.TwoPi * 9f + i));
            }
            return y;
        }

        async void DraggingGround()
        {
            ground = Making;
            Material[] soil = { Solid(t => t.Rock * 0.4f, 0.1f, Surface.Rock, 16f), Solid(t => t.Rock * 0.62f, 0.1f, Surface.Rock, 11f), Solid(t => t.Rock * 0.27f, 0.1f, Surface.Rock, 9f) };
            // Points closest together where the furrows are.
            var across = new List<float>();
            await Slices.Breath;
            for (float x = -140f; x <= 140.1f; x += Mathf.Abs(x) < 25f || Mathf.Abs(Mathf.Abs(x) - 62f) < 13f ? 1.6f : 5f) across.Add(x);
            const int rows = 30;
            await Slices.Breath;
            Length[] plain = Loft("Plain", Span * 0.5f, rows, r => { var o = new Vector2[across.Count]; for (int i = 0; i < o.Length; i++) o[i] = new Vector2(across[i], Land(across[i], r / (float)rows)); return o; },
                soil, (r, e) => { float x = (across[e] + across[e + 1]) * 0.5f; foreach (float f in Furrow) { float w = Mathf.Abs(f) > 30f ? 4.4f : 2.3f, d = Mathf.Abs(x - f) / w; if (d < 0.8f) return 2; if (d < 2.2f) return 1; } return 0; }, 1f);
            var smooth = new Mesh[plain.Length];
            await Slices.Breath;
            for (int i = 0; i < plain.Length; i++) smooth[i] = plain[i].Mesh;
            await Slices.Breath;
            Modelling.Smooth(smooth);

            Material[] hull = { Hull(0.5f), Hull(0.46f, 0.5f), Hull(0.4f) };
            Material iron = Hull(0.36f), port = Shine(t => Warm * 1.5f), link = Solid(t => t.Rock * 0.55f, 0.08f), scoured = Solid(t => Color.Lerp(t.Rock, Color.white, 0.2f) * 0.72f, 0.1f, Surface.Plate, 5f);
            // The hulks still under tow by their own weight: each goes ahead of its anchor, and the anchor ploughs.
            for (int i = 0; i < 6; i++)
            {
                await Slices.Breath;
                float s = i % 2 * 2f - 1f, x = Furrow[i % 2 == 0 ? 3 : 4], high = 26f + 9f * (i % 3);
                Transform t = Node("Dragging Hulk", Vector3.zero);
                Ship(t, i % 3, hull[(i + 1) % 3], iron, port, new Vector3(s * 9f, high, 21f), Quaternion.Euler(-9f, s * 5f, s * 9f), 1.35f);
                Put(t, "Chain", link, k => Chain(k, new Vector3(0f, -21.5f, -13f), new Vector3(s * 8f, high - 4f, 8f), 1.4f, 2.6f));
                Put(t, "Anchor", scoured, k => Anchor(k, new Vector3(0f, -25.5f, -22f), Quaternion.Euler(66f, 0f, 0f), 1.5f));
                Item it = Stand(t, x, 0f, Back + (i + 0.5f) * Span / 6f);
                for (int c = 0; c < 4; c++) Puff(t, it, c, new Vector3((c % 2 - 0.5f) * 8f, -18f + 2.5f * c, -27f - 7f * c), 9f + 3f * c, 0.5f - 0.08f * c);
                Light(t, new Vector3(s * 9f, high + 13f, 12f), 0.9f, Red, i * 0.23f, 0.4f);
            }
            // Overhead, ones that have snapped theirs, with the ends hanging.
            for (int i = 0; i < 4; i++)
            {
                await Slices.Breath;
                float s = i % 2 * 2f - 1f;
                Transform t = Node("Loose Hulk", Vector3.zero);
                Ship(t, (i + 1) % 3, hull[i % 3], iron, port, Vector3.zero, Quaternion.Euler(5f, s * 24f, s * -16f), 1.15f);
                Put(t, "Chain", link, k => Chain(k, new Vector3(1f, -4f, 10f), new Vector3(-3f, -17f, 7f), 0f, 2f));
                Stand(t, s * (15f + 5f * (i / 2)), 46f + 4f * (i % 3), Back + (i + 0.3f) * Span / 4f);
            }
            // On the ground: anchors that let go and lie in their furrows with a length of chain behind them, and pieces of ship.
            await Slices.Breath;
            Mesh dropped = new Sculpt().Done("none"), chain = dropped;
            await Slices.Breath;
            { var a = new Sculpt(); Anchor(a, new Vector3(0f, -0.4f, 0f), Quaternion.Euler(78f, 0f, 14f), 0.95f); dropped = a.Done("dropped anchor"); }
            await Slices.Breath;
            { var c = new Sculpt(); Vector3 last = new Vector3(0.6f, 1.2f, 9f); for (int n = 1; n < 6; n++) { var p = new Vector3(1.1f * Mathf.Sin(n * 1.7f), 0.2f, 9f + n * 4.2f); Chain(c, last, p, 0f, 1.5f); last = p; } chain = c.Done("dropped chain"); }
            for (int i = 0; i < 7; i++)
            {
                await Slices.Breath;
                Transform t = Node("Dropped Anchor", Vector3.zero);
                Part(t, "Anchor", dropped, scoured, Vector3.zero, Vector3.zero, Vector3.one);
                Part(t, "Chain", chain, link, Vector3.zero, Vector3.zero, Vector3.one);
                Item it = Stand(t, Furrow[i % 3], -24.4f, Back + (i + 0.5f) * Span / 7f);
                if (i % 2 == 0) Puff(t, it, i, new Vector3(1f, 2.5f, -4f), 7f, 0.3f);
            }
            for (int i = 0; i < 8; i++)
            {
                await Slices.Breath;
                // Half buried, and low enough that the stage's own hulks go by over them.
                float s = i % 2 * 2f - 1f, x = s * (27f + 9f * Hash(i, 95));
                Transform t = Node("Buried Hulk", Vector3.zero);
                Ship(t, i % 3, hull[i % 3], iron, port, Vector3.zero, Quaternion.Euler(4f, i * 55f, s * (18f + 30f * Hash(i, 96))), 0.55f);
                Stand(t, x, -24.6f, Back + (i + 0.2f) * Span / 8f);
            }
            Material rock = soil[0];
            for (int i = 0; i < 30; i++)
            {
                await Slices.Breath;
                float x = (Hash(i, 97) - 0.5f) * 100f, size = 0.8f + 2.6f * Hash(i, 98) * Hash(i, 99);
                Stream("Boulder", Crag(i % 7, 2), rock, new Vector3(x, -23.2f, Back + (i + 0.5f) * Span / 30f), new Vector3(Hash(i, 100), Hash(i, 101), Hash(i, 102)) * 360f, Vector3.one * size);
            }
            // Dust the ploughing has thrown up, lying low along the furrows.
            for (int i = 0; i < 16; i++)
            {
                await Slices.Breath;
                float size = 6f + 5f * Hash(i, 103);
                Transform t = Node("Dust", Vector3.zero);
                Item it = Stream(t, new Vector3(Furrow[i % 3] + 6f * (Hash(i, 104) - 0.5f), -23f, Back + (i + 0.5f) * Span / 16f));
                Puff(t, it, i, new Vector3(0f, size * 0.28f, 0f), size, 0.28f);
            }
        }

        static Material dusty;

        void Puff(Transform on, Item it, int kind, Vector3 at, float size, float strong)
        {
            if (dusty == null) dusty = Look.Cloud(Color.white, false);
            puffs.Add((Part(on, "Dust", Look.CloudCard(kind), dusty, at, Vector3.zero, new Vector3(size, size * 0.6f, 1f)).GetComponent<MeshRenderer>(), it, kind * 0.7f + size, strong));
        }

        protected override void Moving(float dt)
        {
            if (ground == null || ground.Seen == null) return;
            Color c = Color.Lerp(ground.Seen.Fog, ground.Seen.Rock, 0.4f) * 1.15f;
            foreach (var p in puffs)
            {
                // Gone before it comes past the ship, and not there until it is well out of the haze.
                float z = p.It.Pos.z;
                c.a = p.Strong * (0.8f + 0.2f * Mathf.Sin(Clock * 0.9f + p.Late)) * Mathf.InverseLerp(-8f, 14f, z) * Mathf.InverseLerp(120f, 90f, z);
                Look.Fade(p.R, c, Color.black, 0.999f);
            }
        }

        /// <summary>
        /// The near side of a dead world, radius 1: plains and highlands, struck all over, the light going off it slowly at the edge of
        /// night. The bowls are only leaned into the light, not cut; a few young ones have thrown pale dust about them.
        /// </summary>
        static void World(Transform on, Material ramp, Vector3 sun)
        {
            const int strikes = 90, across = 280, along = 120;
            var at = new Vector3[strikes];
            float[] wide = new float[strikes], near = new float[strikes];
            for (int k = 0; k < strikes; k++)
            {
                float a = Hash(k, 110) * Tunnel.TwoPi, r = Mathf.Sqrt(Hash(k, 111)) * 0.97f;
                at[k] = new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, -Mathf.Sqrt(1f - r * r));
                wide[k] = 0.045f + 0.17f * Mathf.Pow(Hash(k, 112), 4f);
                near[k] = Mathf.Cos(wide[k] * (k % 11 == 0 ? 3.4f : 1.6f));
            }
            Mesh globe = Modelling.Sheet("world", across, along, (i, j) =>
            {
                float a = i * Tunnel.TwoPi / across, b = j * 1.72f / along;
                return new Vector3(Mathf.Cos(a) * Mathf.Sin(b), Mathf.Sin(a) * Mathf.Sin(b), -Mathf.Cos(b));
            }, Vector3.back);
            Modelling.Shade(on, globe, ramp, (p, _) =>
            {
                float day = Vector3.Dot(p, sun);
                if (day < -0.18f) return 0.05f;
                Vector3 n = p;
                float pale = 0f;
                for (int k = 0; k < strikes; k++)
                {
                    float c = Vector3.Dot(p, at[k]);
                    if (c <= near[k]) continue;
                    float u = Mathf.Acos(Mathf.Min(c, 1f)) / wide[k];
                    Vector3 away = (p - at[k] * c) / Mathf.Max(1e-4f, Mathf.Sqrt(1f - Mathf.Min(1f, c * c)));
                    // Down into the bowl, up its side, over the rim and out.
                    if (u < 1f) n -= away * (0.62f * u * u * Mathf.SmoothStep(1f, 0f, (u - 0.82f) / 0.18f));
                    else if (u < 1.6f) n += away * (0.34f * Mathf.Sin((u - 1f) / 0.6f * Mathf.PI));
                    if (u < 0.75f) pale -= 0.06f * (1f - u);
                    if (k % 11 == 0 && u > 0.9f) pale += 0.16f * Mathf.Pow(1f - (u - 0.9f) / 2.5f, 2f) * (0.6f + 0.8f * Mathf.PerlinNoise(Mathf.Atan2(away.y, away.x) * 4f + 9f, k));
                }
                float broad = Modelling.Noise(p * 1.7f, 12f), mid = Modelling.Noise(p * 4.6f, 35f), grain = Modelling.Noise(p * 13f, 71f);
                n += new Vector3(Modelling.Noise(p * 7f, 91f), Modelling.Noise(p * 7f, 118f), 0f) * 0.16f;
                float plains = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-0.08f, 0.16f, broad + 0.3f * mid));
                float ground = Mathf.Lerp(0.66f, 0.96f, plains) + 0.2f * mid * plains + 0.1f * grain + pale;
                float lit = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-0.1f, 0.95f, Vector3.Dot(n.normalized, sun))) * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-0.18f, 0.42f, day));
                return 0.05f + lit * ground;
            });
        }

        /// <summary>The loose line going away over the edge of the moon, chains trailing, black against the lit side of the world it goes round.</summary>
        Transform LooseLine()
        {
            Transform end = Node("The Loose Line", Vector3.zero);
            var sun = new Vector3(-0.86f, 0.42f, -0.3f);
            Transform w = Joint(end, new Vector3(26f, 14f, 40f));
            w.localScale = Vector3.one * 58f;
            Material dust = Ramp(t => Color.Lerp(t.Background, t.Fog, 0.3f) * 0.8f, t => Color.Lerp(t.Background, t.Fog, 0.62f), t => Color.Lerp(t.Fog, new Color(0.42f, 0.42f, 0.48f), 0.3f),
                t => Color.Lerp(t.Fog, new Color(0.62f, 0.59f, 0.57f), 0.62f), t => new Color(0.72f, 0.665f, 0.59f), t => new Color(0.9f, 0.82f, 0.69f));
            World(w, dust, sun.normalized);
            // The edge of the plain, in two ranks of low hills.
            Material[] hill = { Distant(t => Color.Lerp(t.Fog, t.Background, 0.35f)), Distant(t => Color.Lerp(t.Fog, t.Background, 0.62f)) };
            for (int rank = 0; rank < 2; rank++)
            {
                var h = new MeshKit();
                const int n = 60;
                float High(int i) => -24f - rank * 4f + 4f * (Mathf.PerlinNoise(i * 0.17f + rank * 20f, 3f) - 0.3f) + 0.0012f * (i - 30f) * (i - 30f) * 6f;
                for (int i = 0; i < n; i++)
                {
                    float x0 = (i - 30f) * 6f, x1 = x0 + 6f, z = 2f - rank * 6f;
                    h.Quad(new Vector3(x0, -80f, z), new Vector3(x1, -80f, z), new Vector3(x1, High(i + 1), z), new Vector3(x0, High(i), z), Vector3.back);
                }
                MeshKit.Child(end, "Hills", h.Build("moon edge"), hill[rank], Vector3.zero, Vector3.zero);
            }
            Material[] tone = { Distant(t => Color.Lerp(t.Background, t.Fog, 0.3f) * 0.8f), Distant(t => Color.Lerp(t.Background, t.Fog, 0.75f)), Distant(t => Color.Lerp(t.Fog, t.Accent, 0.22f)), Distant(t => Color.Lerp(t.Fog, t.Accent, 0.6f)) };
            Material port = Distant(t => Warm * 1.3f);
            var s = new Sculpt();
            (Vector3 at, float size, float turn)[] line = { (new Vector3(-52f, 27f, -8f), 1.15f, 100f), (new Vector3(-8f, 13f, -4f), 0.9f, 97f), (new Vector3(27f, 4f, 0f), 0.68f, 94f), (new Vector3(52f, -3f, 4f), 0.5f, 92f) };
            for (int i = 0; i < line.Length; i++)
            {
                Quaternion q = Quaternion.Euler(0f, 0f, -14f + 3f * i) * Quaternion.Euler(0f, line[i].turn, 0f);
                ShipShape(end, i % 3, tone, port, sun, line[i].at, q, line[i].size);
                // Parted from the next one, and each still trailing what it was held by.
                Vector3 a = line[i].at + new Vector3(-14f * line[i].size, -2f, 0f);
                Cable(s, a, new Vector3(a.x - 30f * line[i].size, -25f, a.z), 7f * line[i].size, 0.75f * line[i].size, 12);
                if (i + 1 < line.Length) Cable(s, line[i].at + new Vector3(16f * line[i].size, -4f, 0f), line[i].at + new Vector3(19f * line[i].size, -17f * line[i].size, 0f), 0f, 0.7f * line[i].size, 4);
            }
            Relief(end, s.Done("trailing chains"), new[] { tone[0], tone[1] }, sun);
            Veil v0 = Before(end);
            v0.Glow(new Vector3(-18f, 34f, -22f), new Vector3(110f, 90f, 1f), t => t.Accent * 0.13f);
            for (int i = 0; i < 4; i++) v0.Cloud(Look.CloudCard(i), false, new Vector3(-80f + 34f * i, -23f, -12f), new Vector3(15f, 7f, 1f), t => { Color c = Color.Lerp(t.Fog, t.Rock, 0.4f) * 1.2f; c.a = 0.55f; return c; });
            return end;
        }
    }
}
