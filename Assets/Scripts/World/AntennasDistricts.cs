using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Stage 6's dead relay station in three stretches (RSG-T253). First the field of masts, all leaning in along the current.
    /// Then down into the trench that every mast's cable runs to, between racks of dead repeaters, where the masts fall silent
    /// together. Last the part of the field that the current has already pulled down, masts laid flat and all pointing the same
    /// way, about the great dish lying on its rim. The other stages here keep the field alone.
    /// </summary>
    public sealed partial class Antennas
    {
        const int DeadAir = 6, Cuts = 44;
        const float Period = Span * 0.5f;
        District field;
        District[] silent;
        readonly Material[] tell = new Material[4];
        Material corona, heart;
        MeshRenderer dusk, topLamp, ember, gyre;
        bool standing = true;

        void Choose(Theme t)
        {
            field ??= Found(new District { Name = "The Leaning Field", Build = Field })[0];
            if (t.Stage != DeadAir) { Fly(t, field); return; }
            silent ??= Found(
                new District
                {
                    Name = "The Trench", From = 0.3f, Build = Trench, Mark = Carrier, Gate = Headwall,
                    Look = l =>
                    {
                        l.Rock = new Color(0.21f, 0.27f, 0.27f); l.Accent = new Color(0.4f, 0.95f, 0.82f);
                        l.Fog = new Color(0.055f, 0.13f, 0.135f); l.Background = new Color(0.02f, 0.05f, 0.058f);
                        l.FogStart = 28f; l.FogEnd = 165f;
                    },
                    Air = new Surrounds.Place { Banks = 34, Thick = 0.36f, Size = 24f, Tint = 0.06f, From = 200f, To = 340f }
                },
                new District
                {
                    Name = "The Fallen Field", From = 0.62f, Build = Fallen, Mark = GreatDish, Gate = Torn,
                    Look = l =>
                    {
                        l.Rock = new Color(0.31f, 0.235f, 0.2f); l.Accent = new Color(1f, 0.5f, 0.26f);
                        l.Fog = new Color(0.215f, 0.13f, 0.105f); l.Background = new Color(0.085f, 0.045f, 0.055f);
                        l.FogEnd = 190f;
                    },
                    Air = new Surrounds.Place { Banks = 22, Thick = 0.24f, Size = 46f, Tint = 0.22f, From = 185f, To = 355f }
                });
            Fly(t, field, silent[0], silent[1]);
        }

        protected override void Move(float dt, float speed)
        {
            bool on = Reaches(field, out _, out _);
            if (on != standing)
            {
                standing = on;
                foreach (Strand s in new[] { ground, dim, bright, wires }) s.On.SetActive(on);
                foreach (Transform p in pulses) p.gameObject.SetActive(on);
                giant.gameObject.SetActive(on && Marked == field);
            }
            if (on) Swing(dt, speed);
            if (silent == null || Stretches.Count == 1) return;
            // When every mast goes silent, so does all of this.
            float live = 1f - Mathf.Clamp01(Rail.OverrideWeight * 1.25f);
            Color a = silent[0].Seen.Accent, amber = new Color(1f, 0.6f, 0.24f);
            for (int i = 0; i < tell.Length; i++)
                Set(tell[i], (i == 3 ? amber : a) * ((0.15f + 1.7f * Mathf.Round(Mathf.PerlinNoise(Clock * (1.3f + i * 0.6f), i * 9.1f))) * live + 0.03f));
            Set(corona, Color.Lerp(a, new Color(0.6f, 0.6f, 1f), 0.55f) * ((0.5f + 1.3f * Mathf.PerlinNoise(Clock * 7f, 3f)) * live + 0.04f));
            Light(dusk, new Color(0.24f, 0.7f, 0.66f), 0.34f * Sight(silent[0]));
            Light(topLamp, amber, (0.25f + 0.9f * Mathf.Pow(0.5f + 0.5f * Mathf.Sin(Clock * 1.7f), 6f)) * live * Sight(silent[0]));
            // One voice still comes out of it, slowly.
            float voice = 0.35f + 0.65f * Mathf.Pow(0.5f + 0.5f * Mathf.Sin(Clock * 1.1f), 2f);
            Set(heart, silent[1].Seen.Accent * (0.6f + 1.8f * voice));
            Light(ember, silent[1].Seen.Accent, 0.75f * voice * Sight(silent[1]));
            Light(gyre, new Color(1f, 0.52f, 0.36f), 0.3f * Sight(silent[1]));
        }

        // ---------------------------------------------------------------- the trench

        Material Poured(float light, float tile = 10f) => Finish.On(Solid(t => t.Rock * light, 0.1f, Surface.Sand, tile), Finish.Kind.Concrete, 0.16f, 0.9f);

        /// <summary>The trench's side from its foot out over the berm: battered walls with a shelf for the cables.</summary>
        static readonly Vector2[] Wall = { new Vector2(12f, -20.5f), new Vector2(15.4f, -19.5f), new Vector2(17.4f, -8f), new Vector2(27f, -7.4f), new Vector2(29f, 8f), new Vector2(33.5f, 8.8f), new Vector2(35f, 15f), new Vector2(41f, 18f), new Vector2(60f, 20f), new Vector2(105f, 16f) };

        async void Trench()
        {
            Material[] pour = { Poured(0.62f), Poured(0.86f), Poured(1.02f) };
            Material earth = Paint(t => t.Rock * 0.5f, 0.1f, Surface.Rock, 14f), steel = Paint(t => t.Rock * 0.74f, 0.1f, Surface.Plate, 5f), pale = Paint(t => Color.Lerp(t.Rock, new Color(0.62f, 0.66f, 0.62f), 0.5f) * 0.8f, 0.1f);
            Material rubber = Finish.On(Solid(t => t.Rock * 0.3f, 0.1f, Surface.Sand, 4f), Finish.Kind.Asphalt, 0.3f, 0.5f), rust = Paint(t => new Color(0.24f, 0.14f, 0.1f), 0.1f, Surface.Plate, 5f);
            await Slices.Breath;
            for (int i = 0; i < tell.Length; i++) tell[i] = Shine(t => t.Accent);
            corona = Shine(t => t.Accent);
            for (int side = -1; side <= 1; side += 2)
            {
                await Slices.Breath;
                int s = side;
                Vector2[] At(int r)
                {
                    var p = new Vector2[Wall.Length];
                    bool pier = r % 11 < 2;
                    for (int i = 0; i < p.Length; i++)
                    {
                        float rough = i > 6 ? 2.4f * (Hash(r, i + (s > 0 ? 300 : 320)) - 0.5f) : 0f;
                        p[i] = new Vector2(s * (Wall[i].x - (pier && i > 0 && i < 6 ? 0.9f : 0f)), Wall[i].y + rough);
                    }
                    return p;
                }
                Loft("Trench Wall", Period, Cuts, At, new[] { pour[0], pour[1], pour[2], earth }, (r, e) => e > 6 ? 3 : e == 2 || e == 4 ? 2 : r % 11 < 2 ? 1 : (r / 2 + e * 3) % 7 < 2 ? 1 : 0, side);
            }
            await Slices.Breath;
            Loft("Trench Floor", Period, Cuts, r => new[] { new Vector2(-12.2f, -20.5f), new Vector2(-4f, -20.8f), new Vector2(4f, -20.8f), new Vector2(12.2f, -20.5f) }, new[] { pour[0], rubber }, (r, e) => e == 1 ? 1 : 0, 1f);

            // Every mast's cable comes down here: trunks as thick as a ship, slumped between their saddles.
            Transform trunks = Node("Cable Trunks", Vector3.zero);
            var c = new Sculpt();
            var saddle = new Sculpt();
            const int spans = 8;
            await Slices.Breath;
            for (int side = -1; side <= 1; side += 2)
                for (int k = 0; k < 7; k++)
                {
                    Vector2 rest = k < 3 ? new Vector2(16.6f - 0.6f * k, -16.8f + 3.1f * k) : k < 5 ? new Vector2(18.2f + 1.9f * (k - 3), -6.4f) : new Vector2(30.2f + 1.7f * (k - 5), 9.6f);
                    float thick = k < 3 ? 0.62f : 0.85f - 0.12f * (k % 2);
                    var p = new Vector3[spans * 4 + 1];
                    var r = new float[p.Length];
                    for (int i = 0; i < p.Length; i++)
                    {
                        float dip = Mathf.Abs(Mathf.Sin(i * Mathf.PI / 4f)), odd = Hash(i / 4 % spans, k + (side > 0 ? 330 : 340));
                        p[i] = new Vector3(side * (rest.x + (k < 3 ? 0.5f : 0f) * dip), rest.y - (k < 3 ? 0.5f + 1.1f * odd : 0.1f) * dip, i * Period / (spans * 4));
                        r[i] = thick;
                    }
                    c.Tube(p, r, 8);
                    for (int i = 0; i < spans; i++) saddle.Box(new Vector3(side * (rest.x + 0.6f), rest.y - thick * 0.4f, i * Period / spans + 0.01f), new Vector3(1.9f, thick * 1.5f, 0.7f));
                }
            await Slices.Breath;
            Mesh trunk = c.Done("cable-trunks");
            await Slices.Breath;
            Modelled.Smooth(trunk);
            Part(trunks, "Trunks", trunk, rubber, Vector3.zero, Vector3.zero, Vector3.one);
            await Slices.Breath;
            Part(trunks, "Saddles", saddle.Done("cable-saddles"), steel, Vector3.zero, Vector3.zero, Vector3.one);
            await Slices.Breath;
            Strew(trunks, Period);

            // Repeater racks stand on the shelf: frames of finned drawers, a few still showing a light.
            for (int i = 0; i < 22; i++)
            {
                await Slices.Breath;
                float side = i % 2 == 0 ? -1f : 1f, tall = 9.5f + 3.5f * Hash(i, 350);
                var s = new Sculpt();
                var f = new Sculpt();
                var l = new Sculpt();
                int bays = 2 + i % 2;
                for (int b = 0; b < bays; b++)
                {
                    float z = (b - (bays - 1) * 0.5f) * 3.7f;
                    for (int k = -1; k <= 1; k += 2) s.Beam(new Vector3(1.4f, 0f, z + k * 1.7f), new Vector3(1.4f, tall, z + k * 1.7f), 0.34f).Beam(new Vector3(-1.4f, 0f, z + k * 1.7f), new Vector3(-1.4f, tall, z + k * 1.7f), 0.34f);
                    s.Box(new Vector3(0f, tall, z), new Vector3(3.4f, 0.5f, 3.9f));
                    for (int d = 0; d * 1.5f + 1.2f < tall; d++)
                    {
                        // Some drawers have been left out, some hang open.
                        float gap = Hash(i * 5 + b, d + 360);
                        if (gap < 0.16f) continue;
                        float y = 0.9f + d * 1.5f, open = gap > 0.88f ? -1.3f : 0f;
                        s.Box(new Vector3(open, y, z), new Vector3(2.3f, 1.1f, 3f));
                        for (int k = 0; k < 6; k++) f.Box(new Vector3(open - 1.25f, y, z - 1.25f + k * 0.5f), new Vector3(0.4f, 0.95f, 0.13f));
                        if (gap > 0.6f) l.Box(new Vector3(open - 1.5f, y + 0.35f, z + 1.3f), new Vector3(0.12f, 0.2f, 0.34f));
                    }
                }
                // Its foot stands behind the trunks that lie on the shelf.
                Stand(new Vector3(side * 24.6f, -6.9f, (i + 0.5f) * Span / 22f), Quaternion.Euler(0f, side > 0f ? 0f : 180f, -5f), (s.Done("Repeater Rack"), steel), (f.Done("Repeater Fins"), pale), (l.Done("Repeater Lights"), tell[i % 4]));
            }

            // Insulators along the berm, and the busbars carried across from side to side, high over the lane.
            var stack = new Sculpt();
            await Slices.Breath;
            for (int k = 0; k < 7; k++) stack.Lathe(new[] { new Vector2(0.4f, k * 0.8f), new Vector2(1.35f - 0.08f * k, k * 0.8f + 0.2f), new Vector2(0.4f, k * 0.8f + 0.55f) }, 12, Vector3.zero, Quaternion.identity);
            await Slices.Breath;
            Mesh pile = stack.Done("Insulator"), cap = new Sculpt().Lump(new Vector3(0f, 5.9f, 0f), new Vector3(0.55f, 0.4f, 0.55f), Quaternion.identity, 0f).Done("Insulator Cap");
            await Slices.Breath;
            Modelled.Smooth(pile);
            await Slices.Breath;
            for (int i = 0; i < 20; i++) Stand(new Vector3((i % 2 == 0 ? -1f : 1f) * 38f, 16.6f, (i + 0.4f) * Span / 20f), Quaternion.identity, (pile, pale), (cap, i % 3 == 0 ? corona : steel));
            for (int i = 0; i < 6; i++)
            {
                await Slices.Breath;
                var s = new Sculpt();
                var h = new Sculpt();
                Truss(s, new Vector3(-40f, 23f, 0f), new Vector3(40f, 23f, 0f), 2.6f, 2.6f, 18, 0.4f);
                for (int side = -1; side <= 1; side += 2) Truss(s, new Vector3(side * 39f, 15f, 0f), new Vector3(side * 39f, 26f, 0f), 2.6f, 1.8f, 4, 0.4f);
                for (int k = -2; k <= 2; k++) for (int d = 0; d < 4; d++) h.Lathe(new[] { new Vector2(0.15f, 0f), new Vector2(0.62f, 0.16f), new Vector2(0.15f, 0.42f) }, 9, new Vector3(k * 5.5f, 19.3f + d * 0.6f, 0f), Quaternion.identity);
                Stand(new Vector3(0f, 0f, (i + 0.5f) * Span / 6f), Quaternion.Euler(0f, 16f * (Hash(i, 370) - 0.5f), 0f), (s.Done("Bus Gantry"), i % 3 == 1 ? rust : steel), (h.Done("Bus Hangers"), pale));
            }
            Transform buses = Node("Busbars", Vector3.zero);
            var bus = new Sculpt();
            await Slices.Breath;
            for (int k = -2; k <= 2; k++) for (int i = 0; i < 3; i++) Slung(bus, new Vector3(k * 5.5f, 19.2f, i * Period / 3f), new Vector3(k * 5.5f, 19.2f, (i + 1) * Period / 3f), 1f, 0.13f, 6, 5);
            await Slices.Breath;
            Part(buses, "Busbars", bus.Done("busbars"), steel, Vector3.zero, Vector3.zero, Vector3.one);
            await Slices.Breath;
            Strew(buses, Period);

            // The masts these cables came from still stand along the edge, bowed in over it.
            await Slices.Breath;
            for (int side = -1; side <= 1; side += 2)
                for (int k = 0; k < 6; k++)
                {
                    Mesh m = Lattice(side, 50f, 20f, k % 3, false, out Mesh lamps);
                    Stand(new Vector3(side * (50f + 5f * (k % 2)), 17f, (k + (side > 0 ? 0.3f : 0.8f)) * Span / 6f), Quaternion.identity, (m, k % 2 == 0 ? steel : rust), (lamps, tell[k % 4]));
                }
            await Slices.Breath;
            for (int i = 0; i < 10; i++) Wisp(false, i, new Vector3((i % 3 - 1) * 11f, -17.5f, (i + 0.5f) * Span / 10f), new Vector3(0f, 0f, 8f * (i % 3 - 1)), new Vector2(44f, 12f), 0.42f, t => Color.Lerp(t.Fog, t.Accent, 0.1f) * 1.7f, 1.12f);
            await Slices.Breath;
            for (int i = 0; i < 6; i++) Wisp(true, 0, new Vector3((i % 2 == 0 ? -1f : 1f) * 23f, -2f, (i + 0.5f) * Span / 6f), Vector3.zero, new Vector2(24f, 24f), 0.17f, t => t.Accent);
        }

        /// <summary>The way down: the trunks go through a headwall in a round culvert, and so does the lane.</summary>
        async void Headwall()
        {
            Material[] pour = { Poured(0.55f), Poured(0.8f), Poured(1f) };
            Material rubber = Finish.On(Solid(t => t.Rock * 0.3f, 0.1f, Surface.Sand, 4f), Finish.Kind.Asphalt, 0.3f, 0.5f), steel = Paint(t => t.Rock * 0.7f, 0.1f, Surface.Plate, 5f);
            await Slices.Breath;
            Transform g = Through("Headwall", pour, (a, u) => 17.4f, a => Mathf.Min(95f / Mathf.Max(0.02f, Mathf.Abs(Mathf.Cos(a))), (Mathf.Sin(a) > 0f ? 31f : 60f) / Mathf.Max(0.02f, Mathf.Abs(Mathf.Sin(a)))), 13f, 48, 0.4f);
            var c = new Sculpt();
            var s = new Sculpt();
            for (int i = 0; i < 30; i++)
            {
                await Slices.Breath;
                if (i % 10 == 9) continue;
                float a = i * Tunnel.TwoPi / 30f, r = 16.1f + 0.25f * Hash(i, 380);
                c.Tube(new[] { Around(a, r + 6f, -24f), Around(a, r + 0.4f, -15f), Around(a, r, -9f), Around(a, r, 9f), Around(a, r + 0.4f, 15f), Around(a, r + 7f, 23f) }, new[] { 0.8f, 0.8f, 0.8f, 0.8f, 0.8f, 0.8f }, 8);
            }
            await Slices.Breath;
            for (int k = -1; k <= 1; k++) s.Lathe(new[] { new Vector2(17.4f, -0.5f), new Vector2(15.1f, -0.5f), new Vector2(15.1f, 0.5f), new Vector2(17.4f, 0.5f) }, 40, new Vector3(0f, 0f, k * 7f), Quaternion.Euler(90f, 0f, 0f));
            // Buttresses, and the coping along the top.
            await Slices.Breath;
            for (int k = -3; k <= 3; k++) if (k != 0) s.Beam(new Vector3(k * 21f, -40f, -17f), new Vector3(k * 21f, 30f, -13.4f), 2.6f);
            s.Box(new Vector3(0f, 31.6f, 0f), new Vector3(190f, 1.8f, 29f));
            await Slices.Breath;
            Mesh trunk = c.Done("headwall-trunks");
            await Slices.Breath;
            Modelled.Smooth(trunk);
            Part(g, "Trunks", trunk, rubber, Vector3.zero, Vector3.zero, Vector3.one);
            await Slices.Breath;
            Part(g, "Rings", s.Done("headwall-rings"), steel, Vector3.zero, Vector3.zero, Vector3.one);
            await Slices.Breath;
            Portal(g);
        }

        /// <summary>The station's carrier mast, taller than all the rest, guyed over the end of the trench and leaning like them.</summary>
        Transform Carrier()
        {
            Transform n = Node("Carrier Mast", Vector3.zero);
            Material[] tone = Tones(3, (t, u) => Color.Lerp(t.Background * 0.6f, Color.Lerp(t.Fog, t.Rock, 0.4f), 0.15f + 0.75f * u));
            var s = new Sculpt();
            Vector3 foot = new Vector3(-13f, -40f, 0f), waist = new Vector3(-6f, 14f, 0f), neck = new Vector3(3f, 40f, 0f), head = new Vector3(14f, 53f, 0f);
            Truss(s, foot, waist, 13f, 5.5f, 9, 1.1f);
            Truss(s, waist, neck, 5.5f, 3f, 7, 0.75f);
            Truss(s, neck, head, 3f, 0.8f, 5, 0.5f);
            for (int k = 0; k < 4; k++)
            {
                Vector3 p = Vector3.Lerp(waist, neck, k / 3.4f);
                float w = 15f - 2.6f * k;
                Truss(s, p + new Vector3(-w, -1.5f - k, 0f), p, 0.6f, 2f, 5, 0.34f);
                Truss(s, p + new Vector3(w, -2.5f + k * 0.4f, 0f), p, 0.6f, 2f, 5, 0.34f);
                for (int e = -1; e <= 1; e += 2) s.Tube(new[] { p + new Vector3(e * w, -2f, 0f), p + new Vector3(e * w * 0.98f, -7f, 0f) }, new[] { 0.5f, 0.3f }, 5);
            }
            Part(n, "Mast", s.Done("carrier-mast"), tone[2], Vector3.zero, Vector3.zero, Vector3.one);
            var g = new Sculpt();
            foreach (float x in new[] { -78f, -52f, 44f, 82f }) { Slung(g, waist, new Vector3(x, -34f, 4f), 3f, 0.17f, 10, 3); Slung(g, neck, new Vector3(x * 1.15f, -34f, 6f), 4f, 0.14f, 10, 3); }
            Part(n, "Guys", g.Done("carrier-guys"), tone[1], Vector3.zero, Vector3.zero, Vector3.one);
            var h = new Sculpt();
            for (int i = 0; i < 26; i++)
            {
                float x = (i - 12.5f) * 11f + 6f * Hash(i, 390), top = 4f + 15f * Hash(i, 391) + 0.1f * Mathf.Abs(x), lean = -Mathf.Sign(x) * (5f + 4f * Hash(i, 392));
                h.Tube(new[] { new Vector3(x, -60f, 14f), new Vector3(x, top - 14f, 14f), new Vector3(x + lean * 0.4f, top - 3f, 14f), new Vector3(x + lean, top, 14f) }, new[] { 1.1f, 0.7f, 0.5f, 0.1f }, 5);
            }
            var hill = new MeshKit();
            for (int i = 0; i < 40; i++)
            {
                float x = -140f + i * 7f, a = 3f * Mathf.Sin(i * 0.7f) + 0.14f * Mathf.Abs(x), b = 3f * Mathf.Sin((i + 1) * 0.7f) + 0.14f * Mathf.Abs(x + 7f);
                hill.Quad(new Vector3(x, -90f, 12f), new Vector3(x + 7f, -90f, 12f), new Vector3(x + 7f, -16f + b, 12f), new Vector3(x, -16f + a, 12f), Vector3.back);
            }
            Part(n, "Far Masts", h.Done("trench-far-masts"), tone[0], Vector3.zero, Vector3.zero, Vector3.one);
            Part(n, "Rise", hill.Build("trench-rise"), tone[0], Vector3.zero, Vector3.zero, Vector3.one);
            dusk = Flare(n, new Vector3(0f, -6f, 16f), new Vector3(230f, 62f, 1f));
            topLamp = Flare(n, head + new Vector3(0f, 0.5f, -2f), new Vector3(9f, 9f, 1f));
            return n;
        }

        // ---------------------------------------------------------------- the fallen field

        /// <summary>A stretch of dish with panels gone: rings and sectors from inner to outer, opening along z, radius 1.</summary>
        static Mesh[] Wreck(string name, float inner, int rings, int sides, float lost, int seed)
        {
            var skin = new Sculpt();
            var rib = new Sculpt();
            Vector3 P(float r, float k) => new Vector3(Mathf.Cos(k * Tunnel.TwoPi / sides) * r, Mathf.Sin(k * Tunnel.TwoPi / sides) * r, r * r * 0.3f);
            for (int i = 0; i < rings; i++)
                for (int k = 0; k < sides; k++)
                {
                    float r0 = Mathf.Lerp(inner, 1f, i / (float)rings), r1 = Mathf.Lerp(inner, 1f, (i + 1f) / rings);
                    rib.Beam(P(r0, k) + Vector3.back * 0.012f, P(r1, k) + Vector3.back * 0.012f, 0.009f);
                    if (i % 2 == 1) rib.Beam(P(r1, k) + Vector3.back * 0.012f, P(r1, k + 1) + Vector3.back * 0.012f, 0.007f);
                    if (Hash(i * 31 + k, seed) < lost * (0.5f + i / (float)rings)) continue;
                    // Each panel has shifted a little from its neighbour.
                    Vector3 o = new Vector3(0f, 0f, 0.012f * Hash(k, i + seed));
                    float slip = Hash(k, i + seed + 9) > 0.92f ? 0.05f : 0f;
                    skin.Sheet(P(r0, k + 0.02f) + o, P(r1, k + 0.02f) + o + Vector3.forward * slip, P(r1, k + 0.98f) + o, P(r0, k + 0.98f) + o);
                }
            return new[] { skin.Done(name), rib.Done(name + " Ribs") };
        }

        static float Bed(float x, int r) => -19.5f + 30f * Mathf.Pow(Mathf.Clamp01((Mathf.Abs(x) - 14f) / 85f), 1.5f) + (Mathf.Abs(x) > 15f ? 2.6f * (Hash(r % Cuts, Mathf.RoundToInt(x) + 400) - 0.5f) : 0.8f * (Hash(r % Cuts, Mathf.RoundToInt(x) + 400) - 0.5f));

        async void Fallen()
        {
            Material[] dust = { Paint(t => t.Rock * 0.6f, 0.1f, Surface.Rock, 14f), Paint(t => t.Rock * 0.82f, 0.1f, Surface.Sand, 12f), Paint(t => Color.Lerp(t.Rock, t.Accent, 0.1f) * 0.95f, 0.1f, Surface.Sand, 12f) };
            Material steel = Paint(t => new Color(0.24f, 0.25f, 0.28f), 0.1f, Surface.Plate, 6f), rust = Paint(t => new Color(0.33f, 0.18f, 0.12f), 0.1f, Surface.Plate, 5f), pale = Paint(t => Color.Lerp(t.Rock, new Color(0.7f, 0.66f, 0.6f), 0.55f) * 0.72f, 0.1f, Surface.Plate, 9f), block = Poured(0.9f);
            // Swept ground, drifted up in long tails that all run on ahead.
            const int across = 30;
            await Slices.Breath;
            Loft("Swept Ground", Period, Cuts, r =>
            {
                var p = new Vector2[across + 1];
                for (int i = 0; i <= across; i++) { float e = i * 2f / across - 1f, x = e * (55f + 55f * Mathf.Abs(e)); p[i] = new Vector2(x, Bed(x, r)); }
                return p;
            }, dust, (r, e) => (30 + e * 5 + 2 * Mathf.RoundToInt(Mathf.Sin(r * Tunnel.TwoPi / Cuts + e))) % 3, 1f);

            // The masts lie where they fell, heads inward and on along the current. Their footings were pulled up with them.
            for (int i = 0; i < 18; i++)
            {
                await Slices.Breath;
                float side = i % 2 == 0 ? -1f : 1f, x = 25f + 22f * Hash(i, 410), len = 34f + 14f * Hash(i, 411), low = Bed(x, 0) + 3f;
                var s = new Sculpt();
                var f = new Sculpt();
                Vector3 foot = Vector3.zero, buckle = new Vector3(-side * 5f, 1.5f + 5f * Hash(i, 412), len * 0.45f), head = new Vector3(-side * (x - 17f) * 0.85f, -17f - low + 1f, len);
                Truss(s, foot, buckle, 4.4f, 3.2f, 6, 0.42f);
                Truss(s, buckle, head, 3.2f, 1.1f, 7, 0.32f);
                for (int k = 0; k < 6; k++) { Vector3 p = Vector3.Lerp(buckle, head, 0.45f + 0.1f * k); s.Beam(p + new Vector3(-2.6f, 0.6f, 1.2f), p + new Vector3(2.6f, -0.2f, 1.2f), 0.17f); }
                f.Lump(new Vector3(side * 1.5f, -1.5f, -3f), new Vector3(4.6f, 4f, 2.4f), Quaternion.Euler(18f, 0f, side * 14f), 0.12f, 9, 6);
                Stand(new Vector3(side * x, low, (i + 0.5f) * Span / 18f), Quaternion.identity, (s.Done("Fallen Mast"), i % 3 == 0 ? steel : rust), (f.Done("Torn Footing"), block));
            }
            // A few are still half up, snapped, held by their own wires.
            for (int i = 0; i < 8; i++)
            {
                await Slices.Breath;
                float side = i % 2 == 0 ? 1f : -1f, x = 34f + 12f * Hash(i, 420), tall = 17f + 12f * Hash(i, 421);
                var s = new Sculpt();
                Vector3 snap = new Vector3(-side * 3f, tall, 2f), down = new Vector3(-side * 9f, tall * 0.35f, 17f);
                Truss(s, Vector3.zero, snap, 5f, 3f, 7, 0.45f);
                Truss(s, snap, down, 3f, 1.6f, 5, 0.34f);
                Slung(s, snap, new Vector3(side * 14f, 0f, -12f), 1.2f, 0.12f, 6, 3);
                Slung(s, snap, new Vector3(-side * 12f, -4f, -9f), 3f, 0.12f, 6, 3);
                Stand(new Vector3(side * x, Bed(x, 0) - 0.5f, (i + 0.3f) * Span / 8f), Quaternion.identity, (s.Done("Snapped Mast"), i % 2 == 0 ? rust : steel));
            }
            // Dishes, off their stands and half drifted over.
            for (int i = 0; i < 9; i++)
            {
                await Slices.Breath;
                float side = i % 2 == 0 ? -1f : 1f, r = 7f + 6f * Hash(i, 430), x = 22f + r + 9f * Hash(i, 431);
                Mesh[] w = Wreck("Fallen Dish", 0.08f, 5, 18, 0.16f, 440 + i);
                Item it = Stand(new Vector3(side * x, Bed(x, 0) + r * 0.35f, (i + 0.75f) * Span / 9f), Quaternion.Euler(-35f - 40f * Hash(i, 432), side * (150f + 40f * Hash(i, 433)), 0f), (w[0], pale), (w[1], steel));
                foreach (Transform c in it.T) c.localScale = Vector3.one * r;
            }
            // Wire and splinters, all combed one way; and what is loose is still drifting on past.
            Transform litter = Node("Combed Wire", Vector3.zero);
            var wire = new Sculpt();
            for (int i = 0; i < 70; i++)
            {
                await Slices.Breath;
                float x = (Hash(i, 450) - 0.5f) * 90f, z = Hash(i, 451) * Period, len = 4f + 9f * Hash(i, 452), y = Bed(x, 0) + 1.3f;
                wire.Tube(new[] { new Vector3(x, y - 1.2f, z), new Vector3(x - Mathf.Sign(x) * 0.5f, y + 1.2f * Hash(i, 453), z + len * 0.5f), new Vector3(x - Mathf.Sign(x) * 1.6f, y - 0.6f, z + len) }, new[] { 0.14f, 0.1f, 0.04f }, 4);
            }
            await Slices.Breath;
            Part(litter, "Wire", wire.Done("combed-wire"), steel, Vector3.zero, Vector3.zero, Vector3.one);
            await Slices.Breath;
            Strew(litter, Period);
            Transform loose = Node("Drawn Filings", Vector3.zero);
            var chaff = new Sculpt();
            for (int i = 0; i < 90; i++)
            {
                await Slices.Breath;
                float a = Hash(i, 460) * Tunnel.TwoPi, r = 16f + 26f * Hash(i, 461);
                Vector3 p = Around(a, r, Hash(i, 462) * Period);
                if (p.y < -14f) p.y = -14f;
                chaff.Tube(new[] { p, p + new Vector3(0f, 0f, 0.7f + 1.2f * Hash(i, 463)) }, new[] { 0.07f, 0f }, 3);
            }
            await Slices.Breath;
            Part(loose, "Filings", chaff.Done("filings"), Shine(t => Color.Lerp(t.Fog, t.Accent, 0.4f) * 1.3f), Vector3.zero, Vector3.zero, Vector3.one);
            await Slices.Breath;
            Strew(loose, Period, -14f);
            await Slices.Breath;
            for (int i = 0; i < 9; i++) Wisp(false, i, new Vector3((i % 2 == 0 ? -1f : 1f) * (14f + 16f * Hash(i, 470)), -15f + 4f * Hash(i, 471), (i + 0.5f) * Span / 9f), Vector3.zero, new Vector2(52f, 11f), 0.36f, t => Color.Lerp(t.Fog, t.Rock, 0.5f) * 1.6f, 0.75f);
        }

        /// <summary>The way out of the trench: a dish that came down across it, with the hole in it that something went through.</summary>
        async void Torn()
        {
            Material[] earth = { Paint(t => t.Rock * 0.5f, 0.1f, Surface.Rock, 12f), Paint(t => t.Rock * 0.72f, 0.1f, Surface.Rock, 12f), Paint(t => t.Rock * 0.9f, 0.1f, Surface.Sand, 12f) };
            Material pale = Paint(t => Color.Lerp(t.Rock, new Color(0.7f, 0.68f, 0.64f), 0.5f) * 0.75f, 0.1f, Surface.Plate, 9f), steel = Paint(t => new Color(0.2f, 0.2f, 0.22f), 0.1f, Surface.Plate, 5f);
            // The spoil it ploughed up as it fell: a bank to either side, high enough to close the way.
            await Slices.Breath;
            Transform g = Through("Ploughed Bank", earth, (a, u) => 15.6f + 2.2f * Hash(Mathf.RoundToInt(a * 8f), 480) + (Mathf.Sin(a) > 0.2f ? 2f : 0f), a =>
            {
                float s = Mathf.Sin(a), side = 95f / Mathf.Max(0.02f, Mathf.Abs(Mathf.Cos(a)));
                return Mathf.Min(side, (s > 0f ? 22f + 4f * Hash(Mathf.RoundToInt(a * 8f), 481) : 45f) / Mathf.Max(0.02f, Mathf.Abs(s)));
            }, 11f, 48, 3.6f);
            const float size = 47f;
            Mesh[] w = Wreck("Torn Dish", 0.335f, 7, 40, 0.1f, 490);
            await Slices.Breath;
            for (int k = -1; k <= 1; k += 2)
                for (int i = 0; i < 2; i++)
                {
                    if (k > 0 && i == 0) continue;
                    Transform p = Part(g, "Torn Dish", w[i], i == 0 ? pale : steel, new Vector3(0f, 0f, k * 13.5f - size * 0.035f), new Vector3(0f, k > 0 ? 180f : 0f, 0f), Vector3.one * size);
                    if (k > 0) p.localScale = new Vector3(size * 0.95f, size * 0.95f, size * 0.5f);
                }
            var s2 = new Sculpt();
            for (int i = 0; i < 24; i++)
            {
                await Slices.Breath;
                // The panels round the hole are folded back the way it went.
                float a = (i + 0.5f) * Tunnel.TwoPi / 24f, d = 0.09f, r = 15.6f, end = 14.6f + 1.4f * Hash(i, 500), z = -11.5f;
                s2.Sheet(Around(a - d, r + 0.9f, z - 1f), Around(a + d, r + 0.9f, z - 1f), Around(a + d * 0.5f, end, z + 3f + 3f * Hash(i, 501)), Around(a - d * 0.7f, end, z + 4f));
            }
            await Slices.Breath;
            Part(g, "Folded Panels", s2.Done("folded-panels"), pale, Vector3.zero, Vector3.zero, Vector3.one);
            await Slices.Breath;
            Portal(g);
        }

        /// <summary>The great dish itself, lying on its rim at the end of the field, with its one lamp still lit.</summary>
        Transform GreatDish()
        {
            Transform n = Node("The Fallen Dish", Vector3.zero);
            Material[] tone = Tones(6, (t, u) => Color.Lerp(t.Background, Color.Lerp(Color.Lerp(t.Rock, Color.white, 0.35f), t.Accent, 0.2f), 0.08f + 0.55f * u));
            Material[] dark = Tones(3, (t, u) => Color.Lerp(t.Background * 0.8f, t.Fog, 0.2f + 0.6f * u));
            Transform b = new GameObject("Bowl").transform;
            b.SetParent(n, false);
            b.localPosition = new Vector3(7f, 7f, 0f);
            b.localRotation = Quaternion.Euler(-24f, 158f, 13f);
            b.localScale = Vector3.one * 37f;
            Mesh[] w = Wreck("Great Dish", 0.03f, 9, 44, 0.07f, 510);
            Modelled.Relief(b, "Great Dish", w[0], tone, new Vector3(0.4f, 0.75f, 0.6f));
            Part(b, "Ribs", w[1], dark[1], Vector3.zero, Vector3.zero, Vector3.one);
            var s = new Sculpt();
            for (int k = 0; k < 3; k++) s.Beam(Around(k * 2.09f + 0.6f, 0.82f, 0.21f), k == 1 ? Around(2.6f, 0.4f, 0.55f) : new Vector3(0.05f, -0.06f, 0.74f), 0.022f);
            s.Box(new Vector3(0.05f, -0.06f, 0.76f), new Vector3(0.13f, 0.13f, 0.1f), Quaternion.Euler(20f, 10f, 0f));
            Part(b, "Struts", s.Done("great-struts"), dark[0], Vector3.zero, Vector3.zero, Vector3.one);
            heart = Distant(t => t.Accent * 1.6f);
            Part(b, "Lamp", new Sculpt().Lump(new Vector3(0.05f, -0.06f, 0.83f), Vector3.one * 0.022f, Quaternion.identity, 0f).Done("great-lamp"), heart, Vector3.zero, Vector3.zero, Vector3.one);
            ember = Flare(b, new Vector3(0.05f, -0.06f, 0.86f), new Vector3(0.42f, 0.42f, 1f));
            ember.transform.rotation = Quaternion.identity;
            var hill = new MeshKit();
            for (int i = 0; i < 44; i++)
            {
                float Top(int k) { float x0 = -154f + k * 7f; return -22f + 0.13f * Mathf.Abs(x0) + 2.5f * Mathf.Sin(k * 0.9f) + 4f * Mathf.Exp(-(x0 - 7f) * (x0 - 7f) / 900f); }
                float x = -154f + i * 7f;
                hill.Quad(new Vector3(x, -95f, -9f), new Vector3(x + 7f, -95f, -9f), new Vector3(x + 7f, Top(i + 1), -9f), new Vector3(x, Top(i), -9f), Vector3.back);
            }
            Part(n, "Drift", hill.Build("dish-drift"), dark[2], Vector3.zero, Vector3.zero, Vector3.one);
            var h = new Sculpt();
            for (int i = 0; i < 18; i++)
            {
                float x = (i - 8.5f) * 15f + 6f * Hash(i, 520), len = 14f + 12f * Hash(i, 521);
                Truss(h, new Vector3(x, -14f, 10f), new Vector3(x - Mathf.Sign(x) * len, -10f + 12f * Hash(i, 522), 10f), 2.6f, 0.8f, 6, 0.4f);
            }
            Part(n, "Far Fallen", h.Done("far-fallen"), dark[1], Vector3.zero, Vector3.zero, Vector3.one);
            gyre = Flare(n, new Vector3(-10f, 6f, 26f), new Vector3(240f, 90f, 1f), 6f);
            return n;
        }
    }
}
