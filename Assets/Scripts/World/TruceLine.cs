using System;
using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Stage 19 (RSG-T281): the hour the war stops, in three districts. In the Gun Line the monitors of both fleets lie over and under the
    /// lane and fire across it, and a fort ahead never stops. Through the boom is the Mined Water: dead ships, nets and moored mines, every
    /// one of them live, and one siege gun still answering. As the last district comes in the silence runs down the line toward you: gun
    /// after gun stops, and the red lamps on the mines go white. Past the signal arch is the Quiet: both fleets at rest in rows, boats
    /// going over between them, and the two flagships bow to bow with a lamp between.
    /// </summary>
    public sealed class TruceLine : Theatre
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() => Biomes.Add<TruceLine>(Scenery.TruceLine, new Biome
        {
            Stars = true, FogStart = 48f, FogEnd = 180f, Natural = Kin.Hull, Beams = Kin.Hull, Open = true, Room = 34f,
            Round = new Surrounds.Place { Banks = 30, Thick = 0.28f, Size = 46f, Tint = 0.3f }
        });

        static readonly Color Hask = new Color(1f, 0.34f, 0.14f), Concord = new Color(0.36f, 0.72f, 1f), Flame = new Color(1f, 0.6f, 0.26f), Truce = new Color(0.86f, 0.93f, 1f);

        sealed class Gun { public Item It; public Transform Barrels; public MeshRenderer Flash; public Color Fire; public float Next, Since = 9f; }
        sealed class Signal { public Item It; public MeshRenderer R; public float Late; }

        District guns, mines, quiet;
        readonly List<Gun> battery = new List<Gun>();
        readonly List<Signal> lamps = new List<Signal>();
        readonly List<MeshRenderer> salvo = new List<MeshRenderer>(), boats = new List<MeshRenderer>();
        MeshRenderer siege, siegeSmoke, between, dawn, blaze;
        float silence, siegeAt = -9f;

        protected override District[] Course() => new[]
        {
            guns = new District
            {
                Name = "The Gun Line",
                Look = t =>
                {
                    t.Rock = new Color(0.5f, 0.46f, 0.46f); t.Accent = new Color(1f, 0.6f, 0.28f);
                    t.Fog = new Color(0.2f, 0.145f, 0.15f); t.Background = new Color(0.075f, 0.05f, 0.062f); t.FogStart = 42f; t.FogEnd = 176f;
                },
                Air = new Surrounds.Place { Banks = 40, Thick = 0.36f, Size = 38f, Tint = 0.22f },
                Build = GunLine, Mark = Fort, Up = 5f
            },
            mines = new District
            {
                Name = "The Mined Water", From = 0.24f,
                Look = t =>
                {
                    t.Rock = new Color(0.4f, 0.45f, 0.43f); t.Accent = new Color(1f, 0.3f, 0.16f);
                    t.Fog = new Color(0.115f, 0.165f, 0.165f); t.Background = new Color(0.032f, 0.055f, 0.06f); t.FogStart = 38f; t.FogEnd = 166f;
                },
                Air = new Surrounds.Place { Banks = 40, Thick = 0.32f, Size = 40f, Tint = 0.06f, Pale = 0.2f },
                Build = MinedWater, Mark = SiegeGun, Gate = Boom, Up = 2f
            },
            quiet = new District
            {
                Name = "The Quiet", From = 0.46f,
                Look = t =>
                {
                    t.Rock = new Color(0.52f, 0.55f, 0.63f); t.Accent = new Color(0.9f, 0.95f, 1f);
                    t.Fog = new Color(0.125f, 0.155f, 0.225f); t.Background = new Color(0.04f, 0.055f, 0.095f); t.FogStart = 56f; t.FogEnd = 190f;
                },
                Air = new Surrounds.Place { Banks = 16, Thick = 0.14f, Size = 56f, Tint = 0.1f, Pale = 0.3f },
                Build = Quiet, Mark = BowToBow, Gate = SignalArch, Up = 9f
            }
        };

        protected override void Dress(Theme t) { base.Dress(t); silence = 0f; siegeAt = -9f; }

        protected override void Live(float dt, float speed)
        {
            // The order runs down the line from the far end, over some seconds, once the quiet is in sight.
            bool coming = Marked == quiet;
            silence = coming ? Mathf.Min(1f, silence + dt / 5.5f) : 0f;
            float still = Mathf.Lerp(150f, Back - 1f, silence);       // whatever lies beyond this has stopped

            foreach (Gun g in battery)
            {
                g.Since += dt;
                bool on = g.It.T.gameObject.activeSelf && g.It.Pos.z < still;
                g.Next -= dt;
                if (on && g.Next <= 0f && g.It.Pos.z > 2f && g.It.Pos.z < 135f) { g.Next = 1.3f + 1.5f * UnityEngine.Random.value; g.Since = 0f; }
                // Back on the slide at once, and run out again slowly.
                float kick = g.Since < 0.07f ? g.Since / 0.07f : Mathf.Exp(-(g.Since - 0.07f) * 2.6f);
                g.Barrels.localPosition = new Vector3(0f, -1.9f * kick, 0f);
                float k = Mathf.Exp(-g.Since * 9f);
                g.Flash.enabled = k > 0.02f;
                if (g.Flash.enabled) Look.Fade(g.Flash, g.Fire * (1.5f * k), Color.black, 0.999f);
            }
            foreach (Signal l in lamps)
            {
                if (!l.It.T.gameObject.activeSelf) continue;
                float near = Ease(130f, 90f, l.It.Pos.z);
                // Red and winking while it is live; white and steady when it has been told.
                float told = Ease(still - 6f, still + 6f, l.It.Pos.z), wink = Mathf.Repeat(Clock * 0.9f + l.Late, 1f) < 0.45f ? 1f : 0.12f;
                Look.Fade(l.R, Color.Lerp(new Color(1f, 0.16f, 0.06f) * wink, Truce * 0.8f, told) * near, Color.black, 0.999f);
            }

            if (Marked == guns)
            {
                float s = Sight(guns);
                for (int i = 0; i < salvo.Count; i++)
                {
                    // Down her side, one battery after another.
                    float beat = Mathf.Repeat(Clock * 0.42f - i * 0.085f, 1f), k = Mathf.Exp(-beat * 11f) * s;
                    salvo[i].enabled = k > 0.02f;
                    if (salvo[i].enabled) Look.Fade(salvo[i], Color.Lerp(Flame, Hask, 0.3f) * (0.95f * Thinned * k), Color.black, 0.999f);
                }
                Look.Fade(blaze, Hask * ((0.2f + 0.05f * Mathf.PerlinNoise(Clock * 3f, 2f)) * Thinned * s), Color.black, 0.999f);
            }
            if (Marked == mines)
            {
                // One gun, a long time between rounds.
                if (Clock - siegeAt > 4.2f) siegeAt = Clock;
                float age = Clock - siegeAt, s = Sight(mines) * Thinned;
                Look.Fade(siege, Flame * (1.3f * Mathf.Exp(-age * 5.5f) * s), Color.black, 0.999f);
                siegeSmoke.transform.localScale = new Vector3(15f + 9f * age, 12f + 7f * age, 1f);
                Look.Fade(siegeSmoke, new Color(0.7f, 0.5f, 0.36f) * (0.24f * Mathf.Exp(-age * 1.1f) * s), Color.black, 0.999f);
            }
            if (Marked == quiet)
            {
                float s = Sight(quiet) * Thinned;
                Look.Fade(between, Truce * ((0.75f + 0.06f * Mathf.Sin(Clock * 1.3f)) * s), Color.black, 0.999f);
                Look.Fade(dawn, new Color(0.55f, 0.68f, 0.92f) * (0.2f * s), Color.black, 0.999f);
            }
        }

        // ---------------------------------------------------------------- the Gun Line

        /// <summary>Monitors: a barge's hull, built round one great turret. They lie on their sides to the lane so as to fire across it.</summary>
        void Monitors(int many, int salt)
        {
            Material plain = Solid(t => t.Rock * 0.5f, 0.06f, Surface.Plate, 5f), steel = Solid(t => t.Rock * 0.34f, 0.08f);
            for (int n = 0; n < many; n++)
            {
                bool red = n % 2 == 0;
                Livery paint = red ? Livery.Red : Livery.Blue;
                Transform m = Node("Monitor", Vector3.zero);
                Quaternion lie = Quaternion.Euler(0f, 0f, 90f);       // her deck toward the rail
                Transform hull = Node("Hull", Vector3.zero);
                hull.SetParent(m, false);
                hull.localPosition = new Vector3(8f, 0f, 0f);
                hull.localRotation = lie;
                Color dull = new Color(0.86f, 0.8f, 0.78f);
                if (red)
                {
                    Kitbash.Of("VoidWhale_Main_Body").Deep(27f).Paint(paint, dull, 0.9f).Put(hull);
                    Kitbash.Of("VoidWhale_Main_End").Deep(10f).Pivot(0f, 0f, -1f).Paint(paint, dull, 0.9f).Put(hull, new Vector3(0f, 0f, 13f));
                    Kitbash.Of("VoidWhale_Parts_Bridge").Wide(9f).Pivot(0f, -1f, 0f).Paint(paint, dull, 1.4f).Put(hull, new Vector3(0f, 3.2f, -8.5f));
                }
                else
                {
                    Kitbash.Of("GalacticLeopard_Main_Core").Deep(27f).Paint(paint, dull, 0.9f).Put(hull);
                    Kitbash.Of("GalacticLeopard_Main_Forepart").Deep(15f).Pivot(0f, 0f, -1f).Paint(paint, dull, 0.9f).Put(hull, new Vector3(0f, 0f, 12f));
                    Kitbash.Of("GalacticLeopard_Parts_ControlRoom").Wide(8f).Pivot(0f, -1f, 0f).Paint(paint, dull, 1.4f).Put(hull, new Vector3(0f, 3.4f, -8.5f));
                }
                // Her turret, trained across the way: red fire goes one way over the lane and blue the other.
                float way = red ? 1f : -1f;
                Transform house = Node("Turret", Vector3.zero);
                house.SetParent(m, false);
                house.localPosition = new Vector3(3.3f, 0f, 3.5f);
                house.localRotation = Quaternion.Euler(0f, 0f, way > 0f ? 0f : 180f);
                var shell = new Sculpt();
                shell.Tube(new[] { new Vector3(way * 2.6f, 0f, 0f), new Vector3(way * 0.9f, 0f, 0f) }, new[] { 3.9f, 3.6f }, 14);
                shell.Box(new Vector3(0f, -0.6f, 0f), new Vector3(2.4f, 6.4f, 6.2f)).Box(new Vector3(-0.1f, 3.1f, 0f), new Vector3(2f, 1.7f, 5f), Quaternion.Euler(0f, 0f, 0f)).Box(new Vector3(way * -1.3f, -2.4f, 1.7f), new Vector3(0.7f, 1.4f, 1f));
                Part(house, "House", shell.Done("gun house"), plain, Vector3.zero, Vector3.zero, Vector3.one);
                Transform barrels = Node("Barrels", Vector3.zero);
                barrels.SetParent(house, false);
                var tubes = new Sculpt();
                for (int e = -1; e <= 1; e += 2)
                    tubes.Tube(new[] { new Vector3(0f, 2.4f, e * 1.3f), new Vector3(0f, 6.4f, e * 1.3f), new Vector3(0f, 6.5f, e * 1.3f), new Vector3(0f, 13.4f, e * 1.3f), new Vector3(0f, 13.5f, e * 1.3f), new Vector3(0f, 14.6f, e * 1.3f) }, new[] { 0.72f, 0.66f, 0.5f, 0.38f, 0.52f, 0.52f }, 10);
                Mesh made = tubes.Done("gun barrels");
                Smooth(made);
                Part(barrels, "Tubes", made, steel, Vector3.zero, Vector3.zero, Vector3.one);
                MeshRenderer flash = Lit(house, new Vector3(0f, 16.5f, -1.6f), 13f, 13f, Color.white, 1f);
                float a = (n % 4 < 2 ? 0.5f : 1.5f) * Mathf.PI + 1.25f * (Hash(n, salt) - 0.5f);
                Item it = Flank(m, a, 15.5f + 8f * Hash(n, salt + 1), (n + 0.5f) * Span / many, 0.9f + 0.25f * Hash(n, salt + 2));
                battery.Add(new Gun { It = it, Barrels = barrels, Flash = flash, Fire = red ? Hask : Concord, Next = 2f * Hash(n, salt + 3) });
            }
        }

        void GunLine()
        {
            Material works = Solid(t => t.Rock * 0.24f, 0.05f, Surface.Plate, 4f);
            Monitors(12, 1200);

            // What they have fired: cases thrown out over the side, singly and by the rack.
            Material brass = Solid(t => new Color(0.56f, 0.4f, 0.2f), 0.1f), soot = Solid(t => t.Rock * 0.16f, 0.04f);
            void Case(Func<Material, Sculpt> of, Vector3 at, Quaternion q, float big)
            {
                Vector3 P(float z) => at + q * new Vector3(0f, 0f, z * big);
                of(brass).Tube(new[] { P(-2f), P(-1.8f), P(-1.78f), P(1.3f), P(1.6f), P(2.2f) }, new[] { 0.66f * big, 0.66f * big, 0.56f * big, 0.54f * big, 0.44f * big, 0.44f * big }, 10);
                of(soot).Tube(new[] { P(2.16f), P(2.24f) }, new[] { 0.38f * big, 0.38f * big }, 10);
            }
            var cases = new Transform[4];
            for (int n = 0; n < cases.Length; n++)
            {
                int kind = n;
                cases[n] = Model("Spent Case", of =>
                {
                    if (kind < 2) { Case(of, Vector3.zero, Quaternion.identity, 1f); return; }
                    for (int i = 0; i < 7; i++) Case(of, 2.4f * new Vector3(Hash(i, 1204 + kind) - 0.5f, Hash(i, 1206 + kind) - 0.5f, Hash(i, 1208 + kind) - 0.5f) * 1.6f, Quaternion.Euler(360f * Hash(i, 1210), 360f * Hash(i, 1212 + kind), 0f), 0.8f);
                    if (kind == 3) for (int i = 0; i < 4; i++) of(works).Beam(new Vector3(i % 2 * 3f - 1.5f, i / 2 * 3f - 1.5f, -3f), new Vector3(i % 2 * 3f - 1.5f, i / 2 * 3f - 1.5f, 3f), 0.24f);
                });
            }
            for (int i = 0; i < 44; i++)
                Adrift(Pick(cases, i), i * 2.4f + 0.4f, 13.6f + 17f * Hash(i, 1214) * Hash(i, 1215), (i + Hash(i, 1216)) * Span / 44f, 0.4f + 0.5f * Hash(i, 1217), new Vector3(Hash(i, 1218), Hash(i, 1219), Hash(i, 1220)) * 360f, (new Vector3(Hash(i, 1221), Hash(i, 1222), Hash(i, 1223)) - Vector3.one * 0.5f) * 70f);
            Specks(80, Shine(t => t.Accent * 1.1f), new Vector3(0.05f, 0.05f, 0.09f), Vector3.zero, 28f, 1.05f, 1224);
        }

        /// <summary>The landmark of the Gun Line: the biggest ship of either fleet, side on, her batteries going one after another.</summary>
        Transform Fort()
        {
            Transform end = Node("Ship of the Line", Vector3.zero);
            Material steel = Ramp(t => t.Background * 0.5f, t => Color.Lerp(t.Background, t.Fog, 0.6f), t => Color.Lerp(t.Fog, t.Rock, 0.4f), t => Color.Lerp(t.Rock, t.Accent, 0.25f) * 0.75f);
            Sculpt hull = new Sculpt(), works = new Sculpt();
            Quaternion q = Quaternion.Euler(-4f, 68f, 5f);
            Flagship(hull, works, new Vector3(0f, -3f, 0f), q, 116f, 1230);
            var sun = new Vector3(0.45f, 0.75f, -0.35f);
            Painted(end, hull.Done("ship of the line"), steel, sun);
            Painted(end, works.Done("ship's works"), steel, sun, 0.1f);
            for (int i = 0; i < 9; i++) salvo.Add(Lit(end, q * new Vector3(9f, i % 2 == 0 ? 1f : 8f, -40f + 9.5f * i) + new Vector3(0f, -3f, -8f), 13f, 9f, Color.white, 1f));
            blaze = Lit(end, new Vector3(4f, -2f, 14f), 150f, 66f, Color.white, 1f);
            return end;
        }

        // ---------------------------------------------------------------- the boom and the Mined Water

        /// <summary>The way in: the net across the way has been drawn aside round a ring of floats, with a barge at each end of it.</summary>
        void Boom()
        {
            Material float0 = Solid(t => Color.Lerp(t.Rock, new Color(0.6f, 0.32f, 0.16f), 0.5f) * 0.5f, 0.07f, Surface.Plate, 4f), wire = Solid(t => t.Rock * 0.24f, 0.06f), plate = Solid(t => t.Rock * 0.44f, 0.06f, Surface.Plate, 6f);
            Portal(Model("Boom Net", of =>
            {
                const int round = 30;
                float Hole(int i) => 16f + 0.8f * Hash(i % round, 1240);
                for (int i = 0; i < round; i++)
                {
                    float a = i * Tunnel.TwoPi / round, b = (i + 1) * Tunnel.TwoPi / round;
                    of(wire).Beam(Around(a, Hole(i) + 0.4f, 0f), Around(b, Hole(i + 1) + 0.4f, 0f), 0.42f);
                    if (i % 3 == 0) of(float0).Lump(Around(a, Hole(i) + 1.9f, 0f), new Vector3(1.5f, 1.5f, 2.3f), Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg), 0f, 10, 7);
                    // The net itself, in rings of mail, hanging slack and torn off in places.
                    for (int k = 0; k < 7; k++)
                    {
                        if (Hash(i * 9 + k, 1241) < 0.05f + 0.07f * k) continue;
                        float r0 = Hole(i) + 1.2f + 3f * k, r1 = r0 + 3f, sag0 = 1.6f * Mathf.Sin(k * 0.7f + i * 0.4f), sag1 = 1.6f * Mathf.Sin((k + 1) * 0.7f + i * 0.4f);
                        of(wire).Beam(Around(a, r0, sag0), Around(b, r1, sag1), 0.14f).Beam(Around(b, r0, sag0), Around(a, r1, sag1), 0.14f);
                        if (k % 2 == 1) of(wire).Beam(Around(a, r0, sag0), Around(b, r0, sag0), 0.2f);
                    }
                }
            }, float0));
            for (int side = -1; side <= 1; side += 2)
            {
                // A gate vessel, end on to the lane, with the winch that hauls it.
                int s = side;
                Transform barge = Model("Gate Vessel", of =>
                {
                    of(plate).Tube(new[] { new Vector3(0f, 0f, -9f), new Vector3(0f, 0f, -7f), new Vector3(0f, 0f, 7f), new Vector3(0f, 0f, 9f) }, new[] { 3.4f, 5f, 5f, 3.2f }, 8, 1.5f);
                    of(plate).Box(new Vector3(s * 2f, 8.4f, -3f), new Vector3(5f, 4f, 5f)).Box(new Vector3(s * 2f, 11.2f, -3f), new Vector3(3.6f, 1.8f, 3.6f));
                    Girders(of(wire), new Vector3(-s * 3f, 6f, 3f), new Vector3(-s * 5f, 21f, 3f), 1.6f, 0.26f, 7);
                    of(wire).Beam(new Vector3(-s * 5f, 21f, 3f), new Vector3(s * 2f, 12f, -3f), 0.16f).Tube(new[] { new Vector3(-3f, 7.6f, 3f), new Vector3(3f, 7.6f, 3f) }, new[] { 1.4f, 1.4f }, 10);
                    for (int k = 0; k < 6; k++) of(wire).Beam(new Vector3(-s * 4.8f, -5f + 2f * k, 9f), new Vector3(-s * 5.6f, -5f + 2f * k, 9f), 0.2f);
                });
                Set(barge, new Vector2(side * 20f, -4f), 0f, Vector3.zero, 1f, true);
            }
        }

        void MinedWater()
        {
            Material shell = Solid(t => t.Rock * 0.36f, 0.05f, Surface.Plate, 3.4f), dark = Solid(t => t.Rock * 0.2f, 0.05f), rust = Solid(t => Color.Lerp(t.Rock, new Color(0.5f, 0.26f, 0.14f), 0.6f) * 0.4f, 0.05f, Surface.Plate, 3f), plain = Solid(t => t.Rock * 0.4f, 0.05f, Surface.Plate, 5f);
            var bed = new Transform[3];
            for (int n = 0; n < bed.Length; n++)
            {
                int salt = 1250 + n * 6, kind = n;
                bed[n] = Model("Moored Mine", of =>
                {
                    // Horns all over it, a belt where the halves are bolted, and its chain down to a sinker, away from the lane.
                    of(kind == 2 ? rust : shell).Lump(Vector3.zero, Vector3.one * 2f, Quaternion.identity, 0f, 16, 11);
                    for (int i = 0; i < 14; i++)
                    {
                        float y = 1f - 2f * (i + 0.5f) / 14f, a = i * 2.4f, r = Mathf.Sqrt(1f - y * y);
                        if (Mathf.Abs(y) < 0.12f) continue;
                        var d = new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r);
                        of(dark).Tube(new[] { d * 1.9f, d * 2.25f, d * 2.26f, d * 2.75f }, new[] { 0.34f, 0.32f, 0.17f, 0.15f }, 7);
                    }
                    for (int i = 0; i < 20; i++) of(dark).Beam(new Vector3(Mathf.Cos(i * 0.314f) * 2.04f, 0f, Mathf.Sin(i * 0.314f) * 2.04f), new Vector3(Mathf.Cos(i * 0.314f + 0.314f) * 2.04f, 0f, Mathf.Sin(i * 0.314f + 0.314f) * 2.04f), 0.3f);
                    float reach = 11f + 5f * Hash(0, salt);
                    Vector3 Down(float u) => new Vector3(1.9f + reach * u, 2.2f * Mathf.Sin(u * 2.6f), 1.4f * Mathf.Sin(u * 4f));
                    for (int i = 0; i < 22; i++) of(dark).Beam(Down(i / 22f), Down((i + 0.8f) / 22f), i % 2 == 0 ? 0.3f : 0.18f);
                    of(rust).Box(Down(1f) + new Vector3(1.2f, 0f, 0f), new Vector3(2.4f, 3f, 3f), Quaternion.Euler(20f, 30f, 12f));
                }, shell, rust);
            }
            Monitors(6, 1264);
            Mesh dot = Look.HaloCard;
            for (int i = 0; i < 26; i++)
            {
                Transform m = Pick(bed, i);
                Item it = Flank(m, i * 2.4f + 0.3f, 13.6f + 14f * Hash(i, 1360) * Hash(i, 1361), (i + 0.7f * Hash(i, 1272)) * Span / 26f, 0.8f + 0.5f * Hash(i, 1273));
                lamps.Add(new Signal { It = it, Late = Hash(i, 1274), R = Part(it.T, "Mine Lamp", dot, Look.Halo(Color.white, 1f), new Vector3(-2f, 0.5f, -2.4f), Vector3.zero, new Vector3(4.6f, 4.6f, 1f)).GetComponent<MeshRenderer>() });
            }

            // Lengths of net adrift, still on their floats.
            var nets = new Transform[2];
            for (int n = 0; n < nets.Length; n++)
            {
                int salt = 1276 + n * 4;
                nets[n] = Model("Net", of =>
                {
                    Vector3 P(int i, int k) => new Vector3(0.5f * k + 1.5f * Mathf.Sin(i * 0.5f + salt) * k / 6f, (k - 3) * 2.6f, (i - 6) * 2.6f + 0.5f * Mathf.Sin(k + i * 0.7f));
                    for (int i = 0; i <= 12; i++)
                        for (int k = 0; k <= 6; k++)
                        {
                            if (Hash(i * 8 + k, salt) < 0.14f + 0.05f * k) continue;
                            if (i < 12) of(dark).Beam(P(i, k), P(i + 1, k), k == 0 ? 0.3f : 0.13f);
                            if (k < 6) of(dark).Beam(P(i, k), P(i, k + 1), 0.13f);
                        }
                    for (int i = 0; i <= 12; i += 3) of(rust).Lump(P(i, 0), new Vector3(1f, 1f, 1.5f), Quaternion.identity, 0f, 9, 6);
                }, rust);
            }
            for (int i = 0; i < 8; i++) Flank(Pick(nets, i), 0.6f + i * 1.7f, 16f + 9f * Hash(i, 1285), (i + 0.3f) * Span / 8f, 1f + 0.3f * Hash(i, 1286));

            // Those that found the mines before.
            string[] kinds = { "ForceBadger", "StriderOx", "CraizanStar", "GalacticLeopard", "VoidWhale" };
            for (int i = 0; i < 7; i++)
            {
                Transform hulk = Vessel(kinds[i % kinds.Length], i * 3 + 1, i % 2 == 0 ? Livery.Red : Livery.Blue, 22f + 10f * Hash(i, 1290), 0f, plain, dark);
                float a = i * 2.4f + 1.4f;
                Set(hulk, new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (20f + 9f * Hash(i, 1291)), (i + 0.8f) * Span / 7f, new Vector3(50f * (Hash(i, 1292) - 0.5f), 360f * Hash(i, 1293), 360f * Hash(i, 1294)));
            }
            Specks(60, Shine(t => Color.Lerp(t.Rock, Color.white, 0.2f) * 0.6f), new Vector3(0.05f, 0.05f, 0.05f), Vector3.zero, 26f, 1f, 1296);
        }

        /// <summary>The landmark of the Mined Water: a siege gun on its island, a barrel as long as a cruiser, firing over everything.</summary>
        Transform SiegeGun()
        {
            Transform end = Node("Siege Gun", Vector3.zero);
            Material steel = Ramp(t => t.Background * 0.6f, t => Color.Lerp(t.Background, t.Fog, 0.7f), t => Color.Lerp(t.Fog, t.Rock, 0.45f), t => Color.Lerp(t.Rock, new Color(0.8f, 0.72f, 0.58f), 0.3f) * 0.74f);
            Sculpt body = new Sculpt(), works = new Sculpt();
            // A drum of a fort in three stages, buttressed, on a raft of old hulls.
            Vector2[] drum = { new Vector2(0f, -34f), new Vector2(10f, -32f), new Vector2(16f, -24f), new Vector2(27f, -21f), new Vector2(27f, -15f), new Vector2(23f, -14f), new Vector2(22f, -6f), new Vector2(17.5f, -5f), new Vector2(17f, 2f), new Vector2(12f, 3f), new Vector2(0f, 3f) };
            body.Lathe(drum, 28, Vector3.zero, Quaternion.identity);
            for (int i = 0; i < 14; i++) { float a = i * Tunnel.TwoPi / 14f; body.Box(new Vector3(Mathf.Cos(a) * 23f, -11f, Mathf.Sin(a) * 23f), new Vector3(3f, 9f, 2.2f), Quaternion.Euler(0f, -a * Mathf.Rad2Deg, 0f)); }
            for (int i = 0; i < 9; i++) works.Lump(new Vector3((i - 4) * 9f, -29f + 1.4f * Mathf.Abs(i - 4), 4f * Mathf.Sin(i * 2f)), new Vector3(7f, 3.4f, 9f), Quaternion.Euler(0f, 40f * Hash(i, 1300), 14f * (Hash(i, 1301) - 0.5f)), 0.16f, 10, 6);
            Quaternion lay = Quaternion.Euler(-31f, 62f, 0f);
            var pin = new Vector3(0f, 9f, 0f);
            Vector3 On(float x, float y, float z) => pin + lay * new Vector3(x, y, z);
            for (int e = -1; e <= 1; e += 2) body.Face(new Vector3(-9f, 2f, 0f) + lay * new Vector3(e * 5f, 0f, 0f), new Vector3(9f, 2f, 0f) + lay * new Vector3(e * 5f, 0f, 0f), On(e * 5f, 3f, 4f), On(e * 5f, 3f, -5f), lay * new Vector3(e, 0f, 0f));
            works.Box(On(0f, 0f, -3f), new Vector3(9f, 8.5f, 16f), lay);
            body.Tube(new[] { On(0f, 0f, -15f), On(0f, 0f, -13f), On(0f, 0f, 8f), On(0f, 0f, 8.2f), On(0f, 0f, 27f), On(0f, 0f, 27.2f), On(0f, 0f, 52f), On(0f, 0f, 52.2f), On(0f, 0f, 57f) }, new[] { 2.8f, 4.2f, 4f, 3.2f, 2.8f, 2.3f, 1.8f, 2.6f, 2.5f }, 14);
            // Trussed along the top, so that it does not droop.
            for (int i = 0; i < 8; i++) works.Beam(On(0f, 3f, 4f + 5f * i), On(0f, 7.4f - 0.5f * i, 6.5f + 5f * i), 0.5f).Beam(On(0f, 7.4f - 0.5f * i, 6.5f + 5f * i), On(0f, 2.8f, 9f + 5f * i), 0.5f).Beam(On(0f, 7.4f - 0.5f * i, 6.5f + 5f * i), On(0f, 6.9f - 0.5f * i, 11.5f + 5f * i), 0.6f);
            Girders(works, new Vector3(-20f, -6f, 0f), new Vector3(-22f, 21f, 0f), 3f, 0.6f, 8);
            Girders(works, new Vector3(-22f, 21f, 0f), new Vector3(-6f, 24f, 0f), 2.4f, 0.5f, 5);
            var sun = new Vector3(-0.5f, 0.75f, -0.4f);
            Mesh rounded = body.Done("siege fort");
            Smooth(0.6f, rounded);
            Painted(end, rounded, steel, sun);
            Painted(end, works.Done("siege works"), steel, sun, 0.12f);
            Vector3 mouth = On(0f, 0f, 61f);
            siege = Lit(end, mouth + Vector3.back * 6f, 44f, 38f, Color.white, 1f);
            siegeSmoke = Lit(end, mouth + new Vector3(4f, 2f, -5f), 16f, 12f, Color.white, 1f);
            return end;
        }

        // ---------------------------------------------------------------- the signal arch and the Quiet

        /// <summary>The way in: a hoop of girder put up between two tenders, every lamp on it lit and none of them blinking.</summary>
        void SignalArch()
        {
            Material truss = Solid(t => t.Rock * 0.5f, 0.1f), dark = Solid(t => t.Rock * 0.24f, 0.05f, Surface.Plate, 5f), lamp = Shine(t => t.Accent * 1.25f);
            Transform arch = Model("Signal Arch", of =>
            {
                const int n = 24;
                Vector3 P(int i, int c) => Around(i * Tunnel.TwoPi / n, c % 3 == 0 ? 16.4f : c % 3 == 1 ? 19.4f : 18f, c % 3 == 2 ? 2f : -1f);
                for (int i = 0; i < n; i++)
                {
                    for (int c = 0; c < 3; c++) of(truss).Beam(P(i, c), P(i + 1, c), 0.36f).Beam(P(i, c), P(i, c + 1), 0.24f).Beam(P(i, c), P(i + 1, c + 1), 0.2f);
                    of(lamp).Lump(Around((i + 0.5f) * Tunnel.TwoPi / n, 16.2f, -1.3f), Vector3.one * 0.34f, Quaternion.identity, 0f, 7, 5);
                    if (i % 4 == 0) of(dark).Box(Around(i * Tunnel.TwoPi / n, 20.6f, 0f), new Vector3(2.4f, 3.4f, 3.4f), Quaternion.Euler(0f, 0f, i * 15f));
                }
                for (int e = -1; e <= 1; e += 2) for (int k = -1; k <= 1; k += 2) Girders(of(truss), new Vector3(e * 19f, k * 5f, 0f), new Vector3(e * 33f, k * 2.4f, 0f), 1.4f, 0.24f, 7);
            });
            for (int i = 0; i < 24; i += 2) Lit(arch, Around((i + 0.5f) * Tunnel.TwoPi / 24f, 16.2f, -1.9f), 3.6f, 3.6f, Truce, 0.5f);
            Portal(arch);
            for (int side = -1; side <= 1; side += 2) Set(Vessel(side < 0 ? "StriderOx" : "ForceBadger", 4, side < 0 ? Livery.Red : Livery.Blue, 34f, 1.6f, dark, truss), new Vector2(side * 38f, 0f), 1f, new Vector3(0f, side < 0 ? 0f : 180f, 0f), 1f, true);
        }

        void Quiet()
        {
            Material plain = Solid(t => t.Rock * 0.5f, 0.06f, Surface.Plate, 5f), works = Solid(t => t.Rock * 0.26f, 0.05f, Surface.Plate, 4f), white = Solid(t => t.Rock * 0.9f, 0.14f), lamp = Shine(t => t.Accent * 1.3f);
            // Both fleets at rest: rows of them over and under the lane, evenly spaced, all level, every one with a white light at her side.
            string[][] line = { new[] { "VoidWhale", "CraizanStar", "StriderOx" }, new[] { "GalacticLeopard", "ForceBadger", "CosmicShark" } };
            for (int i = 0; i < 12; i++)
            {
                int side = i % 2;
                bool over = i / 2 % 2 == 0, big = i % 6 < 2;
                Transform ship = Vessel(line[side][i / 2 % 3], i * 2 + 1, side == 0 ? Livery.Red : Livery.Blue, big ? 44f : 27f, 1.1f, plain, works);
                Item it = Set(ship, new Vector2((side == 0 ? -1f : 1f) * (over ? 15f : 13f), over ? 21f : -20f), (i / 2 + 0.25f * side) * Span / 6f, new Vector3(0f, side == 0 ? 0f : 180f, 0f));
                Lit(it.T, new Vector3(side == 0 ? 3f : -3f, over ? -2.5f : 3f, 0f), 5f, 5f, Truce, 0.55f);
            }

            // Spar buoys, two and two, marking the lane that has been swept.
            Transform buoy = Model("Lane Buoy", of =>
            {
                of(white).Tube(new[] { new Vector3(1.2f, 0f, 0f), new Vector3(1.8f, 0f, 0f), new Vector3(3f, 0f, 0f), new Vector3(3.6f, 0f, 0f) }, new[] { 0.5f, 1.05f, 1.05f, 0.4f }, 12);
                of(works).Tube(new[] { new Vector3(3.5f, 0f, 0f), new Vector3(7f, 0f, 0f), new Vector3(7.8f, 0f, 0f) }, new[] { 0.24f, 0.2f, 0.7f }, 8);
                for (int k = 0; k < 3; k++) { float a = k * Tunnel.TwoPi / 3f; of(works).Beam(new Vector3(1.6f, Mathf.Cos(a) * 0.8f, Mathf.Sin(a) * 0.8f), new Vector3(0.2f, Mathf.Cos(a) * 0.3f, Mathf.Sin(a) * 0.3f), 0.1f); }
                of(lamp).Lump(new Vector3(0f, 0f, 0f), Vector3.one * 0.36f, Quaternion.identity, 0f, 8, 6);
            }, white);
            Lit(buoy, new Vector3(0f, 0f, -0.6f), 4.4f, 4.4f, Truce, 0.6f);
            var one = new[] { buoy };
            for (int i = 0; i < 24; i++) Flank(Pick(one, i), i % 2 * Mathf.PI + 0.1f, 14f, (i / 2 + 0.5f) * Span / 12f);

            // Boats going over from one side to the other.
            Transform boat = Model("Ship's Boat", of =>
            {
                of(white).Tube(new[] { new Vector3(0f, 0f, -2.6f), new Vector3(0f, 0f, -2f), new Vector3(0f, 0f, 1f), new Vector3(0f, 0.2f, 2.6f), new Vector3(0f, 0.3f, 3.2f) }, new[] { 0.8f, 1f, 1f, 0.6f, 0f }, 10, 0.8f);
                of(works).Box(new Vector3(0f, 0.8f, -0.4f), new Vector3(1.3f, 0.7f, 2.4f)).Tube(new[] { new Vector3(0f, 0f, -2.5f), new Vector3(0f, 0f, -3.3f) }, new[] { 0.4f, 0.62f }, 9);
                of(lamp).Box(new Vector3(0f, 0.9f, 0.86f), new Vector3(1f, 0.3f, 0.1f)).Box(new Vector3(0f, 1.3f, -0.6f), new Vector3(0.24f, 0.24f, 0.24f));
            }, white);
            Lit(boat, new Vector3(0f, 1.3f, -0.6f), 4f, 4f, Truce, 0.5f);
            one = new[] { boat };
            for (int i = 0; i < 12; i++)
            {
                float a = (i % 2 == 0 ? 0.5f : 1.5f) * Mathf.PI + 1.7f * (Hash(i, 1330) - 0.5f);
                Set(Pick(one, i), new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (14f + 5f * Hash(i, 1331)), (i + Hash(i, 1332)) * Span / 12f, new Vector3(0f, i % 3 == 0 ? 82f : -98f, 0f), 0.9f);
            }

            // The last of the cases, hardly turning.
            Material brass = Solid(t => Color.Lerp(new Color(0.5f, 0.38f, 0.22f), t.Rock, 0.3f), 0.08f);
            Transform spent = Model("Spent Case", of => of(brass).Tube(new[] { new Vector3(0f, 0f, -2f), new Vector3(0f, 0f, -1.8f), new Vector3(0f, 0f, -1.78f), new Vector3(0f, 0f, 1.3f), new Vector3(0f, 0f, 1.6f), new Vector3(0f, 0f, 2.2f) }, new[] { 0.66f, 0.66f, 0.56f, 0.54f, 0.44f, 0.44f }, 10));
            one = new[] { spent };
            for (int i = 0; i < 16; i++) Adrift(Pick(one, i), i * 2.4f, 14f + 12f * Hash(i, 1340), (i + Hash(i, 1341)) * Span / 16f, 0.5f, new Vector3(Hash(i, 1342), Hash(i, 1343), 0f) * 360f, new Vector3(5f, 3f, 0f));
        }

        /// <summary>The landmark of the Quiet: the two flagships, bow to bow, guns fore and aft, and one lamp between them.</summary>
        Transform BowToBow()
        {
            Transform end = Node("Bow to Bow", Vector3.zero);
            Material red = Ramp(t => t.Background * 0.7f, t => Color.Lerp(t.Background, t.Fog, 0.8f), t => Color.Lerp(t.Fog, new Color(0.42f, 0.27f, 0.27f), 0.55f), t => new Color(0.56f, 0.44f, 0.44f));
            Material blue = Ramp(t => t.Background * 0.7f, t => Color.Lerp(t.Background, t.Fog, 0.8f), t => Color.Lerp(t.Fog, new Color(0.25f, 0.34f, 0.5f), 0.55f), t => new Color(0.44f, 0.52f, 0.66f));
            var sun = new Vector3(0f, 0.85f, -0.3f);
            for (int e = -1; e <= 1; e += 2)
            {
                Sculpt hull = new Sculpt(), works = new Sculpt();
                Flagship(hull, works, new Vector3(e * 38f, 0f, 6f), Quaternion.Euler(0f, -e * 82f, 0f), 68f, 1350 + e);
                Painted(end, hull.Done("flagship"), e < 0 ? red : blue, sun);
                Painted(end, works.Done("flagship's works"), e < 0 ? red : blue, sun, 0.1f);
            }
            between = Lit(end, new Vector3(0f, 1f, -6f), 12f, 12f, Color.white, 1f);
            dawn = Lit(end, new Vector3(0f, -10f, 20f), 190f, 52f, Color.white, 1f);
            return end;
        }
    }
}
