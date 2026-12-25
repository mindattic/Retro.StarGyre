using System;
using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Stage 30 (RSG-T281): every ship the Gyre has killed on this stretch, in three districts, each on a larger scale than the last. The
    /// Small Craft are boats, tugs and fighters, thick as driftwood, with a flagship of the Glass Front among them. Beyond them lies one
    /// ship too big to see whole. The way goes in at her broken bow and down the Keel Road, between her frames, and out through one of
    /// her own dead drives. Behind her is the Line of Engines: drive bells the size of towers, chain and cut hulls sorted into heaps,
    /// and the whole dead line of them pointing down to the centre.
    /// </summary>
    public sealed class LongGraveyard : Theatre
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() => Biomes.Own<LongGraveyard>(30);

        static readonly Color Ember = new Color(1f, 0.5f, 0.2f), Cold = new Color(0.4f, 0.68f, 0.9f), White = new Color(0.9f, 0.94f, 1f);

        District small, keel, engines;
        readonly List<(MeshRenderer R, Item It, float Late, Color C)> dying = new List<(MeshRenderer, Item, float, Color)>();
        MeshRenderer beyond, daylight, centre;

        protected override District[] Course() => new[]
        {
            small = new District
            {
                Name = "The Small Craft",
                Look = t =>
                {
                    t.Rock = new Color(0.42f, 0.45f, 0.52f); t.Accent = new Color(1f, 0.55f, 0.25f);
                    t.Fog = new Color(0.05f, 0.066f, 0.105f); t.Background = new Color(0.014f, 0.02f, 0.038f); t.FogStart = 46f; t.FogEnd = 178f;
                },
                Build = SmallCraft, Mark = Leviathan, Up = 4f
            },
            keel = new District
            {
                Name = "The Keel Road", From = 0.3f, Closed = true,
                Look = t =>
                {
                    t.Rock = new Color(0.46f, 0.42f, 0.38f); t.Accent = new Color(1f, 0.64f, 0.32f);
                    t.Fog = new Color(0.075f, 0.064f, 0.058f); t.Background = new Color(0.024f, 0.021f, 0.021f); t.FogStart = 32f; t.FogEnd = 156f;
                },
                Air = new Surrounds.Place { Banks = 20, Thick = 0.22f, Size = 22f, Tint = 0.08f, Pale = 0.12f },
                Build = KeelRoad, Mark = LastBulkhead, Gate = OpenBow
            },
            engines = new District
            {
                Name = "The Line of Engines", From = 0.62f,
                Look = t =>
                {
                    t.Rock = new Color(0.4f, 0.44f, 0.46f); t.Accent = new Color(0.45f, 0.74f, 0.95f);
                    t.Fog = new Color(0.052f, 0.09f, 0.105f); t.Background = new Color(0.014f, 0.028f, 0.036f); t.FogStart = 44f; t.FogEnd = 176f;
                },
                Air = new Surrounds.Place { Banks = 34, Thick = 0.28f, Size = 42f, Tint = 0.1f },
                Build = LineOfEngines, Mark = DownToTheCentre, Gate = DriveBell, Up = 3f
            }
        };

        protected override void Live(float dt, float speed)
        {
            foreach (var l in dying)
            {
                if (!l.It.T.gameObject.activeSelf) continue;
                // On the last of their batteries: long out, then a second or two of light that does not hold.
                float turn = Mathf.Repeat(Clock * 0.13f + l.Late, 1f), on = turn < 0.45f ? (Mathf.PerlinNoise(Clock * 9f, l.Late * 50f) > 0.36f ? 1f : 0.2f) * Ease(0f, 0.03f, turn) * Ease(0.45f, 0.38f, turn) : 0f;
                Look.Fade(l.R, l.C * (on * Ease(135f, 90f, l.It.Pos.z)), Color.black, 0.999f);
            }
            if (Marked == small) Look.Fade(beyond, new Color(0.45f, 0.58f, 0.85f) * (0.2f * Thinned * Sight(small)), Color.black, 0.999f);
            if (Marked == keel) Look.Fade(daylight, new Color(0.5f, 0.72f, 0.85f) * (0.34f * Thinned * Sight(keel)), Color.black, 0.999f);
            if (Marked == engines) Look.Fade(centre, new Color(0.35f, 0.7f, 0.8f) * ((0.27f + 0.02f * Mathf.Sin(Clock * 0.5f)) * Thinned * Sight(engines)), Color.black, 0.999f);
        }

        void Flicker(Item it, Vector3 at, float wide, Color c)
            => dying.Add((Part(it.T, "Lamp", Look.HaloCard, Look.Halo(Color.white, 1f), at, Vector3.zero, new Vector3(wide, wide, 1f)).GetComponent<MeshRenderer>(), it, Hash(dying.Count, 1700), c));

        // ---------------------------------------------------------------- the Small Craft

        void SmallCraft()
        {
            Material plain = Solid(t => t.Rock * 0.42f, 0.06f, Surface.Plate, 4f), works = Solid(t => t.Rock * 0.22f, 0.05f, Surface.Plate, 3f), bones = Solid(t => t.Rock * 0.26f, 0.05f), orange = Solid(t => Color.Lerp(t.Rock, new Color(0.7f, 0.34f, 0.12f), 0.65f) * 0.5f, 0.06f, Surface.Plate, 4f), ember = Shine(t => t.Accent * 1.1f);
            // Fighters and couriers of every make, at any angle, hardly turning.
            string[] craft = { "StarSparrow", "GalaxyRaptor", "LightFox", "HyperFalcon", "CosmicShark", "AstroEagle", "ProtonLegacy", "MeteorMantis", "SpaceExcalibur" };
            for (int i = 0; i < 30; i++)
            {
                float a = i * 2.4f;
                Transform t = Vessel(craft[i % craft.Length], i * 3, (Livery)(i % 3), 7f + 8f * Hash(i, 1710), 0f, plain, works);
                Item it = Adrift(t, a, 13.8f + 17f * Hash(i, 1711) * Hash(i, 1712), (i + Hash(i, 1713)) * Span / 30f, 1f, new Vector3(Hash(i, 1714), Hash(i, 1715), Hash(i, 1716)) * 360f, (new Vector3(Hash(i, 1717), Hash(i, 1718), Hash(i, 1719)) - Vector3.one * 0.5f) * 9f);
                if (i % 4 == 0) Flicker(it, Vector3.zero, 6f, i % 8 == 0 ? Ember * 0.8f : White * 0.6f);
            }

            // Working boats: a tug with her derrick, a strung-out tow of boxes, and tanks.
            var boats = new Transform[4];
            for (int n = 0; n < boats.Length; n++)
            {
                int kind = n;
                boats[n] = Model(n == 0 ? "Dead Tug" : n == 1 ? "Lost Tow" : n == 2 ? "Fuel Tank" : "Broken Barge", of =>
                {
                    if (kind == 0)
                    {
                        of(orange).Tube(new[] { new Vector3(0f, 0f, -6f), new Vector3(0f, 0f, -5f), new Vector3(0f, 0f, 2f), new Vector3(0f, 0.4f, 5f), new Vector3(0f, 0.8f, 6.4f) }, new[] { 2f, 2.6f, 2.6f, 1.8f, 0.7f }, 8, 0.8f);
                        of(plain).Box(new Vector3(0f, 2.8f, 1.4f), new Vector3(3f, 2f, 3.4f)).Box(new Vector3(0f, 4.3f, 1.2f), new Vector3(2.4f, 1.1f, 2.4f));
                        of(works).Box(new Vector3(0f, 4.4f, 2.46f), new Vector3(2.1f, 0.6f, 0.1f)).Tube(new[] { new Vector3(-1.2f, 0f, -5.8f), new Vector3(-1.2f, 0f, -7.6f) }, new[] { 0.8f, 1.3f }, 10).Tube(new[] { new Vector3(1.2f, 0f, -5.8f), new Vector3(1.2f, 0f, -7.6f) }, new[] { 0.8f, 1.3f }, 10);
                        Girders(of(bones), new Vector3(0f, 2f, -2.6f), new Vector3(0.6f, 7.6f, -6.6f), 0.8f, 0.14f, 5);
                    }
                    else if (kind == 1)
                    {
                        for (int k = 0; k < 6; k++)
                        {
                            var p = new Vector3(1.5f * Mathf.Sin(k * 1.3f), 1.8f * Mathf.Cos(k * 1.7f), -12f + 5f * k);
                            Quaternion q = Quaternion.Euler(50f * (Hash(k, 1722) - 0.5f), 50f * (Hash(k, 1723) - 0.5f), 80f * (Hash(k, 1724) - 0.5f));
                            of(k % 3 == 0 ? orange : plain).Box(p, new Vector3(2.4f, 2.4f, 4f), q);
                            for (int e = 0; e < 4; e++) of(works).Beam(p + q * new Vector3((e % 2 - 0.5f) * 2.44f, (e / 2 - 0.5f) * 2.44f, -2.05f), p + q * new Vector3((e % 2 - 0.5f) * 2.44f, (e / 2 - 0.5f) * 2.44f, 2.05f), 0.24f);
                            if (k < 5) of(bones).Beam(p + q * Vector3.forward * 2f, new Vector3(1.5f * Mathf.Sin(k * 1.3f + 1.3f), 1.8f * Mathf.Cos(k * 1.7f + 1.7f), -9f + 5f * k), 0.12f);
                        }
                    }
                    else if (kind == 2)
                    {
                        // The one with the relay's markings: two dark bands round a pale tank.
                        of(plain).Tube(new[] { new Vector3(0f, 0f, -6f), new Vector3(0f, 0f, -5.4f), new Vector3(0f, 0f, -4.4f), new Vector3(0f, 0f, 4.4f), new Vector3(0f, 0f, 5.4f), new Vector3(0f, 0f, 6f) }, new[] { 0.7f, 1.9f, 2.5f, 2.5f, 1.9f, 0.7f }, 16);
                        for (int e = -1; e <= 1; e++) of(e == 0 ? works : orange).Tube(new[] { new Vector3(0f, 0f, e * 3f - 0.5f), new Vector3(0f, 0f, e * 3f + 0.5f) }, new[] { 2.56f, 2.56f }, 16);
                        of(works).Beam(new Vector3(0f, 2.8f, -4.6f), new Vector3(0f, 2.8f, 4.6f), 0.3f).Tube(new[] { new Vector3(0f, 0f, 5.6f), new Vector3(0f, 0f, 7f) }, new[] { 0.4f, 0.4f }, 8);
                    }
                    else
                    {
                        Wreck(of(orange), of(works), of(bones), of(ember), new Vector3(0f, 0f, -8f), Quaternion.identity, 2.6f, 1.9f, 16f, 0.5f, 1726);
                    }
                }, kind == 2 ? new[] { plain, orange } : new Material[0]);
            }
            for (int i = 0; i < 18; i++)
            {
                Item it = Adrift(Pick(boats, i), i * 2.4f + 1.1f, 14f + 14f * Hash(i, 1730) * Hash(i, 1731), (i + Hash(i, 1732)) * Span / 18f, 0.8f + 0.5f * Hash(i, 1733), new Vector3(Hash(i, 1734), Hash(i, 1735), Hash(i, 1736)) * 360f, (new Vector3(Hash(i, 1737), Hash(i, 1738), Hash(i, 1739)) - Vector3.one * 0.5f) * 8f);
                if (i % 4 == 0) Flicker(it, new Vector3(0f, 4.4f, 2.6f), 5f, Ember * 0.8f);
            }
            // A flagship from the Glass Front.
            Item flag = Set(Vessel("GalacticLeopard", 3, Livery.Blue, 58f, 0f, plain, works), new Vector2(-24f, 13f), Span * 0.55f, new Vector3(9f, 14f, 24f));
            Flicker(flag, new Vector3(5f, 0f, 4f), 9f, Cold * 0.7f);
            Specks(90, Shine(t => Color.Lerp(t.Rock, Color.white, 0.3f) * 0.6f), new Vector3(0.05f, 0.05f, 0.05f), Vector3.zero, 28f, 1f, 1742);
        }

        /// <summary>The landmark of the Small Craft: a ship that runs off both sides of the view, her back broken, small craft lying against her like leaves at a wall.</summary>
        Transform Leviathan()
        {
            Transform end = Node("Leviathan", Vector3.zero);
            Material steel = Ramp(t => t.Background * 0.7f, t => Color.Lerp(t.Background, t.Fog, 0.8f), t => Color.Lerp(t.Fog, t.Rock, 0.36f), t => Color.Lerp(t.Fog, t.Rock, 0.85f));
            Sculpt hull = new Sculpt(), works = new Sculpt(), mites = new Sculpt();
            var sun = new Vector3(-0.4f, 0.85f, -0.3f);
            Flagship(hull, works, new Vector3(-52f, 3f, 2f), Quaternion.Euler(6f, 98f, 7f), 176f, 1750);
            Flagship(hull, works, new Vector3(76f, 0f, 12f), Quaternion.Euler(9f, 74f, -5f), 120f, 1751);
            Painted(end, hull.Done("leviathan"), steel, sun);
            Painted(end, works.Done("leviathan's works"), steel, sun, 0.1f);
            for (int i = 0; i < 70; i++)
            {
                float x = 130f * (Hash(i, 1752) - 0.5f);
                mites.Tube(new[] { new Vector3(x, -14f + 20f * Hash(i, 1753), -13f), new Vector3(x + 1.6f * (Hash(i, 1754) - 0.5f) + 0.8f, -14f + 20f * Hash(i, 1753) + 1.2f * (Hash(i, 1755) - 0.5f), -13.5f) }, new[] { 0.36f, 0.1f }, 5);
            }
            Painted(end, mites.Done("small craft"), steel, sun, -0.1f);
            beyond = Lit(end, new Vector3(-10f, 14f, 30f), 190f, 80f, Color.white, 1f);
            return end;
        }

        // ---------------------------------------------------------------- the broken bow and the Keel Road

        // The inside of her: broad and flat-floored, a frame's outline at an angle round it, never nearer than 16.
        static Vector3 Inside(float a, float z, float out0 = 0f)
        {
            float c = Mathf.Cos(a), s = Mathf.Sin(a);
            return new Vector3(Mathf.Sign(c) * Mathf.Pow(Mathf.Abs(c), 0.62f) * (24.5f + out0), s > 0f ? Mathf.Pow(s, 0.75f) * (20.5f + out0) : -Mathf.Pow(-s, 0.6f) * (17.5f + out0), z);
        }

        /// <summary>The way in: her bow is gone, and the plating stands out round the hole in long torn leaves.</summary>
        void OpenBow()
        {
            Material skin = Solid(t => t.Rock * 0.4f, 0.06f, Surface.Plate, 8f), lining = Solid(t => t.Rock * 0.2f, 0.05f, Surface.Plate, 6f), rib = Solid(t => t.Rock * 0.27f, 0.05f);
            Portal(Model("Broken Bow", of =>
            {
                const int around = 44;
                for (int i = 0; i < around; i++)
                {
                    float a = i * Tunnel.TwoPi / around, b = (i + 1) * Tunnel.TwoPi / around, mid = (a + b) * 0.5f;
                    var way = new Vector3(Mathf.Cos(mid), Mathf.Sin(mid), 0f);
                    // Decks and bulkheads fill what lies between the skin and the way through.
                    of(lining).Face(Inside(a, 0f), Inside(b, 0f), Inside(b, 2f, 34f), Inside(a, 2f, 34f), Vector3.back);
                    of(skin).Face(Inside(a, 2f, 34f), Inside(b, 2f, 34f), Inside(b, 9f, 40f), Inside(a, 9f, 40f), way);
                    if (i % 2 == 0)
                    {
                        // One leaf of plating, bent away from the blow.
                        float far = 6f + 13f * Hash(i, 1760), bend = 6f + 10f * Hash(i, 1761), half = 0.062f;
                        Vector3 p0 = Inside(mid - half, 0f, 31f), p1 = Inside(mid + half, 0f, 31f), q0 = Inside(mid - half * 0.8f, -far, 31f + bend * 0.5f), q1 = Inside(mid + half * 0.7f, -far * 0.9f, 31f + bend * 0.45f), r0 = Inside(mid - half * 0.1f, -far * 1.6f, 31f + bend * 1.4f);
                        of(skin).Sheet(p0, p1, q1, q0).Sheet(q0, q1, r0, r0);
                    }
                    if (i % 4 == 1) of(rib).Beam(Inside(mid, -0.4f, 0.4f), Inside(mid, -0.2f, 33f), 1f);
                }
                // Decks cut through, seen end on.
                for (int k = 0; k < 9; k++)
                {
                    float y = -38f + 9.5f * k, x0 = Mathf.Abs(y) < 22f ? 28f : 3f;
                    for (int e = -1; e <= 1; e += 2) of(rib).Box(new Vector3(e * (x0 + 50f) * 0.5f, y, -0.7f), new Vector3(50f - x0, 0.7f, 2.4f));
                }
            }));
        }

        void KeelRoad()
        {
            const float period = Span / 3f;
            const int frames = 5, round = 30;
            const float bay = period / frames;
            Material rib = Solid(t => t.Rock * 0.42f, 0.07f, Surface.Plate, 5f), inner = Solid(t => t.Rock * 0.25f, 0.06f, Surface.Plate, 7f), worn = Solid(t => Color.Lerp(t.Rock, new Color(0.5f, 0.27f, 0.15f), 0.5f) * 0.32f, 0.06f, Surface.Plate, 6f), pipe = Solid(t => t.Rock * 0.32f, 0.07f), lamp = Shine(t => t.Accent * 1.2f);
            Transform one = Node("Keel Road", Vector3.zero);
            Sculpt ribs = new Sculpt(), plate = new Sculpt(), old = new Sculpt(), pipes = new Sculpt(), lamps = new Sculpt();
            for (int f = 0; f < frames; f++)
            {
                float z = f * bay;
                for (int i = 0; i < round; i++)
                {
                    float a = i * Tunnel.TwoPi / round, b = (i + 1) * Tunnel.TwoPi / round, mid = (a + b) * 0.5f;
                    // A frame: a deep web with a flange on its inner edge and holes to lighten it left as gaps between its stiffeners.
                    Vector3 A = Inside(a, z), B = Inside(b, z), C = Inside(b, z, 2.6f), D = Inside(a, z, 2.6f);
                    ribs.Face(A, B, C, D, Vector3.back).Face(A, B, C, D, Vector3.forward);
                    ribs.Beam(A, B, 0.62f);
                    if (i % 2 == 0) ribs.Beam(Inside(a, z - 0.3f, 0.3f), Inside(a, z - 0.3f, 2.5f), 0.34f);
                    // Skin beyond it, strake by strake. Whole strakes are one kind of plate; where the hull was holed there is sky.
                    float gone = Mathf.PerlinNoise(3f + Mathf.Cos(mid) * 1.7f + f * 0.9f, 8f + Mathf.Sin(mid) * 1.7f + f * 0.37f);
                    if (gone < 0.6f || Mathf.Sin(mid) < -0.55f)
                        (i % 10 == 3 || i % 10 == 4 ? old : plate).Face(Inside(a, z, 2.7f), Inside(b, z, 2.7f), Inside(b, z + bay, 2.7f), Inside(a, z + bay, 2.7f), -new Vector3(Mathf.Cos(mid), Mathf.Sin(mid), 0f));
                    // Stringers from frame to frame, carried across the holes.
                    if (i % 3 == 0) ribs.Beam(Inside(a, z, 1.7f), Inside(a, z + bay, 1.7f), 0.44f);
                }
                // The keel itself down the middle of the floor, with ladders and pipes beside it.
                ribs.Box(new Vector3(0f, -17.9f, z + bay * 0.5f), new Vector3(3.4f, 1.6f, bay)).Box(new Vector3(0f, -16.9f, z + bay * 0.5f), new Vector3(5.2f, 0.4f, bay));
                for (int e = -1; e <= 1; e += 2)
                {
                    pipes.Tube(new[] { new Vector3(e * 6f, -16.7f, z), new Vector3(e * 6f, -16.7f, z + bay) }, new[] { 0.62f, 0.62f }, 9).Tube(new[] { new Vector3(e * 7.6f, -16.9f, z), new Vector3(e * 7.6f, -16.9f, z + bay) }, new[] { 0.36f, 0.36f }, 8);
                    // What is left of her decks: ledges along both sides, broken off short.
                    for (int k = 0; k < 2; k++)
                    {
                        if (Hash(f * 4 + k * 2 + (e + 1) / 2, 1770) < 0.3f) continue;
                        float y = -7.5f + 13f * k, inward = 19.5f + 2.5f * Hash(f * 2 + k, 1771);
                        plate.Box(new Vector3(e * (inward + 27f) * 0.5f, y, z + bay * 0.5f), new Vector3(27f - inward, 0.34f, bay * (0.75f + 0.25f * Hash(f + k, 1772))));
                        for (int j = 0; j < 4; j++) pipes.Beam(new Vector3(e * (inward + 0.2f), y, z + bay * (0.14f + 0.24f * j)), new Vector3(e * (inward + 0.2f), y + 1.5f, z + bay * (0.14f + 0.24f * j)), 0.12f);
                        pipes.Beam(new Vector3(e * (inward + 0.2f), y + 1.5f, z + bay * 0.14f), new Vector3(e * (inward + 0.2f), y + 1.5f, z + bay * 0.86f), 0.1f);
                    }
                }
                if (f % 2 == 0) for (int e = -1; e <= 1; e += 2) lamps.Box(Inside(Mathf.PI * 0.5f - e * 0.62f, z - 0.5f, 0.2f), new Vector3(1.5f, 0.3f, 0.4f), Quaternion.Euler(0f, 0f, e * -22f));
            }
            Part(one, "Frames", ribs.Done("frames"), rib, Vector3.zero, Vector3.zero, Vector3.one);
            Part(one, "Skin", plate.Done("skin"), inner, Vector3.zero, Vector3.zero, Vector3.one);
            Part(one, "Old Skin", old.Done("old skin"), worn, Vector3.zero, Vector3.zero, Vector3.one);
            Part(one, "Pipes", pipes.Done("pipes"), pipe, Vector3.zero, Vector3.zero, Vector3.one);
            Part(one, "Emergency Lamps", lamps.Done("lamps"), lamp, Vector3.zero, Vector3.zero, Vector3.one);
            Strew(one, period);

            // Cable hanging out of her, bulkheads with the middle burnt out, and what has come to rest in her.
            Transform cable = Model("Hanging Cable", of =>
            {
                for (int k = 0; k < 4; k++)
                {
                    var p = new Vector3[7]; var r = new float[7];
                    for (int j = 0; j < 7; j++) { float u = j / 6f; p[j] = new Vector3(5.6f - (3f + 1.4f * k) * Mathf.Sin(u * Mathf.PI), 1.2f * Mathf.Sin(u * 5f + k), -9f + 18f * u + k); r[j] = 0.2f; }
                    of(pipe).Tube(p, r, 6);
                }
            });
            var kinds = new[] { cable };
            for (int i = 0; i < 9; i++) Flank(Pick(kinds, i), Mathf.PI * 0.5f + 2f * (Hash(i, 1780) - 0.5f), 14.2f, (i + Hash(i, 1781)) * Span / 9f, 0.9f + 0.3f * Hash(i, 1782));
            Transform wall = Model("Burnt Bulkhead", of =>
            {
                const int n = 40;
                for (int i = 0; i < n; i++)
                {
                    float a = i * Tunnel.TwoPi / n, b = (i + 1) * Tunnel.TwoPi / n;
                    Vector3 H(float at, int k) { float r = Torn(at, 14.4f, 3f, 1784); return Around(at, r, k * 0.7f); }
                    for (int k = -1; k <= 1; k += 2) of(inner).Face(H(a, k), H(b, k), Inside(b, k * 0.7f, 2.4f), Inside(a, k * 0.7f, 2.4f), new Vector3(0f, 0f, k));
                    of(worn).Face(H(a, -1), H(b, -1), H(b, 1), H(a, 1), -Around(a, 1f, 0f)).Beam(H(a, -1), H(b, -1), 0.34f);
                    if (i % 4 == 0) of(rib).Beam(H(a, -1) * 1.04f, Inside(a, -0.9f, 1.8f), 0.5f);
                }
            });
            kinds = new[] { wall };
            for (int i = 0; i < 2; i++) { Transform w = Pick(kinds, i); Aim(Stream(w, new Vector3(0f, 0f, Back + (i * 0.5f + 0.2f) * Span))); }
            var litter = new Transform[3];
            for (int n = 0; n < litter.Length; n++)
            {
                int kind = n;
                litter[n] = Model("Litter", of =>
                {
                    for (int k = 0; k < 5; k++) of(k % 2 == 0 ? inner : worn).Box(new Vector3(1.4f * (Hash(k, 1786 + kind) - 0.5f), 1.4f * (Hash(k, 1788 + kind) - 0.5f), 1.6f * (Hash(k, 1790 + kind) - 0.5f)), new Vector3(0.4f + 1.4f * Hash(k, 1792), 0.2f + 0.5f * Hash(k, 1793 + kind), 0.6f + 1.2f * Hash(k, 1794)), Quaternion.Euler(360f * Hash(k, 1795), 360f * Hash(k, 1796 + kind), 0f));
                });
            }
            for (int i = 0; i < 20; i++) Adrift(Pick(litter, i), i * 2.4f, 13.5f, (i + Hash(i, 1800)) * Span / 20f, 0.4f + 0.4f * Hash(i, 1801), new Vector3(Hash(i, 1802), Hash(i, 1803), 0f) * 360f, new Vector3(6f, 9f, 3f) * (Hash(i, 1804) - 0.5f));
            Specks(60, Shine(t => Color.Lerp(t.Rock, t.Accent, 0.3f) * 0.6f), new Vector3(0.04f, 0.04f, 0.04f), Vector3.zero, 15f, 1f, 1805);
        }

        /// <summary>What closes the Keel Road: her last bulkhead, webbed like a wheel, and past the shaft hole in it the light outside.</summary>
        Transform LastBulkhead()
        {
            Transform end = Node("Last Bulkhead", Vector3.zero);
            Material steel = Ramp(t => t.Background * 0.7f, t => Color.Lerp(t.Background, t.Fog, 0.7f), t => Color.Lerp(t.Fog, t.Rock, 0.3f), t => Color.Lerp(t.Fog, new Color(0.45f, 0.58f, 0.64f), 0.7f));
            Material sky = Distant(t => new Color(0.05f, 0.085f, 0.105f));
            Sculpt wall = new Sculpt(), web = new Sculpt();
            const int n = 48;
            const float hole = 12f;
            for (int i = 0; i < n; i++)
            {
                float a = i * Tunnel.TwoPi / n, b = (i + 1) * Tunnel.TwoPi / n;
                float[] at = { hole, 15f, 24f, 40f, 120f };
                for (int k = 0; k < 4; k++) wall.Face(Around(a, at[k], k == 0 ? 0f : 1f), Around(b, at[k], k == 0 ? 0f : 1f), Around(b, at[k + 1], 1f), Around(a, at[k + 1], 1f), Vector3.back);
                wall.Face(Around(a, hole, 0f), Around(b, hole, 0f), Around(b, hole, 9f), Around(a, hole, 9f), -Around((a + b) * 0.5f, 1f, 0f));
                foreach (float r in new[] { 15.6f, 25f, 39f }) web.Beam(Around(a, r, -0.4f), Around(b, r, -0.4f), r < 20f ? 1.6f : 1f);
                if (i % 4 == 0) web.Beam(Around(a, 15f, -0.7f), Around(a, 60f, -0.7f), 1.2f);
                if (i % 8 == 2) web.Beam(Around(a, 25f, -0.4f), Around(a + Tunnel.TwoPi / 8f, 39f, -0.4f), 0.7f);
            }
            // The shaft that ran through it, sheared.
            web.Tube(new[] { new Vector3(-2f, -9f, -14f), new Vector3(-0.6f, -7.4f, 6f) }, new[] { 2.6f, 2.6f }, 14);
            Modelling.Shade(end, wall.Done("last bulkhead"), steel, (v, m) =>
            {
                // Light comes through the hole and dies away across the wall.
                float r = new Vector2(v.x, v.y).magnitude;
                return (m.z > -0.3f ? 0.95f : 0.12f + 0.42f * Ease(38f, 13f, r)) + 0.12f * Modelling.Noise(v * 0.16f, 11f);
            });
            Painted(end, web.Done("webs"), steel, new Vector3(-0.2f, 0.7f, -0.3f), 0.1f);
            Part(end, "Sky", MeshKit.Prism(40, hole + 3f, 0.1f), sky, new Vector3(0f, 0f, 10f), Vector3.zero, Vector3.one);
            daylight = Lit(end, new Vector3(0f, 0f, 7f), 44f, 44f, Color.white, 1f);
            return end;
        }

        // ---------------------------------------------------------------- the drive bell and the Line of Engines

        /// <summary>The bell of a drive along +z from its throat at o: ribbed, piped, scorched inside. Seen from both sides.</summary>
        static void Bell(Sculpt skin, Sculpt soot, Sculpt pipes, Vector3 o, Quaternion q, float throat, float mouth, float length, int around)
        {
            const int along = 9;
            float R(float u) => Mathf.Lerp(throat, mouth, Mathf.Pow(u, 0.62f));
            Vector3 P(float a, float r, float u) => o + q * new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, u * length);
            for (int i = 0; i < around; i++)
            {
                float a = i * Tunnel.TwoPi / around, b = (i + 1) * Tunnel.TwoPi / around;
                Vector3 way = q * new Vector3(Mathf.Cos((a + b) * 0.5f), Mathf.Sin((a + b) * 0.5f), 0f);
                for (int k = 0; k < along; k++)
                {
                    float u = k / (float)along, w = (k + 1f) / along, thick = 0.035f * mouth;
                    soot.Face(P(a, R(u), u), P(b, R(u), u), P(b, R(w), w), P(a, R(w), w), -way);
                    skin.Face(P(a, R(u) + thick, u), P(b, R(u) + thick, u), P(b, R(w) + thick, w), P(a, R(w) + thick, w), way);
                }
                // Stiffening hoops, and the coolant pipes down the outside of it.
                foreach (float u in new[] { 0.12f, 0.36f, 0.62f, 0.86f, 1f }) pipes.Beam(P(a, R(u) + 0.05f * mouth, u), P(b, R(u) + 0.05f * mouth, u), 0.06f * mouth);
                if (i % 2 == 0) for (int k = 0; k < 4; k++) pipes.Beam(P(a, R(k / 4f) + 0.05f * mouth, k / 4f), P(a, R((k + 1) / 4f) + 0.05f * mouth, (k + 1) / 4f), 0.025f * mouth);
            }
        }

        /// <summary>The way out of her: down the throat of one of her own drives. In lengths, so that it bends with the rail.</summary>
        void DriveBell()
        {
            Material skin = Solid(t => t.Rock * 0.3f, 0.05f, Surface.Plate, 6f), soot = Solid(t => Color.Lerp(t.Rock * 0.2f, new Color(0.1f, 0.075f, 0.06f), 0.5f), 0.05f, Surface.Plate, 5f), pipe = Solid(t => t.Rock * 0.4f, 0.07f), scorched = Solid(t => new Color(0.2f, 0.13f, 0.09f), 0.07f), wall = Solid(t => t.Rock * 0.24f, 0.05f, Surface.Plate, 8f);
            // The bulkhead it is hung on, seen from inside.
            Transform back = Node("Thrust Plate", Vector3.zero);
            Mesh[] made = Bore((a, u) => 15.2f, a => 70f, -1.4f, 1.4f, 48, 0.1f, 2, (a, r, face) => face == 0 || r < 20f ? 1 : 0);
            MeshKit.Child(back, "Wall", made[0], wall, Vector3.zero, Vector3.zero);
            MeshKit.Child(back, "Throat", made[1], soot, Vector3.zero, Vector3.zero);
            Portal(back, -1f);
            const int parts = 4, around = 48;
            const float deep = 10f;
            float R(float z) => 15.4f + 15f * Mathf.Pow(z / (parts * deep), 0.75f);
            for (int n = 0; n < parts; n++)
            {
                int part = n;
                Portal(Model("Drive Bell", of =>
                {
                    for (int i = 0; i < around; i++)
                    {
                        float a = i * Tunnel.TwoPi / around, b = (i + 1) * Tunnel.TwoPi / around;
                        for (int k = 0; k < 4; k++)
                        {
                            float z0 = -deep * 0.5f + deep * k / 4f, z1 = z0 + deep / 4f, r0 = R(part * deep + deep * k / 4f), r1 = R(part * deep + deep * (k + 1) / 4f);
                            of(soot).Face(Around(a, r0, z0), Around(b, r0, z0), Around(b, r1, z1), Around(a, r1, z1), -Around((a + b) * 0.5f, 1f, 0f));
                            of(skin).Face(Around(a, r0 + 1f, z0), Around(b, r0 + 1f, z0), Around(b, r1 + 1f, z1), Around(a, r1 + 1f, z1), Around((a + b) * 0.5f, 1f, 0f));
                            // Coolant channels, a ridge between each and the next.
                            if (i % 2 == 0) of(scorched).Beam(Around(a, r0 - 0.1f, z0), Around(a, r1 - 0.1f, z1), 0.3f);
                        }
                        of(pipe).Beam(Around(a, R((part + 0.5f) * deep) + 1.4f, 0f), Around(b, R((part + 0.5f) * deep) + 1.4f, 0f), 1.1f);
                        if (part == parts - 1) of(pipe).Beam(Around(a, R(parts * deep) + 0.5f, deep * 0.5f), Around(b, R(parts * deep) + 0.5f, deep * 0.5f), 1.3f);
                    }
                }), (n + 0.5f) * deep);
            }
        }

        void LineOfEngines()
        {
            Material skin = Solid(t => t.Rock * 0.42f, 0.06f, Surface.Plate, 6f), soot = Solid(t => t.Rock * 0.15f, 0.05f, Surface.Plate, 5f), pipe = Solid(t => t.Rock * 0.3f, 0.06f), rust = Solid(t => Color.Lerp(t.Rock, new Color(0.46f, 0.25f, 0.14f), 0.6f) * 0.42f, 0.06f, Surface.Plate, 5f), cut = Shine(t => new Color(1.1f, 0.5f, 0.16f)), chainy = Solid(t => t.Rock * 0.34f, 0.06f);
            // Dead drives, singly and as they were mounted, with the gimbals and pumps behind them.
            var drives = new Transform[3];
            for (int n = 0; n < drives.Length; n++)
            {
                int kind = n;
                drives[n] = Model("Dead Drive", of =>
                {
                    if (kind == 2)
                    {
                        for (int k = 0; k < 3; k++) { float a = k * Tunnel.TwoPi / 3f; Bell(of(skin), of(soot), of(pipe), new Vector3(Mathf.Cos(a) * 5f, Mathf.Sin(a) * 5f, 0f), Quaternion.Euler(-9f * Mathf.Sin(a), 9f * Mathf.Cos(a), 0f), 1.5f, 4.6f, 10f, 22); }
                        of(rust).Tube(new[] { new Vector3(0f, 0f, -9f), new Vector3(0f, 0f, -7f), new Vector3(0f, 0f, 0.6f) }, new[] { 5f, 8.6f, 8.2f }, 18);
                        for (int k = 0; k < 9; k++) of(pipe).Beam(Around(k * 0.7f, 8.8f, -7f), Around(k * 0.7f, 8.6f, 0.4f), 0.5f);
                        return;
                    }
                    Bell(of(skin), of(soot), of(pipe), Vector3.zero, Quaternion.identity, 2.6f, 9f, 17f, 32);
                    of(rust).Tube(new[] { new Vector3(0f, 0f, -9f), new Vector3(0f, 0f, -8f), new Vector3(0f, 0f, -3f), new Vector3(0f, 0f, -1f), new Vector3(0f, 0f, 0.4f) }, new[] { 2.4f, 4.4f, 4.4f, 3f, 2.8f }, 16);
                    of(pipe).Tube(new[] { new Vector3(0f, 5.2f, -5f), new Vector3(0f, 6.4f, -2f), new Vector3(0f, 5.4f, 1.6f), new Vector3(0f, 4.4f, 2.4f) }, new[] { 0.9f, 0.9f, 0.8f, 0.7f }, 10);
                    for (int k = 0; k < 4; k++) { float a = k * Mathf.PI * 0.5f + 0.78f; of(pipe).Tube(new[] { Around(a, 4.2f, -6f), Around(a, 6.2f, 3.4f) }, new[] { 0.5f, 0.3f }, 8); }
                    if (kind == 1) for (int k = 0; k < 7; k++) of(cut).Beam(Around(k * 0.36f, 4.5f, -8.6f), Around(k * 0.36f + 0.36f, 4.5f, -8.6f), 0.16f);
                });
            }
            for (int i = 0; i < 12; i++)
            {
                float a = i * 2.4f + 0.4f, big = 0.8f + 0.7f * Hash(i, 1820);
                Item it = Set(Pick(drives, i), new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (18f + 12f * Hash(i, 1821)), (i + 0.5f) * Span / 12f, new Vector3(70f * (Hash(i, 1822) - 0.5f), 180f + 110f * (Hash(i, 1823) - 0.5f), 360f * Hash(i, 1824)), big);
                if (i % 3 == 0) Flicker(it, new Vector3(0f, 0f, 3f), 11f, Cold * 0.4f);
            }

            // Hulls cut into lengths and sorted: rings of frame stacked like barrels, plate stacked like slates.
            var heaps = new Transform[2];
            for (int n = 0; n < heaps.Length; n++)
            {
                int kind = n;
                heaps[n] = Model(n == 0 ? "Stacked Frames" : "Stacked Plate", of =>
                {
                    if (kind == 0)
                        for (int k = 0; k < 6; k++)
                        {
                            float r = 7.6f - 0.3f * k, z = -8f + 3.2f * k, x = 8.6f + 0.6f * Hash(k, 1830), y = 1.2f * (Hash(k, 1831) - 0.5f);
                            for (int i = 0; i < 26; i++)
                            {
                                if (Hash(k, 1832) > 0.5f && i > 20) continue;
                                float a = i * Tunnel.TwoPi / 26f, b = (i + 1) * Tunnel.TwoPi / 26f;
                                Vector3 A = new Vector3(x + Mathf.Cos(a) * r, y + Mathf.Sin(a) * r, z), B = new Vector3(x + Mathf.Cos(b) * r, y + Mathf.Sin(b) * r, z);
                                of(k % 3 == 1 ? rust : skin).Beam(A, B, 0.9f);
                                if (i % 3 == 0) of(pipe).Beam(A, A + new Vector3(0f, 0f, 2.6f), 0.4f);
                            }
                        }
                    else
                        for (int k = 0; k < 15; k++)
                        {
                            Quaternion q = Quaternion.Euler(4f * (Hash(k, 1834) - 0.5f), 7f * (Hash(k, 1835) - 0.5f), 8f * (Hash(k, 1836) - 0.5f));
                            of(k % 5 == 2 ? rust : skin).Box(new Vector3(0.8f * k, 2f * (Hash(k, 1837) - 0.5f), 3f * (Hash(k, 1838) - 0.5f)), new Vector3(0.42f, 11f + 3f * Hash(k, 1839), 16f + 5f * Hash(k, 1840)), q);
                            if (k % 4 == 0) of(cut).Beam(new Vector3(0.8f * k, -4f, -8.6f), new Vector3(0.8f * k, 3f, -8.6f), 0.13f);
                        }
                });
            }
            for (int i = 0; i < 8; i++) Flank(Pick(heaps, i), i * 2.4f + 1.7f, 17f + 10f * Hash(i, 1845), (i + 0.15f) * Span / 8f, 0.9f + 0.4f * Hash(i, 1846));

            // Anchor chain, run out between them for as far as one can see.
            Transform links = Node("Anchor Chain", Vector3.zero);
            const float period = Span * 0.25f;
            Sculpt chain = new Sculpt();
            const int count = 18;
            for (int c = 0; c < 3; c++)
                for (int i = 0; i < count; i++)
                {
                    Vector3 P(float at)
                    {
                        float u = at / count * Tunnel.TwoPi, a = 0.5f + c * 2.2f;
                        return Around(a + 0.1f * Mathf.Sin(u + c), 20f + 3f * c + 1.8f * Mathf.Cos(u + c * 2f), at / count * period);
                    }
                    Vector3 p = P(i + 0.5f), d = (P(i + 1f) - P(i)).normalized;
                    Quaternion q = Quaternion.LookRotation(d) * Quaternion.Euler(0f, 0f, i % 2 * 90f + 20f * c);
                    for (int e = -1; e <= 1; e += 2)
                    {
                        chain.Beam(p + q * new Vector3(e * 0.95f, 0f, -1.2f), p + q * new Vector3(e * 0.95f, 0f, 1.2f), 0.56f);
                        chain.Beam(p + q * new Vector3(0.95f, 0f, e * 1.2f), p + q * new Vector3(0.4f, 0f, e * 1.9f), 0.54f).Beam(p + q * new Vector3(-0.95f, 0f, e * 1.2f), p + q * new Vector3(-0.4f, 0f, e * 1.9f), 0.54f).Beam(p + q * new Vector3(-0.45f, 0f, e * 1.9f), p + q * new Vector3(0.45f, 0f, e * 1.9f), 0.54f);
                    }
                    chain.Beam(p - q * Vector3.right * 0.9f, p + q * Vector3.right * 0.9f, 0.4f);
                }
            Part(links, "Links", chain.Done("anchor chain"), chainy, Vector3.zero, Vector3.zero, Vector3.one);
            Strew(links, period);

            Transform bolt = Model("Pump", of => { of(rust).Tube(new[] { new Vector3(0f, 0f, -1.4f), new Vector3(0f, 0f, -1.2f), new Vector3(0f, 0f, 0.8f), new Vector3(0f, 0f, 1f) }, new[] { 0.8f, 1.2f, 1.2f, 0.6f }, 12); of(pipe).Tube(new[] { new Vector3(0f, 1f, 0f), new Vector3(0f, 2.2f, 0.3f), new Vector3(0f, 2.6f, 1.6f) }, new[] { 0.4f, 0.4f, 0.34f }, 8).Tube(new[] { new Vector3(0f, 0f, 0.8f), new Vector3(0.3f, 0f, 2.4f) }, new[] { 0.4f, 0.3f }, 8); });
            var kinds = new[] { bolt };
            for (int i = 0; i < 18; i++) Adrift(Pick(kinds, i), i * 2.4f, 13.6f + 12f * Hash(i, 1850), (i + Hash(i, 1851)) * Span / 18f, 0.6f + 0.7f * Hash(i, 1852), new Vector3(Hash(i, 1853), Hash(i, 1854), 0f) * 360f, new Vector3(8f, 5f, 3f) * (Hash(i, 1855) - 0.5f));
            Specks(60, Shine(t => Color.Lerp(t.Rock, t.Accent, 0.4f) * 0.6f), new Vector3(0.05f, 0.05f, 0.05f), Vector3.zero, 28f, 1f, 1858);
        }

        /// <summary>The landmark of the Line of Engines: the whole dead line, stern after stern, going down to the centre in one long curve.</summary>
        Transform DownToTheCentre()
        {
            Transform end = Node("The Long Line", Vector3.zero);
            Material steel = Ramp(t => t.Background * 0.6f, t => Color.Lerp(t.Background, t.Fog, 0.75f), t => Color.Lerp(t.Fog, t.Rock, 0.4f), t => Color.Lerp(t.Fog, t.Rock, 0.95f));
            Sculpt hulls = new Sculpt(), works = new Sculpt();
            var drain = new Vector3(15f, 7f, 30f);
            for (int i = 0; i < 26; i++)
            {
                // Winding in: big and near out at the left, small and close together toward the middle.
                float u = i / 25f, a = 3.5f + 4.4f * u, far = Mathf.Lerp(72f, 4f, Mathf.Pow(u, 0.62f)), wander = 1f + 0.16f * (Hash(i, 1860) - 0.5f);
                Vector3 P(float at) { float v = Mathf.Clamp01(at), b = 3.5f + 4.4f * v, f = Mathf.Lerp(72f, 4f, Mathf.Pow(v, 0.62f)) * wander; return drain + new Vector3(Mathf.Cos(b) * f, Mathf.Sin(b) * f * 0.5f, -26f * (1f - v)); }
                Vector3 p = P(u), d = (P(u + 0.03f) - P(u - 0.01f)).normalized;
                Flagship(hulls, works, p, Quaternion.LookRotation(d + Vector3.forward * 0.35f) * Quaternion.Euler(0f, 0f, 120f * (Hash(i, 1861) - 0.5f)), Mathf.Lerp(40f, 3.5f, Mathf.Pow(u, 0.6f)), i);
            }
            var sun = new Vector3(0.35f, 0.75f, -0.35f);
            Painted(end, hulls.Done("the long line"), steel, sun);
            Painted(end, works.Done("the long line's works"), steel, sun, 0.1f);
            centre = Lit(end, drain + Vector3.forward * 6f, 96f, 54f, Color.white, 1f);
            return end;
        }
    }
}
