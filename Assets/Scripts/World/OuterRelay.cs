using System;
using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Stage 1, Outer Relay (RSG-T278): the last manned station, and what it has been watching. The Relay Roads, a lit fairway along
    /// the station's flank toward the ringed world it goes round, with the sun coming up behind it; through the dock ring to the
    /// Listening Field, dishes by the hundred that all wait on one word; and past the last marker to the Rim, where there is
    /// nothing left but the Gyre itself, turning.
    /// It is the first thing anyone flies: the middle of the view is kept clear, and whatever is large stands 24 or more off.
    /// </summary>
    public sealed class OuterRelay : StagePlace
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() => Biomes.Own<OuterRelay>(1);

        static readonly Color Guide = new Color(0.3f, 0.95f, 1f), Amber = new Color(1f, 0.62f, 0.2f), Red = new Color(1f, 0.2f, 0.12f), Warm = new Color(1f, 0.8f, 0.52f);

        protected override District[] Stretch() => new[]
        {
            new District { Name = "The Relay Roads", Build = Roads, Mark = OuterWorld, Up = 4f, Look = t => { t.Fog = new Color(0.026f, 0.046f, 0.094f); t.Background = new Color(0.009f, 0.015f, 0.036f); t.FogStart = 60f; t.FogEnd = 215f; }, Air = new Surrounds.Place { Banks = 16, Thick = 0.12f, Size = 52f, Tint = 0.3f } },
            new District
            {
                Name = "The Listening Field", From = 0.3f, Gate = DockRing, Build = Field, Mark = GreatDish, Up = 3f,
                Look = t =>
                {
                    t.Rock = new Color(0.4f, 0.47f, 0.5f);
                    t.Accent = new Color(0.36f, 1f, 0.72f);
                    t.Fog = new Color(0.03f, 0.082f, 0.082f);
                    t.Background = new Color(0.009f, 0.028f, 0.034f);
                    t.FogStart = 50f; t.FogEnd = 195f;
                },
                Air = new Surrounds.Place { Banks = 24, Thick = 0.2f, Size = 48f, Tint = 0.25f }
            },
            new District
            {
                Name = "The Rim", From = 0.63f, Gate = LastMarker, Build = Rim, Mark = Gyre, Up = 6f,
                Look = t =>
                {
                    t.Rock = new Color(0.4f, 0.37f, 0.48f);
                    t.Accent = new Color(0.66f, 0.56f, 1f);
                    t.Fog = new Color(0.05f, 0.032f, 0.09f);
                    t.Background = new Color(0.014f, 0.009f, 0.029f);
                    t.FogStart = 55f; t.FogEnd = 205f;
                },
                Air = new Surrounds.Place { Banks = 18, Thick = 0.16f, Size = 54f, Tint = 0.3f }
            }
        };

        Material Hull(float how, float tile = 6f) => Solid(t => Color.Lerp(t.Rock, new Color(0.62f, 0.66f, 0.72f), 0.45f) * how, 0.09f, Surface.Plate, tile);
        Material Dull(float how) => Solid(t => t.Rock * how, 0.07f);
        static Material Decks(float tile) => Skins.Of(Surface.Windows, new Color(0.17f, 0.185f, 0.22f), tile, 0.06f, Warm * 1.5f);

        /// <summary>A run of unlit tones for what is shaded far off: night side to full light.</summary>
        Material Run(Func<Theme, Color> lit) => Ramp(t => t.Background * 0.9f, t => Color.Lerp(t.Background, t.Fog, 0.8f), t => Color.Lerp(t.Fog, lit(t), 0.28f), t => Color.Lerp(t.Fog, lit(t), 0.6f), t => Color.Lerp(t.Fog, lit(t), 0.95f));

        static void Cast(Transform on, Mesh mesh, Material run, Vector3 sun)
        {
            sun = sun.normalized;
            Modelling.Shade(on, mesh, run, (p, n) => 0.1f + 0.08f * n.y + 0.86f * Mathf.Pow(Mathf.Max(0f, Vector3.Dot(n, sun)), 1.2f));
        }

        /// <summary>A band of square section round the lane, some of its sides left out.</summary>
        static void Band(Sculpt s, float inner, float outer, float near, float far, int sides, Func<int, bool> there)
        {
            Vector3 P(int i, float r, float z) => Around(i * Tunnel.TwoPi / sides, r, z);
            for (int i = 0; i < sides; i++)
            {
                if (!there(i)) continue;
                Vector3 way = Around((i + 0.5f) * Tunnel.TwoPi / sides, 1f, 0f), on = Around((i + 0.5f) * Tunnel.TwoPi / sides + 1.5708f, 1f, 0f);
                s.Face(P(i, inner, near), P(i + 1, inner, near), P(i + 1, outer, near), P(i, outer, near), Vector3.back).Face(P(i, inner, far), P(i + 1, inner, far), P(i + 1, outer, far), P(i, outer, far), Vector3.forward);
                s.Face(P(i, inner, near), P(i + 1, inner, near), P(i + 1, inner, far), P(i, inner, far), -way).Face(P(i, outer, near), P(i + 1, outer, near), P(i + 1, outer, far), P(i, outer, far), way);
                if (!there((i + sides - 1) % sides)) s.Face(P(i, inner, near), P(i, outer, near), P(i, outer, far), P(i, inner, far), -on);
                if (!there((i + 1) % sides)) s.Face(P(i + 1, inner, near), P(i + 1, outer, near), P(i + 1, outer, far), P(i + 1, inner, far), on);
            }
        }

        // ---------------------------------------------------------------- the Relay Roads

        /// <summary>A fairway buoy, its lamp at the top (y 1.9): a can with a collar, three vanes, a tail with its weight.</summary>
        static Mesh Buoy() => MeshKit.Keep("relay buoy", () => new Sculpt().With(s =>
        {
            s.Tube(new[] { new Vector3(0f, -1f, 0f), new Vector3(0f, -0.7f, 0f), new Vector3(0f, 0.5f, 0f), new Vector3(0f, 0.8f, 0f), new Vector3(0f, 1.5f, 0f) }, new[] { 0.35f, 0.72f, 0.72f, 0.36f, 0.26f }, 12);
            s.Tube(new[] { new Vector3(0f, -0.28f, 0f), new Vector3(0f, 0.02f, 0f) }, new[] { 0.95f, 0.95f }, 12).Tube(new[] { new Vector3(0f, -1f, 0f), new Vector3(0f, -2.6f, 0f) }, new[] { 0.12f, 0.12f }, 6).Tube(new[] { new Vector3(0f, -2.4f, 0f), new Vector3(0f, -2.8f, 0f), new Vector3(0f, -3.2f, 0f) }, new[] { 0.2f, 0.42f, 0.14f }, 8);
            for (int i = 0; i < 3; i++)
            {
                Quaternion q = Quaternion.Euler(0f, i * 120f, 0f);
                s.Box(q * new Vector3(1.15f, -0.1f, 0f), new Vector3(0.9f, 1.5f, 0.08f), q).Beam(q * new Vector3(0.6f, 0.5f, 0f), q * new Vector3(0.24f, 1.9f, 0f), 0.07f);
            }
        }).Done("relay buoy"));

        void Roads()
        {
            Material hull = Hull(0.62f), trim = Hull(0.44f, 4f), dark = Dull(0.4f), can = Hull(0.7f, 3f), pane = Solid(t => new Color(0.06f, 0.11f, 0.24f), 0.2f), deck = Decks(7f);
            // The fairway: lamps in pairs, low on either hand, that run away ahead of you one after another.
            const int pairs = 11;
            for (int i = 0; i < pairs; i++)
                for (int s = -1; s <= 1; s += 2)
                {
                    Transform b = Node("Fairway Buoy", Vector3.zero);
                    Transform h = Joint(b, Vector3.zero);
                    h.localRotation = Quaternion.Euler(0f, 40f * i, s * -7f);
                    Part(h, "Can", Buoy(), can, Vector3.zero, Vector3.zero, Vector3.one);
                    Light(h, new Vector3(0f, 1.95f, 0f), 0.46f, Guide, -i / (float)pairs * 2f, 0.55f);
                    Stand(b, s * 15.4f, -9.6f, Back + (i + 0.5f) * Span / pairs);
                }

            // The station lies along the left: a spine of girder, with everything that anyone ever hung on it.
            const int bays = 6;
            const float bay = Span / bays;
            Mesh spine = new Sculpt().With(s =>
            {
                Lattice(s, new Vector3(0f, 0f, -bay * 0.5f), new Vector3(0f, 0f, bay * 0.5f), 6f, 6f, 0.7f, 7);
                s.Tube(new[] { new Vector3(-1.4f, -1f, -bay * 0.5f), new Vector3(-1.4f, -1f, bay * 0.5f) }, new[] { 0.7f, 0.7f }, 8).Tube(new[] { new Vector3(1.4f, 0.6f, -bay * 0.5f), new Vector3(1.4f, 0.6f, bay * 0.5f) }, new[] { 0.5f, 0.5f }, 8);
            }).Done("relay spine");
            for (int i = 0; i < bays; i++)
            {
                Transform t = Node("Relay Flank", Vector3.zero), still = Joint(t, Vector3.zero);
                Part(still, "Spine", spine, trim, Vector3.zero, Vector3.zero, Vector3.one);
                switch (i % 3)
                {
                    case 0:
                        // Quarters: a long hull, a lit deck down its lane side, and a mast.
                        Kitbash.Of("Bridge_ModuleLong").Deep(33f).Coat(hull).Put(still, new Vector3(0f, 10f, 0f));
                        Kitbash.Of("Bridge_ModuleShort").Deep(17f).Coat(trim).Put(still, new Vector3(-1f, -8.6f, 6f));
                        Part(still, "Deck", MeshKit.Box(Vector3.one), deck, new Vector3(6.2f, 9.6f, -1f), Vector3.zero, new Vector3(1.6f, 3.4f, 21f));
                        break;
                    case 1:
                        // Power: panes above and below, turned together to the sun.
                        for (int k = -1; k <= 1; k += 2)
                        {
                            Transform wing = Joint(still, new Vector3(0f, k * 4f, 0f));
                            wing.localRotation = Quaternion.Euler(0f, 32f, 0f);
                            Panes(wing, k, pane, trim);
                        }
                        Kitbash.Of("Cylinderical_CoreMain").Deep(17f).Coat(hull).Put(still, new Vector3(3f, 0f, 0f));
                        break;
                    default:
                        // Stores: tanks in a rack, a control room out over them.
                        for (int k = 0; k < 4; k++) Kitbash.Of(k % 2 == 0 ? "Storage_Tank" : "Storage_Capsule").Deep(8.4f).Coat(k % 2 == 0 ? hull : trim).Put(still, new Vector3(2.4f, 6.4f - k / 2 * 13f, (k % 2 - 0.5f) * 14f));
                        Kitbash.Of("GalacticLeopard_Parts_ControlRoom").Wide(13f).Coat(hull).Put(still, new Vector3(0f, 13.5f, -2f));
                        Part(still, "Deck", MeshKit.Box(Vector3.one), deck, new Vector3(0f, 13f, -7.4f), Vector3.zero, new Vector3(9f, 1.7f, 0.8f));
                        break;
                }
                Weld(still);
                Light(t, new Vector3(3.6f, i % 3 == 1 ? 27f : 19.6f, -2f), 0.8f, Red, i * 0.31f, 0.4f);
                Stand(t, -40f, -9f + 3f * (i % 2), Back + (i + 0.5f) * bay);
            }

            // Berths on the right hand, lower: a boom out from below, a cradle, and a ship made fast in it.
            Mesh boom = new Sculpt().With(s =>
            {
                Lattice(s, new Vector3(16f, -44f, 0f), new Vector3(0f, -9f, 0f), 4f, 4f, 0.6f, 8);
                Lattice(s, new Vector3(0f, -7.6f, -13f), new Vector3(0f, -7.6f, 13f), 3f, 2.4f, 0.5f, 7);
                for (int k = -1; k <= 1; k++) s.Beam(new Vector3(-5.5f, -1f, k * 9f), new Vector3(0f, -7f, k * 9f), 0.7f).Beam(new Vector3(5.5f, -1f, k * 9f), new Vector3(0f, -7f, k * 9f), 0.7f).Box(new Vector3(-5.6f, -0.4f, k * 9f), new Vector3(0.7f, 1.8f, 2.6f)).Box(new Vector3(5.6f, -0.4f, k * 9f), new Vector3(0.7f, 1.8f, 2.6f));
            }).Done("berth");
            string[] calls = { "StriderOx", "VoidWhale", "GalacticLeopard", "StriderOx" };
            for (int i = 0; i < 4; i++)
            {
                Transform t = Node("Berth", Vector3.zero);
                Part(t, "Boom", boom, trim, Vector3.zero, Vector3.zero, Vector3.one);
                // One berth in four stands empty.
                if (i != 2)
                {
                    Transform h = Joint(t, new Vector3(0f, 0.6f, 0f));
                    h.localRotation = Quaternion.Euler(0f, i % 2 == 0 ? 0f : 180f, 0f);
                    if (Fleet.Make(h, calls[i], 1 + i * 2, i == 1 ? Livery.Blue : Livery.Grey, 27f, 1.2f) == null)
                    {
                        Kitbash.Of("GalacticLeopard_Main_Core").Deep(24f).Coat(hull).Put(h);
                        Kitbash.Of("GalacticLeopard_Parts_Bridge").Wide(8f).Coat(trim).Put(h, new Vector3(0f, 4.6f, -4f));
                    }
                }
                for (int k = -1; k <= 1; k += 2) Light(t, new Vector3(k * 5.6f, 1.2f, -9f), 0.5f, i == 2 ? Red : Guide, i * 0.2f + 0.5f * k, 0.7f);
                Stand(t, 40f, -17f - 4f * (i % 2), Back + (i + 0.6f) * Span / 4f);
            }
            // High up, a line of cable cars of cargo going across to nobody, and stray pieces of ice that catch the sun.
            Material ice = Solid(t => new Color(0.52f, 0.62f, 0.74f), 0.16f, Surface.Ice, 5f);
            for (int i = 0; i < 22; i++)
            {
                float size = 0.3f + 1.1f * Hash(i, 3) * Hash(i, 4);
                Tumble("Ice", Crag(i % 5 + 100, 1), i % 3 == 0 ? dark : ice, Around(0.5f + 2.2f * Hash(i, 5), 18f + 26f * Hash(i, 6), Back + (i + 0.5f) * Span / 22f), Vector3.one * size, i, 12f);
            }
        }

        /// <summary>A wing of panes on its mast: up for k 1, down for -1. 22 long.</summary>
        void Panes(Transform on, int k, Material pane, Material frame)
        {
            Put(on, "Frame", frame, s =>
            {
                s.Beam(Vector3.zero, new Vector3(0f, k * 23f, 0f), 0.7f);
                for (int i = 0; i < 5; i++) s.Beam(new Vector3(-5.6f, k * (3.2f + i * 4.8f), 0f), new Vector3(5.6f, k * (3.2f + i * 4.8f), 0f), 0.3f);
                for (int e = -1; e <= 1; e += 2) s.Beam(new Vector3(e * 5.6f, k * 3.2f, 0f), new Vector3(e * 5.6f, k * 22.4f, 0f), 0.26f);
            });
            Put(on, "Panes", pane, s => { for (int i = 0; i < 16; i++) if (i != 5) s.Box(new Vector3((i % 4 - 1.5f) * 2.7f + (i % 4 < 2 ? -0.2f : 0.2f), k * (5.6f + i / 4 * 4.8f), 0f), new Vector3(2.4f, 4.2f, 0.12f)); });
        }

        /// <summary>The world the relay goes round: storm bands and a ring, nearly all night from here, and the sun about to clear its edge.</summary>
        Transform OuterWorld()
        {
            Transform end = Node("The Outer World", Vector3.zero);
            var sun = new Vector3(0.62f, 0.44f, 0.65f).normalized;
            var at = new Vector3(26f, 4f, 34f);
            const float r = 62f, thin = 0.22f;         // how deep all of it is, so that it stays at the landmark's distance
            Quaternion lean = Quaternion.Euler(0f, 0f, -17f);
            Vector3 Lay(Vector3 p) { p = lean * p; return at + new Vector3(p.x, p.y, p.z * thin); }

            Material gas = Ramp(t => new Color(0.016f, 0.028f, 0.06f), t => new Color(0.034f, 0.066f, 0.13f), t => new Color(0.055f, 0.15f, 0.25f), t => new Color(0.16f, 0.38f, 0.5f), t => new Color(0.5f, 0.72f, 0.76f), t => new Color(1.05f, 1.02f, 0.9f));
            const int across = 150, along = 90;
            Mesh ball = Modelling.Sheet("outer world", across, along, (i, j) =>
            {
                float a = i * Tunnel.TwoPi / across, b = j * 1.6f / along;
                return new Vector3(Mathf.Cos(a) * Mathf.Sin(b), Mathf.Sin(a) * Mathf.Sin(b), -Mathf.Cos(b));
            }, Vector3.back);
            Mesh globe = Modelling.Shade(end, ball, gas, (p, n) =>
            {
                // Bands that shear against each other and curl where they meet.
                float swirl = Modelling.Noise(p * 3.2f, 14f), y = p.y + 0.05f * swirl + 0.02f * Modelling.Noise(p * 9f, 37f);
                float band = 0.5f + 0.5f * Mathf.Sin(y * 17f + 2.2f * Mathf.Sin(y * 5f)), fine = Modelling.Noise(new Vector3(p.x * 2.4f + swirl, p.y * 24f, p.z * 2.4f), 61f);
                float cloud = 0.62f + 0.24f * band + 0.3f * fine;
                float day = Vector3.Dot(lean * p, sun), lit = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-0.22f, 0.62f, day)), edge = 1f - Mathf.Clamp01(-p.z);
                // Air glows along the whole edge, strongest where the sun is coming.
                float air = Mathf.Pow(edge, 7f) * (0.16f + 0.75f * Mathf.InverseLerp(-0.3f, 0.75f, day));
                return 0.07f + 0.13f * cloud + 0.7f * lit * cloud + air;
            });
            Bend(globe, p => Lay(p * r));

            Material dust = Ramp(t => new Color(0.02f, 0.034f, 0.066f), t => new Color(0.06f, 0.1f, 0.16f), t => new Color(0.2f, 0.29f, 0.37f), t => new Color(0.54f, 0.58f, 0.58f), t => new Color(0.95f, 0.88f, 0.74f));
            Quaternion tip = Quaternion.Euler(74f, 0f, 0f);
            // Three broad rings with gaps between them, each of many fine ones.
            foreach ((float from, float to, int lanes) in new[] { (1.32f, 1.56f, 22), (1.6f, 1.9f, 28), (1.96f, 2.04f, 8) })
            {
                Mesh ring = Modelling.Sheet("outer ring", 190, lanes, (i, j) => { float a = i * Tunnel.TwoPi / 190f, d = Mathf.Lerp(from, to, j / (float)lanes); return tip * new Vector3(Mathf.Cos(a) * d, Mathf.Sin(a) * d, 0f); }, Vector3.back);
                int corner = 0;
                Mesh worn = Modelling.Shade(end, ring, dust, (p, n) =>
                {
                    int j = corner++ / 191;
                    float d = p.magnitude, grain = Hash(j, (int)(from * 100f)), broad = Mathf.PerlinNoise(d * 9f, 3f), ends = j == 0 || j == lanes ? 0f : 1f;
                    Vector3 w = lean * p;
                    // Dark where the world stands between it and the sun; bright on the near side of the sun.
                    float along2 = Vector3.Dot(w, sun), shade = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.9f, 1.1f, (w - sun * along2).magnitude + (along2 > 0f ? 9f : 0f)));
                    float toward = 0.35f + 0.65f * Mathf.InverseLerp(-1.6f, 1.6f, along2);
                    return (0.12f + (0.2f + 0.55f * broad + 0.35f * (grain - 0.4f)) * toward * shade) * (0.4f + 0.6f * ends);
                });
                Bend(worn, p => Lay(p * r));
            }

            // The relay itself, a day ahead of you on the same road: a wheel on a spindle, masts, a dish; its windows lit.
            Transform relay = Joint(end, new Vector3(-61f, -8f, -14f));
            relay.localRotation = Quaternion.Euler(12f, 0f, 9f);
            Sculpt body = new Sculpt(), lamps = new Sculpt();
            body.Tube(new[] { new Vector3(0f, -31f, 0f), new Vector3(0f, -24f, 0f), new Vector3(0f, -23f, 0f), new Vector3(0f, -9f, 0f), new Vector3(0f, -8f, 0f), new Vector3(0f, 7f, 0f), new Vector3(0f, 9f, 0f), new Vector3(0f, 17f, 0f), new Vector3(0f, 21f, 0f) }, new[] { 0.8f, 2.4f, 3.6f, 3.6f, 5.2f, 5.2f, 3.4f, 2.6f, 0.7f }, 14);
            foreach (float y in new[] { -3f, 4f }) body.Hoop(new Vector3(0f, y, 0f), Vector3.right, Vector3.forward, 19f, 1.7f, 40, 7);
            for (int i = 0; i < 6; i++)
            {
                Vector3 o = new Vector3(Mathf.Cos(i * Tunnel.TwoPi / 6f), 0f, Mathf.Sin(i * Tunnel.TwoPi / 6f));
                body.Beam(o * 4f + Vector3.up * -3f, o * 18f + Vector3.up * -3f, 1.3f).Beam(o * 4f + Vector3.up * 4f, o * 18f + Vector3.up * 4f, 1f).Beam(o * 19f + Vector3.up * -3f, o * 19f + Vector3.up * 4f, 1.1f);
            }
            body.Beam(new Vector3(0f, 20f, 0f), new Vector3(0f, 41f, 0f), 0.6f).Beam(new Vector3(-4f, 29f, 0f), new Vector3(4f, 29f, 0f), 0.4f).Beam(new Vector3(-2.6f, 34f, 0f), new Vector3(2.6f, 34f, 0f), 0.36f).Beam(new Vector3(0f, -31f, 0f), new Vector3(0f, -45f, 0f), 0.5f);
            for (int k = -1; k <= 1; k += 2) { Lattice(body, new Vector3(k * 3f, -16f, 0f), new Vector3(k * 27f, -16f, 0f), 2f, 2f, 0.4f, 7); for (int i = 0; i < 3; i++) body.Box(new Vector3(k * (11f + i * 7f), -16f, 0f), new Vector3(5.6f, 13f, 0.4f), Quaternion.Euler(0f, 24f, 0f)); }
            Bowl(body, new Vector3(6f, 13f, -5f), Quaternion.Euler(-24f, -38f, 0f), 7f, 2.2f, 18, 4);
            body.Beam(new Vector3(2f, 12f, -1f), new Vector3(6f, 13f, -5f), 1.1f);
            Cast(relay, body.Done("relay"), Run(t => new Color(0.62f, 0.74f, 0.86f)), new Vector3(0.9f, 0.45f, -0.16f));
            for (int i = 0; i < 34; i++) { float a = Mathf.PI + (i + 0.5f) / 34f * Mathf.PI; if (Hash(i, 12) < 0.75f) lamps.Box(new Vector3(Mathf.Cos(a) * 20.8f, i % 2 * 7f - 3f, Mathf.Sin(a) * 20.8f), new Vector3(1f, 0.6f, 0.6f)); }
            for (int i = 0; i < 12; i++) if (i % 5 != 2) lamps.Box(new Vector3((i % 3 - 1) * 2f, -5f + i / 3 * 2.8f, -5.3f), new Vector3(1.1f, 0.6f, 0.5f));
            MeshKit.Child(relay, "Windows", lamps.Done("relay windows"), Distant(t => Warm * 1.5f), Vector3.zero, Vector3.zero);

            Veil light = Before(end);
            Vector3 dawn = at + new Vector3(sun.x, sun.y, 0f).normalized * r;
            dawn.z = -6f;
            light.Glow(dawn, new Vector3(170f, 170f, 1f), t => new Color(0.24f, 0.46f, 0.74f) * 0.34f);
            light.Glow(dawn, new Vector3(56f, 56f, 1f), t => new Color(1f, 0.82f, 0.56f) * 0.62f);
            light.Glow(dawn, new Vector3(17f, 17f, 1f), t => new Color(1f, 0.95f, 0.85f) * 1.5f);
            light.Glow(dawn, new Vector3(230f, 5f, 1f), t => new Color(0.6f, 0.8f, 1f) * 0.3f);
            return end;
        }

        /// <summary>A sheet that goes right round and meets itself: light the two edges as one.</summary>
        internal static Mesh Closed(Mesh sheet, int across)
        {
            Vector3[] n = sheet.normals;
            for (int i = 0; i + across < n.Length; i += across + 1) n[i] = n[i + across] = (n[i] + n[i + across]).normalized;
            sheet.normals = n;
            return sheet;
        }

        /// <summary>Move every corner of a mesh that is already shaded.</summary>
        static void Bend(Mesh m, Func<Vector3, Vector3> to)
        {
            Vector3[] v = m.vertices;
            for (int i = 0; i < v.Length; i++) v[i] = to(v[i]);
            m.vertices = v;
            m.RecalculateBounds();
        }

        /// <summary>A dish, open toward q's -z: its bowl in two skins, a rim, ribs behind, and a horn on three legs.</summary>
        static void Bowl(Sculpt s, Vector3 at, Quaternion q, float r, float deep, int sides, int rings)
        {
            Vector3 P(int i, float u, float back) { float a = i * Tunnel.TwoPi / sides; return at + q * new Vector3(Mathf.Cos(a) * r * u, Mathf.Sin(a) * r * u, -deep * u * u + back); }
            for (int i = 0; i < sides; i++)
            {
                for (int j = 0; j < rings; j++)
                {
                    float u = j / (float)rings, v = (j + 1f) / rings;
                    s.Face(P(i, u, 0f), P(i + 1, u, 0f), P(i + 1, v, 0f), P(i, v, 0f), q * Vector3.back).Face(P(i, u, r * 0.03f), P(i + 1, u, r * 0.03f), P(i + 1, v, r * 0.03f), P(i, v, r * 0.03f), q * Vector3.forward);
                }
                s.Beam(P(i, 1f, 0f), P(i + 1, 1f, 0f), r * 0.035f);
                if (i % 2 == 0) s.Beam(P(i, 0.2f, r * 0.1f), P(i, 0.96f, r * 0.05f), r * 0.045f);
            }
            Vector3 horn = at + q * new Vector3(0f, 0f, -deep - r * 0.5f);
            for (int k = 0; k < 3; k++) s.Beam(P(k * sides / 3, 0.86f, 0f), horn, r * 0.022f);
            s.Rod(horn, horn + q * Vector3.back * r * 0.12f, r * 0.06f, 8, r * 0.1f);
        }

        // ---------------------------------------------------------------- the dock ring

        /// <summary>The relay's outer dock, which is also the way out: a ring of lit decks, four arms with a hull on the end of each.</summary>
        void DockRing()
        {
            Transform g = Node("Dock Ring", Vector3.zero);
            Material hull = Hull(0.6f), trim = Hull(0.4f, 4f), deck = Decks(6f), stripe = Skins.Of(Surface.Hazard, new Color(0.6f, 0.44f, 0.16f), 4f, 0.12f);
            Put(g, "Inner Hull", hull, s => Band(s, 15.4f, 18.4f, 0f, 15f, 32, i => true));
            Put(g, "Lip", stripe, s => Band(s, 14.7f, 15.5f, -0.6f, 1.4f, 32, i => i % 4 != 3));
            Put(g, "Decks", deck, s => { Band(s, 18.4f, 21.4f, 1.6f, 13.4f, 32, i => i % 8 != 0); });
            Put(g, "Outer Hull", trim, s =>
            {
                Band(s, 21.4f, 23.6f, 0.4f, 14.6f, 32, i => true);
                for (int i = 0; i < 16; i++) { float a = (i + 0.5f) * Tunnel.TwoPi / 16f; s.Beam(Around(a, 18.2f, 1f), Around(a, 24f, 1f), 0.8f).Beam(Around(a, 23.8f, 0f), Around(a, 23.8f, 15f), 0.9f); }
                for (int k = 0; k < 4; k++)
                {
                    float a = (k + 0.5f) * Tunnel.TwoPi / 4f;
                    Lattice(s, Around(a, 23f, 7f), Around(a, 47f, 7f), 5f, 5f, 0.7f, 6);
                    s.Tube(new[] { Around(a + 0.02f, 23f, 7f), Around(a, 47f, 7f) }, new[] { 1f, 1f }, 8);
                }
            });
            for (int k = 0; k < 4; k++)
            {
                float a = (k + 0.5f) * Tunnel.TwoPi / 4f;
                Transform arm = Joint(g, Around(a, 53f, 7f));
                arm.localRotation = Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg - 90f);
                Kitbash.Of(k % 2 == 0 ? "Bridge_ModuleShort" : "Hangars_Hangar").Wide(17f).Coat(k % 2 == 0 ? hull : trim).Put(arm);
                Light(arm, new Vector3(0f, 9f, -6f), 0.9f, Red, k * 0.25f, 0.5f);
            }
            for (int i = 0; i < 16; i++) Light(g, Around((i + 0.5f) * Tunnel.TwoPi / 16f, 16.2f, -0.6f), 0.55f, i % 4 == 0 ? Amber : Guide, i / 16f, 0.8f);
            Portal(g);
        }

        // ---------------------------------------------------------------- the Listening Field

        void Field()
        {
            Material skin = Hull(0.62f, 5f), frame = Hull(0.4f, 4f), dark = Dull(0.38f), wire = Dull(0.6f);
            // A dish of the field: its bowl, and the yoke and trunk it turns on. One mesh each, 10 across the half.
            Mesh bowl = new Sculpt().With(s => Bowl(s, Vector3.zero, Quaternion.identity, 10f, 3f, 24, 4)).Done("field dish");
            Mesh yoke = new Sculpt().With(s =>
            {
                for (int k = -1; k <= 1; k += 2) s.Beam(new Vector3(k * 5f, 0f, 1.4f), new Vector3(k * 5.4f, -6f, 4.4f), 1f).Beam(new Vector3(k * 5.4f, -6f, 4.4f), new Vector3(0f, -9f, 4.4f), 1.1f);
                s.Rod(new Vector3(-5.6f, 0f, 1.5f), new Vector3(5.6f, 0f, 1.5f), 0.7f, 8).Box(new Vector3(0f, -1f, 5f), new Vector3(4f, 3f, 3f)).Rod(new Vector3(0f, -8f, 4.4f), new Vector3(0f, -11f, 4.4f), 2f, 12, 2.6f);
                Lattice(s, new Vector3(0f, -11f, 4.4f), new Vector3(0f, -46f, 4.4f), 3.4f, 3.4f, 0.6f, 9);
                s.Box(new Vector3(0f, -13f, 4.4f), new Vector3(5.4f, 1f, 5.4f)).Box(new Vector3(2.4f, -17f, 4.4f), new Vector3(2f, 4f, 3f));
            }).Done("field yoke");
            for (int i = 0; i < 16; i++)
            {
                float s = i % 2 * 2f - 1f, size = i % 4 < 2 ? 0.95f : 1.5f;
                Transform t = Node("Field Dish", Vector3.zero);
                Part(t, "Yoke", yoke, frame, Vector3.zero, new Vector3(0f, s * 34f, 0f), Vector3.one * size);
                // All of them look the one way, but for a few that have lost their drives and hang.
                bool slack = i % 7 == 5;
                Part(t, "Bowl", bowl, i % 5 == 3 ? frame : skin, Vector3.zero, slack ? new Vector3(-58f, s * 50f, 0f) : new Vector3(13f, s * 34f, 0f), Vector3.one * size);
                if (i % 3 == 0) Light(t, new Vector3(0f, -10.5f * size, 0f), 0.6f, Red, i * 0.17f, 0.35f);
                Stand(t, s * (i % 4 < 2 ? 30f : 52f), i % 4 < 2 ? -13f + 5f * Hash(i, 20) : 3f + 7f * Hash(i, 21), Back + (i + 0.5f) * Span / 16f);
            }
            // Under them the old array: poles and wires by the acre, strung on girders, dark.
            const int plots = 8;
            const float plot = Span / plots;
            Mesh[] poles = new Mesh[2], beams = new Mesh[2];
            for (int v = 0; v < 2; v++)
            {
                Sculpt p = new Sculpt(), b = new Sculpt();
                for (int x = -4; x <= 4; x++)
                {
                    float y = -31f - 0.5f * Mathf.Abs(x);
                    b.Beam(new Vector3(x * 15f, y, -plot * 0.5f), new Vector3(x * 15f, y, plot * 0.5f), 0.9f).Beam(new Vector3(x * 15f, y - 3f, -plot * 0.5f), new Vector3(x * 15f, y - 3f, plot * 0.5f), 0.7f);
                    for (int z = 0; z < 4; z++)
                    {
                        float at = (z - 1.5f) * plot / 4f, high = Hash(x + 9, z + v * 4 + 22) < 0.14f ? 2f : 7.4f;
                        b.Beam(new Vector3(x * 15f, y, at), new Vector3(x * 15f, y - 3f, at + plot / 8f), 0.4f);
                        if (x < 4) b.Beam(new Vector3(x * 15f, y - 1f, at), new Vector3(x * 15f + 15f, y - 1f, at), 0.4f);
                        p.Beam(new Vector3(x * 15f, y, at), new Vector3(x * 15f, y + high, at), 0.34f);
                        if (high > 5f) for (int k = 0; k < 3; k++) p.Beam(new Vector3(x * 15f - 2.6f + k * 0.5f, y + 3.4f + k * 1.7f, at), new Vector3(x * 15f + 2.6f - k * 0.5f, y + 3.4f + k * 1.7f, at), 0.16f);
                    }
                }
                poles[v] = p.Done("array poles"); beams[v] = b.Done("array beams");
            }
            for (int i = 0; i < plots; i++)
            {
                Transform t = Node("Array", Vector3.zero);
                Part(t, "Beams", beams[i % 2], dark, Vector3.zero, Vector3.zero, Vector3.one);
                Part(t, "Poles", poles[i % 2], wire, Vector3.zero, Vector3.zero, Vector3.one);
                for (int k = 0; k < 2; k++) Light(t, new Vector3((i * 5 % 7 - 3) * 15f + k * 30f - 15f, -23f, (k - 0.5f) * 8f), 0.5f, new Color(0.36f, 1f, 0.72f), i * 0.37f + k * 0.5f, 0.3f);
                Stand(t, 0f, 0f, Back + (i + 0.5f) * plot);
            }
            // Overhead, the feed cables, from mast to mast on either side.
            Mesh line = new Sculpt().With(s => { for (int k = 0; k < 5; k++) Cable(s, new Vector3(-9f + k * 4.5f, 0f, -Span / 10f), new Vector3(-9f + k * 4.5f, 0f, Span / 10f), 4.5f, 0.24f, 9); s.Beam(new Vector3(-10f, 0f, -Span / 10f), new Vector3(10f, 0f, -Span / 10f), 0.8f); }).Done("feed cables");
            for (int i = 0; i < 5; i++) for (int s = -1; s <= 1; s += 2) { Transform t = Node("Feed Line", Vector3.zero); Part(t, "Line", line, wire, Vector3.zero, Vector3.zero, Vector3.one); Stand(t, s * 38f, 36f, Back + (i + 0.5f) * Span / 5f); }
        }

        /// <summary>The great dish, built into a rock: a hundred metres of it, some panels gone, with the light it listens to behind it.</summary>
        Transform GreatDish()
        {
            Transform end = Node("The Great Dish", Vector3.zero);
            Material pale = Run(t => new Color(0.6f, 0.78f, 0.74f)), stone = Run(t => Color.Lerp(t.Rock, new Color(0.4f, 0.52f, 0.5f), 0.5f) * 0.8f);
            var sun = new Vector3(-0.62f, 0.7f, -0.36f);
            Transform d = Joint(end, new Vector3(4f, 12f, 6f));
            d.localRotation = Quaternion.Euler(16f, -20f, 0f);
            const float r = 50f, deep = 15f;
            const int across = 144, along = 40;
            Vector3 At(float a, float u) => new Vector3(Mathf.Cos(a) * r * u, Mathf.Sin(a) * r * u, -deep * u * u);
            Mesh bowl = Modelling.Sheet("great bowl", across, along, (i, j) => At(i * Tunnel.TwoPi / across, 0.06f + 0.94f * j / along), Vector3.back);
            Vector3 from = (Quaternion.Inverse(d.localRotation) * sun).normalized;
            Modelling.Shade(d, Closed(bowl, across), pale, (p, n) =>
            {
                float a = Mathf.Repeat(Mathf.Atan2(p.y, p.x) / Tunnel.TwoPi, 1f), u = new Vector2(p.x, p.y).magnitude / r;
                // Its panels: 24 petals in five courses, each weathered in its own way, dark lines between, and holes.
                float petal = a * 24f, course = u * 5f;
                float seam = Mathf.Min(Mathf.Abs(petal - Mathf.Round(petal)) * 6f * u, Mathf.Abs(course - Mathf.Round(course)) * 5f);
                int one = (int)petal % 24, two = (int)course;
                float own = Hash(one, two + 30), gone = own < 0.055f && two > 1 ? 1f : 0f;
                float lit = 0.1f + 0.7f * Mathf.Pow(Mathf.Max(0f, Vector3.Dot(n, from)), 1.5f), stain = 0.1f * Modelling.Noise(new Vector3(p.x * 0.07f, p.y * 0.05f, 0f), 27f);
                return gone > 0f ? 0.05f : (lit + stain + 0.07f * (own - 0.5f)) * (0.72f + 0.28f * Mathf.Clamp01(seam * 1.6f));
            });
            Sculpt s = new Sculpt(), l = new Sculpt();
            s.Hoop(new Vector3(0f, 0f, -deep), Vector3.right, Vector3.up, r, 1.3f, 72, 6);
            var horn = new Vector3(0f, 0f, -deep - 20f);
            for (int k = 0; k < 4; k++) { float a = (k + 0.5f) * Tunnel.TwoPi / 4f; for (int e = -1; e <= 1; e += 2) s.Beam(At(a + e * 0.05f, 0.9f), horn + Around(a, 1.6f, 0f), 0.8f); for (int e = 1; e < 4; e++) s.Beam(Vector3.Lerp(At(a - 0.05f, 0.9f), horn, e / 4f), Vector3.Lerp(At(a + 0.05f, 0.9f), horn, e / 4f), 0.5f); }
            s.Rod(horn + Vector3.forward * 3f, horn + Vector3.back * 2f, 3.4f, 12, 2.6f).Rod(horn + Vector3.forward * 5f, horn + Vector3.forward * 3f, 1.4f, 10, 3f).Box(horn + new Vector3(0f, 3.6f, 0f), new Vector3(3f, 2f, 4f));
            Cast(d, s.Done("great dish works"), pale, from);
            for (int i = 0; i < 24; i++) if (i % 7 != 3) l.Box(At(i * Tunnel.TwoPi / 24f, 1.02f) + Vector3.back * 1.2f, Vector3.one * 0.9f);
            l.Box(horn + new Vector3(0f, 0f, -2.2f), new Vector3(2.6f, 0.8f, 0.3f));
            MeshKit.Child(d, "Rim Lamps", l.Done("great dish lamps"), Distant(t => t.Accent * 1.2f), Vector3.zero, Vector3.zero);
            // The rock it is let into, and its machinery on legs before it.
            Transform rock = Joint(end, new Vector3(6f, -62f, 20f));
            rock.localScale = new Vector3(96f, 34f, 30f);
            Rocky(rock, Crag(41, 5, 6, 12), stone, sun);
            Sculpt w = new Sculpt(), g = new Sculpt();
            for (int k = -1; k <= 1; k += 2)
            {
                Lattice(w, new Vector3(4f + k * 34f, -46f, 4f), new Vector3(4f + k * 20f, -10f, 12f), 5f, 5f, 0.9f, 7);
                w.Box(new Vector3(4f + k * 46f, -41f, -6f), new Vector3(13f, 8f, 9f)).Box(new Vector3(4f + k * 46f, -36.4f, -6f), new Vector3(14f, 1f, 10f)).Rod(new Vector3(4f + k * 50f, -37f, -6f), new Vector3(4f + k * 50f, -22f, -6f), 0.6f, 6);
                for (int i = 0; i < 6; i++) if (i % 4 != 1) g.Box(new Vector3(4f + k * 46f + (i % 3 - 1) * 3.6f, -42.5f + i / 3 * 3f, -10.8f), new Vector3(1.8f, 1f, 0.3f));
            }
            Cast(end, w.Done("great dish legs"), stone, sun);
            MeshKit.Child(end, "Windows", g.Done("great dish windows"), Distant(t => Warm * 1.3f), Vector3.zero, Vector3.zero);
            // The glow behind: gas in curtains, green at the foot and blue above.
            Veil air = Before(end);
            for (int i = 0; i < 16; i++)
            {
                float u = i / 15f, size = 58f + 40f * Hash(i, 32);
                Vector3 at = new Vector3(Mathf.Lerp(-125f, 125f, u), 22f + 26f * Mathf.Sin(u * 7f) + 14f * (Hash(i, 33) - 0.5f), 44f);
                int n = i;
                air.Cloud(Look.CloudCard(i), true, at, new Vector3(size, size * 0.7f, 1f), t => Color.Lerp(new Color(0.1f, 0.62f, 0.44f), new Color(0.14f, 0.34f, 0.72f), Hash(n, 34)) * 0.15f);
            }
            air.Glow(new Vector3(-52f, 46f, 42f), new Vector3(190f, 130f, 1f), t => new Color(0.16f, 0.6f, 0.5f) * 0.2f);
            return end;
        }

        // ---------------------------------------------------------------- the last marker

        /// <summary>The marker at the end of the charts: three hoops one behind another, the outer ones broken, and lances that point the way in.</summary>
        void LastMarker()
        {
            Transform g = Node("The Last Marker", Vector3.zero);
            Material hull = Hull(0.6f, 5f), trim = Hull(0.36f, 4f), stripe = Skins.Of(Surface.Hazard, new Color(0.6f, 0.42f, 0.14f), 5f, 0.12f);
            Put(g, "Near Hoop", hull, s => { Band(s, 25.5f, 28f, 0f, 3f, 40, i => i > 5 && i != 22 && i != 23); });
            Put(g, "Middle Hoop", stripe, s => Band(s, 20f, 22f, 7f, 9.4f, 36, i => i < 26 || i > 28));
            Put(g, "Far Hoop", hull, s => Band(s, 15f, 17.4f, 14f, 17f, 32, i => true));
            Put(g, "Struts", trim, s =>
            {
                for (int i = 0; i < 12; i++)
                {
                    float a = (i + 0.4f) * Tunnel.TwoPi / 12f;
                    // Where a hoop is broken its stays end in the air.
                    if (i > 1) s.Beam(Around(a, 26.6f, 2f), Around(a + 0.12f, 21f, 8f), 0.6f).Beam(Around(a, 26.6f, 2f), Around(a - 0.12f, 21f, 8f), 0.6f);
                    s.Beam(Around(a, 21f, 8.6f), Around(a + 0.14f, 16.4f, 15f), 0.6f).Beam(Around(a, 21f, 8.6f), Around(a - 0.14f, 16.4f, 15f), 0.6f);
                }
                for (int i = 0; i < 6; i++)
                {
                    float a = (i + 0.5f) * Tunnel.TwoPi / 6f, r = 31f;
                    s.Tube(new[] { Around(a, r + 3f, -17f), Around(a, r + 2f, -6f), Around(a, r - 1f, 6f), Around(a, r - 7f, 24f) }, new[] { 0.3f, 1.3f, 1.6f, 0f }, 8);
                    s.Beam(Around(a, r - 0.4f, 2f), Around(a, 27f, 2f), 1f);
                }
            });
            // A piece of the hoop that came away and has not gone far.
            Transform loose = Joint(g, new Vector3(7f, 5f, -9f));
            loose.localRotation = Quaternion.Euler(11f, -17f, 6f);
            Put(loose, "Broken Hoop", hull, s => Band(s, 27f, 29.4f, 0f, 3f, 40, i => i > 0 && i < 5));
            for (int i = 0; i < 12; i++) Light(g, Around((i + 0.5f) * Tunnel.TwoPi / 12f, 17.6f, 13.6f), 0.6f, i % 3 == 0 ? Red : Amber, i % 3 / 3f, 0.6f);
            for (int i = 2; i < 10; i++) Light(g, Around((i + 0.5f) * Tunnel.TwoPi / 12f, 26.7f, -0.3f), 0.6f, Amber, -0.3f + i % 3 / 3f, 0.6f);
            Portal(g);
        }

        // ---------------------------------------------------------------- the Rim

        void Rim()
        {
            Material hull = Hull(0.5f, 4f), dark = Dull(0.34f), pane = Solid(t => new Color(0.07f, 0.08f, 0.2f), 0.15f);
            Material[] stone = { Solid(t => t.Rock * 0.5f, 0.09f, Surface.Rock, 9f), Solid(t => t.Rock * 0.68f, 0.09f, Surface.Rock, 6f) };
            Material grit = Solid(t => Color.Lerp(t.Rock, t.Accent, 0.35f) * 1.05f, 0.3f);
            // The current shows in what it carries: three streams of grit wound round the lane, all going down it with you.
            const int kinds = 4, slices = 24;
            var stream = new Mesh[kinds];
            for (int k = 0; k < kinds; k++)
            {
                var kit = new MeshKit();
                for (int i = 0; i < 150; i++)
                {
                    int arm = i % 3;
                    float z = (Hash(i, k + 40) - 0.5f) * Span / slices, off = Hash(i, k + 44) + Hash(i, k + 48) - 1f, a = arm * Tunnel.TwoPi / 3f + z * 0.0286f + off * 0.34f, r = 27f + 13f * (Hash(i, k + 52) + Hash(i, k + 56) - 1f) + 9f;
                    float size = 0.07f + 0.36f * Mathf.Pow(Hash(i, k + 60), 4f);
                    Vector3 p = Around(a, r, z), way = new Vector3(-Mathf.Sin(a) * 1.2f, Mathf.Cos(a) * 1.2f, 1f).normalized, x = Vector3.Cross(way, Vector3.up).normalized * size, y = Vector3.Cross(way, x).normalized * size, f = way * size * 3.4f;
                    for (int e = 0; e < 4; e++)
                    {
                        Vector3 u = e == 0 ? x : e == 1 ? y : e == 2 ? -x : -y, w = e == 0 ? y : e == 1 ? -x : e == 2 ? -y : x;
                        kit.Tri(p + u, p + w, p + f, u + w + f * 0.1f);
                        kit.Tri(p + u, p + w, p - f, u + w - f * 0.1f);
                    }
                }
                stream[k] = kit.Build("current");
            }
            for (int i = 0; i < slices; i++)
            {
                float z = (i + 0.5f) * Span / slices;
                // A whole turn in the length of it, so that it runs on without a break.
                Transform t = Node("Current", Vector3.zero), turn = Joint(t, Vector3.zero);
                turn.localRotation = Quaternion.Euler(0f, 0f, i * 360f / slices);
                Part(turn, "Grit", stream[i % kinds], grit, Vector3.zero, Vector3.zero, Vector3.one);
                Stand(t, 0f, 0f, Back + z);
            }
            // What went past the marker before you: buoys torn off their moorings, panes, a dish, half a hull.
            for (int i = 0; i < 12; i++)
            {
                Transform t = Node("Lost Buoy", Vector3.zero);
                Part(t, "Can", Buoy(), hull, Vector3.zero, Vector3.zero, Vector3.one * 1.2f);
                Put(t, "Mooring", dark, s => Cable(s, new Vector3(0f, -3.4f, 0f), new Vector3(1.6f + i % 3, -9f, 2f), -1f, 0.13f, 5));
                if (i % 3 == 0) Light(t, new Vector3(0f, 2.3f, 0f), 0.55f, Red, i * 0.13f, 0f);
                t.localRotation = Quaternion.Euler(Hash(i, 64) * 360f, Hash(i, 65) * 360f, 0f);
                float a = Hash(i, 66) * Tunnel.TwoPi;
                Stream(t, Around(a, 24f + 14f * Hash(i, 67), Back + (i + 0.5f) * Span / 12f), new Vector3(5f, 3f, 4f) * (Hash(i, 68) - 0.5f) * 3f);
            }
            for (int i = 0; i < 7; i++)
            {
                float s = i % 2 * 2f - 1f;
                Transform t = Node("Wreckage", Vector3.zero);
                if (i % 3 == 0) Kitbash.Of(i == 3 ? "GalacticLeopard_Main_Hold" : "Bridge_ModuleShort").Deep(17f).Coat(hull).Put(t);
                else if (i % 3 == 1) { Panes(t, 1, pane, dark); Kitbash.Of("Bridge_Pillar").Wide(6f).Coat(hull).Put(t, new Vector3(0f, -2f, 0f)); }
                else Kitbash.Of("Bridge_Dish").Wide(13f).Coat(hull).Put(t);
                t.localRotation = Quaternion.Euler(40f * Hash(i, 70), 360f * Hash(i, 71), 70f * (Hash(i, 72) - 0.5f));
                Stream(t, new Vector3(s * (46f + 12f * Hash(i, 73)), 44f * (Hash(i, 74) - 0.5f), Back + (i + 0.5f) * Span / 7f), new Vector3(1.4f, 2.4f, 1f) * s);
            }
            for (int i = 0; i < 26; i++)
            {
                float size = 0.6f + 4.4f * Hash(i, 75) * Hash(i, 76), a = Hash(i, 77) * Tunnel.TwoPi;
                Tumble("Rim Rock", Crag(i % 6 + 100, size > 2f ? 2 : 1), stone[i % 2], Around(a, 19f + size + 34f * Hash(i, 78), Back + (i + 0.5f) * Span / 26f), new Vector3(size, size * 0.75f, size * 1.1f), i, 8f);
            }
        }

        /// <summary>The Gyre: arms of dust and new light wound in on a dark eye that lies above the lane, tipped so that one side is near.</summary>
        Transform Gyre()
        {
            Transform end = Node("The Gyre", Vector3.zero);
            Quaternion tip = Quaternion.Euler(-61f, 14f, 0f);
            // From the eye outward along an arm: a point of the whirl, its depth pressed flat.
            Vector3 Whirl(float a, float r, float lift) { Vector3 p = tip * new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, lift); return new Vector3(p.x, p.y + 10f, 26f + p.z * 0.2f); }
            const float eye = 17f, reach = 150f;
            float Turn(float r) => 2.5f * Mathf.Log(r / eye);
            Veil v = Before(end);
            for (int arm = 0; arm < 2; arm++)
                for (int i = 0; i < 30; i++)
                {
                    float u = (i + 0.5f) / 30f, r = Mathf.Lerp(eye * 1.25f, reach, u * u * 0.5f + u * 0.5f), a = arm * Mathf.PI - Turn(r) + 0.1f * (Hash(i, arm + 80) - 0.5f), size = 13f + 0.4f * r;
                    int n = i + arm * 30;
                    // Warm where it is wound tight, violet going out, blue at the ends.
                    Transform card = v.Cloud(Look.CloudCard(n), true, Whirl(a, r, 2f * (Hash(n, 82) - 0.5f)), new Vector3(size, size * 0.56f, 1f), t =>
                    {
                        Color c = u < 0.35f ? Color.Lerp(new Color(1f, 0.6f, 0.42f), new Color(0.72f, 0.34f, 0.86f), u / 0.35f) : Color.Lerp(new Color(0.72f, 0.34f, 0.86f), new Color(0.2f, 0.4f, 0.9f), (u - 0.35f) / 0.65f);
                        return c * (0.34f * Mathf.Pow(1f - u, 0.8f) + 0.07f) * (0.7f + 0.6f * Hash(n, 83));
                    });
                    Vector3 way = Whirl(a - 0.12f, r * 1.05f, 0f) - Whirl(a, r, 0f);
                    card.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(way.y, way.x) * Mathf.Rad2Deg);
                }
            // The light round the eye, and the haze the whole of it lies in.
            v.Glow(new Vector3(0f, 10f, 30f), new Vector3(290f, 170f, 1f), t => new Color(0.36f, 0.2f, 0.62f) * 0.3f);
            v.Glow(new Vector3(0f, 10f, 28f), new Vector3(104f, 58f, 1f), t => new Color(1f, 0.56f, 0.46f) * 0.3f);
            // Suns caught in the arms, and what lies along the edge of the eye.
            Sculpt far = new Sculpt(), near = new Sculpt(), lip = new Sculpt();
            for (int i = 0; i < 260; i++)
            {
                float u = Hash(i, 84), r = Mathf.Lerp(eye * 1.1f, reach * 0.94f, u), a = i % 2 * Mathf.PI - Turn(r) + 0.9f * (Hash(i, 85) + Hash(i, 86) - 1f), size = 0.2f + 0.7f * Mathf.Pow(Hash(i, 87), 5f);
                (i % 5 == 0 ? near : far).Box(Whirl(a, r, 5f * (Hash(i, 88) - 0.5f)) + Vector3.back * 2f, Vector3.one * size, Quaternion.Euler(45f, 35f, i * 20f));
            }
            for (int i = 0; i < 90; i++)
            {
                float a = i * Tunnel.TwoPi / 90f + 0.05f * Hash(i, 89), r = eye * (1.02f + 0.16f * Hash(i, 90)), size = 0.3f + 0.5f * Hash(i, 91);
                lip.Box(Whirl(a, r, 0f) + Vector3.back, new Vector3(size * 3f, size, size), Quaternion.Euler(0f, 0f, Mathf.Atan2((tip * new Vector3(-Mathf.Sin(a), Mathf.Cos(a), 0f)).y, (tip * new Vector3(-Mathf.Sin(a), Mathf.Cos(a), 0f)).x) * Mathf.Rad2Deg));
            }
            MeshKit.Child(end, "Far Suns", far.Done("gyre suns"), Distant(t => new Color(0.72f, 0.74f, 1f) * 0.8f), Vector3.zero, Vector3.zero);
            MeshKit.Child(end, "Near Suns", near.Done("gyre near suns"), Distant(t => new Color(1f, 0.86f, 0.74f) * 1.25f), Vector3.zero, Vector3.zero);
            MeshKit.Child(end, "Lip", lip.Done("gyre lip"), Distant(t => new Color(1f, 0.55f, 0.36f) * 0.75f), Vector3.zero, Vector3.zero);
            return end;
        }
    }
}
