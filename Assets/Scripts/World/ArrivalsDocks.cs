using System;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Stage 81, Arrivals (RSG-T273): the way in to Lastlight by its harbour. The Mole, a breakwater of ships sunk in line with
    /// the city's light standing over them; through the harbour fort to the Long Quay, low terraces of cargo under sodium lamps
    /// and the biggest ship that ever came in; and through the caisson to the Graving Dock, a stone pit where ships stand
    /// on blocks being cut up or put back together, the sea gate half open on the city at the end of it.
    /// The stage keeps freighters 14.6 to either side, crane legs at 17.6 and the arms' towers from 21 to 50, near the lane's
    /// height; its departures board hangs 38 wide from 10 to 34 up in the second district, so nothing there stands in front of it.
    /// </summary>
    public sealed class ArrivalsDocks : CityPlace
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() => Biomes.Own<ArrivalsDocks>(81);

        static readonly Color Sodium = new Color(1f, 0.6f, 0.2f), Arc = new Color(0.62f, 0.84f, 1f), Beacon = new Color(1f, 0.2f, 0.12f), Rust = new Color(0.4f, 0.2f, 0.12f);
        const float Sea = -21.2f;

        protected override District[] Stretch() => new[]
        {
            new District
            {
                Name = "The Mole", Build = Mole, Mark = HarbourLight, Up = 0f,
                Look = t =>
                {
                    t.Rock = new Color(0.27f, 0.28f, 0.42f); t.Accent = new Color(1f, 0.72f, 0.3f);
                    t.Fog = new Color(0.085f, 0.09f, 0.2f); t.Background = new Color(0.026f, 0.026f, 0.075f);
                    t.FogStart = 38f; t.FogEnd = 178f;
                },
                Air = new Surrounds.Place { Banks = 40, Thick = 0.32f, Size = 34f, Tint = 0.08f, From = 190f, To = 350f }
            },
            new District
            {
                Name = "The Long Quay", From = 0.3f, Gate = Fort, Build = LongQuay, Mark = Leviathan, Up = 0f,
                Look = t =>
                {
                    t.Rock = new Color(0.38f, 0.33f, 0.29f); t.Accent = Sodium;
                    t.Fog = new Color(0.2f, 0.115f, 0.05f); t.Background = new Color(0.06f, 0.034f, 0.024f);
                    t.FogStart = 34f; t.FogEnd = 160f;
                },
                Air = new Surrounds.Place { Banks = 34, Thick = 0.28f, Size = 30f, Tint = 0.35f, From = 195f, To = 345f }
            },
            new District
            {
                Name = "The Graving Dock", From = 0.62f, Gate = Caisson, Build = GravingDock, Mark = SeaGate, Up = 0f,
                Look = t =>
                {
                    t.Rock = new Color(0.4f, 0.47f, 0.49f); t.Accent = Arc;
                    t.Fog = new Color(0.15f, 0.225f, 0.25f); t.Background = new Color(0.07f, 0.11f, 0.13f);
                    t.FogStart = 32f; t.FogEnd = 168f;
                },
                Air = new Surrounds.Place { Banks = 28, Thick = 0.26f, Size = 28f, Pale = 0.2f, Tint = 0.12f, From = 200f, To = 340f }
            }
        };

        Material Rusty(float how, float rust) => Solid(t => Color.Lerp(Color.Lerp(t.Rock, new Color(0.36f, 0.38f, 0.42f), 0.4f), Rust, rust) * how, 0.08f, Surface.Plate, 5f);

        // ---------------------------------------------------------------- the Mole

        async void Mole()
        {
            Material[] hull = { Rusty(0.7f, 0.5f), Rusty(0.5f, 0.2f), Rusty(0.8f, 0.75f) };
            Material works = Rusty(0.42f, 0.3f), dead = Rooms(t => t.Rock * 0.4f, Color.black, 8f), block = Concrete(0.8f, 7f), shade = Concrete(0.5f, 9f), lamp = Shine(t => t.Accent * 1.8f), red = Shine(t => Beacon * 1.8f), iron = Iron(0.4f);
            Water(Sea, Solid(t => t.Fog * 0.6f, 0.12f), 1.2f);

            // Ships sunk in line to break the sea, some on their sides, some down by the head.
            for (int i = 0; i < 14; i++)
            {
                await Slices.Breath;
                float s = i % 2 * 2f - 1f, size = 1.25f + 0.5f * Hash(i, 100);
                Transform n = Node("Sunk Ship", Vector3.zero);
                Quaternion lie = Quaternion.Euler(-13f + 22f * Hash(i, 101), (i % 3 == 0 ? 170f : -8f) + 24f * Hash(i, 102), s * (10f + 40f * Hash(i, 103)));
                Float(n, i % 3 == 1 ? 1 : 0, hull[i % 3], works, dead, i % 5 == 0 ? red : works, new Vector3(s * (43f + 7f * Hash(i, 104)), Sea - 5f, 0f), lie, size);
                Stream(n, new Vector3(0f, 0f, Back + (i / 2 + 0.25f + 0.5f * (i % 2)) * Span / 7f));
            }
            // More of them farther out, no more than bows and masts.
            for (int i = 0; i < 8; i++)
            {
                await Slices.Breath;
                float s = i % 2 * 2f - 1f;
                Transform n = Node("Sunk Ship", Vector3.zero);
                Float(n, i % 2, hull[(i + 1) % 3], works, dead, works, new Vector3(s * (82f + 20f * Hash(i, 105)), Sea - 6f, 0f), Quaternion.Euler(-34f + 14f * Hash(i, 106), 200f * Hash(i, 107), s * 12f), 1.9f);
                Stream(n, new Vector3(0f, 0f, Back + (i + 0.5f) * Span / 8f));
            }
            // Four-legged blocks heaped along the foot of the wall, as they came off the barge.
            await Slices.Breath;
            Mesh jack = new Sculpt().With(k =>
            {
                foreach (Vector3 d in new[] { Vector3.up, new Vector3(0.94f, -0.33f, 0f), new Vector3(-0.47f, -0.33f, 0.82f), new Vector3(-0.47f, -0.33f, -0.82f) }) k.Tube(new[] { Vector3.zero, d * 1.5f, d * 1.62f }, new[] { 0.78f, 0.5f, 0.36f }, 7);
            }).Done("breakwater block");
            for (int i = 0; i < 26; i++)
            {
                await Slices.Breath;
                float s = i % 2 * 2f - 1f;
                Transform n = Node("Blocks", Vector3.zero);
                for (int k = 0; k < 7; k++)
                {
                    float u = Hash(i * 9 + k, 108), size = 1.7f + 0.9f * Hash(i * 9 + k, 109);
                    Part(n, "Block", jack, k % 3 == 0 ? shade : block, new Vector3(s * (24.5f + 11f * u), Sea + 0.4f + 5f * u * (k % 2 == 0 ? 1f : 0.55f), (k - 3f) * 1.98f), new Vector3(360f * Hash(k, 110 + i), 360f * Hash(k, 111 + i), 90f * k), Vector3.one * size);
                }
                Weld(n);
                Stream(n, new Vector3(0f, 0f, Back + (i / 2 + 0.5f * (i % 2)) * Span / 13f));
            }
            // Marks that stand in the water by the channel, and the causeway's lamp standards along the hulls.
            for (int i = 0; i < 10; i++)
            {
                await Slices.Breath;
                float s = i % 2 * 2f - 1f, x = s * (21f + 2f * Hash(i, 112));
                Transform n = Node("Channel Mark", Vector3.zero);
                Put(n, "Piles", iron, k =>
                {
                    for (int e = 0; e < 3; e++) { float a = e * Tunnel.TwoPi / 3f; k.Rod(new Vector3(x + 1.9f * Mathf.Cos(a), Sea - 2f, 1.9f * Mathf.Sin(a)), new Vector3(x + 0.6f * Mathf.Cos(a), Sea + 8f, 0.6f * Mathf.Sin(a)), 0.34f, 7); }
                    k.Hoop(new Vector3(x, Sea + 3.4f, 0f), Vector3.right, Vector3.forward, 1.5f, 0.2f, 12, 4).Box(new Vector3(x, Sea + 8.2f, 0f), new Vector3(2.4f, 0.4f, 2.4f)).Beam(new Vector3(x, Sea + 8f, 0f), new Vector3(x, Sea + 11.4f, 0f), 0.24f);
                    for (int e = 0; e < 4; e++) k.Beam(new Vector3(x + (e % 2 * 2 - 1) * 1.1f, Sea + 8.3f, (e / 2 * 2 - 1) * 1.1f), new Vector3(x + (e % 2 * 2 - 1) * 1.1f, Sea + 9.6f, (e / 2 * 2 - 1) * 1.1f), 0.12f);
                });
                Put(n, "Board", i % 4 < 2 ? red : Shine(t => Lastlight.Green * 1.2f), k => k.Box(new Vector3(x, Sea + 10.4f, -0.3f), new Vector3(1.5f, 1.5f, 0.16f), Quaternion.Euler(0f, 0f, 45f)));
                Light(n, new Vector3(x, Sea + 12f, 0f), 0.6f, i % 4 < 2 ? Beacon : Lastlight.Green, i * 0.17f, 0.35f);
                Stream(n, new Vector3(0f, 0f, Back + (i / 2 + 0.5f) * Span / 5f));
            }
            for (int i = 0; i < 8; i++)
            {
                await Slices.Breath;
                float s = i % 2 * 2f - 1f, x = s * 35f;
                Transform n = Node("Standard", Vector3.zero);
                Put(n, "Standard", iron, k => { Lattice(k, new Vector3(x, Sea - 1f, 0f), new Vector3(x, 15f, 0f), 2f, 2f, 0.32f, 9); k.Box(new Vector3(x, 15.6f, 0f), new Vector3(7f, 0.5f, 2.4f)); });
                Put(n, "Floodlights", lamp, k => { for (int e = -1; e <= 1; e++) k.Box(new Vector3(x + e * 2.3f, 14.9f, -0.7f), new Vector3(1.5f, 0.9f, 0.3f), Quaternion.Euler(30f, 0f, 0f)); });
                Stream(n, new Vector3(0f, 0f, Back + (i + 0.3f) * Span / 8f));
            }
        }

        /// <summary>The city from the sea: a hill of lit hulls and towers, and the harbour light before it on a tower made of a ship stood on end.</summary>
        Transform HarbourLight()
        {
            Transform end = Node("The Harbour Light", Vector3.zero);
            Material[] tone = Far(t => new Color(0.4f, 0.42f, 0.72f)), near = Far(t => new Color(0.62f, 0.54f, 0.62f));
            var s = new Sculpt();
            // Behind: terrace over terrace, wrecks built into it, spires at the top.
            for (int i = 0; i < 46; i++)
            {
                float u = Hash(i, 113) * 2f - 1f, x = u * 92f, crest = 34f * Mathf.Exp(-u * u * 2.6f) + 5f, h = crest * (0.45f + 0.55f * Hash(i, 114)) + 7f, w = 2.6f + 3.4f * Hash(i, 115);
                if (i % 6 == 0) { Quaternion q = Quaternion.Euler(-62f - 20f * Hash(i, 116), 0f, 40f * u); s.Tube(new[] { new Vector3(x, h - 34f, 12f) - q * Vector3.forward * 12f, new Vector3(x, h - 34f, 12f), new Vector3(x, h - 34f, 12f) + q * Vector3.forward * 15f }, new[] { 4.2f, 4.6f, 0.6f }, 7, 0.7f); continue; }
                s.Pier(new Vector3(x, -34f, 6f + 12f * Hash(i, 117)), new[] { new Vector3(0f, w * 1.5f, 3f), new Vector3(h * 0.5f, w * 1.5f, 3f), new Vector3(h * 0.5f, w, 2.4f), new Vector3(h, w * 0.9f, 2.2f), new Vector3(h, w * 0.4f, 1f), new Vector3(h + 7f * Hash(i, 118), 0.3f, 0.3f) }, 0.6f, Quaternion.identity);
            }
            Relief(end, s.Done("city hill"), tone, new Vector3(-0.5f, 0.5f, -0.5f), 0.1f);
            Material window = Distant(t => new Color(1f, 0.68f, 0.34f) * 1.1f), cold = Distant(t => new Color(0.5f, 0.8f, 1f) * 0.9f), light = Distant(t => new Color(1f, 0.92f, 0.7f) * 2.2f);
            for (int h = 0; h < 2; h++)
                Put(end, "Windows", h == 0 ? window : cold, k => { for (int i = 0; i < 90; i++) { if ((i % 4 == 0 ? 1 : 0) != h) continue; float u = Hash(i, 119) * 2f - 1f; u *= Mathf.Abs(u) * 0.3f + 0.7f; k.Box(new Vector3(u * 88f, -32f + (36f * Mathf.Exp(-u * u * 2.6f)) * Hash(i, 120), 2.4f - (h == 0 ? 0f : 0.16f)), new Vector3(0.5f + 1.4f * Hash(i, 121), 0.55f, 0.2f)); } });
            // The light: an old hull stood on her stern, ribs showing, a gallery and a lantern at her bow.
            var tower = new Sculpt();
            const float x0 = -17f;
            tower.Tube(new[] { new Vector3(x0, -30f, -6f), new Vector3(x0, -22f, -6f), new Vector3(x0, 0f, -6f), new Vector3(x0, 16f, -6f), new Vector3(x0, 22f, -6f) }, new[] { 7.4f, 6.8f, 5.6f, 3.6f, 2.6f }, 12, 0.8f);
            for (int k = 0; k < 8; k++) { float y = -25f + k * 6f, w = Mathf.Lerp(7.4f, 3.4f, k / 7f); tower.Hoop(new Vector3(x0, y, -6f), Vector3.right, Vector3.forward * 0.8f, w, 0.5f, 16, 4); }
            for (int e = -1; e <= 1; e += 2) tower.Beam(new Vector3(x0 + e * 7f, -24f, -8f), new Vector3(x0 + e * 3f, 18f, -8f), 0.9f).Rod(new Vector3(x0 + e * 3.4f, -34f, -6f), new Vector3(x0 + e * 3.4f, -29f, -6f), 2.8f, 12);
            tower.Tube(new[] { new Vector3(x0, 21.4f, -6f), new Vector3(x0, 22.6f, -6f), new Vector3(x0, 23.4f, -6f) }, new[] { 2.6f, 5f, 5f }, 14);
            for (int k = 0; k < 8; k++) { float a = k * Tunnel.TwoPi / 8f; tower.Beam(new Vector3(x0 + Mathf.Cos(a) * 3f, 23f, -6f + Mathf.Sin(a) * 3f), new Vector3(x0 + Mathf.Cos(a) * 3f, 28f, -6f + Mathf.Sin(a) * 3f), 0.34f); }
            tower.Tube(new[] { new Vector3(x0, 28f, -6f), new Vector3(x0, 28.8f, -6f), new Vector3(x0, 31f, -6f), new Vector3(x0, 34f, -6f) }, new[] { 4f, 4f, 1.4f, 0.1f }, 14);
            for (int k = 0; k < 9; k++) tower.Lump(new Vector3(x0 + (k - 4f) * 5f, -33f + 2.4f * Hash(k, 122), -8f), new Vector3(4.6f, 4f + 2f * Hash(k, 123), 4f), Quaternion.Euler(0f, k * 50f, 0f), 0.24f, 8, 5);
            Relief(end, tower.Done("harbour light"), near, new Vector3(-0.7f, 0.3f, -0.5f), 0.04f);
            Put(end, "Lantern", light, k => k.Lump(new Vector3(x0, 25.6f, -6f), new Vector3(2f, 2.2f, 2f), Quaternion.identity, 0f, 10, 7));
            Veil air = Before(end);
            air.Glow(new Vector3(0f, -12f, 26f), new Vector3(200f, 90f, 1f), t => new Color(1f, 0.62f, 0.34f) * 0.2f);
            air.Glow(new Vector3(x0, 25.6f, -14f), new Vector3(60f, 60f, 1f), t => new Color(1f, 0.86f, 0.6f) * 0.7f);
            beam = air.Glow(new Vector3(x0, 25.6f, -16f), new Vector3(190f, 5f, 1f), t => new Color(1f, 0.88f, 0.62f) * 0.55f);
            return end;
        }
        Transform beam;

        protected override void Moving(float dt)
        {
            // The light goes round: its beam draws out to one side, shuts up to nothing and opens to the other.
            if (beam != null) beam.localScale = new Vector3(20f + 190f * Mathf.Abs(Mathf.Cos(Clock * 0.7f)), 5f, 1f);
        }

        // ---------------------------------------------------------------- the fort

        /// <summary>The harbour fort: two drum towers and the wall between them, the boom gate drawn up over the channel.</summary>
        async void Fort()
        {
            Transform g = Node("Harbour Fort", Vector3.zero);
            Material stone = Solid(t => t.Rock * 0.72f, 0.09f, Surface.Stone, 9f), pale = Worn(t => t.Rock * 1.05f, 0.1f, 8f), iron = Iron(0.42f), hazard = Solid(t => new Color(0.5f, 0.36f, 0.1f), 0.1f, Surface.Hazard, 3f), lamp = Shine(t => Sodium * 1.7f), red = Shine(t => Beacon * 1.8f), slits = Rooms(t => t.Rock * 0.4f, Warm, 7f);
            float Hole(float a, float u) => Mathf.Min(18.8f / Mathf.Max(0.05f, Mathf.Abs(Mathf.Cos(a))), (Mathf.Sin(a) > 0f ? 17.2f : 22.8f) / Mathf.Max(0.05f, Mathf.Abs(Mathf.Sin(a))));
            float Out(float a) => Builder.Edge(a, 90f, 34f, 25f);
            await Slices.Breath;
            Mesh[] m = Bore(Hole, Out, 0f, 16f, 80, 0f, 2, (a, r, face) => face == 0 ? 1 : 0);
            Part(g, "Wall", m[0], stone, Vector3.zero, Vector3.zero, Vector3.one); Part(g, "Channel", m[1], pale, Vector3.zero, Vector3.zero, Vector3.one);
            Part(g, "Wall Edge", Builder.Rim(Out, 0f, 16f, 80), pale, Vector3.zero, Vector3.zero, Vector3.one);
            Put(g, "Drums", stone, s =>
            {
                for (int e = -1; e <= 1; e += 2)
                {
                    var c = new Vector3(e * 33f, 0f, 4f);
                    s.Tube(new[] { c + Vector3.up * -25f, c + Vector3.up * -16f, c + Vector3.up * 30f, c + Vector3.up * 34f, c + Vector3.up * 38f }, new[] { 15.5f, 13f, 11.8f, 13.8f, 13.8f }, 20);
                    for (int k = 0; k < 14; k++) { float a = k * Tunnel.TwoPi / 14f; s.Box(c + new Vector3(Mathf.Cos(a) * 12.8f, 39.6f, Mathf.Sin(a) * 12.8f), new Vector3(3f, 3.4f, 2f), Quaternion.Euler(0f, 90f - a * Mathf.Rad2Deg, 0f)); }
                }
                for (int k = 0; k < 22; k++) { float x = (k - 10.5f) * 8f; if (Mathf.Abs(Mathf.Abs(x) - 33f) > 14f) s.Box(new Vector3(x, 35.6f, 1f), new Vector3(4.6f, 3.4f, 2.4f)); }
            });
            Put(g, "Gun Decks", slits, s => { for (int e = -1; e <= 1; e += 2) s.Tube(new[] { new Vector3(e * 33f, 19f, 4f), new Vector3(e * 33f, 25f, 4f) }, new[] { 12.9f, 12.7f }, 20); });
            Put(g, "Guns", iron, s =>
            {
                for (int e = -1; e <= 1; e += 2)
                {
                    var c = new Vector3(e * 33f, 41f, 4f);
                    s.Pier(c, new[] { new Vector3(-2f, 5f, 5f), new Vector3(2f, 4.6f, 5f), new Vector3(4.4f, 2.6f, 3f) }, 1.6f, Quaternion.identity);
                    for (int k = -1; k <= 1; k += 2) s.Rod(c + new Vector3(k * 1.5f, 2f, -4f), c + new Vector3(k * 1.5f, 6f, -17f), 0.6f, 8).Rod(c + new Vector3(k * 1.5f, 5.5f, -15.4f), c + new Vector3(k * 1.5f, 6.2f, -17.6f), 0.9f, 8);
                    // Slots for the boom gate, its chains, the winding drums on the wall.
                    s.Box(new Vector3(e * 20.2f, 1f, -1.4f), new Vector3(1.6f, 50f, 1.8f)).Rod(new Vector3(e * 9f, 29.5f, -2.6f), new Vector3(e * 17f, 29.5f, -2.6f), 1.9f, 12);
                    Chain(s, new Vector3(e * 13f, 28f, -4.4f), new Vector3(e * 13f, 22f, -4.4f), 0f, 1.2f);
                }
            });
            Put(g, "Boom Gate", iron, s => { for (int k = 0; k < 10; k++) s.Beam(new Vector3((k - 4.5f) * 4f, 17.6f, -2.4f), new Vector3((k - 4.5f) * 4f, 26f, -2.4f), 0.8f); for (int k = 0; k < 3; k++) s.Beam(new Vector3(-19f, 18.6f + k * 3f, -2.8f), new Vector3(19f, 18.6f + k * 3f, -2.8f), 0.7f); });
            Put(g, "Sill", hazard, s => s.Box(new Vector3(0f, 16.9f + 0.6f, -2.4f), new Vector3(38f, 1f, 1.5f)).Box(new Vector3(-19.4f, -4f, -0.6f), new Vector3(0.8f, 24f, 1.4f)).Box(new Vector3(19.4f, -4f, -0.6f), new Vector3(0.8f, 24f, 1.4f)));
            Put(g, "Fort Lamps", lamp, s => { for (int e = -1; e <= 1; e += 2) for (int k = 0; k < 4; k++) { float y = -12f + k * 11f, round = Mathf.Lerp(13f, 11.8f, (y + 16f) / 46f); s.Box(new Vector3(e * 27f, y, 3.7f - Mathf.Sqrt(round * round - 36f)), new Vector3(1f, 1.6f, 0.7f)); }; });
            Put(g, "Signals", red, s => { for (int k = -1; k <= 1; k++) s.Lump(new Vector3(k * 3.4f, 28.4f, -0.9f), Vector3.one * 1f, Quaternion.identity, 0f, 9, 6); });
            await Slices.Breath;
            Portal(g, 0f);
        }

        // ---------------------------------------------------------------- the Long Quay

        async void LongQuay()
        {
            Material stone = Concrete(0.62f, 10f), pale = Concrete(0.95f, 8f), iron = Iron(0.5f), crane = Solid(t => new Color(0.46f, 0.26f, 0.1f), 0.1f, Surface.Plate, 4f), dark = Iron(0.28f), lamp = Shine(t => Sodium * 2f), red = Shine(t => Beacon * 1.8f), rooms = Rooms(t => t.Rock * 0.6f, Warm, 6f);
            Water(Sea, Solid(t => t.Fog * 0.45f, 0.1f), 0.7f);
            Material[] paint = { Solid(t => new Color(0.42f, 0.17f, 0.1f), 0.08f, Surface.Plate, 3f), Solid(t => new Color(0.14f, 0.24f, 0.3f), 0.08f, Surface.Plate, 3f), Solid(t => new Color(0.42f, 0.33f, 0.14f), 0.08f, Surface.Plate, 3f), Solid(t => new Color(0.3f, 0.29f, 0.28f), 0.08f, Surface.Plate, 3f), Solid(t => new Color(0.16f, 0.26f, 0.18f), 0.08f, Surface.Plate, 3f) };
            // The quay: a wall out of the water with its fenders, an apron, and a second one a storey up behind it.
            await Slices.Breath;
            for (int s = -1; s <= 1; s += 2)
                Loft("Quay", Span * 0.25f, 4, r => new[] { new Vector2(s * 25f, Sea - 2f), new Vector2(s * 25f, -15.4f), new Vector2(s * 24.4f, -15.2f), new Vector2(s * 24.4f, -14.2f), new Vector2(s * 62f, -14.2f), new Vector2(s * 62f, -7f), new Vector2(s * 150f, -7f) }, new[] { stone, pale }, (r, e) => e == 0 || e == 4 ? 0 : 1, -s);
            // Cargo in blocks with alleys between: lower by the water, two terraces of it, corrugated, doors toward you.
            const float length = 9f, wide = 4f, high = 3.6f;
            await Slices.Breath;
            Mesh box = MeshKit.Keep("lastlight cargo", () => new Sculpt().With(k =>
            {
                k.Box(Vector3.zero, new Vector3(wide - 0.5f, high - 0.42f, length - 0.5f));
                for (int e = -1; e <= 1; e += 2) for (int f = -1; f <= 1; f += 2) k.Box(new Vector3(e * (wide * 0.5f - 0.2f), 0f, f * (length * 0.5f - 0.2f)), new Vector3(0.36f, high - 0.1f, 0.36f));
                for (int c = -1; c <= 1; c += 2) k.Box(new Vector3(0f, 0f, c * 2f), new Vector3(wide - 0.2f, high - 0.24f, 0.4f));
            }).Done("cargo"));
            for (int i = 0; i < 22; i++)
            {
                await Slices.Breath;
                float s = i % 2 * 2f - 1f;
                Transform n = Node("Cargo Stacks", Vector3.zero);
                for (int row = 0; row < 5; row++)
                {
                    float x = 33.5f + row * wide + (row > 2 ? 3f : 0f);
                    int up = Mathf.Max(1, Mathf.RoundToInt(1f + 3.4f * Hash(i * 7 + row, 130) + (row > 2 ? 1f : 0f)));
                    for (int y = 0; y < up; y++)
                        for (int z = 0; z < 2; z++)
                        {
                            if (y == up - 1 && Hash(i + row * 5 + z, 131) < 0.3f) continue;
                            Part(n, "Box", box, paint[(int)(Hash(i * 11 + row * 3 + y * 2 + z, 132) * 5f) % 5], new Vector3(s * x, -14.2f + (y + 0.5f) * high, (z - 0.5f) * length + 0.3f * (Hash(i + y, 133) - 0.5f)), new Vector3(0f, y == up - 1 && Hash(i + row, 134) > 0.8f ? 9f : 0f, 0f), Vector3.one);
                        }
                }
                Weld(n);
                Aim(Stream(n, new Vector3(0f, 0f, Back + (i / 2 + 0.5f) * Span / 11f)));
            }
            // Bollards, fenders, lamp standards, a tractor with its load, along the water.
            for (int i = 0; i < 20; i++)
            {
                await Slices.Breath;
                float s = i % 2 * 2f - 1f;
                Transform n = Node("Quayside", Vector3.zero);
                Put(n, "Bollards", dark, k =>
                {
                    for (int c = 0; c < 2; c++) k.Tube(new[] { new Vector3(s * 25.6f, -14.3f, c * 9f), new Vector3(s * 25.6f, -13.2f, c * 9f), new Vector3(s * 25.6f, -12.9f, c * 9f), new Vector3(s * 25.6f, -12.6f, c * 9f) }, new[] { 0.5f, 0.42f, 0.75f, 0.6f }, 9);
                    for (int c = 0; c < 3; c++) k.Rod(new Vector3(s * 24.5f, -20f, c * 6f), new Vector3(s * 24.5f, -15.6f, c * 6f), 0.7f, 8);
                });
                Put(n, "Lamp Post", iron, k => k.Tube(new[] { new Vector3(s * 28.6f, -14.2f, 4f), new Vector3(s * 28.6f, 5f, 4f), new Vector3(s * 27.4f, 6.4f, 4f), new Vector3(s * 25.6f, 6.6f, 4f) }, new[] { 0.4f, 0.24f, 0.18f, 0.14f }, 7).Box(new Vector3(s * 25f, 6.5f, 4f), new Vector3(1.9f, 0.36f, 0.8f)));
                Put(n, "Lamp", lamp, k => k.Box(new Vector3(s * 25f, 6.24f, 4f), new Vector3(1.5f, 0.2f, 0.56f)));
                Aim(Stream(n, new Vector3(0f, 0f, Back + (i / 2 + 0.2f) * Span / 10f)));
            }
            for (int i = 0; i < 8; i++)
            {
                await Slices.Breath;
                float s = i % 2 * 2f - 1f;
                Transform n = Node("Tractor", Vector3.zero);
                Transform c = Joint(n, new Vector3(s * 29.6f, -12.6f, 0f));
                c.localRotation = Quaternion.Euler(0f, s > 0f ? 0f : 180f, 0f);
                Put(c, "Tractor", crane, k => { Rows(k, new[] { new Vector4(5.4f, 1.3f, -0.8f, 2.4f), new Vector4(8f, 1.3f, -0.8f, 2.2f), new Vector4(8.8f, 1.1f, -0.7f, 0.6f) }); k.Box(new Vector3(0f, -0.7f, 0f), new Vector3(2f, 0.4f, 11f)); });
                Put(c, "Wheels", dark, k => { for (int e = -1; e <= 1; e += 2) for (int w = 0; w < 4; w++) k.Rod(new Vector3(e * 0.9f, -1f, new[] { -4f, -2.8f, 4.6f, 7.4f }[w]), new Vector3(e * 1.5f, -1f, new[] { -4f, -2.8f, 4.6f, 7.4f }[w]), 0.62f, 9); });
                Part(c, "Box", box, paint[i % 5], new Vector3(0f, 1.4f, -0.4f), Vector3.zero, new Vector3(0.7f, 0.9f, 1f));
                Put(c, "Lamps", lamp, k => k.Box(new Vector3(0f, -0.1f, 8.9f), new Vector3(1.6f, 0.24f, 0.16f)));
                Aim(Stream(n, new Vector3(0f, 0f, Back + (i + 0.5f) * Span / 8f), default, s > 0f ? 0.8f : 1.25f));
            }
            // Ship-to-shore cranes behind it all, their booms cocked up to let the big ship by.
            for (int i = 0; i < 6; i++)
            {
                await Slices.Breath;
                float s = i % 2 * 2f - 1f, x = 58f;
                Transform n = Node("Quay Crane", Vector3.zero), c = Joint(n, Vector3.zero);
                c.localScale = new Vector3(s, 1f, 1f);
                Put(c, "Crane", crane, k =>
                {
                    for (int f = -1; f <= 1; f += 2)
                    {
                        Leg(k, new Vector3(x - 8f, -14f, f * 9f), new Vector3(x - 6f, 34f, f * 6f), 2f, 1.6f); Leg(k, new Vector3(x + 10f, -14f, f * 9f), new Vector3(x + 6f, 34f, f * 6f), 2f, 1.6f);
                        k.Beam(new Vector3(x - 7.4f, 2f, f * 8f), new Vector3(x + 8.6f, 2f, f * 8f), 1.3f).Beam(new Vector3(x - 7f, 4f, f * 8f), new Vector3(x + 6.6f, 30f, f * 6.4f), 0.8f);
                        k.Beam(new Vector3(x - 6f, 34f, f * 6f), new Vector3(x + 1f, 54f, 0f), 1.2f).Beam(new Vector3(x + 6f, 34f, f * 6f), new Vector3(x + 1f, 54f, 0f), 1f);
                    }
                    for (int e = 0; e < 2; e++) k.Beam(new Vector3(x + (e == 0 ? -7.3f : 8f), 12f, -8f), new Vector3(x + (e == 0 ? -7.3f : 8f), 12f, 8f), 1.1f);
                    Lattice(k, new Vector3(x + 30f, 35f, 0f), new Vector3(x - 7f, 35f, 0f), 4f, 3f, 0.7f, 9);
                    Lattice(k, new Vector3(x - 8f, 36f, 0f), new Vector3(x - 19f, 74f, 0f), 4f, 3f, 0.7f, 10);
                    k.Beam(new Vector3(x + 1f, 54f, 0f), new Vector3(x - 14.6f, 60f, 0f), 0.4f).Beam(new Vector3(x + 1f, 54f, 0f), new Vector3(x + 28f, 37f, 0f), 0.4f);
                });
                Put(c, "Cabin", rooms, k => k.Box(new Vector3(x - 10f, 30.4f, 0f), new Vector3(4f, 4f, 4f)).Box(new Vector3(x + 16f, 39.6f, 0f), new Vector3(10f, 5f, 6f)));
                Put(c, "Crane Lamps", red, k => k.Lump(new Vector3(x - 19f, 75f, 0f), Vector3.one * 0.7f, Quaternion.identity, 0f, 6, 4).Lump(new Vector3(x + 1f, 55f, 0f), Vector3.one * 0.6f, Quaternion.identity, 0f, 6, 4));
                Put(c, "Floods", lamp, k => { for (int f = -1; f <= 1; f++) k.Box(new Vector3(x - 8.6f, 33f, f * 4f), new Vector3(0.4f, 0.9f, 1.7f)); });
                Aim(Stream(n, new Vector3(0f, 0f, Back + (i + 0.4f) * Span / 6f)));
            }
        }

        static void Leg(Sculpt s, Vector3 a, Vector3 b, float wide, float at) => s.Beam(a, b, wide * 0.8f).Box(a + Vector3.up * 0.6f, new Vector3(wide * at, 1.2f, wide * at * 1.6f));

        /// <summary>The biggest ship that ever came in, bow on, moored for good with the quay's cranes round her.</summary>
        Transform Leviathan()
        {
            Transform end = Node("The Leviathan", Vector3.zero);
            Material[] tone = Far(t => new Color(0.6f, 0.36f, 0.2f)), shade = Far(t => new Color(0.55f, 0.32f, 0.16f));
            var s = new Sculpt();
            // Her bow: stations from the stem back, flared above, with the anchors in their recesses.
            Vector3 P(int st, int row, float e)
            {
                float u = st / 5f, v = row / 6f, half = Mathf.Lerp(1.2f, 31f, Mathf.Pow(u, 0.72f)) * (0.5f + 0.5f * v * (2f - v) + 0.16f * v * v);
                return new Vector3(e * half, -34f + 64f * v + 3.4f * (1f - u) * v, -16f + 34f * u - 9f * v * v * (1f - u));
            }
            for (int e = -1; e <= 1; e += 2) for (int st = 0; st < 5; st++) for (int row = 0; row < 6; row++) s.Face(P(st, row, e), P(st + 1, row, e), P(st + 1, row + 1, e), P(st, row + 1, e), new Vector3(e, -0.2f, -0.8f));
            for (int row = 0; row < 6; row++) s.Beam(P(0, row, 0f), P(0, row + 1, 0f), 2.2f);
            for (int e = -1; e <= 1; e += 2)
            {
                for (int st = 0; st < 5; st++) s.Beam(P(st, 6, e), P(st + 1, 6, e), 1.6f).Beam(P(st, 4, e) + new Vector3(e, 0f, -1f) * 0.3f, P(st + 1, 4, e) + new Vector3(e, 0f, -1f) * 0.3f, 1f);
                Vector3 h = P(2, 4, e) + new Vector3(e * 0.6f, 2f, -1.4f);
                s.Hoop(h, Vector3.right, Vector3.up, 2.6f, 0.7f, 14, 5).Beam(h, h + Vector3.down * 5f, 1.1f).Beam(h + new Vector3(-3f, -4f, -0.4f), h + new Vector3(0f, -6f, -0.4f), 1.1f).Beam(h + new Vector3(3f, -4f, -0.4f), h + new Vector3(0f, -6f, -0.4f), 1.1f);
            }
            // Her upperworks, deck over deck, four funnels one behind another.
            s.Pier(new Vector3(0f, 29f, 20f), new[] { new Vector3(0f, 25f, 6f), new Vector3(7f, 24f, 5.6f), new Vector3(7f, 18f, 5f), new Vector3(13f, 17f, 4.6f), new Vector3(13f, 27f, 4f), new Vector3(16f, 27f, 4f), new Vector3(16f, 10f, 3.4f), new Vector3(22f, 9f, 3f) }, 1.6f, Quaternion.identity);
            for (int e = -1; e <= 1; e += 2) s.Tube(new[] { new Vector3(e * 8f, 44f, 26f), new Vector3(e * 8f, 62f, 29f), new Vector3(e * 8f, 62.4f, 29f), new Vector3(e * 8f, 65f, 29.4f) }, new[] { 4.6f, 4.2f, 5f, 5f }, 14);
            s.Beam(new Vector3(0f, 48f, 18f), new Vector3(0f, 74f, 19f), 1f).Beam(new Vector3(-9f, 62f, 18.4f), new Vector3(9f, 62f, 18.4f), 0.6f);
            Relief(end, s.Done("leviathan"), tone, new Vector3(-0.75f, 0.1f, -0.55f), 0.06f);
            var c = new Sculpt();
            for (int i = 0; i < 6; i++)
            {
                float e = i % 2 * 2f - 1f, x = e * (44f + i / 2 * 21f), z = 10f + i * 2f;
                Lattice(c, new Vector3(x - 4f, -30f, z), new Vector3(x - 2f, 32f + i * 3f, z), 3f, 3f, 0.8f, 8); Lattice(c, new Vector3(x + 7f, -30f, z), new Vector3(x + 5f, 32f + i * 3f, z), 3f, 3f, 0.8f, 8);
                Lattice(c, new Vector3(x + e * 14f, 34f + i * 3f, z), new Vector3(x - e * 20f, 37f + i * 3f, z), 3.4f, 3f, 0.8f, 9);
                c.Beam(new Vector3(x, 34f + i * 3f, z), new Vector3(x, 48f + i * 3f, z), 1f).Beam(new Vector3(x, 48f + i * 3f, z), new Vector3(x - e * 19f, 38f + i * 3f, z), 0.4f);
            }
            for (int e = -1; e <= 1; e += 2) for (int k = 0; k < 3; k++) Cable(c, new Vector3(e * (22f + k * 3f), 22f, 2f + k * 3f), new Vector3(e * (48f + k * 9f), -26f, -6f), 6f, 0.5f, 7);
            Relief(end, c.Done("leviathan cranes"), shade, new Vector3(-0.5f, 0.4f, -0.5f), 0.2f);
            Material port = Distant(t => new Color(1f, 0.74f, 0.4f) * 1.3f), red = Distant(t => Beacon * 1.5f);
            Put(end, "Ports", port, k =>
            {
                for (int e = -1; e <= 1; e += 2) for (int r = 0; r < 3; r++) for (int i = 0; i < 12; i++) { if (Hash(i + r * 12, 136 + e) < 0.35f) continue; float u = 1.4f + i * 0.29f; int st = Mathf.Min(4, (int)u); Vector3 p = Vector3.Lerp(P(st, 3 + r, e), P(st + 1, 3 + r, e), u - st) + new Vector3(e * 0.4f, 3.4f, -0.7f); k.Box(p, new Vector3(0.8f, 0.8f, 0.3f)); }
                for (int i = 0; i < 16; i++) if (Hash(i, 137) > 0.25f) k.Box(new Vector3((i - 7.5f) * 2.7f, 32.4f, 13.6f), new Vector3(1.4f, 1f, 0.3f)); for (int i = 0; i < 14; i++) k.Box(new Vector3((i - 6.5f) * 3.5f, 43.6f, 15.6f), new Vector3(2f, 0.9f, 0.3f));
            });
            Put(end, "Masthead", red, k => k.Lump(new Vector3(0f, 75f, 19f), Vector3.one, Quaternion.identity, 0f, 7, 5));
            Veil air = Before(end);
            air.Glow(new Vector3(0f, -26f, 34f), new Vector3(210f, 110f, 1f), t => Sodium * 0.34f);
            air.Glow(new Vector3(-52f, -18f, -10f), new Vector3(50f, 44f, 1f), t => Sodium * 0.36f); air.Glow(new Vector3(54f, -18f, -12f), new Vector3(50f, 44f, 1f), t => Sodium * 0.36f);
            return end;
        }

        // ---------------------------------------------------------------- the caisson

        /// <summary>The dock's floating gate, sunk in its groove: a riveted steel wall, ribbed and braced, with its great sluice wound open.</summary>
        async void Caisson()
        {
            Transform g = Node("Caisson", Vector3.zero);
            Material plate = Rusty(0.62f, 0.35f), rib = Rusty(0.85f, 0.2f), stone = Concrete(0.6f, 10f), hazard = Solid(t => new Color(0.52f, 0.4f, 0.12f), 0.1f, Surface.Hazard, 3f), lamp = Shine(t => Arc * 1.6f), weed = Felt(t => new Color(0.07f, 0.11f, 0.08f), 0.08f, 4f);
            float Eight(float a) { float k = Mathf.Repeat(a + Mathf.PI / 8f, Mathf.PI / 4f) - Mathf.PI / 8f; return 16.8f / Mathf.Cos(k); }
            float Out(float a) => Builder.Edge(a, 60f, 31f, 25f);
            await Slices.Breath;
            Mesh[] m = Bore((a, u) => Eight(a), Out, 0f, 14f, 64, 0f, 3, (a, r, face) => face == 0 ? 1 : r > 22f && Mathf.Sin(a) * r < -12f ? 2 : 0);
            Part(g, "Plating", m[0], plate, Vector3.zero, Vector3.zero, Vector3.one); Part(g, "Sluice", m[1], rib, Vector3.zero, Vector3.zero, Vector3.one); if (m[2] != null) Part(g, "Weed", m[2], weed, Vector3.zero, Vector3.zero, Vector3.one);
            Part(g, "Caisson Top", Builder.Rim(Out, 0f, 14f, 64), rib, Vector3.zero, Vector3.zero, Vector3.one);
            Put(g, "Ribs", rib, s =>
            {
                for (int k = 0; k < 13; k++) { float x = (k - 6f) * 8.6f; if (Mathf.Abs(x) > 19f) s.Box(new Vector3(x, 3f, -0.8f), new Vector3(0.8f, 56f, 1.8f)); else s.Box(new Vector3(x, 26f, -0.8f), new Vector3(0.8f, 10f, 1.8f)); }
                for (int k = 0; k < 5; k++) for (int e = -1; e <= 1; e += 2) { float y = -20f + k * 11.4f; s.Box(new Vector3(e * 40f, y, -1.2f), new Vector3(42f, 1.1f, 2.4f)); if (k < 4) s.Beam(new Vector3(e * 25.8f, y + 1f, -0.9f), new Vector3(e * 34.4f, y + 10.6f, -0.9f), 0.7f).Beam(new Vector3(e * 43f, y + 10.6f, -0.9f), new Vector3(e * 51.6f, y + 1f, -0.9f), 0.7f); }
                for (int k = 0; k < 8; k++) { float a = (k + 0.5f) * Mathf.PI / 4f, b = a + Mathf.PI / 4f; s.Beam(Around(a, 19.4f, -1f), Around(b, 19.4f, -1f), 1.7f); }
                for (int k = 0; k < 40; k++) { float a = (k + 0.5f) * Tunnel.TwoPi / 40f; s.Lump(Around(a, Eight(a) + 0.95f, -1.9f), Vector3.one * 0.32f, Quaternion.identity, 0f, 6, 4); }
                // The two halves of the sluice drawn aside, racks along them, a wheelhouse and rails on the top.
                for (int e = -1; e <= 1; e += 2) { s.Box(new Vector3(e * 30.4f, 0f, -3.2f), new Vector3(16f, 30f, 1.4f)); for (int k = 0; k < 4; k++) s.Box(new Vector3(e * 30.4f, -11f + k * 7.4f, -4.2f), new Vector3(16.4f, 1.2f, 0.9f)); for (int k = 0; k < 2; k++) s.Rod(new Vector3(e * 38f, -8f + k * 16f, -4.4f), new Vector3(e * 50f, -8f + k * 16f, -4.4f), 0.7f, 9); }
                for (int k = 0; k < 26; k++) s.Beam(new Vector3((k - 12.5f) * 4.6f, 31f, 0.8f), new Vector3((k - 12.5f) * 4.6f, 33.4f, 0.8f), 0.18f);
                s.Beam(new Vector3(-58f, 33.4f, 0.8f), new Vector3(58f, 33.4f, 0.8f), 0.24f).Box(new Vector3(26f, 34.6f, 7f), new Vector3(12f, 7f, 8f)).Box(new Vector3(26f, 38.6f, 7f), new Vector3(13.4f, 0.8f, 9.4f));
            });
            Put(g, "Warning Boards", hazard, s => { for (int e = -1; e <= 1; e += 2) s.Box(new Vector3(e * 21.6f, 0f, -4.6f), new Vector3(1.6f, 30f, 0.9f)); s.Box(new Vector3(0f, 21.6f, -1.8f), new Vector3(15f, 1.4f, 0.9f)); });
            Put(g, "Abutments", stone, s => { for (int e = -1; e <= 1; e += 2) s.Pier(new Vector3(e * 74f, -25f, 7f), new[] { new Vector3(0f, 15f, 12f), new Vector3(58f, 15f, 12f), new Vector3(58f, 16.4f, 13.4f), new Vector3(61f, 16.4f, 13.4f) }, 2f, Quaternion.identity); });
            Put(g, "Lamps", lamp, s => { for (int k = 0; k < 8; k++) { float a = (k + 0.5f) * Mathf.PI / 4f; s.Box(Around(a, 20.75f, -2.3f), new Vector3(1.1f, 1.1f, 0.5f)); } });
            await Slices.Breath;
            Portal(g, 0f);
        }

        // ---------------------------------------------------------------- the Graving Dock

        async void GravingDock()
        {
            Material stone = Concrete(0.68f, 11f), pale = Concrete(0.98f, 9f), iron = Iron(0.55f), dark = Iron(0.32f), red = Shine(t => Beacon * 1.7f), lamp = Shine(t => new Color(0.85f, 0.95f, 1f) * 1.7f);
            Material[] hull = { Rusty(0.8f, 0.6f), Rusty(0.78f, 0.05f), Rusty(0.7f, 0.35f) };
            Material rooms = Rooms(t => t.Rock * 0.55f, Warm * 0.8f, 8f), rib = Rusty(0.9f, 0.3f), oxide = Solid(t => new Color(0.44f, 0.15f, 0.09f), 0.1f, Surface.Plate, 4f), timber = Felt(t => new Color(0.3f, 0.23f, 0.15f), 0.08f, 3f);
            // The dock's sides go up in steps as high as houses; its floor has a drain down the middle.
            for (int s = -1; s <= 1; s += 2)
            {
                await Slices.Breath;
                var o = new System.Collections.Generic.List<Vector2> { new Vector2(s * 1.4f, -21.8f), new Vector2(s * 1.6f, -20.6f), new Vector2(s * 50f, -20.2f) };
                for (int k = 0; k < 6; k++) { float x = 50f + k * 4.4f, y = -20.2f + k * 7f; o.Add(new Vector2(s * x, y + 6.4f)); o.Add(new Vector2(s * (x - 0.6f), y + 6.6f)); o.Add(new Vector2(s * (x - 0.6f), y + 7.2f)); o.Add(new Vector2(s * (x + 4.4f), y + 7.2f)); }
                Vector2[] line = o.ToArray();
                Loft("Dock Side", Span * 0.25f, 5, r => line, new[] { stone, pale }, (r, e) => e < 2 ? 0 : (e - 2) % 4 == 0 ? 0 : 1, -s);
            }
            Transform floor = Node("Dock Floor", Vector3.zero);
            const float bay = Span / 11f;
            Put(floor, "Drain", dark, k => { k.Box(new Vector3(0f, -21f, bay * 0.5f), new Vector3(3.4f, 0.4f, bay)); for (int c = 0; c < 8; c++) k.Box(new Vector3(0f, -20.5f, (c + 0.5f) * bay / 8f), new Vector3(3.6f, 0.3f, 0.5f)); });
            Put(floor, "Rails", iron, k => { for (int e = -1; e <= 1; e += 2) for (int c = 0; c < 2; c++) k.Box(new Vector3(e * (17f + c * 2.4f), -20.1f, bay * 0.5f), new Vector3(0.3f, 0.5f, bay)); });
            await Slices.Breath;
            Strew(floor, bay);

            // Ships on blocks down both sides: one whole, one opened to her ribs, one no more than a keel and frames.
            for (int i = 0; i < 8; i++)
            {
                await Slices.Breath;
                float s = i % 2 * 2f - 1f, x = s * 34f;
                int state = i % 3;
                Transform n = Node("Ship on Blocks", Vector3.zero);
                Quaternion bow = Quaternion.Euler(0f, i % 4 < 2 ? 0f : 180f, 0f);
                if (state < 2) Float(n, i / 2 % 2, state == 0 ? hull[i % 3] : oxide, dark, rooms, red, new Vector3(x, -18f, 0f), bow, 1.06f);
                else
                    Put(n, "Frames", rib, k =>
                    {
                        k.Box(new Vector3(x, -17.6f, 0f), new Vector3(1.4f, 1.2f, 40f));
                        for (int f = 0; f < 13; f++)
                        {
                            float z = (f - 6f) * 3.1f, w = 6f * (1f - Mathf.Pow(Mathf.Abs(f - 5f) / 8.4f, 2.4f)), top = f % 4 == 3 ? -9f : -5.4f - f % 3;
                            for (int e = -1; e <= 1; e += 2) k.Tube(new[] { new Vector3(x, -17.4f, z), new Vector3(x + e * w * 0.7f, -16.6f, z), new Vector3(x + e * w, -13.4f, z), new Vector3(x + e * w * 0.95f, top, z) }, new[] { 0.42f, 0.42f, 0.4f, 0.34f }, 5);
                            if (f % 3 == 1) k.Beam(new Vector3(x - w * 0.95f, -10.4f, z), new Vector3(x + w * 0.95f, -10.4f, z), 0.4f);
                        }
                        for (int e = -1; e <= 1; e += 2) k.Beam(new Vector3(x + e * 5.6f, -13f, -14f), new Vector3(x + e * 5.6f, -13f, 13f), 0.36f);
                    });
                Put(n, "Blocks", timber, k => { for (int c = 0; c < 9; c++) k.Box(new Vector3(x, -19.2f, (c - 4f) * 4.2f), new Vector3(3.4f, 2f, 1.5f)); for (int e = -1; e <= 1; e += 2) for (int c = 0; c < 4; c++) k.Beam(new Vector3(x + e * 5.4f, -14f, (c - 1.5f) * 7f), new Vector3(x + e * 11f, -20f, (c - 1.5f) * 7f), 0.6f); });
                Put(n, "Staging", iron, k =>
                {
                    float o = x + s * 7.6f;
                    for (int c = 0; c < 7; c++) { float z = (c - 3f) * 5f; k.Beam(new Vector3(o, -20f, z), new Vector3(o, -3f, z), 0.24f).Beam(new Vector3(o + s * 2f, -20f, z), new Vector3(o + s * 2f, -3f, z), 0.24f); if (c < 6) k.Beam(new Vector3(o, -20f + c % 3 * 5f, z), new Vector3(o, -15f + c % 3 * 5f, z + 5f), 0.18f); }
                    for (int y = 0; y < 3; y++) k.Box(new Vector3(o + s, -14.6f + y * 5f, 0f), new Vector3(2.4f, 0.24f, 31f)).Beam(new Vector3(o, -13.2f + y * 5f, -15f), new Vector3(o, -13.2f + y * 5f, 15f), 0.12f);
                });
                if (state > 0) { Light(n, new Vector3(x - s * 6.6f, -11.4f, 5f - 9f * (i % 2)), 0.5f, Arc, i * 0.37f, 0f); Light(n, new Vector3(x + s * 2f, -4.6f, -7f), 0.45f, Arc, i * 0.61f + 0.2f, 0f); }
                Aim(Stream(n, new Vector3(0f, 0f, Back + (i / 2 + 0.25f + 0.5f * (i % 2)) * Span / 4f)));
            }
            // Travelling cranes on the dock's edges, right over your head, a plate or a drive hanging well to one side.
            for (int i = 0; i < 4; i++)
            {
                await Slices.Breath;
                Transform n = Node("Goliath", Vector3.zero);
                float hang = (i % 2 * 2f - 1f) * 27f;
                Put(n, "Goliath", iron, k =>
                {
                    for (int f = -1; f <= 1; f += 2)
                    {
                        Lattice(k, new Vector3(-62f, 37f, f * 3.4f), new Vector3(62f, 37f, f * 3.4f), 2.4f, 4f, 0.55f, 20);
                        for (int e = -1; e <= 1; e += 2) k.Beam(new Vector3(e * 57f, -6f, f * 8f), new Vector3(e * 58f, 36f, f * 3.4f), 1.6f);
                    }
                    for (int e = -1; e <= 1; e += 2) k.Box(new Vector3(e * 57f, -5.6f, 0f), new Vector3(3f, 2f, 20f));
                    for (int f = -1; f <= 1; f += 2) k.Beam(new Vector3(hang + f, 36f, 0f), new Vector3(hang + f * 0.4f, 19f, 0f), 0.16f);
                    k.Box(new Vector3(hang, 18.4f, 0f), new Vector3(2f, 1.8f, 1.4f));
                });
                Put(n, "Crab", oxide, k => { k.Box(new Vector3(hang, 40.4f, 0f), new Vector3(7f, 3.4f, 8f)); if (i % 2 == 0) k.Rod(new Vector3(hang, 14f, -4f), new Vector3(hang, 14f, 4f), 2.4f, 14).Rod(new Vector3(hang, 14f, -5.4f), new Vector3(hang, 14f, -4f), 3f, 14); else k.Box(new Vector3(hang, 14.4f, 0f), new Vector3(8f, 0.5f, 6f), Quaternion.Euler(6f, 20f, 9f)); k.Beam(new Vector3(hang, 18f, 0f), new Vector3(hang, 14f, 0f), 0.24f); });
                Put(n, "Crane Cab", rooms, k => k.Box(new Vector3(-hang * 0.6f, 32f, 0f), new Vector3(5f, 4f, 4f)));
                Put(n, "Floods", lamp, k => { for (int c = 0; c < 6; c++) k.Box(new Vector3((c - 2.5f) * 17f, 34.6f, -4.8f), new Vector3(2f, 0.6f, 0.5f), Quaternion.Euler(30f, 0f, 0f)); });
                Aim(Stream(n, new Vector3(0f, 0f, Back + (i + 0.1f) * Span / 4f)));
            }
            // Sheds along the coping, their stacks smoking into the haze.
            for (int i = 0; i < 12; i++)
            {
                await Slices.Breath;
                float s = i % 2 * 2f - 1f;
                Transform n = Node("Shed", Vector3.zero);
                Put(n, "Shed", rooms, k => k.Box(new Vector3(s * 88f, 28f, 0f), new Vector3(18f, 13f, 24f)));
                Put(n, "Shed Roof", dark, k => { for (int c = 0; c < 4; c++) k.Face(new Vector3(s * 88f - 9.6f, 34.6f, -12f + c * 6f), new Vector3(s * 88f + 9.6f, 34.6f, -12f + c * 6f), new Vector3(s * 88f + 9.6f, 39f, -6.4f + c * 6f), new Vector3(s * 88f - 9.6f, 39f, -6.4f + c * 6f), new Vector3(0f, 1f, -0.7f)).Face(new Vector3(s * 88f - 9.6f, 39f, -6.4f + c * 6f), new Vector3(s * 88f + 9.6f, 39f, -6.4f + c * 6f), new Vector3(s * 88f + 9.6f, 34.6f, -6f + c * 6f), new Vector3(s * 88f - 9.6f, 34.6f, -6f + c * 6f), Vector3.forward); k.Tube(new[] { new Vector3(s * 82f, 30f, 8f), new Vector3(s * 82f, 58f, 8f), new Vector3(s * 82f, 58.3f, 8f), new Vector3(s * 82f, 60f, 8f) }, new[] { 2.2f, 1.6f, 2f, 2f }, 10); });
                Aim(Stream(n, new Vector3(0f, 0f, Back + (i / 2 + 0.5f) * Span / 6f)));
            }
        }

        /// <summary>The sea gate, sixty metres high, its two leaves standing half open, and the lit city through the gap.</summary>
        Transform SeaGate()
        {
            Transform end = Node("The Sea Gate", Vector3.zero);
            Material[] tone = Far(t => new Color(0.46f, 0.6f, 0.63f)), city = Far(t => new Color(0.86f, 0.44f, 0.25f));
            var s = new Sculpt();
            for (int e = -1; e <= 1; e += 2)
            {
                // Each leaf is hung on the outer side and swung toward you: a curved skin on a frame.
                Transform leaf = Joint(end, new Vector3(e * 52f, 0f, 6f));
                leaf.localRotation = Quaternion.Euler(0f, e * 38f, 0f);
                var l = new Sculpt();
                const float w = 40f;
                Vector3 P(int k, float y) => new Vector3(-e * w * k / 8f, y, -4f * Mathf.Sin(k / 8f * Mathf.PI));
                for (int k = 0; k < 8; k++) l.Face(P(k, -32f), P(k + 1, -32f), P(k + 1, 40f), P(k, 40f), Vector3.back);
                for (int y = 0; y < 8; y++) for (int k = 0; k < 8; k++) l.Beam(P(k, -30f + y * 10f) + Vector3.back * 0.9f, P(k + 1, -30f + y * 10f) + Vector3.back * 0.9f, y == 7 ? 2.6f : 1.6f);
                for (int k = 0; k <= 8; k += 2) l.Beam(P(k, -32f) + Vector3.back * 1.1f, P(k, 41f) + Vector3.back * 1.1f, k == 8 ? 3f : 1.5f);
                for (int y = 0; y < 3; y++) l.Beam(P(0, -30f + y * 20f) + Vector3.back * 1f, P(8, -10f + y * 20f) + Vector3.back * 1f, 1f);
                Relief(leaf, l.Done("sea gate leaf"), tone, Quaternion.Inverse(leaf.localRotation) * new Vector3(e * -0.2f - 0.4f, 0.4f, -0.7f), 0.08f);
                s.Pier(new Vector3(e * 62f, -34f, 8f), new[] { new Vector3(0f, 12f, 12f), new Vector3(70f, 11f, 11f), new Vector3(70f, 13f, 13f), new Vector3(76f, 13f, 13f), new Vector3(76f, 8f, 8f), new Vector3(90f, 7f, 7f), new Vector3(90f, 8.4f, 8.4f), new Vector3(92f, 8.4f, 8.4f) }, 2.6f, Quaternion.identity);
                for (int k = 0; k < 4; k++) s.Rod(new Vector3(e * 52f, -28f + k * 20f, 2f), new Vector3(e * 52f, -22f + k * 20f, 2f), 3f, 12);
                s.Beam(new Vector3(e * 52f, 46f, -3f), new Vector3(e * 26f, 38f, -13f), 1.4f);
            }
            Relief(end, s.Done("sea gate towers"), tone, new Vector3(-0.6f, 0.4f, -0.5f), 0.08f);
            var c = new Sculpt();
            for (int i = 0; i < 26; i++) { float x = (i - 12.5f) * 2.7f, h = 24f + 30f * Hash(i, 138) + 12f * Mathf.Exp(-x * x * 0.01f), w = 1.2f + 1.3f * Hash(i, 139); c.Pier(new Vector3(x, -34f, 24f + 5f * Hash(i, 140)), new[] { new Vector3(0f, w, 1.4f), new Vector3(h * 0.7f, w, 1.4f), new Vector3(h * 0.7f, w * 0.6f, 1f), new Vector3(h, w * 0.5f, 0.8f), new Vector3(h + 6f * Hash(i, 141), 0.1f, 0.1f) }, 0.3f, Quaternion.identity); }
            Relief(end, c.Done("city beyond"), city, new Vector3(0.6f, 0.3f, -0.6f), 0.02f);
            Material window = Distant(t => new Color(1f, 0.82f, 0.55f) * 1.5f), cold = Distant(t => Arc * 1.6f);
            Put(end, "City Windows", window, k => { for (int i = 0; i < 70; i++) k.Box(new Vector3((Hash(i, 142) - 0.5f) * 66f, -32f + 44f * Hash(i, 143) * Hash(i, 144), 22f), new Vector3(0.5f + 0.6f * Hash(i, 145), 0.7f, 0.2f)); });
            Put(end, "Gate Lamps", cold, k => { for (int e = -1; e <= 1; e += 2) for (int i = 0; i < 5; i++) k.Box(new Vector3(e * 54f, -20f + i * 13f, -5f), new Vector3(1.2f, 2f, 0.4f)); });
            Veil air = Before(end);
            air.Glow(new Vector3(0f, -8f, 40f), new Vector3(130f, 130f, 1f), t => new Color(1f, 0.62f, 0.36f) * 0.42f);
            air.Glow(new Vector3(0f, -14f, -14f), new Vector3(70f, 80f, 1f), t => new Color(1f, 0.62f, 0.36f) * 0.16f);
            return end;
        }
    }
}
