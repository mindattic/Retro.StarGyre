using System;
using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Stage 100, EVENT HORIZON: the last of the way down, seen from over the disc, so that it goes round the dark like water round a
    /// drain, all cold light. In the Fall everything the lane ever took goes down beside you, warships and towers and bridges, each drawn
    /// out to a thread at the end that is nearer. Through a hoop of the lane pulled out of shape are the Anchor Chains, that hold the
    /// machine up over the hole. Past the last shackle is the Horizon: nothing but threads, the light turning round the edge of the view
    /// and the dark filling the middle, where whatever fell in before still hangs at the brink, red and never moving.
    /// </summary>
    public sealed class HorizonFall : Theatre
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() => Biomes.Own<HorizonFall>(100);

        static readonly Color Cold = new Color(0.62f, 0.72f, 1f), Ember = new Color(1f, 0.42f, 0.16f);
        const float Grows = 0.14f, Over = 70f;      // how much nearer the hole comes while one is in a district, and in how many seconds

        District fall, chains, brink;
        Singularity first, second, third;
        District was;
        float since;

        protected override District[] Course() => new[]
        {
            fall = new District
            {
                Name = "The Fall",
                Look = t =>
                {
                    t.Rock = new Color(0.46f, 0.45f, 0.55f); t.Accent = new Color(0.66f, 0.74f, 1f);
                    t.Fog = new Color(0.048f, 0.044f, 0.088f); t.Background = new Color(0.01f, 0.009f, 0.024f); t.FogStart = 52f; t.FogEnd = 220f;
                },
                Air = new Surrounds.Place { Banks = 12, Thick = 0.12f, Size = 52f, Tint = 0.12f },
                Build = Fall, Mark = FromAbove, Reached = true
            },
            chains = new District
            {
                Name = "The Anchor Chains", From = 0.27f,
                Look = t =>
                {
                    t.Rock = new Color(0.42f, 0.42f, 0.5f); t.Accent = new Color(0.56f, 0.6f, 1f);
                    t.Fog = new Color(0.036f, 0.032f, 0.078f); t.Background = new Color(0.007f, 0.006f, 0.02f); t.FogStart = 48f; t.FogEnd = 205f;
                },
                Air = new Surrounds.Place { Banks = 12, Thick = 0.12f, Size = 46f, Tint = 0.12f },
                Build = Chains, Mark = Nearer, Reached = true, Gate = DrawnHoop
            },
            brink = new District
            {
                Name = "The Horizon", From = 0.52f,
                Look = t =>
                {
                    t.Rock = new Color(0.38f, 0.38f, 0.48f); t.Accent = new Color(0.6f, 0.68f, 1f);
                    t.Fog = new Color(0.02f, 0.017f, 0.044f); t.Background = new Color(0.003f, 0.002f, 0.009f); t.FogStart = 46f; t.FogEnd = 200f;
                },
                Air = new Surrounds.Place { Banks = 4, Thick = 0.07f, Size = 50f, Tint = 0.1f },
                Build = Threads, Mark = Horizon, Reached = true, Gate = LastShackle
            }
        };

        protected override void Live(float dt, float speed)
        {
            if (Marked != was) { was = Marked; since = 0f; }
            since += dt;
            Singularity hole = was == fall ? first : was == chains ? second : third;
            hole.Tick(Clock, Sight(was));
            hole.Root.parent.localScale = Vector3.one * (1f + Grows * Ease(0f, Over, since));
        }

        // ---------------------------------------------------------------- the landmarks

        /// <summary>The same hole each time, nearer, and more from over it. bright: the last one is dimmer, as the ring one flies on lies across its disc.</summary>
        static Singularity.Look Whirl(float mass, float tilt, float roll, float bright) => new Singularity.Look
        {
            Mass = mass, Tilt = tilt, Roll = roll, In = 5.8f, Out = 20f, Extent = 30f, Turn = 1.5f,
            Hot = new Color(0.62f, 0.74f, 1f) * bright, Warm = new Color(0.2f, 0.17f, 0.52f) * bright, Cold = new Color(0.045f, 0.014f, 0.09f) * bright,
            Ring = new Color(0.8f, 0.85f, 1.2f) * bright, Stars = new Color(0.9f, 0.9f, 1f)
        };

        /// <summary>The landmark of the Fall: the hole and its disc from above, still small enough to see the whole of.</summary>
        Transform FromAbove()
        {
            Transform end = Node("The Hole from Above", Vector3.zero);
            first = new Singularity(end, Whirl(3.6f, 63f, 24f, 1f), new Vector3(0f, 8f, 0f));
            return end;
        }

        /// <summary>The landmark of the Anchor Chains.</summary>
        Transform Nearer()
        {
            Transform end = Node("The Hole Nearer", Vector3.zero);
            second = new Singularity(end, Whirl(5.4f, 50f, -14f, 0.85f), new Vector3(0f, 4f, 0f));
            return end;
        }

        /// <summary>The landmark of the Horizon: the dark takes up the middle of the view, and round its brink hang the last ones to go in.</summary>
        Transform Horizon()
        {
            Transform end = Node("The Horizon", Vector3.zero);
            const float mass = 7.8f;
            third = new Singularity(end, Whirl(mass, 34f, 20f, 0.62f), Vector3.zero);
            // The light that left them as they went in is still coming up, redder and redder.
            Material[] red = { Distant(t => new Color(0.17f, 0.024f, 0.016f)), Distant(t => new Color(0.085f, 0.01f, 0.012f)) };
            Sculpt[] of = { new Sculpt(), new Sculpt() };
            for (int i = 0; i < 17; i++)
            {
                float a = i * 2.4f + 0.3f, r = Singularity.Shadow * mass * (0.95f - 0.17f * Hash(i, 1600) * Hash(i, 1601));
                Quaternion q = Quaternion.LookRotation(-Around(a, 1f, 0f) + Vector3.forward * 0.5f, Quaternion.Euler(0f, 0f, 360f * Hash(i, 1602)) * Vector3.up);
                Flagship(of[i % 2], of[i % 2], Around(a, r, -3f), q, 3.5f + 5f * Hash(i, 1603), i);
            }
            for (int k = 0; k < 2; k++) Part(end, "Those Before", of[k].Done("those before"), red[k], Vector3.zero, Vector3.zero, Vector3.one);
            return end;
        }

        // ---------------------------------------------------------------- what is drawn out

        /// <summary>
        /// Draw a model out toward the hole: its far end is pulled away to so many times its length, and thinned to a thread. The model
        /// lies along z and its meshes are its own.
        /// </summary>
        static Transform Drawn(Transform t, float times, float thin)
        {
            float near = float.MaxValue, far = float.MinValue;
            MeshFilter[] all = t.GetComponentsInChildren<MeshFilter>();
            foreach (MeshFilter f in all) { near = Mathf.Min(near, f.sharedMesh.bounds.min.z); far = Mathf.Max(far, f.sharedMesh.bounds.max.z); }
            float length = far - near;
            foreach (MeshFilter f in all)
            {
                Mesh m = f.sharedMesh;
                Vector3[] v = m.vertices;
                for (int i = 0; i < v.Length; i++)
                {
                    float u = (v[i].z - near) / length, slim = 1f - thin * Mathf.Pow(u, 1.3f);
                    v[i] = new Vector3(v[i].x * slim, v[i].y * slim, near + length * (u + (times - 1f) * u * u * u));
                }
                m.vertices = v;
                m.RecalculateNormals();
                m.RecalculateBounds();
            }
            return t;
        }

        /// <summary>What the lane has taken: five kinds of it, each ending in a thread.</summary>
        Transform[] Fallen(int salt)
        {
            Material plate = Solid(t => t.Rock * 0.46f, 0.07f, Surface.Plate, 5f), dark = Solid(t => t.Rock * 0.24f, 0.05f, Surface.Plate, 4f), bones = Solid(t => t.Rock * 0.3f, 0.06f), pale = Solid(t => Color.Lerp(t.Rock, new Color(0.6f, 0.58f, 0.56f), 0.5f) * 0.5f, 0.07f, Surface.Plate, 7f), hot = Shine(t => Color.Lerp(Ember, t.Accent, 0.15f) * 0.55f), window = Shine(t => new Color(1f, 0.8f, 0.5f) * 0.5f);
            return new[]
            {
                // A warship, torn off at the near end.
                Drawn(Model("Warship Drawn Out", of =>
                {
                    Wreck(of(plate), of(dark), of(bones), of(hot), Vector3.zero, Quaternion.identity, 3f, 2.5f, 26f, 0.5f, salt);
                    Topside(of(plate), of(dark), Vector3.zero, Quaternion.identity, 3f, 2.5f, 26f);
                }), 1.9f, 0.9f),
                // A tower out of some city, going in roof first, its lights still on.
                Drawn(Model("Tower Drawn Out", of =>
                {
                    const int floors = 15;
                    for (int f = 0; f < floors; f++)
                    {
                        float z = f * 1.7f, w = f < 5 ? 3.6f : f < 11 ? 2.8f : 1.9f;
                        of(pale).Box(new Vector3(0f, 0f, z), new Vector3(w * 2f, w * 1.7f, 0.7f));
                        of(dark).Box(new Vector3(0f, 0f, z + 0.85f), new Vector3(w * 1.86f, w * 1.56f, 1f));
                        for (int k = 0; k < 6; k++)
                            for (int e = -1; e <= 1; e += 2)
                            {
                                if (Hash(f * 13 + k * 2 + (e + 1) / 2, salt + 5) < 0.8f) continue;
                                of(window).Box(new Vector3((k - 2.5f) * w * 0.3f, e * w * 0.785f, z + 0.85f), new Vector3(w * 0.2f, 0.06f, 0.6f));
                            }
                        for (int k = 0; k < 4; k++) of(pale).Box(new Vector3((k % 2 * 2 - 1) * w * 0.95f, (k / 2 * 2 - 1) * w * 0.8f, z + 0.85f), new Vector3(0.4f, 0.4f, 1.7f));
                    }
                    // The ground it stood on came with it.
                    of(bones).Lump(new Vector3(0.4f, 0f, -2f), new Vector3(5.4f, 4.6f, 2.6f), Quaternion.identity, 0.3f, 12, 7);
                    for (int k = 0; k < 9; k++) of(dark).Beam(new Vector3(6f * Hash(k, salt + 6) - 3f, 5f * Hash(k, salt + 7) - 2.5f, -3f), new Vector3(8f * Hash(k, salt + 8) - 4f, 6f * Hash(k, salt + 9) - 3f, -6f - 2f * Hash(k, salt + 10)), 0.2f);
                }), 1.7f, 0.86f),
                // A bridge, with its deck.
                Drawn(Model("Bridge Drawn Out", of =>
                {
                    const int bays = 12;
                    for (int b = 0; b < bays; b++)
                    {
                        float z = b * 2.6f;
                        for (int e = -1; e <= 1; e += 2)
                        {
                            of(bones).Beam(new Vector3(e * 2.2f, -1.6f, z), new Vector3(e * 2.2f, -1.6f, z + 2.6f), 0.5f).Beam(new Vector3(e * 2.2f, 2.2f, z), new Vector3(e * 2.2f, 2.2f, z + 2.6f), 0.5f);
                            of(bones).Beam(new Vector3(e * 2.2f, -1.6f, z), new Vector3(e * 2.2f, 2.2f, z), 0.3f).Beam(new Vector3(e * 2.2f, b % 2 == 0 ? -1.6f : 2.2f, z), new Vector3(e * 2.2f, b % 2 == 0 ? 2.2f : -1.6f, z + 2.6f), 0.26f);
                        }
                        of(bones).Beam(new Vector3(-2.2f, 2.2f, z), new Vector3(2.2f, 2.2f, z), 0.26f);
                        if (Hash(b, salt + 12) > 0.18f) of(plate).Box(new Vector3(0f, -1.5f, z + 1.3f), new Vector3(4.6f, 0.3f, 2.4f));
                    }
                }), 1.9f, 0.88f),
                // A freight train, its trucks pulled one from another.
                Drawn(Model("Freight Drawn Out", of =>
                {
                    for (int k = 0; k < 6; k++)
                    {
                        float z = k * 4.9f;
                        for (int n = 0; n < 4; n++) of(k % 3 == 1 ? pale : plate).Box(new Vector3(0f, 0f, z + n), new Vector3(2.9f, 2.7f, 0.94f));
                        for (int n = 0; n < 5; n++) of(dark).Box(new Vector3(0f, 0f, z - 0.5f + n), new Vector3(3.1f, 2.9f, 0.14f));
                        of(bones).Box(new Vector3(0f, -1.7f, z + 1.5f), new Vector3(1.7f, 0.6f, 4.2f)).Beam(new Vector3(0f, -1.6f, z + 3.4f), new Vector3(0f, -1.6f, z + 4.7f), 0.34f);
                    }
                }), 2f, 0.86f),
                // A wheel out of the machine's own works, side on, one side of it gone.
                Drawn(Model("Wheel Drawn Out", of =>
                {
                    for (int i = 0; i < 26; i++)
                    {
                        float a = i * Tunnel.TwoPi / 34f + 1.1f;
                        var at = new Vector3(0f, 6f * Mathf.Cos(a), 6f + 6f * Mathf.Sin(a));
                        Quaternion q = Quaternion.Euler(a * Mathf.Rad2Deg, 0f, 0f);
                        of(plate).Box(at, new Vector3(2f, 1.3f, 1.25f), q);
                        if (i % 2 == 0) of(dark).Box(at + q * new Vector3(0f, 1.1f, 0f), new Vector3(1.6f, 1.1f, 0.6f), q);
                        if (i % 5 == 2) of(bones).Beam(at, new Vector3(0f, 0f, 6f), 0.7f);
                    }
                    of(dark).Tube(new[] { new Vector3(-1.6f, 0f, 6f), new Vector3(1.6f, 0f, 6f) }, new[] { 1.5f, 1.5f }, 12);
                }), 2f, 0.8f)
            };
        }

        /// <summary>Let them go down beside the lane, each with its thread toward the hole.</summary>
        void Down(int many, float least, float most, int salt)
        {
            Transform[] kinds = Fallen(salt);
            for (int i = 0; i < many; i++)
            {
                float a = i * 2.4f + 0.7f, far = Mathf.Lerp(least, most, Hash(i, salt + 20) * Hash(i, salt + 21));
                Set(Pick(kinds, i), new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * far, (i + 0.6f * Hash(i, salt + 22)) * Span / many, new Vector3(9f * (Hash(i, salt + 23) - 0.5f), 9f * (Hash(i, salt + 24) - 0.5f), 360f * Hash(i, salt + 25)), 0.65f + 0.75f * Hash(i, salt + 26));
            }
        }

        void Splinters(int many, int salt)
        {
            Material metal = Solid(t => t.Rock * 0.42f, 0.08f), glint = Shine(t => t.Accent * 0.5f);
            var kinds = new Transform[3];
            for (int n = 0; n < kinds.Length; n++)
            {
                int k = n;
                kinds[n] = Drawn(Model("Splinter", of =>
                {
                    of(metal).Box(new Vector3(0f, 0f, 1f), new Vector3(0.9f, 0.14f + 0.2f * k, 2f), Quaternion.Euler(0f, 0f, 40f * k)).Box(new Vector3(0.25f, 0.1f, 2.4f), new Vector3(0.4f, 0.3f, 1.8f)).Beam(new Vector3(-0.2f, 0f, 0f), new Vector3(0f, 0f, 5f), 0.16f);
                    if (k == 1) of(glint).Beam(new Vector3(0.1f, 0f, 2f), new Vector3(0f, 0f, 5.2f), 0.09f);
                }), 1.8f, 0.9f);
            }
            for (int i = 0; i < many; i++)
            {
                float a = i * 2.4f;
                Set(Pick(kinds, i), new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (13.6f + 18f * Hash(i, salt)), (i + Hash(i, salt + 1)) * Span / many, new Vector3(6f * (Hash(i, salt + 2) - 0.5f), 6f * (Hash(i, salt + 3) - 0.5f), 360f * Hash(i, salt + 4)), 0.5f + 0.9f * Hash(i, salt + 5));
            }
            Specks(60, Shine(t => t.Accent * 0.7f), new Vector3(0.035f, 0.035f, 0.7f), Vector3.zero, 32f, 1.12f, salt + 6);
        }

        void Fall()
        {
            Down(17, 15f, 44f, 1620);
            Splinters(40, 1650);
        }

        // ---------------------------------------------------------------- the hoop and the chains

        /// <summary>The way in: a hoop of the lane, still upright, with everything on its far side drawn away in points.</summary>
        async void DrawnHoop()
        {
            Material plate = Solid(t => t.Rock * 0.5f, 0.07f, Surface.Plate, 5f), dark = Solid(t => t.Rock * 0.22f, 0.05f), glint = Shine(t => t.Accent * 0.9f);
            await Slices.Breath;
            Portal(Model("Drawn Hoop", of =>
            {
                const int round = 30;
                for (int i = 0; i < round; i++)
                {
                    float a = i * Tunnel.TwoPi / round, b = (i + 1) * Tunnel.TwoPi / round, m = (a + b) * 0.5f;
                    Quaternion q = Quaternion.Euler(0f, 0f, m * Mathf.Rad2Deg);
                    of(plate).Box(Around(m, 16.6f, 0f), new Vector3(2.6f, 3.36f, 2.6f), q).Box(Around(m, 18.4f, 0.4f), new Vector3(1.2f, 2.6f, 1.6f), q);
                    of(dark).Beam(Around(a, 16.6f, -1.4f), Around(b, 16.6f, -1.4f), 0.5f);
                    if (i % 3 == 0) of(glint).Beam(Around(a, 15.2f, -1.35f), Around(b, 15.2f, -1.35f), 0.14f);
                    // Each tooth runs out to a point, some of them a long way.
                    float reach = 7f + 22f * Hash(i, 1660) * Hash(i, 1661);
                    of(i % 2 == 0 ? plate : dark).Tube(new[] { Around(m, 16.8f, 1f), Around(m, 16.7f, 1f + reach * 0.25f), Around(m, 16.2f, 1f + reach * 0.6f), Around(m, 15.6f, 1f + reach) }, new[] { 1.5f, 0.8f, 0.28f, 0f }, 7);
                }
            }));
        }

        async void Chains()
        {
            Material iron = Solid(t => t.Rock * 0.38f, 0.06f, Surface.Plate, 3f), worn = Solid(t => t.Rock * 0.6f, 0.1f), dark = Solid(t => t.Rock * 0.2f, 0.05f, Surface.Plate, 4f);
            // Links, each a stud link as long as a ship, turned a quarter from the one before.
            Transform length = Model("Anchor Chain", of =>
            {
                const float link = Span / 32f;
                for (int k = 0; k < 4; k++)
                {
                    Vector3 mid = new Vector3(2.3f, 0f, (k - 1.5f) * link);
                    Vector3 wide = k % 2 == 0 ? Vector3.right : Vector3.up;
                    const int n = 16;
                    var p = new Vector3[n + 1];
                    var r = new float[n + 1];
                    for (int i = 0; i <= n; i++)
                    {
                        float a = i * Tunnel.TwoPi / n;
                        p[i] = mid + wide * (1.75f * Mathf.Sin(a)) + Vector3.forward * (3.1f * Mathf.Cos(a) + 1.25f * Mathf.Sign(Mathf.Cos(a)) * Mathf.Min(1f, 3f * Mathf.Abs(Mathf.Cos(a))));
                        r[i] = 0.62f + 0.1f * Mathf.Abs(Mathf.Cos(a));
                    }
                    of(k == 1 ? worn : iron).Tube(p, r, 8);
                    of(iron).Beam(mid - wide * 1.6f, mid + wide * 1.6f, 0.6f);
                }
            }, iron, worn);
            // Six of them, as the machine has six anchors; two have parted, and only the ends of them are here.
            var one = new[] { length };
            int made = 0;
            for (int c = 0; c < 6; c++)
            {
                await Slices.Breath;
                bool big = c % 2 == 1;
                int many = big ? 5 : 8;
                for (int i = 0; i < many; i++)
                {
                    if ((c == 2 || c == 5) && i % many >= many - 3 + (big ? 1 : 0)) continue;
                    Flank(Pick(one, made++), c * Mathf.PI / 3f + 0.42f, big ? 25f : 16f, (i + 0.16f * c) * Span / many, big ? 1.6f : 1f);
                }
            }
            // The plates they are made fast to, and what has been caught in them on the way.
            Transform block = Model("Anchor Plate", of =>
            {
                of(dark).Box(new Vector3(3f, 0f, 0f), new Vector3(4f, 9f, 9f)).Box(new Vector3(6.5f, 0f, 0f), new Vector3(3f, 6f, 13f));
                for (int e = -1; e <= 1; e += 2)
                {
                    of(iron).Box(new Vector3(1f, e * 3f, 0f), new Vector3(1.6f, 1.1f, 7f)).Tube(new[] { new Vector3(1.4f, e * 4.4f, 0f), new Vector3(1.4f, e * 1.4f, 0f) }, new[] { 1.7f, 1.7f }, 12);
                    for (int k = -1; k <= 1; k += 2) Girders(of(iron), new Vector3(7f, e * 2.4f, k * 4f), new Vector3(24f, e * 7f, k * 9f), 1.6f, 0.3f, 7);
                }
            });
            one = new[] { block };
            await Slices.Breath;
            for (int i = 0; i < 5; i++) Flank(Pick(one, i), i * 2.09f + 0.95f, 17f + 6f * Hash(i, 1670), (i + 0.5f) * Span / 5f, 0.9f);
            Down(9, 17f, 40f, 1680);
            Splinters(24, 1710);
        }

        // ---------------------------------------------------------------- the last shackle and the Horizon

        /// <summary>The way in: the shackles of the last ring, burst, six of them round the way with their bolts drawn.</summary>
        async void LastShackle()
        {
            Material iron = Solid(t => t.Rock * 0.42f, 0.07f, Surface.Plate, 4f), dark = Solid(t => t.Rock * 0.2f, 0.05f), hot = Shine(t => Ember * 0.75f);
            await Slices.Breath;
            Portal(Model("Burst Shackles", of =>
            {
                for (int s = 0; s < 6; s++)
                {
                    float mid = s * Mathf.PI / 3f + 0.42f, sweep = 0.34f + 0.1f * Hash(s, 1720);
                    const int n = 7;
                    for (int i = 0; i < n; i++)
                    {
                        float a = mid + sweep * ((i + 0.5f) / n * 2f - 1f), flare = 2.4f * Mathf.Pow(Mathf.Abs(i - 3) / 3f, 2f);
                        Quaternion q = Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg);
                        of(iron).Box(Around(a, 17.4f + flare, 0f), new Vector3(3.6f, 2f * sweep / n * 17.8f, 5f), q);
                        of(dark).Box(Around(a, 19.8f + flare, 0f), new Vector3(1.4f, 2f * sweep / n * 14f, 6.4f), q);
                        if (i == 0 || i == n - 1) of(hot).Box(Around(a + (i == 0 ? -0.5f : 0.5f) * 2f * sweep / n, 17.4f + flare, 0f), new Vector3(2.6f, 0.2f, 3.6f), q);
                    }
                    for (int k = -1; k <= 1; k += 2) of(dark).Tube(new[] { Around(mid, 21f, k * 1.6f), Around(mid + 0.03f, 30f, k * 2.4f), Around(mid + 0.08f, 44f, k * 5f) }, new[] { 1.1f, 0.8f, 0.6f }, 10);
                }
            }));
        }

        /// <summary>All that is left of anything here: threads, side by side, every one of them pointing the same way.</summary>
        async void Threads()
        {
            Material metal = Solid(t => t.Rock * 0.46f, 0.1f), dim = Solid(t => t.Rock * 0.24f, 0.06f), lit = Shine(t => t.Accent * 0.42f);
            var kinds = new Transform[4];
            for (int n = 0; n < kinds.Length; n++)
            {
                await Slices.Breath;
                int salt = 1730 + n * 6, kind = n;
                kinds[n] = Model("Thread", of =>
                {
                    int strands = 2 + kind;
                    for (int s = 0; s < strands; s++)
                    {
                        const int knots = 10;
                        var p = new Vector3[knots + 1];
                        var r = new float[knots + 1];
                        float from = 12f * Hash(s, salt), length = 26f + 14f * Hash(s, salt + 1), a = s * 2.4f, off = 0.3f + 0.9f * Hash(s, salt + 2);
                        for (int k = 0; k <= knots; k++)
                        {
                            float u = k / (float)knots, side = off * (1f - 0.8f * u);
                            p[k] = new Vector3(Mathf.Cos(a + u) * side, Mathf.Sin(a + u) * side, from + length * u - 20f);
                            r[k] = (0.34f - 0.06f * s) * Mathf.Pow(1f - u, 0.7f) * (0.75f + 0.5f * Hash(k, salt + 3 + s)) + 0.015f;
                        }
                        of(s == 0 ? metal : s == 3 ? lit : dim).Tube(p, r, 7);
                        // Whatever it was is still to be seen at the near end.
                        of(s % 2 == 0 ? metal : dim).Box(p[0], new Vector3(1.1f, 0.5f, 2.2f) * (0.7f + 0.5f * Hash(s, salt + 5)), Quaternion.Euler(10f, 14f, 60f * s));
                    }
                }, metal, dim);
            }
            for (int i = 0; i < 30; i++)
            {
                await Slices.Breath;
                float a = i * 2.4f + 0.2f;
                Set(Pick(kinds, i), new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (14f + 24f * Hash(i, 1760) * Hash(i, 1761)), (i + Hash(i, 1762)) * Span / 30f, new Vector3(3f * (Hash(i, 1763) - 0.5f), 3f * (Hash(i, 1764) - 0.5f), 360f * Hash(i, 1765)), 0.8f + 0.6f * Hash(i, 1766));
            }
            Down(5, 27f, 46f, 1770);
            Specks(50, Shine(t => t.Accent * 0.6f), new Vector3(0.03f, 0.03f, 1.1f), Vector3.zero, 34f, 1.2f, 1800);
        }
    }
}
