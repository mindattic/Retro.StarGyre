using System;
using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Stage 68, KILL ZONE (RSG-T137): nine miles built so that nothing comes through twice. Armoured partitions with one hatch open, and the hatch
    /// already closing; fins from either hand between them; one gunner who has you and lets you go. THE GRID is at the end of it.
    /// </summary>
    public static class KillZoneStage
    {
        public static LevelDef Level()
        {
            LevelDef l = StageKit.Open(68);
            // Partitions: seconds after the last; which (H one hatch, its leaves closing; S the whole wall sliding round, hatch and all; T two hatches,
            // of which the one lit red shuts altogether; F a fin across half the way); how far round from you it is; how it slides, in degrees a second.
            HazardStep Walls(params (float after, char kind, float round, float slide)[] list) => new HazardStep().Add(0.1f, g => Partitions.Create(g, list));

            l.Add(new WaveStep(new WaveSpec { Pattern = "TT4TT4TT4TT4", Also = "Sniper", Streams = 2, SpinTurns = 1.2f, EnterTime = 2.8f, FormationSpin = 0.24f, DiveEvery = 2.2f, FireEvery = 2.3f, ShotSpeed = 16f, TimeLimit = 16f }));
            l.Add(new BannerStep("", "Partitions ahead - one hatch in each, and it is closing", 2.3f));
            l.Add(Walls((0f, 'H', 30f, 0f), (2.4f, 'H', -50f, 0f), (2.4f, 'F', 0f, 0f), (2.2f, 'S', 60f, 14f), (2.5f, 'H', 100f, 0f)));
            l.Add(new WaveStep(new WaveSpec { Pattern = "N4N4N4N4N4N4", Also = "WallCrawler Phalanx", Streams = 3, SpinTurns = -1.5f, EnterTime = 2.6f, FormationSpin = 0.3f, DiveEvery = 1.9f, FireEvery = 2.1f, ShotSpeed = 16.5f, TimeLimit = 17f }));
            // The moment: a gun comes round on to you and stays on you, and then the hand comes off it.
            l.Add(new SceneStep(HeldFire.Create, 11f));
            l.Add(new BannerStep("", "Two hatches - the red one shuts", 2f));
            l.Add(Walls((0f, 'T', 40f, 0f), (2.6f, 'S', -60f, -16f), (2.4f, 'T', 120f, 0f), (2.6f, 'F', 180f, 0f)));
            StageKit.Breather(l, "Dead ground, no guns bear - free points", 1.7f);
            l.Add(new BannerStep("", "The last mile - every partition they have", 1.9f));
            l.Add(Walls((0.3f, 'H', -40f, 0f), (2.1f, 'F', 90f, 0f), (2f, 'S', 50f, 18f), (2.3f, 'T', -80f, 0f), (2.4f, 'F', -90f, 0f), (2f, 'H', 70f, 0f), (2.2f, 'S', 0f, -20f)));
            l.Add(new WaveStep(new WaveSpec { Pattern = "TN4TN4TN4TN4TN4", Also = "ShieldBearer Lancer", Streams = 4, SpinTurns = 1.6f, TwoRings = true, EnterTime = 2.6f, FormationSpin = 0.34f, DiveEvery = 1.7f, FireEvery = 1.9f, ShotSpeed = 17f, TimeLimit = 20f }));
            StageKit.BossFight(l, 68, "It draws a line behind it - stay ahead, and never cross it");
            return l;
        }
    }

    /// <summary>
    /// The Kill Zone's partitions: armour right across the way, with a hatch. The leaves are on the move from the moment you see them and stop at the
    /// width you were always going to get, then shut behind you. What is solid is judged by that width, never by the wider one it started from.
    /// </summary>
    public sealed class Partitions : Reach
    {
        // The hatch when it is reached, and how much wider it began; a red one is as wide, and shut long before you are there.
        const float Gap = 0.6f, Wider = 0.42f, Inner = 4.2f, Outer = 15f, Fin = 1.4f, Half = 1.3f, Shuts = 0.8f;
        static readonly Color Steel = new Color(0.24f, 0.27f, 0.29f), Pale = new Color(0.44f, 0.48f, 0.5f), Dark = new Color(0.1f, 0.115f, 0.125f), Green = new Color(0.35f, 1f, 0.55f), Red = new Color(1f, 0.14f, 0.08f);

        sealed class Leaf { public Transform T; public float At, Way; public bool Decoy; }
        readonly Dictionary<Row, List<Leaf>> leaves = new Dictionary<Row, List<Leaf>>();
        readonly HashSet<Row> clapped = new HashSet<Row>();

        public static Partitions Create(Game g, (float after, char kind, float round, float slide)[] list)
        {
            var c = Begin<Partitions>(g, "Partitions");
            foreach ((float after, char kind, float round, float slide) in list) c.Add(after, kind, g.Player.Angle + round * Mathf.Deg2Rad).Swing = slide * Mathf.Deg2Rad;
            return c;
        }

        protected override float Deep => Half;

        static float Lies(Row r, float t) => r.At - r.Swing * t;

        protected override bool Solid(Row r, Vector2 p, float hull, float t)
        {
            // Asked where to fly, it allows for the whole wing.
            if (hull > 0.6f) hull += 0.6f;
            Vector2 q = Forge.Turn(-Lies(r, t) * Mathf.Rad2Deg) * p;
            if (r.Kind == 'F') return q.x > Fin - hull;
            float far = q.magnitude;
            return far > Inner - hull && Mathf.Abs(Mathf.Atan2(q.y, q.x)) > Gap - hull / Mathf.Max(1f, far);
        }

        protected override void Build(Row r)
        {
            if (r.Kind == 'F') { BuildFin(r.T); return; }
            bool two = r.Kind == 'T';
            Wall(r.T, two);
            var made = leaves[r] = new List<Leaf>();
            for (int h = 0; h < (two ? 2 : 1); h++)
                for (int e = -1; e <= 1; e += 2)
                {
                    Transform t = Smith.Node(r.T, "Leaf");
                    Hatch(t, e, h == 1);
                    made.Add(new Leaf { T = t, At = h * Mathf.PI, Way = e, Decoy = h == 1 });
                }
        }

        protected override void Pose(Row r, float t, float dt)
        {
            r.T.localRotation = Forge.Turn(Lies(r, t) * Mathf.Rad2Deg);
            if (!leaves.TryGetValue(r, out List<Leaf> made)) return;
            foreach (Leaf l in made)
            {
                // A leaf's edge, from the middle of its hatch: closing all the way in, and home with a bang once you are past.
                float edge = l.Decoy ? Gap * Mathf.Clamp01((t - Shuts) / 1.1f) : t > 0f ? Gap + Wider * Mathf.Clamp01(t / 3.2f) : Gap * Mathf.Clamp01(1f + (t + 0.12f) * 5f);
                l.T.localRotation = Forge.Turn((l.At + l.Way * edge) * Mathf.Rad2Deg);
            }
            if ((r.Kind == 'T' ? t < Shuts : t < -0.3f) && clapped.Add(r))
            {
                AudioHub.I.Play(Sfx.Hit, 0.8f, 0.4f);
                Juice.I.Shake(0.08f);
            }
        }

        static Material Plate(Color c, float tile) => Skins.Of(Surface.Plate, c, tile, 0.07f);

        /// <summary>A piece of a ring as thick as this from one angle to another: the way everything here is cut.</summary>
        static void Slab(Sculpt s, float from, float to, float near, float far, float front, float back)
        {
            int n = Mathf.Max(1, Mathf.CeilToInt(Mathf.Abs(to - from) / 0.2f));
            for (int i = 0; i < n; i++)
            {
                float a = Mathf.Lerp(from, to, i / (float)n), b = Mathf.Lerp(from, to, (i + 1f) / n), m = (a + b) * 0.5f;
                Vector3 P(float t, float r, float z) => Forge.Polar(t, r, z);
                s.Face(P(a, near, front), P(b, near, front), P(b, far, front), P(a, far, front), Vector3.back).Face(P(a, near, back), P(b, near, back), P(b, far, back), P(a, far, back), Vector3.forward);
                s.Face(P(a, near, front), P(b, near, front), P(b, near, back), P(a, near, back), -Forge.Polar(m, 1f)).Face(P(a, far, front), P(b, far, front), P(b, far, back), P(a, far, back), Forge.Polar(m, 1f));
                if (i == 0) s.Face(P(a, near, front), P(a, far, front), P(a, far, back), P(a, near, back), Forge.Polar(a - Mathf.PI * 0.5f * Mathf.Sign(to - from), 1f));
                if (i == n - 1) s.Face(P(b, near, front), P(b, far, front), P(b, far, back), P(b, near, back), Forge.Polar(b + Mathf.PI * 0.5f * Mathf.Sign(to - from), 1f));
            }
        }

        /// <summary>The fixed part, in two courses with a rail between them that the leaves run in, buttressed, and slitted for guns.</summary>
        static void Wall(Transform t, bool two)
        {
            // It is cut back as far as a leaf ever draws, so that the opening you see is the leaves' own.
            const float open = Gap + Wider + 0.06f;
            float[] spans = two ? new[] { open, Mathf.PI - open, Mathf.PI + open, Tunnel.TwoPi - open } : new[] { open, Tunnel.TwoPi - open };
            string key = two ? " two" : " one";
            Act01A.Weld(t, "partition wall" + key, Plate(Steel, 9f), s =>
            {
                for (int i = 0; i < spans.Length; i += 2)
                {
                    int n = two ? 5 : 11;
                    for (int k = 0; k < n; k++)
                    {
                        float a = Mathf.Lerp(spans[i], spans[i + 1], k / (float)n) + 0.012f, b = Mathf.Lerp(spans[i], spans[i + 1], (k + 1f) / n) - 0.012f;
                        Slab(s, a, b, Inner + 0.1f, 8.9f, 0.1f - 0.12f * (k % 2), Half);
                        Slab(s, a, b, 9.1f, Outer, -0.1f, Half);
                    }
                }
            });
            Act01A.Weld(t, "partition frames" + key, Plate(Pale, 5f), s =>
            {
                for (int i = 0; i < spans.Length; i += 2)
                {
                    foreach (float r in new[] { Inner + 0.24f, 9f, Outer - 0.4f }) Slab(s, spans[i], spans[i + 1], r - 0.18f, r + 0.18f, -0.42f, 0.2f);
                    int n = two ? 4 : 9;
                    for (int k = 0; k < n; k++) { float a = Mathf.Lerp(spans[i], spans[i + 1], (k + 0.5f) / n); s.Beam(Forge.Polar(a, Inner + 0.4f, -0.3f), Forge.Polar(a, Outer - 0.4f, -0.3f), 0.36f); }
                }
            });
            Act01A.Weld(t, "partition slits" + key, Plate(Dark, 5f), s =>
            {
                for (int i = 0; i < spans.Length; i += 2)
                {
                    int n = two ? 5 : 10;
                    for (int k = 0; k < n; k++)
                    {
                        float a = Mathf.Lerp(spans[i], spans[i + 1], (k + 0.5f) / n);
                        Quaternion q = Forge.Turn(a * Mathf.Rad2Deg);
                        s.Box(Forge.Polar(a, 11.6f, -0.22f), new Vector3(0.36f, 1.7f, 0.2f), q).Rod(Forge.Polar(a, 11.6f, -0.2f), Forge.Polar(a, 11.4f, -1.2f), 0.12f, 7);
                    }
                }
            });
        }

        /// <summary>One leaf, its edge at angle 0 and the rest of it that way: thick plate with a striped lip, bolts, and lamps down the edge.</summary>
        static void Hatch(Transform t, int way, bool decoy)
        {
            // Long enough that its tail is still behind the wall when it is right home.
            const float long_ = Gap + Wider + 0.2f;
            Act01A.Weld(t, "partition leaf" + way, Plate(Steel * 1.35f, 7f), s =>
            {
                Slab(s, way * 0.02f, way * long_, Inner + 0.15f, 8.7f, 0.35f, 0.95f);
                Slab(s, way * 0.02f, way * long_, 8.8f, Outer - 0.6f, 0.35f, 0.95f);
                Slab(s, way * 0.02f, way * 0.09f, Inner + 0.15f, Outer - 0.6f, 0.05f, 1.15f);
            });
            Act01A.Weld(t, "partition leaf stripe" + way, Skins.Of(Surface.Hazard, new Color(0.6f, 0.5f, 0.1f), 1.5f, 0.12f), s => Slab(s, way * 0.1f, way * 0.2f, Inner + 0.4f, Outer - 0.8f, 0.3f, 0.34f));
            Act01A.Weld(t, "partition leaf lamps" + way, Look.Glow(decoy ? Red : Green, 2f), s => { for (int k = 0; k < 6; k++) s.Box(Forge.Polar(way * 0.055f, Inner + 0.8f + 1.35f * k, 0f), new Vector3(0.8f, 0.14f, 0.08f)); });
        }

        /// <summary>A fin out of one side, across half the way: a stepped wedge of armour, its edge nearest you lamped.</summary>
        static void BuildFin(Transform t)
        {
            Act01A.Weld(t, "partition fin", Plate(Steel, 9f), s =>
            {
                for (int k = 0; k < 4; k++) s.Box(new Vector3(Fin + 2.2f + 3.9f * k, 0f, 0.1f * k), new Vector3(3.8f, 30f, Half * 2f - 0.15f * k));
            });
            Act01A.Weld(t, "partition fin works", Plate(Pale, 5f), s =>
            {
                for (int k = 0; k < 7; k++) s.Beam(new Vector3(Fin + 0.5f, (k - 3f) * 4.4f, -Half + 0.1f), new Vector3(Fin + 14f, (k - 3f) * 4.4f, -Half + 0.1f), 0.34f);
                s.Beam(new Vector3(Fin + 0.32f, -15f, 0f), new Vector3(Fin + 0.32f, 15f, 0f), 0.6f);
            });
            Act01A.Weld(t, "partition fin slits", Plate(Dark, 5f), s =>
            {
                for (int k = 0; k < 6; k++) { float y = (k - 2.5f) * 4.4f; s.Box(new Vector3(Fin + 5f, y, -Half), new Vector3(2.2f, 0.5f, 0.2f)).Rod(new Vector3(Fin + 5f, y, -Half), new Vector3(Fin + 5f, y, -Half - 1f), 0.12f, 7); }
            });
            Act01A.Weld(t, "partition fin lamps", Look.Glow(new Color(1f, 0.72f, 0.3f), 1.9f), s => { for (int k = 0; k < 9; k++) s.Box(new Vector3(Fin + 0.32f, (k - 4f) * 2.6f, -0.34f), new Vector3(0.14f, 1f, 0.08f)); });
        }
    }

    /// <summary>
    /// The stage's set piece: a casemate on your left with its gun already coming round. The sight finds you, and holds you as you come right up to
    /// it, however you fly. Then the figure at the slit takes its hand off the trigger, the sight goes out, and the barrels go up.
    /// </summary>
    public sealed class HeldFire : StageScene
    {
        const float Finds = 1.6f, Lets = 6.6f, Lasts = 12.5f;
        Transform set, mount, barrels, muzzle, arm;
        MeshRenderer sight, bead, room;
        Quaternion aim = Quaternion.identity;
        bool found, gone;

        public static void Create(Game g)
        {
            var h = Begin<HeldFire>(g, "Held Fire");
            h.Build();
            h.Step(0f);
        }

        void Build()
        {
            Material wall = Skins.Of(Surface.Plate, new Color(0.24f, 0.27f, 0.29f), 9f, 0.07f), pale = Skins.Of(Surface.Plate, new Color(0.45f, 0.49f, 0.5f), 6f, 0.08f), gun = Skins.Of(Surface.Plate, new Color(0.14f, 0.155f, 0.165f), 5f, 0.06f), cloth = Look.Lit(new Color(0.13f, 0.15f, 0.17f), 0.16f);
            set = Smith.Node(transform, "Casemate");
            Smith.Bit(set, "Block", Foundry.Hull("held fire block", Smith.Rib(-7f, 9f, 13f, 1.6f, -1f), Smith.Rib(-4f, 11f, 16f, 2f, -1f), Smith.Rib(9f, 12f, 17f, 2f, -1f)), wall, new Vector3(-6f, 0f, 0f));
            for (int k = 0; k < 3; k++) Smith.Bit(set, "Course", Foundry.Hull("held fire course", Smith.Rib(-7.4f, 9.6f, 0.7f, 0.2f), Smith.Rib(-4.2f, 11.8f, 0.7f, 0.2f), Smith.Rib(9f, 12.8f, 0.7f, 0.2f)), pale, new Vector3(-6f, new[] { -6.4f, 3.7f, 6.4f }[k], 0f));
            // The slit, in the corner of it that looks at you: a lit room, its lintel and sill, and the gunner from the waist up.
            Transform post = Smith.Node(set, "Post", new Vector3(-2f, 1f, -7.2f));
            post.localRotation = Quaternion.Euler(0f, -28f, 0f);
            room = Smith.Bit(post, "Room", MeshKit.Box(new Vector3(5.2f, 2.5f, 0.1f)), Look.Glow(Color.white, 1f), new Vector3(0f, 0.6f, 0.5f)).GetComponent<MeshRenderer>();
            for (int e = -1; e <= 1; e += 2)
            {
                Smith.Bit(post, "Lintel", MeshKit.Box(new Vector3(6.6f, 0.8f, 2f)), pale, new Vector3(0f, 0.6f + e * 1.65f, -0.2f));
                Smith.Bit(post, "Jamb", MeshKit.Box(new Vector3(0.7f, 3.4f, 1.9f)), pale, new Vector3(e * 2.95f, 0.6f, -0.2f));
            }
            Transform man = Smith.Node(post, "Gunner", new Vector3(1.35f, -0.6f, -0.1f));
            Smith.Bit(man, "Chest", Foundry.Hull("held fire chest", Smith.Rib(-0.22f, 0.7f, 1f, 0.18f), Smith.Rib(0.22f, 0.76f, 1.05f, 0.18f)), cloth, new Vector3(0f, 0.5f, 0f));
            Smith.Bit(man, "Shoulders", Foundry.Rod("held fire shoulders", 8, 0.17f, 0.17f, new Vector3(-0.42f, 0f, 0f), new Vector3(0f, 0.06f, 0f), new Vector3(0.42f, 0f, 0f)), cloth, new Vector3(0f, 0.95f, 0f));
            Smith.Bit(man, "Helmet", Foundry.Lathe("held fire helmet", 14, new Vector2(-0.3f, 0f), new Vector2(-0.3f, 0.2f), new Vector2(-0.05f, 0.31f), new Vector2(0.16f, 0.26f), new Vector2(0.28f, 0f)), cloth, new Vector3(0f, 1.42f, 0f), new Vector3(-90f, 0f, 0f));
            arm = Smith.Node(man, "Arm", new Vector3(-0.42f, 0.95f, 0f));
            Smith.Bit(arm, "Sleeve", Foundry.Rod("held fire sleeve", 7, 0.14f, 0.09f, Vector3.zero, new Vector3(-0.1f, -0.1f, -0.42f), new Vector3(-0.2f, 0f, -0.86f)), cloth);
            mount = Smith.Node(post, "Gun", new Vector3(-0.6f, 0.1f, -1.2f));
            Smith.Bit(mount, "Shield", Foundry.Hull("held fire shield", Smith.Rib(-0.2f, 1.5f, 1.1f, 0.3f), Smith.Rib(0.9f, 1.1f, 0.8f, 0.2f)), gun);
            barrels = Smith.Node(mount, "Barrels");
            for (int e = -1; e <= 1; e += 2) Smith.Bit(barrels, "Barrel", Foundry.Lathe("held fire barrel", 12, new Vector2(0f, 0.24f), new Vector2(1.6f, 0.22f), new Vector2(1.7f, 0.15f), new Vector2(4.6f, 0.13f), new Vector2(4.7f, 0.2f), new Vector2(5.2f, 0.2f), new Vector2(5.2f, 0.1f), new Vector2(4.9f, 0f)), gun, new Vector3(e * 0.36f, 0f, 0f));
            muzzle = Smith.Node(barrels, "Sight", new Vector3(0f, 0.34f, 1.4f));
            sight = Signals.Light(transform, "Sight", Signals.Ribbon);
            bead = Signals.Light(transform, "Bead", Look.HaloCard);
        }

        protected override void Step(float dt)
        {
            float near = Tunnel.EaseOut(Mathf.Clamp01(Age / 4.6f)), by = Mathf.Clamp01((Age - 8.2f) / 3.4f);
            by *= by;
            set.localPosition = new Vector3(Mathf.Lerp(-11f, -12.5f, near) - 9f * by, 1f, Mathf.Lerp(135f, 32f, near) - 66f * by);
            bool holds = Age > Finds && Age < Lets;
            float off = Mathf.Clamp01((Age - Lets - 0.5f) / 1.1f);
            // On to you out of its rest, dead on you all the way in; then up and away.
            Vector3 you = G.Player.Position;
            Quaternion want = Age < Finds - 0.9f || off > 0f ? Quaternion.LookRotation(new Vector3(0.45f, off > 0f ? 0.9f : -0.25f, -1f)) : Quaternion.LookRotation(you - mount.position);
            aim = dt <= 0f ? want : Quaternion.Slerp(aim, want, 1f - Mathf.Exp(-dt * (off > 0f ? 3f : 7f)));
            mount.rotation = aim;
            // His hand is on it, and then it is not.
            float hand = Tunnel.EaseInOut(Mathf.Clamp01((Age - Lets) / 0.7f));
            arm.localRotation = Quaternion.Euler(Mathf.Lerp(0f, -118f, hand), 0f, 0f);
            if (!found && holds) { found = true; AudioHub.I.Play(Sfx.Warning, 0.4f, 1.5f); }
            if (!gone && Age > Lets + 0.4f) { gone = true; AudioHub.I.Play(Sfx.Flick, 0.7f, 0.6f); }
            Vector3 from = muzzle.position, d = you - from;
            float bright = holds ? Mathf.Clamp01((Age - Finds) / 0.3f) : Age >= Lets ? 1f - Mathf.Clamp01((Age - Lets - 0.35f) / 0.12f) : 0f;
            sight.enabled = bead.enabled = bright > 0.01f && G.Player.Alive;
            sight.transform.SetPositionAndRotation(from, Quaternion.LookRotation(d, Vector3.back));
            sight.transform.localScale = new Vector3(0.3f, 1f, d.magnitude);
            Signals.Tint(sight, new Color(0.35f, 1f, 0.5f) * (0.9f * bright));
            bead.transform.position = you + Vector3.back * 1.4f;
            bead.transform.localScale = Vector3.one * (0.9f + 0.1f * Mathf.Sin(Age * 23f));
            Signals.Tint(bead, new Color(0.35f, 1f, 0.5f) * bright);
            float seen = Mathf.Clamp01((150f - set.localPosition.z) / 50f);
            Look.Fade(room, Color.Lerp(new Color(0.3f, 0.85f, 0.45f), new Color(1f, 0.72f, 0.4f), hand) * (0.8f * seen), Color.black, 0.999f);
            if (Age > Lasts) Destroy(gameObject);
        }
    }
}
