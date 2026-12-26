using System;
using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Stage 98, THE LAST RING: the lip of the dark, seen along its disc, all amber light. In the Long Orbit every hull that got this far
    /// goes round in line, evenly spaced, and what is left of the machine's outermost ring goes round with them. Through a bulkhead of it
    /// is the Torn Ring: one flies along the inside of the ring itself, armour, rack and ribs, whole at first and then drawn apart. Past a
    /// pair of measuring jaws is the Count: hull after hull held in the cradles where the machine checks them, and the cradles still
    /// open. One white ship is still circling before the disc.
    /// </summary>
    public sealed class LastRing : Theatre
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() => Biomes.Own<LastRing>(98);

        static readonly Color Amber = new Color(1f, 0.6f, 0.26f), Scan = new Color(0.82f, 0.92f, 1f), Alarm = new Color(1f, 0.2f, 0.08f);

        /// <summary>A hole, the plane its ring lies in, and the ship that goes round it.</summary>
        sealed class Sky { public Singularity Hole; public Transform Ship; public Vector3 Middle, Right, Away; public float Far, Pace; }

        District orbit, torn, count;
        Sky first, second, third;

        protected override District[] Course() => new[]
        {
            orbit = new District
            {
                Name = "The Long Orbit",
                Look = t =>
                {
                    t.Rock = new Color(0.5f, 0.44f, 0.46f); t.Accent = new Color(1f, 0.66f, 0.32f);
                    t.Fog = new Color(0.062f, 0.036f, 0.062f); t.Background = new Color(0.014f, 0.008f, 0.022f); t.FogStart = 52f; t.FogEnd = 230f;
                },
                Air = new Surrounds.Place { Banks = 14, Thick = 0.13f, Size = 52f, Tint = 0.3f },
                Build = LongOrbit, Mark = FromAfar, Reached = true
            },
            torn = new District
            {
                Name = "The Torn Ring", From = 0.25f,
                Look = t =>
                {
                    t.Rock = new Color(0.52f, 0.43f, 0.37f); t.Accent = new Color(1f, 0.56f, 0.22f);
                    t.Fog = new Color(0.085f, 0.046f, 0.032f); t.Background = new Color(0.022f, 0.011f, 0.012f); t.FogStart = 46f; t.FogEnd = 205f;
                },
                Air = new Surrounds.Place { Banks = 16, Thick = 0.16f, Size = 44f, Tint = 0.35f },
                Build = TornRing, Mark = AlongTheRing, Reached = true, Gate = Bulkhead
            },
            count = new District
            {
                Name = "The Count", From = 0.5f,
                Look = t =>
                {
                    t.Rock = new Color(0.44f, 0.46f, 0.53f); t.Accent = new Color(1f, 0.7f, 0.36f);
                    t.Fog = new Color(0.04f, 0.036f, 0.056f); t.Background = new Color(0.008f, 0.007f, 0.016f); t.FogStart = 50f; t.FogEnd = 220f;
                },
                Air = new Surrounds.Place { Banks = 10, Thick = 0.1f, Size = 50f, Tint = 0.12f },
                Build = Count, Mark = TheLip, Reached = true, Gate = Jaws
            }
        };

        protected override void Live(float dt, float speed)
        {
            Follow(first, orbit);
            Follow(second, torn);
            Follow(third, count);
        }

        void Follow(Sky s, District d)
        {
            if (Marked != d) return;
            s.Hole.Tick(Clock, Sight(d));
            float a = Clock * s.Pace + 3.6f;
            Vector3 On(float at) => s.Middle + (s.Right * Mathf.Cos(at) + s.Away * Mathf.Sin(at)) * s.Far;
            s.Ship.localPosition = On(a);
            s.Ship.localRotation = Quaternion.LookRotation(On(a + 0.05f) - On(a));
        }

        // ---------------------------------------------------------------- the landmarks

        /// <summary>
        /// The hole, and round it what is left of the ring. The ring is whole from one bearing (0 to the right, 90 behind the hole, 270 in
        /// front) for so many degrees, and after that it comes apart, piece by piece, and winds in toward the hole, drawn out thin.
        /// </summary>
        Sky Hole(Transform end, Singularity.Look look, Vector3 middle, float far, float tilt, float roll, float high, float from, float whole, float loose, int salt)
        {
            var s = new Sky { Middle = middle, Hole = new Singularity(end, look, middle), Far = look.Mass * 11.5f, Pace = 0.075f };
            (Vector3, Vector3, Vector3) Plane(float lean, float over)
            {
                float i = lean * Mathf.Deg2Rad, r = over * Mathf.Deg2Rad;
                var up = new Vector3(-Mathf.Sin(i) * Mathf.Sin(r), Mathf.Sin(i) * Mathf.Cos(r), -Mathf.Cos(i));
                Vector3 right = Vector3.Cross(up, Vector3.forward).normalized;
                return (right, Vector3.Cross(right, up), up);
            }
            (s.Right, s.Away, _) = Plane(look.Tilt, look.Roll);
            (Vector3 x, Vector3 z, Vector3 y) = Plane(tilt, roll);

            // What is before the hole and what is behind it are drawn apart, the hole between them. It is flattened a little toward the eye.
            Sculpt[] plate = { new Sculpt(), new Sculpt() }, works = { new Sculpt(), new Sculpt() };
            Vector3 P(float deg, float r, float h)
            {
                float a = deg * Mathf.Deg2Rad;
                Vector3 p = (x * Mathf.Cos(a) + z * Mathf.Sin(a)) * r + y * h;
                p.z *= 0.5f;
                return p;
            }
            const float step = 4f;
            for (float d = 0f; d < whole + loose; d += step)
            {
                int n = Mathf.RoundToInt(d / step);
                float gone = Mathf.Clamp01((d - whole) / loose), a = from + d, wide = step * (0.97f - 0.45f * gone * Hash(n, salt)), r = far * (1f - 0.5f * gone * gone), h = high * (1f - 0.75f * gone);
                if (gone > 0f && Hash(n, salt + 1) < 0.25f * gone) continue;
                float slip = gone * high * (Hash(n, salt + 2) - 0.5f) * 1.6f, deep = high * (0.9f - 0.6f * gone);
                int side = P(a + wide * 0.5f, r, 0f).z < 0f ? 0 : 1;
                float b = a + wide, r1 = far * (1f - 0.5f * Mathf.Pow(Mathf.Clamp01((d + wide - whole) / loose), 2f));
                Vector3 In(float deg, float at, float up) => P(deg, at, up + slip);
                Vector3 mid = P(a + wide * 0.5f, r + deep * 0.5f, slip);
                void Wall(Sculpt of, Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3) => of.Face(p0, p1, p2, p3, (p0 + p2) * 0.5f - mid);
                // The hollow of the ring is toward the hole, between two flanges.
                Wall(plate[side], In(a, r + deep * 0.3f, -h * 0.55f), In(b, r1 + deep * 0.3f, -h * 0.55f), In(b, r1 + deep * 0.3f, h * 0.55f), In(a, r + deep * 0.3f, h * 0.55f));
                Wall(plate[side], In(a, r + deep, -h), In(b, r1 + deep, -h), In(b, r1 + deep, h), In(a, r + deep, h));
                foreach (float e in new[] { -1f, 1f })
                {
                    Wall(plate[side], In(a, r, e * h), In(b, r1, e * h), In(b, r1 + deep, e * h), In(a, r + deep, e * h));
                    plate[side].Face(In(a, r, e * h), In(b, r1, e * h), In(b, r1, e * h * 0.55f), In(a, r, e * h * 0.55f), -mid.normalized);
                    plate[side].Face(In(a, r, e * h * 0.55f), In(b, r1, e * h * 0.55f), In(b, r1 + deep * 0.3f, e * h * 0.55f), In(a, r + deep * 0.3f, e * h * 0.55f), y * -e);
                }
                works[side].Beam(In(a, r - deep * 0.12f, -h * 1.1f), In(a, r - deep * 0.12f, h * 1.1f), high * 0.16f).Beam(In(a, r + deep, -h), In(a, r + deep, h), high * 0.2f);
                // Gun decks and masts on the outside, where it is whole enough to stand them on.
                if (gone < 0.2f && n % 5 == 2)
                {
                    works[side].Beam(In(a + 1f, r + deep, 0f), In(a + 1f, r + deep * 2.1f, 0f), high * 0.6f);
                    works[side].Beam(In(a + 1f, r + deep * 1.6f, 0f), In(a + 1f, r + deep * 1.6f, h * 2.4f), high * 0.16f);
                }
                if (gone > 0f && gone < 0.9f) works[side].Beam(In(b, r1, h * 0.7f), In(b + step * 0.9f, r1 * 0.985f, h * 0.4f), high * 0.07f);
            }
            Material metal = Ramp(t => t.Background * 0.4f, t => Color.Lerp(t.Background, t.Fog, 0.8f), t => Color.Lerp(t.Fog, Amber, 0.28f), t => Color.Lerp(t.Rock, Amber, 0.7f) * 0.85f, t => Amber * 1.05f);
            for (int side = 0; side < 2; side++)
            {
                Transform half = Node(side == 0 ? "Ring Before" : "Ring Behind", Vector3.zero);
                half.SetParent(end, false);
                half.localPosition = middle;
                // All its light comes from the disc, so it is what faces in that shows.
                float Tone(Vector3 v, Vector3 n) => 0.05f + 0.85f * Ease(-0.1f, 0.95f, Vector3.Dot(n, -v.normalized)) + 0.08f * Modelling.Noise(v * 0.16f, 23f) + 0.06f * Mathf.Max(0f, n.y);
                Mesh of = plate[side].Done("last ring"), ribs = works[side].Done("last ring's ribs");
                if (of.vertexCount > 0) Modelling.Shade(half, of, metal, Tone);
                if (ribs.vertexCount > 0) Modelling.Shade(half, ribs, metal, (v, n) => Tone(v, n) * 0.6f);
            }

            // The one that is still flying.
            s.Ship = Node("White Ship", Vector3.zero);
            s.Ship.SetParent(end, false);
            Sculpt hull = new Sculpt();
            Flagship(hull, hull, Vector3.zero, Quaternion.identity, 7f, salt);
            Part(s.Ship, "White Ship", hull.Done("white ship"), Distant(t => new Color(0.95f, 0.97f, 1f)), Vector3.zero, Vector3.zero, Vector3.one);
            Lit(s.Ship, Vector3.zero, 5f, 5f, Scan, 0.5f);
            return s;
        }

        /// <summary>The landmark of the Long Orbit: the whole of it from a way off, the ring round it broken in one place.</summary>
        Transform FromAfar()
        {
            Transform end = Node("The Hole from Afar", Vector3.zero);
            first = Hole(end, new Singularity.Look { Mass = 3.2f, Tilt = 84f, Roll = -9f }, new Vector3(0f, 12f, 0f), 74f, 77f, 13f, 3.2f, 300f, 245f, 105f, 1400);
            return end;
        }

        /// <summary>The landmark of the Torn Ring: the ring one is inside of, going on ahead and round behind the hole.</summary>
        Transform AlongTheRing()
        {
            Transform end = Node("Along the Ring", Vector3.zero);
            second = Hole(end, new Singularity.Look { Mass = 4f, Tilt = 80f, Roll = 14f }, new Vector3(-16f, 20f, 0f), 100f, 74f, 6f, 6f, -30f, 125f, 110f, 1410);
            return end;
        }

        /// <summary>The landmark of the Count: the hole stands over the way, near, and under it there is nothing.</summary>
        Transform TheLip()
        {
            Transform end = Node("The Lip", Vector3.zero);
            third = Hole(end, new Singularity.Look { Mass = 5f, Tilt = 77f, Roll = -5f, Turn = 1.4f }, new Vector3(0f, 30f, 0f), 108f, 76f, -13f, 4.5f, 5f, 90f, 95f, 1420);
            return end;
        }

        // ---------------------------------------------------------------- the Long Orbit

        async void LongOrbit()
        {
            Material plain = Solid(t => t.Rock * 0.42f, 0.06f, Surface.Plate, 5f), works = Solid(t => t.Rock * 0.22f, 0.05f, Surface.Plate, 4f), lit = Solid(t => Color.Lerp(t.Rock, Amber, 0.55f) * 0.6f, 0.22f), lamp = Shine(t => t.Accent * 1.1f);
            // Four files of them, each hull behind the last at the same distance and leaning at the same angle, all dark.
            string[] kinds = { "VoidWhale", "ForceBadger", "CraizanStar", "StriderOx", "GalacticLeopard", "CosmicShark", "NightAye", "GalaxyRaptor" };
            float[] bearing = { 200f, 322f, 48f, 142f }, gap = { 15f, 19f, 24f, 29f };
            await Slices.Breath;
            for (int file = 0; file < 4; file++)
                for (int i = 0; i < 4; i++)
                {
                    float a = bearing[file] * Mathf.Deg2Rad;
                    Transform ship = Vessel(kinds[(file * 3 + i) % kinds.Length], file * 5 + i, (Livery)((file + i) % 3), 23f + 7f * Hash(i + file * 4, 1430), 0f, plain, works);
                    Set(ship, new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * gap[file], (i + 0.24f * file) * Span / 4f, new Vector3(0f, 0f, bearing[file] - 90f));
                }

            // The posts that keep them so: a mast, a yoke, and a tally of how many have gone by.
            Transform post = Model("Tally Post", of =>
            {
                Girders(of(works), new Vector3(1.5f, 0f, 0f), new Vector3(15f, 0f, 0f), 1.1f, 0.18f, 9);
                of(plain).Box(new Vector3(0.9f, 0f, 0f), new Vector3(1.6f, 3.4f, 2f)).Box(new Vector3(15.5f, 0f, 0f), new Vector3(1.6f, 4.6f, 3f));
                for (int e = -1; e <= 1; e += 2) of(plain).Tube(new[] { new Vector3(1f, e * 1.4f, 0f), new Vector3(0.7f, e * 3.4f, 0f), new Vector3(-0.2f, e * 4.8f, 0f), new Vector3(-1.6f, e * 5.4f, 0f) }, new[] { 0.5f, 0.42f, 0.3f, 0.12f }, 8);
                for (int k = 0; k < 14; k++) of(lit).Box(new Vector3(3f + 0.75f * k, 0.8f, -0.8f), new Vector3(0.16f, k % 5 == 4 ? 1.7f : 1.1f, 0.16f), Quaternion.Euler(0f, 0f, k % 5 == 4 ? 30f : 0f));
                of(lamp).Box(new Vector3(0f, 0f, -1.05f), new Vector3(0.3f, 1.3f, 0.14f));
            }, plain);
            Lit(post, new Vector3(0f, 0f, -1.5f), 4f, 5f, Amber, 0.45f);
            var one = new[] { post };
            await Slices.Breath;
            for (int i = 0; i < 10; i++) Flank(Pick(one, i), bearing[i % 4] * Mathf.Deg2Rad + 0.62f, 14.4f + 4f * Hash(i, 1440), (i + 0.5f) * Span / 10f);

            // What has worn off them, going round with them.
            Material chip = Solid(t => Color.Lerp(t.Rock, Amber, 0.25f) * 0.45f, 0.1f);
            Transform bit = Model("Plate Adrift", of =>
            {
                of(chip).Box(Vector3.zero, new Vector3(2.2f, 0.12f, 1.5f)).Box(new Vector3(0.7f, 0.1f, 0.9f), new Vector3(0.9f, 0.1f, 1.1f), Quaternion.Euler(14f, 20f, 0f));
                of(works).Beam(new Vector3(-0.8f, -0.14f, -0.8f), new Vector3(-0.8f, -0.14f, 1.3f), 0.16f).Beam(new Vector3(0.5f, -0.14f, -0.7f), new Vector3(0.5f, -0.14f, 1f), 0.16f);
            });
            one = new[] { bit };
            await Slices.Breath;
            for (int i = 0; i < 30; i++) Adrift(Pick(one, i), i * 2.4f, 13.6f + 16f * Hash(i, 1441), (i + Hash(i, 1442)) * Span / 30f, 0.4f + 0.8f * Hash(i, 1443), new Vector3(Hash(i, 1444), Hash(i, 1445), Hash(i, 1446)) * 360f, (new Vector3(Hash(i, 1447), Hash(i, 1448), 0.5f) - Vector3.one * 0.5f) * 40f);
            Dust();
        }

        void Dust() => Specks(70, Shine(t => t.Accent * 0.75f), new Vector3(0.045f, 0.045f, 0.32f), Vector3.zero, 30f, 1.08f, 1449);

        // ---------------------------------------------------------------- the bulkhead and the Torn Ring

        /// <summary>The way in: one of the ring's own bulkheads, its middle torn through, its plates peeled back.</summary>
        async void Bulkhead()
        {
            Material plate = Solid(t => t.Rock * 0.4f, 0.06f, Surface.Plate, 6f), rib = Solid(t => t.Rock * 0.22f, 0.05f), hot = Shine(t => Color.Lerp(t.Accent, Alarm, 0.3f) * 0.8f), lit = Solid(t => Color.Lerp(t.Rock, Amber, 0.5f) * 0.6f, 0.2f);
            await Slices.Breath;
            Portal(Model("Torn Bulkhead", of =>
            {
                const int round = 40;
                float Hole(int i) => 15f + 4.2f * Hash(i % round / 2, 1450) * Hash(i % round, 1451);
                for (int i = 0; i < round; i++)
                {
                    float a = i * Tunnel.TwoPi / round, b = (i + 1) * Tunnel.TwoPi / round, m = (a + b) * 0.5f, r = Hole(i);
                    Quaternion q = Quaternion.Euler(0f, 0f, m * Mathf.Rad2Deg);
                    for (float to = 24f; r < 37f; r = to, to += 6.5f)
                    {
                        if (to > 31f && Hash(i / 3, 1452) < 0.35f) break;
                        of(plate).Box(Around(m, (r + to) * 0.5f, 0.25f * Hash(i, 1453)), new Vector3(to - r - 0.15f, 2f * Mathf.Sin(Mathf.PI / round) * (r + to) * 0.5f - 0.12f, 0.9f), q);
                    }
                    // Peeled away from us, so that the edge is thick where it shows.
                    float lip = Hole(i);
                    of(lit).Face(Around(a, lip, 0.4f), Around(b, lip, 0.4f), Around(b, lip + 0.7f, 3f + 2.4f * Hash(i, 1454)), Around(a, lip + 0.7f, 3f + 2.4f * Hash(i, 1454)), -Around(m, 1f, 0f));
                    if (i % 3 == 0) of(hot).Beam(Around(a, lip, -0.5f), Around(b, lip, -0.5f), 0.14f);
                    if (i % 4 == 0) of(rib).Beam(Around(a, 19.6f, -0.9f), Around(a, 38f, -0.9f), 0.9f);
                }
                foreach (float r in new[] { 24f, 30.5f })
                    for (int i = 0; i < 40; i++) of(rib).Beam(Around(i * Tunnel.TwoPi / 40f, r, -0.8f), Around((i + 1) * Tunnel.TwoPi / 40f, r, -0.8f), 0.7f);
            }));
        }

        const int Bays = 6;

        /// <summary>
        /// A length of the ring from inside: a wall of armour between ribs, a flange over and under it, and the rack it was turned by along
        /// the middle. worn 0 is whole; at 1 there are only ribs.
        /// </summary>
        Transform Stretch(float worn, int salt, Material plate, Material works, Material lit, Material lamp)
        {
            const float length = Span / 8f, bay = length / Bays;
            return Model("Length of the Ring", of =>
            {
                Vector2[] bow = { new Vector2(6.5f, -15f), new Vector2(1.9f, -11.5f), new Vector2(0.9f, -5.6f), new Vector2(0.7f, 0f), new Vector2(0.9f, 5.6f), new Vector2(1.9f, 11.5f), new Vector2(6.5f, 15f) };
                for (int b = 0; b < Bays; b++)
                {
                    float z = -length * 0.5f + b * bay;
                    for (int k = 0; k < bow.Length - 1; k++)
                    {
                        Vector3 p0 = new Vector3(bow[k].x, bow[k].y, z), p1 = new Vector3(bow[k + 1].x, bow[k + 1].y, z), side = Vector3.forward * bay * 0.92f, into = Vector3.right * 0.7f;
                        if (Hash(b * 7 + k, salt) >= worn)
                        {
                            Vector3 lift = Vector3.right * (worn * 2.6f * Hash(b * 7 + k, salt + 1));
                            of(plate).Face(p0 + lift, p1 + lift, p1 + side, p0 + side, Vector3.left).Face(p0 + into + lift, p1 + into + lift, p1 + into + side, p0 + into + side, Vector3.right);
                            // The edge nearest the hole takes its light.
                            of(lit).Face(p0 + side, p1 + side, p1 + side + into, p0 + side + into, Vector3.forward);
                            if (k == 1 || k == 4) of(works).Box((p0 + p1) * 0.5f + side * 0.5f + Vector3.left * 0.1f, new Vector3(0.5f, 2.2f, bay * 0.5f));
                        }
                        if (b % 2 == 0 || Hash(b, salt + 2) >= worn * 0.5f) of(works).Beam(p0 + Vector3.left * 0.25f, p1 + Vector3.left * 0.25f, 0.85f);
                    }
                    // The rack, and the lamp over each bay of it.
                    if (Hash(b, salt + 3) >= worn * 0.8f)
                    {
                        of(works).Box(new Vector3(0.3f, 0f, z + bay * 0.5f), new Vector3(0.7f, 3f, bay));
                        for (int k = 0; k < 3; k++) of(plate).Box(new Vector3(-0.35f, 0f, z + bay * (k + 0.5f) / 3f), new Vector3(0.9f, 2.4f, bay * 0.17f));
                        if (b % 3 == 1) of(lamp).Box(new Vector3(0.2f, 2.5f, z + bay * 0.5f), new Vector3(0.3f, 0.3f, 1.2f));
                    }
                }
                for (int e = -1; e <= 1; e += 2)
                {
                    float to = length * (0.5f - 0.7f * worn * Hash(e + 3, salt + 4));
                    of(plate).Box(new Vector3(10f, e * 15.2f, (to - length * 0.5f) * 0.5f), new Vector3(7.4f, 0.8f, to + length * 0.5f));
                    of(works).Tube(new[] { new Vector3(0.6f, e * 8.4f, -length * 0.5f), new Vector3(0.6f, e * 8.4f, to) }, new[] { 0.42f, 0.42f }, 8);
                    if (worn > 0.3f) for (int k = 0; k < 4; k++) of(works).Tube(new[] { new Vector3(0.7f, e * (8.4f - k), to - 1f), new Vector3(1.4f + k * 0.4f, e * (8f - k), to + 3f), new Vector3(1.8f + k, e * (7f - k * 0.6f), to + 6f + 2f * k) }, new[] { 0.16f, 0.12f, 0.05f }, 5);
                }
                Girders(of(works), new Vector3(9f, -6f, -length * 0.5f), new Vector3(9f, -6f, length * 0.5f), 3f, 0.4f, 6);
                if (worn < 0.6f) Girders(of(works), new Vector3(9f, 6f, -length * 0.5f), new Vector3(9f, 6f, length * 0.5f), 3f, 0.4f, 6);
            });
        }

        async void TornRing()
        {
            Material plate = Solid(t => t.Rock * 0.42f, 0.07f, Surface.Plate, 6f), works = Solid(t => t.Rock * 0.22f, 0.05f, Surface.Plate, 4f), lit = Solid(t => Color.Lerp(t.Rock, Amber, 0.6f) * 0.75f, 0.32f), lamp = Shine(t => Color.Lerp(t.Accent, Alarm, 0.6f) * 1.2f);
            float[] worn = { 0f, 0.14f, 0f, 0.34f, 0.72f, 0.5f, 0.2f, 0.08f };
            await Slices.Breath;
            for (int i = 0; i < 8; i++) Flank(Stretch(worn[i], 1460 + i * 6, plate, works, lit, lamp), -0.22f, 15f, i * Span / 8f);
            // Its other flank has gone: a length here and there, and what is left between them.
            await Slices.Breath;
            for (int i = 0; i < 3; i++) Flank(Stretch(0.45f + 0.15f * i, 1520 + i * 6, plate, works, lit, lamp), Mathf.PI - 0.5f + 0.75f * i, 23f + 5f * i, (i + 0.4f) * Span / 3f, 0.9f);

            var bits = new Transform[4];
            for (int n = 0; n < bits.Length; n++)
            {
                await Slices.Breath;
                int salt = 1540 + n * 5, kind = n;
                bits[n] = Model("Piece of the Ring", of =>
                {
                    if (kind < 2)
                    {
                        // A slab of the wall on its rib.
                        for (int k = 0; k < 3; k++) if (Hash(k, salt) > 0.2f) of(plate).Box(new Vector3(0f, (k - 1) * 2.5f, 0.3f * Hash(k, salt + 1)), new Vector3(0.6f, 2.3f, 3f + 2f * Hash(k, salt + 2)), Quaternion.Euler(8f * (k - 1), 0f, 0f));
                        for (int e = -1; e <= 1; e++) of(works).Beam(new Vector3(-0.5f, -4f, e * 1.4f), new Vector3(-0.5f, 4f, e * 1.4f + 0.4f), 0.4f);
                        of(lit).Box(new Vector3(0f, 0f, 2.7f), new Vector3(0.7f, 6f, 0.2f));
                    }
                    else
                    {
                        // A rib that has sprung, still curved.
                        var p = new Vector3[9];
                        for (int k = 0; k < 9; k++) { float a = (k - 4) * 0.26f; p[k] = new Vector3(8f - 8f * Mathf.Cos(a), 8f * Mathf.Sin(a), 0.6f * Hash(k, salt)); }
                        for (int k = 0; k < 8; k++) of(k == 5 ? lit : works).Beam(p[k], p[k + 1], 0.7f).Beam(p[k] + Vector3.right * 1.4f, p[k + 1] + Vector3.right * 1.4f, 0.4f).Beam(p[k], p[k + 1] + Vector3.right * 1.4f, 0.22f);
                    }
                });
            }
            await Slices.Breath;
            for (int i = 0; i < 26; i++)
                Adrift(Pick(bits, i), 0.9f + 3.9f * Hash(i, 1560), 13.8f + 15f * Hash(i, 1561), (i + Hash(i, 1562)) * Span / 26f, 0.45f + 0.75f * Hash(i, 1563), new Vector3(Hash(i, 1564), Hash(i, 1565), Hash(i, 1566)) * 360f, (new Vector3(Hash(i, 1567), Hash(i, 1568), Hash(i, 1569)) - Vector3.one * 0.5f) * 30f);
            Dust();
        }

        // ---------------------------------------------------------------- the jaws and the Count

        /// <summary>The way in: a pair of jaws as big as a dock, open just wide enough, with the light they measure by along their edges.</summary>
        async void Jaws()
        {
            Material plate = Solid(t => t.Rock * 0.4f, 0.06f, Surface.Plate, 6f), works = Solid(t => t.Rock * 0.2f, 0.05f), scan = Shine(t => Scan * 0.9f);
            Transform jaws = Model("Measuring Jaws", of =>
            {
                for (int e = -1; e <= 1; e += 2)
                {
                    const int n = 16;
                    Vector3 P(int i, float r) { float a = (e > 0 ? 0f : Mathf.PI) + (i - n / 2) * 0.17f; return Around(a, r, 0f); }
                    for (int i = 0; i < n; i++)
                    {
                        float u = Mathf.Abs(i + 0.5f - n / 2) / (n / 2f), fat = Mathf.Lerp(6.2f, 1.1f, u * u), a = (e > 0 ? 0f : Mathf.PI) + (i + 0.5f - n / 2) * 0.17f;
                        Quaternion q = Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg);
                        of(plate).Box(Around(a, 15.4f + fat * 0.5f, 0f), new Vector3(fat, 2.72f + 0.17f * fat, 3.6f - 1.8f * u), q);
                        of(works).Box(Around(a, 15.4f + fat, 0f), new Vector3(0.7f, 2.3f, 4.4f - 1.8f * u), q).Box(Around(a, 15f, 0f), new Vector3(0.9f, 1.1f, 1.6f), q);
                        of(scan).Beam(P(i, 15.2f) + Vector3.back * (1.95f - 0.9f * u), P(i + 1, 15.2f) + Vector3.back * (1.95f - 0.9f * u), 0.13f);
                    }
                    // The arms that close them.
                    for (int k = -1; k <= 1; k += 2)
                    {
                        of(works).Tube(new[] { new Vector3(e * 21f, k * 5f, 0f), new Vector3(e * 31f, k * 11f, 1f) }, new[] { 1.3f, 1.3f }, 12);
                        of(plate).Tube(new[] { new Vector3(e * 30f, k * 10.4f, 1f), new Vector3(e * 46f, k * 20f, 2f) }, new[] { 2.3f, 2.3f }, 12);
                    }
                    of(plate).Box(new Vector3(e * 26f, 0f, 1f), new Vector3(9f, 6f, 6f)).Box(new Vector3(e * 37f, 0f, 2f), new Vector3(16f, 3.4f, 4f));
                }
            });
            await Slices.Breath;
            Portal(jaws);
        }

        /// <summary>A cradle on its mast, cut with the lane to the left of it. shut: how far its jaws have come round, 0 to 1.</summary>
        Transform Cradle(float shut, bool held, int seed, Material plate, Material works, Material hull, Material dark, Material lamp)
        {
            Transform t = Model("Cradle", of =>
            {
                Girders(of(works), new Vector3(8f, 0f, 0f), new Vector3(30f, 0f, 0f), 2.6f, 0.36f, 9);
                of(plate).Box(new Vector3(8f, 0f, 0f), new Vector3(3f, 5f, 8f)).Tube(new[] { new Vector3(6.8f, 0f, -5f), new Vector3(6.8f, 0f, 5f) }, new[] { 1.5f, 1.5f }, 12);
                for (int side = -1; side <= 1; side += 2)
                    for (int at = -1; at <= 1; at += 2)
                    {
                        // Two pairs of horns, hinged at the back, that come round the hull and meet in front of it.
                        const int n = 10;
                        Vector3[] p = new Vector3[n + 1];
                        var r = new float[n + 1];
                        for (int i = 0; i <= n; i++)
                        {
                            float u = i / (float)n, a = Mathf.Lerp(0.15f, Mathf.Lerp(1.5f, 2.7f, shut), u) + (1f - shut) * 0.3f * u;
                            p[i] = new Vector3(6.8f * Mathf.Cos(a) + (1f - shut) * 1.5f * u, side * (6.8f * Mathf.Sin(a) + (1f - shut) * 3f * u), at * 4.4f);
                            r[i] = Mathf.Lerp(1.05f, 0.2f, u * u);
                        }
                        of(plate).Tube(p, r, 9, 1.4f);
                        for (int i = 2; i < n - 1; i += 2) of(works).Beam(p[i], p[i] * 0.86f + new Vector3(0f, 0f, at * 0.6f), 0.4f);
                        of(works).Tube(new[] { new Vector3(9f, side * 2f, at * 3f), p[4] * 1.06f + new Vector3(0f, 0f, -at * 0.4f) }, new[] { 0.5f, 0.3f }, 8);
                    }
                for (int k = 0; k < 3; k++) of(lamp).Box(new Vector3(6.4f, (k - 1) * 1.3f, -4.2f), new Vector3(0.3f, 0.5f, 0.2f));
                if (held) Flagship(of(hull), of(dark), Vector3.zero, Quaternion.Euler(0f, seed % 2 * 180f, 0f), 34f, seed);
            }, plate);
            Lit(t, new Vector3(5.4f, 0f, -4.6f), held ? 6f : 9f, held ? 8f : 11f, held ? Amber : Scan, held ? 0.3f : 0.5f);
            return t;
        }

        async void Count()
        {
            Material plate = Solid(t => t.Rock * 0.4f, 0.06f, Surface.Plate, 5f), works = Solid(t => t.Rock * 0.2f, 0.05f, Surface.Plate, 4f), hull = Solid(t => Color.Lerp(t.Rock, Amber, 0.22f) * 0.42f, 0.07f, Surface.Plate, 5f), dark = Solid(t => t.Rock * 0.16f, 0.04f), lamp = Shine(t => t.Accent * 1.2f), clear = Shine(t => Scan * 1.1f);
            Transform[] kinds = { Cradle(1f, true, 1570, plate, works, hull, dark, lamp), Cradle(1f, true, 1571, plate, works, hull, dark, lamp), Cradle(0.05f, false, 0, plate, works, hull, dark, clear), Cradle(0.9f, true, 1575, plate, works, hull, dark, lamp) };
            // Down both sides in two tiers, all alike and all the same distance apart; every so often one that is still open.
            float[] bearing = { -0.12f, Mathf.PI + 0.12f, 0.62f, Mathf.PI - 0.62f };
            for (int i = 0; i < 20; i++)
            {
                await Slices.Breath;
                int row = i % 4, kind = i * 7 % 10 < 2 ? 2 : i % 3 == 2 ? 3 : i % 2;
                Transform c = i < kinds.Length ? kinds[i] : Instantiate(kinds[kind].gameObject).transform;
                Flank(c, bearing[row], row < 2 ? 15f : 22f, (i / 4 + (row < 2 ? 0f : 0.5f)) * Span / 5f, row < 2 ? 1f : 1.15f);
            }
            // The rails they are carried on, over and under.
            Transform rail = Model("Carrier Rail", of =>
            {
                const float half = Span / 16f;
                Girders(of(works), new Vector3(1.6f, 0f, -half), new Vector3(1.6f, 0f, half), 2.6f, 0.34f, 6);
                of(plate).Box(new Vector3(0f, 0f, 0f), new Vector3(0.5f, 4.4f, half * 2f)).Box(new Vector3(0.6f, 0f, half * 0.4f), new Vector3(1.4f, 6.4f, 2.4f));
                for (int k = 0; k < 4; k++) of(works).Box(new Vector3(-0.2f, 0f, -half + (k + 0.5f) * half * 0.5f), new Vector3(0.5f, 5.4f, 0.5f));
            });
            var one = new[] { rail };
            await Slices.Breath;
            for (int i = 0; i < 16; i++) Flank(Pick(one, i), (i < 8 ? 0.5f : 1.5f) * Mathf.PI, i < 8 ? 25f : 21f, (i % 8 + 0.5f) * Span / 8f);
            Dust();
        }
    }
}
