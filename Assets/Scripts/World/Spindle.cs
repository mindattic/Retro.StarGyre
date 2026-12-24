using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Inside the works the galaxy turns on (RSG-T123): the lane runs down the middle of a brass coil hundreds of miles long,
    /// a star chart engraved in it, with a second coil turning the other way outside. Steel balls the size of moons roll
    /// round the coil's groove, planet gears ride in the gaps between its turns, and far ahead the mainspring winds
    /// itself one notch tighter with every tick.
    /// </summary>
    public sealed class Spindle : Winding
    {
        protected override Surface StoneIs => Surface.Plate;
        protected override float StoneTile => 9f;

        const float Pitch = 36f, Turns = 3f, Hand = 1f;
        Length coil;
        float wound;                 // how far the coil has gone past, all told
        readonly List<Item> balls = new List<Item>(), gears = new List<Item>();
        readonly List<Transform> wheels = new List<Transform>();
        Transform spring;

        protected override void Raise()
        {
            Material steel = Solid(t => Color.Lerp(t.Rock, new Color(0.62f, 0.66f, 0.74f), 0.6f), 0.12f, Surface.Plate, 9f), chart = Shine(t => t.Accent * 1.15f), etched = Shine(t => Color.Lerp(t.Rock, t.Accent, 0.55f) * 0.7f);
            // The coil: a channel open toward the lane, so the balls have somewhere to run. Lips pale, bed dark.
            const float w = 6f;
            var body = new[] { new Vector2(23.6f, -w + 1.4f), new Vector2(23.6f, w - 1.4f), new Vector2(26.5f, w), new Vector2(26.5f, -w) };
            coil = Lay("Coil Bed", Coil(Reversed(body), Pitch, Hand, 30, Span + Pitch * Turns), Stone[1], Pitch * Turns, 13f);
            for (int s = -1; s <= 1; s += 2)
            {
                float a = s * (w - 0.8f), b = s * 0.8f;
                Lay("Coil Lip", Coil(new[] { new Vector2(20f, a - 0.8f), new Vector2(26.6f, a - 0.8f), new Vector2(26.6f, a + 0.8f), new Vector2(20f, a + 0.8f) }, Pitch, Hand, 30, Span + Pitch * Turns), Stone[3], Pitch * Turns, 13f);
                Lay("Coil Line", Coil(new[] { new Vector2(19.9f, a - 0.13f), new Vector2(20.2f, a - 0.13f), new Vector2(20.2f, a + 0.13f), new Vector2(19.9f, a + 0.13f) }, Pitch, Hand, 30, Span + Pitch * Turns), chart, Pitch * Turns, 13f);
                Lay("Coil Rule", Coil(new[] { new Vector2(23.4f, b * 3.6f - 0.1f), new Vector2(23.7f, b * 3.6f - 0.1f), new Vector2(23.7f, b * 3.6f + 0.1f), new Vector2(23.4f, b * 3.6f + 0.1f) }, Pitch, Hand, 30, Span + Pitch * Turns), etched, Pitch * Turns, 13f);
            }
            Chart(chart, etched);

            // The outer coil, darker, turning the other way.
            const float wide = 72f;
            Lay("Outer Coil", Coil(new[] { new Vector2(42f, -9f), new Vector2(46f, -9f), new Vector2(46f, 9f), new Vector2(42f, 9f) }, wide, -Hand, 30, Span + wide), Stone[0], wide, 20f);
            for (int s = -1; s <= 1; s += 2)
                Lay("Outer Edge", Coil(new[] { new Vector2(41f, s * 9f - 0.9f), new Vector2(46f, s * 9f - 0.9f), new Vector2(46f, s * 9f + 0.9f), new Vector2(41f, s * 9f + 0.9f) }, wide, -Hand, 30, Span + wide), Stone[2], wide, 20f);

            // Three splined shafts run the whole length between the coils, turning.
            for (int n = 0; n < 3; n++)
            {
                Vector2 at = Around(n * Tunnel.TwoPi / 3f + 0.5f, 34f, 0f);
                Loft("Shaft", 55f, 11, r =>
                {
                    var p = new Vector2[13];
                    for (int i = 0; i < p.Length; i++)
                    {
                        float a = (i / 12f + r / 11f / 6f) * Tunnel.TwoPi;
                        p[i] = at + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (i % 2 == 0 ? 3.6f : 2.6f);
                    }
                    return p;
                }, new[] { steel, Stone[2] }, (r, e) => e / 2 % 2, -1f, 24f);
            }

            for (int i = 0; i < 7; i++)
            {
                Transform b = Node("Ball", Vector3.zero);
                Lump(b, steel, Vector3.zero, Vector3.one * 5f, 0, 0f, 2);
                // Bearings with a brass plug either side, so you can see them roll.
                for (int s = -1; s <= 1; s += 2) Part(b, "Plug", MeshKit.Prism(8, 1.5f, 0.6f), Stone[3], new Vector3(0f, 0f, s * 4.75f), new Vector3(s > 0 ? 180f : 0f, 0f, 0f), Vector3.one);
                Weld(b);
                balls.Add(Stream(b, new Vector3(0f, 0f, Back + (i + 0.5f) * Span / 7f), default, 1.18f));
            }
            Mesh[] cut = { Gear(14, 0.14f), Gear(20, 0.12f) };
            for (int i = 0; i < 8; i++)
            {
                Transform g = Node("Planet", Vector3.zero);
                float r = i % 2 == 0 ? 7.6f : 5.6f;
                Transform wheel = Joint(g, Vector3.zero);
                Part(wheel, "Wheel", cut[i % 2], Stone[2 + i % 2], Vector3.zero, Vector3.zero, new Vector3(r, r, r));
                for (int k = 0; k < 5; k++)
                {
                    float a = k * Tunnel.TwoPi / 5f;
                    Part(wheel, "Window", MeshKit.Prism(6, 1f, 0.1f), Stone[0], Around(a, r * 0.5f, -r * 0.1f), Vector3.zero, new Vector3(r * 0.17f, r * 0.17f, 1f));
                }
                Part(wheel, "Hub", MeshKit.Prism(8, 0.24f, 0.4f), steel, Vector3.zero, Vector3.zero, Vector3.one * r);
                Part(wheel, "Jewel", MeshKit.Octa(1f, 1f, 0.6f), chart, new Vector3(0f, 0f, -r * 0.24f), Vector3.zero, Vector3.one * r * 0.13f);
                Weld(wheel);
                wheels.Add(wheel);
                gears.Add(Stream(g, new Vector3(r, 0f, Back + (i + 0.2f) * Span / 8f)));
            }
            Mainspring();
        }

        static Vector2[] Reversed(Vector2[] p) { System.Array.Reverse(p); return p; }

        /// <summary>Stars and the lines between them, cut into the bed of the coil and lit.</summary>
        void Chart(Material star, Material line)
        {
            Transform c = Node("Chart", Vector3.zero);
            Vector3 was = Vector3.zero;
            const int n = 90;
            for (int i = 0; i <= n; i++)
            {
                float turn = (i % n) / (float)n * Turns + (i == n ? Turns : 0f), a = turn * Tunnel.TwoPi * Hand, off = (Hash(i % n, 5) - 0.5f) * 5.4f;
                Vector3 p = Around(a, 23.3f, turn * Pitch + off);
                if (i % 7 != 0) Beam(c, line, was, p, 0.12f, 0.12f);
                float s = Hash(i % n, 9) < 0.2f ? 0.75f : 0.3f;
                if (i < n) Part(c, "Star", MeshKit.Octa(1f, 1f, 1f), star, p, new Vector3(0f, 0f, a * Mathf.Rad2Deg), new Vector3(0.2f, s, s));
                was = p;
            }
            Strew(c, Pitch * Turns, 13f);
        }

        void Mainspring()
        {
            Material brass = Distant(t => Color.Lerp(t.Fog, t.Rock, 0.85f)), edge = Distant(t => t.Accent * 1.05f), dark = Distant(t => Color.Lerp(t.Fog, t.Background, 0.4f));
            spring = Node("Mainspring", Vector3.zero);
            var strip = new MeshKit();
            var rim = new MeshKit();
            const int n = 200;
            for (int i = 0; i < n; i++)
            {
                float u0 = i / (float)n, u1 = (i + 1f) / n;
                Ribbon(strip, u0, u1, 0f, 1.7f, 0f);
                Ribbon(rim, u0, u1, 1.7f, 0.35f, -0.4f);
            }
            MeshKit.Make("Strip", strip.Build("mainspring"), brass, spring);
            MeshKit.Make("Edge", rim.Build("mainspring edge"), edge, spring);
            Part(spring, "Arbor", Gear(10, 0.1f), dark, new Vector3(0f, 0f, 0.4f), Vector3.zero, Vector3.one * 4.4f);
            Part(spring, "Jewel", MeshKit.Star(6, 1f, 0.5f, 0.1f), edge, new Vector3(0f, 0f, -0.6f), Vector3.zero, Vector3.one * 2f);

            void Ribbon(MeshKit k, float u0, float u1, float inset, float thick, float z)
            {
                // Runs to a point at both ends.
                Vector3 A(float u, float t) => Around(u * Tunnel.TwoPi * 5.5f, 5f + 27f * Mathf.Pow(u, 1.25f) + inset + t * Mathf.Min(1f, 9f * Mathf.Min(u, 1f - u)), z);
                k.Quad(A(u0, 0f), A(u0, thick), A(u1, thick), A(u1, 0f), Vector3.back);
            }
        }

        protected override void Live(float dt, float speed)
        {
            wound = coil.Off;
            foreach (Item b in balls)
            {
                float a = At(b.Pos.z);
                Place(b, a, 18.6f, b.Pos.z);
                b.T.localRotation = Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg) * Quaternion.Euler(0f, 0f, -a * Mathf.Rad2Deg * 3.4f) * Quaternion.Euler(24f, 0f, 0f);
            }
            for (int i = 0; i < gears.Count; i++)
            {
                Item g = gears[i];
                // Half a turn away from the coil, which is the middle of the gap.
                float r = i % 2 == 0 ? 7.6f : 5.6f, a = At(g.Pos.z) + Mathf.PI;
                Place(g, a, Clear + 1.5f + r, g.Pos.z);
                g.T.localRotation = Quaternion.LookRotation(Heading(g.Pos.z));
                wheels[i].localRotation = Quaternion.Euler(0f, 0f, (i % 2 == 0 ? 1f : -1f) * Clock * 420f / r);
            }
            Horizon(spring, FarOff);
            spring.localPosition += new Vector3(0f, 9f, 0f);
            // One notch a tick, with the overshoot of a real escapement.
            float beat = Clock * 1.6f, notch = Mathf.Floor(beat), k = Mathf.Clamp01((beat - notch) * 5f);
            float over = k < 1f ? Mathf.Sin(k * Mathf.PI) * 0.35f : 0f;
            spring.localRotation = Quaternion.Euler(0f, 0f, (notch + k + over) * 15f);
            spring.localScale = Vector3.one * (1f - 0.02f * over);
        }

        /// <summary>The angle the coil has got to at depth z.</summary>
        float At(float z) => (z + wound - Back) / Pitch * Tunnel.TwoPi * Hand;

        void Place(Item it, float a, float r, float z) => it.T.localPosition = Around(a, r, z) + Rail.Bend(z);
    }
}
