using System;
using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Stage 90, RELAY FALLING (RSG-T220): down to the lip beside Outer Relay as she comes apart. Masts, slices of dish, a deck with its railings, a
    /// pressure bulkhead with its door standing open and whole banks of radiators go by; her last boats get away; and the flagship has her by the rim.
    /// </summary>
    public static class RelayFallingLevel
    {
        public static LevelDef Make()
        {
            LevelDef l = StageKit.Open(90);
            // Her pieces: seconds after the last; which (M a mast across the middle, D a slice of dish, G a gallery with its railings, P a bulkhead
            // with its door open, S a bank of radiators right round, that you shoot through); how far round from you it stands; its turn, degrees a second.
            HazardStep Pieces(params (float after, char kind, float round, float turn)[] list) => new HazardStep().Add(0.1f, g => StationPieces.Create(g, list));

            l.Add(new WaveStep(new WaveSpec { Pattern = "4Q4Q4Q4Q4Q4Q", Also = "ShieldBearer", Streams = 2, SpinTurns = 1.3f, EnterTime = 2.7f, FormationSpin = 0.28f, DiveEvery = 2f, FireEvery = 2.3f, ShotSpeed = 17f, TimeLimit = 16f }));
            l.Add(new BannerStep("", "She's coming apart - masts and dish plates on the ring", 2.2f));
            l.Add(Pieces((0f, 'M', 60f, 16f), (2.3f, 'D', 0f, 10f), (2.4f, 'M', -40f, -20f), (2.2f, 'G', 0f, 7f), (2.4f, 'D', 150f, -12f)));
            l.Add(new WaveStep(new WaveSpec { Pattern = "24T24T24T24T", Also = "BomberWing NetCaster", Streams = 3, SpinTurns = -1.4f, EnterTime = 2.6f, FormationSpin = 0.3f, DiveEvery = 1.8f, FireEvery = 2.1f, ShotSpeed = 17.5f, TimeLimit = 18f }));
            l.Add(new SceneStep(LastBoats.Create, 1.5f));
            l.Add(new BannerStep("", "Her last boats are away - radiators ahead, shoot through", 2.2f));
            l.Add(Pieces((0f, 'S', 0f, 0f), (2.7f, 'P', 60f, 8f), (2.6f, 'G', 0f, -9f), (2.4f, 'S', 0f, 0f)));
            StageKit.Breather(l, "Along her lit side - free points", 1.7f);
            l.Add(new BannerStep("", "The last of her arms - stay close", 1.9f));
            l.Add(Pieces((0.3f, 'P', -70f, -8f), (2.3f, 'M', 90f, 24f), (2f, 'D', 0f, 14f), (2.2f, 'S', 0f, 0f), (2.3f, 'G', 180f, 10f), (2.1f, 'M', 0f, -26f), (2.3f, 'P', 50f, 10f)));
            l.Add(new WaveStep(new WaveSpec { Pattern = "Q4N4Q4N4Q4N4Q4N4", Also = "PackLeader Mortar", Streams = 4, SpinTurns = 1.6f, TwoRings = true, EnterTime = 2.6f, FormationSpin = 0.34f, DiveEvery = 1.7f, FireEvery = 1.9f, ShotSpeed = 18f, TimeLimit = 21f }));
            StageKit.BossFight(l, 90, "The Cordon flagship has the relay - shoot only when she is clear");
            return l;
        }
    }

    /// <summary>Pieces of Outer Relay loose in the lane, each turning about it as it comes.</summary>
    public sealed class StationPieces : Reach
    {
        const float Mast = 0.8f, Yards = 7f, YardHalf = 2.1f, DishFrom = 3.7f, DishHalf = 1.2f, Deck = 4.3f, DeckWide = 10f, Wall = 4.3f, Door = 0.62f, Half = 1.5f;
        const int Panels = 6;
        static readonly Color Shell = new Color(0.52f, 0.54f, 0.62f), Dull = new Color(0.23f, 0.23f, 0.29f), Trim = new Color(0.4f, 0.24f, 0.15f), Dark = new Color(0.1f, 0.1f, 0.14f), Warm = new Color(1f, 0.74f, 0.42f), Cyan = new Color(0.3f, 1f, 0.95f);

        public static StationPieces Create(Game g, (float after, char kind, float round, float turn)[] list)
        {
            var c = Begin<StationPieces>(g, "Station Pieces");
            foreach ((float after, char kind, float round, float turn) in list) c.Add(after, kind, g.Player.Angle + round * Mathf.Deg2Rad).Swing = turn * Mathf.Deg2Rad;
            return c;
        }

        protected override float Deep => Half;

        static float Lies(Row r, float t) => r.At - r.Swing * t;

        protected override bool Solid(Row r, Vector2 p, float hull, float t)
        {
            // Asked where to fly, it allows for the whole wing.
            if (hull > 0.6f) hull += 0.6f;
            Vector2 q = Forge.Turn(-Lies(r, t) * Mathf.Rad2Deg) * p;
            float far = q.magnitude, a = Mathf.Abs(Mathf.Atan2(q.y, q.x)), wing = hull / Mathf.Max(1f, far);
            switch (r.Kind)
            {
                case 'M': return Mathf.Abs(q.y) < Mast + hull || Mathf.Abs(Mathf.Abs(q.x) - Yards) < 0.3f + hull && Mathf.Abs(q.y) < YardHalf + hull;
                case 'D': return far > DishFrom - hull && a < DishHalf + wing;
                case 'G': return q.y > Deck - hull && Mathf.Abs(q.x) < DeckWide + hull;
                case 'P': return far > Wall - hull && a > Door - wing;
                default: return false;          // radiators: only what is still standing, and Reach knows that
            }
        }

        protected override void Pose(Row r, float t, float dt) { if (r.Kind != 'S') r.T.localRotation = Forge.Turn(Lies(r, t) * Mathf.Rad2Deg); }

        static Material Plate(Color c, float tile) => Skins.Of(Surface.Plate, c, tile, 0.1f);

        protected override void Build(Row r)
        {
            switch (r.Kind)
            {
                case 'M': BuildMast(r.T); break;
                case 'D': BuildDish(r.T); break;
                case 'G': BuildGallery(r.T); break;
                case 'P': BuildBulkhead(r.T); break;
                default: BuildRadiators(r); break;
            }
        }

        /// <summary>A whole mast through the middle of the lane, end over end, with its yards and the lamps still burning on them.</summary>
        static void BuildMast(Transform t)
        {
            Act01A.Weld(t, "station mast", Plate(Dull * 1.3f, 5f), s =>
            {
                s.Truss(new Vector2(-14f, 0f), new Vector2(14f, 0f), 0f, 1.3f, 1.3f, 0.2f, 16);
                for (int e = -1; e <= 1; e += 2) for (int k = -1; k <= 1; k += 2) s.Rod(new Vector3(e * 13.8f, k * 0.6f, 0f), new Vector3(e * 15.2f, k * 0.3f, 0.7f * k), 0.1f, 5);
            });
            Act01A.Weld(t, "station mast core", Plate(Shell, 6f), s =>
            {
                s.Rod(new Vector3(-13.6f, 0f, 0f), new Vector3(13.6f, 0f, 0f), 0.3f, 10);
                for (int k = -2; k <= 2; k++) s.Box(new Vector3(k * 3.4f, 0f, 0f), new Vector3(0.5f, 1.5f, 1.5f));
                for (int e = -1; e <= 1; e += 2)
                {
                    s.Beam(new Vector3(e * Yards, -YardHalf, 0f), new Vector3(e * Yards, YardHalf, 0f), 0.34f);
                    for (int k = -1; k <= 1; k += 2) s.Rod(new Vector3(e * Yards, k * (YardHalf - 0.1f), -1f), new Vector3(e * Yards, k * (YardHalf - 0.1f), 1f), 0.07f, 5);
                }
            });
            Act01A.Weld(t, "station mast lamps", Look.Glow(Cyan, 1.8f), s => { for (int e = -1; e <= 1; e += 2) for (int k = -1; k <= 1; k += 2) s.Box(new Vector3(e * Yards, k * (YardHalf - 0.16f), -0.24f), new Vector3(0.22f, 0.22f, 0.14f)); });
        }

        /// <summary>A slice of the big dish: petals on their ribs, a torn edge each side, and a stump of the arm that carried it.</summary>
        static void BuildDish(Transform t)
        {
            const int petals = 7;
            Vector3 On(float a, float r) => Forge.Polar(a, r, 1.1f - 0.0145f * r * r);
            float At(int k) => Mathf.Lerp(-DishHalf, DishHalf, k / (float)petals);
            Act01A.Weld(t, "station dish skin", Plate(Shell, 8f), s =>
            {
                for (int k = 0; k < petals; k++)
                {
                    float a = At(k) + 0.015f, b = At(k + 1) - 0.015f, end = 13f - 2f * Forms.Hash(k, 61);
                    for (int n = 0; n < 5; n++) { float u = Mathf.Lerp(DishFrom + 0.2f, end, n / 5f), v = Mathf.Lerp(DishFrom + 0.2f, end, (n + 1f) / 5f); s.Sheet(On(a, u), On(b, u), On(b, v), On(a, v)); }
                }
            });
            Act01A.Weld(t, "station dish ribs", Plate(Dull * 1.3f, 5f), s =>
            {
                for (int k = 0; k <= petals; k++)
                {
                    float a = Mathf.Clamp(At(k), -DishHalf + 0.03f, DishHalf - 0.03f);
                    for (int n = 0; n < 4; n++) s.Beam(On(a, DishFrom + 0.2f + 2.3f * n) + Vector3.forward * 0.16f, On(a, DishFrom + 2.5f + 2.3f * n) + Vector3.forward * 0.16f, 0.24f);
                    if (k < petals) foreach (float r in new[] { DishFrom + 0.3f, 7f, 10.4f }) s.Beam(On(At(k), r) + Vector3.forward * 0.2f, On(At(k + 1), r) + Vector3.forward * 0.2f, 0.18f);
                }
                s.Beam(On(0f, 6f), On(0f, 10f) + Vector3.forward * 0.5f, 0.5f);
            });
        }

        /// <summary>A length of the gallery the crew walked: deck, two courses of railing along the near edge, and the lit rooms behind.</summary>
        static void BuildGallery(Transform t)
        {
            const float y = Deck + 1f;
            Act01A.Weld(t, "station gallery", Plate(Shell, 9f), s =>
            {
                s.Box(new Vector3(0f, y + 0.2f, 0f), new Vector3(DeckWide * 2f - 0.3f, 0.36f, Half * 2f - 0.1f));
                for (int k = 0; k < 6; k++) s.Box(new Vector3((k - 2.5f) * 3.2f, y + 3.4f, 0.2f), new Vector3(3.05f, 6f, Half * 1.6f - 0.16f * (k % 2)));
                for (int k = 0; k < 5; k++) s.Box(new Vector3((k - 2f) * 3.2f, y + 3.4f, 0f), new Vector3(0.36f, 6.3f, Half * 1.9f));
            });
            Act01A.Weld(t, "station gallery works", Plate(Dull * 1.4f, 5f), s =>
            {
                foreach (float z in new[] { -Half + 0.2f, Half - 0.2f })
                {
                    for (int n = 0; n < 2; n++) s.Rod(new Vector3(-DeckWide + 0.3f, y - 0.4f - 0.45f * n, z), new Vector3(DeckWide - 0.3f, y - 0.4f - 0.45f * n, z), 0.07f, 6);
                    for (int k = 0; k < 13; k++) s.Rod(new Vector3((k - 6f) * 1.6f, y, z), new Vector3((k - 6f) * 1.6f, y - 0.9f, z), 0.055f, 5);
                }
                for (int k = 0; k < 9; k++) s.Beam(new Vector3((k - 4f) * 2.4f, y - 0.06f, -1.3f), new Vector3((k - 4f) * 2.4f, y - 0.06f, 1.3f), 0.2f);
                // Frames and conduit out of the torn ends.
                for (int e = -1; e <= 1; e += 2) for (int k = 0; k < 4; k++) s.Rod(new Vector3(e * 9.4f, y + 0.8f + 1.4f * k, 0.3f), new Vector3(e * 10.2f, y + 0.6f + 1.5f * k, 0.5f - 0.4f * k), 0.09f, 5);
            });
            Act01A.Weld(t, "station gallery windows", Look.Glow(Warm, 1.35f), s =>
            {
                for (int k = 0; k < 6; k++) for (int n = 0; n < 2; n++) if ((k * 3 + n) % 4 != 1) s.Box(new Vector3((k - 2.5f) * 3.2f, y + 1.9f + 2.4f * n, -Half * 0.8f + 0.18f), new Vector3(1.7f, 0.8f, 0.1f));
            });
        }

        /// <summary>A pressure bulkhead, whole but for its door, which stands open on the dark: that is the way through.</summary>
        static void BuildBulkhead(Transform t)
        {
            const int n = 28;
            float A(int k) => Mathf.Lerp(Door, Tunnel.TwoPi - Door, k / (float)n);
            Act01A.Weld(t, "station bulkhead", Plate(Shell * 0.9f, 9f), s =>
            {
                for (int k = 0; k < n; k++)
                    for (int m = 0; m < 3; m++)
                    {
                        float u = Wall + 0.1f + 3f * m, v = u + 2.94f, z = -0.1f * (m % 2);
                        s.Sheet(Forge.Polar(A(k), u, z), Forge.Polar(A(k + 1), u, z), Forge.Polar(A(k + 1), v, z), Forge.Polar(A(k), v, z));
                    }
            });
            Act01A.Weld(t, "station bulkhead frames", Plate(Dull * 1.35f, 5f), s =>
            {
                foreach (float r in new[] { Wall + 0.25f, 7.3f, 10.3f, 13.1f }) for (int k = 0; k < n; k++) s.Beam(Forge.Polar(A(k), r, 0f), Forge.Polar(A(k + 1), r, 0f), r < 5f ? 0.42f : 0.3f);
                for (int k = 2; k < n - 1; k += 3) s.Beam(Forge.Polar(A(k), Wall + 0.3f, -0.2f), Forge.Polar(A(k), 13.2f, -0.2f), 0.34f);
            });
            // The frame of the doorway, its dogs, and the door swung right back against the plate.
            Act01A.Weld(t, "station doorway", Plate(Trim * 1.3f, 5f), s =>
            {
                for (int e = -1; e <= 1; e += 2)
                {
                    s.Beam(Forge.Polar(e * (Door + 0.05f), Wall + 0.1f, -0.25f), Forge.Polar(e * (Door + 0.05f), 13.2f, -0.25f), 0.5f);
                    for (int k = 0; k < 4; k++) s.Box(Forge.Polar(e * (Door + 0.12f), 5.6f + 1.9f * k, -0.45f), new Vector3(0.4f, 0.8f, 0.3f), Forge.Turn(e * Door * Mathf.Rad2Deg));
                }
            });
            Act01A.Weld(t, "station door", Plate(Shell * 1.1f, 6f), s =>
            {
                Vector3 c = Forge.Polar(Door + 0.62f, 8.2f, -0.7f);
                s.Lathe(new[] { new Vector2(0f, -0.2f), new Vector2(2.1f, -0.16f), new Vector2(2.5f, 0.04f), new Vector2(2.5f, 0.3f), new Vector2(0f, 0.34f) }, 24, c, Quaternion.Euler(90f, 0f, 0f));
                for (int k = 0; k < 3; k++) s.Beam(c + Forge.Polar(k * Tunnel.TwoPi / 3f, 0.2f, -0.4f), c + Forge.Polar(k * Tunnel.TwoPi / 3f, 1.9f, -0.3f), 0.24f);
            });
            Act01A.Weld(t, "station doorway lamps", Look.Glow(Warm, 1.8f), s => { for (int e = -1; e <= 1; e += 2) for (int k = 0; k < 4; k++) s.Box(Forge.Polar(e * (Door + 0.05f), 4.9f + 1.9f * k, -0.52f), new Vector3(0.7f, 0.14f, 0.08f), Forge.Turn(e * Door * Mathf.Rad2Deg)); });
        }

        /// <summary>A bank of radiators right round the lane, still pinned to one hoop: every one of them breaks.</summary>
        void BuildRadiators(Row r)
        {
            const float half = Mathf.PI / Panels;
            for (int i = 0; i < Panels; i++)
            {
                float a = i * half * 2f;
                // Reach finds where one broke from its unturned node.
                Transform whole = Smith.Node(r.T, "Radiator"), p = Smith.Node(whole, "Panel");
                p.localRotation = Forge.Turn((r.At + a) * Mathf.Rad2Deg);
                r.Plugs.Add(new Plug { At = Tunnel.Wrap(r.At + a), Half = half, Hp = 8, T = whole, Dust = Warm });
                Act01A.Weld(p, "station radiator", Plate(Trim, 6f), s =>
                {
                    const float edge = half * 0.94f;
                    for (int k = 0; k < 6; k++)
                    {
                        float u = Mathf.Lerp(-edge, edge, k / 6f), v = Mathf.Lerp(-edge, edge, (k + 1f) / 6f);
                        s.Sheet(Forge.Polar(u, 5f), Forge.Polar(v, 5f), Forge.Polar(v, 11f), Forge.Polar(u, 11f));
                    }
                });
                Act01A.Weld(p, "station radiator fins", Plate(Dull * 1.3f, 5f), s =>
                {
                    const float edge = half * 0.94f;
                    for (int m = 0; m < 9; m++) for (int k = 0; k < 4; k++) s.Beam(Forge.Polar(Mathf.Lerp(-edge, edge, k / 4f), 5.1f + 0.72f * m, -0.16f), Forge.Polar(Mathf.Lerp(-edge, edge, (k + 1f) / 4f), 5.1f + 0.72f * m, -0.16f), m % 4 == 0 ? 0.26f : 0.12f);
                    for (int e = -1; e <= 1; e += 2) s.Beam(Forge.Polar(e * edge, 5f), Forge.Polar(e * edge, 11f), 0.22f);
                });
                // Cracks with the last of the heat in them, which is what says it will break.
                Act01A.Weld(p, "station radiator cracks", Look.Glow(new Color(1f, 0.42f, 0.14f), 1.9f), s =>
                {
                    for (int k = 0; k < 5; k++)
                    {
                        Vector3 at = Forge.Polar(0f, 8f, -0.24f);
                        float way = k * 1.26f;
                        for (int n = 0; n < 3; n++) { Vector3 to = at + Forge.Polar(way + 0.7f * (n % 2 * 2 - 1), 0.8f); s.Beam(at, to, 0.09f - 0.02f * n); at = to; }
                    }
                });
            }
        }
    }

    /// <summary>
    /// The stage's set piece: the last of Outer Relay's lifeboats. They come up out of the dark below in a line, lamps on, cross ahead of you well
    /// up the tunnel and climb away, with one more a long way behind them.
    /// </summary>
    public sealed class LastBoats : StageScene
    {
        const int Count = 6;
        const float Lasts = 11f;
        readonly Transform[] boats = new Transform[Count];

        public static void Create(Game g)
        {
            var b = Begin<LastBoats>(g, "Last Boats");
            b.Build();
            b.Step(0f);
        }

        void Build()
        {
            Material hull = Skins.Of(Surface.Plate, new Color(0.7f, 0.42f, 0.2f), 5f, 0.14f), pale = Skins.Of(Surface.Plate, new Color(0.6f, 0.62f, 0.68f), 5f, 0.12f);
            for (int i = 0; i < Count; i++)
            {
                Transform t = boats[i] = Smith.Node(transform, "Lifeboat");
                Smith.Bit(t, "Hull", Foundry.Hull("lifeboat hull", Smith.Rib(-2.1f, 1.2f, 1.1f, 0.3f), Smith.Rib(-1.6f, 1.9f, 1.6f, 0.45f), Smith.Rib(0.8f, 1.9f, 1.6f, 0.45f), Smith.Rib(2f, 1.1f, 0.9f, 0.3f, -0.1f), Smith.Rib(2.4f, 0.4f, 0.3f, 0.1f, -0.2f)), hull);
                Smith.Bit(t, "Belt", Foundry.Hull("lifeboat belt", Smith.Rib(-1.4f, 2.1f, 0.34f, 0.1f), Smith.Rib(0.8f, 2.1f, 0.34f, 0.1f), Smith.Rib(1.9f, 1.3f, 0.24f, 0.08f)), pale);
                Smith.Bit(t, "Hatch", Foundry.Lathe("lifeboat hatch", 14, new Vector2(-0.2f, 0.5f), new Vector2(0.1f, 0.46f), new Vector2(0.2f, 0.3f), new Vector2(0.2f, 0f)), pale, new Vector3(0f, 0.8f, -0.4f), new Vector3(-90f, 0f, 0f));
                for (int e = -1; e <= 1; e += 2)
                {
                    Smith.Bit(t, "Skid", Foundry.Rod("lifeboat skid", 6, 0.08f, 0.08f, new Vector3(0f, -0.95f, -1.7f), new Vector3(0f, -1.05f, 0f), new Vector3(0f, -0.95f, 1.6f)), pale, new Vector3(e * 0.6f, 0f, 0f));
                    for (int k = 0; k < 3; k++) Smith.Bit(t, "Port", MeshKit.Box(new Vector3(0.06f, 0.26f, 0.4f)), Look.Glow(new Color(1f, 0.8f, 0.5f), 1.7f), new Vector3(e * 0.96f, 0.36f, -1f + 0.8f * k));
                }
                Exhaust.Make(t, 0.36f, 2.6f, new Color(0.5f, 0.85f, 1f), new Vector3(0f, 0f, -2.1f), Quaternion.identity);
            }
        }

        /// <summary>Where the i-th of them is at a time: up from low on the left, across, and off high on the right. All of it is far outside or far beyond the ring.</summary>
        static Vector3 Course(int i, float t)
        {
            float u = (t - (i < Count - 1 ? 0.55f * i : 4.4f)) / 5.6f;
            float side = i % 2 == 0 ? 0f : 3f;
            return new Vector3(Mathf.LerpUnclamped(-52f, 44f, u) + side, -58f + 74f * u + 34f * u * u, 62f + 26f * u + side);
        }

        protected override void Step(float dt)
        {
            for (int i = 0; i < Count; i++)
            {
                Vector3 at = Course(i, Age);
                boats[i].localPosition = at;
                boats[i].localRotation = Quaternion.LookRotation(Course(i, Age + 0.05f) - at, Vector3.up) * Quaternion.Euler(0f, 0f, -14f);
            }
            if (Age > Lasts) Destroy(gameObject);
        }
    }
}
