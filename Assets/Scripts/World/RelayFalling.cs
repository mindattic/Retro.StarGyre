using System;
using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Stage 90, Relay Falling (RSG-T279): down to the lip with Outer Relay, past what is left of her. The Shed Arms, her long aerial
    /// booms still reaching ahead with everything she has thrown off turning over between them. Through her berthing collar and
    /// along the Lit Side, the hull where the crew lived, half its windows still burning and at one of them the officer who has
    /// talked you all the way in. And out by her broken spine on to the Lip, pale and nearly quiet, where the dust runs level and
    /// then goes over, and the tow the Cormorant has on her lies taut on both hands.
    /// </summary>
    public sealed class RelayFalling : Wrought
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() => Biomes.Own<RelayFalling>(90);

        static readonly Color Cyan = new Color(0.3f, 1f, 0.95f), Warm = new Color(1f, 0.74f, 0.42f), Shell = new Color(0.52f, 0.54f, 0.62f), Pale = new Color(0.72f, 0.7f, 0.82f);
        District arms, side, lip;
        Item window;
        Transform officer, head;
        float windowAt;
        MeshRenderer drives;

        protected override District[] Course() => new[]
        {
            arms = new District
            {
                Name = "The Shed Arms",
                Look = t =>
                {
                    t.Rock = new Color(0.42f, 0.4f, 0.5f); t.Accent = Cyan;
                    t.Fog = new Color(0.14f, 0.12f, 0.225f); t.Background = new Color(0.047f, 0.04f, 0.08f); t.FogStart = 42f; t.FogEnd = 188f;
                },
                Air = new Surrounds.Place { Banks = 24, Thick = 0.22f, Size = 40f, Pale = 0.12f, From = 180f, To = 360f },
                Build = Arms, Mark = Relay
            },
            side = new District
            {
                Name = "The Lit Side", From = 0.31f,
                Look = t =>
                {
                    t.Rock = Shell; t.Accent = Warm;
                    t.Fog = new Color(0.16f, 0.15f, 0.2f); t.Background = new Color(0.05f, 0.05f, 0.078f); t.FogStart = 38f; t.FogEnd = 176f;
                },
                Air = new Surrounds.Place { Banks = 18, Thick = 0.18f, Size = 34f, Tint = 0.06f, From = 120f, To = 260f },
                Gate = Collar, Build = Side, Mark = Hub
            },
            lip = new District
            {
                Name = "The Lip", From = 0.63f,
                Look = t =>
                {
                    t.Rock = new Color(0.55f, 0.54f, 0.64f); t.Accent = new Color(0.72f, 0.92f, 1f);
                    t.Fog = new Color(0.4f, 0.395f, 0.5f); t.Background = new Color(0.235f, 0.235f, 0.33f); t.FogStart = 40f; t.FogEnd = 190f;
                },
                Air = new Surrounds.Place { Banks = 26, Thick = 0.22f, Size = 40f, Pale = 0.6f, From = 195f, To = 345f },
                Gate = Spine, Build = Lip, Mark = Edge
            }
        };

        protected override void Dress(Theme t)
        {
            base.Dress(t);
            officer.gameObject.SetActive(true);
            windowAt = window.Pos.z;
        }

        protected override void Going(float dt)
        {
            if (Marked == arms) { Color c = Cyan * ((0.55f + 0.12f * Mathf.PerlinNoise(Clock * 5f, 2f)) * Sight(arms)); c.a = 1f; Look.Fade(drives, c, Color.black, 0.999f); }
            // She is there once. When that window comes round again the room behind it is empty.
            if (window.Pos.z > windowAt + 50f && Share(side) > 0.98f) officer.gameObject.SetActive(false);
            windowAt = window.Pos.z;
            // She looks along the way you come from, and turns her head to keep you.
            float seen = Mathf.Clamp(window.Pos.z, -20f, 90f);
            head.localRotation = Quaternion.Euler(0f, Mathf.Lerp(70f, -58f, Mathf.InverseLerp(-16f, 60f, seen)) * 0.6f, 0f);
        }

        // ---------------------------------------------------------------- what she has thrown off

        /// <summary>A slice of a dish: petals on their ribs, some torn short.</summary>
        static void Petals(Sculpt skin, Sculpt rib, Vector3 at, Quaternion q, float r, int from, int to, int of, int salt)
        {
            Vector3 On(float a, float u) => at + q * new Vector3(Mathf.Cos(a) * r * u, Mathf.Sin(a) * r * u, -r * 0.34f * u * u);
            for (int i = from; i < to; i++)
            {
                float a = i * Tunnel.TwoPi / of, b = (i + 1f) * Tunnel.TwoPi / of, far = Hash(i, salt) > 0.3f ? 1f : 0.45f + 0.4f * Hash(i, salt + 1);
                for (int k = 0; k < 4; k++) { float u = Mathf.Lerp(0.12f, far, k / 4f), w = Mathf.Lerp(0.12f, far, (k + 1f) / 4f); skin.Sheet(On(a, u), On(b, u), On(b, w), On(a, w)); }
                rib.Beam(On(a, 0.1f) + q * Vector3.forward * 0.3f, On(a, 0.55f) + q * Vector3.forward * 0.8f, 0.05f * r).Beam(On(a, 0.55f) + q * Vector3.forward * 0.8f, On(a, 1f), 0.04f * r);
                if (far > 0.9f) rib.Beam(On(a, 1f), On(b, 1f), 0.045f * r);
                rib.Beam(On(a, 0.55f) + q * Vector3.forward * 0.6f, On(b, 0.55f) + q * Vector3.forward * 0.6f, 0.03f * r);
            }
        }

        /// <summary>A truss snapped off: whole at one end, its chords bent apart at the other.</summary>
        static void Snapped(Sculpt s, Vector3 a, Vector3 b, float wide, float thick, int bays, int salt)
        {
            Lattice(s, a, b, wide, thick, bays);
            Vector3 d = (b - a).normalized;
            Quaternion q = Quaternion.LookRotation(d, Mathf.Abs(d.y) > 0.9f ? Vector3.forward : Vector3.up);
            for (int k = 0; k < 4; k++)
            {
                Vector3 p = b + q * new Vector3((k % 2 - 0.5f) * wide, (k / 2 - 0.5f) * wide, 0f), m = p + q * new Vector3((Hash(k, salt) - 0.5f) * wide, (Hash(k, salt + 1) - 0.5f) * wide, wide * 0.8f);
                s.Tube(new[] { p, m, m + q * new Vector3((Hash(k, salt + 2) - 0.5f) * 2f * wide, (Hash(k, salt + 3) - 0.5f) * 2f * wide, wide * 0.6f) }, new[] { thick * 0.55f, thick * 0.5f, 0f }, 6);
            }
        }

        Transform[] Shed(Material shell, Material dull, Material trim, Material dark, Material lamp) => new[]
        {
            Model("Dish Segment", of => { Petals(of(shell), of(dull), Vector3.zero, Quaternion.identity, 7f, 0, 7, 20, 9000); of(dark).Beam(new Vector3(1f, 0.4f, 0.4f), new Vector3(3.4f, 2.6f, -6f), 0.3f); }),
            Model("Mast Length", of => { Snapped(of(dull), new Vector3(0f, -9f, 0f), new Vector3(0f, 7f, 0f), 1.5f, 0.22f, 8, 9010); for (int k = 0; k < 3; k++) { float y = -6f + 5f * k; of(shell).Beam(new Vector3(-3.4f, y, 0f), new Vector3(3.4f, y + 0.4f, 0f), 0.24f); for (int e = -1; e <= 1; e += 2) of(shell).Beam(new Vector3(e * 3.2f, y - 1.3f, 0f), new Vector3(e * 3.2f, y + 1.6f, 0f), 0.13f); } of(lamp).Box(new Vector3(0f, -9.3f, 0f), Vector3.one * 0.5f); }),
            Model("Radiator", of => { Slab(of(trim), Vector3.zero, new Vector3(7f, 10f, 0.4f), 0.12f); for (int k = 0; k < 9; k++) of(dull).Box(new Vector3(0f, -4.4f + 1.1f * k, -0.3f), new Vector3(6.6f, 0.16f, 0.3f)); of(dark).Beam(new Vector3(-3.6f, -5f, 0f), new Vector3(-3.6f, 6.4f, 0f), 0.5f); of(dull).Tube(new[] { new Vector3(-3.6f, 6f, 0f), new Vector3(-3f, 7.6f, 0.4f), new Vector3(-1.6f, 8.2f, 0.6f) }, new[] { 0.2f, 0.2f, 0.2f }, 7); }),
            Model("Pressure Door", of =>
            {
                // Dogged shut, and the frame gone from round it.
                of(shell).Lathe(new[] { new Vector2(0f, -0.4f), new Vector2(2f, -0.35f), new Vector2(2.6f, 0f), new Vector2(2.6f, 0.5f), new Vector2(2.2f, 0.6f), new Vector2(0f, 0.5f) }, 24, Vector3.zero, Onward);
                of(dull).Hoop(new Vector3(0f, 0f, -0.9f), Vector3.right, Vector3.up, 0.9f, 0.12f, 20, 6); for (int k = 0; k < 3; k++) of(dull).Beam(Around(k * Tunnel.TwoPi / 3f, 0.9f, -0.9f), new Vector3(0f, 0f, -0.5f), 0.14f); for (int k = 0; k < 8; k++) Slab(of(dark), Around(k * Tunnel.TwoPi / 8f, 2.2f, -0.4f), new Vector3(1f, 0.5f, 0.5f), 0.12f, Quaternion.Euler(0f, 0f, k * 45f));
                Slab(of(dark), new Vector3(3.2f, 0f, 0.2f), new Vector3(1.2f, 1.6f, 0.7f), 0.2f); of(trim).Box(new Vector3(0f, 1.5f, -0.45f), new Vector3(1.6f, 0.4f, 0.1f));
            }),
            Model("Railing", of => { for (int k = 0; k < 3; k++) of(shell).Tube(new[] { new Vector3(-5f, 0.7f * k, 0f), new Vector3(0f, 0.7f * k, 0.2f), new Vector3(3f, 0.7f * k + 0.4f, 0.9f), new Vector3(5f, 0.7f * k + 1.6f, 2.4f) }, new[] { 0.1f, 0.1f, 0.1f, 0.1f }, 6); for (int k = 0; k < 6; k++) of(shell).Beam(new Vector3(-4.6f + 1.4f * k, -0.6f, 0.1f), new Vector3(-4.6f + 1.4f * k, 1.5f, 0.1f), 0.14f); Slab(of(dull), new Vector3(-1.4f, -0.8f, 0.7f), new Vector3(7f, 0.3f, 1.8f), 0.1f); }),
            Model("Module", of =>
            {
                of(shell).Tube(new[] { new Vector3(0f, 0f, -4.6f), new Vector3(0f, 0f, -4f), new Vector3(0f, 0f, 3.4f), new Vector3(0f, 0f, 4f) }, new[] { 1.7f, 2.5f, 2.5f, 1.9f }, 16); for (int k = 0; k < 4; k++) of(dull).Hoop(new Vector3(0f, 0f, -3f + 2f * k), Vector3.right, Vector3.up, 2.55f, 0.16f, 20, 5);
                for (int k = 0; k < 4; k++) of(dark).Box(new Vector3(2.45f, 0.5f, -2f + 1.6f * k), new Vector3(0.2f, 0.7f, 0.8f)); for (int k = 0; k < 6; k++) of(dull).Tube(new[] { Around(k * 1.1f, 1.7f, 3.9f), Around(k * 1.1f + 0.2f, 2.1f, 5.2f), Around(k * 1.1f + 0.5f, 2.4f + Hash(k, 9020), 6.2f + Hash(k, 9021)) }, new[] { 0.16f, 0.13f, 0f }, 5);
            })
        };

        void Arms()
        {
            Material shell = Solid(t => Shell * 0.92f, 0.11f, Surface.Plate, 5f), dull = Solid(t => t.Rock * 0.55f, 0.09f, Surface.Plate, 4f), trim = Solid(t => new Color(0.4f, 0.24f, 0.15f), 0.1f, Surface.Plate, 5f), dark = Solid(t => t.Rock * 0.26f, 0.06f, Surface.Plate, 4f), wire = Solid(t => t.Rock * 0.4f, 0.08f), lamp = Shine(t => Cyan * 1.2f);
            // Two booms still stand out from her the whole way along, one low on the right and one high on the left, with what they carried.
            const float Bay = Span / 8f;
            foreach (Vector2 at in new[] { new Vector2(25f, -13f), new Vector2(-27f, 11f) })
            {
                Vector3 c = at;
                float s = Mathf.Sign(at.x);
                Transform boom = Node("Aerial Boom", Vector3.zero);
                Dressed(boom, "Aerial Boom", of =>
                {
                    Lattice(of(dull), c, c + Vector3.forward * Bay, 5f, 0.55f, 4); of(shell).Tube(new[] { c, c + Vector3.forward * Bay }, new[] { 0.9f, 0.9f }, 10);
                    Slab(of(shell), c + new Vector3(0f, 0f, Bay * 0.5f), new Vector3(6.4f, 6.4f, 1.6f), 0.7f); for (int k = 0; k < 3; k++) of(dark).Beam(c + new Vector3((k - 1f) * 0.8f, 2.9f, 0f), c + new Vector3((k - 1f) * 0.8f, 2.9f, Bay), 0.26f);
                    // Whips off it, outward and up, and one gone.
                    for (int k = 0; k < 3; k++) { Vector3 p = c + new Vector3(s * 2.6f, 0f, (k + 0.3f) * Bay / 3f); of(shell).Tube(new[] { p, p + new Vector3(s * 9f, 1f, 0f), p + new Vector3(s * (k == 1 ? 12f : 22f), k == 1 ? -2f : 1.6f, 0f) }, new[] { 0.36f, 0.24f, 0.06f }, 6); for (int j = 1; j < 5; j++) if (k != 1 || j < 3) of(wire).Beam(p + new Vector3(s * 4f * j, -1.6f, 0f), p + new Vector3(s * 4f * j, 3.4f, 0f), 0.12f); }
                });
                Strew(boom, Bay);
            }
            // The dishes she had on them.
            Transform[] dishes =
            {
                Model("Boom Dish", of => { Quaternion q = Quaternion.Euler(-24f, 58f, 0f); Petals(of(shell), of(dull), new Vector3(11f, 9f, 0f), q, 9f, 0, 18, 18, 9030); for (int k = 0; k < 3; k++) of(dull).Beam(new Vector3(11f, 9f, 0f) + q * Around(k * 2.09f, 7f, -2f), new Vector3(11f, 9f, 0f) + q * new Vector3(0f, 0f, -9f), 0.24f); Slab(of(dark), new Vector3(11f, 9f, 0f) + q * new Vector3(0f, 0f, -9.4f), new Vector3(1.4f, 1.4f, 1.8f), 0.4f, q); Lattice(of(dull), new Vector3(12f, 0f, 0f), new Vector3(11.6f, 8f, 0.8f), 1.8f, 0.3f, 3); }),
                Model("Broken Dish", of => { Quaternion q = Quaternion.Euler(-8f, 40f, 30f); Petals(of(shell), of(dull), new Vector3(11f, 9f, 0f), q, 9f, 0, 9, 18, 9033); Snapped(of(dull), new Vector3(12f, 0f, 0f), new Vector3(11.6f, 9f, 0.8f), 1.8f, 0.3f, 3, 9036); })
            };
            for (int i = 0; i < 8; i++) Beside(Pick(dishes, i), i % 2 == 0 ? 1f : -1f, i % 2 == 0 ? -10f : 13f, 21f, (i + 0.5f) * Span / 8f);

            Transform[] shed = Shed(shell, dull, trim, dark, lamp);
            for (int i = 0; i < 44; i++)
            {
                bool far = i % 3 == 2;
                float a = (i * 0.382f + 0.12f) * Tunnel.TwoPi, spin = far ? 6f : 14f;
                Item it = Adrift(Pick(shed, i), a, far ? 40f + 40f * Hash(i, 9040) : 14.4f + 9f * Hash(i, 9041), (i + 0.5f) * Span / 44f, far ? 1.5f + 1.4f * Hash(i, 9042) : 0.65f + 0.4f * Hash(i, 9043), new Vector3(Hash(i, 9044), Hash(i, 9045), Hash(i, 9046)) * 360f, (new Vector3(Hash(i, 9047), Hash(i, 9048), Hash(i, 9049)) - Vector3.one * 0.5f) * 2f * spin);
                it.Mul = 0.86f + 0.3f * Hash(i, 9050);
            }
            Specks(120, shell, new Vector3(0.12f, 0.12f, 0.03f), new Vector3(70f, 50f, 0f), 34f, 1f, 9060);
            Specks(60, Shine(t => Color.Lerp(t.Fog, Cyan, 0.4f)), new Vector3(0.05f, 0.05f, 0.5f), Vector3.zero, 26f, 1.2f, 9070);
        }

        /// <summary>The landmark of the Shed Arms: Outer Relay herself, over on her side, and the tow going up from her to one small ship.</summary>
        Transform Relay()
        {
            Transform end = Node("Outer Relay", Vector3.zero);
            Material[] shell = Tones(7, t => t.Background * 0.8f, t => Color.Lerp(Shell, Color.white, 0.14f)), dull = Tones(5, t => t.Background * 0.8f, t => t.Rock * 0.8f);
            Material lit = Distant(t => Warm * 1.02f), rope = Distant(t => Color.Lerp(t.Fog, t.Rock, 0.7f)), lamp = Distant(t => Cyan);
            Transform body = Joint(end, new Vector3(8f, -7f, 8f));
            Quaternion lie = Quaternion.Euler(-34f, 30f, 22f);
            const float R = 34f;
            Vector3 P(float x, float y, float z) => lie * new Vector3(x, y, z);
            Vector3 On(float a, float r, float z) => lie * Around(a, r, z);
            Quaternion Turn(float a) => lie * Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg);
            Shape(body, "relay ring", shell, s =>
            {
                // The ring the crew lives in, by sectors; three of them are gone.
                for (int k = 0; k < 24; k++) { if (k == 5 || k == 6 || k == 17) continue; float a = (k + 0.5f) * Tunnel.TwoPi / 24f; Slab(s, On(a, R, 0f), new Vector3(k % 6 == 0 ? 8f : 6.2f, 8.2f, k % 6 == 0 ? 9f : 7f), 1.3f, Turn(a)); if (k % 2 == 0) Slab(s, On(a, R + 4f, 0f), new Vector3(2f, 4f, 4f), 0.6f, Turn(a)); }
                // Her spine: drums and collars, the berth toward us.
                float[] z = { -26f, -22f, -21f, -9f, -8f, 7f, 8f, 20f, 21f, 34f }, r = { 3f, 5f, 7f, 7.4f, 9.6f, 9.6f, 7f, 6.4f, 4f, 3.4f };
                for (int i = 0; i + 1 < z.Length; i++) s.Tube(new[] { P(0f, 0f, z[i]), P(0f, 0f, z[i + 1]) }, new[] { r[i], r[i + 1] }, 18);
                for (int k = 0; k < 4; k++) { float a = k * Mathf.PI * 0.5f + 0.4f; s.Tube(new[] { On(a, 9f, 0f), On(a, k == 1 ? 21f : R - 3f, 0f) }, new[] { 1.8f, 1.5f }, 9); }
            });
            Shape(body, "relay works", dull, s =>
            {
                for (int k = 0; k < 4; k++) for (int e = -1; e <= 1; e += 2) { float a = k * Mathf.PI * 0.5f + 0.4f; s.Beam(On(a + e * 0.26f, 9f, 2f), On(a + e * 0.04f, R - 3f, 2f), 0.7f); }
                Lattice(s, P(0f, 9f, 12f), P(0f, 58f, 16f), 3f, 0.6f, 11); Petals(s, s, P(0f, 60f, 14f), lie * Quaternion.Euler(-20f, 30f, 0f), 13f, 2, 17, 18, 9080);
                for (int e = -1; e <= 1; e += 2) { Lattice(s, P(e * 6f, 0f, 30f), P(e * 47f, 0f, 32f), 2.4f, 0.5f, 9); for (int k = 0; k < 4; k++) if (e < 0 || k != 2) Slab(s, P(e * (17f + 9f * k), 0f, 33f), new Vector3(7.6f, 15f, 0.8f), 0.2f, lie); }
            }, 0.04f);
            Dressed(body, "Relay Lights", of =>
            {
                // Lit along one half; the other has been let go.
                for (int k = 0; k < 24; k++) { if (k == 5 || k == 6 || k == 17) continue; for (int i = 0; i < 6; i++) { float a = (k + 0.14f + 0.14f * i) * Tunnel.TwoPi / 24f; if (Hash(k * 6 + i, 9081) > (k > 7 && k < 19 ? 0.28f : 0.78f)) continue; of(lit).Box(On(a, R - 0.6f + 1.8f * (i % 2), -3.8f), new Vector3(0.9f, 0.7f, 0.4f), Turn(a)); } }
                for (int k = 0; k < 16; k++) if (Hash(k, 9082) > 0.4f) { float a = k * Tunnel.TwoPi / 16f; of(lit).Box(On(a, 7.4f, -14f), new Vector3(0.5f, 1f, 1f), Turn(a)); }
                for (int k = 0; k < 4; k++) of(lamp).Box(On(k * Mathf.PI * 0.5f + 0.8f, 7f, -23f), Vector3.one * 1.2f);
            });
            // The Cormorant, a long way up her cables, everything she has going into it.
            var ship = new Vector3(-66f, 52f, 26f);
            Quaternion way = Quaternion.LookRotation(new Vector3(-0.8f, 0.55f, 0.24f));
            Shape(end, "cormorant", shell, s => { Hulk(s, s, ship, way, 21f, 9083); for (int e = -1; e <= 1; e += 2) Slab(s, ship + way * new Vector3(e * 4.6f, 0f, -2f), new Vector3(6.6f, 0.9f, 7f), 0.3f, way * Quaternion.Euler(0f, e * 14f, e * 6f)); });
            Dressed(end, "Tow", of => { for (int e = -1; e <= 1; e += 2) Slung(of(rope), ship + way * new Vector3(e * 2f, -1f, -9f), new Vector3(8f, -7f, 8f) + On(1.9f + 0.55f * e, R + 2f, 0f), 1.4f, 0.42f, 12); });
            drives = Lit(end, ship + way * new Vector3(0f, 0f, -12f) + Vector3.back * 2f, 30f, 24f, Color.white, 1f);
            return end;
        }

        // ---------------------------------------------------------------- the Lit Side

        /// <summary>Her berthing collar, from inside: latches back, port and starboard lights still burning, the plate behind it holed.</summary>
        void Collar()
        {
            Material core = Solid(t => t.Rock * 0.24f, 0.06f, Surface.Plate, 5f), clad = Solid(t => Shell * 0.62f, 0.09f, Surface.Plate, 10f), pale = Solid(t => Shell * 0.86f, 0.1f, Surface.Plate, 10f), dull = Solid(t => t.Rock * 0.42f, 0.08f, Surface.Plate, 5f), hazard = Solid(t => new Color(0.52f, 0.42f, 0.15f), 0.1f, Surface.Hazard, 2.6f);
            Material port = Shine(t => new Color(1f, 0.24f, 0.18f) * 1.4f), starboard = Shine(t => new Color(0.24f, 1f, 0.5f) * 1.2f), white = Shine(t => new Color(1f, 0.92f, 0.8f) * 1.2f);
            Transform g = Node("Berthing Collar", Vector3.zero);
            Mass(g, new[] { core }, (a, u) => 16.6f, -7f, 8f, 96f, 74f, 74f, 0f, (a, r, face) => 0, 56);
            Dressed(g, "Collar Works", of =>
            {
                Cladding(of(clad), of(pale), a => 28f, 92f, 72f, 72f, -7.4f, 13f, 8.6f, 9100, 0.5f);
                of(pale).Lathe(new[] { new Vector2(15.2f, 6f), new Vector2(15.2f, -11f), new Vector2(16f, -12.6f), new Vector2(18.6f, -13f), new Vector2(20f, -12f), new Vector2(20.6f, -8f), new Vector2(27.6f, -7.6f) }, 64, Vector3.zero, Onward);
                of(hazard).Lathe(new[] { new Vector2(20.7f, -8.6f), new Vector2(23.4f, -8.8f) }, 64, Vector3.zero, Onward);
                for (int i = 0; i < 12; i++)
                {
                    float a = (i + 0.5f) * Tunnel.TwoPi / 12f;
                    Quaternion q = Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg);
                    Slab(of(dull), Around(a, 25f, -10.4f), new Vector3(6f, 4f, 5f), 0.9f, q); Slab(of(pale), Around(a, 21.4f, -13.4f), new Vector3(5f, 2.2f, 2f), 0.5f, q * Quaternion.Euler(0f, 24f, 0f)); of(dull).Rod(Around(a, 23.4f, -11.4f) - q * Vector3.up * 2.4f, Around(a, 23.4f, -11.4f) + q * Vector3.up * 2.4f, 0.8f, 10);
                    of(Mathf.Cos(a) < 0f ? port : starboard).Box(Around(a + Tunnel.TwoPi / 24f, 17.4f, -13.2f), new Vector3(0.7f, 1.8f, 0.3f), q * Quaternion.Euler(0f, 0f, 15f));
                }
                // Lift shafts and conduits running off over the plate, floodlights on it, and a hole something went through.
                for (int s = -1; s <= 1; s += 2) { Slab(of(pale), new Vector3(s * 44f, 0f, -11f), new Vector3(9f, 130f, 7f), 1.6f); for (int k = 0; k < 4; k++) of(dull).Tube(new[] { new Vector3(s * 28f, 5f - 3f * k, -9f), new Vector3(s * 32f, 5f - 3f * k, -10f), new Vector3(s * 34f, 8f - 5f * k, -10f), new Vector3(s * 60f, 8f - 5f * k, -10f) }, new[] { 0.7f, 0.7f, 0.7f, 0.7f }, 8); for (int k = -1; k <= 1; k += 2) of(white).Box(new Vector3(s * 39f, k * 24f, -13f), new Vector3(0.4f, 5f, 1.4f)); }
                for (int k = 0; k < 13; k++) { float a = k * Tunnel.TwoPi / 13f; Vector3 c = new Vector3(-30f, 30f, -9.6f); of(k % 3 == 0 ? clad : dull).Sheet(c + Around(a, 4f, 0f), c + Around(a + 0.44f, 4f, 0f), c + Around(a + 0.36f, 6f + 2f * Hash(k, 9106), -2f - 2f * Hash(k, 9107)), c + Around(a + 0.1f, 6f + 2f * Hash(k, 9108), -2f - 2f * Hash(k, 9109))); }
                of(core).Lathe(new[] { new Vector2(0f, -9.1f), new Vector2(4.4f, -9.1f) }, 13, new Vector3(-30f, 30f, 0f), Onward);
            });
            Portal(g);
        }

        void Side()
        {
            Material hull = Solid(t => Shell * 0.72f, 0.1f, Surface.Plate, 12f), belt = Solid(t => Shell * 0.92f, 0.11f, Surface.Plate, 7f), dull = Solid(t => t.Rock * 0.42f, 0.08f, Surface.Plate, 5f), dark = Solid(t => t.Rock * 0.2f, 0.05f, Surface.Plate, 5f), trim = Solid(t => new Color(0.4f, 0.24f, 0.15f), 0.1f, Surface.Plate, 5f), hazard = Solid(t => new Color(0.5f, 0.41f, 0.15f), 0.1f, Surface.Hazard, 2f);
            Material lit = Shine(t => Warm * 0.95f), dim = Shine(t => Color.Lerp(t.Fog, Warm, 0.18f) * 0.8f), lamp = Shine(t => Cyan * 1.2f), white = Shine(t => new Color(1f, 0.95f, 0.86f) * 1.2f);
            const float Period = Span / 4f;
            const int Rows = 24;
            // Her side on the right, deck over deck, bellied out toward the lane; each deck's windows lie back behind a sill.
            const int Decks = 9;
            Vector2 Belly(float y) => new Vector2(18.4f + 0.0105f * y * y, y);
            Vector2[] Skin()
            {
                var p = new List<Vector2> { new Vector2(66f, -66f) };
                for (int d = 0; d < Decks; d++)
                {
                    float y = -36f + 8f * d;
                    Vector2 a = Belly(y), b = Belly(y + 4.2f), c = Belly(y + 6.4f), e = Belly(y + 8f);
                    p.Add(a); p.Add(b); p.Add(b + new Vector2(1.1f, 0.3f)); p.Add(c + new Vector2(1.1f, -0.3f)); p.Add(c); p.Add(e - new Vector2(0f, 0.6f)); p.Add(e + new Vector2(0.5f, -0.3f));
                }
                p.Add(new Vector2(66f, 66f));
                return p.ToArray();
            }
            Vector2[] skin = Skin();
            Loft("Relay Hull", Period, Rows, r => skin, new[] { hull, belt, dark, lit, dim }, (r, e) =>
            {
                int k = e - 1;
                if (k < 0 || k >= Decks * 7) return 0;
                int d = k / 7, b = k % 7;
                // Rooms of three windows and a pier. Whole stretches of her have gone dark.
                if (b == 2) return r % 4 == 3 ? 2 : Hash(r / 4 + 6 * d, 9110) > 0.52f ? 3 : 4;
                return b == 1 || b == 3 || b == 5 || b == 6 ? 2 : b == 4 ? 1 : 0;
            }, 1f);
            // Frames over the plating, handrails along it, pipes.
            Transform frame = Node("Hull Frames", Vector3.zero);
            Dressed(frame, "Hull Frames", of =>
            {
                for (int k = 0; k < 2; k++)
                {
                    float z = (k + 0.5f) * Period / 2f;
                    for (int i = 0; i < 9; i++) { Vector2 a = Belly(-36f + 8f * i), b = Belly(-28f + 8f * i); Vector3 p = new Vector3(a.x - 0.1f, a.y, z), q = new Vector3(b.x - 0.1f, b.y, z); Slab(of(belt), (p + q) * 0.5f, new Vector3(1.3f, 8.3f, 1.8f), 0.4f, Quaternion.Euler(0f, 0f, Mathf.Atan2(p.x - q.x, q.y - p.y) * Mathf.Rad2Deg)); }
                }
                for (int i = 0; i < 4; i++)
                {
                    Vector2 a = Belly(-12f + 8f * i - 0.9f);
                    of(belt).Beam(new Vector3(a.x - 1f, a.y, 0f), new Vector3(a.x - 1f, a.y, Period), 0.14f); for (int k = 0; k < 9; k++) of(belt).Beam(new Vector3(a.x - 1f, a.y, (k + 0.5f) * Period / 9f), new Vector3(a.x + 0.2f, a.y, (k + 0.5f) * Period / 9f), 0.12f);
                }
                for (int i = 0; i < 2; i++) { Vector2 a = Belly(-26f + 1.2f * i); of(i == 0 ? trim : dull).Tube(new[] { new Vector3(a.x - 0.5f, a.y, 0f), new Vector3(a.x - 0.5f, a.y, Period) }, new[] { 0.45f, 0.45f }, 8); }
            });
            Strew(frame, Period);

            // On the left the open works between hull and spine: a girder up and one down, struts, and the lines she is losing.
            Transform open = Node("Inner Works", Vector3.zero);
            Dressed(open, "Inner Works", of =>
            {
                Lattice(of(dull), new Vector3(-30f, -17f, 0f), new Vector3(-30f, -17f, Period), 4f, 0.5f, 7); Lattice(of(dull), new Vector3(-30f, 20f, 0f), new Vector3(-30f, 20f, Period), 4f, 0.5f, 7);
                Lattice(of(dull), new Vector3(-30f, -15f, Period * 0.3f), new Vector3(-30f, 18f, Period * 0.3f), 3f, 0.4f, 8); of(belt).Beam(new Vector3(-30f, -15f, Period * 0.34f), new Vector3(-30f, 18f, Period * 0.95f), 0.9f);
                for (int e = -1; e <= 1; e += 2) of(belt).Tube(new[] { new Vector3(-31f, e < 0 ? -20f : 23f, 0f), new Vector3(-31f, e < 0 ? -20f : 23f, Period) }, new[] { 1.1f, 1.1f }, 10);
                Lattice(of(dull), new Vector3(-30f, 20f, Period * 0.7f), new Vector3(20f, 33f, Period * 0.7f), 2.6f, 0.36f, 13); Lattice(of(dull), new Vector3(-30f, -19f, Period * 0.7f), new Vector3(20f, -31f, Period * 0.7f), 2.6f, 0.36f, 13);
                of(lamp).Box(new Vector3(-27.6f, -17f, Period * 0.3f), Vector3.one * 0.7f).Box(new Vector3(-27.6f, 20f, Period * 0.3f), Vector3.one * 0.7f);
            });
            Strew(open, Period);

            Transform[] on =
            {
                Model("Airlock", of =>
                {
                    Slab(of(belt), new Vector3(2.4f, 0f, 0f), new Vector3(3.4f, 7.4f, 8f), 1f); of(dull).Lathe(new[] { new Vector2(0f, 0f), new Vector2(2.2f, 0f), new Vector2(2.7f, 0.5f), new Vector2(2.7f, 1.2f) }, 22, new Vector3(0.3f, -0.3f, 0f), Quaternion.Euler(0f, 0f, -90f)); of(hazard).Box(new Vector3(0.5f, 3f, 0f), new Vector3(0.3f, 0.5f, 5f));
                    for (int k = 0; k < 2; k++) of(k == 0 ? white : lamp).Box(new Vector3(0.6f, 2.2f - 0.5f * k, 3.2f), new Vector3(0.2f, 0.4f, 0.6f));
                }),
                Model("Lifeboat Berth", of =>
                {
                    // Boats gone from two of the three.
                    for (int k = 0; k < 3; k++) { float z = (k - 1f) * 6f; Slab(of(dull), new Vector3(3f, 0f, z), new Vector3(3f, 5.4f, 5f), 0.6f); if (k == 1) of(trim).Lump(new Vector3(1.8f, 0f, z), new Vector3(1.8f, 1.9f, 2.3f), Quaternion.identity, 0f, 14, 8); else { of(dark).Box(new Vector3(1.44f, 0f, z), new Vector3(0.2f, 3.8f, 3.6f)); for (int e = -1; e <= 1; e += 2) of(belt).Beam(new Vector3(1.6f, e * 2.2f, z), new Vector3(-0.4f, e * 2.8f, z - 1f), 0.24f); } }
                }),
                Model("Breach", of =>
                {
                    // Plate folded outward, frames bare behind it.
                    of(dark).Box(new Vector3(2.6f, 0f, 0f), new Vector3(1f, 8f, 9f)); for (int k = 0; k < 4; k++) of(dull).Beam(new Vector3(1.9f, -4f, -3.6f + 2.4f * k), new Vector3(1.9f, 4f, -3.6f + 2.4f * k), 0.3f);
                    for (int k = 0; k < 9; k++) { float a = k * Tunnel.TwoPi / 9f; Vector3 p = new Vector3(2f, Mathf.Sin(a) * 4f, Mathf.Cos(a) * 4.6f), q = new Vector3(2f, Mathf.Sin(a + 0.66f) * 4f, Mathf.Cos(a + 0.66f) * 4.6f); of(hull).Sheet(p, q, q * 1.16f + Vector3.left * (1.6f + Hash(k, 9120)), p * 1.2f + Vector3.left * (1.4f + Hash(k, 9121))); }
                })
            };
            for (int i = 0; i < 12; i++) { float y = i % 3 == 0 ? -2f : i % 3 == 1 ? -10f : 14f; Beside(Pick(on, i), 1f, y, 17.4f + 0.0105f * y * y - 1.4f, (i + 0.2f) * Span / 12f); }
            window = WatchRoom(dull, belt, white);

            Transform[] shed = Shed(hull, dull, trim, dark, lamp);
            for (int i = 0; i < 16; i++) { Item it = Adrift(Pick(shed, i), Mathf.PI * (0.72f + 0.56f * Hash(i, 9130)), i % 2 == 0 ? 15f + 6f * Hash(i, 9131) : 44f + 30f * Hash(i, 9131), (i + 0.5f) * Span / 16f, i % 2 == 0 ? 0.6f + 0.3f * Hash(i, 9132) : 2f, new Vector3(Hash(i, 9133), Hash(i, 9134), Hash(i, 9135)) * 360f, (new Vector3(Hash(i, 9136), Hash(i, 9137), Hash(i, 9138)) - Vector3.one * 0.5f) * 22f); it.Mul = 0.9f + 0.2f * Hash(i, 9139); }
            for (int i = 0; i < 6; i++) { Transform t = Node("Deck Light", Vector3.zero); Lantern(t, Vector3.zero, 30f, Warm * 0.1f, 0f, 0f); Aim(Stream(t, new Vector3(17f, -8f + 16f * (i % 2), Back + (i + 0.5f) * Span / 6f))); }
            Specks(60, Shine(t => Color.Lerp(t.Fog, Color.white, 0.4f)), new Vector3(0.05f, 0.05f, 0.3f), Vector3.zero, 16f, 1.1f, 9140);
        }

        /// <summary>
        /// The watch room: a bay built out from the hull with a tall window toward the lane, a warm room behind it, and in it at her desk a
        /// woman with grey hair and a headset on.
        /// </summary>
        Item WatchRoom(Material dull, Material belt, Material white)
        {
            Material room = Shine(t => Warm * 0.42f), back = Shine(t => Warm * 0.68f), coat = Solid(t => new Color(0.12f, 0.15f, 0.24f), 0.2f), skin = Solid(t => new Color(0.56f, 0.38f, 0.29f), 0.3f), hair = Solid(t => new Color(0.6f, 0.6f, 0.62f), 0.34f), set = Solid(t => new Color(0.08f, 0.08f, 0.09f), 0.12f), screen = Shine(t => Cyan * 0.8f), brass = Solid(t => new Color(0.6f, 0.45f, 0.2f), 0.25f);
            Transform t = Model("Watch Room", of =>
            {
                // The bay: deep frames above and below, mullions, a hood; the room's far wall and floor are what glows.
                Slab(of(belt), new Vector3(3f, 4.4f, 0f), new Vector3(6.4f, 1.8f, 12f), 0.6f); Slab(of(belt), new Vector3(3f, -4.2f, 0f), new Vector3(6.4f, 1.8f, 12f), 0.6f); for (int e = -1; e <= 1; e += 2) Slab(of(belt), new Vector3(3f, 0f, e * 5.6f), new Vector3(6.2f, 8f, 1.4f), 0.5f);
                for (int e = -1; e <= 1; e += 2) of(dull).Beam(new Vector3(0.5f, -3.4f, e * 2.6f), new Vector3(0.5f, 3.6f, e * 2.6f), 0.24f); of(dull).Beam(new Vector3(0.5f, 2f, -5f), new Vector3(0.5f, 2f, 5f), 0.18f);
                of(back).Box(new Vector3(5.6f, 0f, 0f), new Vector3(0.3f, 7f, 10f)); of(room).Box(new Vector3(3f, -3.2f, 0f), new Vector3(5f, 0.2f, 10f)).Box(new Vector3(3f, 3.4f, 0f), new Vector3(5f, 0.2f, 10f));
                // Racks along the back of it, a lamp, her desk with its screens.
                for (int k = 0; k < 4; k++) if (k != 1) Slab(of(dull), new Vector3(5f, -0.6f, -4f + 2.6f * k), new Vector3(0.9f, 5f, 1.9f), 0.2f); for (int k = 0; k < 5; k++) of(screen).Box(new Vector3(4.5f, 0.6f - 0.6f * (k % 3), -4f + 7.8f * (k / 3) + 0.4f * (k % 2)), new Vector3(0.1f, 0.24f, 0.7f));
                Slab(of(dull), new Vector3(1.7f, -1.9f, 0.2f), new Vector3(1.4f, 0.3f, 5f), 0.1f); Slab(of(dull), new Vector3(1.8f, -2.6f, 2f), new Vector3(1f, 1.4f, 1f), 0.2f); Slab(of(set), new Vector3(1.5f, -1.2f, 1.9f), new Vector3(0.2f, 1f, 1.5f), 0.08f); of(screen).Box(new Vector3(1.64f, -1.2f, 1.9f), new Vector3(0.06f, 0.8f, 1.2f)); of(white).Box(new Vector3(2f, 3.2f, 0f), new Vector3(0.6f, 0.16f, 3f));
                of(brass).Rod(new Vector3(1.6f, -1.7f, -1.7f), new Vector3(1.6f, -0.9f, -1.5f), 0.06f, 6);
            });
            officer = Joint(t, new Vector3(2.6f, -3.1f, -0.2f));
            Dressed(officer, "Officer", of =>
            {
                // Standing, one hand flat on the desk, the other up to her ear.
                of(coat).Tube(new[] { new Vector3(0f, 0f, 0f), new Vector3(0f, 1.3f, 0f), new Vector3(-0.04f, 1.9f, 0f), new Vector3(-0.06f, 2.75f, 0f), new Vector3(-0.06f, 3.02f, 0f) }, new[] { 0.42f, 0.4f, 0.36f, 0.5f, 0.2f }, 12, 0.72f);
                of(coat).Tube(new[] { new Vector3(-0.06f, 2.78f, 0.44f), new Vector3(-0.3f, 2f, 0.66f), new Vector3(-0.8f, 1.42f, 0.6f) }, new[] { 0.17f, 0.14f, 0.11f }, 8).Tube(new[] { new Vector3(-0.06f, 2.78f, -0.44f), new Vector3(-0.42f, 2.3f, -0.74f), new Vector3(-0.2f, 3.1f, -0.44f) }, new[] { 0.17f, 0.14f, 0.1f }, 8);
                of(skin).Lump(new Vector3(-0.86f, 1.4f, 0.6f), new Vector3(0.16f, 0.07f, 0.1f), Quaternion.identity, 0f, 8, 5).Lump(new Vector3(-0.18f, 3.2f, -0.4f), new Vector3(0.09f, 0.14f, 0.08f), Quaternion.identity, 0f, 8, 5).Tube(new[] { new Vector3(-0.06f, 2.95f, 0f), new Vector3(-0.08f, 3.2f, 0f) }, new[] { 0.14f, 0.13f }, 8);
                for (int e = -1; e <= 1; e += 2) of(brass).Box(new Vector3(-0.12f, 2.86f, e * 0.36f), new Vector3(0.3f, 0.05f, 0.18f));
            });
            head = Joint(officer, new Vector3(-0.08f, 3.42f, 0f));
            Dressed(head, "Head", of =>
            {
                of(skin).Lump(new Vector3(-0.04f, 0f, 0f), new Vector3(0.25f, 0.31f, 0.21f), Quaternion.identity, 0f, 12, 9).Lump(new Vector3(-0.29f, -0.02f, 0f), new Vector3(0.05f, 0.07f, 0.04f), Quaternion.identity, 0f, 6, 4);
                of(hair).Lump(new Vector3(0.05f, 0.1f, 0f), new Vector3(0.27f, 0.28f, 0.25f), Quaternion.identity, 0.03f, 12, 8).Lump(new Vector3(0.26f, -0.02f, 0f), new Vector3(0.14f, 0.14f, 0.15f), Quaternion.identity, 0.03f, 9, 6);
                var band = new Vector3[9];
                var thick = new float[9];
                for (int k = 0; k < 9; k++) { float a = Mathf.PI * k / 8f; band[k] = new Vector3(0.02f, 0.02f + Mathf.Sin(a) * 0.4f, Mathf.Cos(a) * 0.29f); thick[k] = 0.03f; }
                of(set).Tube(band, thick, 6); for (int e = -1; e <= 1; e += 2) of(set).Rod(new Vector3(0f, 0f, e * 0.2f), new Vector3(0f, 0f, e * 0.32f), 0.11f, 10); of(set).Tube(new[] { new Vector3(-0.02f, -0.04f, 0.3f), new Vector3(-0.2f, -0.14f, 0.26f), new Vector3(-0.32f, -0.15f, 0.1f) }, new[] { 0.022f, 0.022f, 0.034f }, 6);
            });
            Lantern(t, new Vector3(-0.6f, 0f, 0f), 19f, Warm * 0.2f, 0f, 0f);
            return Beside(t, 1f, 3f, 14.6f, 0.86f * Span);
        }

        /// <summary>The landmark of the Lit Side: the middle of her, spokes and hub and great dish, with the ring closing over it.</summary>
        Transform Hub()
        {
            Transform end = Node("The Hub", Vector3.zero);
            Material[] near = Tones(7, t => t.Background * 0.85f, t => Color.Lerp(Shell, Color.white, 0.08f)), far = Tones(5, t => Color.Lerp(t.Background, t.Fog, 0.5f), t => Color.Lerp(t.Fog, Shell, 0.5f));
            Material lit = Distant(t => Warm * 0.95f), dead = Distant(t => t.Background * 0.9f);
            Shape(end, "far ring", far, s => { for (int k = 0; k < 30; k++) { float a = Mathf.Lerp(-0.5f, Mathf.PI + 0.5f, k / 29f); if (k == 21 || k == 22) continue; Slab(s, new Vector3(Mathf.Cos(a) * 92f + 12f, Mathf.Sin(a) * 66f - 20f, 26f), new Vector3(15f, 9.6f, 10f), 2f, Quaternion.Euler(0f, 0f, Mathf.Atan2(Mathf.Sin(a) * 66f, Mathf.Cos(a) * 92f) * Mathf.Rad2Deg)); } });
            Shape(end, "hub", near, s =>
            {
                var c = new Vector3(-12f, -8f, 14f);
                Quaternion q = Quaternion.Euler(68f, 0f, -14f);
                s.Lathe(new[] { new Vector2(0f, -30f), new Vector2(9f, -29f), new Vector2(12f, -25f), new Vector2(12f, -12f), new Vector2(17f, -10f), new Vector2(17f, 6f), new Vector2(13f, 8f), new Vector2(13f, 26f), new Vector2(8f, 30f) }, 28, c, q);
                for (int k = 0; k < 4; k++) s.Hoop(c + q * new Vector3(0f, -22f + 4f * k, 0f), q * Vector3.right, q * Vector3.forward, 12.6f, 0.6f, 28, 6);
                // Spokes to the ring; one parted, its end hanging.
                Lattice(s, c + new Vector3(14f, 6f, 0f), new Vector3(90f, 28f, 22f), 6f, 1f, 10); s.Tube(new[] { c + new Vector3(14f, 6f, 0f), new Vector3(90f, 28f, 22f) }, new[] { 2.2f, 2.2f }, 10); Lattice(s, c + new Vector3(-12f, 12f, 0f), new Vector3(-62f, 34f, 22f), 6f, 1f, 9);
                Lattice(s, c + new Vector3(4f, 16f, 2f), new Vector3(8f, 27f, 18f), 6f, 1f, 3); Snapped(s, new Vector3(8f, 27f, 18f), new Vector3(14f, 34f, 17f), 6f, 1f, 1, 9150); Snapped(s, new Vector3(24f, 48f, 24f), new Vector3(22f, 40f, 23f), 6f, 1f, 1, 9154);
                for (int e = -1; e <= 1; e += 2) Lattice(s, c + new Vector3(e * 9f, -18f, 2f), new Vector3(e * 58f - 10f, -48f, 18f), 5f, 0.9f, 9);
            });
            Shape(end, "great dish", near, s => { Quaternion q = Quaternion.Euler(-28f, -34f, 0f); var c = new Vector3(48f, 4f, 4f); Petals(s, s, c, q, 27f, 0, 21, 26, 9158); for (int k = 0; k < 3; k++) s.Beam(c + q * Around(k * 2.09f, 20f, -5f), c + q * new Vector3(0f, 0f, -27f), 0.8f); Slab(s, c + q * new Vector3(0f, 0f, -28f), new Vector3(4f, 4f, 5f), 1f, q); Lattice(s, c + q * Vector3.forward * 2f, new Vector3(56f, -50f, 14f), 5f, 0.9f, 7); }, 0.05f);
            Dressed(end, "Hub Lights", of =>
            {
                var c = new Vector3(-12f, -8f, 14f);
                Quaternion q = Quaternion.Euler(68f, 0f, -14f);
                for (int d = 0; d < 3; d++) for (int k = 0; k < 22; k++) { float a = Mathf.PI + (k + 0.5f) * Mathf.PI / 22f; of(Hash(k + 22 * d, 9160) > 0.42f ? lit : dead).Box(c + q * new Vector3(Mathf.Cos(a) * 17.2f, -7f + 4.4f * d, Mathf.Sin(a) * 17.2f), new Vector3(1.4f, 1.6f, 0.5f), q * Quaternion.Euler(0f, 90f - a * Mathf.Rad2Deg, 0f)); }
                for (int k = 0; k < 30; k++) { float a = Mathf.Lerp(-0.5f, Mathf.PI + 0.5f, k / 29f); if (k == 21 || k == 22) continue; for (int i = 0; i < 3; i++) if (Hash(k * 3 + i, 9161) > (k < 14 ? 0.35f : 0.8f)) { float b = a + (i - 1f) * 0.035f; of(lit).Box(new Vector3(Mathf.Cos(b) * 88f + 12f, Mathf.Sin(b) * 62f - 20f, 20.6f), new Vector3(1.6f, 1.2f, 0.4f)); } }
            });
            Lit(end, new Vector3(-12f, -8f, -6f), 74f, 54f, Warm, 0.13f);
            return end;
        }

        // ---------------------------------------------------------------- the Lip

        /// <summary>The way off her is where her back has broken: frames sprung, plate peeled, the core of her gone.</summary>
        void Spine()
        {
            Material core = Solid(t => t.Rock * 0.2f, 0.05f, Surface.Plate, 5f), clad = Solid(t => Shell * 0.6f, 0.09f, Surface.Plate, 10f), pale = Solid(t => Shell * 0.84f, 0.1f, Surface.Plate, 10f), dull = Solid(t => t.Rock * 0.42f, 0.08f, Surface.Plate, 5f), trim = Solid(t => new Color(0.4f, 0.24f, 0.15f), 0.1f, Surface.Plate, 5f), arc = Shine(t => Cyan * 1.3f);
            Transform g = Node("Broken Spine", Vector3.zero);
            float Rent(float a) => Torn(a, 15.4f, 4.6f, 9170);
            Mass(g, new[] { core, dull }, (a, u) => Rent(a) + 2f * Mathf.Abs(u - 0.4f), -9f, 11f, 96f, 74f, 74f, 0f, (a, r, face) => face == 0 ? 1 : 0, 66);
            Dressed(g, "Spine Works", of =>
            {
                Cladding(of(clad), of(pale), a => Rent(a) + 5f, 92f, 72f, 72f, -9.4f, 12f, 8f, 9180, 1.3f);
                for (int i = 0; i < 26; i++)
                {
                    // Her plate, peeled back toward us all round the break, and the ends of what ran through it.
                    float a = i * Tunnel.TwoPi / 26f, b = a + Tunnel.TwoPi / 26f * 0.92f, r0 = Rent(a) + 4f, r1 = Rent(b) + 4f, back = 3f + 5f * Hash(i, 9181);
                    of(i % 5 == 2 ? pale : clad).Sheet(Around(a, r0 + 3f, -10f), Around(b, r1 + 3f, -10f), Around(b, r1 + 1.5f + 3f * Hash(i, 9182), -10f - back), Around(a, r0 + 1f + 3f * Hash(i, 9183), -10f - back * 0.8f));
                    if (i % 2 == 0) of(i % 6 == 0 ? trim : dull).Tube(new[] { Around(a, r0 + 5f, -9f), Around(a, r0 + 2.4f, -13f), Around(a + 0.06f, r0 + 1.6f, -16f - 3f * Hash(i, 9184)) }, new[] { 0.6f, 0.56f, 0.3f }, 8);
                    if (i % 9 == 4) of(arc).Box(Around(a + 0.06f, r0 + 1.6f, -16.2f - 3f * Hash(i, 9184)), Vector3.one * 0.7f);
                }
                // Three ring frames, sprung, each out of true with the last.
                for (int k = 0; k < 3; k++) for (int i = 0; i < 30; i++) { if (Hash(i + 30 * k, 9185) > 0.86f) continue; float a = i * Tunnel.TwoPi / 30f, b = (i + 1f) * Tunnel.TwoPi / 30f; of(k == 1 ? pale : dull).Beam(Around(a, Rent(a) + 1.4f, -7f + 7f * k), Around(b, Rent(b) + 1.4f, -7f + 7f * k), 1.1f); }
                for (int s = -1; s <= 1; s += 2) { Snapped(of(dull), new Vector3(s * 62f, 26f * s, -12f), new Vector3(s * 30f, 15f * s, -15f), 5f, 0.7f, 7, 9186); Slab(of(pale), new Vector3(s * 46f, -20f * s, -13f), new Vector3(20f, 9f, 8f), 1.8f, Quaternion.Euler(0f, 0f, 12f * s)); }
            });
            Portal(g);
        }

        void Lip()
        {
            Material[] dust = { Solid(t => Pale * 0.6f, 0.16f, Surface.Sand, 30f), Solid(t => Pale * 0.66f, 0.17f, Surface.Sand, 30f), Solid(t => Color.Lerp(Pale, new Color(0.6f, 0.68f, 0.86f), 0.5f) * 0.6f, 0.17f, Surface.Sand, 30f) };
            foreach (Material m in dust) m.SetFloat("_Relief", 0.14f);
            Material shell = Solid(t => Shell * 0.86f, 0.12f, Surface.Plate, 6f), dull = Solid(t => t.Rock * 0.5f, 0.1f, Surface.Plate, 5f), dark = Solid(t => t.Rock * 0.26f, 0.08f, Surface.Plate, 5f), trim = Solid(t => new Color(0.42f, 0.28f, 0.2f), 0.11f, Surface.Plate, 5f), rope = Solid(t => t.Rock * 0.46f, 0.1f, Surface.Plate, 2.4f), lamp = Shine(t => Cyan * 1.1f), run = Shine(t => Color.Lerp(t.Fog, Color.white, 0.55f));
            // What falls in here falls level, in long streams that keep their places: dust, drawn out as fine as silk.
            Length[] flow = Loft("Infall", Span / 2f, 22, r =>
            {
                var p = new Vector2[33];
                for (int i = 0; i < p.Length; i++)
                {
                    float x = (i - 16f) * 6.6f, far = Mathf.Abs(x), z = r * Tunnel.TwoPi / 22f;
                    p[i] = new Vector2(x + 1.4f * Mathf.Sin(z + i), -25f + 0.0034f * x * x + (far < 12f ? 0.4f : 1.2f) * Mathf.Sin(i * 1.9f + 0.6f * Mathf.Sin(z)) + 0.8f * Mathf.Sin(z + x * 0.05f));
                }
                return p;
            }, dust, (r, e) => (int)(2.99f * (0.5f + 0.5f * Mathf.Sin(e * 0.8f + 1.3f * Mathf.Sin(e * 0.31f)))), 1f, 34f);
            Modelling.Smooth(Array.ConvertAll(flow, l => l.Mesh));

            // The tow: two cables from the Cormorant to the relay, taut, each as thick as a man is tall; clamps on them where they were joined.
            foreach (Vector2 at in new[] { new Vector2(20f, 13f), new Vector2(-21f, 10f) })
            {
                Vector2 on = at;
                Length[] cable = Loft("Tow Cable", Span / 8f, 14, r =>
                {
                    var p = new Vector2[19];
                    for (int i = 0; i < 19; i++) { float a = i / 18f * Tunnel.TwoPi; p[i] = on + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (1.15f + 0.2f * Mathf.Cos(a * 6f - r / 14f * Tunnel.TwoPi)); }
                    return p;
                }, new[] { rope }, (r, e) => 0, -1f, 6f);
                Smooth(cable[0].Mesh);
                Transform[] clamps = { Model("Cable Clamp", of => { Slab(of(shell), new Vector3(0f, 0f, 0f), new Vector3(4.4f, 4.4f, 7f), 1.1f); for (int e = -1; e <= 1; e += 2) { Slab(of(dull), new Vector3(0f, 0f, e * 4.4f), new Vector3(3.6f, 3.6f, 2f), 0.8f); for (int k = 0; k < 3; k++) of(dark).Rod(new Vector3(e * 2.2f, 1f, -2.2f + 2.2f * k), new Vector3(e * 2.8f, 1f, -2.2f + 2.2f * k), 0.5f, 6); } of(lamp).Box(new Vector3(0f, -2.3f, 0f), new Vector3(0.6f, 0.2f, 1.6f)); }) };
                for (int i = 0; i < 3; i++) Aim(Stream(Pick(clamps, i), new Vector3(on.x, on.y, Back + (i + 0.4f) * Span / 3f)));
            }
            // Pieces of her ring, whole sectors, sinking away on either hand with their windows out.
            Transform[] sectors =
            {
                Model("Ring Sector", of =>
                {
                    for (int k = 0; k < 6; k++)
                    {
                        float a = -0.5f + 0.2f * k;
                        Vector3 c = Around(a, 34f, 0f) - new Vector3(32f, 0f, 0f);
                        Quaternion q = Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg);
                        Slab(of(k % 3 == 2 ? dull : shell), c, new Vector3(7f, 6.7f, 8f), 1.2f, q); Slab(of(dull), c + q * new Vector3(4f, 0f, 0f), new Vector3(1.6f, 3f, 4f), 0.4f, q);
                        for (int i = 0; i < 4; i++) for (int e = 0; e < 2; e++) of(dark).Box(c + q * new Vector3(-0.8f + 1.8f * e, -2.2f + 1.45f * i, -4.05f), new Vector3(0.9f, 0.8f, 0.2f), q);
                    }
                    for (int k = 0; k < 7; k++) { Vector3 e = Around(0.62f, 32f + 0.9f * k, -3f + k % 3 * 3f) - new Vector3(32f, 0f, 0f); of(dull).Tube(new[] { e, e + new Vector3(-0.6f, 2f, 0.3f), e + new Vector3(-1.4f + 2f * Hash(k, 9190), 3.4f + Hash(k, 9191), 1f) }, new[] { 0.3f, 0.24f, 0f }, 6); }
                }),
                Model("Spoke", of => { Snapped(of(dull), new Vector3(0f, -14f, 0f), new Vector3(0f, 12f, 0f), 4f, 0.5f, 7, 9192); of(shell).Tube(new[] { new Vector3(0f, -15f, 0f), new Vector3(0f, 9f, 0f) }, new[] { 1.3f, 1.3f }, 12); for (int k = 0; k < 3; k++) Slab(of(trim), new Vector3(0f, -10f + 8f * k, 0f), new Vector3(4.8f, 1f, 4.8f), 0.3f); })
            };
            for (int i = 0; i < 12; i++)
            {
                float a = i % 2 == 0 ? -0.35f + 0.9f * Hash(i, 9193) : Mathf.PI - 0.55f + 0.9f * Hash(i, 9194);
                Item it = Adrift(Again(sectors, i % 3 == 2 ? 1 : 0), a, 26f + 34f * Hash(i, 9195), (i + 0.5f) * Span / 12f, 1f + 0.7f * Hash(i, 9196), new Vector3(Hash(i, 9197), Hash(i, 9198), Hash(i, 9199)) * 360f, (new Vector3(Hash(i, 9200), Hash(i, 9201), Hash(i, 9202)) - Vector3.one * 0.5f) * 6f);
                it.Mul = 0.92f;
            }
            Transform[] shed = Shed(shell, dull, trim, dark, lamp);
            for (int i = 0; i < 12; i++) { Item it = Adrift(Pick(shed, i), (i * 0.382f + 0.2f) * Tunnel.TwoPi, 16f + 22f * Hash(i, 9210), (i + 0.2f) * Span / 12f, 0.7f, new Vector3(Hash(i, 9211), Hash(i, 9212), Hash(i, 9213)) * 360f, (new Vector3(Hash(i, 9214), Hash(i, 9215), Hash(i, 9216)) - Vector3.one * 0.5f) * 10f); it.Mul = 1.05f; if (it.Pos.y < -12f) it.Pos.y = -it.Pos.y; }
            Specks(110, run, new Vector3(0.04f, 0.04f, 1.6f), Vector3.zero, 30f, 1.35f, 9220);
        }

        /// <summary>The landmark of the last stretch: the edge itself. The streams run out to it, bend, and are gone; over it hangs an even paleness.</summary>
        Transform Edge()
        {
            Transform end = Node("The Edge", Vector3.zero);
            Material sky = Ramp(t => t.Background, t => t.Fog, t => Color.Lerp(t.Fog, new Color(0.7f, 0.72f, 0.86f), 0.45f), t => new Color(0.8f, 0.82f, 0.94f)), fall = Ramp(t => t.Background * 0.5f, t => Color.Lerp(t.Background, t.Fog, 0.9f), t => Pale * 0.86f, t => Color.Lerp(Pale, Color.white, 0.5f));
            const float Brow = -9f;
            // Light bent round from what is behind it: brightest in a low bow over the brow, falling off evenly upward. No disc, no sun.
            Modelling.Shade(end, Modelling.Sheet("bent light", 48, 30, (i, j) => new Vector3((i - 24f) * 6.6f, -20f + j * 3.4f, 40f), Vector3.back), sky, (v, n) =>
            {
                float up = v.y - (Brow - 0.0016f * v.x * v.x), bow = Mathf.Exp(-Mathf.Pow((up - 7f) / 9f, 2f)), arc = Mathf.Exp(-Mathf.Pow((new Vector2(v.x * 0.62f, v.y + 40f).magnitude - 86f) / 5f, 2f));
                return 0.33f + (0.36f * bow + 0.2f * Mathf.Exp(-Mathf.Max(0f, up) / 40f) + 0.13f * arc) * Mathf.Exp(-v.x * v.x / 16000f) + 0.05f * Modelling.Noise(new Vector3(v.x * 0.02f, v.y * 0.07f, 0f), 33f);
            });
            // The dust going over: every stream of it a furrow, light along its back, all of them closing on one place under the brow.
            Modelling.Shade(end, Modelling.Sheet("the brow", 150, 26, (i, j) =>
            {
                float u = i / 75f - 1f, w = j / 26f, x = u * Mathf.Lerp(230f, 150f, w), drop = 1f - w;
                return new Vector3(x, Brow - 0.0016f * x * x - 58f * drop * drop + 0.7f * Mathf.Sin(i * 1.3f) * drop, Mathf.Lerp(-22f, 30f, w));
            }, new Vector3(0f, 0.6f, -1f)), fall, (v, n) =>
            {
                float w = Mathf.InverseLerp(-22f, 30f, v.z), u = v.x / Mathf.Lerp(230f, 150f, w), streams = 0.5f + 0.3f * Mathf.Sin(u * 61f) + 0.2f * Mathf.Sin(u * 143f + 1f);
                return 0.24f + 0.3f * w + 0.3f * streams * (0.4f + 0.6f * w) + 0.2f * Mathf.Exp(-(1f - w) * 18f) - 0.1f * Mathf.Abs(u);
            });
            // Far off and small, a few of the things that went before.
            Material[] small = Tones(4, t => Color.Lerp(t.Background, t.Fog, 0.6f), t => t.Fog * 1.12f);
            Shape(end, "gone before", small, s => { for (int i = 0; i < 9; i++) { float x = (i < 4 ? -1f : 1f) * (36f + 13f * (i % 5)); Hulk(s, s, new Vector3(x, Brow + 1f - 0.0016f * x * x + 7f * Hash(i, 9230), 26f), Quaternion.Euler(20f + 40f * Hash(i, 9231), 60f * (Hash(i, 9232) - 0.5f) + 90f, 50f * Hash(i, 9233)), 7f + 5f * Hash(i, 9234), i + 700); } });
            return end;
        }
    }
}
