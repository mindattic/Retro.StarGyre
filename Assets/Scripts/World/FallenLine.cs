using System;
using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Stage 20 (RSG-T281): the place where the war was to be signed away, in three districts. Everything in it falls one way, down and to
    /// the right, at one speed. The Meeting Place is what was built between the fleets for the day: decks, gangways and strings of lamps,
    /// torn from their moorings by the current. Between two ships that are going down side by side is the Long Slide, where both fleets
    /// fall burning toward the flagships, which are driven through each other. Through the breach is the space between those two hulls,
    /// grey iron overhead and violet crystal below, and the boats of both getting clear.
    /// </summary>
    public sealed class FallenLine : Theatre
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() => Biomes.Add<FallenLine>(Scenery.FallenLine, new Biome
        {
            Stars = true, FogStart = 46f, FogEnd = 178f, Natural = Kin.Hull, Beams = Kin.Hull, Open = true, Room = 34f,
            Round = new Surrounds.Place { Banks = 30, Thick = 0.28f, Size = 46f, Tint = 0.2f }
        });

        // The same slope the pieces that cross the lane fall down (Act02B, Fallen).
        const float Slope = -0.92f;
        static readonly Vector3 Way = new Vector3(Mathf.Cos(Slope), Mathf.Sin(Slope), 0f), Off = new Vector3(-Way.y, Way.x, 0f);
        static readonly Color Gold = new Color(1f, 0.76f, 0.34f), Flame = new Color(1f, 0.46f, 0.14f), Violet = new Color(0.62f, 0.4f, 1f), White = new Color(0.9f, 0.95f, 1f);

        District meeting, slide, hulls;
        readonly List<KeyValuePair<Item, Vector2>> falling = new List<KeyValuePair<Item, Vector2>>();
        readonly List<(MeshRenderer R, Item It, float Late, Color C, bool Fire)> lights = new List<(MeshRenderer, Item, float, Color, bool)>();
        readonly List<MeshRenderer> broadside = new List<MeshRenderer>();
        MeshRenderer drain, magazine, glow, limb;

        protected override District[] Course() => new[]
        {
            meeting = new District
            {
                Name = "The Meeting Place",
                Look = t =>
                {
                    t.Rock = new Color(0.46f, 0.41f, 0.58f); t.Accent = new Color(1f, 0.8f, 0.4f);
                    t.Fog = new Color(0.17f, 0.115f, 0.245f); t.Background = new Color(0.055f, 0.034f, 0.095f); t.FogStart = 48f; t.FogEnd = 184f;
                },
                Build = MeetingPlace, Mark = Drain, Up = -2f
            },
            slide = new District
            {
                Name = "The Long Slide", From = 0.27f,
                Look = t =>
                {
                    t.Rock = new Color(0.47f, 0.38f, 0.37f); t.Accent = new Color(1f, 0.5f, 0.18f);
                    t.Fog = new Color(0.185f, 0.095f, 0.11f); t.Background = new Color(0.06f, 0.026f, 0.042f); t.FogStart = 42f; t.FogEnd = 172f;
                },
                Air = new Surrounds.Place { Banks = 40, Thick = 0.36f, Size = 40f, Tint = 0.18f },
                Build = LongSlide, Mark = BrokenCross, Gate = SideBySide, Up = 4f
            },
            hulls = new District
            {
                Name = "Between the Hulls", From = 0.6f,
                Look = t =>
                {
                    t.Rock = new Color(0.4f, 0.42f, 0.47f); t.Accent = new Color(1f, 0.74f, 0.36f);
                    t.Fog = new Color(0.075f, 0.095f, 0.12f); t.Background = new Color(0.022f, 0.03f, 0.044f); t.FogStart = 40f; t.FogEnd = 172f;
                },
                Air = new Surrounds.Place { Banks = 22, Thick = 0.2f, Size = 30f, Tint = 0.05f, Pale = 0.2f },
                Build = BetweenHulls, Mark = WorldInTow, Gate = Breach, Up = 6f
            }
        };

        protected override void Live(float dt, float speed)
        {
            // Sliding all the while, and where it was put by the time it is near.
            foreach (var kv in falling)
            {
                if (!kv.Key.T.gameObject.activeSelf) continue;
                float back = Mathf.Max(0f, kv.Key.Pos.z - 34f) * 0.075f;
                kv.Key.Pos.x = kv.Value.x - Way.x * back;
                kv.Key.Pos.y = kv.Value.y - Way.y * back;
            }
            foreach (var l in lights)
            {
                if (!l.It.T.gameObject.activeSelf) continue;
                float near = Ease(135f, 85f, l.It.Pos.z);
                float on = l.Fire ? 0.65f + 0.35f * Mathf.PerlinNoise(Clock * 4f, l.Late * 40f) : Mathf.PerlinNoise(Clock * 2.2f, l.Late * 40f) < 0.3f ? 0.25f : 1f;
                Look.Fade(l.R, l.C * (near * on), Color.black, 0.999f);
            }
            if (Marked == meeting)
            {
                float s = Sight(meeting) * Thinned;
                Look.Fade(drain, new Color(0.7f, 0.45f, 0.95f) * ((0.3f + 0.03f * Mathf.Sin(Clock * 0.6f)) * s), Color.black, 0.999f);
            }
            if (Marked == slide)
            {
                float s = Sight(slide) * Thinned;
                Look.Fade(magazine, Gold * ((0.6f + 0.25f * Mathf.PerlinNoise(Clock * 5f, 3f)) * s), Color.black, 0.999f);
                Look.Fade(glow, Flame * ((0.24f + 0.05f * Mathf.PerlinNoise(Clock * 2f, 9f)) * s), Color.black, 0.999f);
                for (int i = 0; i < broadside.Count; i++)
                {
                    // The guns go on, by themselves: one side, then the other.
                    float beat = Mathf.Repeat(Clock * 0.5f + (i % 2) * 0.5f + (i / 2) * 0.05f, 1f), k = Mathf.Exp(-beat * 12f) * s;
                    broadside[i].enabled = k > 0.02f;
                    if (broadside[i].enabled) Look.Fade(broadside[i], (i % 2 == 0 ? Violet : Gold) * (0.9f * k), Color.black, 0.999f);
                }
            }
            if (Marked == hulls) Look.Fade(limb, new Color(0.45f, 0.72f, 0.9f) * (0.17f * Thinned * Sight(hulls)), Color.black, 0.999f);
        }

        /// <summary>Put a thing where it falls: it comes down the slope as it comes near.</summary>
        Item Fall(Item it) { falling.Add(new KeyValuePair<Item, Vector2>(it, it.Pos)); return it; }
        void Burning(Item it, Vector3 at, float wide, Color c, bool fire = true)
            => lights.Add((Part(it.T, fire ? "Fire" : "Lamp", Look.HaloCard, Look.Halo(Color.white, 1f), at, Vector3.zero, new Vector3(wide, wide * 0.8f, 1f)).GetComponent<MeshRenderer>(), it, Hash(lights.Count, 1400), c, fire));

        /// <summary>Along the slope, rolled a little about it and leaning toward or away from the way ahead.</summary>
        static Vector3 Downhill(float ahead, float roll) => (Quaternion.LookRotation(new Vector3(Way.x, Way.y, ahead), Off) * Quaternion.Euler(0f, 0f, roll)).eulerAngles;

        // ---------------------------------------------------------------- the Meeting Place

        void MeetingPlace()
        {
            Material deck = Solid(t => t.Rock * 0.54f, 0.07f, Surface.Plate, 5f), frame = Solid(t => t.Rock * 0.3f, 0.06f), rail = Solid(t => Color.Lerp(t.Rock, Color.white, 0.4f) * 0.7f, 0.12f), lamp = Shine(t => t.Accent * 1.25f), plain = Solid(t => t.Rock * 0.42f, 0.06f, Surface.Plate, 5f);
            // Lengths of gangway: a plated walk on a girder, posts and a rail along both sides, a lamp on every other post.
            void Walk(Func<Material, Sculpt> of, Vector3 a, Vector3 b, bool whole, int salt)
            {
                Vector3 d = (b - a).normalized, side = Vector3.Cross(Vector3.up, d).normalized, up = Vector3.Cross(d, side);
                Quaternion q = Quaternion.LookRotation(d, up);
                int bays = Mathf.Max(3, Mathf.RoundToInt((b - a).magnitude / 2.2f));
                float bay = (b - a).magnitude / bays;
                Girders(of(frame), a - up * 0.9f, b - up * 0.9f, 1.3f, 0.2f, bays);
                for (int i = 0; i < bays; i++)
                {
                    Vector3 p = a + d * ((i + 0.5f) * bay);
                    if (whole || Hash(i, salt) > 0.14f) of(deck).Box(p, new Vector3(3f, 0.18f, bay * 0.95f), q);
                    for (int e = -1; e <= 1; e += 2)
                    {
                        if (!whole && Hash(i * 2 + e, salt + 1) < 0.25f) continue;
                        Vector3 foot = p + side * (1.45f * e);
                        of(rail).Beam(foot, foot + up * 1.35f, 0.12f).Beam(foot + up * 1.35f - d * bay * 0.5f, foot + up * 1.35f + d * bay * 0.5f, 0.1f).Beam(foot + up * 0.7f - d * bay * 0.5f, foot + up * 0.7f + d * bay * 0.5f, 0.06f);
                        if (i % 2 == 0) of(lamp).Lump(foot + up * 1.62f, Vector3.one * 0.2f, Quaternion.identity, 0f, 7, 5);
                    }
                }
            }
            var walks = new Transform[3];
            for (int n = 0; n < walks.Length; n++)
            {
                int salt = 1410 + n * 4, kind = n;
                walks[n] = Model("Gangway", of =>
                {
                    float half = 9f + 4f * kind;
                    Walk(of, new Vector3(0f, 0f, -half), new Vector3(0f, 0f, half), kind == 0, salt);
                    // One end has kept the collar it was made fast by; the other was wrenched off.
                    of(frame).Box(new Vector3(0f, 0.3f, -half), new Vector3(4.2f, 3.6f, 0.7f)).Box(new Vector3(0f, 0.3f, -half - 0.8f), new Vector3(3.4f, 2.8f, 1f));
                    for (int i = 0; i < 6; i++) of(frame).Beam(new Vector3(0.6f * (i - 2.5f), -0.8f, half - 0.4f), new Vector3(0.7f * (i - 2.5f) + Hash(i, salt + 2) - 0.5f, -1.2f - Hash(i, salt + 3), half + 1.4f + 1.6f * Hash(i, salt)), 0.13f);
                });
            }
            for (int i = 0; i < 13; i++)
            {
                float a = i * 2.4f + 0.2f;
                Item it = Fall(Set(Pick(walks, i), new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (15f + 9f * Hash(i, 1424)), (i + 0.4f) * Span / 13f, Downhill(1.1f * (Hash(i, 1425) - 0.35f), 40f * (Hash(i, 1426) - 0.5f)), 0.9f + 0.3f * Hash(i, 1427)));
                Burning(it, new Vector3(0f, 1.6f, 2f), 7f, Gold * 0.42f, false);
            }

            // The decks themselves: a floor of eight sides, a canopy half gone, and two rows of seats that nobody sat down in.
            var decks = new Transform[2];
            for (int n = 0; n < decks.Length; n++)
            {
                int kind = n;
                decks[n] = Model("Meeting Deck", of =>
                {
                    const float r = 8.5f;
                    Vector3 C(int i, float at, float y) => new Vector3(Mathf.Cos((i + 0.5f) * Mathf.PI / 4f) * at, y, Mathf.Sin((i + 0.5f) * Mathf.PI / 4f) * at);
                    for (int i = 0; i < 8; i++)
                    {
                        of(deck).Face(C(i, 0f, 0f), C(i, r, 0f), C(i + 1, r, 0f), C(i + 1, 0f, 0f), Vector3.up).Face(C(i, 0f, -0.8f), C(i, r, -0.8f), C(i + 1, r, -0.8f), C(i + 1, 0f, -0.8f), Vector3.down);
                        of(frame).Beam(C(i, r, -0.4f), C(i + 1, r, -0.4f), 0.9f).Beam(C(i, r, -0.9f), new Vector3(0f, -4.4f, 0f), 0.34f);
                        of(rail).Beam(C(i, r * 0.96f, 1.3f), C(i + 1, r * 0.96f, 1.3f), 0.12f);
                        if (i < 6 - kind * 2)
                        {
                            of(frame).Beam(C(i, r * 0.96f, 0f), C(i, r * 0.96f, 5f), 0.3f);
                            of(plain).Sheet(C(i, r * 1.06f, 5f), C(i + 1, r * 1.06f, 5f), new Vector3(0f, 7f, 0f), new Vector3(0f, 7f, 0f));
                            of(lamp).Lump(C(i, r * 0.94f, 4.6f), Vector3.one * 0.26f, Quaternion.identity, 0f, 7, 5);
                        }
                    }
                    of(frame).Tube(new[] { new Vector3(0f, -0.8f, 0f), new Vector3(0f, -5.4f, 0f), new Vector3(0f, -6.4f, 0f) }, new[] { 1.4f, 1.1f, 0f }, 10);
                    of(plain).Box(new Vector3(0f, 0.8f, 0f), new Vector3(1.8f, 0.2f, 7f)).Box(new Vector3(0f, 0.4f, 0f), new Vector3(0.8f, 0.7f, 5.6f));
                    for (int k = 0; k < 10; k++) { float e = k % 2 * 2f - 1f, z = (k / 2 - 2) * 1.4f; of(frame).Box(new Vector3(e * 2f, 0.5f, z), new Vector3(0.8f, 0.2f, 0.8f)).Box(new Vector3(e * 2.4f, 1f, z), new Vector3(0.14f, 1.1f, 0.8f)); }
                });
            }
            for (int i = 0; i < 5; i++)
            {
                float a = 0.9f + i * 1.3f;
                Item it = Fall(Set(Pick(decks, i), new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (19f + 5f * Hash(i, 1431)), (i + 0.6f) * Span / 5f, new Vector3(-24f + 20f * Hash(i, 1432), 60f * Hash(i, 1433), Slope * Mathf.Rad2Deg + 14f * Hash(i, 1434)), 1f));
                Burning(it, new Vector3(0f, 3.4f, 0f), 15f, Gold * 0.34f, false);
            }

            // Strings of lamps that ran from ship to ship, and the escorts that came with them, some still lit.
            var strings = new Transform[2];
            for (int n = 0; n < 2; n++)
            {
                int kind = n;
                strings[n] = Model("Lamp String", of =>
                {
                    Vector3 P(float u) => new Vector3(1.6f * Mathf.Sin(u * 5f + kind), 1.2f * Mathf.Cos(u * 4f), (u - 0.5f) * 30f);
                    for (int i = 0; i < 24; i++) { of(frame).Beam(P(i / 24f), P((i + 1) / 24f), 0.09f); if (i % 2 == 0 && Hash(i, 1436 + kind) > 0.25f) of(lamp).Lump(P(i / 24f) + Vector3.down * 0.24f, Vector3.one * 0.24f, Quaternion.identity, 0f, 7, 5); }
                });
            }
            for (int i = 0; i < 9; i++) { float a = i * 2.4f + 1.5f; Fall(Set(Pick(strings, i), new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (15f + 6f * Hash(i, 1440)), (i + 0.1f) * Span / 9f, Downhill(0.5f * Hash(i, 1441), 0f))); }
            string[] kinds = { "VoidWhale", "GalacticLeopard", "CraizanStar", "ForceBadger" };
            for (int i = 0; i < 7; i++)
            {
                float a = i * 2.4f + 2.6f;
                Fall(Set(Vessel(kinds[i % 4], i * 2 + 3, i % 2 == 0 ? Livery.Red : Livery.Blue, 28f + 14f * Hash(i, 1444), i % 3 == 2 ? 0f : 1.1f, plain, frame), new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (27f + 9f * Hash(i, 1445)), (i + 0.75f) * Span / 7f, Downhill(-0.4f + 0.8f * Hash(i, 1446), 50f * (Hash(i, 1447) - 0.5f))));
            }
            Streaks(60, Shine(t => Color.Lerp(t.Rock, t.Accent, 0.5f) * 0.8f), 1450);
        }

        /// <summary>Grit, going the way everything goes.</summary>
        void Streaks(int many, Material m, int salt)
        {
            Mesh speck = MeshKit.Octa(1f, 1f, 1f);
            for (int i = 0; i < many; i++)
                Fall(Stream("Grit", speck, m, Around(Hash(i, salt) * Tunnel.TwoPi, Mathf.Lerp(13f, 30f, Hash(i, salt + 1)), Back + (i + Hash(i, salt + 2)) * Span / many), Downhill(0f, 0f), new Vector3(0.05f, 0.05f, 0.5f) * (0.6f + 0.8f * Hash(i, salt + 3)), default, 1.02f));
        }

        /// <summary>The landmark of the Meeting Place: the current, seen as what it has taken: a river of lights and hulls going down out of the sky.</summary>
        Transform Drain()
        {
            Transform end = Node("The Current", Vector3.zero);
            Material dust = Ramp(t => Color.Lerp(t.Background, t.Fog, 0.5f), t => t.Fog * 1.15f, t => Color.Lerp(t.Fog, t.Rock, 0.5f), t => Color.Lerp(t.Rock, t.Accent, 0.4f) * 0.9f);
            Material lamps = Distant(t => Color.Lerp(t.Fog, t.Accent, 0.85f));
            Sculpt grit = new Sculpt(), ships = new Sculpt(), works = new Sculpt(), lit = new Sculpt();
            var mouth = new Vector3(46f, -44f, 12f);
            Vector3 River(float u, float across, float deep)
            {
                // It comes in wide over the upper left, bends down and draws together.
                float wide = Mathf.Lerp(44f, 3f, Mathf.Pow(u, 0.7f));
                Vector3 mid = Vector3.Lerp(new Vector3(-86f, 58f, 0f), mouth, u) + Off * (-15f * Mathf.Sin(u * Mathf.PI));
                return mid + Off * (across * wide) + Vector3.forward * (deep * wide * 0.5f);
            }
            for (int i = 0; i < 520; i++)
            {
                float u = Mathf.Pow(Hash(i, 1460), 0.75f), x = Hash(i, 1461) + Hash(i, 1462) - 1f, z = Hash(i, 1463) - 0.5f, l = 0.012f + 0.035f * Hash(i, 1464), r = Mathf.Lerp(0.34f, 0.1f, u) * (0.4f + Hash(i, 1465));
                Vector3 a = River(u, x, z), b = River(Mathf.Min(1f, u + l), x, z);
                (i % 9 == 0 ? lit : grit).Tube(new[] { a, Vector3.Lerp(a, b, 0.7f), b }, new[] { 0f, r, 0f }, 4);
            }
            for (int i = 0; i < 17; i++)
            {
                float u = 0.06f + 0.05f * i, x = 1.3f * (Hash(i, 1466) - 0.5f);
                Vector3 a = River(u, x, 0f), b = River(u + 0.02f, x, 0f);
                Flagship(ships, works, a, Quaternion.LookRotation(b - a, Off) * Quaternion.Euler(0f, 0f, 60f * (Hash(i, 1467) - 0.5f)), Mathf.Lerp(26f, 5f, u) * (0.6f + 0.6f * Hash(i, 1468)), i);
            }
            var sun = new Vector3(0.5f, -0.1f, -0.6f);
            Painted(end, grit.Done("grit"), dust, sun);
            Painted(end, ships.Done("taken ships"), dust, sun);
            Painted(end, works.Done("taken ships' works"), dust, sun, 0.1f);
            MeshKit.Child(end, "Lamps", lit.Done("lamps"), lamps, Vector3.zero, Vector3.zero);
            drain = Lit(end, mouth + new Vector3(-4f, 5f, 4f), 96f, 74f, Color.white, 1f);
            return end;
        }

        // ---------------------------------------------------------------- side by side, and the Long Slide

        /// <summary>The way in: the slot between two ships going down side by side, made fast to each other by what is left of their gangways.</summary>
        void SideBySide()
        {
            Material plain = Solid(t => t.Rock * 0.46f, 0.06f, Surface.Plate, 6f), works = Solid(t => t.Rock * 0.24f, 0.05f, Surface.Plate, 4f), hot = Shine(t => t.Accent * 1.2f);
            for (int e = -1; e <= 1; e += 2)
            {
                Transform ship = Vessel(e < 0 ? "VoidWhale" : "GalacticLeopard", e < 0 ? 5 : 3, e < 0 ? Livery.Red : Livery.Blue, 92f, 0.7f, plain, works);
                Set(ship, (Vector2)Off * (e * 15f), 3f, Downhill(0.12f * e, e < 0 ? 0f : 180f), 1f, true);
            }
            Portal(Model("Grapples", of =>
            {
                foreach (float x in new[] { -31f, -24f, -18.5f, 18.5f, 25f, 33f })
                {
                    Vector3 a = Way * x + Off * 20f + Vector3.forward * 4f * Hash((int)x, 1470), b = Way * (x + 5f * (Hash((int)x, 1471) - 0.5f)) - Off * 20f;
                    // Kept outside the lane: slack lines bow away from it.
                    Vector3 P(float u) => Vector3.Lerp(a, b, u) + Way * (Mathf.Sign(x) * 4f * Mathf.Sin(u * Mathf.PI));
                    for (int i = 0; i < 9; i++) of(works).Beam(P(i / 9f), P((i + 1) / 9f), 0.34f);
                    if (Mathf.Abs(x) > 22f && Mathf.Abs(x) < 28f) Girders(of(plain), a, b, 2f, 0.3f, 12);
                    of(hot).Beam(P(0.44f), P(0.47f), 0.42f);
                }
            }));
        }

        void LongSlide()
        {
            Material red = Solid(t => Color.Lerp(t.Rock, new Color(0.6f, 0.2f, 0.16f), 0.5f) * 0.5f, 0.06f, Surface.Plate, 5f), blue = Solid(t => Color.Lerp(t.Rock, new Color(0.24f, 0.32f, 0.56f), 0.55f) * 0.52f, 0.06f, Surface.Plate, 5f), works = Solid(t => t.Rock * 0.22f, 0.05f, Surface.Plate, 4f), bones = Solid(t => t.Rock * 0.24f, 0.05f), ember = Shine(t => t.Accent * 1.2f);
            // Hulls torn open, bow first down the slope, each with its fire streaming back up it.
            var wrecks = new Transform[4];
            for (int n = 0; n < wrecks.Length; n++)
            {
                int seed = 1480 + n * 6;
                Material own = n % 2 == 0 ? red : blue;
                float wide = n < 2 ? 4.6f : 3.4f, high = n < 2 ? 4f : 4.6f, length = n < 2 ? 30f : 22f;
                wrecks[n] = Model("Falling Hull", of =>
                {
                    Wreck(of(own), of(works), of(bones), of(ember), Vector3.back * length * 0.5f, Quaternion.identity, wide, high, length, 0.8f, seed);
                    if (seed % 12 == 0) Topside(of(own), of(works), Vector3.back * length * 0.5f, Quaternion.identity, wide, high, length);
                });
            }
            for (int i = 0; i < 12; i++)
            {
                float a = i * 2.4f + 0.5f;
                Item it = Fall(Set(Pick(wrecks, i), new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (17f + 12f * Hash(i, 1505)), (i + 0.5f) * Span / 12f, Downhill(0.7f * (Hash(i, 1506) - 0.5f), 90f * (Hash(i, 1507) - 0.5f)), 0.7f + 0.45f * Hash(i, 1508)));
                Burning(it, new Vector3(0f, 0f, i % 4 < 2 ? -12f : -9f), 15f, Flame * 0.62f);
                Burning(it, new Vector3(0f, 0f, i % 4 < 2 ? -20f : -15f), 9f, Flame * 0.32f);
            }
            string[] kinds = { "CraizanStar", "VoidWhale", "StriderOx", "GalacticLeopard", "ForceBadger" };
            for (int i = 0; i < 8; i++)
            {
                float a = i * 2.4f + 1.9f;
                Fall(Set(Vessel(kinds[i % 5], i * 5 + 2, i % 2 == 0 ? Livery.Blue : Livery.Red, 20f + 16f * Hash(i, 1511), 0f, red, works), new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (20f + 12f * Hash(i, 1512)), (i + 0.2f) * Span / 8f, Downhill(0.8f * (Hash(i, 1513) - 0.5f), 120f * (Hash(i, 1514) - 0.5f))));
            }
            // Plate and frames: every piece lying the same way, as leaves do on a stream.
            var scrap = new Transform[4];
            for (int n = 0; n < scrap.Length; n++)
            {
                int kind = n;
                scrap[n] = Model("Falling Plate", of =>
                {
                    Material own = kind % 2 == 0 ? red : blue;
                    for (int k = 0; k < 4; k++) of(k == 2 ? works : own).Box(new Vector3(0.9f * (k % 2) - 0.45f, 0.1f * k, 1.9f * (k / 2) - 1f + 0.4f * Hash(k, 1516 + kind)), new Vector3(1.1f + 0.7f * Hash(k, 1518 + kind), 0.14f, 1.8f + Hash(k, 1520 + kind)), Quaternion.Euler(9f * (Hash(k, 1522) - 0.5f), 12f * (Hash(k, 1523 + kind) - 0.5f), 16f * (Hash(k, 1524 + kind) - 0.5f)));
                    for (int k = 0; k < 3; k++) of(bones).Beam(new Vector3(k * 0.8f - 0.8f, -0.12f, -2.4f - Hash(k, 1526 + kind)), new Vector3(k * 0.8f - 0.7f, -0.12f, 2.2f), 0.14f);
                    if (kind == 1) of(ember).Beam(new Vector3(-0.9f, 0.1f, -2.1f), new Vector3(0.8f, 0.1f, -2.3f), 0.09f);
                });
            }
            for (int i = 0; i < 44; i++)
            {
                float a = i * 2.4f;
                Fall(Set(Pick(scrap, i), new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (13.6f + 16f * Hash(i, 1530) * Hash(i, 1531)), (i + Hash(i, 1532)) * Span / 44f, Downhill(0.5f * (Hash(i, 1533) - 0.5f), 360f * Hash(i, 1534)), 0.6f + 1.1f * Hash(i, 1535) * Hash(i, 1536)));
            }
            Streaks(90, Shine(t => t.Accent * 1.15f), 1540);
        }

        /// <summary>The landmark of the Long Slide: the two flagships driven through each other at the bow, and still firing.</summary>
        Transform BrokenCross()
        {
            Transform end = Node("The Broken Cross", Vector3.zero);
            Material crystal = Ramp(t => t.Background * 0.5f, t => new Color(0.15f, 0.08f, 0.21f), t => new Color(0.33f, 0.2f, 0.52f), t => new Color(0.66f, 0.5f, 0.86f));
            Material iron = Ramp(t => t.Background * 0.5f, t => new Color(0.14f, 0.09f, 0.1f), t => new Color(0.34f, 0.29f, 0.29f), t => new Color(0.68f, 0.56f, 0.48f));
            Material hot = Distant(t => t.Accent * 1.3f);
            var sun = new Vector3(0.1f, 0.85f, -0.45f);
            Quaternion[] lie = { Quaternion.Euler(28f, 74f, 0f), Quaternion.Euler(33f, -72f, 0f) };
            for (int e = 0; e < 2; e++)
            {
                Sculpt hull = new Sculpt(), works = new Sculpt();
                // Bow down into the other, a third of her length past it.
                Vector3 at = lie[e] * new Vector3(0f, 0f, -26f) + new Vector3(0f, 0f, e == 0 ? 3f : -2f);
                Flagship(hull, works, at, lie[e], 86f, 1550 + e);
                if (e == 0)
                    // Crystal grown over her armour, in ridges raked aft.
                    for (int i = 0; i < 40; i++)
                    {
                        float u = -38f + 1.75f * i, side = i % 2 * 2f - 1f;
                        Vector3 root = at + lie[e] * new Vector3(side * (3f + 2.6f * Hash(i, 1552)), 2f - 3f * Hash(i, 1553), u);
                        hull.Tube(new[] { root, root + lie[e] * new Vector3(side * 2.2f, 1.6f, -2.4f), root + lie[e] * new Vector3(side * 3.4f, 3.6f + 3f * Hash(i, 1554), -7f) }, new[] { 1.1f, 1.3f, 0f }, 6);
                    }
                Painted(end, hull.Done(e == 0 ? "crystal flagship" : "iron flagship"), e == 0 ? crystal : iron, sun);
                Painted(end, works.Done("flagship's works"), e == 0 ? crystal : iron, sun, 0.12f);
                for (int k = 0; k < 4; k++) broadside.Insert(k * (e + 1) + e, Lit(end, at + lie[e] * new Vector3(0f, 6f, -26f + 13f * k) + Vector3.back * 8f, 15f, 10f, Color.white, 1f));
            }
            // Where they meet nothing is whole: plate driven up in a heap, and fire in the cracks of it.
            Sculpt heap = new Sculpt(), fire = new Sculpt();
            for (int i = 0; i < 46; i++)
            {
                float a = i * 2.4f, r = 1.5f + 9f * Hash(i, 1556);
                Quaternion q = Quaternion.Euler(360f * Hash(i, 1557), 360f * Hash(i, 1558), 0f);
                var p = new Vector3(Mathf.Cos(a) * r * 0.8f, Mathf.Sin(a) * r, -5f + 4f * Hash(i, 1559));
                heap.Box(p, new Vector3(1.4f + 4f * Hash(i, 1560), 0.5f, 3f + 5f * Hash(i, 1561)), q);
                if (i % 3 == 0) fire.Beam(p, p + q * new Vector3(0f, 0.3f, 4f), 0.34f);
            }
            Painted(end, heap.Done("crushed bows"), iron, sun, 0.05f);
            MeshKit.Child(end, "Fire", fire.Done("fire in the bows"), hot, Vector3.zero, Vector3.zero);
            magazine = Lit(end, new Vector3(0f, 0f, -10f), 26f, 22f, Color.white, 1f);
            glow = Lit(end, new Vector3(0f, 4f, 24f), 150f, 92f, Color.white, 1f);
            return end;
        }

        // ---------------------------------------------------------------- the breach, and between the hulls

        /// <summary>The way in: a hole blown right through, iron at the top of it and crystal at the bottom, where the one ship has been driven into the other.</summary>
        void Breach()
        {
            Material[] tone =
            {
                Solid(t => new Color(0.17f, 0.175f, 0.19f), 0.05f, Surface.Plate, 6f), Solid(t => new Color(0.1f, 0.1f, 0.115f), 0.04f, Surface.Plate, 4f),
                Solid(t => new Color(0.17f, 0.12f, 0.27f), 0.09f, Surface.Ice, 6f), Solid(t => new Color(0.1f, 0.075f, 0.16f), 0.06f, Surface.Ice, 5f)
            };
            Material hot = Shine(t => t.Accent * 1.25f), bones = Solid(t => t.Rock * 0.22f, 0.05f);
            Transform g = Node("Breach", Vector3.zero);
            float Hole(float a, float u) => Torn(a, 14.6f, 2.6f, 1570) + 2.4f * Mathf.Pow(Mathf.Abs(u - 0.5f) * 2f, 2f);
            bool Iron(float a) => Mathf.Sin(a) + 0.22f * Mathf.Sin(a * 3f + 1f) > 0f;
            Mesh[] made = Bore(Hole, a => 62f + 5f * Mathf.Sin(a * 5f), -4.5f, 4.5f, 66, 0.35f, tone.Length, (a, r, face) => (Iron(a) ? 0 : 2) + (face == 0 ? 1 : 0));
            for (int i = 0; i < made.Length; i++) if (made[i] != null) MeshKit.Child(g, i < 2 ? "Iron" : "Crystal", made[i], tone[i], Vector3.zero, Vector3.zero);
            Sculpt teeth = new Sculpt(), ribs = new Sculpt(), rim = new Sculpt(), points = new Sculpt();
            for (int i = 0; i < 66; i++)
            {
                float a = (i + 0.5f) * Tunnel.TwoPi / 66f, h = Hole(a, 0f);
                if (Iron(a))
                {
                    // Plate turned back by the blast, frames standing out of it, and a few edges that have not cooled.
                    if (i % 2 == 0) teeth.Face(Around(a - 0.05f, h + 0.3f, -4.6f), Around(a + 0.05f, h + 0.3f, -4.6f), Around(a + 0.03f, h + 2f + 2f * Hash(i, 1571), -8f - 2f * Hash(i, 1572)), Around(a - 0.04f, h + 2f, -7.5f), Vector3.back).Face(Around(a - 0.05f, h + 0.3f, -4.6f), Around(a + 0.05f, h + 0.3f, -4.6f), Around(a + 0.03f, h + 2f + 2f * Hash(i, 1571), -8f - 2f * Hash(i, 1572)), Around(a - 0.04f, h + 2f, -7.5f), Vector3.forward);
                    if (i % 5 == 0) ribs.Beam(Around(a, h + 0.6f, -4.4f), Around(a + 0.03f, h + 16f, -5.4f), 0.7f);
                    if (Hash(i, 1573) > 0.62f) rim.Beam(Around(a - 0.045f, h + 0.1f, -4.7f), Around(a + 0.045f, h + 0.1f, -4.7f), 0.2f);
                }
                else if (i % 2 == 0)
                    points.Tube(new[] { Around(a, h + 3f, -3f), Around(a, h + 3.6f, -6f), Around(a + 0.05f, h + 4.6f + 4f * Hash(i, 1574), -9f - 5f * Hash(i, 1575)) }, new[] { 1.2f, 1.35f, 0f }, 6);
            }
            MeshKit.Child(g, "Turned Plate", teeth.Done("turned plate"), tone[1], Vector3.zero, Vector3.zero);
            MeshKit.Child(g, "Frames", ribs.Done("frames"), bones, Vector3.zero, Vector3.zero);
            MeshKit.Child(g, "Points", points.Done("crystal points"), tone[2], Vector3.zero, Vector3.zero);
            MeshKit.Child(g, "Hot Edge", rim.Done("hot edge"), hot, Vector3.zero, Vector3.zero);
            Portal(g);
        }

        void BetweenHulls()
        {
            const float period = Span * 0.5f;
            const int rows = 26;
            Material iron = Solid(t => t.Rock * 0.42f, 0.07f, Surface.Plate, 9f), belt = Solid(t => t.Rock * 0.26f, 0.06f, Surface.Plate, 6f), works = Solid(t => t.Rock * 0.2f, 0.05f), port = Shine(t => t.Accent * 1.15f);
            Material crystal = Solid(t => new Color(0.17f, 0.125f, 0.27f), 0.14f, Surface.Ice, 9f), pale = Solid(t => new Color(0.3f, 0.235f, 0.44f), 0.22f, Surface.Ice, 6f);
            // Overhead the flank of the iron ship, belt and bilge, its courses running the way the lane does.
            float[] ix = { -78f, -52f, -36f, -35f, -20f, -19f, 0f, 14f, 15f, 32f, 33f, 52f, 78f }, iy = { 46f, 31f, 23.4f, 21.6f, 19.4f, 17.4f, 16.6f, 17f, 19f, 21f, 22.8f, 31f, 48f };
            Loft("Iron Flank", period, rows, r =>
            {
                var o = new Vector2[ix.Length];
                for (int i = 0; i < o.Length; i++) o[i] = new Vector2(ix[i] + 0.8f * Mathf.Sin(r * Tunnel.TwoPi / rows + i), iy[i] + 0.5f + 0.5f * Mathf.Sin(r * 2f * Tunnel.TwoPi / rows + i * 0.4f) + (r % 13 == 4 ? 0.5f : 0f));
                return o;
            }, new[] { iron, belt }, (r, e) => e == 2 || e == 4 || e == 7 || e == 9 || (e >= 5 && e <= 6) ? 1 : 0, -1f);
            // Below, the other's armour: long facets of crystal that rise to ridges and fall away.
            Loft("Crystal Back", period, rows, r =>
            {
                const int n = 17;
                var o = new Vector2[n];
                for (int i = 0; i < n; i++)
                {
                    float x = (i - 8) * 8.5f, lie = 0.012f * x * x, ridge = i % 2 == 0 ? 3.4f * Mathf.Abs(Mathf.Sin(r * Tunnel.TwoPi / rows * 2f + i * 1.9f)) : 0f;
                    o[i] = new Vector2(x + (i % 2 == 0 ? 2.6f * Mathf.Sin(r * Tunnel.TwoPi / rows + i * 2.3f) : 0f), -21.5f - lie * 0.6f + ridge * (Mathf.Abs(x) < 12f ? 0.6f : 1.5f));
                }
                return o;
            }, new[] { crystal }, (r, e) => 0, 1f);

            // What stands on both: casemates with their guns run out sideways, still lit, and clusters of crystal.
            Transform mount = Model("Casemate", of =>
            {
                of(belt).Tube(new[] { new Vector3(4f, 0f, 0f), new Vector3(1.2f, 0f, 0f), new Vector3(0.3f, 0f, 0f) }, new[] { 4.2f, 3.8f, 2.6f }, 12);
                of(works).Box(new Vector3(0.6f, 2.4f, 0f), new Vector3(1.4f, 2.4f, 3.4f));
                for (int k = -1; k <= 1; k += 2) of(works).Tube(new[] { new Vector3(0.6f, 3f, k * 1f), new Vector3(0.6f, 9f, k * 1f), new Vector3(0.6f, 9.1f, k * 1f), new Vector3(0.6f, 10f, k * 1f) }, new[] { 0.4f, 0.3f, 0.44f, 0.44f }, 8);
                of(port).Box(new Vector3(0.1f, -1.4f, 1.2f), new Vector3(0.3f, 0.3f, 1f)).Box(new Vector3(0.1f, -1.4f, -1.2f), new Vector3(0.3f, 0.3f, 1f));
            });
            var one = new[] { mount };
            for (int i = 0; i < 10; i++)
            {
                float side = i % 2 * 2f - 1f, x = side * (10f + 11f * Hash(i, 1590));
                Transform t = Pick(one, i);
                Item it = Set(t, new Vector2(x, 15.6f + 0.12f * Mathf.Abs(x)), (i + 0.5f) * Span / 10f, new Vector3(0f, side > 0f ? 180f : 0f, 90f));
                if (i % 3 != 1) Burning(it, new Vector3(-0.6f, -1.4f, 0f), 6f, Gold * 0.4f, false);
            }
            var clusters = new Transform[3];
            for (int n = 0; n < clusters.Length; n++)
            {
                int salt = 1592 + n * 5;
                clusters[n] = Model("Crystal Armour", of =>
                {
                    for (int i = 0; i < 11; i++)
                    {
                        var root = new Vector3(5f, 7f * (Hash(i, salt) - 0.5f), 10f * (Hash(i, salt + 1) - 0.5f));
                        Vector3 tip = root + new Vector3(-3f - 4f * Hash(i, salt + 2), 3f * (Hash(i, salt + 3) - 0.5f), -4f - 4f * Hash(i, salt + 4));
                        of(i % 4 == 0 ? pale : crystal).Tube(new[] { root, Vector3.Lerp(root, tip, 0.7f), tip }, new[] { 1f, 1.15f, 0f }, 6);
                    }
                });
            }
            for (int i = 0; i < 16; i++) { float a = 1.5f * Mathf.PI + 1.7f * (Hash(i, 1608) - 0.5f); Flank(Pick(clusters, i), a, 15f + 4f * Mathf.Abs(Mathf.Cos(a)), (i + 0.5f) * Span / 16f, 0.9f + 0.5f * Hash(i, 1609)); }

            // Between them, out at the sides, whatever they are crushing: frames bent like straws, and torches at work on them.
            var props = new Transform[3];
            for (int n = 0; n < props.Length; n++)
            {
                int salt = 1612 + n * 6;
                props[n] = Model("Crushed Frame", of =>
                {
                    for (int i = 0; i < 4; i++)
                    {
                        float x = 2f + 2.4f * i, bow = 3f + 3f * Hash(i, salt), z = 3f * (Hash(i, salt + 1) - 0.5f);
                        var p = new Vector3[8]; var r = new float[8];
                        for (int k = 0; k < 8; k++) { float u = k / 7f; p[k] = new Vector3(x + bow * Mathf.Sin(u * Mathf.PI), -21f + 42f * u, z + 1.5f * Mathf.Sin(u * 7f + i)); r[k] = 0.7f - 0.1f * i; }
                        of(i % 2 == 0 ? works : belt).Tube(p, r, 6);
                    }
                    for (int k = 0; k < 5; k++) of(works).Beam(new Vector3(4f, -13f + 6.5f * k, -1f), new Vector3(11f, -11f + 6f * k, 1f), 0.4f);
                });
            }
            for (int i = 0; i < 10; i++)
            {
                float side = i % 2 * 2f - 1f;
                Item it = Beside(Pick(props, i), side, 0f, 17f + 12f * Hash(i, 1632), (i / 2 + 0.5f * (i % 2) + 0.2f) * Span / 5f);
                if (i % 3 == 0) Burning(it, new Vector3(3.6f, 3f - 6f * Hash(i, 1633), -1.6f), 5f, White * 0.8f);
            }

            // The boats of both fleets, making for the open.
            Material hull = Solid(t => new Color(0.6f, 0.6f, 0.6f), 0.14f), band = Solid(t => new Color(0.6f, 0.24f, 0.14f), 0.1f), lamp = Shine(t => new Color(1.2f, 1.25f, 1.3f));
            Transform boat = Model("Lifeboat", of =>
            {
                of(hull).Tube(new[] { new Vector3(0f, 0f, -2.8f), new Vector3(0f, 0f, -2.2f), new Vector3(0f, 0f, 1.6f), new Vector3(0f, 0.1f, 2.8f), new Vector3(0f, 0.1f, 3.3f) }, new[] { 0.9f, 1.15f, 1.15f, 0.7f, 0.2f }, 12);
                of(band).Tube(new[] { new Vector3(0f, 0f, -0.7f), new Vector3(0f, 0f, 0.5f) }, new[] { 1.2f, 1.2f }, 12).Tube(new[] { new Vector3(0f, 0f, -2.7f), new Vector3(0f, 0f, -3.5f) }, new[] { 0.5f, 0.75f }, 10);
                of(lamp).Box(new Vector3(0f, 0.6f, 2.5f), new Vector3(0.8f, 0.24f, 0.2f)).Box(new Vector3(0f, 1.3f, -1.5f), new Vector3(0.26f, 0.3f, 0.26f));
            }, hull);
            one = new[] { boat };
            for (int i = 0; i < 11; i++)
            {
                float side = i % 2 * 2f - 1f;
                Item it = Set(Pick(one, i), new Vector2(side * (15f + 13f * Hash(i, 1640)), 12f * (Hash(i, 1641) - 0.5f)), (i + Hash(i, 1642)) * Span / 11f, new Vector3(-6f, side * (26f + 40f * Hash(i, 1643)), 0f));
                it.Mul = 0.8f;
                Burning(it, new Vector3(0f, 1.3f, -1.7f), 4.4f, White * 0.6f, false);
            }
        }

        /// <summary>The landmark between the hulls: past the end of them, one of the worlds, dark, with boats going up to it.</summary>
        Transform WorldInTow()
        {
            Transform end = Node("World in Tow", Vector3.zero);
            Material ground = Ramp(t => Color.Lerp(t.Background, t.Fog, 0.35f), t => Color.Lerp(t.Background, t.Fog, 0.8f), t => Color.Lerp(t.Fog, new Color(0.26f, 0.4f, 0.46f), 0.5f), t => new Color(0.5f, 0.66f, 0.7f));
            Material lamps = Distant(t => new Color(0.95f, 1f, 1.05f));
            // Lit from behind and above: a thin bright edge, and land that only just shows.
            Mesh ball = MeshKit.Ico(27f, 5);
            var sun = new Vector3(-0.35f, 0.8f, 0.5f).normalized;
            Modelling.Shade(end, ball, ground, (v, n) =>
            {
                Vector3 d = v.normalized;
                float day = Vector3.Dot(d, sun), land = Modelling.Noise(d * 2.6f, 17f) + 0.6f * Modelling.Noise(d * 6f, 29f);
                return 0.1f + 0.16f * (land > 0.05f ? 1f : 0.3f) + 0.72f * Ease(0.05f, 0.75f, day) * (0.86f + 0.3f * land);
            });
            Sculpt boats = new Sculpt();
            for (int i = 0; i < 34; i++)
            {
                // Two lines of them, one from either ship, that come together on the way.
                float u = Mathf.Pow((i / 2 + Hash(i, 1650)) / 17f, 0.8f), side = i % 2 * 2f - 1f;
                Vector3 p = Vector3.Lerp(new Vector3(side * 62f, -18f, -16f), new Vector3(side * 5f, 17f, -27f), u) + new Vector3(0f, -9f * Mathf.Sin(u * Mathf.PI), 0f);
                boats.Lump(p, Vector3.one * Mathf.Lerp(0.5f, 0.2f, u), Quaternion.identity, 0f, 7, 5);
            }
            MeshKit.Child(end, "Boats", boats.Done("boat lamps"), lamps, Vector3.zero, Vector3.zero);
            limb = Lit(end, new Vector3(-6f, 15f, 30f), 96f, 70f, Color.white, 1f);
            return end;
        }
    }
}
