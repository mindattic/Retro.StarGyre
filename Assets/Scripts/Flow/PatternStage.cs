using System.Collections.Generic;
using UnityEngine;
using static StarGyre.Machining;

namespace StarGyre
{
    /// <summary>Stage 76, THE PATTERN HALL (RSG-T139): plates that swing across the lane with their holes in an order that comes round every fourth.</summary>
    public static class PatternStage
    {
        static float Me(Game g) => g.Player.Alive ? g.Player.Angle : -Mathf.PI * 0.5f;

        public static LevelDef Level()
        {
            LevelDef l = StageKit.Open(76);
            l.Add(new WaveStep(new WaveSpec { Pattern = "NNKNNKNNKNNK", Also = "Phalanx", Streams = 2, SpinTurns = 0.9f, EnterTime = 3f, FormationSpin = 0.18f, DiveEvery = 2.5f, FireEvery = 2.6f, ShotSpeed = 15f, TimeLimit = 17f }));
            l.Add(new BannerStep("", "Plates ahead. The pattern repeats every four.", 2f));
            l.Add(new HazardStep().Add(0.2f, g => PatternPlates.Come(g, "LMRBLMRB", 2f, 0f)));
            l.Add(new WaveStep(new WaveSpec { Pattern = "7NN7NN7NN7NN7NN", Also = "Decoy Sniper", Streams = 3, SpinTurns = -1.3f, FormationSpin = -0.3f, DiveEvery = 2.1f, FireEvery = 2.4f, ShotSpeed = 16f, TimeLimit = 18f }));
            // The same order again with something in front of it, and the hall turned a quarter round.
            l.Add(new TogetherStep(
                new HazardStep().Add(0.8f, g => PatternPlates.Come(g, "MRBLMRBL", 1.9f, Mathf.PI * 0.5f)),
                new WaveStep(new WaveSpec { Pattern = "KNKNKNKN", Also = "NetCaster", Streams = 2, SpinTurns = 1.1f, HoldZ = 13f, EnterTime = 2.8f, DiveEvery = 3.6f, FireEvery = 99f, TimeLimit = 14f })));
            // The moment: nothing else in the sky.
            l.Add(new WaitStep(0.6f));
            l.Add(new SceneStep(g => HandCut.Pass(g), 8.6f));
            StageKit.Breather(l, "Holds clear - free points", -1.6f);
            l.Add(new WaveStep(new WaveSpec { Pattern = "7KN7NK7KN7NK7KN7NK", Also = "Jammer Phalanx Lancer", Streams = 4, SpinTurns = 1.6f, TwoRings = true, FormationSpin = 0.4f, DiveEvery = 1.6f, FireEvery = 2f, ShotSpeed = 18f, FireWhileEntering = true, TimeLimit = 21f }));
            l.Add(new BannerStep("", "New pattern. Read the first four, then fly it.", 1.9f));
            l.Add(new HazardStep().Add(0.2f, g => PatternPlates.Come(g, "RTLMRTLMRTLM", 1.35f, 0f)));
            StageKit.BossFight(l, 76, "Sentinel ahead. It shows the pattern before it uses it.");
            return l;
        }
    }

    /// <summary>
    /// Stage 76's plates (RSG-T139): each hangs from a carriage on the hall's crane rails, swings in from one side and stands across the whole
    /// lane, solid but for its holes: L left, R right, M the middle below, T the top, B left and right both. Once you are through it is hoisted away.
    /// </summary>
    public sealed class PatternPlates : Reach
    {
        const float Half = 13.6f, Hole = 3f, Window = 2.5f, Hung = 30f;
        float turned;

        /// <summary>One letter a plate, so many seconds apart, the whole order turned round the lane by an angle.</summary>
        public static PatternPlates Come(Game g, string order, float every, float turned)
        {
            PatternPlates p = Begin<PatternPlates>(g, "Pattern plates");
            p.turned = turned;
            for (int i = 0; i < order.Length; i++) p.Add(i == 0 ? 0.1f : every, order[i], 0f).Swing = i % 2 == 0 ? 1f : -1f;
            return p;
        }

        protected override float Deep => 0.9f;

        Vector2[] Holes(Row r)
        {
            float left = Mathf.PI, down = -Mathf.PI * 0.5f;
            float[] at = r.Kind == 'L' ? new[] { left } : r.Kind == 'R' ? new[] { 0f } : r.Kind == 'M' ? new[] { down } : r.Kind == 'T' ? new[] { -down } : new[] { left, 0f };
            return System.Array.ConvertAll(at, a => (Vector2)Yard.At(a + turned, Tunnel.RingRadius));
        }

        /// <summary>How far to its side it still is, with t seconds to go: in place well before it reaches you.</summary>
        static float Off(Row r, float t) => r.Swing * Hung * Tunnel.EaseInOut(Mathf.Clamp01((t - 1f) / 1.3f));

        protected override void Build(Row r)
        {
            Vector2[] at = Holes(r);
            Color metal = Color.Lerp(new Color(0.42f, 0.34f, 0.2f), new Color(0.32f, 0.31f, 0.28f), r.N % 4 / 3f);
            Material face = Skins.Of(Surface.Plate, metal, 5f, 0.07f), steel = Skins.Of(Surface.Plate, new Color(0.5f, 0.49f, 0.45f), 2.4f, 0.08f), dark = Skins.Of(Surface.Plate, new Color(0.11f, 0.1f, 0.09f), 2.4f, 0.04f);
            Transform t = Node(r.T, "Plate");
            Bit(t, "Sheet", Pierced.Plate($"hall {r.Kind} {Mathf.RoundToInt(turned * Mathf.Rad2Deg)}", Half, 0.6f, Hole, at), face);
            foreach (Vector2 c in at)
            {
                Pierced.Collar(t, c, Hole, 1.1f, steel, dark);
                Bit(Node(t, "Lip", c), "Lamp", Turned("pattern lamp", 32, -0.6f, Hole * 1.03f, -0.6f, Hole * 1.07f), Look.Glow(new Color(0.48f, 1f, 0.85f), 1.8f));
            }
            Pierced.Collar(t, Vector2.zero, Window, 0.9f, dark, steel);
            for (int k = 0; k < 3; k++) Bit(t, "Bar", MeshKit.Box(P(Window * 2f, 0.3f, 0.4f)), dark, Vector3.zero, P(0f, 0f, k * 60f + 30f));
            // The rest of the order, punched small beside the edges, and long dead.
            var word = new Sculpt();
            for (int i = 0; i < 26; i++)
                for (int s = -1; s <= 1; s += 2)
                    if ((i * 7 + r.N * 5 + s) % 3 != 0) word.Box(P(s * (Half - 0.9f), (i - 12.5f) * 1f, -0.36f), P(i % 5 == 0 ? 0.9f : 0.42f, 0.42f, 0.06f));
            Forms.Put(t, "Words", word, dark);
            for (int k = 0; k < 4; k++) Bit(t, "Bead", MeshKit.Box(P(Half * 2f + 0.6f, 0.7f, 0.9f)), steel, Quaternion.Euler(0f, 0f, k * 90f) * P(0f, Half, 0f), P(0f, 0f, k * 90f));
            for (int s = -1; s <= 1; s += 2)
            {
                Works("Hangars_BeamTall", 0.3f).Fill(0.9f, 5f, 0.9f).Put(t, P(s * 8f, Half + 2.6f, 0f));
                Of("Bridge_TurretLock", dark).Fill(2.6f, 1.6f, 2f).Put(t, P(s * 8f, Half + 5.4f, 0f));
            }
            Kitbash.Join(t);
            r.Moving.Add(t);
        }

        protected override void Pose(Row r, float t, float dt)
        {
            Transform p = r.Moving[0];
            float off = Off(r, t), was = Off(r, t + 0.05f);
            p.localPosition = new Vector3(off, 0f, 0f);
            p.localRotation = Quaternion.Euler(0f, 0f, Mathf.Clamp((off - was) * 0.9f, -5f, 5f));     // it trails as it travels, hanging from its rail
            // Once by, it is hoisted out of your sight of the next.
            if (t < -0.16f) p.localPosition += Vector3.up * Mathf.Min(60f, 900f * (t + 0.16f) * (t + 0.16f));
            if (!r.Told && t < 1.05f) { r.Told = true; AudioHub.I.Play(Sfx.Hit, 0.5f, 0.35f); }
        }

        protected override bool Solid(Row r, Vector2 p, float hull, float t)
        {
            p.x -= Off(r, t);
            if (Mathf.Max(Mathf.Abs(p.x), Mathf.Abs(p.y)) > Half + hull) return false;
            foreach (Vector2 c in Holes(r)) if ((p - c).magnitude < Hole - hull) return false;
            return true;
        }
    }

    /// <summary>
    /// Stage 76's moment: among all that machined metal, one plate cut by hand. MERIDIAN, in a ship's torch, uneven and still bright at the
    /// edges, and an arrow back the way you came. It comes level beside the lane, stays with you, and drops behind. Harmless.
    /// </summary>
    public sealed class HandCut : StageScene
    {
        const float In = 2.6f, Out = 7.2f;
        Transform plate;

        // Strokes on a grid 0 to 1 across and 0 to 1 up; each letter's strokes in the order a hand would cut them.
        static readonly Dictionary<char, float[][]> Strokes = new Dictionary<char, float[][]>
        {
            ['M'] = new[] { new[] { 0f, 0f, 0f, 1f, 0.5f, 0.35f, 1f, 1f, 1f, 0f } },
            ['E'] = new[] { new[] { 1f, 1f, 0f, 1f, 0f, 0f, 1f, 0f }, new[] { 0f, 0.52f, 0.75f, 0.52f } },
            ['R'] = new[] { new[] { 0f, 0f, 0f, 1f, 0.8f, 1f, 1f, 0.76f, 0.8f, 0.5f, 0f, 0.5f }, new[] { 0.45f, 0.5f, 1f, 0f } },
            ['I'] = new[] { new[] { 0.5f, 0f, 0.5f, 1f } },
            ['D'] = new[] { new[] { 0f, 0f, 0f, 1f, 0.6f, 1f, 1f, 0.7f, 1f, 0.3f, 0.6f, 0f, 0f, 0f } },
            ['A'] = new[] { new[] { 0f, 0f, 0.5f, 1f, 1f, 0f }, new[] { 0.2f, 0.4f, 0.8f, 0.4f } },
            ['N'] = new[] { new[] { 0f, 0f, 0f, 1f, 1f, 0f, 1f, 1f } }
        };

        public static void Pass(Game g) => Begin<HandCut>(g, "Hand-cut plate").Raise();

        void Raise()
        {
            plate = Node(transform, "Plate");
            Material face = Skins.Of(Surface.Plate, new Color(0.4f, 0.33f, 0.2f), 4f, 0.08f), steel = Skins.Of(Surface.Plate, new Color(0.46f, 0.45f, 0.42f), 2.4f, 0.08f), dark = Skins.Of(Surface.Plate, new Color(0.09f, 0.08f, 0.07f), 2f, 0.04f);
            Bit(plate, "Sheet", MeshKit.Box(P(25f, 11f, 0.7f)), face, P(0f, 0f, 0.4f));
            for (int s = -1; s <= 1; s += 2)
            {
                Bit(plate, "Bead", MeshKit.Box(P(25.8f, 0.7f, 1.2f)), steel, P(0f, s * 5.6f, 0.4f));
                Bit(plate, "End", MeshKit.Box(P(0.7f, 11.8f, 1.2f)), steel, P(s * 12.6f, 0f, 0.4f));
                Works("Hangars_BeamTall", 0.3f).Fill(0.9f, 7f, 0.9f).Put(plate, P(s * 9f, 9f, 0.4f));
            }
            // The machine's own holes run in rows top and bottom; the torch has gone straight across them.
            var punched = new Sculpt();
            for (int i = 0; i < 44; i++) for (int s = -1; s <= 1; s += 2) if ((i * 5 + s) % 3 != 0) punched.Box(P(-11.4f + i * 0.53f, s * 4.5f, 0.03f), P(0.3f, 0.5f, 0.06f));
            Forms.Put(plate, "Punched", punched, dark);

            var cut = new Sculpt();
            var slag = new Sculpt();
            const string word = "MERIDIAN";
            var random = new System.Random(76);
            float Off(float by) => ((float)random.NextDouble() - 0.5f) * by;
            void Stroke(Vector3[] p)
            {
                for (int i = 0; i + 1 < p.Length; i++)
                {
                    // A hand wavers: every stroke goes in short lengths, none quite in line.
                    Vector3 a = p[i];
                    int n = Mathf.Max(2, Mathf.CeilToInt((p[i + 1] - p[i]).magnitude / 0.7f));
                    for (int k = 1; k <= n; k++)
                    {
                        Vector3 b = Vector3.Lerp(p[i], p[i + 1], k / (float)n) + P(Off(0.1f), Off(0.1f), 0f);
                        slag.Beam(a, b, 0.5f + Off(0.16f));
                        cut.Beam(a + Vector3.back * 0.22f, b + Vector3.back * 0.22f, 0.2f + Off(0.05f));
                        if (k % 2 == 0) slag.Lump(b + P(Off(0.3f), -0.35f, -0.05f), P(0.14f, 0.3f, 0.12f), Quaternion.identity, 0.2f, 5, 4);
                        a = b;
                    }
                }
            }
            for (int i = 0; i < word.Length; i++)
                foreach (float[] s in Strokes[word[i]])
                {
                    var p = new Vector3[s.Length / 2];
                    float x = -10.6f + i * 2.12f, y = -0.35f + Off(0.4f), tall = 2.9f + Off(0.3f);
                    for (int k = 0; k < p.Length; k++) p[k] = P(x + s[k * 2] * 1.4f, y + s[k * 2 + 1] * tall, 0f);
                    Stroke(p);
                }
            Stroke(new[] { P(-8.5f, -2.2f, 0f), P(8.8f, -2f, 0f) });
            Stroke(new[] { P(6.6f, -0.8f, 0f), P(8.9f, -2f, 0f), P(6.4f, -3.5f, 0f) });
            Forms.Put(plate, "Slag", slag, dark);
            Forms.Put(plate, "Cut", cut, Look.Glow(new Color(1f, 0.82f, 0.55f), 1.7f));
            Step(0f);
        }

        protected override void Step(float dt)
        {
            float z = Age < In ? Mathf.Lerp(165f, 21f, Tunnel.EaseOut(Age / In)) : Age < Out ? 21f - (Age - In) * 0.9f : 16.9f - 24f * (Age - Out) * (Age - Out);
            if (z < -50f) { Destroy(gameObject); return; }
            // On the right-hand side and turned to you, so that the arrow points back past your wing.
            plate.localPosition = Bend(z) - Bend(0f) + new Vector3(20.5f, 3.5f, z);
            plate.localRotation = Quaternion.Euler(0f, 48f, 0f) * Quaternion.Euler(0f, 0f, 1.2f * Mathf.Sin(Age * 0.8f));
        }
    }
}
