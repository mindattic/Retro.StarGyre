using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Stage 77's three districts (RSG-T253). The Wheel turns round you as before. Through its main bearing lies the Engine House
    /// that drives it: a hall of tall windows and pale steam, upright engines as high as churches working down both sides, and the
    /// Walking Beam rocking before the end window. A riveted main leads out of that to the Tailrace, open to a cold morning: a
    /// gorge of white water between turbine houses, their feed pipes coming down the rock, under the Dam with the wheel's own head
    /// going round behind it.
    /// </summary>
    public sealed partial class Flywheel
    {
        District[] Course() => Settle(
            new District
            {
                Name = "The Wheel", From = 0f,
                Build = Wheel, Mark = Hub
            },
            new District
            {
                Name = "The Engine House", From = 0.3f, Closed = true,
                Look = t =>
                {
                    t.Rock = Color.Lerp(t.Rock, new Color(0.42f, 0.5f, 0.46f), 0.55f); t.Accent = new Color(0.86f, 0.95f, 1f);
                    t.Fog = new Color(0.185f, 0.21f, 0.215f); t.Background = new Color(0.09f, 0.105f, 0.115f);
                    t.FogStart = 38f; t.FogEnd = 176f;
                },
                Air = new Surrounds.Place { Banks = 26, Thick = 0.2f, Size = 26f, Tint = 0.1f, Pale = 0.3f },
                Gate = MainBearing, Build = EngineHouse, Mark = WalkingBeam
            },
            new District
            {
                Name = "The Tailrace", From = 0.62f, Up = 2f,
                Look = t =>
                {
                    t.Rock = Color.Lerp(t.Rock, new Color(0.36f, 0.42f, 0.5f), 0.7f); t.Accent = new Color(0.56f, 0.82f, 1f);
                    t.Fog = new Color(0.075f, 0.125f, 0.175f); t.Background = new Color(0.035f, 0.06f, 0.1f);
                    t.FogStart = 36f; t.FogEnd = 176f;
                },
                Air = new Surrounds.Place { Banks = 40, Thick = 0.3f, Size = 34f, Tint = 0.12f, Pale = 0.3f, From = 180f, To = 360f },
                Gate = RivetedMain, Build = Tailrace, Mark = Dam
            });

        const float HallFloor = -18.6f, CrankY = -11.6f, Throw = 3.3f, RodLong = 14f;
        sealed class Crank { public Item It; public Transform Disc, Rod, Head; public MeshRenderer[] Steam; public float X, Side, Phase; }
        sealed class Spill { public Item It; public District Of; public Transform T; public MeshRenderer R; public Vector3 Lip, Run; public float Phase, Rate, Strength; }
        readonly List<Crank> cranks = new List<Crank>();
        readonly List<Spill> spills = new List<Spill>();
        Transform beam, beamRod, beamWheel, damWheel;
        MeshRenderer beamLight, beamFloor, damMist, damSky;
        Material pane, concrete, wetWall, rapids, cloud, bank;

        void LightOwn(Item it, MeshRenderer r, float strength) => now.Lights.Add(new Soft { It = it, R = r, Strength = strength, Own = true });
        void Mass(Transform on, Mesh[] tones, params Material[] mats) { for (int i = 0; i < tones.Length; i++) if (tones[i] != null) MeshKit.Child(on, "Mass", tones[i], mats[i], Vector3.zero, Vector3.zero); }

        void Engines()
        {
            foreach (Crank c in cranks)
            {
                // Pin, rod and crosshead: the pin goes round, the head only up and down.
                float a = Clock * 2.1f + c.Phase, px = Mathf.Sin(a) * Throw, py = Mathf.Cos(a) * Throw, head = CrankY + py + Mathf.Sqrt(RodLong * RodLong - px * px);
                c.Disc.localRotation = Quaternion.Euler(0f, 0f, -a * Mathf.Rad2Deg);
                c.Head.localPosition = new Vector3(c.X, head, 0f);
                c.Rod.localPosition = new Vector3(c.X + px, CrankY + py, -1.6f);
                c.Rod.localRotation = Quaternion.Euler(0f, 0f, Mathf.Asin(px / RodLong) * Mathf.Rad2Deg);
                for (int i = 0; i < c.Steam.Length; i++)
                {
                    // Let go at the top of the stroke, and gone before the next.
                    float u = Mathf.Repeat(a / Tunnel.TwoPi + i * 0.5f, 1f);
                    Transform t = c.Steam[i].transform;
                    t.localPosition = new Vector3(c.X + c.Side * (5f + 2f * u) * (i % 2 * 2 - 1), 17f + 12f * u, -5f);
                    t.localScale = new Vector3(4f + 11f * u, 3.4f + 8f * u, 1f);
                    Color w = Color.Lerp(c.It.Home.Seen.Fog, c.It.Home.Seen.Accent, 0.45f);
                    w.a = 0.5f * (1f - u) * Ease(0f, 0.12f, u) * Seen(c.It.Pos.z);
                    Look.Fade(c.Steam[i], w, Color.black, 0.999f);
                }
            }
            foreach (Spill s in spills)
            {
                // Thrown out and falling: it goes along at one pace and down faster and faster.
                float u = Mathf.Repeat(Clock * s.Rate + s.Phase, 1f);
                s.T.localPosition = s.Lip + new Vector3(s.Run.x * u, s.Run.y * u * u, s.Run.z * u);
                float how = s.Strength * Ease(0f, 0.1f, u) * Ease(1f, 0.7f, u) * (s.It != null ? Seen(s.It.Pos.z) : Sight(s.Of));
                Look.Fade(s.R, (s.Of ?? s.It.Home).Seen.Accent * how, Color.black, 0.999f);
            }
        }

        void Beyond()
        {
            float hall = Sight(now.Run[1]), dam = Sight(now.Run[2]), a = Clock * 0.9f, tilt = 11f * Mathf.Sin(a);
            beam.localRotation = Quaternion.Euler(0f, 0f, tilt);
            beamWheel.localRotation = Quaternion.Euler(0f, 0f, -a * Mathf.Rad2Deg);
            // From the beam's end down to a pin on the wheel.
            Vector3 top = beam.localPosition + beam.localRotation * new Vector3(33f, -1f, -3f), pin = beamWheel.localPosition + new Vector3(Mathf.Cos(a) * 6f, Mathf.Sin(a) * 6f, -4f);
            beamRod.localPosition = pin;
            beamRod.localRotation = Quaternion.FromToRotation(Vector3.up, top - pin);
            beamRod.localScale = new Vector3(1f, Vector3.Distance(top, pin), 1f);
            damWheel.localRotation = Quaternion.Euler(0f, 0f, -Mathf.Repeat(Clock * 5f, 360f));
            Color day = now.Run[1].Seen.Accent, cold = now.Run[2].Seen.Accent;
            Look.Fade(beamLight, day * (0.26f * hall), Color.black, 0.999f);
            Look.Fade(beamFloor, day * (0.22f * hall), Color.black, 0.999f);
            Look.Fade(damSky, cold * (0.2f * dam), Color.black, 0.999f);
            if (rapids != null)
            {
                Theme race = now.Run[2].Seen;
                rapids.SetColor("_Deep", Color.Lerp(race.Background, race.Accent, 0.06f) * 0.9f);
                rapids.SetColor("_Sky", Color.Lerp(race.Fog, race.Accent, 0.35f));
                rapids.SetColor("_Foam", Color.Lerp(race.Fog, Color.Lerp(race.Accent, Color.white, 0.55f), 0.62f) * 0.8f);
                rapids.SetFloat("_Bank", 20f);
                rapids.SetFloat("_Level", River);
            }
            Color mist = Color.Lerp(now.Run[2].Seen.Fog, cold, 0.4f);
            Look.Fade(damMist, mist * (0.6f * dam), Color.black, 0.999f);
        }

        // ---------------------------------------------------------------- the main bearing

        async void MainBearing()
        {
            Transform g = Node("Main Bearing", Vector3.zero);
            await Slices.Breath;
            Mass(g, Bore((a, u) => 14.8f, a => 95f, -12f, 12f, 60, 0.3f, 3, (a, r, face) => face == 0 ? 2 : r < 24f ? 1 : (int)(r / 7f) % 3 == 0 ? 0 : 1), dark, iron, brass);
            var shell = new Sculpt();
            var bush = new Sculpt();
            var bolt = new Sculpt();
            var pipe = new Sculpt();
            bush.Lathe(new[] { new Vector2(14.6f, 1f), new Vector2(14.4f, -2f), new Vector2(15f, -2.8f), new Vector2(17.2f, -2.8f), new Vector2(17.6f, -2f), new Vector2(17.6f, 1f) }, 60, new Vector3(0f, 0f, -12f), Along);
            for (int s = -1; s <= 1; s += 2)
            {
                await Slices.Breath;
                // Cap and pedestal: two halves of a ring as thick as a house, flanged where they meet.
                for (int k = 0; k < 20; k++)
                {
                    float a = (s > 0 ? 0f : Mathf.PI) + (k + 0.5f) * Mathf.PI / 20f;
                    shell.Box(Pole(23.4f, a, -14f), new Vector3(11f, 3.8f, 6f), Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg));
                    if (k % 3 == 1) shell.Box(Pole(31f, a, -13f), new Vector3(10f, 1.3f, 7f), Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg));
                    if (k % 2 == 0) bolt.Lathe(new[] { new Vector2(0f, -1.4f), new Vector2(0.9f, -1.4f), new Vector2(1.1f, -0.9f), new Vector2(1.1f, 0.4f) }, 6, Pole(20f, a, -17f), Along);
                }
                for (int w = -1; w <= 1; w += 2)
                {
                    shell.Box(new Vector3(w * 28f, s * 2.1f, -14f), new Vector3(14f, 3.6f, 9f));
                    for (int k = 0; k < 3; k++) bolt.Lathe(new[] { new Vector2(0f, 3.4f), new Vector2(1.1f, 3.4f), new Vector2(1.3f, 2.8f), new Vector2(1.3f, 0f) }, 6, new Vector3(w * (24f + k * 4f), s * 3.8f, -15.5f), s > 0 ? Quaternion.identity : Quaternion.Euler(180f, 0f, 0f));
                }
            }
            await Slices.Breath;
            for (int k = 0; k < 5; k++) { float a = (40f + k * 25f) * Mathf.Deg2Rad; pipe.Tube(new[] { Pole(17.5f, a, -16f), Pole(19f, a, -20f), Pole(28f, a, -20.5f), Pole(48f, a + 0.05f, -19f) }, new[] { 0.5f, 0.5f, 0.5f, 0.5f }, 8); }
            Put(g, "Cap And Pedestal", shell, iron); Put(g, "Bush", bush, brass); Put(g, "Nuts", bolt, worn); Put(g, "Oil Pipes", pipe, brass);
            await Slices.Breath;
            Portal(g);
        }

        // ---------------------------------------------------------------- the Engine House

        async void EngineHouse()
        {
            Palette();
            cloud = Look.Cloud(Color.white, false);
            pane = Shine(t => Color.Lerp(t.Fog, t.Accent, 0.62f));
            Material green = Solid(t => Color.Lerp(t.Rock, new Color(0.08f, 0.24f, 0.18f), 0.7f) * 0.55f, 0.1f, Surface.Plate, 12f), plaster = Finish.On(Solid(t => Color.Lerp(t.Rock, new Color(0.62f, 0.58f, 0.5f), 0.6f) * 0.42f, 0.12f, Surface.Stone, 18f), Finish.Kind.Ashlar, 0.3f, 0.5f), tile = Finish.On(Solid(t => t.Rock * 0.32f, 0.1f, Surface.Stone, 12f), Finish.Kind.Ashlar, 0.8f, 0.4f);
            float step = Period / Rows;
            // The floor: a clear way down the middle, pits either side for the cranks, and curbs of iron round them.
            Vector2[] half = { new Vector2(0f, HallFloor), new Vector2(12f, HallFloor), new Vector2(17f, HallFloor), new Vector2(17.2f, HallFloor + 0.7f), new Vector2(18.4f, HallFloor + 0.7f), new Vector2(18.6f, -24f), new Vector2(33.4f, -24f), new Vector2(33.6f, HallFloor + 0.7f), new Vector2(34.8f, HallFloor + 0.7f), new Vector2(35f, HallFloor), new Vector2(47f, HallFloor) };
            var floor = new Vector2[half.Length * 2 - 1];
            await Slices.Breath;
            for (int i = 0; i < half.Length; i++) { floor[half.Length - 1 + i] = half[i]; floor[half.Length - 1 - i] = new Vector2(-half[i].x, half[i].y); }
            await Slices.Breath;
            Loft("Engine Floor", Period, Rows, r => floor, new[] { tile, iron, dark }, (r, e) => { int k = e >= half.Length - 1 ? e - half.Length + 1 : half.Length - 2 - e; return k == 5 ? 2 : k >= 2 && k <= 7 ? 1 : 0; }, 1f);
            Vector2[] wall = { new Vector2(47f, HallFloor), new Vector2(46.4f, HallFloor + 3f), new Vector2(47f, HallFloor + 3.6f), new Vector2(47f, -8f), new Vector2(47f, 20f), new Vector2(47f, 24f), new Vector2(45.6f, 25f), new Vector2(45.6f, 27f), new Vector2(47f, 28f) };
            for (int s = -1; s <= 1; s += 2)
            {
                await Slices.Breath;
                float side = s;
                Vector2[] mine = System.Array.ConvertAll(wall, p => new Vector2(p.x * side, p.y));
                Loft("Window Wall", Period, Rows, r => mine, new[] { plaster, dark, pane }, (r, e) => e < 2 || e == 5 || e == 6 ? 1 : e == 3 && r % 8 > 1 ? 2 : 0, side);
            }
            // The roof, an iron barrel with a lantern of glass along its crown.
            const int arc = 16;
            Vector2 Roof(int i, float r) { float a = Mathf.PI * i / arc; return new Vector2(Mathf.Cos(a) * (47f + r), 28f + Mathf.Sin(a) * (20f + r)); }
            await Slices.Breath;
            Loft("Barrel Roof", Period, Rows / 4, r => { var p = new Vector2[arc + 1]; for (int i = 0; i <= arc; i++) p[i] = Roof(i, 0f); return p; }, new[] { dark, pane, green }, (r, e) => e == 7 || e == 8 ? 1 : e % 4 == 0 ? 2 : 0, 1f);
            Transform d = Node("Hall Iron", Vector3.zero);
            var rib = new Sculpt();
            var bars = new Sculpt();
            var gallery = new Sculpt();
            var rail = new Sculpt();
            var lights = new Sculpt();
            for (int b = 0; b < 5; b++)
            {
                await Slices.Breath;
                float z = (b * 8 + 1f) * step;
                for (int i = 0; i < arc; i++)
                {
                    Vector3 P(int j, float r) { Vector2 v = Roof(j, r); return new Vector3(v.x, v.y, z); }
                    rib.Beam(P(i, -0.6f), P(i + 1, -0.6f), 0.9f).Beam(P(i, -3f), P(i + 1, -3f), 0.6f).Beam(P(i, i % 2 == 0 ? -0.6f : -3f), P(i + 1, i % 2 == 0 ? -3f : -0.6f), 0.36f);
                }
                for (int s = -1; s <= 1; s += 2)
                {
                    // A column between windows, slim, with a base and a capital.
                    rib.Lathe(new[] { new Vector2(1.9f, 0f), new Vector2(1.9f, 1.4f), new Vector2(1.1f, 2.4f), new Vector2(0.95f, 40f), new Vector2(1.3f, 41f), new Vector2(2.4f, 43.6f), new Vector2(2.4f, 45f) }, 12, new Vector3(s * 44.6f, HallFloor, z), Quaternion.identity);
                    for (int k = 1; k < 6; k++) bars.Beam(new Vector3(s * 46.8f, -8f, z + k * step + step * 0.5f), new Vector3(s * 46.8f, 20f, z + k * step + step * 0.5f), 0.34f);
                    for (int k = 0; k < 5; k++) bars.Beam(new Vector3(s * 46.8f, -4f + k * 5.6f, z), new Vector3(s * 46.8f, -4f + k * 5.6f, z + 7f * step), 0.3f);
                    // The gallery along the engines, at the height of their crossheads.
                    gallery.Box(new Vector3(s * 17.6f, 2.4f, z + 4f * step), new Vector3(2.6f, 0.3f, 8f * step)).Box(new Vector3(s * 18.8f, 1.9f, z + 4f * step), new Vector3(0.4f, 1f, 8f * step)).Beam(new Vector3(s * 17.2f, 2.2f, z), new Vector3(s * 19.6f, -2.4f, z), 0.4f);
                    for (int k = 0; k < 9; k++) rail.Beam(new Vector3(s * 16.4f, 2.5f, z + k * 0.89f * step), new Vector3(s * 16.4f, 4f, z + k * 0.89f * step), 0.1f);
                    for (int h = 1; h <= 2; h++) rail.Beam(new Vector3(s * 16.4f, 2.5f + h * 0.75f, z), new Vector3(s * 16.4f, 2.5f + h * 0.75f, z + 8f * step), 0.09f);
                    rail.Beam(new Vector3(s * 16.4f, 4f, z), new Vector3(s * 16.4f, 6.2f, z), 0.13f);
                    lights.Lathe(new[] { new Vector2(0f, 0f), new Vector2(0.4f, 0.3f), new Vector2(0.4f, 0.8f), new Vector2(0f, 1.1f) }, 8, new Vector3(s * 16.4f, 6.2f, z), Quaternion.identity);
                }
            }
            Put(d, "Columns And Arches", rib, green); Put(d, "Glazing Bars", bars, dark); Put(d, "Gallery", gallery, iron); Put(d, "Hand Rails", rail, brass); Put(d, "Gallery Lamps", lights, lamp);
            await Slices.Breath;
            Strew(d, Period);
            await Slices.Breath;
            for (int i = 0; i < 10; i++) Engine(i, green);
            await Slices.Breath;
            for (int i = 0; i < 3; i++) Crane(i);
            for (int i = 0; i < 20; i++)
            {
                await Slices.Breath;
                // Day through the windows, lying in bars across the steam and on the tiles.
                float side = i % 2 * 2f - 1f;
                Transform t = Node("Window Light", Vector3.zero);
                MeshRenderer bar = Halo(t, new Vector3(side * 30f, -1f, 0f), new Vector2(52f, 13f), side * 34f), pool = Part(t, "Light", Look.HaloCard, ray, new Vector3(side * 13f, HallFloor + 0.3f, 0f), new Vector3(90f, 0f, 0f), new Vector3(16f, 11f, 1f)).GetComponent<MeshRenderer>();
                Item it = Stand(t, (i / 2 * 2 + 1f) * Span / 20f);
                LightOwn(it, bar, 0.13f); LightOwn(it, pool, 0.2f);
            }
        }

        /// <summary>An upright engine: four raked columns carrying a lagged cylinder, its rod and crosshead working under it, the crank going round in the pit.</summary>
        void Engine(int i, Material paint)
        {
            float side = i % 2 * 2f - 1f, x = side * 26f;
            Transform t = Node("Upright Engine", Vector3.zero), body = Joint(t, Vector3.zero);
            var cast = new Sculpt();
            var lag = new Sculpt();
            var trim = new Sculpt();
            var steelwork = new Sculpt();
            for (int w = -1; w <= 1; w += 2)
                for (int q = -1; q <= 1; q += 2)
                    cast.Tube(new[] { new Vector3(x + w * 6.4f, HallFloor, q * 6.6f), new Vector3(x + w * 6f, HallFloor + 1.6f, q * 6.2f), new Vector3(x + w * 5.6f, HallFloor + 2f, q * 5.8f), new Vector3(x + w * 4.5f, 6f, q * 4.6f), new Vector3(x + w * 4.6f, 7.6f, q * 4.6f) }, new[] { 1.9f, 1.9f, 1.15f, 0.9f, 1.4f }, 10);
            // Guides for the crosshead, cross braces, and the entablature the cylinder sits on.
            for (int q = -1; q <= 1; q += 2)
            {
                cast.Box(new Vector3(x, 0.4f, q * 2.5f), new Vector3(1.6f, 14f, 0.7f)).Beam(new Vector3(x - 5.4f, -6f, q * 5.6f), new Vector3(x + 5.4f, -6f, q * 5.6f), 0.7f).Beam(new Vector3(x - 5.6f, -12f, q * 5.8f), new Vector3(x + 5f, 0f, q * 5.2f), 0.4f).Beam(new Vector3(x + 5.6f, -12f, q * 5.8f), new Vector3(x - 5f, 0f, q * 5.2f), 0.4f);
                cast.Box(new Vector3(x, CrankY - 2f, q * 5f), new Vector3(5f, 7f, 2.2f));
                trim.Lathe(new[] { new Vector2(2f, -1.4f), new Vector2(2.3f, -1f), new Vector2(2.3f, 1f), new Vector2(2f, 1.4f) }, 16, new Vector3(x, CrankY, q * 5f), Along);
            }
            cast.Box(new Vector3(x, 8.4f, 0f), new Vector3(12.6f, 1.5f, 12.8f)).Box(new Vector3(x, 7.4f, 0f), new Vector3(11f, 0.8f, 11.4f));
            var foot = new Vector3(x, 9f, 0f);
            lag.Lathe(new[] { new Vector2(5.4f, 0.6f), new Vector2(5.4f, 14f) }, 28, foot, Quaternion.identity);
            cast.Lathe(new[] { new Vector2(6.2f, 0f), new Vector2(6.2f, 0.8f), new Vector2(5.4f, 1f) }, 28, foot, Quaternion.identity).Lathe(new[] { new Vector2(5.4f, 13.4f), new Vector2(6.3f, 13.8f), new Vector2(6.3f, 14.8f), new Vector2(4.6f, 15.6f), new Vector2(2f, 16.4f), new Vector2(0f, 16.6f) }, 28, foot, Quaternion.identity);
            for (int k = 0; k < 4; k++) trim.Lathe(new[] { new Vector2(5.42f, -0.24f), new Vector2(5.62f, -0.18f), new Vector2(5.62f, 0.18f), new Vector2(5.42f, 0.24f) }, 28, foot + Vector3.up * (2.6f + 3.2f * k), Quaternion.identity);
            for (int k = 0; k < 18; k++) { float a = k * Tunnel.TwoPi / 18f; steelwork.Lathe(new[] { new Vector2(0.34f, 0f), new Vector2(0.34f, 0.6f), new Vector2(0f, 0.7f) }, 6, foot + new Vector3(Mathf.Cos(a) * 5.8f, 14.8f, Mathf.Sin(a) * 5.8f), Quaternion.identity); }
            // The valve chest on the lane side, its rods, and the steam pipe coming down to it from the roof.
            cast.Box(foot + new Vector3(-side * 6f, 6f, 0f), new Vector3(2.4f, 8f, 5f));
            for (int q = -1; q <= 1; q += 2) steelwork.Tube(new[] { foot + new Vector3(-side * 6.4f, 2f, q * 1.4f), foot + new Vector3(-side * 6.2f, -6f, q * 1.4f), foot + new Vector3(-side * 4.4f, CrankY - 6.4f, q * 1.4f) }, new[] { 0.22f, 0.22f, 0.22f }, 7);
            lag.Tube(new[] { foot + new Vector3(-side * 6f, 10f, 0f), foot + new Vector3(-side * 6f, 13f, 0f), foot + new Vector3(-side * 4f, 18f, 1f), foot + new Vector3(side * 6f, 21f, 2f), foot + new Vector3(side * 14f, 22f, 2f) }, new[] { 1f, 1f, 1f, 1f, 1f }, 12);
            // The shaft between this engine and the next.
            steelwork.Lathe(new[] { new Vector2(1.3f, -22f), new Vector2(1.3f, -9f), new Vector2(2.2f, -9f), new Vector2(2.2f, -7.6f), new Vector2(1.3f, -7.6f), new Vector2(1.3f, -2.6f) }, 16, new Vector3(x, CrankY, 0f), Along).Lathe(new[] { new Vector2(1.3f, 2.6f), new Vector2(1.3f, 7.6f), new Vector2(2.2f, 7.6f), new Vector2(2.2f, 9f), new Vector2(1.3f, 9f), new Vector2(1.3f, 22f) }, 16, new Vector3(x, CrankY, 0f), Along);
            Put(body, "Castings", cast, paint); Put(body, "Lagging", lag, i % 4 < 2 ? dark : rust); Put(body, "Bands", trim, brass); Put(body, "Bright Work", steelwork, worn);
            Weld(body);

            Transform disc = Joint(t, new Vector3(x, CrankY, 0f)), rod = Joint(t, Vector3.zero), head = Joint(t, Vector3.zero);
            var web = new Sculpt();
            for (int q = -1; q <= 1; q += 2) web.Box(new Vector3(0f, 0.6f, q * 1.7f), new Vector3(2.6f, 8f, 1.1f)).Lathe(new[] { new Vector2(0f, -0.6f), new Vector2(3.4f, -0.6f), new Vector2(3.4f, 0.6f), new Vector2(0f, 0.6f) }, 14, new Vector3(0f, -2.6f, q * 1.7f), Along);
            web.Lathe(new[] { new Vector2(0.9f, -2.4f), new Vector2(0.9f, 2.4f) }, 12, new Vector3(0f, Throw, 0f), Along);
            Put(disc, "Crank", web, iron);
            var con = new Sculpt();
            con.Tube(new[] { new Vector3(0f, 0.6f, 1.6f), new Vector3(0f, RodLong * 0.45f, 1.6f), new Vector3(0f, RodLong - 0.6f, 1.6f) }, new[] { 0.72f, 0.86f, 0.5f }, 10).Box(new Vector3(0f, 0f, 1.6f), new Vector3(3f, 2.4f, 1.9f)).Box(new Vector3(0f, RodLong, 1.6f), new Vector3(1.8f, 1.8f, 1.6f));
            Put(rod, "Connecting Rod", con, worn);
            var slide = new Sculpt();
            slide.Box(Vector3.zero, new Vector3(3f, 1.8f, 4.4f)).Tube(new[] { Vector3.up * 0.8f, Vector3.up * 12f }, new[] { 0.6f, 0.6f }, 12);
            Put(head, "Crosshead", slide, worn);
            var steam = new MeshRenderer[2];
            for (int k = 0; k < 2; k++) steam[k] = Part(t, "Steam", Look.CloudCard(i * 2 + k), cloud, Vector3.zero, new Vector3(0f, 0f, 90f * k), Vector3.one).GetComponent<MeshRenderer>();
            cranks.Add(new Crank { It = Stand(t, (i + 0.5f) * Span / 10f), Disc = disc, Rod = rod, Head = head, Steam = steam, X = x, Side = side, Phase = i * 2.1f });
        }

        /// <summary>The hall's crane, parked: two lattice girders from wall to wall, the crab on them, its hook block hung high.</summary>
        void Crane(int i)
        {
            Transform t = Node("Hall Crane", Vector3.zero);
            var iron2 = new Sculpt();
            var crab = new Sculpt();
            const float y = 26f, bay = 5f;
            for (int s = -1; s <= 1; s += 2)
            {
                iron2.Box(new Vector3(0f, y, s * 3f), new Vector3(90f, 0.8f, 0.9f)).Box(new Vector3(0f, y + 4f, s * 3f), new Vector3(84f, 0.7f, 0.9f)).Box(new Vector3(s * 44f, y + 0.6f, 0f), new Vector3(2.6f, 2.4f, 11f));
                for (int k = 0; k < 17; k++) { float x = (k - 8.5f) * bay; iron2.Beam(new Vector3(x, y, s * 3f), new Vector3(x + bay * 0.5f, y + 4f, s * 3f), 0.36f).Beam(new Vector3(x + bay * 0.5f, y + 4f, s * 3f), new Vector3(x + bay, y, s * 3f), 0.36f); }
            }
            float at = 24f * (Hash(i, 100) - 0.5f);
            crab.Box(new Vector3(at, y + 5.6f, 0f), new Vector3(7f, 2.4f, 7.4f)).Lathe(new[] { new Vector2(0f, -2.6f), new Vector2(1.5f, -2.6f), new Vector2(1.5f, 2.6f), new Vector2(0f, 2.6f) }, 14, new Vector3(at, y + 7.4f, 0f), Aside);
            for (int s = -1; s <= 1; s += 2) crab.Beam(new Vector3(at + s * 0.6f, y + 6f, 0f), new Vector3(at + s * 0.5f, 21f, 0f), 0.14f);
            crab.Box(new Vector3(at, 20.4f, 0f), new Vector3(2f, 1.8f, 1.2f)).Tube(new[] { new Vector3(at, 19.6f, 0f), new Vector3(at + 0.9f, 18.6f, 0f), new Vector3(at + 0.3f, 17.8f, 0f), new Vector3(at - 0.7f, 18.3f, 0f) }, new[] { 0.3f, 0.36f, 0.32f, 0.06f }, 8);
            Put(t, "Girders", iron2, rust); Put(t, "Crab", crab, hazard);
            Stand(t, (i + 0.4f) * Span / 3f);
        }

        /// <summary>The Walking Beam: an iron beam as long as a ship, rocking on a temple of columns before the great end window.</summary>
        Transform WalkingBeam()
        {
            Transform end = Fitted("The Walking Beam", 0.92f);
            Material[] tones = Tones(t => t.Background * 0.7f, t => Color.Lerp(t.Rock, t.Fog, 0.4f));
            Material black = Distant(t => t.Background * 0.55f), stone = Distant(t => Color.Lerp(t.Background, t.Fog, 0.75f)), shade = Distant(t => Color.Lerp(t.Background, t.Fog, 0.45f));
            // The end wall and its window: round-headed, in panes that whiten toward the middle.
            var wall = new Sculpt();
            const float half = 30f, spring = 14f;
            for (int s = -1; s <= 1; s += 2) wall.Box(new Vector3(s * 65f, 10f, 6f), new Vector3(70f, 110f, 1f));
            wall.Box(new Vector3(0f, 72f, 6f), new Vector3(66f, 50f, 1f)).Box(new Vector3(0f, -34f, 6f), new Vector3(200f, 24f, 1f));
            for (int k = 0; k < 16; k++)
            {
                float a = k * Mathf.PI / 16f, b = (k + 1f) * Mathf.PI / 16f;
                Vector3 p = new Vector3(Mathf.Cos(a) * half, spring + Mathf.Sin(a) * half, 5.4f), q = new Vector3(Mathf.Cos(b) * half, spring + Mathf.Sin(b) * half, 5.4f);
                wall.Sheet(p, q, new Vector3(q.x, 50f, 5.4f), new Vector3(p.x, 50f, 5.4f));
            }
            Put(end, "End Wall", wall, stone);
            var bright = new MeshKit[4];
            for (int i = 0; i < 4; i++) bright[i] = new MeshKit();
            var bars = new Sculpt();
            const int cols = 10, rows = 13;
            for (int c = 0; c < cols; c++)
                for (int r = 0; r < rows; r++)
                {
                    float x0 = Mathf.Lerp(-half, half, c / (float)cols), x1 = Mathf.Lerp(-half, half, (c + 1f) / cols), y0 = -22f + r * 5.2f, y1 = y0 + 5.2f, x = (x0 + x1) * 0.5f, y = (y0 + y1) * 0.5f, lit = Mathf.Exp(-(x * x / 500f + (y - 22f) * (y - 22f) / 900f));
                    bright[Mathf.Clamp((int)(lit * 4f + 0.7f * (Hash(c, r + 110) - 0.5f)), 0, 3)].Quad(new Vector3(x0, y0, 7f), new Vector3(x1, y0, 7f), new Vector3(x1, y1, 7f), new Vector3(x0, y1, 7f), Vector3.back);
                }
            for (int i = 0; i < 4; i++) { float u = 0.5f + 0.17f * i; MeshKit.Child(end, "Panes", bright[i].Build("end window"), Distant(t => Color.Lerp(t.Fog, t.Accent, u)), Vector3.zero, Vector3.zero); }
            for (int c = 0; c <= cols; c++) bars.Beam(new Vector3(Mathf.Lerp(-half, half, c / (float)cols), -22f, 5.2f), new Vector3(Mathf.Lerp(-half, half, c / (float)cols), 46f, 5.2f), c % 5 == 0 ? 1.1f : 0.45f);
            for (int r = 0; r < rows; r++) bars.Beam(new Vector3(-half, -22f + r * 5.2f, 5.2f), new Vector3(half, -22f + r * 5.2f, 5.2f), r % 4 == 3 ? 0.9f : 0.4f);
            Put(end, "Mullions", bars, shade);
            // The temple that carries the trunnions.
            var stand = new Sculpt();
            for (int s = -1; s <= 1; s += 2)
                for (int q = 0; q < 2; q++) stand.Lathe(new[] { new Vector2(3f, 0f), new Vector2(3f, 2f), new Vector2(1.9f, 3f), new Vector2(1.6f, 27f), new Vector2(2.8f, 29f), new Vector2(2.8f, 30.4f) }, 14, new Vector3(s * (6f + 5f * q), -23f, -2f + 3f * q), Quaternion.identity);
            stand.Box(new Vector3(0f, 9f, -1f), new Vector3(29f, 3.4f, 7f)).Box(new Vector3(0f, 11.4f, -1f), new Vector3(32f, 1.4f, 8f)).Box(new Vector3(0f, -24f, -2f), new Vector3(38f, 4f, 9f));
            for (int s = -1; s <= 1; s += 2) stand.Beam(new Vector3(s * 9f, 12f, -3f), new Vector3(s * 2f, 18f, -3f), 1.8f);
            // The cylinder at the left, its piston guided by the beam.
            stand.Lathe(new[] { new Vector2(7f, 0f), new Vector2(7f, 1.6f), new Vector2(5.8f, 2.2f), new Vector2(5.8f, 17f), new Vector2(7f, 17.6f), new Vector2(7f, 19f), new Vector2(3f, 20.6f), new Vector2(0f, 20.8f) }, 22, new Vector3(-32f, -25f, -2f), Quaternion.identity);
            Modelled.Relief(end, "Temple", stand.Done("beam temple"), tones, new Vector3(0.35f, 0.7f, -0.25f), 0.08f);
            beam = Joint(end, new Vector3(0f, 18f, -4f));
            var iron2 = new Sculpt();
            const int cuts = 12;
            for (int k = 0; k < cuts; k++)
            {
                // Deep at the middle, drawn in at the ends, pierced between its flanges.
                float x0 = Mathf.Lerp(-35f, 35f, k / (float)cuts), x1 = Mathf.Lerp(-35f, 35f, (k + 1f) / cuts);
                float D(float x) => 1.5f + 5.4f * Mathf.Sqrt(Mathf.Max(0f, 1f - x * x / 1260f));
                iron2.Beam(new Vector3(x0, D(x0), 0f), new Vector3(x1, D(x1), 0f), 1.5f).Beam(new Vector3(x0, -D(x0), 0f), new Vector3(x1, -D(x1), 0f), 1.5f);
                iron2.Beam(new Vector3(x0, k % 2 == 0 ? D(x0) : -D(x0), 0f), new Vector3(x1, k % 2 == 0 ? -D(x1) : D(x1), 0f), 1.1f).Box(new Vector3(x0, 0f, 0f), new Vector3(0.9f, D(x0) * 2f, 0.9f));
            }
            iron2.Box(Vector3.zero, new Vector3(70f, 1.3f, 1.4f)).Lathe(new[] { new Vector2(0f, -3f), new Vector2(3f, -3f), new Vector2(3.6f, -2f), new Vector2(3.6f, 2f) }, 18, Vector3.zero, Along);
            for (int s = -1; s <= 1; s += 2) iron2.Lathe(new[] { new Vector2(0f, -2f), new Vector2(2f, -2f), new Vector2(2.2f, -1f), new Vector2(2.2f, 2f) }, 14, new Vector3(s * 33f, -1f, 0f), Along);
            iron2.Beam(new Vector3(-33f, -1f, 0f), new Vector3(-33f, -26f, 1f), 1.1f);
            Modelled.Relief(beam, "Beam", iron2.Done("walking beam"), tones, new Vector3(0.2f, 0.9f, -0.2f), 0.1f);
            beamWheel = Joint(end, new Vector3(32f, -17f, -3f));
            var wheel = new Sculpt();
            for (int k = 0; k < 40; k++) { float a = k * Tunnel.TwoPi / 40f, b = (k + 1f) * Tunnel.TwoPi / 40f; wheel.Beam(Pole(17f, a, 0f), Pole(17f, b, 0f), 1.9f); }
            for (int k = 0; k < 8; k++) wheel.Beam(Vector3.zero, Pole(16.4f, k * Tunnel.TwoPi / 8f, 0f), 1.1f);
            wheel.Lathe(new[] { new Vector2(0f, -2f), new Vector2(2.6f, -2f), new Vector2(3f, 0f) }, 16, Vector3.zero, Along).Beam(Vector3.back * 2f, new Vector3(6f, 0f, -2f), 2f);
            Modelled.Relief(beamWheel, "Wheel", wheel.Done("beam wheel"), new[] { black, tones[0], tones[1], tones[2] }, new Vector3(0f, 0.2f, -1f), 0.2f);
            beamRod = Joint(end, Vector3.zero);
            var rod = new Sculpt();
            rod.Tube(new[] { Vector3.zero, Vector3.up * 0.5f, Vector3.up }, new[] { 0.8f, 1.3f, 0.8f }, 8);
            Put(beamRod, "Beam Rod", rod, tones[1]);
            beamLight = Halo(end, new Vector3(0f, 18f, -9f), new Vector2(110f, 96f));
            beamFloor = Halo(end, new Vector3(0f, -27f, -12f), new Vector2(130f, 24f));
            return end;
        }

        // ---------------------------------------------------------------- the riveted main

        async void RivetedMain()
        {
            Transform g = Node("Riveted Main", Vector3.zero);
            await Slices.Breath;
            Mass(g, Bore((a, u) => 15f, a => 96f, -14f, 13f, 56, 0.6f, 3, (a, r, face) => face == 0 ? 1 : r < 21f ? 2 : 0), concrete, rust, dark);
            var ring = new Sculpt();
            var rivet = new Sculpt();
            var gate = new Sculpt();
            for (int k = 0; k < 5; k++)
            {
                await Slices.Breath;
                float z = -15f + k * 6.4f;
                ring.Lathe(new[] { new Vector2(15.2f, -0.9f), new Vector2(14.4f, -0.9f), new Vector2(14.4f, 0.9f), new Vector2(15.2f, 0.9f) }, 48, new Vector3(0f, 0f, z), Along);
                for (int j = 0; j < 40; j++) rivet.Box(Pole(14.35f, (j + 0.5f) * Tunnel.TwoPi / 40f, z), new Vector3(0.3f, 0.6f, 0.6f), Quaternion.Euler(0f, 0f, (j + 0.5f) * 9f));
            }
            // Its mouth: a heavy flange, bolts all round, and a slide valve hauled up out of the way in its bonnet.
            ring.Lathe(new[] { new Vector2(15f, 0f), new Vector2(14.8f, -1.6f), new Vector2(19f, -1.6f), new Vector2(19.4f, 0f) }, 56, new Vector3(0f, 0f, -14.6f), Along);
            await Slices.Breath;
            for (int j = 0; j < 28; j++) rivet.Lathe(new[] { new Vector2(0f, -0.9f), new Vector2(0.6f, -0.9f), new Vector2(0.7f, 0f) }, 6, Pole(17.2f, j * Tunnel.TwoPi / 28f, -16.2f), Along);
            await Slices.Breath;
            for (int k = 0; k < 9; k++) { float x = (k - 4f) * 4.6f, h = 6f + 2.4f * Mathf.Sqrt(Mathf.Max(0f, 25f - (k - 4f) * (k - 4f))); gate.Box(new Vector3(x, 20.6f + h * 0.5f, -17f), new Vector3(4.2f, h, 1.8f)).Box(new Vector3(x, 21f + h * 0.4f, -18.4f), new Vector3(0.8f, h * 0.8f, 1.6f)); }
            await Slices.Breath;
            for (int s = -1; s <= 1; s += 2) gate.Tube(new[] { new Vector3(s * 6f, 34f, -18f), new Vector3(s * 6f, 58f, -18f) }, new[] { 0.9f, 0.9f }, 10).Box(new Vector3(s * 23f, 26f, -16f), new Vector3(3f, 34f, 5f));
            Put(g, "Rings", ring, iron); Put(g, "Rivets", rivet, worn); Put(g, "Slide Valve", gate, rust);
            await Slices.Breath;
            Portal(g);
        }

        // ---------------------------------------------------------------- the Tailrace

        const float River = -16.4f;

        async void Tailrace()
        {
            Palette();
            concrete = Finish.On(Solid(t => t.Rock * 0.44f, 0.1f, Surface.Stone, 16f), Finish.Kind.Concrete, 0.35f);
            wetWall = Finish.On(Solid(t => Color.Lerp(t.Rock, t.Background, 0.5f) * 0.4f, 0.08f, Surface.Stone, 12f), Finish.Kind.Concrete, 0.85f);
            bank = Solid(t => Color.Lerp(t.Rock, t.Background, 0.25f) * 0.4f, 0.08f, Surface.Rock, 16f);
            Material deep = Solid(t => Color.Lerp(t.Background, t.Accent, 0.07f), 0.2f);
            float step = Period / Rows;
            const int n = 27;
            // White water, running at you: it goes by faster than the banks. The foam is drawn on a skin just over the dark of it.
            Shader torn = Resources.Load<Shader>("Shaders/Rapids");
            rapids = torn != null && torn.isSupported ? new Material(torn) { name = "rapids" } : null;
            for (int layer = 0; layer < (rapids != null ? 2 : 1); layer++)
            {
                await Slices.Breath;
                float low = layer == 0 ? -0.4f : 0f;
                Length[] water = Loft("White Water", Period, Rows, r =>
                {
                    var p = new Vector2[n];
                    for (int i = 0; i < n; i++)
                    {
                        // Long swells laid over along the way it runs, and short ones thrown back from the banks.
                        float x = (i - 13f) * 1.7f, u = r * step / Period * Tunnel.TwoPi;
                        p[i] = new Vector2(x, River + low + 0.5f * Mathf.Sin(x * 0.5f + 1.6f * Mathf.Sin(u * 2f)) + 0.36f * Mathf.Sin(u * 4f + x * 0.22f) + 0.22f * Mathf.Sin(u * 9f - Mathf.Abs(x) * 0.6f));
                    }
                    return p;
                }, new[] { layer == 0 ? deep : rapids }, (r, e) => 0, 1f, 11f);
                Modelled.Smooth(System.Array.ConvertAll(water, l => l.Mesh));
            }
            for (int s = -1; s <= 1; s += 2)
            {
                await Slices.Breath;
                float side = s;
                Vector2[] quay = { new Vector2(20.4f, -18f), new Vector2(20.8f, -11f), new Vector2(20f, -10.6f), new Vector2(20f, -9.6f), new Vector2(21.6f, -9.6f), new Vector2(21.6f, -10.4f), new Vector2(34f, -10.2f) };
                Vector2[] mine = System.Array.ConvertAll(quay, p => new Vector2(p.x * side, p.y));
                Loft("Quay", Period, Rows / 2, r => mine, new[] { concrete, wetWall }, (r, e) => e == 0 ? 1 : 0, side);
                Length[] rock = Loft("Gorge", Period, Rows, r =>
                {
                    var p = new Vector2[15];
                    for (int i = 0; i < 15; i++)
                    {
                        // Beds of it, stepping back, each with its own edge.
                        float u = i / 14f, z = r * step / Period * Tunnel.TwoPi, bed = i % 3 == 0 ? 3.4f : 0f;
                        p[i] = new Vector2(side * (33f + 52f * u + bed + 3.4f * Mathf.Sin(z * 2f + i * 0.5f + side) + 2.4f * (Hash(i / 3 * 7 + r / 2, 120 + s) - 0.5f)), -11f + 58f * Mathf.Pow(u, 1.15f) + (i > 0 ? 1.6f * Mathf.Sin(z * 3f + i) : 0f));
                    }
                    return p;
                }, new[] { bank }, (r, e) => 0, side);
                Modelled.Smooth(System.Array.ConvertAll(rock, l => l.Mesh));
            }
            await Slices.Breath;
            for (int i = 0; i < 10; i++) TurbineHouse(i);
            await Slices.Breath;
            for (int i = 0; i < 7; i++) Pylon(i);
            for (int i = 0; i < 26; i++)
            {
                await Slices.Breath;
                // Spray hanging over the water, and foam running down it.
                Transform t = Node("Foam", Vector3.zero);
                float x = 26f * (Hash(i, 121) - 0.5f);
                MeshRenderer r = Part(t, "Light", Look.HaloCard, ray, new Vector3(x, River + 1f, 0f), new Vector3(90f, 0f, 0f), new Vector3(2.4f + 3f * Hash(i, 122), 13f + 12f * Hash(i, 123), 1f)).GetComponent<MeshRenderer>();
                LightOwn(Stream(t, new Vector3(0f, 0f, Back + (i + 0.5f) * Span / 26f), default, 1.4f), r, 0.24f);
            }
        }

        /// <summary>A turbine house on the quay: arched discharges pouring into the river, a crane way over them, and the mains coming down the rock to its back.</summary>
        void TurbineHouse(int i)
        {
            float side = i % 2 * 2f - 1f, face = side * 21.4f, seed = Hash(i, 130);
            Transform t = Node("Turbine House", Vector3.zero);
            var wall = new Sculpt();
            var ironwork = new Sculpt();
            var mains = new Sculpt();
            var saddle = new Sculpt();
            var lights = new Sculpt();
            const float long2 = 11f;
            // Piers, a stepped front between them, a coped parapet and a low vaulted roof.
            for (int k = -2; k <= 2; k++) wall.Box(new Vector3(face + side * 1.2f, 0f, k * 5.2f), new Vector3(3f, 21f, 1.8f)).Box(new Vector3(face + side * 0.9f, 11f, k * 5.2f), new Vector3(3.8f, 1.6f, 2.4f));
            wall.Box(new Vector3(face + side * 7f, -0.6f, 0f), new Vector3(11f, 19f, long2 * 2f)).Box(new Vector3(face + side * 6.6f, 9.6f, 0f), new Vector3(12.6f, 1.4f, long2 * 2f + 1f));
            for (int k = 0; k < 8; k++) { float a = (k + 0.5f) * Mathf.PI / 8f; ironwork.Box(new Vector3(face + side * 6.6f + Mathf.Cos(a) * 5.6f, 10.2f + Mathf.Sin(a) * 3.6f, 0f), new Vector3(0.4f, 2.3f, long2 * 2f - 1f), Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg)); }
            for (int k = 0; k < 4; k++)
            {
                float z = (k - 1.5f) * 5.2f;
                for (int h = 0; h < 2; h++)
                {
                    // Tall lights, barred.
                    lights.Box(new Vector3(face + side * 1.36f, 1f + h * 4.4f, z), new Vector3(0.2f, 3.4f, 2f));
                    for (int b = -1; b <= 1; b++) ironwork.Box(new Vector3(face + side * 1.2f, 1f + h * 4.4f, z + b * 0.7f), new Vector3(0.2f, 3.6f, 0.14f));
                }
            }
            Item it;
            for (int m = -1; m <= 1; m += 2)
            {
                // A feed main from the head of the gorge, ringed, on saddles, and a throttle valve where it goes in.
                float z = m * 5f;
                Vector3 a = new Vector3(side * 88f, 48f, z + 3f), b = new Vector3(side * 58f, 19f, z + 1f), c = new Vector3(side * 41f, 2f, z), d = new Vector3(side * 33f, -3f, z);
                mains.Tube(new[] { a, b, c, Vector3.Lerp(c, d, 0.5f) + Vector3.down * 0.6f, d }, new[] { 2.3f, 2.3f, 2.3f, 2.3f, 2.3f }, 16);
                for (int k = 0; k < 8; k++)
                {
                    Vector3 p = Vector3.Lerp(b, a, k / 7f), way = (a - b).normalized;
                    saddle.Lathe(new[] { new Vector2(2.3f, -0.4f), new Vector2(2.75f, -0.4f), new Vector2(2.75f, 0.4f), new Vector2(2.3f, 0.4f) }, 16, p, Quaternion.FromToRotation(Vector3.up, way));
                    if (k % 2 == 0) saddle.Box(p + Vector3.down * 2.6f, new Vector3(3f, 3.4f, 5.2f));
                }
                saddle.Lathe(new[] { new Vector2(2.4f, -1.4f), new Vector2(3.2f, -1.2f), new Vector2(3.2f, 1.2f), new Vector2(2.4f, 1.4f) }, 18, c, Quaternion.FromToRotation(Vector3.up, d - c));
                // The discharge: an arch of ribs, dark within.
                for (int k = 0; k <= 8; k++) { float r = k * Mathf.PI / 8f; saddle.Box(new Vector3(face - side * 0.5f, -10.6f + Mathf.Sin(r) * 3f, z + Mathf.Cos(r) * 3.2f), new Vector3(1.4f, 1.4f, 1.2f), Quaternion.Euler(-r * Mathf.Rad2Deg, 0f, 0f)); }
                ironwork.Box(new Vector3(face + side * 0.25f, -10f, z), new Vector3(0.6f, 5f, 5.6f));
            }
            Put(t, "Walls", wall, concrete); Put(t, "Ironwork", ironwork, dark); Put(t, "Mains", mains, i % 4 < 2 ? rust : iron); Put(t, "Saddles", saddle, wetWall); Put(t, "Lit Windows", lights, lamp);
            it = Stand(t, (i + 0.5f) * Span / 10f);
            for (int m = -1; m <= 1; m += 2)
                for (int k = 0; k < 4; k++)
                {
                    MeshRenderer r = Halo(t, Vector3.zero, new Vector2(4.6f, 4f));
                    spills.Add(new Spill { It = it, T = r.transform, R = r, Lip = new Vector3(face - side * 0.8f, -10.4f, m * 5f - 1f), Run = new Vector3(-side * 3.4f, -6.2f, 0f), Phase = k * 0.25f + 0.1f * m, Rate = 1.15f, Strength = 0.5f });
                }
            Light(it, Halo(t, new Vector3(face - side * 1.4f, 3.4f, 0f), new Vector2(16f, 18f)), 0.2f);
            LightOwn(it, Halo(t, new Vector3(face - side * 3.4f, River + 1.5f, 0f), new Vector2(16f, 8f)), 0.3f);
        }

        /// <summary>A lattice pylon on the edge of the gorge, and the lines it holds going across to the other side.</summary>
        void Pylon(int i)
        {
            float side = i % 2 * 2f - 1f, x = side * 46f, foot = 0f, top = 38f;
            Transform t = Node("Pylon", Vector3.zero);
            var lattice = new Sculpt();
            var line = new Sculpt();
            const int bays = 7;
            float W(int k) => Mathf.Lerp(3.6f, 0.8f, k / (float)bays);
            for (int k = 0; k < bays; k++)
            {
                float y0 = Mathf.Lerp(foot, top, k / (float)bays), y1 = Mathf.Lerp(foot, top, (k + 1f) / bays);
                for (int c = 0; c < 4; c++)
                {
                    float a = (45f + c * 90f) * Mathf.Deg2Rad, b = a + Mathf.PI * 0.5f;
                    Vector3 P(float r, float y, float q) => new Vector3(x + Mathf.Cos(q) * r, y, Mathf.Sin(q) * r);
                    lattice.Beam(P(W(k), y0, a), P(W(k + 1), y1, a), 0.36f).Beam(P(W(k), y0, a), P(W(k + 1), y1, b), 0.2f).Beam(P(W(k), y0, a), P(W(k), y0, b), 0.2f);
                }
            }
            for (int k = 0; k < 3; k++)
            {
                float y = top - 9f + k * 4.6f, arm = 6.4f - k * 1.2f;
                for (int s = -1; s <= 1; s += 2)
                {
                    lattice.Beam(new Vector3(x, y + 1.4f, 0f), new Vector3(x + s * arm, y, 0f), 0.24f).Beam(new Vector3(x, y, 0f), new Vector3(x + s * arm, y, 0f), 0.26f).Tube(new[] { new Vector3(x + s * arm, y, 0f), new Vector3(x + s * arm, y - 1.8f, 0f) }, new[] { 0.24f, 0.3f }, 6);
                    var p = new Vector3[9];
                    var r = new float[9];
                    // Right over the river, sagging no lower than the crane ways.
                    for (int j = 0; j < 9; j++) { float u = j / 8f; p[j] = new Vector3(Mathf.Lerp(x + s * arm, -x + s * arm, u), y - 1.8f - 9f * 4f * u * (1f - u) * 0.6f, 16f * u); r[j] = 0.12f; }
                    line.Tube(p, r, 4);
                }
            }
            Put(t, "Lattice", lattice, i % 3 == 0 ? rust : iron); Put(t, "Lines", line, dark);
            Stand(t, (i + 0.5f) * Span / 7f);
        }

        /// <summary>The Dam: a wall curved against the weight behind it, five gates open and roaring, and over its crest the head of the great wheel going round.</summary>
        Transform Dam()
        {
            Transform end = Fitted("The Dam", 0.86f);
            Material[] tones = Tones(t => Color.Lerp(t.Background, t.Fog, 0.45f), t => Color.Lerp(t.Rock, t.Accent, 0.4f) * 0.95f), far = Tones(t => Color.Lerp(t.Background, t.Fog, 0.7f), t => Color.Lerp(t.Fog, t.Rock, 0.5f));
            Material lampFar = Distant(t => Gold(t) * 1.5f), black = Distant(t => t.Background * 0.7f), fall = Distant(t => Color.Lerp(t.Fog, t.Accent, 0.62f)), foam = Distant(t => Color.Lerp(t.Accent, Color.white, 0.35f) * 0.9f);
            // The wall: courses of cast lifts on a curve, battered, bright where the sky strikes its shoulder.
            const int cols = 34, rows = 12;
            var k0 = Kits();
            Vector3 W(float c, float y) { float a = (c / cols - 0.5f) * 2.2f; return new Vector3(Mathf.Sin(a) * 92f, y, 14f - Mathf.Cos(a) * 26f - (28f - y) * 0.16f); }
            for (int c = 0; c < cols; c++)
                for (int r = 0; r < rows; r++)
                {
                    float y = -32f + r * 5f, u = c / (cols - 1f), light = 0.26f + 0.34f * Mathf.Pow(u, 1.5f) + 0.016f * r + 0.09f * (Hash(c, r + 140) - 0.5f);
                    In(k0, light).Quad(W(c + 0.03f, y + 0.1f), W(c + 0.97f, y + 0.1f), W(c + 0.97f, y + 4.9f), W(c + 0.03f, y + 4.9f), Vector3.back);
                    In(k0, light - 0.17f).Quad(W(c, y - 0.1f), W(c + 1f, y - 0.1f), W(c + 1f, y + 0.1f), W(c, y + 0.1f), Vector3.back);
                }
            Put(end, "Dam Wall", k0, tones);
            var works = new Sculpt();
            var lamps = new Sculpt();
            for (int c = 0; c < cols; c++)
            {
                Vector3 a = W(c, 28f), b = W(c + 1f, 28f);
                works.Beam(a + new Vector3(0f, 0.8f, -1f), b + new Vector3(0f, 0.8f, -1f), 2.6f).Beam(a + new Vector3(0f, 3f, -1.6f), b + new Vector3(0f, 3f, -1.6f), 0.5f);
                if (c % 2 == 0) { works.Beam(a + new Vector3(0f, 1f, -2f), a + new Vector3(0f, 7f, -2f), 0.4f); lamps.Box(a + new Vector3(0f, 7.2f, -2f), new Vector3(1.1f, 0.6f, 0.5f)); }
            }
            // Gate towers between the falls, and the gates' hoists on top of them.
            for (int k = 0; k <= 5; k++)
            {
                float x = (k - 2.5f) * 15f;
                Vector3 p = W((Mathf.Asin(x / 92f) / 2.2f + 0.5f) * cols, 0f) + Vector3.back * 3f;
                works.Box(p + new Vector3(0f, 2f, 0f), new Vector3(4.2f, 64f, 6f)).Box(p + new Vector3(0f, 36f, 0f), new Vector3(6.4f, 7f, 7f)).Box(p + new Vector3(0f, 40.4f, 0f), new Vector3(7.4f, 1.4f, 8f)).Box(p + new Vector3(0f, -26f, -2f), new Vector3(6f, 12f, 10f));
                lamps.Box(p + new Vector3(0f, 36f, -3.8f), new Vector3(2.4f, 1f, 0.3f));
                if (k < 5) works.Box(p + new Vector3(7.5f, 21f, -1f), new Vector3(11f, 9f, 2f)).Beam(p + new Vector3(2f, 38f, 0f), p + new Vector3(13f, 38f, 0f), 1.6f);
            }
            Modelled.Relief(end, "Gate Towers", works.Done("dam works"), tones, new Vector3(0.75f, 0.5f, -0.3f), 0.14f);
            Put(end, "Crest Lamps", lamps, lampFar);
            var sheet = new Sculpt();
            var spray = new Sculpt();
            for (int k = 0; k < 5; k++)
            {
                float x = (k - 2f) * 15f;
                // Each fall in ropes of water, spreading and leaning out as it drops.
                for (int j = 0; j < 7; j++)
                {
                    float off = (j - 3f) * 1.45f, wide = 0.9f + 0.4f * Hash(k * 7 + j, 141);
                    (j % 3 == 1 ? spray : sheet).Tube(new[] { new Vector3(x + off * 0.8f, 16f, -20f), new Vector3(x + off * 0.9f, 8f, -23f), new Vector3(x + off * 1.05f, -8f, -26f), new Vector3(x + off * 1.35f, -31f, -28f) }, new[] { wide * 0.6f, wide, wide * 1.1f, wide * 1.6f }, 5, 0.4f);
                }
                for (int j = 0; j < 4; j++)
                {
                    MeshRenderer r = Halo(end, Vector3.zero, new Vector2(11f, 20f));
                    spills.Add(new Spill { Of = Making, T = r.transform, R = r, Lip = new Vector3(x, 14f, -29f), Run = new Vector3(0f, -42f, -2f), Phase = j * 0.25f + k * 0.13f, Rate = 0.42f, Strength = 0.4f });
                }
            }
            Put(end, "Falls", sheet, fall); Put(end, "Falls", spray, foam);
            // The wheel behind: rim, spokes and lamps, most of it hidden by the wall.
            damWheel = Joint(end, new Vector3(0f, 16f, 34f));
            var wheel = new Sculpt();
            for (int k = 0; k < 72; k++)
            {
                float a = k * Tunnel.TwoPi / 72f, b = (k + 1f) * Tunnel.TwoPi / 72f;
                wheel.Beam(Pole(62f, a, 0f), Pole(62f, b, 0f), 4f).Beam(Pole(55f, a, 0f), Pole(55f, b, 0f), 2f);
                if (k % 2 == 0) wheel.Beam(Pole(55f, a, 0f), Pole(62f, b, 0f), 1.1f).Box(Pole(65f, a, 0f), new Vector3(3f, 3.4f, 4f), Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg));
            }
            for (int k = 0; k < 12; k++) { float a = k * Tunnel.TwoPi / 12f; for (int s = -1; s <= 1; s += 2) wheel.Beam(Pole(4f, a + s * 0.5f, 0f), Pole(56f, a + s * 0.03f, 0f), 1.5f); }
            Modelled.Relief(damWheel, "The Wheel", wheel.Done("wheel over the dam"), far, new Vector3(0f, 0.3f, -1f), 0.2f);
            var hills = new Sculpt();
            for (int s = -1; s <= 1; s += 2)
                for (int k = 0; k < 5; k++) hills.Lump(new Vector3(s * (74f + k * 15f), -22f + 7f * k, -8f + 7f * k), new Vector3(24f, 34f + 7f * k, 12f), Quaternion.Euler(0f, 0f, s * -14f), 0.2f, 12, 8);
            Modelled.Relief(end, "Gorge Sides", hills.Done("gorge sides"), new[] { black, tones[0], tones[1], tones[2] }, new Vector3(0.5f, 0.75f, -0.2f), 0.14f);
            damSky = Halo(end, new Vector3(10f, 46f, 40f), new Vector2(260f, 120f));
            damMist = Halo(end, new Vector3(0f, -30f, -34f), new Vector2(170f, 38f));
            return end;
        }
    }
}
