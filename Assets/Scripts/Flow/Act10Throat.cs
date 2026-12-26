using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Stage 97, THE THROAT (RSG-T208). The walls of the gorge reach right across the lane here in pairs of faces that grind shut as you come,
    /// white-hot where they rub, and leave one slot from side to side. Every slot is turned against the last. Later a boulder is jammed in one
    /// end of it; at the end they come close together, always turning to the left, and narrower.
    /// </summary>
    static class TheThroat
    {
        static float Me(Game g) => g.Player.Angle;

        public static LevelDef Level()
        {
            LevelDef l = StageKit.Open(97);
            float line = 0f;        // which way the last slot lay; the next is turned from it
            Hazard Slot(Game g, float at, float room = 0.5f, float turn = 0.12f, bool jam = false) => GrindingFaces.Create(g.HazardRoot, at, room, 34f, turn, jam);

            l.Add(new WaveStep(new WaveSpec { Pattern = "MMVMMVMMVMM", Also = "Burrower", Streams = 2, SpinTurns = 1.2f, EnterTime = 2.7f, FormationSpin = 0.3f, DiveEvery = 2.1f, FireEvery = 2.7f, ShotSpeed = 16f, TimeLimit = 16f }));
            l.Add(new BannerStep("", "The walls are closing. Take either end of the slot.", 1.9f));
            l.Add(new HazardStep()
                .Add(0.2f, g => Slot(g, line = Me(g) + 0.7f, 0.56f))
                .Add(2.3f, g => Slot(g, line += 0.8f, 0.54f))
                .Add(2.1f, g => Slot(g, line += 0.8f, 0.52f))
                .Add(2f, g => Slot(g, line -= 0.9f, 0.52f, -0.12f)));
            l.Add(new TogetherStep(
                new HazardStep()
                    .Add(1.2f, g => Slot(g, line = Me(g) - 0.7f, 0.54f, -0.15f))
                    .Add(3.2f, g => Slot(g, line -= 0.8f, 0.54f, -0.15f))
                    .Add(3.2f, g => Slot(g, line += 0.9f, 0.54f, 0.15f)),
                new WaveStep(new WaveSpec { Pattern = "VMMVMMVMMVMM", Also = "Splitter WallCrawler", Streams = 3, SpinTurns = -1.5f, FormationSpin = -0.35f, DiveEvery = 1.8f, FireEvery = 2.4f, ShotSpeed = 17f, TimeLimit = 18f })));
            // A boulder jammed in one end. The open end is never more than a quarter of the ring from the last one.
            l.Add(new BannerStep("", "One end is blocked", 1.5f));
            l.Add(new HazardStep()
                .Add(0.2f, g => Slot(g, line = Me(g) + 0.9f, 0.54f, 0.12f, true))
                .Add(2.1f, g => Slot(g, line += 1.1f, 0.53f, 0.15f, true))
                .Add(2f, g => Slot(g, line += 1.1f, 0.52f, 0.15f, true))
                .Add(2f, g => Slot(g, line -= 1.2f, 0.52f, -0.15f, true))
                .Add(1.9f, g => Slot(g, line -= 1.2f, 0.51f, -0.15f, true)));
            // The moment: nothing in the lane but what is at the end of it.
            l.Add(new SceneStep(g => { AudioHub.I.Play(Sfx.WallPass, 0.8f, 0.45f); Juice.I.Shake(0.35f); }, 2.6f));
            StageKit.Breather(l, "The gorge opens", 1.9f);
            l.Add(new WaveStep(new WaveSpec { Pattern = "VMBVMVMBVMVMBVM", Also = "Charger Ambusher Ambusher", Streams = 4, SpinTurns = 1.8f, TwoRings = true, FormationSpin = 0.4f, DiveEvery = 1.5f, FireEvery = 2f, ShotSpeed = 18f, FireWhileEntering = true, TimeLimit = 22f }));
            // It tightens to the left.
            l.Add(new HazardStep()
                .Add(0.2f, g => Slot(g, line = Me(g) + 0.5f, 0.54f, 0.25f))
                .Add(1.6f, g => Slot(g, line += 0.6f, 0.52f, 0.25f))
                .Add(1.55f, g => Slot(g, line += 0.65f, 0.5f, 0.28f))
                .Add(1.5f, g => Slot(g, line += 0.7f, 0.49f, 0.3f, true))
                .Add(1.5f, g => Slot(g, line += 0.7f, 0.48f, 0.3f, true))
                .Add(1.45f, g => Slot(g, line += 0.75f, 0.47f, 0.32f, true)));
            StageKit.BossFight(l, 97, "One hull. It has no end.");
            return l;
        }
    }

    /// <summary>
    /// Two faces of the gorge that all but meet across the lane (RSG-T208). They are beds of rock as wide as the gorge, rooted in its walls; they
    /// slide in on each other as they come, white along the edges that rub, and are still by the time they are level with you. What is left is a
    /// slot straight across, with a way through at each end of it, or at one when a boulder is jammed in the other. All of it is solid.
    /// Sizes are in ring radii.
    /// </summary>
    public sealed class GrindingFaces : Fixture
    {
        const float Wide = 2.9f, Jam = 0.62f, Slack = 0.03f;
        const int Across = 30;
        static readonly List<GrindingFaces> flying = new List<GrindingFaces>();
        float at, room, spin, spark;
        bool jammed, shut;
        Transform model;
        readonly Transform[] faces = new Transform[2];

        /// <summary>at: the angle of an open end; room: half the slot's width once shut; jam: a boulder in the other end.</summary>
        public static GrindingFaces Create(Transform parent, float at, float room, float speed, float spin, bool jam)
        {
            var go = new GameObject("Grinding Faces");
            go.transform.SetParent(parent, false);
            var o = go.AddComponent<GrindingFaces>();
            o.at = Tunnel.Wrap(at); o.room = room; o.spin = spin; o.jammed = jam;
            o.model = new GameObject("Rock").transform;
            o.model.SetParent(go.transform, false);
            Color rock = Place.Tint(Kin.Rock), accent = Railscape.I != null ? Railscape.I.CurrentTheme.Accent : new Color(1f, 0.75f, 0.3f);
            Material bed = Skins.Grown(Surface.Rock, rock * 1.05f, 1.4f, 0.08f), scorched = Skins.Grown(Surface.Molten, rock * 0.8f, 1.1f, 0.15f, new Color(1.7f, 0.5f, 0.1f));
            Material hot = Look.Glow(Color.Lerp(accent, Color.white, 0.5f), 1.7f), ember = Look.Glow(new Color(1f, 0.36f, 0.08f), 1.3f);
            int seed = flying.Count % 3;
            for (int i = 0; i < 2; i++)
            {
                int kind = (seed + i) % 4;
                Transform t = o.faces[i] = new GameObject("Face").transform;
                t.SetParent(o.model, false);
                t.localRotation = Quaternion.Euler(0f, 0f, i * 180f);
                MeshKit.Child(t, "Beds", MeshKit.Keep("throat beds " + kind, () => Beds(kind)), bed, Vector3.zero, Vector3.zero);
                MeshKit.Child(t, "Scorched edge", MeshKit.Keep("throat scorch " + kind, () => Scorch(kind)), scorched, Vector3.zero, Vector3.zero);
                MeshKit.Child(t, "Hot edge", MeshKit.Keep("throat edge " + kind, () => Edge(kind)), hot, Vector3.zero, Vector3.zero);
                MeshKit.Child(t, "Cracks", MeshKit.Keep("throat cracks " + kind, () => Cracks(kind)), ember, Vector3.zero, Vector3.zero);
            }
            if (jam)
            {
                MeshKit.Child(o.model, "Boulder", MeshKit.Keep("throat boulder", Boulder), bed, Vector3.zero, Vector3.zero);
                MeshKit.Child(o.model, "Boulder cracks", MeshKit.Keep("throat boulder cracks", Split), ember, Vector3.zero, Vector3.zero);
            }
            o.Join(speed);
            o.Turn();
            flying.Add(o);
            return o;
        }

        void OnDestroy() => flying.Remove(this);

        // ---------------------------------------------------------------- the rock: a face lies along x, its edge at y = 0 or a little back from it, and goes up from there

        static float X(int i) => Mathf.Lerp(-Wide, Wide, i / (float)Across);
        /// <summary>How far back from the slot the broken edge stands here: never into it.</summary>
        static float Broken(int i, int kind) => 0.015f + 0.1f * Forms.Hash(i, kind + 3) * Forms.Hash(i / 3, kind + 11);
        /// <summary>How far the front of the rock stands toward you: steps from bed to bed.</summary>
        static float Front(int i, int row, int kind) => -0.2f - 0.07f * row + 0.13f * (Forms.Hash(i / 4 + row * 5, kind + 21) - 0.5f) + 0.05f * (Forms.Hash(i, row + kind + 31) - 0.5f);

        static Mesh Beds(int kind)
        {
            var rings = new List<Vector3[]>();
            for (int i = 0; i <= Across; i++)
            {
                float x = X(i), e = Broken(i, kind), top = 1f + Mathf.Sqrt(Mathf.Max(0.05f, Wide * Wide - x * x)) * (0.72f + 0.12f * Forms.Hash(i / 2, kind + 41));
                float end = Mathf.Min(i, Across - i) < 2 ? 0.45f : 1f;
                float Row(int k) => e + (top - e) * new[] { 0.03f, 0.13f, 0.14f, 0.33f, 0.345f, 0.6f, 0.615f, 0.86f }[k];
                // From the edge up the front, bed by bed, over the top, and down the back.
                rings.Add(new[]
                {
                    new Vector3(x, e, -0.09f * end),
                    new Vector3(x, Row(0), Front(i, 0, kind) * end), new Vector3(x, Row(1), Front(i, 0, kind) * end),
                    new Vector3(x, Row(2), Front(i, 1, kind) * end), new Vector3(x, Row(3), Front(i, 1, kind) * end),
                    new Vector3(x, Row(4), Front(i, 2, kind) * end), new Vector3(x, Row(5), Front(i, 2, kind) * end),
                    new Vector3(x, Row(6), Front(i, 3, kind) * end), new Vector3(x, Row(7), Front(i, 3, kind) * end),
                    new Vector3(x, top, -0.12f * end), new Vector3(x, top, 0.22f * end),
                    new Vector3(x, (top + e) * 0.5f, (0.34f + 0.1f * Forms.Hash(i, kind + 51)) * end),
                    new Vector3(x, e + 0.06f, 0.22f * end), new Vector3(x, e, 0.08f * end)
                });
            }
            Sculpt s = Forms.Loft(new Sculpt(), rings);
            // Blocks half torn out of the beds, up where the wall takes over.
            for (int i = 0; i < 9; i++)
            {
                float x = Mathf.Lerp(-2.2f, 2.2f, i / 8f), y = 0.75f + 1.1f * Forms.Hash(i, kind + 61), z = 0.14f + 0.16f * Forms.Hash(i, kind + 62);
                s.Box(new Vector3(x, y, -0.36f), new Vector3(z * 2.2f, z, z * 1.3f), Quaternion.Euler(20f * Forms.Hash(i, 63), 40f * (Forms.Hash(i, kind + 64) - 0.5f), 30f * (Forms.Hash(i, kind + 65) - 0.5f)));
            }
            return s.Done("throat beds");
        }

        /// <summary>The band along the edge that has been ground until it runs.</summary>
        static Mesh Scorch(int kind)
        {
            var rings = new List<Vector3[]>();
            for (int i = 0; i <= Across; i++)
            {
                float x = X(i), e = Broken(i, kind) + 0.004f, up = 0.12f + 0.12f * Forms.Hash(i, kind + 71), z = Front(i, 0, kind) - 0.012f;
                if (Mathf.Min(i, Across - i) < 2) { z = -0.1f; up = 0.03f; }
                rings.Add(new[] { new Vector3(x, e, -0.08f), new Vector3(x, e + 0.045f, z), new Vector3(x, e + up, z), new Vector3(x, e + up, z + 0.05f), new Vector3(x, e + 0.045f, 0.05f), new Vector3(x, e, 0.05f) });
            }
            return Forms.Loft(new Sculpt(), rings).Done("throat scorch");
        }

        /// <summary>White along the very edge, in runs, brightest where it stands furthest out.</summary>
        static Mesh Edge(int kind)
        {
            var s = new Sculpt();
            for (int run = 0; run < 6; run++)
            {
                int from = 2 + run * 4 + (int)(2f * Forms.Hash(run, kind + 81)), n = 3 + (int)(2.9f * Forms.Hash(run, kind + 82));
                var p = new List<Vector3>(); var r = new List<float>();
                for (int k = 0; k <= n; k++)
                {
                    int i = Mathf.Min(from + k, Across - 2);
                    if (p.Count > 0 && X(i) <= p[p.Count - 1].x) break;
                    p.Add(new Vector3(X(i), Broken(i, kind) + 0.03f, (Front(i, 0, kind) - 0.09f) * 0.5f - 0.02f));
                    r.Add(k == 0 ? 0f : 0.018f + 0.016f * Forms.Hash(i, kind + 83));
                }
                if (p.Count < 3) continue;
                r[r.Count - 1] = 0f;
                s.Tube(p, r, 5);
            }
            return s.Done("throat edge");
        }

        static Mesh Cracks(int kind)
        {
            var s = new Sculpt();
            for (int c = 0; c < 7; c++)
            {
                // Up from the edge in short straight pieces, each lying on the bed it crosses.
                int i = 4 + c * 3 + (int)(2f * Forms.Hash(c, kind + 91));
                float x = X(i), e = Broken(i, kind), y = e + 0.1f, far = 0.35f + 0.5f * Forms.Hash(c, kind + 92);
                var p = new List<Vector3>(); var r = new List<float>();
                for (int k = 0; k < 5; k++)
                {
                    float u = k / 4f;
                    p.Add(new Vector3(x + 0.1f * (Forms.Hash(k, c + kind + 93) - 0.5f), y + far * u, -0.31f - 0.16f * u));
                    r.Add(k == 4 ? 0f : 0.016f * (1f - 0.6f * u));
                }
                s.Tube(p, r, 4);
            }
            return s.Done("throat cracks");
        }

        /// <summary>The boulder: jammed in the end away from the open one, and wider than the slot it is in.</summary>
        static Mesh Boulder()
        {
            Random.State was = Random.state;
            Random.InitState(971);
            var s = new Sculpt();
            s.Lump(new Vector3(-1.16f, 0f, -0.03f), new Vector3(0.5f, 0.62f, 0.46f), Quaternion.Euler(12f, 24f, 18f), 0.07f, 12, 8);
            s.Lump(new Vector3(-1.5f, 0.34f, -0.08f), new Vector3(0.36f, 0.3f, 0.32f), Quaternion.Euler(40f, 10f, 0f), 0.1f, 9, 6);
            s.Lump(new Vector3(-1.52f, -0.36f, 0.02f), new Vector3(0.38f, 0.28f, 0.34f), Quaternion.Euler(0f, 50f, 30f), 0.1f, 9, 6);
            s.Lump(new Vector3(-1.95f, 0.02f, 0.05f), new Vector3(0.4f, 0.5f, 0.36f), Quaternion.Euler(20f, 0f, 60f), 0.1f, 9, 6);
            Random.state = was;
            return s.Done("throat boulder");
        }

        static Mesh Split()
        {
            var s = new Sculpt();
            for (int c = 0; c < 4; c++)
            {
                float a = c * 1.7f + 0.4f;
                var p = new Vector3[5];
                for (int k = 0; k < 5; k++)
                {
                    float u = k / 4f, r = 0.08f + 0.36f * u, b = a + 0.5f * Mathf.Sin(u * 5f + c);
                    p[k] = new Vector3(-1.16f + Mathf.Cos(b) * r * 0.9f, Mathf.Sin(b) * r * 1.1f, -0.03f - 0.47f * Mathf.Sqrt(Mathf.Max(0f, 1f - r * r * 3.4f)));
                }
                s.Tube(p, new[] { 0f, 0.022f, 0.018f, 0.012f, 0f }, 4);
            }
            return s.Done("throat boulder cracks");
        }

        // ---------------------------------------------------------------- how it moves, and what it hits

        // It is square to its slot, and shut, as it reaches the ring.
        float Now => Tunnel.Wrap(at - spin * Depth / Mathf.Max(6f, Rush));
        /// <summary>It starts to grind in two seconds off and is shut with half a second to spare.</summary>
        float Half => room + 0.55f * Tunnel.EaseInOut((Depth / Mathf.Max(6f, Rush) - 0.5f) / 1.5f);

        void Turn()
        {
            model.localRotation = Quaternion.Euler(0f, 0f, Now * Mathf.Rad2Deg);
            faces[0].localPosition = new Vector3(0f, Half, 0f);
            faces[1].localPosition = new Vector3(0f, -Half, 0f);
        }

        public override void Tick(float dt, Game game)
        {
            Fly(dt);
            Turn();
            Grind(dt);
            if (Cross(game, Depth, 2.6f) == Pass.Cleared)
            {
                AudioHub.I.Play(Sfx.WallPass, 0.75f, 0.6f);
                game.AddScore(jammed ? 400 : 300, game.Player.Position);
                Juice.I.Shake(0.18f);
            }
            if (Past) Remove();
        }

        /// <summary>Sparks and grit off the edges while they move, and a blow as they stop.</summary>
        void Grind(float dt)
        {
            float t = Depth / Mathf.Max(6f, Rush);
            if (!shut && t < 0.55f)
            {
                shut = true;
                AudioHub.I.Play(Sfx.Boom, 0.5f, 0.5f);
                Juice.I.Shake(0.16f);
                for (int i = 0; i < 4; i++) Effects.I.Debris(model.TransformPoint(new Vector3(Mathf.Lerp(-1.3f, 1.3f, i / 3f), i % 2 == 0 ? room + 0.1f : -room - 0.1f, -0.3f)), new Color(1f, 0.6f, 0.3f), 2, 0.8f);
            }
            if (shut || t > 2f) return;
            spark -= dt;
            if (spark > 0f) return;
            spark = 0.07f;
            float side = Random.value < 0.5f ? 1f : -1f;
            Effects.I.Sparks(model.TransformPoint(new Vector3(Random.Range(-1.6f, 1.6f), side * (Half + 0.05f), -0.25f)), new Color(1f, 0.8f, 0.45f), 2);
        }

        protected override bool Touches(Vector2 p, float hull) => Meet(p, hull, Now, Half);

        bool Meet(Vector2 p, float hull, float turn, float half)
        {
            if (p.magnitude > Wide) return true;
            float c = Mathf.Cos(turn), s = Mathf.Sin(turn);
            var q = new Vector2(p.x * c + p.y * s, p.y * c - p.x * s);
            if (Mathf.Abs(q.y) > half + Slack - hull) return true;
            return jammed && q.x < -Jam + hull;
        }

        // A whole wing, not only the middle of the ship: 0.11 of a ring radius, and a little over.
        bool Shuts(float angle) => Meet(new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)), 0.14f, at, room);

        public override bool Threatens(float angle, float within) => Depth > -3f && Depth < Rush * within && Shuts(angle);

        /// <summary>Only the next one to arrive says where to be: the nearer open end.</summary>
        public override float LaneAt(float angle)
        {
            foreach (GrindingFaces f in flying) if (f != this && f.Depth > -3f && f.Depth < Depth) return float.NaN;
            if (Depth < -3f || Depth > Rush * 2.4f) return float.NaN;
            float end = !jammed && Mathf.Abs(Tunnel.Delta(angle, at)) > Mathf.PI * 0.5f ? at + Mathf.PI : at;
            return Tunnel.Wrap(angle + Mathf.Clamp(Tunnel.Delta(angle, end), -1.3f, 1.3f));
        }

        public override bool ShotHits(float angle, float prevZ, float zz, Vector3 a, Vector3 b, int damage, Game game)
        {
            if (!Meets(Depth - 2f, prevZ, zz, a, b, out Vector3 where)) return false;
            Effects.I.Sparks(where, new Color(1f, 0.75f, 0.45f), 2);
            return true;
        }
    }
}
