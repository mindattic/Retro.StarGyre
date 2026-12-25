using System;
using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Stage 63, Holding Pattern (RSG-T279): the ring of forty thousand ships, from the newest to where it is held. The Paying
    /// Lanes, ship behind ship on hawsers with the Cordon's meters between them, each lane going at its own pace, and the ring itself
    /// bending away round a dark world. Through the arrears boom to the Old Berths, where those that ran out of money lie rafted
    /// hull to hull under years of frost. And through a coil's own core to the Tether Works that are supposed to hold it all up:
    /// field coil after field coil, dusted over, their cables hanging, never once powered.
    /// </summary>
    public sealed class HoldingPattern : Wrought
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() => Biomes.Own<HoldingPattern>(63);

        static readonly Color Amber = new Color(1f, 0.66f, 0.26f), Rime = new Color(0.66f, 0.78f, 0.86f), Copper = new Color(0.5f, 0.3f, 0.2f), Verdigris = new Color(0.3f, 0.42f, 0.36f);
        District lanes, berths, works;
        Transform loose;

        protected override District[] Course() => new[]
        {
            lanes = new District
            {
                Name = "The Paying Lanes",
                Look = t =>
                {
                    t.Rock = new Color(0.48f, 0.5f, 0.53f); t.Accent = Amber;
                    t.Fog = new Color(0.1f, 0.142f, 0.175f); t.Background = new Color(0.031f, 0.047f, 0.063f); t.FogStart = 40f; t.FogEnd = 190f;
                },
                Air = new Surrounds.Place { Banks = 22, Thick = 0.18f, Size = 40f, Pale = 0.1f },
                Build = Lanes, Mark = Ring
            },
            berths = new District
            {
                Name = "The Old Berths", From = 0.31f,
                Look = t =>
                {
                    t.Rock = new Color(0.36f, 0.42f, 0.48f); t.Accent = new Color(0.62f, 0.86f, 1f);
                    t.Fog = new Color(0.19f, 0.26f, 0.33f); t.Background = new Color(0.075f, 0.11f, 0.15f); t.FogStart = 30f; t.FogEnd = 160f;
                },
                Air = new Surrounds.Place { Banks = 34, Thick = 0.3f, Size = 28f, Pale = 0.4f },
                Gate = Boom, Build = Berths, Mark = Raft
            },
            works = new District
            {
                Name = "The Tether Works", From = 0.63f,
                Look = t =>
                {
                    t.Rock = new Color(0.46f, 0.45f, 0.39f); t.Accent = new Color(0.86f, 0.84f, 0.62f);
                    t.Fog = new Color(0.215f, 0.21f, 0.165f); t.Background = new Color(0.095f, 0.093f, 0.07f); t.FogStart = 36f; t.FogEnd = 172f;
                },
                Air = new Surrounds.Place { Banks = 28, Thick = 0.26f, Size = 30f, Pale = 0.24f },
                Gate = Core, Build = Works, Mark = Anchorage
            }
        };

        protected override void Going(float dt)
        {
            // What was cut hangs from the drum and swings a little, slowly; the drum itself has never turned.
            if (Marked == works) loose.localRotation = Quaternion.Euler(0f, 0f, 1.6f * Mathf.Sin(Clock * 0.31f));
        }

        // ---------------------------------------------------------------- the Paying Lanes

        void Lanes()
        {
            Material cable = Solid(t => t.Rock * 0.34f, 0.08f, Surface.Plate, 3f), casing = Solid(t => t.Rock * 0.62f, 0.09f, Surface.Plate, 5f), dark = Solid(t => t.Rock * 0.26f, 0.07f, Surface.Plate, 4f), rust = Solid(t => new Color(0.4f, 0.25f, 0.18f), 0.09f, Surface.Plate, 6f), hazard = Solid(t => new Color(0.52f, 0.43f, 0.16f), 0.1f, Surface.Hazard, 2.4f);
            Material lamp = Shine(t => Amber * 1.5f), far = Shine(t => Amber * 0.9f);
            // A lane: where round us, how near its ships come, how many and how long, how fast it goes and which way they point.
            (float deg, float gap, int many, float length, float mul, float turn)[] lane =
            {
                (206f, 14.4f, 7, 15f, 1f, 0f), (334f, 14.4f, 6, 18f, 1.22f, 0f), (268f, 17f, 6, 19f, 0.86f, 180f),
                (27f, 18f, 5, 22f, 1.12f, 0f), (152f, 18f, 5, 21f, 0.9f, 180f), (92f, 25f, 4, 28f, 1.05f, 0f)
            };
            string[] family = { "StriderOx", "VoidWhale", "ForceBadger", "CosmicShark", "GalacticLeopard", "ProtonLegacy", "CraizanStar", "MeteorMantis", "AstroEagle" };
            for (int n = 0; n < lane.Length; n++)
            {
                var l = lane[n];
                float a = l.deg * Mathf.Deg2Rad, reel = l.gap + l.length * 0.95f + 3f;
                Vector2 on = Around(a, reel, 0f), way = Around(a, 1f, 0f);
                // The hawser itself, three strands laid round one another.
                Length[] rope = Loft("Hawser", Span / 6f, 12, r =>
                {
                    var p = new Vector2[13];
                    for (int i = 0; i < 13; i++) { float at = i / 12f * Tunnel.TwoPi, wave = 0.62f + 0.14f * Mathf.Cos(at * 3f - r / 12f * Tunnel.TwoPi * 3f); p[i] = on + new Vector2(Mathf.Cos(at), Mathf.Sin(at)) * wave; }
                    return p;
                }, new[] { cable }, (r, e) => 0, -1f);
                foreach (Length one in rope) Smooth(one.Mesh);
                for (int i = 0; i < l.many; i++)
                {
                    int seed = n * 11 + i;
                    float z = (i + 0.3f * Hash(seed, 6301)) * Span / l.many, length = l.length * (0.8f + 0.2f * Hash(seed, 6302));
                    // The shackle she rides on: a block on the hawser, and a bridle from it to her bow and her stern.
                    Transform node = Node("Held Ship", Vector3.zero);
                    Item it = Moored(node, family[(seed * 5 + n) % family.Length], seed, seed % 4 == 1 ? Livery.Red : seed % 3 == 0 ? Livery.Blue : Livery.Grey, length, 1.2f, a, l.gap, z, l.turn, l.mul);
                    Vector3 block = on - (Vector2)it.Pos;
                    Dressed(node, "Shackle", of =>
                    {
                        Slab(of(casing), block, new Vector3(2.4f, 2.4f, 4.4f), 0.6f);
                        for (int e = -1; e <= 1; e += 2) { of(cable).Beam(Vector3.forward * e * length * 0.36f, block + Vector3.forward * e * 1.6f, 0.26f); of(dark).Tube(new[] { block + Vector3.forward * e * 2f, block + Vector3.forward * e * 2.8f }, new[] { 1.5f, 1.1f }, 10); }
                        of(lamp).Box(block - (Vector3)way * 1.4f, new Vector3(0.6f, 0.6f, 1.2f), Quaternion.Euler(0f, 0f, l.deg));
                    });
                    Lantern(node, block - (Vector3)way * 2f + Vector3.back * 1.5f, 5f, Amber * 0.5f, Hash(seed, 6303), 0.45f);
                }
                // Between the ships, what counts the hours: a meter clamped on the hawser with its drums and its lit slot.
                for (int i = 0; i < 2; i++)
                {
                    Transform meter = Model("Meter", of =>
                    {
                        Slab(of(casing), new Vector3(2.4f, 0f, 0f), new Vector3(5f, 4.4f, 6f), 0.9f);
                        for (int e = -1; e <= 1; e += 2) { Slab(of(hazard), new Vector3(3.4f, 0f, e * 3.6f), new Vector3(3.4f, 3f, 0.9f), 0.3f); of(dark).Tube(new[] { new Vector3(0.6f, e * 2.4f, -2.4f), new Vector3(0.6f, e * 2.4f, 2.4f) }, new[] { 0.9f, 0.9f }, 10); }
                        for (int k = 0; k < 5; k++) of(dark).Box(new Vector3(-0.2f, 0f, -2f + k), new Vector3(0.4f, 1.9f, 0.7f));
                        of(lamp).Box(new Vector3(-0.3f, -1.5f, 0f), new Vector3(0.3f, 0.34f, 4.4f));
                        of(dark).Beam(new Vector3(4.6f, 0f, 0f), new Vector3(9f, 0f, 0f), 0.3f); of(lamp).Box(new Vector3(9.2f, 0f, 0f), new Vector3(0.5f, 0.5f, 0.5f));
                    });
                    Flank(meter, a, reel - 3.4f, (i + 0.18f * n + 0.35f) * Span / 2f);
                }
            }

            // Beyond them the ranks: a dozen on a line, line beside line, to the edge of sight.
            var ranks = new Transform[4];
            for (int n = 0; n < ranks.Length; n++)
            {
                int kind = n;
                ranks[n] = Model("Rank", of =>
                {
                    for (int i = 0; i < 12; i++)
                    {
                        int seed = kind * 20 + i;
                        float z = (i - 5.5f) * 9f, size = 6f + 4.5f * Hash(seed, 6310);
                        var at = new Vector3(2f * Hash(seed, 6311), 8f * (i % 2) + 1.5f * Hash(seed, 6312), z);
                        Hulk(of(i % 5 == 2 ? rust : casing), of(dark), at, Quaternion.Euler(0f, kind % 2 * 180f, 0f), size, seed);
                        of(cable).Beam(at + Vector3.up * 0.6f, new Vector3(1f, 5f, z), 0.12f);
                        if (i % 3 == kind % 3) of(far).Box(at + new Vector3(0f, size * 0.24f, 0f), Vector3.one * 0.5f);
                    }
                    of(cable).Beam(new Vector3(1f, 5f, -54f), new Vector3(1f, 5f, 54f), 0.3f);
                });
            }
            for (int i = 0; i < 26; i++)
            {
                float a = (i * 0.382f + 0.03f) * Tunnel.TwoPi, r = 58f + 44f * Hash(i, 6320);
                Item it = Aim(Stream(Pick(ranks, i), Around(a, r, Back + (i + 0.5f) * Span / 26f)));
                it.Mul = 0.92f + 0.05f * (i % 4);
            }
            Specks(70, Shine(t => Color.Lerp(t.Fog, Color.white, 0.4f)), new Vector3(0.05f, 0.05f, 0.05f), Vector3.zero, 32f, 1f, 6330);
        }

        /// <summary>The landmark of the lanes: a dark world and the ring round it, every grain of it a ship that is paying.</summary>
        Transform Ring()
        {
            Transform end = Node("The Ring", Vector3.zero);
            Material world = Ramp(t => t.Background * 0.7f, t => Color.Lerp(t.Background, t.Fog, 0.7f), t => new Color(0.24f, 0.33f, 0.38f), t => new Color(0.52f, 0.62f, 0.64f));
            var at = new Vector3(-22f, -20f, 26f);
            const float r = 50f;
            Vector3 sun = new Vector3(0.72f, 0.5f, -0.42f).normalized;
            Quaternion tilt = Quaternion.Euler(-17f, 0f, 20f);
            Planet(end, "held world", at, r, 0.4f, world, p =>
            {
                // Bands of cloud drawn out along its turn, the night side nearly black, and the ring's own shadow across it.
                Vector3 q = Quaternion.Inverse(tilt) * p;
                float day = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-0.05f, 0.95f, Vector3.Dot(p, sun))), band = Modelling.Noise(new Vector3(q.x * 0.9f, q.y * 9f, q.z * 0.9f), 21f) + 0.5f * Modelling.Noise(new Vector3(q.x * 2.4f, q.y * 21f, q.z * 2.4f), 47f);
                float shade = Mathf.Abs(q.y - 0.17f) < 0.045f ? 0.35f : 1f;
                return 0.04f + day * (0.62f + 0.36f * band) * shade;
            });
            var cut = new[] { new Sculpt(), new Sculpt(), new Sculpt(), new Sculpt() };
            for (int i = 0; i < 1500; i++)
            {
                float a = Hash(i, 6340) * Tunnel.TwoPi, u = Hash(i, 6341), lane = Mathf.Floor(u * 9f) / 9f + 0.05f * Hash(i, 6342), out01 = r * (1.36f + 0.92f * lane);
                Vector3 flat = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * out01, p = tilt * flat;
                p.z *= 0.4f;
                p += at;
                // In the world's shadow they are lost but for their lamps.
                bool dark = Vector3.Dot(flat.normalized, Quaternion.Inverse(tilt) * -sun) > 0.55f;
                bool lamp = Hash(i, 6343) > 0.86f;
                float size = Mathf.Lerp(0.5f, 1.5f, Hash(i, 6344) * Hash(i, 6345)) * (Mathf.Sin(a) < 0f ? 1.2f : 0.8f);
                cut[lamp ? 3 : dark ? 0 : 1 + (int)(Hash(i, 6346) * 1.99f)].Box(p, lamp ? Vector3.one * size * 0.7f : new Vector3(size * 2.6f, size * 0.5f, size * 0.6f), tilt * Quaternion.Euler(0f, -a * Mathf.Rad2Deg + 90f, 0f));
            }
            Material[] mat = { Distant(t => Color.Lerp(t.Background, t.Fog, 0.75f)), Distant(t => new Color(0.36f, 0.42f, 0.45f)), Distant(t => new Color(0.62f, 0.66f, 0.66f)), Distant(t => Amber * 1.05f) };
            for (int i = 0; i < 4; i++) MeshKit.Child(end, "ring", cut[i].Done("ring"), mat[i], Vector3.zero, Vector3.zero);
            return end;
        }

        // ---------------------------------------------------------------- the Old Berths

        /// <summary>The boom the Cordon lets down behind those who stop paying: a clad frame with hulls run up against it.</summary>
        void Boom()
        {
            Material core = Solid(t => t.Rock * 0.2f, 0.06f, Surface.Plate, 5f), clad = Solid(t => t.Rock * 0.5f, 0.09f, Surface.Plate, 9f), pale = Solid(t => t.Rock * 0.66f, 0.1f, Surface.Plate, 9f), stripe = Solid(t => new Color(0.5f, 0.41f, 0.15f), 0.1f, Surface.Hazard, 3f), frost = Solid(t => Rime * 0.62f, 0.14f, Surface.Ice, 7f), rust = Solid(t => new Color(0.32f, 0.23f, 0.2f), 0.09f, Surface.Plate, 6f);
            Material red = Shine(t => new Color(1f, 0.3f, 0.2f) * 1.4f);
            Transform g = Node("Arrears Boom", Vector3.zero);
            float Hole(float a) => Square(a, 16f, 15.4f, 7f);
            Mass(g, new[] { core }, (a, u) => Hole(a), -5f, 6f, 96f, 70f, 64f, 0f, (a, r, face) => 0, 48);
            Dressed(g, "Boom Works", of =>
            {
                Cladding(of(clad), of(pale), a => Hole(a) + 4f, 92f, 62f, 58f, -5.4f, 11f, 7.4f, 6350);
                // The frame of the opening, and the boom's two leaves drawn back either side of it on their racks.
                for (int s = -1; s <= 1; s += 2)
                {
                    Slab(of(stripe), new Vector3(s * 18.4f, 0f, -8f), new Vector3(4f, 38f, 5f), 1f); Slab(of(pale), new Vector3(0f, s * 18f, -8f), new Vector3(33f, 4f, 5f), 1f);
                    for (int k = 0; k < 4; k++) { Lattice(of(clad), new Vector3(s * 21f, -13.5f + 9f * k, -9f), new Vector3(s * 62f, -13.5f + 9f * k, -9f), 2.6f, 0.5f, 11); of(rust).Tube(new[] { new Vector3(s * 26f, -9f + 9f * k, -8f), new Vector3(s * 56f, -9f + 9f * k, -8f) }, new[] { 0.7f, 0.7f }, 8); }
                    for (int k = 0; k < 3; k++) of(red).Box(new Vector3(s * 18.4f, -11f + 11f * k, -10.7f), new Vector3(0.9f, 2.6f, 0.3f));
                    for (int k = 0; k < 9; k++) of(frost).Lump(new Vector3(s * (20f + 5.2f * k), 21f + 1.4f * Hash(k, 6351 + s), -8.4f), new Vector3(3.6f, 0.9f + 0.7f * Hash(k, 6353), 3f), Quaternion.identity, 0.12f);
                }
                for (int k = 0; k < 7; k++) of(frost).Lump(new Vector3((k - 3f) * 5f, 20.3f, -8.2f), new Vector3(3.6f, 0.7f, 2.6f), Quaternion.identity, 0.12f);
                // Hulls drifted against it over the years, bows to the plate.
                for (int i = 0; i < 16; i++)
                {
                    float a = (i + 0.4f * Hash(i, 6354)) * Tunnel.TwoPi / 16f, r = 38f + 17f * Hash(i, 6355);
                    Hulk(of(i % 3 == 0 ? rust : clad), of(core), Around(a, r, -19f - 4f * Hash(i, 6356)), Quaternion.Euler(30f * (Hash(i, 6357) - 0.5f), 40f * (Hash(i, 6358) - 0.5f), 360f * Hash(i, 6359)), 24f, i + 900);
                }
            });
            Portal(g);
        }

        void Berths()
        {
            Material dark = Solid(t => t.Rock * 0.3f, 0.07f, Surface.Plate, 5f), trim = Solid(t => t.Rock * 0.66f, 0.1f, Surface.Plate, 6f), frost = Solid(t => Rime * 0.6f, 0.16f, Surface.Ice, 6f), line = Solid(t => Color.Lerp(t.Rock, Rime, 0.5f) * 0.46f, 0.1f), dead = Solid(t => t.Background * 0.7f, 0.02f);
            Material[] hulls = { Solid(t => new Color(0.27f, 0.33f, 0.39f), 0.09f, Surface.Plate, 8f), Solid(t => new Color(0.37f, 0.31f, 0.3f), 0.09f, Surface.Plate, 8f), Solid(t => new Color(0.24f, 0.34f, 0.35f), 0.09f, Surface.Plate, 8f), Solid(t => new Color(0.4f, 0.42f, 0.42f), 0.09f, Surface.Plate, 8f) };
            // Ships as they were left: a little by the head, a little over, frost lying thick on whatever faced up.
            var kinds = new Transform[6];
            for (int n = 0; n < kinds.Length; n++)
            {
                int kind = n % 4;
                Transform ship = Taken(kind, hulls[n % 4], dark, trim, dead, n >= 4);
                float w = kind == 2 ? 3.6f : 4.6f, deck = 0.55f * (kind == 1 ? 4.4f : 3.4f);
                Dressed(ship, "Frost", of =>
                {
                    Sculpt f = of(frost);
                    for (int i = 0; i < 9; i++) { float z = -14f + 4.1f * i; if (n >= 4 && z < -3f) continue; f.Lump(new Vector3(w * 0.5f * (Hash(i + 9 * n, 6361) - 0.5f), deck + 0.15f + (z > 13f ? 0.16f * (z - 12f) : 0f), z), new Vector3(w * 0.78f, 0.5f + 0.5f * Hash(i + 9 * n, 6362), 2.9f), Quaternion.identity, 0.13f, 10, 5); }
                    for (int s = -1; s <= 1; s += 2) for (int i = 0; i < 7; i++) f.Lump(new Vector3(s * w * 1.03f, 0.62f, -12f + 3.8f * i), new Vector3(0.7f, 0.34f, 2.2f), Quaternion.identity, 0.15f, 7, 4);
                });
                Transform berth = Node("Old Berth", Vector3.zero);
                ship.SetParent(berth, false);
                ship.localPosition = new Vector3(5.6f, 0f, 0f);
                ship.localRotation = Quaternion.Euler(5f * (Hash(n, 6363) - 0.5f), n % 2 * 180f, 9f * (Hash(n, 6364) - 0.3f));
                Dressed(berth, "Lashings", of =>
                {
                    // Fast to the next above: hawsers, fenders, and a gangway somebody rigged.
                    for (int e = -1; e <= 1; e += 2)
                    {
                        Slung(of(line), new Vector3(3f, 2f, e * 9f), new Vector3(4.6f, 15f, e * 6f), 0f, 0.17f, 2); Slung(of(line), new Vector3(7f, 2f, e * 9f), new Vector3(6f, 15f, e * 12f), 0f, 0.17f, 2);
                        of(dark).Tube(new[] { new Vector3(5.6f, -5f, e * 5f), new Vector3(5.6f, -7.6f, e * 5f) }, new[] { 1.3f, 1.3f }, 9);
                    }
                    if (n % 3 == 0) { Lattice(of(trim), new Vector3(2.6f, 2.6f, 1f), new Vector3(3.6f, 14f, 8f), 1.1f, 0.18f, 7); }
                });
                Weld(berth);
                kinds[n] = berth;
            }
            for (int i = 0, tier = -1; tier <= 1; tier++)
                for (int k = 0; k < 10; k++, i++) Beside(Pick(kinds, i), k % 2 == 0 ? 1f : -1f, tier * 16.5f - 1f, 14.2f + 2.4f * Hash(i, 6365) + Mathf.Abs(tier) * 0.8f, (k / 2 + 0.25f * (k % 2) + 0.33f * (tier + 1)) * Span / 5f);
            // Behind those the big ones, and rows shut in above and below.
            for (int i = 30; i < 46; i++) Beside(Pick(kinds, i), i % 2 == 0 ? 1f : -1f, (i / 2 % 3 - 1) * 27f, 33f, (i / 2 + 0.4f * (i % 2)) * Span / 8f, 1.6f);
            for (int i = 46; i < 58; i++)
            {
                Transform t = Pick(kinds, i);
                t.localRotation = Quaternion.identity;
                Aim(Stream(t, new Vector3(-5.6f + 13f * ((i / 2 % 3) - 1), i % 2 == 0 ? -31f : 32f, Back + (i / 2 + 0.5f) * Span / 6f % Span)));
            }
            // Lines carried right across, iced as thick as an arm.
            Transform[] over =
            {
                Model("Iced Lines", of =>
                {
                    for (int k = 0; k < 4; k++)
                    {
                        Vector3 a = new Vector3(-21f, 19f + 2.6f * k, -6f + 3f * k), b = new Vector3(21f, 22f - 1.2f * k, 5f - 4f * k);
                        Slung(of(line), a, b, 1.6f, 0.15f, 9);
                        for (int i = 1; i < 12; i++) { float u = i / 12f; of(frost).Tube(new[] { Vector3.Lerp(a, b, u) + Vector3.down * (6.4f * u * (1f - u)), Vector3.Lerp(a, b, u) + Vector3.down * (6.4f * u * (1f - u) + 0.6f + 1.1f * Hash(i + 12 * k, 6366)) }, new[] { 0.16f, 0f }, 5); }
                    }
                })
            };
            for (int i = 0; i < 7; i++) Astride(Pick(over, i), (i + 0.4f) * Span / 7f);
            Specks(150, Shine(t => Color.Lerp(t.Fog, Rime, 0.65f)), new Vector3(0.05f, 0.05f, 0.05f), new Vector3(20f, 30f, 0f), 24f, 1f, 6370);
        }

        /// <summary>The landmark of the Berths: the raft they have all grown into, a hill of hulls with one lit window left in it.</summary>
        Transform Raft()
        {
            Transform end = Node("The Raft", Vector3.zero);
            Material[] near = Tones(6, t => t.Background * 0.8f, t => Color.Lerp(t.Rock, Rime, 0.7f) * 0.92f), far = Tones(4, t => Color.Lerp(t.Background, t.Fog, 0.6f), t => Color.Lerp(t.Fog, Rime, 0.3f));
            Shape(end, "far raft", far, s =>
            {
                for (int i = 0; i < 70; i++) { float x = (i - 35f) * 3.6f, y = 13f * Mathf.Exp(-x * x / 2600f) + 5f * Hash(i, 6380) - 8f; Hulk(s, s, new Vector3(x, y, 20f), Quaternion.Euler(26f * (Hash(i, 6381) - 0.5f), 90f + 60f * (Hash(i, 6382) - 0.5f), 30f * (Hash(i, 6383) - 0.5f)), 22f, i + 300); }
                Slab(s, new Vector3(0f, -32f, 26f), new Vector3(270f, 40f, 6f), 2f);
            });
            Shape(end, "near raft", near, s =>
            {
                for (int i = 0; i < 90; i++)
                {
                    float u = Hash(i, 6384), x = (u - 0.5f) * 210f, hill = 26f * Mathf.Exp(-(x - 24f) * (x - 24f) / 700f) + 12f * Mathf.Exp(-(x + 52f) * (x + 52f) / 500f), y = Mathf.Lerp(-46f, -17f + hill, Mathf.Sqrt(Hash(i, 6385)));
                    // The higher they lie the steeper they were pushed up.
                    Hulk(s, s, new Vector3(x, y, 8f - 6f * Hash(i, 6386)), Quaternion.Euler(-10f - 34f * Hash(i, 6387) * (y > -14f ? 1.5f : 0.6f), (Hash(i, 6388) > 0.5f ? 90f : -90f) + 70f * (Hash(i, 6389) - 0.5f), 40f * (Hash(i, 6390) - 0.5f)), 25f + 12f * Hash(i, 6391), i + 400);
                }
            }, 0.06f);
            Dressed(end, "Lit Window", of => of(Distant(t => Amber * 1.1f)).Box(new Vector3(31f, 4.4f, -8f), new Vector3(1.3f, 0.8f, 0.4f)));
            Lit(end, new Vector3(31f, 4.4f, -9f), 13f, 13f, Amber, 0.34f);
            return end;
        }

        // ---------------------------------------------------------------- the Tether Works

        /// <summary>The way into the works is through the core of a coil: windings as thick as a tunnel's lining, held in yokes.</summary>
        void Core()
        {
            Material core = Solid(t => t.Rock * 0.22f, 0.06f, Surface.Plate, 5f), clad = Solid(t => t.Rock * 0.52f, 0.09f, Surface.Plate, 9f), pale = Solid(t => t.Rock * 0.68f, 0.1f, Surface.Plate, 9f), wound = Solid(t => Copper * 0.8f, 0.1f, Surface.Plate, 3f), old = Solid(t => Color.Lerp(Copper, Verdigris, 0.75f) * 0.8f, 0.1f, Surface.Plate, 3f);
            Transform g = Node("Coil Core", Vector3.zero);
            Mass(g, new[] { core }, (a, u) => 16.2f, -11f, 11f, 96f, 70f, 64f, 0f, (a, r, face) => 0, 48);
            Dressed(g, "Core Works", of =>
            {
                Cladding(of(clad), of(pale), a => 30f, 92f, 62f, 58f, -11.4f, 12f, 8f, 6400);
                for (int k = 0; k < 13; k++) Round(of(k % 5 == 3 ? old : wound), 15.7f, -11.4f + 1.9f * k, 0.98f, 0f, Tunnel.TwoPi, 48, 8);
                // The head of the winding, three layers of it standing proud of the face, and eight yokes over them.
                for (int k = 0; k < 3; k++) Round(of(k == 1 ? old : wound), 19.4f + 3.6f * k, -13.4f + 0.7f * k, 1.9f, 0f, Tunnel.TwoPi, 48, 10);
                for (int i = 0; i < 8; i++)
                {
                    float a = (i + 0.5f) * Tunnel.TwoPi / 8f;
                    Quaternion q = Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg);
                    Slab(of(clad), Around(a, 25.6f, -15f), new Vector3(14f, 5f, 5.4f), 1.2f, q); Slab(of(pale), Around(a, 34f, -14f), new Vector3(6f, 9f, 7f), 1.4f, q);
                    for (int e = -1; e <= 1; e += 2) for (int k = 0; k < 2; k++) of(core).Rod(Around(a, 22f + 7f * k, -17.6f) + q * new Vector3(0f, e * 1.5f, 0f), Around(a, 22f + 7f * k, -18.4f) + q * new Vector3(0f, e * 1.5f, 0f), 0.7f, 6);
                }
            });
            Portal(g);
        }

        void Works()
        {
            Material iron = Solid(t => t.Rock * 0.32f, 0.07f, Surface.Plate, 5f), casing = Solid(t => t.Rock * 0.62f, 0.09f, Surface.Plate, 7f), dust = Solid(t => Color.Lerp(t.Rock, t.Fog, 0.3f) * 0.82f, 0.1f, Surface.Sand, 6f), wound = Solid(t => Copper * 0.78f, 0.1f, Surface.Plate, 2.6f), old = Solid(t => Color.Lerp(Copper, Verdigris, 0.8f) * 0.8f, 0.1f, Surface.Plate, 2.6f), black = Solid(t => t.Background * 0.5f, 0.03f), sheet = Solid(t => new Color(0.5f, 0.49f, 0.42f) * 0.8f, 0.1f, Surface.Sand, 4f);
            const int Hoops = 6;
            // A field coil round the lane: its winding in one clean ring, eight yokes, and the bus bars that were to feed it, ending in air.
            var coils = new Transform[3];
            for (int n = 0; n < coils.Length; n++)
            {
                int kind = n;
                coils[n] = Model("Field Coil", of =>
                {
                    for (int k = 0; k < 4; k++)
                        for (int layer = 0; layer < 2; layer++)
                        {
                            // One of them was left half wound.
                            float to = kind == 1 && layer == 0 ? 4.2f + 0.3f * k : Tunnel.TwoPi;
                            Round(of(kind == 2 || k == 1 + layer ? old : wound), 20.4f + 2f * layer, (k - 1.5f) * 2.1f, 1.04f, 0.4f, 0.4f + to, 44, 8);
                        }
                    for (int i = 0; i < 8; i++)
                    {
                        float a = (i + 0.5f) * Tunnel.TwoPi / 8f;
                        Quaternion q = Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg);
                        for (int e = -1; e <= 1; e += 2) Slab(of(casing), Around(a, 21.6f, e * 5.4f), new Vector3(6.4f, 3.4f, 1.6f), 0.5f, q);
                        Slab(of(casing), Around(a, 25.4f, 0f), new Vector3(2.6f, 4f, 12.6f), 0.7f, q); Slab(of(iron), Around(a, 28.6f, 0f), new Vector3(4.6f, 2f, 5f), 0.5f, q);
                        Vector3 p = Around(a, 31f, 0f), m = Around(a + Tunnel.TwoPi / 8f, 31f, 0f);
                        for (int e = -1; e <= 1; e += 2) of(iron).Beam(p + Vector3.forward * e * 3f, m + Vector3.forward * e * 3f, 0.9f); of(iron).Beam(p + Vector3.forward * 3f, m + Vector3.back * 3f, 0.5f);
                        // Dust on whatever faces up.
                        if (Mathf.Sin(a) > 0.2f) of(dust).Lump(Around(a, 26.9f, 0f), new Vector3(0.7f, 2.4f, 6f), q, 0.1f, 9, 5); else if (Mathf.Sin(a) < -0.2f) of(dust).Lump(Around(a, 24f, 0f), new Vector3(0.5f, 1.9f, 5.4f), q, 0.1f, 9, 5);
                    }
                    for (int k = 0; k < 3; k++)
                    {
                        // Cables with their ends bagged, never joined to anything.
                        float x = 27f + 2.4f * k;
                        of(black).Tube(new[] { new Vector3(x, 14f, -4f), new Vector3(x + 0.6f, 6f, -5f), new Vector3(x - 0.5f, -1f, -5.4f), new Vector3(x + 0.2f, -6f - 2f * k, -5f) }, new[] { 0.44f, 0.44f, 0.44f, 0.44f }, 8);
                        of(sheet).Lump(new Vector3(x + 0.2f, -6.8f - 2f * k, -5f), new Vector3(0.8f, 1.2f, 0.8f), Quaternion.identity, 0.12f, 8, 5);
                    }
                    if (kind == 1)
                    {
                        // The winders' staging still up where they stopped.
                        for (int k = 0; k < 4; k++) { float y = -18f + 9f * k; Slab(of(sheet), new Vector3(-28f, y, -7f), new Vector3(6f, 0.5f, 5f), 0.14f); for (int e = -1; e <= 1; e += 2) of(iron).Beam(new Vector3(-28f + e * 2.8f, y, -9.2f), new Vector3(-28f + e * 2.8f, y + 9f, -9.2f), 0.24f); of(iron).Beam(new Vector3(-30.8f, y + 1.8f, -9.4f), new Vector3(-25.2f, y + 1.8f, -9.4f), 0.16f); }
                    }
                });
            }
            for (int i = 0; i < Hoops; i++) Astride(Pick(coils, i), (i + 0.5f) * Span / Hoops);
            // Four girders carry them the length of the works.
            const float Bay = Span / 12f;
            Transform frame = Node("Works Girders", Vector3.zero);
            for (int i = 0; i < 4; i++)
            {
                Vector3 p = Around((i + 0.5f) * Tunnel.TwoPi / 4f, 34f, 0f);
                Put(frame, "Girder", iron, s => Lattice(s, p, p + Vector3.forward * Bay, 3.4f, 0.6f, 3));
                Put(frame, "Bus Bar", old, s => { for (int k = -1; k <= 1; k++) s.Box(p * 1.12f + new Vector3(k * 1.1f, 0f, Bay * 0.5f), new Vector3(0.5f, 1.5f, Bay)); });
                Put(frame, "Insulators", casing, s => s.Lathe(new[] { new Vector2(0.5f, 0f), new Vector2(1.1f, 0.4f), new Vector2(0.5f, 0.8f), new Vector2(1.1f, 1.2f), new Vector2(0.5f, 1.6f), new Vector2(0.4f, 3f) }, 9, p * 1.02f + Vector3.forward * Bay * 0.5f, Quaternion.FromToRotation(Vector3.up, p)));
            }
            Strew(frame, Bay);
            // Stores that were never opened: reels in their cradles under sheets, and banks of cells with nothing on their dials.
            Transform[] stores =
            {
                Model("Reel", of =>
                {
                    for (int e = -1; e <= 1; e += 2) of(casing).Lathe(new[] { new Vector2(1.4f, -0.5f), new Vector2(9f, -0.5f), new Vector2(9.4f, 0f), new Vector2(9f, 0.5f), new Vector2(1.4f, 0.5f) }, 24, new Vector3(10f, 0f, e * 5.4f), Onward);
                    for (int k = 0; k < 6; k++) of(k == 4 ? old : wound).Hoop(new Vector3(10f, 0f, (k - 2.5f) * 1.7f), Vector3.right, Vector3.up, 6.6f, 0.95f, 24, 7);
                    for (int e = -1; e <= 1; e += 2) { of(iron).Beam(new Vector3(10f, 0f, e * 6.6f), new Vector3(20f, -5f, e * 6.6f), 1f).Beam(new Vector3(10f, 0f, e * 6.6f), new Vector3(20f, 5f, e * 6.6f), 1f); }
                    Slab(of(iron), new Vector3(21f, 0f, 0f), new Vector3(3f, 14f, 16f), 0.8f);
                    of(dust).Lump(new Vector3(10f, 7.4f, 0f), new Vector3(4.6f, 0.8f, 5f), Quaternion.identity, 0.1f, 10, 5);
                }),
                Model("Cells", of =>
                {
                    Slab(of(iron), new Vector3(7f, 0f, 0f), new Vector3(8f, 24f, 20f), 1.4f);
                    for (int r = 0; r < 4; r++)
                        for (int c = 0; c < 3; c++)
                        {
                            Vector3 p = new Vector3(2.4f, -8.4f + 5.6f * r, (c - 1f) * 6f);
                            Slab(of(casing), p, new Vector3(3f, 4.6f, 5.2f), 0.6f); of(black).Box(p + new Vector3(-1.5f, 0.8f, 0f), new Vector3(0.16f, 1f, 3f)); of(iron).Rod(p + new Vector3(-1.5f, -1.1f, -1f), p + new Vector3(-2f, -1.1f, -1f), 0.4f, 8);
                        }
                    of(sheet).Lump(new Vector3(5f, 12.4f, 0f), new Vector3(4.6f, 1.2f, 9.6f), Quaternion.identity, 0.09f, 12, 6);
                })
            };
            for (int i = 0; i < 18; i++) Flank(Pick(stores, i), (i * 0.309f + 0.04f) * Tunnel.TwoPi, 39f + 12f * Hash(i, 6410), (i + 0.5f) * Span / 18f, 1f + 0.5f * Hash(i, 6411));
            // Everything in the air here is dust: a slow fall of it, no brighter than the haze.
            Specks(120, Shine(t => Color.Lerp(t.Fog, t.Accent, 0.4f)), new Vector3(0.05f, 0.05f, 0.05f), Vector3.zero, 26f, 1f, 6420);
        }

        /// <summary>The landmark of the works: the drum all the tethers were to be wound on. The cable goes nowhere: it was cut.</summary>
        Transform Anchorage()
        {
            Transform end = Node("The Anchorage", Vector3.zero);
            // Close in tone all over, so that what fights in front of it is seen.
            Material[] near = Tones(6, t => Color.Lerp(t.Background, t.Fog, 0.12f), t => Color.Lerp(t.Fog, t.Rock, 0.72f)), far = Tones(4, t => Color.Lerp(t.Background, t.Fog, 0.7f), t => t.Fog * 1.22f);
            Shape(end, "headstocks", far, s =>
            {
                for (int e = -1; e <= 1; e += 2)
                {
                    for (int k = 0; k < 3; k++) { Lattice(s, new Vector3(e * (52f + 22f * k), -58f, 20f), new Vector3(e * (46f + 22f * k), 40f - 9f * k, 20f), 7f, 1f, 9); Slab(s, new Vector3(e * (46f + 22f * k), 42f - 9f * k, 20f), new Vector3(12f, 7f, 8f), 1.6f); }
                    Lattice(s, new Vector3(e * 44f, 41f, 21f), new Vector3(e * 100f, 20f, 21f), 5f, 0.9f, 10);
                }
            });
            Shape(end, "tether drum", near, s =>
            {
                var c = new Vector3(0f, 2f, 10f);
                // A flange like a cliff, ribbed; behind its rim the tether, lap on lap; and the hub with its cap off.
                s.Lathe(new[] { new Vector2(13f, 0f), new Vector2(37f, 0f), new Vector2(38f, -1.4f), new Vector2(42f, -1.4f), new Vector2(43f, 0f), new Vector2(43f, 5f) }, 56, c, Onward);
                s.Lathe(new[] { new Vector2(7f, -1f), new Vector2(9f, -4f), new Vector2(13f, -4f), new Vector2(14f, 0f) }, 36, c, Onward); s.Lathe(new[] { new Vector2(0f, 4f), new Vector2(7f, 4f), new Vector2(7f, -1f) }, 28, c, Onward);
                for (int k = 0; k < 4; k++) s.Hoop(c + new Vector3(0f, 0f, 6f + 3.4f * k), Vector3.right, Vector3.up, 45f, 1.8f, 56, 6);
                for (int i = 0; i < 12; i++) { float a = (i + 0.5f) * Tunnel.TwoPi / 12f; Slab(s, c + Around(a, 26f, -1.2f), new Vector3(23f, 2.6f, 2.6f), 0.7f, Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg)); }
                for (int i = 0; i < 40; i++) { float a = i * Tunnel.TwoPi / 40f; s.Box(c + Around(a, 40f, -1.8f), Vector3.one * 1.1f, Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg)); }
                for (int e = -1; e <= 1; e += 2) { Slab(s, new Vector3(e * 33f, -46f, 12f), new Vector3(16f, 30f, 14f), 3f); s.Beam(new Vector3(e * 33f, -32f, 12f), new Vector3(e * 10f, -4f, 14f), 6f); }
                Slab(s, new Vector3(0f, -56f, 10f), new Vector3(130f, 14f, 16f), 3f);
            }, 0.12f);
            loose = Joint(end, new Vector3(45f, 4f, 9f));
            Shape(loose, "cut tether", near, s =>
            {
                s.Tube(new[] { Vector3.zero, new Vector3(1.2f, -13f, 0f), new Vector3(0.6f, -27f, 0f), new Vector3(2.4f, -39f, 0f) }, new[] { 1.9f, 1.9f, 1.9f, 1.9f }, 9);
                for (int k = 0; k < 7; k++) s.Beam(new Vector3(2.2f + 0.4f * (k - 3), -38.6f, 0f), new Vector3(2.4f + 1.5f * (k - 3), -45f - 2f * Hash(k, 6430), 0f), 0.7f);
            });
            return end;
        }

        /// <summary>One sculpted part under a node.</summary>
        static void Put(Transform on, string name, Material m, Action<Sculpt> cut)
        {
            var s = new Sculpt();
            cut(s);
            Part(on, name, s.Done(name), m, Vector3.zero, Vector3.zero, Vector3.one);
        }
    }
}
