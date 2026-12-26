using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Stage 65, THE UNDERPASS (RSG-T137): the freight road under the Cordon line. Low bridges come three at a time, high side, low side, high
    /// side, and there is an ammunition hauler ahead that has not seen you.
    /// </summary>
    static class UnderpassStage
    {
        public static LevelDef Level()
        {
            LevelDef l = StageKit.Open(65);
            // U: it comes down from the roof and you go under. O: it stands on the road and you go over. A space is a rest between two bursts.
            HazardStep Bridges(float delay, float gap, string rows) => new HazardStep().Add(delay, g => LowBridges.Create(g, gap, rows));

            l.Add(new WaveStep(new WaveSpec { Pattern = "GGTGGTGG", Streams = 2, SpinTurns = 1.4f, EnterTime = 2.6f, FormationSpin = 0.3f, DiveEvery = 2.1f, FireEvery = 2.5f, ShotSpeed = 17.5f, TimeLimit = 15f }));
            l.Add(new BannerStep("", "Low bridges, sets of three - trust the lamps", 2.3f));
            l.Add(Bridges(0.1f, 0.95f, "OUO UOU"));
            l.Add(new WaveStep(new WaveSpec { Pattern = "TGGTGGTGGTGG", Also = "Charger Strafer", Streams = 3, SpinTurns = -1.5f, EnterTime = 2.4f, FormationSpin = 0.35f, DiveEvery = 1.8f, FireEvery = 2.3f, ShotSpeed = 18f, TimeLimit = 16f }));
            // The moment: in the hauler's wake, with his drive flare all over the glass.
            l.Add(new SceneStep(g => HaulersWake.Create(g), 10.5f));
            l.Add(new BannerStep("", "More bridges, and they are closer together", 1.8f));
            l.Add(new TogetherStep(
                Bridges(0.4f, 0.88f, "OUO OUO UOU"),
                new WaveStep(new WaveSpec { Pattern = "BGGB", Also = "Flanker", Streams = 2, SpinTurns = 1.3f, EnterTime = 2.8f, FormationSpin = 0.28f, DiveEvery = 2.8f, FireEvery = 3f, ShotSpeed = 17f, TimeLimit = 15f })));
            StageKit.Breather(l, "The road opens out - free points", 1.7f);
            l.Add(Bridges(0.1f, 0.82f, "UOU OUO UOUOU"));
            l.Add(new WaveStep(new WaveSpec { Pattern = "GTGGBGGTGGBGGTG", Also = "Carrier Charger", Streams = 4, SpinTurns = 1.7f, TwoRings = true, EnterTime = 2.4f, FormationSpin = 0.4f, DiveEvery = 1.6f, FireEvery = 1.9f, ShotSpeed = 18.5f, TimeLimit = 20f }));
            StageKit.BossFight(l, 65, "Something very long is braking ahead of you");
            return l;
        }
    }

    /// <summary>
    /// Bridges built too low over the freight road. One hangs its girders from the roof, the next stands on the road; each fills the whole of its side
    /// and leaves the other. A row of clearance lamps burns along the edge you have to clear.
    /// </summary>
    public sealed class LowBridges : Works9
    {
        sealed class Span { public bool Under; public float Cut, Tilt; }
        static readonly Color Lamp = new Color(1f, 0.62f, 0.2f), Clear_ = new Color(0.45f, 1f, 0.75f);
        protected override float Deep => 3.4f;
        protected override float Early => 0.8f;
        protected override float Long => 5f;

        public static LowBridges Create(Game g, float gap, string rows)
        {
            var b = Begin<LowBridges>(g, "Low Bridges");
            float speed = Mathf.Max(1f, Brine.Rail), at = 0f;
            int n = 0, leg = 0;
            foreach (char c in rows)
            {
                if (c == ' ') { at += 1.5f; leg++; continue; }
                b.Rows.Add(new Row { S = First + 6f + at * speed, N = n, Leg = leg * 10 + n, Own = new Span { Under = c == 'U', Cut = 2f - 0.6f * (n % 3), Tilt = (n * 7 % 5 - 2) * 4f } });
                at += gap; n++;
            }
            foreach (bool under in new[] { true, false }) Destroy(b.Bridge(under, b.transform).gameObject);
            return b;
        }

        /// <summary>One bridge with the edge you must clear at y 0 and all of it above that: a box girder with a deck, its web plated in, pipes and
        /// signs slung on the near face. The one on the road is this turned over, with piers for hangers.</summary>
        Transform Bridge(bool under, Transform on) => Copy(under ? "span" : "stand", on, t =>
        {
            Material stone = Skins.Of(Surface.Plate, new Color(0.3f, 0.3f, 0.34f), 5f, 0.05f), steel = Skins.Of(Surface.Plate, new Color(0.24f, 0.25f, 0.3f), 2.4f, 0.04f), rust = Skins.Of(Surface.Plate, new Color(0.36f, 0.2f, 0.13f), 2f, 0.05f), stripe = Skins.Of(Surface.Hazard, new Color(0.8f, 0.55f, 0.15f), 2.4f, 0.16f);
            const float half = 21f;
            MeshKit.Child(t, "Web", MeshKit.Box(new Vector3(half * 2f, 6.6f, 2.6f)), stone, new Vector3(0f, 3.7f, 0f), Vector3.zero);
            MeshKit.Child(t, "Flange", MeshKit.Box(new Vector3(half * 2f, 0.7f, 4.4f)), steel, new Vector3(0f, 0.55f, 0f), Vector3.zero);
            MeshKit.Child(t, "Edge", MeshKit.Box(new Vector3(half * 2f, 0.8f, 0.2f)), stripe, new Vector3(0f, 0.55f, -2.3f), Vector3.zero);
            MeshKit.Child(t, "Deck", MeshKit.Box(new Vector3(half * 2f, 0.9f, 6f)), steel, new Vector3(0f, 7.3f, 0f), Vector3.zero);
            for (int i = 0; i <= 12; i++)
            {
                float x = (i - 6f) * 3.4f;
                MeshKit.Child(t, "Stiffener", MeshKit.Box(new Vector3(0.5f, 6f, 0.9f)), steel, new Vector3(x, 3.8f, -1.6f), Vector3.zero);
                if (i < 12) MeshKit.Child(t, "Brace", MeshKit.Box(new Vector3(0.32f, 6.4f, 0.5f)), rust, new Vector3(x + 1.7f, 3.9f, -1.5f), new Vector3(0f, 0f, i % 2 == 0 ? 28f : -28f));
            }
            for (int k = 0; k < 3; k++)
            {
                float y = 5.7f - 0.75f * k;
                MeshKit.Child(t, "Pipe", Foundry.Rod("low bridge pipe" + k, 7, 0.26f - 0.05f * k, 0.26f - 0.05f * k, new Vector3(-half, y, -2.4f), new Vector3(-6f, y - 0.12f, -2.5f), new Vector3(7f, y + 0.1f, -2.4f), new Vector3(half, y, -2.4f)), k == 1 ? rust : steel, Vector3.zero, Vector3.zero);
            }
            // What holds it up, or holds it down.
            for (int s = -1; s <= 1; s += 2)
            {
                MeshKit.Child(t, "Pier", Foundry.Hull("low bridge pier", new Foundry.Rib(0f, 4.2f, 4.4f, 0.6f), new Foundry.Rib(3f, 3f, 3.4f, 0.5f), new Foundry.Rib(14f, 3.4f, 3.8f, 0.6f)), stone, new Vector3(s * 12f, 7.4f, 0f), new Vector3(-90f, 0f, 0f));
                MeshKit.Child(t, "Haunch", MeshKit.Box(new Vector3(8f, 1.2f, 2.6f)), steel, new Vector3(s * 15f, 10.6f, 0f), new Vector3(0f, 0f, s * 38f));
            }
            Smith.Of("SpaceExcalibur_Armor_01", rust).Fill(0.7f, 2.6f, 5f).Put(t, new Vector3(-4f, 3.6f, -2.2f), new Vector3(0f, 90f, 0f));
            Smith.Of("SpaceExcalibur_Armor_02", steel).Fill(0.7f, 2.4f, 4f).Put(t, new Vector3(5f, 3.4f, -2.2f), new Vector3(0f, 90f, 0f));
        });

        protected override void Build(Row r)
        {
            var s = (Span)r.Own;
            Transform b = Bridge(s.Under, r.T);
            float flip = s.Under ? 0f : 180f;
            b.localRotation = Quaternion.Euler(0f, 0f, s.Tilt + flip);
            b.localPosition = b.localRotation * new Vector3(0f, -s.Cut, 0f);
            for (int i = 0; i < 9; i++)
            {
                var at = new Vector3((i - 4f) * 2.5f, 0.5f, -2.5f);
                MeshKit.Child(b, "Clearance Lamp", MeshKit.Prism(8, 0.24f, 0.16f), Look.Glow(Lamp, 2.6f), at, Vector3.zero);
                if (i % 2 == 0) Lastlight.Glow(b, at + Vector3.back * 0.3f, Lamp, 4.6f, 0.6f);
            }
            // And over the way through, green, on two short stalks: this side.
            for (int e = -1; e <= 1; e += 2)
            {
                var at = new Vector3(e * 13.4f, -1.6f, -2.2f);
                MeshKit.Child(b, "Stalk", MeshKit.Box(new Vector3(0.24f, 2.4f, 0.24f)), Look.Lit(new Color(0.2f, 0.21f, 0.24f)), new Vector3(e * 13.4f, -0.6f, -2f), Vector3.zero);
                MeshKit.Child(b, "Go Lamp", MeshKit.Prism(8, 0.42f, 0.2f), Look.Glow(Clear_, 2.6f), at, Vector3.zero);
                Lastlight.Glow(b, at + Vector3.back * 0.3f, Clear_, 7f, 0.7f);
            }
        }

        /// <summary>How far past the edge you must clear this is: above nought is inside the bridge.</summary>
        static float Inside(Span s, Vector2 p)
        {
            float a = (s.Tilt + (s.Under ? 0f : 180f)) * Mathf.Deg2Rad;
            return -p.x * Mathf.Sin(a) + p.y * Mathf.Cos(a) + s.Cut;
        }

        protected override bool Hits(Row r, Vector2 p, float hull, float later) => Inside((Span)r.Own, p) > -Clear(hull);

        /// <summary>The nearer end of its open side.</summary>
        protected override float Lane(Row r, float t, float from)
        {
            for (int i = 0; i <= 40; i++)
                for (int s = -1; s <= 1; s += 2)
                {
                    float a = from + s * i * Mathf.PI / 40f;
                    if (!Hits(r, Brine.At(a, Tunnel.RingRadius), HullHalf + 0.1f, t)) return Tunnel.Wrap(a);
                }
            return float.NaN;
        }
    }

    /// <summary>
    /// The moment of stage 65. You come up behind an ammunition hauler and stay there: racks of siege shells on both sides of his spine, three
    /// drives in a row across his stern, and their light all over your glass. Then his lane parts from yours.
    /// </summary>
    public sealed class HaulersWake : StageScene
    {
        const float All = 10.5f, Near = 29f;
        static readonly Color Flare = new Color(1f, 0.2f, 0.07f);
        readonly Transform[] drives = new Transform[3], wash = new Transform[34];
        readonly Vector3[] lane = new Vector3[34];
        MeshRenderer glare, bloom;
        Transform hauler;

        public static void Create(Game g) { HaulersWake s = Begin<HaulersWake>(g, "Haulers Wake"); s.Build(); }

        void Build()
        {
            hauler = Smith.Node(transform, "Hauler");
            Material hull = Smith.Plate(new Color(0.24f, 0.25f, 0.29f), 3f), dark = Smith.Plate(new Color(0.12f, 0.12f, 0.14f), 2f), brass = Smith.Plate(new Color(0.48f, 0.33f, 0.14f), 1.4f), paint = Skins.Of(Surface.Hazard, new Color(0.75f, 0.45f, 0.12f), 2f, 0.12f);
            Smith.Bit(hauler, "Spine", Foundry.Hull("wake spine", Smith.Rib(0f, 9f, 5f, 1.2f), Smith.Rib(3f, 10f, 5.6f, 1.4f), Smith.Rib(6f, 4.4f, 4.6f, 1f), Smith.Rib(38f, 4.4f, 4.6f, 1f), Smith.Rib(41f, 8f, 6f, 1.4f), Smith.Rib(49f, 5f, 4f, 1f)), hull);
            for (int s = -1; s <= 1; s += 2)
            {
                // Shells as long as a fighter, nose out, two high, in cradles.
                for (int i = 0; i < 9; i++)
                    for (int k = 0; k < 2; k++)
                    {
                        var at = new Vector3(s * 4.6f, 1.5f - 2.7f * k, 9f + 3.2f * i);
                        Smith.Bit(hauler, "Shell", Foundry.Lathe("wake shell", 12, new Vector2(-2.3f, 0f), new Vector2(-2.3f, 1.05f), new Vector2(-1.9f, 1.2f), new Vector2(-1.7f, 1.08f), new Vector2(1.1f, 1.12f), new Vector2(2.3f, 0.72f), new Vector2(3.3f, 0f)), k == 0 ? brass : dark, at, new Vector3(0f, s * 90f, 0f));
                        Smith.Bit(hauler, "Cradle", MeshKit.Box(new Vector3(3.6f, 0.4f, 2.7f)), dark, at + new Vector3(-s * 0.5f, -1.28f, 0f));
                    }
                Smith.Bit(hauler, "Rail", MeshKit.Box(new Vector3(0.5f, 6f, 31f)), hull, new Vector3(s * 7.4f, 0.2f, 22f));
                Smith.Of("SpaceExcalibur_Armor_01", hull).Fill(1f, 4f, 7f).Mirror(s < 0).Put(hauler, new Vector3(s * 5.6f, 0f, 3.6f));
                Smith.Bit(hauler, "Bumper", MeshKit.Box(new Vector3(4f, 0.6f, 0.5f)), paint, new Vector3(s * 3f, -3.2f, -0.4f));
                Smith.Bit(hauler, "Tail Lamp", MeshKit.Box(new Vector3(1f, 0.4f, 0.2f)), Look.Glow(new Color(1f, 0.15f, 0.1f), 2.4f), new Vector3(s * 4.3f, 2.4f, -0.2f));
            }
            for (int i = 0; i < 3; i++)
            {
                float x = (i - 1) * 3f;
                Smith.Bit(hauler, "Nozzle", Foundry.Lathe("wake nozzle", 18, new Vector2(1.4f, 0.8f), new Vector2(0f, 1.3f), new Vector2(-1.4f, 1.36f), new Vector2(-1.4f, 1.16f), new Vector2(0f, 1f), new Vector2(0.9f, 0f)), dark, new Vector3(x, -0.4f, 0f));
                drives[i] = Exhaust.Make(hauler, 1.15f, 7f, Flare, new Vector3(x, -0.4f, -1.2f), Quaternion.identity);
            }
            Kitbash.Join(hauler, drives);
            bloom = MeshKit.Child(transform, "Bloom", Look.HaloCard, Look.Halo(Flare, 1f), Vector3.zero, Vector3.zero).GetComponent<MeshRenderer>();
            // On the glass itself, just in front of the camera.
            glare = MeshKit.Child(transform, "Glare", Look.HaloCard, Look.Halo(Flare, 1f), new Vector3(0f, 0f, 3f), Vector3.zero, 70f).GetComponent<MeshRenderer>();
            for (int i = 0; i < wash.Length; i++)
            {
                wash[i] = MeshKit.Child(transform, "Spark", Signals.Bead, Look.Halo(i % 3 == 0 ? new Color(1f, 0.6f, 0.25f) : Flare, 1.4f), Vector3.zero, Vector3.zero).transform;
                lane[i] = new Vector3(i * 2.4f, 2.2f + 9f * Mathf.Repeat(i * 0.618f, 1f), Mathf.Repeat(i * 0.377f, 1f));
            }
            Step(0f);
        }

        protected override void Step(float dt)
        {
            if (Age >= All) { Destroy(gameObject); return; }
            // You catch him up, sit there, and then his lane goes off to the right and down a ramp.
            float close = Tunnel.EaseInOut(Mathf.Clamp01(Age / 3.2f)), part = Mathf.Max(0f, Age - 7.6f), z = Mathf.Lerp(165f, Near, close) + 24f * part * part;
            float red = Mathf.SmoothStep(0f, 1f, (Age - 1.6f) / 2f) * Mathf.SmoothStep(0f, 1f, (8.9f - Age) / 1.4f), flick = 0.9f + 0.06f * Mathf.Sin(Age * 31f) + 0.04f * Mathf.Sin(Age * 53f);
            hauler.localPosition = Bend(z) * Mathf.Clamp01((z - 30f) / 40f) + new Vector3(0.5f * Mathf.Sin(Age * 0.9f) + 11f * part * part, 0.4f * Mathf.Sin(Age * 1.3f) - 2.4f * part * part, z);
            hauler.localRotation = Quaternion.Euler(3f * part, 0.8f * Mathf.Sin(Age * 0.7f) + 9f * part, 1.2f * Mathf.Sin(Age * 0.9f) - 5f * part);
            foreach (Transform d in drives) d.localScale = new Vector3(1f, 1f, flick * (1f + 0.4f * Mathf.Clamp01(part)));
            Vector3 stern = hauler.localPosition + Vector3.back * 3f;
            bloom.transform.localPosition = stern;
            bloom.transform.localScale = new Vector3(44f, 30f, 1f);
            Look.Fade(bloom, Flare * (0.75f * red * flick), Color.black, 0.999f);
            Look.Fade(glare, Flare * (0.2f * red * flick), Color.black, 0.999f);
            for (int i = 0; i < wash.Length; i++)
            {
                // Out of his drives, past you on all sides.
                float u = Mathf.Repeat(Age * 1.5f + lane[i].z, 1f), a = lane[i].x + 0.5f * u;
                Vector3 p = Vector3.Lerp(stern + new Vector3(2.4f * Mathf.Cos(a), 0.8f * Mathf.Sin(a)), new Vector3(Mathf.Cos(a) * lane[i].y * 1.5f, Mathf.Sin(a) * lane[i].y * 1.5f, -14f), u);
                wash[i].localPosition = p;
                wash[i].localRotation = Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg + 90f);
                float k = red * Mathf.Sin(u * Mathf.PI);
                wash[i].localScale = new Vector3(0.16f, 1f, 3.4f) * Mathf.Max(0.001f, k);
            }
        }
    }
}
