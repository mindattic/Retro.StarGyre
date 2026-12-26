using System;
using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Stage 1, Outer Relay (RSG-T278): the last manned station, and what it has been watching. The Relay Roads, a lit fairway along
    /// the station's flank, its great wheels turning about the spine; through the dock ring to the Listening Field, dishes by the
    /// hundred that all wait on one word, and the great dish standing among them; and past the last marker to the Rim, where there
    /// is nothing left but the current that goes in down the lane, and what it carries.
    /// It is the first thing anyone flies: the middle of the view is kept clear, and whatever is large stands 24 or more off.
    /// </summary>
    public sealed class OuterRelay : StagePlace
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() => Biomes.Own<OuterRelay>(1);

        static readonly Color Guide = new Color(0.3f, 0.95f, 1f), Amber = new Color(1f, 0.62f, 0.2f), Red = new Color(1f, 0.2f, 0.12f), Warm = new Color(1f, 0.8f, 0.52f);

        protected override District[] Stretch() => new[]
        {
            new District { Name = "The Relay Roads", Build = Roads, Up = 4f, Look = t => { t.Fog = new Color(0.026f, 0.046f, 0.094f); t.Background = new Color(0.009f, 0.015f, 0.036f); t.FogStart = 60f; t.FogEnd = 215f; }, Air = new Surrounds.Place { Banks = 16, Thick = 0.12f, Size = 52f, Tint = 0.3f } },
            new District
            {
                Name = "The Listening Field", From = 0.3f, Gate = DockRing, Build = Field, Up = 3f,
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
                Name = "The Rim", From = 0.63f, Gate = LastMarker, Build = Rim, Up = 6f,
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

        readonly List<Transform> wheels = new List<Transform>();

        protected override void Moving(float dt)
        {
            foreach (Transform w in wheels) w.localRotation *= Quaternion.Euler(0f, 0f, 9f * dt);
        }

        /// <summary>Where the crew live: two wheels that turn about the spine, cabins all round them, a lit deck to each.</summary>
        void Wheels(float bay, Material hull, Material trim, Material deck)
        {
            const int cabins = 10;
            Quaternion At(int i) => Quaternion.Euler(0f, 0f, (i + 0.5f) * 360f / cabins);
            Mesh rim = new Sculpt().With(s =>
            {
                s.Hoop(Vector3.zero, Vector3.right, Vector3.up, 13f, 1.5f, 40, 8);
                for (int i = 0; i < cabins; i++) if (i != 6) s.Box(At(i) * new Vector3(13.2f, 0f, 0f), new Vector3(4.6f, 5.4f, 6f), At(i)).Box(At(i) * new Vector3(15.8f, 0f, 0f), new Vector3(0.8f, 3.4f, 4f), At(i));
            }).Done("wheel rim"), spokes = new Sculpt().With(s =>
            {
                for (int e = -1; e <= 1; e += 2) s.Hoop(Vector3.forward * e * 1.8f, Vector3.right, Vector3.up, 6.6f, 0.6f, 28, 6);
                for (int i = 0; i < cabins; i += 2)
                    for (int e = -1; e <= 1; e += 2) s.Beam(At(i) * new Vector3(6.4f, 0f, e * 1.8f), At(i) * new Vector3(12f, 0f, e * 0.8f), 0.8f);
                for (int i = 0; i < 4; i++) { Vector3 o = Quaternion.Euler(0f, 0f, 45f + 90f * i) * Vector3.right; s.Beam(o * 6.6f + Vector3.back * 1.8f, o * 6.6f + Vector3.forward * 1.8f, 1.1f); }
            }).Done("wheel spokes"), lit = new Sculpt().With(s =>
            {
                for (int i = 0; i < cabins; i++) if (i != 6 && i != 2) s.Box(At(i) * new Vector3(13.3f, 0f, -3.1f), new Vector3(1.5f, 4.2f, 0.3f), At(i));
            }).Done("wheel decks");
            for (int i = 2; i < 6; i += 3)
            {
                Transform t = Node("Station Wheel", Vector3.zero), w = Joint(t, Vector3.zero);
                Part(w, "Rim", rim, hull, Vector3.zero, Vector3.zero, Vector3.one);
                Part(w, "Spokes", spokes, trim, Vector3.zero, Vector3.zero, Vector3.one);
                Part(w, "Decks", lit, deck, Vector3.zero, Vector3.zero, Vector3.one);
                wheels.Add(w);
                Stand(t, -40f, -7.5f, Back + i * bay);
            }
        }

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

        async void Roads()
        {
            Material hull = Hull(0.62f), trim = Hull(0.44f, 4f), dark = Dull(0.4f), can = Hull(0.7f, 3f), pane = Solid(t => new Color(0.06f, 0.11f, 0.24f), 0.2f), deck = Decks(7f);
            // The fairway: lamps in pairs, low on either hand, that run away ahead of you one after another.
            const int pairs = 11;
            await Slices.Breath;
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
            await Slices.Breath;
            Mesh spine = new Sculpt().With(s =>
            {
                Lattice(s, new Vector3(0f, 0f, -bay * 0.5f), new Vector3(0f, 0f, bay * 0.5f), 6f, 6f, 0.7f, 7);
                s.Tube(new[] { new Vector3(-1.4f, -1f, -bay * 0.5f), new Vector3(-1.4f, -1f, bay * 0.5f) }, new[] { 0.7f, 0.7f }, 8).Tube(new[] { new Vector3(1.4f, 0.6f, -bay * 0.5f), new Vector3(1.4f, 0.6f, bay * 0.5f) }, new[] { 0.5f, 0.5f }, 8);
            }).Done("relay spine");
            for (int i = 0; i < bays; i++)
            {
                await Slices.Breath;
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

            Wheels(bay, hull, trim, deck);

            // Berths on the right hand, lower: a boom out from below, a cradle, and a ship made fast in it.
            await Slices.Breath;
            Mesh boom = new Sculpt().With(s =>
            {
                Lattice(s, new Vector3(16f, -44f, 0f), new Vector3(0f, -9f, 0f), 4f, 4f, 0.6f, 8);
                Lattice(s, new Vector3(0f, -7.6f, -13f), new Vector3(0f, -7.6f, 13f), 3f, 2.4f, 0.5f, 7);
                for (int k = -1; k <= 1; k++) s.Beam(new Vector3(-5.5f, -1f, k * 9f), new Vector3(0f, -7f, k * 9f), 0.7f).Beam(new Vector3(5.5f, -1f, k * 9f), new Vector3(0f, -7f, k * 9f), 0.7f).Box(new Vector3(-5.6f, -0.4f, k * 9f), new Vector3(0.7f, 1.8f, 2.6f)).Box(new Vector3(5.6f, -0.4f, k * 9f), new Vector3(0.7f, 1.8f, 2.6f));
            }).Done("berth");
            string[] calls = { "StriderOx", "VoidWhale", "GalacticLeopard", "StriderOx" };
            for (int i = 0; i < 4; i++)
            {
                await Slices.Breath;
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
                await Slices.Breath;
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

        /// <summary>A sheet that goes right round and meets itself: light the two edges as one.</summary>
        internal static Mesh Closed(Mesh sheet, int across)
        {
            Vector3[] n = sheet.normals;
            for (int i = 0; i + across < n.Length; i += across + 1) n[i] = n[i + across] = (n[i] + n[i + across]).normalized;
            sheet.normals = n;
            return sheet;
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
        async void DockRing()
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
                await Slices.Breath;
                float a = (k + 0.5f) * Tunnel.TwoPi / 4f;
                Transform arm = Joint(g, Around(a, 53f, 7f));
                arm.localRotation = Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg - 90f);
                Kitbash.Of(k % 2 == 0 ? "Bridge_ModuleShort" : "Hangars_Hangar").Wide(17f).Coat(k % 2 == 0 ? hull : trim).Put(arm);
                Light(arm, new Vector3(0f, 9f, -6f), 0.9f, Red, k * 0.25f, 0.5f);
            }
            await Slices.Breath;
            for (int i = 0; i < 16; i++) Light(g, Around((i + 0.5f) * Tunnel.TwoPi / 16f, 16.2f, -0.6f), 0.55f, i % 4 == 0 ? Amber : Guide, i / 16f, 0.8f);
            await Slices.Breath;
            Portal(g);
        }

        // ---------------------------------------------------------------- the Listening Field

        async void Field()
        {
            Material skin = Hull(0.62f, 5f), frame = Hull(0.4f, 4f), dark = Dull(0.38f), wire = Dull(0.6f);
            // A dish of the field: its bowl, and the yoke and trunk it turns on. One mesh each, 10 across the half.
            await Slices.Breath;
            Mesh bowl = new Sculpt().With(s => Bowl(s, Vector3.zero, Quaternion.identity, 10f, 3f, 24, 4)).Done("field dish");
            await Slices.Breath;
            Mesh yoke = new Sculpt().With(s =>
            {
                for (int k = -1; k <= 1; k += 2) s.Beam(new Vector3(k * 5f, 0f, 1.4f), new Vector3(k * 5.4f, -6f, 4.4f), 1f).Beam(new Vector3(k * 5.4f, -6f, 4.4f), new Vector3(0f, -9f, 4.4f), 1.1f);
                s.Rod(new Vector3(-5.6f, 0f, 1.5f), new Vector3(5.6f, 0f, 1.5f), 0.7f, 8).Box(new Vector3(0f, -1f, 5f), new Vector3(4f, 3f, 3f)).Rod(new Vector3(0f, -8f, 4.4f), new Vector3(0f, -11f, 4.4f), 2f, 12, 2.6f);
                Lattice(s, new Vector3(0f, -11f, 4.4f), new Vector3(0f, -46f, 4.4f), 3.4f, 3.4f, 0.6f, 9);
                s.Box(new Vector3(0f, -13f, 4.4f), new Vector3(5.4f, 1f, 5.4f)).Box(new Vector3(2.4f, -17f, 4.4f), new Vector3(2f, 4f, 3f));
            }).Done("field yoke");
            for (int i = 0; i < 16; i++)
            {
                await Slices.Breath;
                if (i == 7) { GreatDish(yoke, frame, skin, Back + 7.5f * Span / 16f); continue; }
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
                await Slices.Breath;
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
                await Slices.Breath;
                Transform t = Node("Array", Vector3.zero);
                Part(t, "Beams", beams[i % 2], dark, Vector3.zero, Vector3.zero, Vector3.one);
                Part(t, "Poles", poles[i % 2], wire, Vector3.zero, Vector3.zero, Vector3.one);
                for (int k = 0; k < 2; k++) Light(t, new Vector3((i * 5 % 7 - 3) * 15f + k * 30f - 15f, -23f, (k - 0.5f) * 8f), 0.5f, new Color(0.36f, 1f, 0.72f), i * 0.37f + k * 0.5f, 0.3f);
                Stand(t, 0f, 0f, Back + (i + 0.5f) * plot);
            }
            // Overhead, the feed cables, from mast to mast on either side.
            await Slices.Breath;
            Mesh line = new Sculpt().With(s => { for (int k = 0; k < 5; k++) Cable(s, new Vector3(-9f + k * 4.5f, 0f, -Span / 10f), new Vector3(-9f + k * 4.5f, 0f, Span / 10f), 4.5f, 0.24f, 9); s.Beam(new Vector3(-10f, 0f, -Span / 10f), new Vector3(10f, 0f, -Span / 10f), 0.8f); }).Done("feed cables");
            await Slices.Breath;
            for (int i = 0; i < 5; i++) for (int s = -1; s <= 1; s += 2) { Transform t = Node("Feed Line", Vector3.zero); Part(t, "Line", line, wire, Vector3.zero, Vector3.zero, Vector3.one); Stand(t, s * 38f, 36f, Back + (i + 0.5f) * Span / 5f); }
        }

        /// <summary>The great dish, sixty across among the rest of them: courses of plate, a bright rim with a lamp on every rib, and the horn on its four legs.</summary>
        void GreatDish(Mesh yoke, Material frame, Material skin, float z)
        {
            const float r = 30f, deep = 9f;
            Transform t = Node("The Great Dish", Vector3.zero);
            Part(t, "Yoke", yoke, frame, Vector3.zero, new Vector3(0f, 34f, 0f), Vector3.one * (r / 10f));
            Transform d = Joint(t, Vector3.zero);
            d.localRotation = Quaternion.Euler(13f, 34f, 0f);
            Vector3 On(float a, float u) => new Vector3(Mathf.Cos(a) * r * u, Mathf.Sin(a) * r * u, -deep * u * u);
            Put(d, "Bowl", skin, s => Bowl(s, Vector3.zero, Quaternion.identity, r, deep, 48, 7));
            var horn = new Vector3(0f, 0f, -deep - 11f);
            Put(d, "Ribs", frame, s =>
            {
                s.Hoop(new Vector3(0f, 0f, -deep), Vector3.right, Vector3.up, r, 0.8f, 48, 6);
                for (int i = 0; i < 24; i++) for (int k = 1; k < 7; k++) s.Beam(On(i * Tunnel.TwoPi / 24f, k / 7f) + Vector3.back * 0.1f, On(i * Tunnel.TwoPi / 24f, (k + 1f) / 7f) + Vector3.back * 0.1f, 0.34f);
                for (int i = 0; i < 4; i++) { float a = (i + 0.5f) * Tunnel.TwoPi / 4f; for (int e = -1; e <= 1; e += 2) s.Beam(On(a + e * 0.06f, 0.9f), horn + Around(a, 1.2f, 0f), 0.5f); }
                s.Rod(horn + Vector3.forward * 1.6f, horn + Vector3.back * 1.4f, 2.2f, 12, 1.6f).Rod(horn + Vector3.forward * 3.4f, horn + Vector3.forward * 1.6f, 0.9f, 10, 2f);
            });
            for (int i = 0; i < 24; i += 3) Light(d, On(i * Tunnel.TwoPi / 24f, 1.03f) + Vector3.back * 0.8f, 0.6f, i % 6 == 0 ? Red : new Color(0.36f, 1f, 0.72f), i / 24f, 0.35f);
            Stand(t, 64f, 8f, z);
        }

        // ---------------------------------------------------------------- the last marker

        /// <summary>The marker at the end of the charts: three hoops one behind another, the outer ones broken, and lances that point the way in.</summary>
        async void LastMarker()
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
            await Slices.Breath;
            for (int i = 0; i < 12; i++) Light(g, Around((i + 0.5f) * Tunnel.TwoPi / 12f, 17.6f, 13.6f), 0.6f, i % 3 == 0 ? Red : Amber, i % 3 / 3f, 0.6f);
            await Slices.Breath;
            for (int i = 2; i < 10; i++) Light(g, Around((i + 0.5f) * Tunnel.TwoPi / 12f, 26.7f, -0.3f), 0.6f, Amber, -0.3f + i % 3 / 3f, 0.6f);
            await Slices.Breath;
            Portal(g);
        }

        // ---------------------------------------------------------------- the Rim

        async void Rim()
        {
            Material hull = Hull(0.5f, 4f), dark = Dull(0.34f), pane = Solid(t => new Color(0.07f, 0.08f, 0.2f), 0.15f);
            Material[] stone = { Solid(t => t.Rock * 0.5f, 0.09f, Surface.Rock, 9f), Solid(t => t.Rock * 0.68f, 0.09f, Surface.Rock, 6f) };
            Material grit = Solid(t => Color.Lerp(t.Rock, t.Accent, 0.35f) * 1.05f, 0.3f);
            // The current shows in what it carries: three streams of grit wound round the lane, all going down it with you.
            const int kinds = 4, slices = 24;
            var stream = new Mesh[kinds];
            for (int k = 0; k < kinds; k++)
            {
                await Slices.Breath;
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
                await Slices.Breath;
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
                await Slices.Breath;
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
                await Slices.Breath;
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
                await Slices.Breath;
                float size = 0.6f + 4.4f * Hash(i, 75) * Hash(i, 76), a = Hash(i, 77) * Tunnel.TwoPi;
                Tumble("Rim Rock", Crag(i % 6 + 100, size > 2f ? 2 : 1), stone[i % 2], Around(a, 19f + size + 34f * Hash(i, 78), Back + (i + 0.5f) * Span / 26f), new Vector3(size, size * 0.75f, size * 1.1f), i, 8f);
            }
        }
    }
}
