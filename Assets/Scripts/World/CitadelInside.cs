using System;
using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Stage 70, the Iron Citadel (RSG-T271), from its skin to its heart. The Inner Ways are corridors inside corridors: a square-cut
    /// passage of white lights and steel, with others going off through its walls on either hand. A vault door stands open on the
    /// Archive, where four thousand recordings are racked wall to wall in lamplight. Past the last bulkhead is the Containment, the
    /// white-lit bore through the magnets of the reactor. The land and the roof of the labyrinth lie outside it all, 30 above and below.
    /// </summary>
    public sealed class CitadelInside : CordonWorks
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() => Biomes.Own<CitadelInside>(70);

        static readonly Color White = new Color(0.88f, 0.95f, 1f), Red = new Color(1f, 0.16f, 0.12f), Lamplight = new Color(1f, 0.72f, 0.38f);

        sealed class Beacon { public MeshRenderer R; public float Late; }
        readonly List<Beacon> beacons = new List<Beacon>();
        sealed class Reel { public Transform T; public float Turn; }
        readonly List<Reel> reels = new List<Reel>();
        MeshRenderer heart;
        District ways, archive, containment;

        protected override District[] Course() => new[]
        {
            ways = new District
            {
                Name = "The Inner Ways",
                Look = t =>
                {
                    t.Rock = new Color(0.52f, 0.55f, 0.62f); t.Accent = Red;
                    t.Fog = new Color(0.105f, 0.118f, 0.145f); t.Background = new Color(0.03f, 0.034f, 0.046f); t.FogStart = 28f; t.FogEnd = 150f;
                },
                Air = new Surrounds.Place { Banks = 8, Thick = 0.14f, Size = 20f },
                Build = Ways, Mark = WithinWithin, Closed = true
            },
            archive = new District
            {
                Name = "The Archive", From = 0.34f,
                Look = t =>
                {
                    t.Rock = new Color(0.63f, 0.55f, 0.45f); t.Accent = Lamplight;
                    t.Fog = new Color(0.23f, 0.17f, 0.115f); t.Background = new Color(0.065f, 0.046f, 0.032f); t.FogStart = 36f; t.FogEnd = 160f;
                },
                Air = new Surrounds.Place { Banks = 10, Thick = 0.14f, Size = 22f, From = 235f, To = 305f },
                Gate = VaultDoor, Build = Archive, Mark = Index, Closed = true
            },
            containment = new District
            {
                Name = "The Containment", From = 0.66f,
                Look = t =>
                {
                    t.Rock = new Color(0.6f, 0.64f, 0.7f); t.Accent = new Color(0.62f, 0.86f, 1f);
                    t.Fog = new Color(0.27f, 0.32f, 0.39f); t.Background = new Color(0.12f, 0.145f, 0.19f); t.FogStart = 34f; t.FogEnd = 168f;
                },
                Air = new Surrounds.Place { Banks = 14, Thick = 0.18f, Size = 22f, Pale = 0.5f },
                Gate = Bulkhead, Build = Containment, Mark = Heart, Closed = true
            }
        };

        protected override void Live(float dt, float speed)
        {
            foreach (Beacon b in beacons) Look.Fade(b.R, Red * (0.18f + 1.1f * Mathf.Pow(0.5f + 0.5f * Mathf.Sin(Clock * 3.6f + b.Late), 3f)), Color.black, 0.999f);
            if (Marked == archive) foreach (Reel r in reels) r.T.localRotation = Quaternion.Euler(0f, 0f, r.Turn * (Clock + 0.9f * Mathf.Sin(Clock * 0.8f)));
            if (Marked == containment) Look.Fade(heart, new Color(0.7f, 0.88f, 1f) * ((0.46f + 0.05f * Mathf.Sin(Clock * 2.3f) + 0.03f * Mathf.Sin(Clock * 17f)) * Sight(containment)), Color.black, 0.999f);
        }

        // ---------------------------------------------------------------- the Inner Ways

        async void Ways()
        {
            Material wall = Solid(t => t.Rock * 0.5f, 0.09f, Surface.Plate, 9f), dark = Solid(t => t.Rock * 0.25f, 0.07f, Surface.Plate, 5f), pale = Solid(t => t.Rock * 0.86f, 0.11f, Surface.Plate, 7f), hollow = Solid(t => t.Background * 0.7f, 0.03f), hazard = Solid(t => new Color(0.5f, 0.4f, 0.12f), 0.1f, Surface.Hazard, 2f);
            Material strip = Shine(t => White * 1.3f), faint = Shine(t => White * 0.5f), alarm = Shine(t => Red * 1.3f);
            const float Bay = Span / 10f;
            // Floor and ceiling run on; the walls are let in bay by bay, so that a passage can go off between two.
            await Slices.Breath;
            Loft("Passage", Bay, 4, r => new[] { new Vector2(-26f, -17f), new Vector2(-15.4f, -17f), new Vector2(-13.4f, -18.4f), new Vector2(-4f, -18.4f), new Vector2(-3f, -17.8f), new Vector2(3f, -17.8f), new Vector2(4f, -18.4f), new Vector2(13.4f, -18.4f), new Vector2(15.4f, -17f), new Vector2(26f, -17f) }, new[] { dark, wall, pale }, (r, e) => e == 4 ? 2 : e == 2 || e == 6 ? (r == 1 ? 1 : 0) : 1, 1f);
            await Slices.Breath;
            Loft("Passage", Bay, 4, r => { float d = r == 0 ? 0f : 1.6f; return new[] { new Vector2(26f, 17f), new Vector2(15.4f, 17f), new Vector2(12.4f, 18.6f + d), new Vector2(5f, 18.6f + d), new Vector2(4f, 17.2f), new Vector2(-4f, 17.2f), new Vector2(-5f, 18.6f + d), new Vector2(-12.4f, 18.6f + d), new Vector2(-15.4f, 17f), new Vector2(-26f, 17f) }; }, new[] { dark, wall, pale }, (r, e) => e == 4 ? 2 : e == 2 || e == 6 ? 0 : 1, 1f);

            var bays = new Transform[4];
            for (int n = 0; n < bays.Length; n++)
            {
                await Slices.Breath;
                int kind = n;
                bays[n] = Model("Passage Wall", of =>
                {
                    // The frame every bay hangs on.
                    Slab(of(pale), new Vector3(2f, 0f, -9.6f), new Vector3(4f, 34f, 2.2f), 0.7f); Slab(of(dark), new Vector3(1.7f, 0f, -8f), new Vector3(2.4f, 33f, 1f), 0.3f);
                    of(strip).Box(new Vector3(0.7f, 0f, -10.76f), new Vector3(0.5f, 21f, 0.16f));
                    for (int e = -1; e <= 1; e += 2) Slab(of(pale), new Vector3(0.6f, e * 14.6f, -9.6f), new Vector3(4.4f, 4.6f, 3f), 1f, Quaternion.Euler(0f, 0f, e * -45f));
                    if (kind < 2)
                    {
                        Plated(k => of(k == 0 ? dark : wall), 2.4f, -16.4f, 16.4f, -7.4f, 10f, 5, 4, 7000 + kind * 5, 1.1f, 0.1f);
                        of(hollow).Box(new Vector3(6f, 0f, 1.3f), new Vector3(1f, 34f, 19f));
                        if (kind == 0)
                        {
                            // Trunking the length of the bay, a cabinet, its telltales.
                            for (int k = 0; k < 3; k++) of(k == 1 ? pale : dark).Tube(new[] { new Vector3(1.5f, 9f - 1.7f * k, -7.6f), new Vector3(1.5f, 9f - 1.7f * k, 10.4f) }, new[] { 0.62f, 0.62f }, 8);
                            Slab(of(dark), new Vector3(1.9f, -6f, 1.4f), new Vector3(2.6f, 8f, 6f), 0.5f); for (int k = 0; k < 8; k++) of(k % 5 == 2 ? alarm : faint).Box(new Vector3(0.54f, -4f - 1.1f * (k / 2), 0.2f + 2.2f * (k % 2)), new Vector3(0.14f, 0.34f, 1.2f));
                        }
                        else
                        {
                            // A door of its own, shut, with the stripes round it.
                            Slab(of(hazard), new Vector3(2.4f, -4.6f, 1.4f), new Vector3(2.2f, 19f, 11f), 0.8f); Slab(of(dark), new Vector3(1.9f, -4.6f, 1.4f), new Vector3(2.4f, 16.4f, 8.6f), 0.6f);
                            for (int e = -1; e <= 1; e += 2) Slab(of(pale), new Vector3(1.3f, -4.6f, 1.4f + e * 2f), new Vector3(1.6f, 14.6f, 3.6f), 0.7f); of(alarm).Box(new Vector3(1f, 6.4f, 1.4f), new Vector3(0.2f, 0.7f, 4f));
                        }
                    }
                    else
                    {
                        // A passage going off square to this one, its own frames and lights in it, and a further one crossing its end.
                        for (int k = 0; k < 4; k++)
                        {
                            float x = 5f + 8.6f * k;
                            for (int e = -1; e <= 1; e += 2) { Slab(of(k % 2 == 0 ? pale : wall), new Vector3(x, 0f, 1.3f + e * 8.2f), new Vector3(1.8f, 32f, 2.4f), 0.5f); Slab(of(wall), new Vector3(x, e * 13.6f, 1.3f), new Vector3(1.8f, 4f, 16f), 0.7f); }
                            of(strip).Box(new Vector3(x - 1f, 11.4f, 1.3f), new Vector3(0.16f, 0.5f, 9f));
                        }
                        of(wall).Box(new Vector3(18f, -15.8f, 1.3f), new Vector3(30f, 0.8f, 17f)).Box(new Vector3(18f, 15.8f, 1.3f), new Vector3(30f, 0.8f, 17f)); of(wall).Box(new Vector3(18f, 0f, 10.6f), new Vector3(30f, 32f, 0.8f)); of(faint).Box(new Vector3(18f, 7f, 10.1f), new Vector3(24f, 0.6f, 0.2f)); of(dark).Box(new Vector3(18f, -9f, 10.1f), new Vector3(29f, 2f, 0.6f)).Box(new Vector3(18f, 0f, -8f), new Vector3(30f, 32f, 0.8f));
                        of(faint).Box(new Vector3(33.6f, 0f, 1.3f), new Vector3(0.4f, 26f, 13f)); of(dark).Box(new Vector3(33f, 0f, 1.3f), new Vector3(0.5f, 28f, 1f)).Box(new Vector3(33f, 3f, 1.3f), new Vector3(0.5f, 1f, 14f));
                        if (kind == 3) { Slab(of(dark), new Vector3(9f, -3.4f, 1.3f), new Vector3(4f, 1f, 16f), 0.3f); for (int k = 0; k < 6; k++) of(pale).Beam(new Vector3(7.2f, -3f, -5.2f + 2.6f * k), new Vector3(7.2f, -0.6f, -5.2f + 2.6f * k), 0.2f); of(pale).Beam(new Vector3(7.2f, -0.6f, -6.4f), new Vector3(7.2f, -0.6f, 9f), 0.24f); }
                    }
                });
            }
            int[] order = { 0, 1, 2, 3, 1, 0, 0, 2, 3, 1, 2, 0, 1, 0, 0, 3, 1, 1, 2, 0 };
            var put = new bool[4];
            for (int i = 0; i < 20; i++)
            {
                await Slices.Breath;
                Transform kind = bays[order[i]], t = kind;
                if (put[order[i]]) { t = Instantiate(kind.gameObject).transform; t.name = kind.name; }
                put[order[i]] = true;
                Item it = Beside(t, i % 2 == 0 ? 1f : -1f, 0f, 15.2f, (i / 2 + 0.5f) * Bay);
                if (i % 3 != 0) continue;
                Transform lamp = Joint(it.T, new Vector3(0.9f, 12.2f, -11.4f));
                MeshKit.Child(lamp, "Cage", new Sculpt().Tube(new[] { new Vector3(0f, 0.9f, 0f), new Vector3(0f, 0.6f, 0f) }, new[] { 0.9f, 0.9f }, 10).Tube(new[] { new Vector3(0f, -0.6f, 0f), new Vector3(0f, -0.9f, 0f) }, new[] { 0.9f, 0.9f }, 10).Done("beacon cage"), dark, Vector3.zero, Vector3.zero);
                beacons.Add(new Beacon { R = MeshKit.Child(lamp, "Beacon", new Sculpt().Tube(new[] { new Vector3(0f, -0.5f, 0f), new Vector3(0f, 0.5f, 0f) }, new[] { 0.62f, 0.62f }, 10).Done("beacon"), Look.Glow(Color.white, 1f), Vector3.zero, Vector3.zero).GetComponent<MeshRenderer>(), Late = i * 0.7f });
            }
            Transform lights = Node("Ceiling Lights", Vector3.zero);
            await Slices.Breath;
            for (int s = -1; s <= 1; s += 2) { Block(lights, strip, new Vector3(s * 9f, 19.6f, Bay * 0.55f), new Vector3(2.6f, 0.3f, 9f)); Block(lights, alarm, new Vector3(s * 3.4f, -17.66f, Bay * 0.5f), new Vector3(0.3f, 0.2f, 14f)); }
            await Slices.Breath;
            Strew(lights, Bay);
        }

        /// <summary>The landmark of the Inner Ways: the same passage again, and again, smaller, each a little turned from the last.</summary>
        Transform WithinWithin()
        {
            Transform end = Node("Corridor End", Vector3.zero);
            Material[] tones = Tones(6, t => t.Background * 0.8f, t => Color.Lerp(t.Fog, t.Rock, 0.5f));
            Material white = Distant(t => White * 0.62f), red = Distant(t => Red * 0.9f), black = Distant(t => t.Background * 0.4f);
            Shape(end, "frames", tones, s =>
            {
                for (int k = 0; k < 6; k++)
                {
                    float w = 25f * Mathf.Pow(0.74f, k), z = 4f + 2.2f * k, thick = w * 0.3f;
                    Quaternion q = Quaternion.Euler(0f, 0f, 45f * (k % 2) * 0.5f);
                    for (int e = 0; e < 4; e++) { Quaternion side = q * Quaternion.Euler(0f, 0f, 90f * e); Slab(s, side * new Vector3(w, 0f, 0f) + Vector3.forward * z, new Vector3(thick, 2f * w + thick, 3f), thick * 0.22f, side); }
                }
                for (int e = 0; e < 4; e++) { Quaternion side = Quaternion.Euler(0f, 0f, 90f * e); Slab(s, side * new Vector3(47f, 0f, 0f), new Vector3(36f, 130f, 4f), 1f, side); }
            }, 0.12f);
            Dressed(end, "End Lights", of =>
            {
                for (int k = 0; k < 5; k++)
                {
                    float w = 25f * Mathf.Pow(0.74f, k), z = 2.2f + 2.2f * k;
                    Quaternion q = Quaternion.Euler(0f, 0f, 45f * (k % 2) * 0.5f);
                    for (int e = 0; e < 4; e++) { Quaternion side = q * Quaternion.Euler(0f, 0f, 90f * e); of(white).Box(side * new Vector3(w * 0.9f, 0f, 0f) + Vector3.forward * z, new Vector3(w * 0.03f, w * 1.1f, 0.2f), side); }
                }
                of(black).Tube(new[] { new Vector3(0f, 0f, 17f), new Vector3(0f, 0f, 16.6f) }, new[] { 7f, 7f }, 4); of(red).Tube(new[] { new Vector3(0f, 0f, 16f), new Vector3(0f, 0f, 15.6f) }, new[] { 1.1f, 1.1f }, 12);
            });
            return end;
        }

        // ---------------------------------------------------------------- the Archive

        async void VaultDoor()
        {
            Material[] mats = { Solid(t => t.Rock * 0.3f, 0.07f, Surface.Plate, 5f), Solid(t => t.Rock * 0.5f, 0.09f, Surface.Plate, 8f), Solid(t => t.Rock * 0.86f, 0.1f, Surface.Plate, 6f), Solid(t => new Color(0.44f, 0.31f, 0.16f), 0.1f, Surface.Plate, 5f) };
            Material lamp = Shine(t => Lamplight * 1.4f);
            Transform g = Node("Vault Door", Vector3.zero);
            // The frame is turned in steps, like the breech of a gun.
            Mass(g, mats, (a, u) => 14.6f + 1.1f * Mathf.Floor((1f - u) * 3.99f), -8f, 8f, 60f, 40f, 40f, 0f, (a, r, face) => face == 0 ? (int)(Mathf.Repeat(a, Tunnel.TwoPi) * 24f / Tunnel.TwoPi) % 3 == 0 ? 3 : 0 : r < 21f ? 2 : 1, 72);
            Dressed(g, "Vault Works", of =>
            {
                for (int i = 0; i < 20; i++)
                {
                    float a = (i + 0.5f) * Tunnel.TwoPi / 20f;
                    of(mats[2]).Tube(new[] { Around(a, 20.4f, -8f), Around(a, 20.4f, -9.6f) }, new[] { 1.1f, 1f }, 10); of(mats[0]).Tube(new[] { Around(a, 20.4f, -9.6f), Around(a, 20.4f, -10f) }, new[] { 0.6f, 0.6f }, 6);
                    if (i % 5 == 2) of(lamp).Box(Around(a, 23.2f, -8.4f), new Vector3(0.6f, 3.4f, 0.4f), Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg));
                }
                // The door swung back to the left on its two knuckles, edge on: four thicknesses, and the bolts all round it.
                Quaternion q = Quaternion.Euler(0f, 78f, 0f);
                var c = new Vector3(-26.4f, 0f, -26f);
                for (int k = 0; k < 4; k++) of(mats[k % 2 == 0 ? 1 : 2]).Tube(new[] { c + q * new Vector3(0f, 0f, 2f * k - 4f), c + q * new Vector3(0f, 0f, 2f * k - 2.1f) }, new[] { 17.6f - 0.9f * k, 17.6f - 0.9f * k }, 36);
                for (int i = 0; i < 14; i++) { float a = i * Tunnel.TwoPi / 14f; of(mats[3]).Tube(new[] { c + q * Around(a, 13.5f, 4f), c + q * Around(a, 13.5f, 6.2f) }, new[] { 1.1f, 0.9f }, 8); }
                for (int e = -1; e <= 1; e += 2) { of(mats[0]).Tube(new[] { new Vector3(-24.6f, e * 9f - 3f, -9.6f), new Vector3(-24.6f, e * 9f + 3f, -9.6f) }, new[] { 2.6f, 2.6f }, 14); Slab(of(mats[1]), new Vector3(-26.4f, e * 9f, -13f), new Vector3(4f, 4.6f, 8f), 1f); }
            });
            await Slices.Breath;
            Portal(g);
        }

        async void Archive()
        {
            Material frame = Solid(t => t.Rock * 0.34f, 0.08f, Surface.Plate, 5f), shelf = Solid(t => t.Rock * 0.6f, 0.1f, Surface.Plate, 6f), brass = Solid(t => new Color(0.62f, 0.44f, 0.21f), 0.13f, Surface.Plate, 3f), hollow = Solid(t => t.Background * 0.6f, 0.03f), stone = Solid(t => t.Rock * 0.36f, 0.09f, Surface.Plate, 14f);
            Material[] cans = { Solid(t => t.Rock * 0.78f, 0.12f, Surface.Plate, 2.4f), Solid(t => new Color(0.4f, 0.29f, 0.19f), 0.11f, Surface.Plate, 2.4f), Solid(t => new Color(0.34f, 0.36f, 0.33f), 0.11f, Surface.Plate, 2.4f) };
            Material lamp = Shine(t => t.Accent * 1.35f), tell = Shine(t => t.Accent * 1f), one = Shine(t => new Color(0.66f, 0.92f, 1f) * 1.4f);
            const float Bay = Span / 10f;
            await Slices.Breath;
            Loft("Archive Floor", Bay, 4, r => new[] { new Vector2(-40f, -25f), new Vector2(-17.6f, -25f), new Vector2(-17f, -23.6f), new Vector2(-9f, -23.6f), new Vector2(-8.4f, -24.6f), new Vector2(8.4f, -24.6f), new Vector2(9f, -23.6f), new Vector2(17f, -23.6f), new Vector2(17.6f, -25f), new Vector2(40f, -25f) }, new[] { stone, shelf, frame }, (r, e) => e == 2 || e == 6 ? (r % 2 == 0 ? 0 : 1) : e == 4 ? 0 : 2, 1f);
            // A vault over it, rib and panel, springing from the tops of the racks.
            await Slices.Breath;
            Loft("Archive Vault", Bay, 4, r =>
            {
                var p = new Vector2[13];
                for (int i = 0; i < 13; i++) { float a = i * Mathf.PI / 12f; p[i] = new Vector2(24f * Mathf.Cos(a), 17f + (r == 0 ? 8f : 9.4f) * Mathf.Sin(a)); }
                return p;
            }, new[] { stone, shelf, frame }, (r, e) => r == 0 || r == 3 ? 1 : e % 3 == 0 ? 2 : 0, 1f);

            // The racks: eight shelves, a dozen cans to a shelf, each with its own small light; a gallery half way up, and a ladder on a rail.
            var racks = new Transform[3];
            for (int n = 0; n < racks.Length; n++)
            {
                await Slices.Breath;
                int kind = n;
                racks[n] = Model("Rack", of =>
                {
                    of(shelf).Box(new Vector3(6.4f, -3f, 0f), new Vector3(1f, 46f, 21.4f));
                    for (int e = -1; e <= 1; e += 2) { Slab(of(frame), new Vector3(3f, -3f, e * 10.2f), new Vector3(6f, 46f, 1.4f), 0.4f); of(brass).Box(new Vector3(-0.1f, -3f, e * 10.2f), new Vector3(0.3f, 44f, 0.5f)); }
                    for (int k = 0; k <= 9; k++) Slab(of(k == 4 ? shelf : frame), new Vector3(3.4f, -25f + 4.7f * k, 0f), new Vector3(5.6f, 0.6f, 19.2f), 0.16f);
                    for (int k = 0; k < 9; k++)
                        for (int i = 0; i < 9; i++)
                        {
                            float h = Hash(i + 9 * k, 7050 + kind), z = (i - 4f) * 2.1f, y = -22.7f + 4.7f * k;
                            if (h < 0.05f) continue;      // out, being read
                            float x = h > 0.94f ? 0.2f : 1.1f;
                            of(cans[(int)(Hash(i + 9 * k, 7060 + kind) * 2.99f)]).Tube(new[] { new Vector3(5.4f, y, z), new Vector3(x + 0.3f, y, z), new Vector3(x, y, z) }, new[] { 0.98f, 0.98f, 0.8f }, 8); of(brass).Tube(new[] { new Vector3(x, y, z), new Vector3(x - 0.18f, y, z) }, new[] { 0.34f, 0.3f }, 4);
                            if (Hash(i + 9 * k, 7070 + kind) > 0.62f) of(h > 0.92f ? one : tell).Box(new Vector3(x + 0.6f, y - 1.56f, z), new Vector3(0.24f, 0.16f, 0.5f));
                        }
                    // The gallery, its rail, the lamps along the edge of it.
                    Slab(of(shelf), new Vector3(-0.4f, -6.2f, 0f), new Vector3(3.2f, 0.6f, 21f), 0.2f); for (int i = 0; i < 6; i++) of(brass).Beam(new Vector3(-1.8f, -6f, (i - 2.5f) * 3.7f), new Vector3(-1.8f, -3.6f, (i - 2.5f) * 3.7f), 0.16f); of(brass).Beam(new Vector3(-1.8f, -3.6f, -10.4f), new Vector3(-1.8f, -3.6f, 10.4f), 0.22f);
                    for (int i = -1; i <= 1; i++) of(lamp).Box(new Vector3(-0.8f, -6.62f, i * 6.6f), new Vector3(1.1f, 0.2f, 2.8f));
                    if (kind == 1) { for (int e = -1; e <= 1; e += 2) of(brass).Beam(new Vector3(-1.7f, -5.6f, 4f + e * 0.7f), new Vector3(0f, 17f, 4f + e * 0.7f), 0.2f); for (int i = 0; i < 12; i++) { float u = (i + 0.5f) / 12f; of(brass).Beam(new Vector3(-1.7f + 1.7f * u, -5.6f + 22.6f * u, 3.3f), new Vector3(-1.7f + 1.7f * u, -5.6f + 22.6f * u, 4.7f), 0.14f); } }
                });
            }
            await Slices.Breath;
            for (int i = 0; i < 20; i++) Beside(Pick(racks, i), i % 2 == 0 ? 1f : -1f, 0f, 16f, (i / 2 + 0.5f) * Bay);

            // Lamps hung down the middle of the vault, and the crane that fetches: a carriage on the ceiling rail with a can in its grip.
            Transform[] lampOf =
            {
                Model("Archive Lamp", of =>
                {
                    of(brass).Beam(new Vector3(0f, 26f, 0f), new Vector3(0f, 21.6f, 0f), 0.24f); of(frame).Lathe(new[] { new Vector2(0.5f, 21.8f), new Vector2(2.2f, 20.9f), new Vector2(3.4f, 19.6f) }, 14, Vector3.zero, Quaternion.identity); of(lamp).Lathe(new[] { new Vector2(0f, 19.7f), new Vector2(2.6f, 19.9f) }, 14, Vector3.zero, Quaternion.identity);
                    for (int e = -1; e <= 1; e += 2) of(brass).Beam(new Vector3(0f, 22f, 0f), new Vector3(e * 14f, 26f, 0f), 0.16f);
                })
            };
            await Slices.Breath;
            for (int i = 0; i < 5; i++) Astride(Pick(lampOf, i), (i + 0.5f) * Span / 5f);
            Transform[] fetch =
            {
                Model("Fetching Crane", of =>
                {
                    Slab(of(frame), new Vector3(11f, 21.4f, 0f), new Vector3(4.4f, 2f, 5f), 0.6f); Lattice(of(brass), new Vector3(11f, 21f, 0f), new Vector3(14.4f, 12.6f, 0f), 1f, 0.2f, 4); Slab(of(frame), new Vector3(14.6f, 12f, 0f), new Vector3(2.2f, 1.6f, 2.2f), 0.4f); of(cans[1]).Tube(new[] { new Vector3(13.6f, 11f, 0f), new Vector3(16.6f, 11f, 0f) }, new[] { 0.98f, 0.98f }, 10); of(one).Box(new Vector3(14.6f, 12f, -1.16f), new Vector3(0.6f, 0.4f, 0.1f));
                })
            };
            await Slices.Breath;
            for (int i = 0; i < 3; i++) { Item it = Astride(Pick(fetch, i), (i + 0.24f) * Span / 3f); it.T.localScale = new Vector3(i % 2 == 0 ? 1f : -1f, 1f, 1f); it.Mul = i == 1 ? 1.12f : 0.9f; }
            Specks(70, Shine(t => Color.Lerp(t.Fog, t.Accent, 0.6f)), new Vector3(0.04f, 0.04f, 0.04f), Vector3.zero, 17f, 0.98f, 7090);
        }

        /// <summary>The landmark of the Archive: the index, wheels of recordings turning one inside another until they find the one asked for.</summary>
        Transform Index()
        {
            Transform end = Node("The Index", Vector3.zero);
            Material[] tones = Tones(6, t => t.Background * 0.8f, t => Color.Lerp(t.Rock, Lamplight, 0.3f) * 0.6f);
            Material lamp = Distant(t => Lamplight * 0.85f), black = Distant(t => t.Background * 0.5f), one = Distant(t => new Color(0.66f, 0.92f, 1f) * 0.8f);
            Shape(end, "index case", tones, s =>
            {
                for (int i = 0; i < 28; i++) { float a = (i + 0.5f) * Tunnel.TwoPi / 28f; Slab(s, Around(a, 37f, 0f), new Vector3(9f, 8.1f, 8f), 1.4f, Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg)); }
                for (int e = -1; e <= 1; e += 2) for (int k = 0; k < 4; k++) Slab(s, new Vector3(e * (47f + 9f * k), 0f, 3f), new Vector3(7f, 90f, 6f), 1.2f);
                Slab(s, new Vector3(0f, 0f, 1f), new Vector3(2.6f, 74f, 2f), 0.6f); Slab(s, new Vector3(0f, 0f, 1.2f), new Vector3(74f, 2.6f, 2f), 0.6f);
            }, 0.14f);
            Dressed(end, "Index Back", of => of(black).Tube(new[] { new Vector3(0f, 0f, 9f), new Vector3(0f, 0f, 8.6f) }, new[] { 36f, 36f }, 40));
            for (int k = 0; k < 4; k++)
            {
                int ring = k;
                float r = 28f - 7f * k;
                Transform wheel = Node("Index Wheel", new Vector3(0f, 0f, -1.4f * k + 4f));
                wheel.SetParent(end, false);
                int many = 22 - 5 * k;
                Shape(wheel, "index wheel", tones, s =>
                {
                    for (int i = 0; i < many; i++) { float a = i * Tunnel.TwoPi / many; s.Tube(new[] { Around(a, r, 1.4f), Around(a, r, -1.4f), Around(a, r, -1.7f) }, new[] { 2.7f - 0.2f * ring, 2.7f - 0.2f * ring, 2f }, 14); s.Beam(Around(a, r - 3f, 0.6f), Around(a + Tunnel.TwoPi / many, r - 3f, 0.6f), 0.8f); }
                }, 0.02f);
                Dressed(wheel, "Index Lights", of => { for (int i = 0; i < many; i++) { float a = i * Tunnel.TwoPi / many; if (Hash(i, 7095 + ring) > 0.4f) of(i == 3 && ring == 1 ? one : lamp).Tube(new[] { Around(a, r, -1.76f), Around(a, r, -1.9f) }, new[] { 0.7f, 0.7f }, 8); } });
                reels.Add(new Reel { T = wheel, Turn = (ring % 2 == 0 ? 1f : -1f) * (4f + 2.6f * ring) });
            }
            return end;
        }

        // ---------------------------------------------------------------- the Containment

        async void Bulkhead()
        {
            Material[] mats = { Solid(t => t.Rock * 0.26f, 0.07f, Surface.Plate, 5f), Solid(t => t.Rock * 0.46f, 0.08f, Surface.Plate, 9f), Solid(t => t.Rock * 0.7f, 0.09f, Surface.Plate, 12f), Solid(t => new Color(0.56f, 0.44f, 0.12f), 0.12f, Surface.Hazard, 3.4f) };
            Material alarm = Shine(t => Red * 1.6f), white = Shine(t => White * 1.4f);
            Transform g = Node("Last Bulkhead", Vector3.zero);
            Mass(g, mats, (a, u) => Square(a, 15.4f, 15.4f, 10.4f), -7f, 9f, 60f, 40f, 40f, 0f, (a, r, face) => face == 0 ? 0 : r < 18.6f ? 3 : r < 27f ? 2 : 1, 72);
            Dressed(g, "Bulkhead Works", of =>
            {
                // Four leaves drawn back into the corners, their edges toothed to meet.
                for (int e = 0; e < 4; e++)
                {
                    Quaternion q = Quaternion.Euler(0f, 0f, 45f + 90f * e);
                    Slab(of(mats[1]), q * new Vector3(26.5f, 0f, -9.4f), new Vector3(13f, 26f, 4f), 1.4f, q); Slab(of(mats[2]), q * new Vector3(29f, 0f, -11.8f), new Vector3(8f, 18f, 2.4f), 0.9f, q);
                    for (int k = -2; k <= 2; k++) Slab(of(mats[0]), q * new Vector3(19.6f, k * 4.6f, -9.4f), new Vector3(2.6f, 2.6f, 3f), 0.7f, q);
                    for (int s = -1; s <= 1; s += 2) of(mats[0]).Tube(new[] { q * new Vector3(33f, s * 6f, -10f), q * new Vector3(48f, s * 6f, -10f) }, new[] { 1.3f, 1.3f }, 10);
                    of(alarm).Box(q * new Vector3(24f, 0f, -11.7f), new Vector3(0.7f, 13f, 0.4f), q);
                    of(white).Box(Quaternion.Euler(0f, 0f, 90f * e) * new Vector3(17.4f, 0f, -7.3f), new Vector3(0.5f, 10f, 0.3f), Quaternion.Euler(0f, 0f, 90f * e));
                }
            });
            await Slices.Breath;
            Portal(g);
        }

        async void Containment()
        {
            Material coil = Solid(t => new Color(0.6f, 0.38f, 0.24f), 0.13f, Surface.Plate, 2.4f), casing = Solid(t => t.Rock * 0.86f, 0.12f, Surface.Plate, 7f), dark = Solid(t => t.Rock * 0.3f, 0.08f, Surface.Plate, 5f), wall = Solid(t => t.Rock * 0.5f, 0.1f, Surface.Plate, 10f);
            Material white = Shine(t => White * 1.45f), cold = Shine(t => t.Accent * 0.36f), alarm = Shine(t => Red * 1.3f);
            const float Period = Span / 8f;
            const int Round = 8;
            // The shell it all stands in, white-lit seams between its staves.
            await Slices.Breath;
            Loft("Shell", Period, 2, r =>
            {
                var p = new Vector2[Round * 4 + 1];
                for (int i = 0; i < p.Length; i++) { float a = (i / 4 + new[] { 0.035f, 0.16f, 0.84f, 0.965f }[i % 4]) * Tunnel.TwoPi / Round; p[i] = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (i % 4 == 0 || i % 4 == 3 ? 28.6f : 27.2f); }
                return p;
            }, new[] { wall, dark, cold }, (r, e) => e % 4 == 3 ? 2 : r == 0 ? 0 : 1, 1f);

            // Eight magnets lengthwise, wound with copper, strapped to a yoke each: a radius of light shows between any two.
            var coils = new Transform[2];
            for (int n = 0; n < 2; n++)
            {
                await Slices.Breath;
                int kind = n;
                coils[n] = Model("Magnets", of =>
                {
                    for (int i = 0; i < Round; i++)
                    {
                        float a = (i + 0.5f) * Tunnel.TwoPi / Round;
                        Quaternion q = Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg);
                        Vector3 At(float r, float side, float z) => q * new Vector3(r, side, z);
                        // The race-track winding: two long limbs and a turned end at each.
                        for (int layer = 0; layer < 3; layer++)
                        {
                            float r = 18.2f + 1.5f * layer, w = 3.1f + 0.5f * layer, l = 8.6f + 0.6f * layer;
                            var p = new List<Vector3>(); var t = new List<float>();
                            for (int k = 0; k <= 16; k++) { float b = k * Tunnel.TwoPi / 16f; p.Add(At(r, Mathf.Cos(b) * w, Mathf.Sin(b) * 3f + (k % 8 == 0 ? 0f : k < 8 ? l - 3f : 3f - l))); t.Add(0.72f); }
                            of(coil).Tube(p, t, 6);
                        }
                        Slab(of(casing), At(20f, 0f, 0f), new Vector3(3.6f, 3.4f, 12f), 0.9f, q); Slab(of(dark), At(24.4f, 0f, 0f), new Vector3(5f, 5f, 9f), 1f, q);
                        for (int e = -1; e <= 1; e += 2) { Slab(of(casing), At(21f, 0f, e * 5f), new Vector3(6.4f, 9.4f, 1.6f), 0.6f, q); of(dark).Tube(new[] { At(22.6f, 5.6f * e, -Period * 0.5f), At(22.6f, 5.6f * e, Period * 0.5f) }, new[] { 0.55f, 0.55f }, 8); }
                        if ((i + kind * 3) % 4 == 0) { of(alarm).Box(At(18f, 0f, -3.4f), new Vector3(0.2f, 0.9f, 1.8f), q); } else of(white).Box(At(18.1f, 0f, 0f), new Vector3(0.2f, 0.5f, 7f), q);
                    }
                });
            }
            await Slices.Breath;
            for (int i = 0; i < 8; i++) Astride(Pick(coils, i), (i + 0.5f) * Period);

            // Between them, the yoke rings that hold the pull, cooling mains wrapped round them and frost on the flanges.
            var rings = new Transform[2];
            for (int n = 0; n < 2; n++)
            {
                await Slices.Breath;
                int kind = n;
                rings[n] = Model("Yoke Ring", of =>
                {
                    for (int i = 0; i < 16; i++)
                    {
                        float a = (i + 0.5f) * Tunnel.TwoPi / 16f;
                        Quaternion q = Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg);
                        Slab(of(i % 2 == 0 ? casing : wall), Around(a, 21.6f, 0f), new Vector3(7f, 8.4f, 3f), 1f, q); Slab(of(dark), Around(a, 18.4f, 0f), new Vector3(1f, 5.4f, 4f), 0.3f, q);
                        if (i % 2 == kind) of(dark).Tube(new[] { Around(a, 23f, -1.4f), Around(a, 23f, -2.4f) }, new[] { 1.5f, 1.5f }, 12); else of(white).Box(Around(a, 21.4f, -1.62f), new Vector3(3f, 0.6f, 0.2f), q);
                    }
                });
            }
            await Slices.Breath;
            for (int i = 0; i < 8; i++) Astride(Pick(rings, i), i * Period);
            Specks(90, Shine(t => Color.Lerp(t.Accent, Color.white, 0.5f) * 1.2f), new Vector3(0.04f, 0.04f, 0.5f), Vector3.zero, 17f, 1.3f, 7120);
        }

        /// <summary>The landmark of the Containment: the light at the heart of it, behind bars as thick as towers.</summary>
        Transform Heart()
        {
            Transform end = Node("The Heart", Vector3.zero);
            Material[] tones = Tones(6, t => t.Background * 0.7f, t => Color.Lerp(t.Fog, t.Rock, 0.7f));
            Material[] light = { Distant(t => Color.Lerp(t.Fog, White, 0.2f)), Distant(t => Color.Lerp(t.Fog, White, 0.45f)), Distant(t => Color.Lerp(t.Fog, White, 0.72f)), Distant(t => White * 0.96f) };
            Dressed(end, "Fire", of => { for (int k = 0; k < 4; k++) of(light[k]).Tube(new[] { new Vector3(0f, 0f, 14f - k), new Vector3(0f, 0f, 13.5f - k) }, new[] { 30f - 7f * k, 30f - 7f * k }, 40); });
            Shape(end, "grate", tones, s =>
            {
                for (int i = 0; i < 16; i++)
                {
                    float a = (i + 0.5f) * Tunnel.TwoPi / 16f;
                    Quaternion q = Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg);
                    Slab(s, Around(a, 34f, 0f), new Vector3(11f, 13f, 9f), 2f, q); Slab(s, Around(a, 46f, 4f), new Vector3(14f, 18f, 9f), 2f, q);
                    s.Tube(new[] { Around(a, 30f, 3f), Around(a, 17f, 5f), Around(a, 12.4f, 5f) }, new[] { 1.7f, 1.2f, 0.7f }, 8);
                }
                for (int k = 0; k < 2; k++) { float r = k == 0 ? 21f : 12.4f; for (int i = 0; i < 32; i++) s.Beam(Around(i * Tunnel.TwoPi / 32f, r, 4.6f), Around((i + 1f) * Tunnel.TwoPi / 32f, r, 4.6f), 1.5f - 0.3f * k); }
            }, 0.16f);
            heart = Lit(end, new Vector3(0f, 0f, 1f), 72f, 72f, Color.white, 1f);
            return end;
        }
    }
}
