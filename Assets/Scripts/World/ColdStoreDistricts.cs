using System;
using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// The three halls of stage 54 (RSG-T253). The Racks run in order to a round vault door standing ajar. Past its lock is the
    /// Drowned Hall, where the reservoir burst and froze as it came: swells of ice have rolled over the racks and pushed them
    /// off their feet, cells lie in it where they floated, and the emergency beacons still turn over along its edge. The way
    /// on is a bulkhead torn open from the other side, and beyond it the Drum of Cell Nine: rings of frames with their restraint
    /// arms hanging open, its glass standing in the walls, and power still running down the great conduits toward it.
    /// </summary>
    public sealed partial class ColdStore
    {
        District[] Course() => Settle(
            new District { Name = "The Racks", From = 0f, Build = Racks, Mark = VaultDoor, Closed = true },
            new District
            {
                Name = "The Drowned Hall", From = 0.3f, Gate = Lock, Build = Drowned, Mark = Reservoir, Closed = true,
                Look = t =>
                {
                    t.Rock = Color.Lerp(t.Rock, new Color(0.5f, 0.78f, 0.84f), 0.6f);
                    t.Accent = new Color(1f, 0.5f, 0.14f);
                    t.Fog = new Color(0.03f, 0.088f, 0.105f);
                    t.Background = new Color(0.012f, 0.038f, 0.048f);
                    t.FogStart = 24f; t.FogEnd = 140f;
                },
                Air = new Surrounds.Place { Banks = 24, Thick = 0.24f, Size = 20f, From = 205f, To = 335f, Tint = 0f, Pale = 0.35f }
            },
            new District
            {
                Name = "The Drum", From = 0.62f, Gate = Breach, Build = Drum, Mark = CellNine, Closed = true,
                Look = t =>
                {
                    t.Rock = Color.Lerp(t.Rock, new Color(0.42f, 0.4f, 0.52f), 0.7f);
                    t.Fog = Color.Lerp(t.Fog, new Color(0.055f, 0.026f, 0.085f), 0.85f);
                    t.Background = new Color(0.022f, 0.012f, 0.036f);
                    t.FogStart = 26f; t.FogEnd = 152f;
                },
                Air = new Surrounds.Place { Banks = 14, Thick = 0.18f, Size = 20f, From = 205f, To = 335f, Tint = 0.3f }
            });

        Material[] Stuff(int bank) => new[] { frame[bank], steel, dark, rime };

        void Bored(Transform on, string name, Mesh[] m)
        {
            Material[] with = Stuff(0);
            for (int i = 0; i < m.Length; i++) if (m[i] != null) Part(on, name, m[i], with[i], Vector3.zero, Vector3.zero, Vector3.one);
        }

        static void Smooth(Length[] pieces)
        {
            var made = new Mesh[pieces.Length];
            for (int i = 0; i < made.Length; i++) made[i] = pieces[i].Mesh;
            Modelling.Smooth(made);
        }

        static Vector3 Ring(float a, float r, float z) => new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, z);

        Material[] Tones(int n, float from, float to)
        {
            var m = new Material[n];
            for (int i = 0; i < n; i++) { float how = Mathf.Lerp(from, to, i / (n - 1f)); m[i] = Distant(t => Color.Lerp(t.Fog * 0.55f, t.Rock, how)); }
            return m;
        }

        // ---------------------------------------------------------------- the vault door, far off and then close to

        /// <summary>The landmark of the Racks: a round door as tall as the hall, its bolts drawn, standing a hand's breadth open on a cold light.</summary>
        Transform VaultDoor()
        {
            Transform end = Node("The Vault Door", Vector3.zero);
            end.localScale = Vector3.one * 0.52f;       // it has to stand inside what can be seen of the hall's far end
            Material[] tone = Tones(6, 0.03f, 0.5f);
            Material lit = Distant(t => Color.Lerp(t.Rock, new Color(0.7f, 1f, 1f), 0.5f) * 1.5f), pale = Distant(t => Color.Lerp(t.Rock, Color.white, 0.2f) * 0.55f);
            const int around = 56;
            Sculpt leaf = new Sculpt(), wall = new Sculpt();
            MeshKit light = new MeshKit();
            void Band(Sculpt on, float cx, float r0, float r1, float z0, float z1)
            {
                for (int i = 0; i < around; i++)
                {
                    float a = i * Tunnel.TwoPi / around, b = (i + 1) * Tunnel.TwoPi / around, m = (a + b) * 0.5f;
                    var at = new Vector3(cx, 0f, 0f);
                    Vector3 way = r0 == r1 ? Ring(m, z1 > z0 ? 1f : -1f, 0f) : Vector3.back + Ring(m, (z1 - z0) / Mathf.Max(0.1f, r1 - r0), 0f);
                    on.Face(at + Ring(a, r0, z0), at + Ring(b, r0, z0), at + Ring(b, r1, z1), at + Ring(a, r1, z1), way);
                }
            }
            // The leaf, in steps like a stopper, a little to the left of the seat it came out of.
            const float to = -3.2f;
            float[] r = { 3f, 8f, 9f, 17f, 18.4f, 24.5f, 26f }, z = { -7f, -7f, -5.6f, -5.6f, -3.6f, -3.6f, -1.5f };
            for (int i = 0; i + 1 < r.Length; i++) Band(leaf, to, r[i], r[i + 1], z[i], z[i + 1]);
            // Its wheel, spokes and the bolts drawn back round the edge.
            for (int i = 0; i < 6; i++)
            {
                float a = i * Tunnel.TwoPi / 6f + 0.2f;
                leaf.Beam(new Vector3(to, 0f, -8.4f), new Vector3(to, 0f, -8.4f) + Ring(a, 6.8f, 0f), 0.8f);
                for (int k = 0; k < 5; k++) leaf.Beam(new Vector3(to, 0f, -8.6f) + Ring(a + k * Tunnel.TwoPi / 30f, 6.8f, 0f), new Vector3(to, 0f, -8.6f) + Ring(a + (k + 1) * Tunnel.TwoPi / 30f, 6.8f, 0f), 0.9f);
            }
            leaf.Lump(new Vector3(to, 0f, -8.4f), new Vector3(2.6f, 2.6f, 1.4f), Quaternion.identity, 0f, 16, 8);
            for (int i = 0; i < 14; i++)
            {
                float a = (i + 0.5f) * Tunnel.TwoPi / 14f;
                Quaternion q = Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg);
                leaf.Box(new Vector3(to, 0f, -5.4f) + Ring(a, 20.6f, 0f), new Vector3(7f, 1.7f, 1.8f), q).Box(new Vector3(to, 0f, -4.8f) + Ring(a, 21.8f, 0f), new Vector3(1.4f, 3.6f, 2.6f), q);
                leaf.Beam(new Vector3(to, 0f, -6.4f) + Ring(a, 9.4f, 0f), new Vector3(to, 0f, -6.4f) + Ring(a, 17f, 0f), 0.7f);
            }
            // The seat, the wall round it in buttresses, and the hinge.
            Band(wall, 0f, 27.4f, 31f, -1f, -4f);
            Band(wall, 0f, 31f, 33f, -4f, -4f);
            Band(wall, 0f, 33f, 36f, -4f, 0.5f);
            Band(wall, 0f, 36f, 96f, 0.5f, 0.5f);
            for (int s = -1; s <= 1; s += 2)
                for (int i = 0; i < 5; i++) wall.Box(new Vector3(s * (39f + i * 9f), 0f, -1.5f), new Vector3(2.4f, 120f, 4f)).Box(new Vector3(s * (43f + i * 9f), 26f - i * 3f, -0.8f), new Vector3(7f, 1.2f, 2f)).Box(new Vector3(s * (43f + i * 9f), -11f - i * 2f, -0.8f), new Vector3(7f, 1.2f, 2f));
            for (int i = -1; i <= 1; i += 2) wall.Box(new Vector3(-31f, i * 11f, -6f), new Vector3(13f, 5f, 5f)).Tube(new[] { new Vector3(-36f, i * 11f - 4.4f, -8f), new Vector3(-36f, i * 11f + 4.4f, -8f) }, new[] { 2.7f, 2.7f }, 14);
            // The light through the crack, a crescent.
            for (int i = 0; i < around; i++)
            {
                float a = i * Tunnel.TwoPi / around, b = (i + 1) * Tunnel.TwoPi / around;
                light.Quad(Ring(a, 25f, 1.5f), Ring(b, 25f, 1.5f), Ring(b, 27.6f, 1.5f), Ring(a, 27.6f, 1.5f), Vector3.back);
            }
            var sun = new Vector3(-0.4f, 0.55f, -0.62f);
            Modelling.Relief(end, wall.Done("vault wall"), new[] { tone[0], tone[1], tone[2], tone[3] }, sun, 0.12f);
            MeshKit.Child(end, "Crack", light.Build("vault light"), lit, Vector3.zero, Vector3.zero);
            Modelling.Relief(end, leaf.Done("vault leaf"), tone, sun, 0.04f);
            var number = new Sculpt();
            Digits(number, 54, new Vector3(to, -13f, -5.9f), Vector3.right, Vector3.up, 5f);
            MeshKit.Child(end, "Number", number.Done("vault number"), pale, Vector3.zero, Vector3.zero);
            var spill = new Veil(Making, end);
            veils.Add(spill);
            spill.Glow(new Vector3(25f, 0f, -6f), new Vector3(26f, 62f, 1f), t => Color.Lerp(t.Rock, new Color(0.6f, 1f, 1f), 0.5f) * 0.26f);
            return end;
        }

        /// <summary>The lock behind the door: a ring of steel as thick as a house, its bolt holes round it, frost over its works.</summary>
        void Lock()
        {
            Transform g = Node("The Lock", Vector3.zero);
            // Stepped as the leaf is, so the hole narrows by ledges.
            Bored(g, "Lock Ring", Bore((a, u) => u < 0.2f ? 19.5f : u < 0.45f ? 17.4f : 15.2f, a => 92f, -11f, 13f, 48, 0f, 4, (a, r, face) =>
                face == 0 ? 1 : r < 24f ? 1 : ((int)(a * 7.64f) % 6 == 0 ? 0 : r > 40f && (int)(r * 0.12f) % 2 == 0 ? 0 : 2)));
            var b = new Bay();
            for (int i = 0; i < 14; i++)
            {
                float a = (i + 0.5f) * Tunnel.TwoPi / 14f;
                Quaternion q = Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg);
                b.Frame.Box(Ring(a, 24.5f, -12f), new Vector3(5f, 3.4f, 2.6f), q);
                b.Dark.Box(Ring(a, 21.6f, -12.2f), new Vector3(1.4f, 1.9f, 2.4f), q);
                b.Steel.Tube(new[] { Ring(a, 28f, -12.6f), Ring(a, 35f, -12.6f) }, new[] { 0.8f, 0.8f }, 8);
                b.Rime.Lump(Ring(a + 0.12f, 20.4f, -11.2f), new Vector3(1.8f, 0.8f, 0.7f), q * Quaternion.Euler(0f, 0f, 90f), 0.25f, 8, 4);
                if (i % 2 == 0) b.Lamp.Box(Ring(a + 0.22f, 21.4f, -11.6f), new Vector3(0.5f, 1.8f, 0.4f), q);
            }
            for (int i = 0; i < 9; i++)
            {
                // Ice has come through the seal from the far side and hangs in the ring.
                float a = Mathf.Lerp(20f, 160f, i / 8f) * Mathf.Deg2Rad, size = 1.4f + 2.8f * Mathf.Abs(Mathf.Cos(a));
                Vector3 p = Ring(a, 20.2f, -10f);
                b.Rime.Tube(new[] { p + Vector3.up * 0.5f, p + Vector3.down * size * 0.5f, p + Vector3.down * size }, new[] { 0.55f, 0.3f, 0f }, 7);
            }
            Dressed("Lock Works", b.Done("lock"), 0).SetParent(g, false);
            Portal(g);
        }

        // ---------------------------------------------------------------- the Drowned Hall

        const float Swell = Span * 0.5f;
        static readonly float[] Bared = { 17f, 53f, 92f };       // where the ice stands back and a rack shows
        static float Bare(float z, float side)
        {
            float most = 0f;
            foreach (float at in Bared)
            {
                float d = Mathf.Repeat(z - at - (side > 0f ? 0f : 18f) + Swell * 0.5f, Swell) - Swell * 0.5f;
                most = Mathf.Max(most, Mathf.Exp(-d * d / 90f));
            }
            return most;
        }
        readonly List<(Item It, MeshRenderer R, float Late)> beacons = new List<(Item, MeshRenderer, float)>();

        void Drowned()
        {
            Stock();
            Material floor = Solid(t => Color.Lerp(t.Rock, t.Fog, 0.42f) * 0.4f, 0.3f, Surface.Ice, 60f), blue = Solid(t => Color.Lerp(t.Rock, t.Fog, 0.3f) * 0.42f, 0.3f, Surface.Ice, 60f), pale = Solid(t => Color.Lerp(t.Rock, Color.white, 0.25f) * 0.42f, 0.3f, Surface.Ice, 60f);
            Material[] ice = { floor, blue };
            const int rows = 60, n = 17;
            for (int s = -1; s <= 1; s += 2)
            {
                float side = s;
                // One wave on another as it came down the hall and set: thick at the foot, curling at each crest, thin toward the roof.
                var cut = new Vector2[rows][];
                for (int r = 0; r < rows; r++)
                {
                    float z = r * Swell / rows, u = z / Swell * Tunnel.TwoPi, bare = Bare(z, side);
                    var o = new Vector2[n];
                    for (int i = 0; i < n; i++)
                    {
                        float v = i / (n - 1f), y = Mathf.Lerp(-20.4f, 27f, Mathf.Max(0f, (v - 0.22f) / 0.78f));
                        float x = v < 0.22f ? Mathf.Lerp(0f, 15.5f, v / 0.22f) : 16.6f + 4.6f * v * v + 1.9f * Mathf.Sin(y * 0.42f + 1.5f * Mathf.Sin(u + side) + side) - 1.3f * Mathf.Abs(Mathf.Sin(u * 7f + 1.6f * Mathf.Sin(y * 0.16f) + side * 2f)) + 9.5f * bare * Ease(-19f, -9f, y);
                        if (v < 0.22f) y = -18.9f + 0.55f * Mathf.Sin(u * 5f + i * 1.6f) + 0.35f * Mathf.Sin(u * 11f - i);
                        var p = new Vector2(x, y);
                        float m = p.magnitude;
                        if (m < 14.6f) p *= 14.6f / m;
                        o[i] = new Vector2(side * p.x, p.y);
                    }
                    cut[r] = o;
                }
                // The floor is one sheet of ice and the wall another. What breaks them up is where they have cracked.
                Smooth(Loft("Frozen Flood", Swell, rows, r => cut[r], ice, (r, e) => e < 4 ? 0 : 1, side));
                Cracks(cut, s);
            }
            Vault();
            var rack = new[] { Rack(3), Rack(4) };
            for (int c = 0; c < 2; c++)
                for (int k = 0; k < Bared.Length; k++)
                    for (int s = 0; s < 2; s++)
                    {
                        // A rack the flood shouldered off its feet: farther back at the bottom, leaning over the hall.
                        Transform t = Node("Leaning Rack", Vector3.zero), b = Dressed("Leaning Rack", rack[(k + s) % 2], k * 2 + s);
                        b.SetParent(t, false);
                        b.localPosition = new Vector3(8.5f, 1f, 0f);
                        b.localRotation = Quaternion.Euler(3f * (k - 1), 0f, 7f);
                        t.localRotation = Quaternion.Euler(0f, s * 180f, 0f);
                        Aim(Stream(t, new Vector3(0f, 0f, Back + c * Swell + Bared[k] + s * 18f)));
                    }
            for (int i = 0; i < 9; i++) FrozenPost(i, pale, blue);
            for (int i = 0; i < 12; i++) Afloat(i, blue);
            for (int i = 0; i < 8; i++) HungIce(i, pale);
            Material beam = Look.Halo(Color.white, 1f), lens = Shine(t => t.Accent * 1.5f);
            for (int i = 0; i < 10; i++)
            {
                // Beacons of the drowned walkways, still turning over along the foot of the ice.
                float s = i % 2 * 2f - 1f;
                var at = new Vector3(s * (15.4f + 1.5f * Hash(i, 60)), -17.6f, Back + (i + 0.5f) * Span / 10f);
                Transform t = Node("Beacon", Vector3.zero);
                var post = new Sculpt();
                post.Tube(new[] { new Vector3(0f, -3f, 0f), new Vector3(0f, -0.5f, 0f) }, new[] { 0.4f, 0.3f }, 7).Tube(new[] { new Vector3(0f, 0.5f, 0f), new Vector3(0f, 0.9f, 0f) }, new[] { 0.55f, 0.3f }, 9);
                Part(t, "Beacon", post.Done("beacon"), dark, Vector3.zero, Vector3.zero, Vector3.one);
                Part(t, "Lens", new Sculpt().Tube(new[] { Vector3.down * 0.5f, Vector3.up * 0.5f }, new[] { 0.42f, 0.42f }, 9).Done("beacon-lens"), lens, Vector3.zero, Vector3.zero, Vector3.one);
                Stream(t, at);
                Item glow = Stream("Beacon Light", Look.HaloCard, beam, at, Vector3.zero, new Vector3(15f, 11f, 1f));
                beacons.Add((glow, glow.T.GetComponent<MeshRenderer>(), Hash(i, 61)));
            }
            Material cloud = Look.Cloud(Color.white, false);
            for (int i = 0; i < 12; i++) lying.Add(Stream("Lying Vapour", Look.CloudCard(i), cloud, new Vector3(13f * Mathf.Sin(i * 2.1f), Floor + 2.6f, Back + (i + 0.5f) * Span / 12f), Vector3.zero, new Vector3(10f + 4f * Hash(i, 62), 2.4f, 1f)));
        }

        /// <summary>
        /// The cracks in one side of the flood: down into the dark at the middle, a pale broken edge along one lip. Each wanders up from
        /// the foot of the wall or over the floor, forking as it goes. cut is the ice's own outline, row by row.
        /// </summary>
        void Cracks(Vector2[][] cut, int side)
        {
            Material hollow = Solid(t => Color.Lerp(t.Background, t.Fog, 0.45f), 0.12f), edge = Solid(t => Color.Lerp(t.Rock, Color.white, 0.35f) * 0.5f, 0.28f);
            MeshKit gap = new MeshKit(), lip = new MeshKit();
            int rows = cut.Length, last = cut[0].Length - 1, salt = 800 + 40 * (side + 1);
            float step = Swell / rows;
            Vector3 On(Vector2 at)
            {
                // at is (row, how far up the outline); the rows go round.
                int r = Mathf.FloorToInt(at.x), i = Mathf.Clamp((int)at.y, 0, last - 1);
                Vector2[] a = cut[(r % rows + rows) % rows], b = cut[((r + 1) % rows + rows) % rows];
                Vector2 p = Vector2.Lerp(Vector2.Lerp(a[i], a[i + 1], at.y - i), Vector2.Lerp(b[i], b[i + 1], at.y - i), at.x - r);
                return new Vector3(p.x, p.y, at.x * step);
            }
            Vector3 Out(Vector2 at)
            {
                Vector3 p = On(at), n = Vector3.Cross(On(at + new Vector2(0.4f, 0f)) - p, On(at + new Vector2(0f, at.y > 1f ? -0.4f : 0.4f)) - p).normalized;
                return Vector3.Dot(n, new Vector3(p.x, p.y, 0f)) > 0f ? -n : n;
            }
            void Split(Vector2 from, Vector2 to, float w0, float w1)
            {
                int bits = Mathf.Max(1, Mathf.CeilToInt((to - from).magnitude * 4f));
                for (int k = 0; k < bits; k++)
                {
                    Vector2 a = Vector2.Lerp(from, to, k / (float)bits), b = Vector2.Lerp(from, to, (k + 1f) / bits);
                    Vector3 p = On(a), q = On(b), n = Out((a + b) * 0.5f), across = Vector3.Cross(q - p, n).normalized;
                    float wa = Mathf.Lerp(w0, w1, k / (float)bits), wb = Mathf.Lerp(w0, w1, (k + 1f) / bits);
                    // The light comes from above and lies along the lower lip.
                    if (across.y > 0f) across = -across;
                    p += n * 0.14f; q += n * 0.14f;
                    gap.Quad(p - across * wa, p + across * wa, q + across * wb, q - across * wb, n);
                    p += n * 0.03f; q += n * 0.03f;
                    lip.Quad(p + across * wa * 0.8f, p + across * (wa * 1.25f + 0.05f), q + across * (wb * 1.25f + 0.05f), q + across * wb * 0.8f, n);
                }
            }
            void Run(Vector2 at, Vector2 way, float wide, int many, int seed, bool forks)
            {
                for (int k = 0; k < many; k++)
                {
                    // It holds its line and then breaks away from it.
                    Vector2 to = at + way + new Vector2((Hash(seed + k, 801) - 0.5f) * 3.4f, (Hash(seed + k, 802) - 0.5f) * 0.7f);
                    to.y = Mathf.Clamp(to.y, 0f, last - 0.2f);
                    float a = Mathf.Lerp(wide, 0.02f, k / (float)many), b = Mathf.Lerp(wide, 0.02f, (k + 1f) / many);
                    Split(at, to, a, b);
                    if (forks && Hash(seed + k, 803) > 0.45f) Run(to, new Vector2((Hash(seed + k, 804) > 0.5f ? 1f : -1f) * 1.7f, way.y * 0.55f), b * 0.7f, 4, seed + 31 * k + 7, false);
                    if (to.y <= 0f || to.y >= last - 0.3f) return;
                    at = to;
                }
            }
            for (int i = 0; i < 9; i++)
            {
                float r = (i + 0.7f * Hash(i, salt)) * rows / 9f;
                Run(new Vector2(r, 4f), new Vector2((Hash(i, salt + 1) - 0.5f) * 2f, 0.95f), 0.2f + 0.2f * Hash(i, salt + 2), 9 + (int)(5f * Hash(i, salt + 3)), salt + 50 * i, true);
                Run(new Vector2(r + 2.5f, 4f), new Vector2((Hash(i, salt + 4) - 0.5f) * 3f, -0.8f), 0.16f + 0.14f * Hash(i, salt + 5), 6, salt + 50 * i + 25, i % 2 == 0);
            }
            // Along the foot, where the wall's ice has drawn away from the floor's.
            for (int r = 0; r < rows; r++) Split(new Vector2(r, Foot(r)), new Vector2(r + 1f, Foot(r + 1)), Gape(r), Gape(r + 1));
            float Foot(int r) => 3.95f + 0.16f * Mathf.Sin(r * Tunnel.TwoPi / rows * 5f) + 0.1f * Mathf.Sin(r * Tunnel.TwoPi / rows * 13f + side);
            float Gape(int r) => 0.24f + 0.15f * Mathf.Sin(r * Tunnel.TwoPi / rows * 4f + side) + 0.07f * Mathf.Sin(r * Tunnel.TwoPi / rows * 11f);
            Transform on = Node("Ice Cracks", Vector3.zero);
            MeshKit.Child(on, "Crack", gap.Build("ice cracks"), hollow, Vector3.zero, Vector3.zero);
            MeshKit.Child(on, "Lip", lip.Build("ice lips"), edge, Vector3.zero, Vector3.zero);
            Strew(on, Swell);
        }

        /// <summary>Water that was still coming down when it set: a post of ice from roof to floor, in lobes.</summary>
        void FrozenPost(int i, Material pale, Material blue)
        {
            float s = i % 2 * 2f - 1f, x = 18.6f + 2f * Hash(i, 65);
            Transform t = Node("Frozen Fall", Vector3.zero);
            for (int k = 0; k < 4; k++)
            {
                const int cuts = 13;
                var p = new Vector3[cuts];
                var r = new float[cuts];
                float top = k == 0 ? 29f : 12f - 7f * k + 6f * Hash(i, k + 66);
                for (int c = 0; c < cuts; c++)
                {
                    float u = c / (cuts - 1f), y = Mathf.Lerp(top, -21f, u);
                    p[c] = new Vector3(s * (x + 0.9f * Mathf.Cos(k * 2.1f)) + 0.3f * Mathf.Sin(c * 1.4f + k), y, 1.8f * Mathf.Sin(k * 2.1f) + 0.3f * Mathf.Cos(c * 1.1f + i));
                    r[c] = (k == 0 ? 1.1f : 0.5f) * (0.75f + 1.1f * u * u) * (c % 2 == 0 ? 1.12f : 0.92f) * (c == 0 && k > 0 ? 0.2f : 1f);
                }
                Mesh m = new Sculpt().Tube(p, r, 9).Done("frozen-fall");
                Modelling.Smooth(m);
                Part(t, "Frozen Fall", m, k % 2 == 0 ? pale : blue, Vector3.zero, Vector3.zero, Vector3.one);
            }
            Weld(t);
            Aim(Stream(t, new Vector3(0f, 0f, Back + (i + 0.5f * Hash(i, 70)) * Span / 9f)));
        }

        /// <summary>A cell that floated off and was caught, tipped, half in and half out.</summary>
        void Afloat(int i, Material blue)
        {
            float s = i % 2 * 2f - 1f;
            var b = new Bay();
            Cell(b, Vector3.zero, i * 7 + 2);
            for (int k = 0; k < 6; k++) { float a = k * 1.05f; b.Rime.Lump(new Vector3(Mathf.Cos(a) * 1.7f, 2.2f + 0.5f * Hash(i, k + 71), Mathf.Sin(a) * 1.7f), new Vector3(1f, 0.6f, 1f), Quaternion.identity, 0.25f, 7, 4); }
            Transform t = Node("Cell Adrift", Vector3.zero), cell = Dressed("Cell Adrift", b.Done("cell-adrift"), i % Bays);
            cell.SetParent(t, false);
            cell.localRotation = Quaternion.Euler(0f, 360f * Hash(i, 78), 0f) * Quaternion.Euler(48f + 34f * Hash(i, 79), 0f, 0f);
            cell.localPosition = new Vector3(0f, -1.6f, 0f);
            var skirt = new Sculpt();
            for (int k = 0; k < 7; k++) { float a = k * 0.9f; skirt.Lump(new Vector3(Mathf.Cos(a) * 2.6f, -1.9f, Mathf.Sin(a) * 2.6f), new Vector3(2.2f, 1f + 0.8f * Hash(i, k + 80), 2.2f), Quaternion.Euler(0f, k * 40f, 0f), 0.12f, 9, 6); }
            Mesh m = skirt.Done("ice-skirt");
            Modelling.Smooth(m);
            Part(t, "Ice", m, blue, Vector3.zero, Vector3.zero, Vector3.one);
            // On the shelf the ice makes at the foot of each wall, out of the lane.
            Stream(t, new Vector3(s * (17.5f + 2f * Hash(i, 88)), -17f, Back + (i + 0.3f) * Span / 12f));
        }

        /// <summary>The roof's own ice: blades as long as a man is tall ten times over, shortest over the lane.</summary>
        void HungIce(int i, Material pale)
        {
            var s = new Sculpt();
            for (int k = 0; k < 15; k++)
            {
                float x = Mathf.Lerp(-15f, 15f, (k + 0.6f * Hash(i, k + 90)) / 14f), low = Mathf.Sqrt(Mathf.Max(0f, 15.4f * 15.4f - x * x)), top = 31.5f - 0.1f * Mathf.Abs(x), size = Mathf.Min(top - low, 3f + 13f * Hash(i * 5, k + 91));
                float thick = 0.25f + size * 0.05f;
                var p = new Vector3(x, top, 3f * Mathf.Sin(k * 2.2f));
                s.Tube(new[] { p, p + Vector3.down * size * 0.3f, p + Vector3.down * size * 0.7f, p + Vector3.down * size }, new[] { thick * 1.5f, thick, thick * 0.5f, 0f }, 7);
            }
            Mesh m = s.Done("hung-ice");
            Modelling.Smooth(m);
            Transform t = Node("Hung Ice", Vector3.zero);
            Part(t, "Hung Ice", m, pale, Vector3.zero, Vector3.zero, Vector3.one);
            Aim(Stream(t, new Vector3(0f, 0f, Back + (i + 0.5f) * Span / 8f)));
        }

        /// <summary>The landmark of the Drowned Hall: the reservoir, burst down one seam, and everything that was in it standing frozen as it leapt.</summary>
        Transform Reservoir()
        {
            Transform end = Node("The Reservoir", Vector3.zero);
            end.localScale = Vector3.one * 0.6f;
            Material[] tone = Tones(6, 0.04f, 0.52f);
            Material ice = Ramp(t => t.Fog * 0.6f, t => Color.Lerp(t.Fog, new Color(0.05f, 0.2f, 0.26f), 0.7f), t => Color.Lerp(t.Fog, new Color(0.13f, 0.4f, 0.46f), 0.8f),
                t => Color.Lerp(t.Rock, new Color(0.3f, 0.62f, 0.66f), 0.6f) * 0.85f, t => Color.Lerp(t.Rock, new Color(0.62f, 0.88f, 0.9f), 0.7f) * 0.92f);
            const float r = 25f, up = 9f;
            const int around = 44, high = 22;
            float Tear(float y) => (y - up < 15f ? 5.5f + 4.5f * Mathf.Exp(-(y - up + 7f) * (y - up + 7f) / 90f) : 5.5f * Mathf.InverseLerp(22f, 15f, y - up)) + 1.6f * (Hash((int)(y * 0.7f + 60f), 100) - 0.5f);
            Sculpt tank = new Sculpt(), flood = new Sculpt();
            Vector3 On(int i, int j) { float a = Mathf.PI + i * Mathf.PI / around, b = (j / (float)high - 0.5f) * Mathf.PI; return new Vector3(Mathf.Cos(a) * Mathf.Cos(b) * r, up + Mathf.Sin(b) * r, Mathf.Sin(a) * Mathf.Cos(b) * r * 0.4f); }
            for (int i = 0; i < around; i++)
                for (int j = 0; j < high; j++)
                {
                    Vector3 a = On(i, j), b = On(i + 1, j), c = On(i + 1, j + 1), d = On(i, j + 1), m = (a + b + c + d) * 0.25f;
                    if (Mathf.Abs(m.x - 2f) < Tear(m.y)) continue;
                    tank.Face(a, b, c, d, new Vector3(m.x, m.y - up, m.z * 3f));
                }
            // Hoops round it, the walkway at its waist, its legs, the mains into its head; and the plate along the tear bent out.
            for (int h = -2; h <= 2; h++)
                for (int i = 0; i < around; i++)
                {
                    float y = h * 7.5f, w = Mathf.Sqrt(r * r - y * y) + 0.6f, a = Mathf.PI + i * Mathf.PI / around, b = a + Mathf.PI / around;
                    if (Mathf.Abs(Mathf.Cos(a) * w - 2f) < Tear(up + y) + 0.5f) continue;
                    tank.Beam(new Vector3(Mathf.Cos(a) * w, up + y, Mathf.Sin(a) * w * 0.4f), new Vector3(Mathf.Cos(b) * w, up + y, Mathf.Sin(b) * w * 0.4f), h == 0 ? 1.8f : 1f);
                }
            for (int s = -1; s <= 1; s += 2)
            {
                for (int i = 0; i < 3; i++) tank.Beam(new Vector3(s * (13f + i * 5f), up - 14f + i * 3f, -4f), new Vector3(s * (16f + i * 8f), -34f, -5f), 1.9f);
                for (int i = 0; i < 9; i++)
                {
                    float y = up - 17f + i * 4f;
                    tank.Sheet(new Vector3(2f + s * Tear(y), y, -9.6f), new Vector3(2f + s * Tear(y + 4f), y + 4f, -9.6f), new Vector3(2f + s * (Tear(y + 3f) + 2.6f), y + 3f + Hash(i, 101), -13f), new Vector3(2f + s * (Tear(y) + 2.2f), y + 0.6f, -13f));
                }
                tank.Tube(new[] { new Vector3(s * 8f, 70f, 0f), new Vector3(s * 8f, 40f, 0f), new Vector3(s * 5f, 32f, 0f) }, new[] { 2.4f, 2.4f, 2.4f }, 12);
                for (int i = 0; i < 6; i++) tank.Box(new Vector3(s * (34f + i * 8f), 10f, 4f), new Vector3(2.2f, 110f, 3f)).Box(new Vector3(s * (38f + i * 8f), -8f + 13f * (i % 3), 4.5f), new Vector3(6f, 1.4f, 2f));
            }
            Modelling.Relief(end, tank.Done("reservoir"), tone, new Vector3(-0.5f, 0.6f, -0.5f), 0.06f);
            // The leap of it: ropes and curtains, thick at the seam, over and out, and down in a fan to the floor; spines of spray along its crest.
            var crack = new Sculpt();
            for (int i = 0; i < 40; i++)
            {
                const int cuts = 15;
                float side = (i + 0.5f) / 20f - 1f + 0.06f * (Hash(i, 102) - 0.5f), from = up - 13f + 26f * Hash(i, 103) * (1f - 0.75f * side * side), reach = 6f + 25f * Mathf.Abs(side) + 7f * Hash(i, 104), w = 0.7f + 2f * Hash(i, 105) * Hash(i, 109), deep = 4f * Hash(i, 106);
                var p = new Vector3[cuts];
                var q = new float[cuts];
                for (int k = 0; k < cuts; k++)
                {
                    float v = k / (cuts - 1f);
                    p[k] = new Vector3(2f + side * (4f + reach * v) + 0.5f * Mathf.Sin(v * 9f + i * 2f), Mathf.Lerp(from, -30f, v * v) + 7f * v * (1f - v), -8f - 7f * v - deep);
                    // Set in rolls, as it slowed.
                    q[k] = w * (0.8f + 1.3f * v) * (1f + 0.2f * Mathf.Sin(k * 1.9f + i));
                }
                flood.Tube(p, q, 10);
                if (i % 2 == 1) continue;
                // Cracks across the front of it, dark, each running out thin.
                for (int c = 0; c < 3; c++)
                {
                    float along = 2f + 10f * Hash(c, i + 113), lean = Hash(c, i + 116) * 1.6f - 0.8f, run = Hash(c, i + 119) < 0.5f ? 0.22f : -0.22f;
                    for (int k = 0; k < 6; k++)
                    {
                        float next = lean + run * (0.3f + 1.4f * Hash(k, i + c + 122)), on = along + 0.5f * (Hash(k, i + c + 128) - 0.3f);
                        if (Mathf.Abs(next) > 1.2f || on > cuts - 2f) break;
                        crack.Beam(Front(along, lean), Front(on, next), 0.28f - 0.04f * k);
                        lean = next;
                        along = on;
                    }
                }
                Vector3 Front(float k, float a)
                {
                    int n = Mathf.Min((int)k, cuts - 2);
                    float w2 = Mathf.Lerp(q[n], q[n + 1], k - n);
                    return Vector3.Lerp(p[n], p[n + 1], k - n) + new Vector3(Mathf.Sin(a) * w2, 0f, -Mathf.Cos(a) * w2);
                }
            }
            for (int i = 0; i < 24; i++)
            {
                float side = (i / 23f - 0.5f) * 2f + 0.12f * (Hash(i, 134) - 0.5f), y = up + 9f - 16f * side * side, tall = 0.35f + 0.9f * Hash(i, 135);
                var foot = new Vector3(2f + side * 13f, y - 3f, -14f);
                flood.Tube(new[] { foot, foot + new Vector3(side * 4f, 3f, -1f) * tall, foot + new Vector3(side * (9f + 8f * Hash(i, 107)), 4f + 5f * Hash(i, 108), -2f) * tall }, new[] { 1.3f * tall, 0.6f * tall, 0f }, 6);
            }
            Mesh leap = flood.Done("reservoir flood");
            Modelling.Smooth(leap);
            Vector3 sun = new Vector3(-0.4f, 0.8f, -0.4f).normalized;
            Modelling.Shade(end, leap, ice, (p, n) =>
            {
                // Pale where it faces up, deep where it is thick; near the seam the light behind it comes through its thin edges.
                float x = (p.x - 2f) / 15f, y = (p.y - up + 3f) / 20f, thin = 1f - Mathf.Abs(n.z), through = Mathf.Exp(-x * x - y * y);
                float cloud = Modelling.Noise(new Vector3(p.x * 0.16f, p.y * 0.07f, p.z * 0.16f), 41f), vein = 1f - Mathf.Clamp01(Mathf.Abs(Modelling.Noise(p * 0.21f, 63f)) * 9f);
                return 0.16f + 0.62f * Mathf.Pow(Mathf.Max(0f, Vector3.Dot(n, sun)), 1.6f) + through * (0.24f + 0.42f * thin * thin) + 0.26f * cloud + 0.12f * vein - 0.12f * Mathf.InverseLerp(-6f, -30f, p.y);
            });
            MeshKit.Child(end, "Cracks", crack.Done("reservoir cracks"), Distant(t => Color.Lerp(t.Fog, new Color(0.03f, 0.17f, 0.23f), 0.75f)), Vector3.zero, Vector3.zero);
            // What is left inside, with the lamps of the place behind it: bright low in the seam, blue and dark above.
            Mesh inner = Modelling.Sheet("reservoir heart", 10, 28, (i, j) => { float y = up - 21f + j * 1.5f, half = Tear(y) + 1f; return new Vector3(2f + (i / 5f - 1f) * half, y, -4f); }, Vector3.back);
            Modelling.Shade(end, inner, ice, (p, n) => 0.85f * Mathf.Exp(-(p.y - up + 6f) * (p.y - up + 6f) / 130f) * (0.75f + 0.8f * Modelling.Noise(new Vector3(p.x * 0.4f, p.y * 0.13f, 0f), 17f)) + 0.12f);
            var light = new Veil(Making, end);
            veils.Add(light);
            light.Glow(new Vector3(2f, up - 5f, -18f), new Vector3(44f, 52f, 1f), t => new Color(0.3f, 0.72f, 0.78f) * 0.16f);
            return end;
        }

        // ---------------------------------------------------------------- the breach

        /// <summary>A bulkhead opened from the other side by something that did not use the door: its plates peeled this way, ice run through and set.</summary>
        void Breach()
        {
            Transform g = Node("The Breach", Vector3.zero);
            const int around = 40;
            float Torn(int i) => 14.9f + 4.4f * Hash((i % around + around) % around, 110);
            Bored(g, "Bulkhead", Bore((a, u) => Torn(Mathf.RoundToInt(a * around / Tunnel.TwoPi)) + 1.2f * u, a => 92f, -9f, 9f, around, 0f, 4, (a, r, face) =>
                face == 0 ? 2 : (int)(r / 7.5f) % 2 == 0 ? (Hash((int)(a * 5f), (int)(r / 7.5f) + 111) < 0.6f ? 2 : 0) : 0));
            var b = new Bay();
            for (int i = 0; i < 22; i++)
            {
                // Petals of plate, in two bends, each wide at the root and torn to a point.
                float a = (i + 0.4f * Hash(i, 112)) * Tunnel.TwoPi / 22f, r = 18.2f + 1.6f * Hash(i, 113), half = 0.11f + 0.05f * Hash(i, 114), size = 4f + 6f * Hash(i, 115);
                Vector3 p = Ring(a - half, r, -9f), q = Ring(a + half, r, -9f), m0 = Ring(a - half * 0.8f, r + 0.8f, -9f - size * 0.6f), m1 = Ring(a + half * 0.8f, r + 0.8f, -9f - size * 0.6f), tip = Ring(a + half * (Hash(i, 116) - 0.5f), r + 2.6f + 2f * Hash(i, 117), -9f - size);
                (i % 3 == 0 ? b.Frame : b.Steel).Sheet(p, q, m1, m0).Sheet(m0, m1, tip, tip);
                b.Dark.Beam(Ring(a, r + 0.5f, -9f), Vector3.Lerp(m0, m1, 0.5f) + Ring(a, 0.4f, 0f), 0.34f);
            }
            for (int i = 0; i < 26; i++)
            {
                // The flood got this far and stopped here.
                float a = Mathf.Lerp(200f, 340f, Hash(i, 118)) * Mathf.Deg2Rad, w = 1.6f + 2.2f * Hash(i, 119);
                b.Rime.Lump(Ring(a, 19f + w + 3f * Hash(i, 120), -11f - 5f * Hash(i, 121)), new Vector3(w * 1.2f, w * 0.7f, w), Quaternion.Euler(0f, i * 40f, 0f), 0.16f, 9, 6);
            }
            for (int i = 0; i < 8; i++)
            {
                float a = i * Tunnel.TwoPi / 8f + 0.2f;
                b.Frame.Beam(Ring(a, 24f, -10.5f), Ring(a, 70f, -10.5f), 2.4f);
                if (i % 2 == 0) b.Dark.Tube(new[] { Ring(a + 0.2f, 40f, -10f), Ring(a + 0.24f, 24f, -11f), Ring(a + 0.3f, 18.6f, -14f), Ring(a + 0.42f, 18f, -18f) }, new[] { 0.6f, 0.6f, 0.5f, 0.35f }, 7);
            }
            Dressed("Torn Plate", b.Done("breach"), 0).SetParent(g, false);
            Portal(g);
        }

        // ---------------------------------------------------------------- the Drum

        const int Conduits = 7;
        readonly List<(Item It, MeshRenderer R, float Late)> pulses = new List<(Item, MeshRenderer, float)>();
        static float ConduitAt(int i) => (i + 0.5f) * Tunnel.TwoPi / Conduits - 0.25f;

        void Drum()
        {
            Stock();
            Material glass = Solid(t => Color.Lerp(t.Rock, Color.white, 0.4f) * 0.5f, 0.4f, Surface.Ice, 14f), hurt = Shine(t => t.Accent * 1.1f);
            const int sides = 28;
            // The drum's wall: panels in courses, a rib between, sunk deep at each eighth.
            Loft("Drum Wall", Long * 0.5f, 6, r =>
            {
                var o = new Vector2[sides + 1];
                float rib = r == 0 || r == 1 ? 1.1f : 0f;
                for (int i = 0; i <= sides; i++) { float a = i * Tunnel.TwoPi / sides, far = 26f - rib - (i % 4 == 0 ? 0.9f : 0f); o[i] = new Vector2(Mathf.Cos(a) * far, Mathf.Sin(a) * far); }
                return o;
            }, new[] { dark, frame[0], steel }, (r, e) => r <= 1 ? 1 : e % 4 == 0 || e % 4 == 3 ? 0 : (r + e / 4) % 3 == 0 ? 2 : 0, -1f);
            for (int n = 0; n < Conduits; n++)
            {
                float at = ConduitAt(n);
                // Conduits as thick as a man is tall, clamped every few metres.
                Loft("Conduit", Long * 0.5f, 8, r =>
                {
                    float w = r == 0 || r == 1 ? 1.85f : 1.45f;
                    var o = new Vector2[11];
                    for (int k = 0; k < 11; k++) { float b = k % 10 * Tunnel.TwoPi / 10f; o[k] = new Vector2(Mathf.Cos(at) * 21.6f + Mathf.Cos(b) * w, Mathf.Sin(at) * 21.6f + Mathf.Sin(b) * w); }
                    return o;
                }, new[] { steel, frame[1] }, (r, e) => r <= 1 ? 1 : 0, -1f);
                for (int k = 0; k < 4; k++)
                {
                    Item it = Stream("Pulse", Look.HaloCard, wash[0], Ring(at, 19.8f, Back + (k + n * 0.37f % 1f) * Span / 4f), Vector3.zero, new Vector3(9f, 9f, 1f), default, -0.8f);
                    pulses.Add((it, it.T.GetComponent<MeshRenderer>(), Hash(n, k + 125)));
                }
            }
            Mesh[][] ring = { Hoop(0), Hoop(1) };
            for (int i = 0; i < 10; i++)
            {
                Transform t = Dressed("Restraint Ring", ring[i % 2], i);
                t.localRotation = Quaternion.Euler(0f, 0f, i * 360f / Conduits);
                Aim(Stream(t, new Vector3(0f, 0f, Back + (i + 0.5f) * Span / 10f)));
            }
            for (int i = 0; i < 16; i++)
            {
                // Its glass, thrown the length of the drum, standing in the walls with the points toward you.
                float a = i * 2.399f + 0.4f;
                var s = new Sculpt();
                for (int k = 0; k < 5; k++)
                {
                    float b = a + 0.26f * (Hash(i, k + 130) - 0.5f), size = 4f + 6.5f * Hash(i, k + 135), w = 0.45f + 0.8f * Hash(i, k + 140), z = 4f * (Hash(i, k + 145) - 0.5f);
                    Vector3 root = Ring(b, 25.5f, z), tip = Ring(b + 0.03f, Mathf.Max(15.2f, 25.5f - size), z - size * 0.7f), side = Ring(b + Mathf.PI * 0.5f, w, 0f), mid = Vector3.Lerp(root, tip, 0.35f);
                    // A blade with a ridge down it.
                    Vector3 ridge = mid + Vector3.back * 0.3f;
                    s.Sheet(root - side * 0.6f, mid - side, tip, ridge).Sheet(root + side * 0.6f, mid + side, tip, ridge);
                }
                Transform t = Node("Glass", Vector3.zero);
                Part(t, "Glass", s.Done("blown-glass"), glass, Vector3.zero, Vector3.zero, Vector3.one);
                Aim(Stream(t, new Vector3(0f, 0f, Back + (i + 0.5f) * Span / 16f)));
            }
            for (int i = 0; i < 7; i++) Rent(i, hurt);
            for (int i = 0; i < 10; i++) lying.Add(Stream("Lying Vapour", Look.CloudCard(i + 2), sunk ??= Look.Cloud(Color.white, false), new Vector3(12f * Mathf.Sin(i * 2.4f), Floor + 1.4f, Back + (i + 0.5f) * Span / 10f), Vector3.zero, new Vector3(11f, 2.4f, 1f)));
        }
        Material sunk;

        /// <summary>A ring of the drum with its restraint arms: shoulder, elbow and open cuff, dead or torn off at the joint.</summary>
        static Mesh[] Hoop(int kind)
        {
            var b = new Bay();
            const int sides = 28;
            for (int i = 0; i < sides; i++)
            {
                float a = i * Tunnel.TwoPi / sides, c = (i + 1) * Tunnel.TwoPi / sides;
                foreach (float z in new[] { -1.5f, 1.5f }) b.Frame.Beam(Ring(a, 24f, z), Ring(c, 24f, z), 0.8f);
                b.Dark.Beam(Ring(a, 24f, -1.5f), Ring(c, 24f, 1.5f), 0.3f);
            }
            for (int i = 0; i < Conduits; i++)
            {
                // Between one conduit and the next.
                float a = ConduitAt(i) + Mathf.PI / Conduits, bend = (Hash(i, kind + 150) - 0.5f) * 0.5f;
                Quaternion q = Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg);
                b.Steel.Box(Ring(a, 23.4f, 0f), new Vector3(2f, 3.6f, 4.4f), q);
                b.Dark.Tube(new[] { Ring(a, 22.4f, -2f), Ring(a, 22.4f, 2f) }, new[] { 1.1f, 1.1f }, 10);
                b.Spark.Box(Ring(a, 22.2f, -2.3f), new Vector3(0.3f, 1.6f, 0.2f), q);
                bool torn = Hash(i * 3, kind + 151) < 0.4f;
                Vector3 elbow = Ring(a + bend * 0.5f, 19.2f, -3.4f), wrist = Ring(a + bend, 16.6f, 0.8f + 2f * Hash(i, kind + 152));
                b.Steel.Beam(Ring(a, 22.4f, 0f), elbow, 0.95f).Beam(Ring(a, 22.4f, 0.8f), elbow + Vector3.forward * 0.8f, 0.4f);
                b.Dark.Tube(new[] { elbow - Ring(a + Mathf.PI * 0.5f, 0.8f, 0f), elbow + Ring(a + Mathf.PI * 0.5f, 0.8f, 0f) }, new[] { 0.72f, 0.72f }, 9);
                if (torn)
                {
                    for (int k = 0; k < 4; k++) b.Dark.Tube(new[] { elbow, elbow + Ring(a + 0.5f * k, 0.7f, -0.8f), elbow + new Vector3(0.3f * k - 0.5f, -1.8f - 0.4f * k, -0.9f) }, new[] { 0.13f, 0.11f, 0.07f }, 5);
                    continue;
                }
                b.Steel.Beam(elbow, wrist, 0.62f);
                for (int s = -1; s <= 1; s += 2)
                {
                    // The cuff, sprung open.
                    Vector3 side = Ring(a + Mathf.PI * 0.5f, s * 1f, 0f), knuckle = wrist + side * 1.3f - Ring(a, 0.3f, 0f);
                    b.Steel.Beam(wrist, knuckle, 0.44f).Beam(knuckle, wrist + side * 1.7f - Ring(a, 1.5f, 0f), 0.34f);
                }
                b.Rime.Lump(wrist, new Vector3(0.6f, 0.45f, 0.6f), Quaternion.identity, 0.25f, 7, 4);
            }
            return b.Done("restraint-ring");
        }

        /// <summary>Long tears in the wall, three abreast, the wiring behind them still alight.</summary>
        void Rent(int i, Material hurt)
        {
            float a = ConduitAt(i % Conduits) + Mathf.PI / Conduits;
            var b = new Bay();
            var fire = new Sculpt();
            for (int k = 0; k < 3; k++)
            {
                float across = (k - 1) * 0.1f, size = 5f + 3f * Hash(i, k + 160);
                for (int c = 0; c < 6; c++)
                {
                    float u = c / 6f, v = (c + 1f) / 6f;
                    float W(float t) => 0.034f * Mathf.Sin(t * Mathf.PI);
                    Vector3 P(float t, float s, float far) => Ring(a + across + 0.1f * t + s * W(t), far, (t - 0.5f) * size * 2f);
                    fire.Face(P(u, -1f, 25.2f), P(v, -1f, 25.2f), P(v, 1f, 25.2f), P(u, 1f, 25.2f), Ring(a, -1f, 0f));
                    for (int s = -1; s <= 1; s += 2) b.Steel.Sheet(P(u, s, 25.1f), P(v, s, 25.1f), P(v, s * 1.7f, 23.9f - 0.8f * Hash(c, k + i)), P(u, s * 1.7f, 23.9f - 0.8f * Hash(c + 1, k + i)));
                }
            }
            Transform t0 = Node("Rent", Vector3.zero);
            Dressed("Rent", b.Done("rent"), i).SetParent(t0, false);
            Part(t0, "Live Wiring", fire.Done("rent-light"), hurt, Vector3.zero, Vector3.zero, Vector3.one);
            Aim(Stream(t0, new Vector3(0f, 0f, Back + (i + 0.25f) * Span / 7f)));
        }

        void Deeper(float speed)
        {
            foreach (var b in beacons)
            {
                // A lamp turning over: a slow swell with one sharp sweep in it.
                float u = Mathf.Repeat(Clock * 0.42f + b.Late, 1f), sweep = Mathf.Exp(-(u - 0.5f) * (u - 0.5f) * 90f);
                Look.Fade(b.R, b.It.Home.Seen.Accent * ((0.1f + 0.4f * sweep) * (1f - Ease(75f, 130f, b.It.Pos.z)) * Ease(-8f, 8f, b.It.Pos.z)), Color.black, 0.999f);
            }
            foreach (var p in pulses)
            {
                float z = p.It.Pos.z;
                Look.Fade(p.R, p.It.Home.Seen.Accent * (0.42f * (1f - Ease(80f, 135f, z)) * Ease(-8f, 12f, z)), Color.black, 0.999f);
            }
        }
    }
}
