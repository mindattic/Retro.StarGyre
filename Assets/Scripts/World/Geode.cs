using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Inside a stone that grew crystal instead of filling up (RSG-T254, stage 18). The Druse is a split geode miles long: a rind of
    /// banded agate, cut through at the top where the sky shows, and everything under it lined with violet points that lean in at
    /// the lane, down to the Heart, one burst of crystal with light in it. The Beams are a cavern where the same stone has had
    /// longer, and grown shafts as thick as a ship, crossing from wall to wall. The Agate is where it did fill: smooth walls ringed
    /// like cut stone, round a last hollow. Every few seconds a note goes down the place and the crystal answers it with light.
    /// </summary>
    public sealed class Geode : Parted
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() => Biomes.Add<Geode>(Scenery.Geode, new Biome
        {
            FogStart = 28f, FogEnd = 158f, Natural = Kin.Crystal, Beams = Kin.Crystal, Room = 12f,
            Round = new Surrounds.Place { Banks = 20, Thick = 0.2f, Size = 22f, Tint = 0.3f, From = 205f, To = 335f }
        });

        const float Period = Span * 0.5f, Tip = 14.6f, NoteEvery = 5.2f, NoteSpeed = 64f;
        const int Bands = 5, Glasses = 4, Stones = 7;

        protected override int PartOf(int stage) => 0;
        protected override Variant[] Variants() => new[]
        {
            new Variant { Name = "The Druse", Rows = Druse, Air = DruseAir, Landmark = Heart, Moves = Answer, Closed = true },
            new Variant { Name = "The Beams", Rows = Beams, Air = BeamsAir, Landmark = Crossing, Moves = Answer, Closed = true },
            new Variant { Name = "The Agate", Rows = Agate, Air = AgateAir, Landmark = Hollow, Moves = Answer, Closed = true }
        };

        readonly Material[] band = new Material[Bands], polish = new Material[Stones], glass = new Material[Glasses];
        Material rind, floor;
        Material[] tones, core;
        sealed class Voice { public Item It; public readonly List<MeshRenderer> R = new List<MeshRenderer>(); public readonly List<int> Kind = new List<int>(); }
        readonly List<Voice> voices = new List<Voice>();
        MeshRenderer glow;

        // Violet comes from the fog's own colour, so that a stage's palette still rules it; it stays well under the crystal that kills.
        static Color Violet(Theme t) { Color.RGBToHSV(t.Fog, out float h, out float s, out _); return Color.HSVToRGB(h, Mathf.Clamp01(s * 0.72f), 0.62f); }
        static Color Agate(Theme t, int i)
        {
            Color violet = Violet(t);
            Color.RGBToHSV(violet, out float h, out float s, out _);
            Color rose = Color.HSVToRGB(Mathf.Repeat(h + 0.17f, 1f), s * 0.78f, 0.62f), milk = Color.Lerp(Color.HSVToRGB(Mathf.Repeat(h + 0.12f, 1f), 0.2f, 0.7f), t.Rock, 0.12f);
            switch (i)
            {
                case 0: return violet * 0.24f;
                case 1: return violet * 0.46f;
                case 2: return Color.Lerp(violet, rose, 0.5f) * 0.6f;
                case 3: return rose * 0.66f;
                case 4: return Color.Lerp(rose, milk, 0.55f) * 0.66f;
                case 5: return milk * 0.66f;
                default: return Color.Lerp(milk, t.Accent, 0.5f) * 0.74f;
            }
        }
        static Color Glass(Theme t, int i) => i == 3 ? Color.Lerp(Violet(t), t.Accent, 0.55f) * 0.5f : Color.Lerp(Violet(t) * (0.26f + 0.13f * i), t.Rock, 0.12f);

        protected override void Mix()
        {
            rind = Solid(t => Color.Lerp(t.Rock, t.Background, 0.35f) * 0.6f, 0.05f, Surface.Rock, 14f);
            floor = Solid(t => Color.Lerp(t.Rock, Violet(t), 0.3f) * 0.42f, 0.07f, Surface.Stone, 12f);
            // The same stone where it is whole and polished. Light goes into it and comes back coloured, so its colour is mostly its own
            // light, with clouds and flaws hung in it and a wet shine on top.
            for (int i = 0; i < Stones; i++)
            {
                int n = i;
                polish[i] = Veined(Solid(t => Agate(t, n), 0.3f, Surface.Ice, 44f), t => Agate(t, n) * 0.3f);
                polish[i].SetFloat("_Relief", 0.12f);
                polish[i].SetFloat("_Gloss", 1f);
                polish[i].SetFloat("_Calm", 3f);
            }
            for (int i = 0; i < Bands; i++)
            {
                float u = i / (Bands - 1f);
                band[i] = Solid(t => Color.Lerp(Color.Lerp(t.Rock, Violet(t), 0.4f) * 0.34f, Color.Lerp(Violet(t), Color.white, 0.35f) * 0.44f, u), 0.12f + 0.08f * u, Surface.Stone, 26f);
                band[i].SetFloat("_Calm", 3f);
            }
            for (int i = 0; i < Glasses; i++)
            {
                int n = i;
                glass[i] = Veined(Solid(t => Glass(t, n), 0.22f, Surface.Ice, 7f + 3f * i), t => Color.Lerp(Violet(t), t.Accent, 0.5f) * 0.22f);
            }
            tones = Tones(8, (t, u) => Color.Lerp(Color.Lerp(t.Background, t.Fog, 0.45f), Color.Lerp(Violet(t), t.Accent, 0.5f * u), u * (0.35f + 0.65f * u)));
            core = Tones(4, (t, u) => Color.Lerp(Color.Lerp(Violet(t), t.Accent, 0.4f) * 0.8f, Color.Lerp(t.Accent, Color.white, 0.45f) * 1.35f, u));
        }

        /// <summary>Stand something that answers the note.</summary>
        Item Sing(Made m, Vector3 at, float yaw)
        {
            Item it = Stand(m, at, yaw);
            var v = new Voice { It = it };
            foreach (MeshRenderer r in it.T.GetComponentsInChildren<MeshRenderer>())
            {
                int k = System.Array.IndexOf(glass, r.sharedMaterial);
                if (k < 0) continue;
                v.R.Add(r);
                v.Kind.Add(k);
            }
            voices.Add(v);
            return it;
        }

        void Answer(float dt, float speed)
        {
            // It starts behind you and runs on ahead, rising sharply and dying slowly.
            float front = Back - 10f + Mathf.Repeat(Clock, NoteEvery) * NoteSpeed;
            foreach (Voice v in voices)
            {
                if (!v.It.T.gameObject.activeSelf) continue;
                float late = front - v.It.Pos.z, ring = late < 0f ? Ease(-9f, 0f, late) : 1f - Ease(0f, 75f, late);
                for (int i = 0; i < v.R.Count; i++)
                {
                    Color c = Glass(Shown, v.Kind[i]), light = Color.Lerp(c, Color.Lerp(Violet(Shown), Shown.Accent, 0.45f), 0.6f * ring);
                    c.a = 1f;
                    Look.Fade(v.R[i], c, light * (0.22f + 0.5f * ring), 0.999f);
                }
            }
            // The far end is the last to hear it.
            float heard = Mathf.Repeat(Clock - (FarOff - Back) / NoteSpeed, NoteEvery);
            Lit(glow, Color.Lerp(Shown.Accent, Violet(Shown), 0.35f), 0.42f + 0.4f * Ease(0f, 0.15f, heard) * (1f - Ease(0.15f, 2.4f, heard)));
        }

        // ---------------------------------------------------------------- the druse

        /// <summary>How far out the rind lies: lumpy, as a thing that grew from many centres is.</summary>
        static float Shell(float a, float z)
        {
            float u = z / Period * Tunnel.TwoPi;
            return 26f + 2.2f * Mathf.Sin(a * 3f + u) + 1.6f * Mathf.Sin(a * 5f - u * 2f + 1f) + 3f * Mathf.Sin(u * 2f + 0.6f) * Mathf.Cos(a);
        }

        async void Druse()
        {
            const int rows = 22, around = 26, cut = 7;
            const float gap = 0.34f;
            // Down one cut edge of the split, round the inside, and up the other.
            await Slices.Breath;
            Loft("Rind", Period, rows, r =>
            {
                float z = r * Period / rows, u = z / Period * Tunnel.TwoPi, wide = gap + 0.12f * Mathf.Sin(u * 2f) + 0.06f * Mathf.Sin(u * 5f + 1f);
                var p = new Vector2[around + 1 + cut * 2];
                for (int i = 0; i < p.Length; i++)
                {
                    int k = Mathf.Clamp(i - cut, 0, around), beyond = i < cut ? cut - i : Mathf.Max(0, i - cut - around);
                    float a = Mathf.PI * 0.5f + wide + (Tunnel.TwoPi - wide * 2f) * k / around, f = Shell(a, z);
                    // The bands of the agate are close together near the crystal and broad toward the outside.
                    float outward = beyond * (1.6f + 0.55f * beyond);
                    p[i] = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * f + new Vector2(Mathf.Cos(a) * 0.35f, 1f).normalized * outward;
                }
                return p;
            }, new[] { rind, band[0], band[1], band[2], band[3], band[4] }, (r, e) =>
            {
                int beyond = e < cut ? cut - 1 - e : e >= around + cut ? e - around - cut : -1;
                return beyond < 0 ? 0 : beyond == cut - 1 ? 0 : 1 + new[] { 4, 1, 3, 0, 2, 1 }[beyond];
            }, 1f);
            var linings = new[] { Lining(0), Lining(1), Lining(2) };
            await Slices.Breath;
            for (int i = 0; i < 16; i++) Sing(linings[i % 3], new Vector3(0f, 0f, (i + 0.5f) * Span / 16f), i / 3 % 2 * 180f);
            var sprays = new[] { Spray(0), Spray(1) };
            for (int i = 0; i < 12; i++)
            {
                await Slices.Breath;
                float a = -2.9f + 2.7f * Hash(i, 10) + (i % 2 == 0 ? 0f : 0.1f);
                Item it = Sing(sprays[i % 2], new Vector3(Mathf.Cos(a) * 25f, Mathf.Sin(a) * 25f, (i + Hash(i, 11)) * Span / 12f), 0f);
                Turned(it, Quaternion.FromToRotation(Vector3.up, new Vector3(-Mathf.Cos(a), -Mathf.Sin(a), 0f)));
            }
        }

        /// <summary>An aimed thing keeps the turn it had when it was stood, so what must lie another way carries it inside.</summary>
        static void Turned(Item it, Quaternion q)
        {
            for (int i = 0; i < it.T.childCount; i++) it.T.GetChild(i).localRotation = q;
        }

        /// <summary>The crystals of one bay: a crowd of points from the rind, small ones between large, none reaching the lane.</summary>
        Made Lining(int kind)
        {
            var c = new Cast();
            const float half = Span / 32f;
            for (int i = 0; i < 118; i++)
            {
                float h = Hash(i, kind + 20), a = Mathf.PI * 0.5f + 0.42f + (Tunnel.TwoPi - 0.84f) * ((i * 0.618034f + kind * 0.21f) % 1f), z = -half + 2f * half * Hash(i, kind + 23);
                bool great = i % 9 == 0;
                float r = great ? 1.1f + 0.7f * h : 0.35f + 0.5f * h, tall = great ? 9f + 5f * h : 3.2f + 4.4f * h;
                var foot = new Vector3(Mathf.Cos(a) * 28.5f, Mathf.Sin(a) * 28.5f, z);
                Vector3 way = new Vector3(-Mathf.Cos(a) + 0.8f * (Hash(i, kind + 26) - 0.5f), -Mathf.Sin(a) + 0.8f * (Hash(i, kind + 29) - 0.5f), 0.9f * (Hash(i, kind + 32) - 0.5f)).normalized;
                while (tall > 1f && Flat(foot + way * tall) < Tip) tall -= 0.6f;
                Crystal(c[glass[great ? 2 : i % 7 == 0 ? 3 : i % 2]], foot, way, r, tall);
            }
            return c.Done("crystal lining");
        }
        static float Flat(Vector3 v) => Mathf.Sqrt(v.x * v.x + v.y * v.y);

        /// <summary>A rosette standing on the rind, grown up along y.</summary>
        Made Spray(int kind)
        {
            var c = new Cast();
            for (int i = 0; i < 15; i++)
            {
                float a = i * 2.4f, lean = i == 0 ? 0f : 0.25f + 0.85f * i / 15f, tall = (8.6f - 0.3f * i) * (0.8f + 0.3f * Hash(i, kind + 40));
                Crystal(c[glass[i % 4 == 0 ? 3 : 1 + i % 2]], new Vector3(Mathf.Cos(a) * 0.5f, -3f, Mathf.Sin(a) * 0.5f), new Vector3(Mathf.Cos(a) * lean, 1f, Mathf.Sin(a) * lean * 0.8f), (1.05f - 0.03f * i) * (0.7f + 0.4f * Hash(i, kind + 43)), tall + 1.6f);
            }
            return c.Done("crystal spray");
        }

        async void DruseAir()
        {
            for (int i = 0; i < 9; i++)
                Wisp(true, i, new Vector3(2.5f * Mathf.Sin(i * 2f), 17f, (i + 0.5f) * Span / 9f), new Vector3(0f, 0f, 9f * Mathf.Sin(i * 1.7f)), new Vector2(8f, 40f), 0.09f, t => Color.Lerp(t.Accent, Violet(t), 0.4f));
            await Slices.Breath;
            for (int i = 0; i < 14; i++)
                Wisp(true, i, Around(3.4f + 2.6f * Hash(i, 50), 17f, i * Span / 14f), default, new Vector2(15f, 12f), 0.12f, Violet);
        }

        /// <summary>The Heart: a ball of points grown out of one place in every direction, light standing in the middle of it.</summary>
        Transform Heart()
        {
            Transform end = Node("The Heart", Vector3.zero);
            Mouth(end, tones, new Vector2(0f, 1f), a => 17f + 2.4f * Mathf.Abs(Mathf.Sin(a * 4f)) + 1.8f * Mathf.Sin(a * 3f + 1f), 6f, 0.7f, 40, 60);
            // Points round the rim of the mouth, dark against the light.
            var rim = new Sculpt();
            for (int i = 0; i < 70; i++)
            {
                float a = i * Tunnel.TwoPi / 70f + 0.05f * Hash(i, 61), r = 21f + 2f * Hash(i, 62);
                Crystal(rim, new Vector3(Mathf.Cos(a) * r, 1f + Mathf.Sin(a) * r, -1f), new Vector3(-Mathf.Cos(a) + 0.5f * (Hash(i, 63) - 0.5f), -Mathf.Sin(a) + 0.5f * (Hash(i, 64) - 0.5f), -0.5f), 0.7f + 0.8f * Hash(i, 65), 4f + 5f * Hash(i, 66));
            }
            Relief(end, rim.Done("heart rim"), tones, new Vector3(0f, 0f, 0.2f) + Vector3.down, 0.2f);
            var points = new Sculpt();
            const int n = 74;
            for (int i = 0; i < n; i++)
            {
                float y = 1f - 2f * (i + 0.5f) / n, ring = Mathf.Sqrt(1f - y * y), a = i * 2.39996f;
                var way = new Vector3(Mathf.Cos(a) * ring, y, Mathf.Sin(a) * ring);
                if (way.z > 0.55f) continue;                      // the far side of it is never seen
                Crystal(points, new Vector3(0f, 1f, 6f) + way * 2f, way, 1.05f + 0.6f * Hash(i, 67), 7.5f + 6f * Hash(i, 68) * Hash(i, 69));
            }
            Relief(end, points.Done("heart"), tones, new Vector3(-0.4f, 0.8f, -0.5f), -0.12f);
            Relief(end, new Sculpt().Lump(new Vector3(0f, 1f, 6f), Vector3.one * 5.4f, Quaternion.identity, 0.1f, 12, 8).Done("heart light"), core, new Vector3(0f, 0.4f, -1f), -0.1f);
            Back2(end, 24f, 16f);
            glow = Flare(end, new Vector3(0f, 1f, -9f), new Vector3(58f, 58f, 1f));
            return end;
        }

        /// <summary>What shows through a mouth beyond the thing in it: a lit wall, brightest at its middle.</summary>
        void Back2(Transform end, float r, float z)
        {
            var kits = new MeshKit[4];
            for (int i = 0; i < 4; i++)
            {
                kits[i] = new MeshKit();
                float from = r * (3 - i) / 4f, to = r * (4 - i) / 4f;
                for (int k = 0; k < 30; k++)
                {
                    float a = k * Tunnel.TwoPi / 30f, b = (k + 1) * Tunnel.TwoPi / 30f;
                    float f0 = from * (1f + 0.16f * (Hash(k, i + 90) - 0.5f)), f1 = from * (1f + 0.16f * (Hash((k + 1) % 30, i + 90) - 0.5f)), t0 = to * (1f + 0.16f * (Hash(k, i + 89) - 0.5f)), t1 = to * (1f + 0.16f * (Hash((k + 1) % 30, i + 89) - 0.5f));
                    kits[i].Quad(new Vector3(Mathf.Cos(a) * f0, 1f + Mathf.Sin(a) * f0, z), new Vector3(Mathf.Cos(b) * f1, 1f + Mathf.Sin(b) * f1, z), new Vector3(Mathf.Cos(b) * t1, 1f + Mathf.Sin(b) * t1, z), new Vector3(Mathf.Cos(a) * t0, 1f + Mathf.Sin(a) * t0, z), Vector3.back);
                }
                MeshKit.Child(end, "Beyond", kits[i].Build("beyond"), tones[3 + i], Vector3.zero, Vector3.zero);
            }
        }

        // ---------------------------------------------------------------- the beams

        async void Beams()
        {
            const int rows = 20, around = 30;
            // A cavern of plain grey rock, so that the shafts are the thing.
            await Slices.Breath;
            Loft("Cavern", Period, rows, r =>
            {
                var p = new Vector2[around + 1];
                float u = r * Tunnel.TwoPi / rows;
                for (int k = 0; k <= around; k++)
                {
                    int m = k % around;
                    float a = m * Tunnel.TwoPi / around, f = 37f + 4f * Mathf.Sin(a * 2f + u) + 3f * Mathf.Sin(a * 5f - u * 2f) + 3f * Hash(m, r % rows + 100);
                    p[k] = new Vector2(Mathf.Cos(a) * f, Mathf.Max(Mathf.Sin(a) * f, -29f + 2f * Hash(m, r % rows + 130)));
                }
                return p;
            }, new[] { rind, floor }, (r, e) => e > around * 0.58f && e < around * 0.92f ? 1 : 0, 1f);
            await Slices.Breath;
            for (int i = 0; i < 26; i++) Sing(Shaft(i), new Vector3(0f, 0f, (i + 0.4f * Hash(i, 160)) * Span / 26f), 0f);
            var beds = new[] { Bed(0), Bed(1), Bed(2) };
            await Slices.Breath;
            for (int i = 0; i < 15; i++) Sing(beds[i % 3], new Vector3(0f, 0f, (i + 0.3f) * Span / 15f), i % 2 * 180f);
        }

        /// <summary>One great shaft across the cavern on a chord that clears the lane, bevelled at its ends, with lesser ones grown off it.</summary>
        Made Shaft(int i)
        {
            var c = new Cast();
            float a = i * 2.39996f + 0.5f * Hash(i, 161), r = 1.3f + 1.7f * Hash(i, 162) * Hash(i, 163) + (i % 5 == 0 ? 1f : 0f), off = 15.4f + r + 7f * Hash(i, 164), slant = 0.45f * (Hash(i, 165) - 0.5f);
            var near = new Vector3(Mathf.Cos(a) * off, Mathf.Sin(a) * off, 0f);
            Vector3 way = new Vector3(-Mathf.Sin(a), Mathf.Cos(a), slant).normalized;
            const float reach = 36f;
            int kind = i % 4 == 3 ? 3 : 1 + i % 2;
            Sculpt s = c[glass[kind]];
            s.Tube(new[] { near - way * reach, near + way * (reach * (0.2f + 0.4f * Hash(i, 166))), near + way * reach }, new[] { r, r * 0.97f, r * 0.9f }, 6);
            // Steps of growth along its faces.
            for (int k = 0; k < 4; k++)
            {
                float at = -20f + 40f * Hash(i, k + 167);
                c[glass[(kind + 1) % 3]].Tube(new[] { near + way * at, near + way * (at + 3f + 5f * Hash(i, k + 171)) }, new[] { r * 1.07f, r * 1.07f }, 6);
            }
            for (int k = 0; k < 6; k++)
            {
                float at = -24f + 48f * Hash(i, k + 175), turn = Tunnel.TwoPi * Hash(i, k + 181);
                Vector3 outward = near.normalized, foot = near + way * at, leans = (outward * (0.6f + 0.6f * Hash(i, k + 187)) + way * Mathf.Cos(turn) + Vector3.forward * Mathf.Sin(turn) * 0.5f).normalized;
                Crystal(c[glass[(kind + k) % 3]], foot, leans, r * (0.24f + 0.2f * Hash(i, k + 193)), 3.5f + 5f * Hash(i, k + 199));
            }
            return c.Done("crystal shaft");
        }

        /// <summary>The floor's own growth, blades lying all ways, and broken lengths of shaft among them.</summary>
        Made Bed(int kind)
        {
            var c = new Cast();
            for (int i = 0; i < 34; i++)
            {
                float x = -27f + 54f * Hash(i, kind + 210), z = 13f * (Hash(i, kind + 213) - 0.5f), y = -28f;
                Crystal(c[glass[i % 6 == 0 ? 3 : i % 3]], new Vector3(x, y, z), new Vector3(0.9f * (Hash(i, kind + 216) - 0.5f), 1f, 0.9f * (Hash(i, kind + 219) - 0.5f)), 0.4f + 0.7f * Hash(i, kind + 222), 3f + 5.6f * Hash(i, kind + 225));
            }
            for (int i = 0; i < 3; i++)
            {
                float turn = Tunnel.TwoPi * Hash(i, kind + 228), r = 1.1f + 0.8f * Hash(i, kind + 231);
                var way = new Vector3(Mathf.Cos(turn), 0.12f, Mathf.Sin(turn) * 0.6f);
                var at = new Vector3(-14f + 14f * i, -25.6f, 0f);
                c[glass[1]].Tube(new[] { at - way * 6f, at + way * 5f, at + way * 7f }, new[] { r, r * 0.96f, 0f }, 6);
            }
            return c.Done("crystal bed");
        }

        async void BeamsAir()
        {
            for (int i = 0; i < 12; i++)
                Wisp(true, i, Around(i * 2.1f, 20f, i * Span / 12f), new Vector3(0f, 0f, i * 40f), new Vector2(26f, 18f), 0.13f, t => Color.Lerp(Violet(t), t.Accent, 0.25f));
            await Slices.Breath;
            for (int i = 0; i < 12; i++)
                Wisp(false, i, new Vector3(-14f + 28f * Hash(i, 240), -21f, i * Span / 12f), default, new Vector2(16f, 3f), 0.24f, t => Color.Lerp(t.Fog, Violet(t), 0.2f));
        }

        /// <summary>The Crossing: the two oldest shafts of all, leaning through each other, and the light caught where they meet.</summary>
        Transform Crossing()
        {
            Transform end = Node("The Crossing", Vector3.zero);
            Mouth(end, tones, new Vector2(0f, 0f), a => 30f + 4f * Mathf.Sin(a * 3f) + 3f * Hash(Mathf.RoundToInt(a * 6f), 250), 11f, 0.6f, 36, 251);
            Back2(end, 40f, 20f);
            void Great(Vector3 from, Vector3 to, float r, float dim, Vector3 sun)
            {
                Vector3 way = (to - from).normalized;
                Relief(end, new Sculpt().Tube(new[] { from, to - way * r * 1.8f, to }, new[] { r, r * 0.95f, r * 0.12f }, 6).Done("old shaft"), tones, sun, dim);
                var edges = new Sculpt();
                Vector3 x = Vector3.Cross(way, Vector3.up).normalized, y = Vector3.Cross(way, x);
                for (int k = 0; k < 6; k++) { float a = (k + 0.5f) * Tunnel.TwoPi / 6f; edges.Tube(new[] { from + (x * Mathf.Cos(a) + y * Mathf.Sin(a)) * r * 0.96f, to - way * r * 1.8f + (x * Mathf.Cos(a) + y * Mathf.Sin(a)) * r * 0.92f }, new[] { 0.3f, 0.2f }, 4); }
                Relief(end, edges.Done("old shaft edges"), tones, sun, dim - 0.3f);
            }
            Great(new Vector3(-36f, -36f, 6f), new Vector3(25f, 31f, -3f), 5.2f, -0.06f, new Vector3(-0.6f, 0.7f, -0.5f));
            Great(new Vector3(38f, -32f, -2f), new Vector3(-23f, 27f, 5f), 4.2f, 0.08f, new Vector3(-0.6f, 0.7f, -0.5f));
            Great(new Vector3(-42f, 8f, 9f), new Vector3(36f, 17f, 11f), 2.6f, 0.2f, new Vector3(-0.3f, 0.9f, -0.3f));
            var blades = new Sculpt();
            for (int i = 0; i < 40; i++) Crystal(blades, new Vector3(-32f + 64f * i / 40f, -29f, 4f * Hash(i, 252) - 4f), new Vector3(0.8f * (Hash(i, 253) - 0.5f), 1f, -0.2f), 1f + Hash(i, 254), 6f + 11f * Hash(i, 255) * Hash(i, 256));
            Relief(end, blades.Done("old blades"), tones, new Vector3(0f, 0.8f, 0.4f), 0.16f);
            Relief(end, new Sculpt().Lump(new Vector3(-0.4f, 0.4f, 1f), new Vector3(5f, 5f, 3f), Quaternion.identity, 0.12f, 12, 8).Done("caught light"), core, new Vector3(0f, 0.3f, -1f));
            glow = Flare(end, new Vector3(0f, 1f, -8f), new Vector3(70f, 60f, 1f));
            return end;
        }

        // ---------------------------------------------------------------- the agate

        static readonly int[] Order = { 0, 3, 1, 4, 2, 0, 4, 1, 3, 0, 2, 4, 0, 1, 3, 2, 4, 0, 3, 1, 0, 4, 2, 1, 3, 0, 4, 1, 2, 0, 3, 4, 1, 0, 2, 3 };
        const int Veins = 90;

        static float Layer(float a, float z)
        {
            // Rounded swellings that run into one another.
            float u = z / Period * Tunnel.TwoPi;
            return 19.6f - 2.2f * Mathf.Sin(a * 2f + 0.9f * Mathf.Sin(u) + 0.4f) - 1.5f * Mathf.Sin(a * 3f - u * 2f) + 2.2f * Mathf.Sin(u * 2f + a) + 2f * Mathf.Max(0f, Mathf.Sin(a));
        }

        /// <summary>How far out to set something on the wall so that it neither floats nor crowds the lane.</summary>
        static float Seat(float a, float z) => Mathf.Max(Layer(a, Mathf.Repeat(z, Period)), 17f) + 0.4f;

        /// <summary>
        /// Which stone a band is of. They were laid down one on another, so each run goes by degrees from the deep violet through rose
        /// to milk and back, some runs quicker than others, with a clear bright thread drawn between them here and there.
        /// </summary>
        static int Vein(int e)
        {
            if (e % 13 == 6 || Hash(e, 262) > 0.93f) return Stones - 1;
            float at = 5.4f * (1f + Mathf.Sin(e * Tunnel.TwoPi * 7f / Veins + 1.9f * Mathf.Sin(e * Tunnel.TwoPi * 2f / Veins))) * 0.5f;
            return Mathf.Clamp((int)(at + 0.8f * (Hash(e, 261) - 0.5f) + 0.5f), 0, Stones - 2);
        }

        async void Agate()
        {
            const int rows = 36;
            await Slices.Breath;
            Smooth(Loft("Banded Stone", Period, rows, r =>
            {
                var p = new Vector2[Veins + 1];
                float z = r * Period / rows, u = z / Period * Tunnel.TwoPi;
                for (int k = 0; k <= Veins; k++)
                {
                    // Bands of every width, all bending together as one flow along the walls.
                    float at = (k % Veins + 0.42f * Mathf.Sin(k % Veins * 2.1f)) * Tunnel.TwoPi / Veins, a = at + 0.34f * Mathf.Sin(u + at) + 0.2f * Mathf.Sin(u * 2f + at * 2f) + 0.03f * Mathf.Sin(u * 5f - at * 3f), f = Mathf.Max(Layer(a, z), Tip + 0.2f);
                    p[k] = new Vector2(Mathf.Cos(a) * f, Mathf.Sin(a) * f);
                }
                return p;
            }, polish, (r, e) => Vein(e), 1f));
            // Round swellings of the same stone standing out in bunches, and here and there a pocket that kept its crystal.
            var bunches = new[] { Bunch(0), Bunch(1), Bunch(2) };
            for (int i = 0; i < 20; i++)
            {
                await Slices.Breath;
                float a = i * 2.39996f;
                float off = Seat(a, i * Span / 20f);
                Turned(Stand(bunches[i % 3], new Vector3(Mathf.Cos(a) * off, Mathf.Sin(a) * off, i * Span / 20f)), Quaternion.FromToRotation(Vector3.up, new Vector3(-Mathf.Cos(a), -Mathf.Sin(a), 0f)));
            }
            var pockets = new[] { Pocket(0), Pocket(1) };
            for (int i = 0; i < 13; i++)
            {
                await Slices.Breath;
                float a = i * 2.39996f + 1.1f;
                float off = Seat(a, (i + 0.5f) * Span / 13f);
                Turned(Sing(pockets[i % 2], new Vector3(Mathf.Cos(a) * off, Mathf.Sin(a) * off, (i + 0.5f) * Span / 13f), 0f), Quaternion.FromToRotation(Vector3.up, new Vector3(-Mathf.Cos(a), -Mathf.Sin(a), 0f)));
            }
        }

        Made Bunch(int kind)
        {
            var c = new Cast();
            for (int i = 0; i < 11; i++)
            {
                float a = i * 2.4f, off = 0.5f * Mathf.Sqrt(i) * 1.9f, r = (2.1f - 0.09f * i) * (0.75f + 0.45f * Hash(i, kind + 270));
                c[polish[(2 * i + kind) % Stones]].Lump(new Vector3(Mathf.Cos(a) * off, -0.4f - 0.16f * off, Mathf.Sin(a) * off * 1.3f), new Vector3(r, r * 0.8f, r), Quaternion.identity, 0.02f, 14, 9);
            }
            return c.Done("agate bunch", polish);
        }

        /// <summary>A broken-open pocket: rings of stone round a nest of points.</summary>
        Made Pocket(int kind)
        {
            var c = new Cast();
            for (int i = 0; i < 4; i++)
            {
                float r = 2.6f + 0.75f * i;
                c[polish[new[] { 5, 2, 3, 0 }[i]]].Lathe(new[] { new Vector2(r - 0.6f, 0.2f - 0.5f * i), new Vector2(r - 0.3f, 0.75f - 0.5f * i), new Vector2(r + 0.35f, 0.55f - 0.5f * i), new Vector2(r + 0.8f, -0.3f - 0.5f * i) }, 18, Vector3.zero, Quaternion.identity);
            }
            for (int i = 0; i < 26; i++)
            {
                float a = i * 2.4f, off = 0.46f * Mathf.Sqrt(i);
                Crystal(c[glass[i % 5 == 0 ? 3 : i % 3]], new Vector3(Mathf.Cos(a) * off, -2f, Mathf.Sin(a) * off), new Vector3(-Mathf.Cos(a) * 0.12f * off, 1f, -Mathf.Sin(a) * 0.12f * off), 0.32f + 0.24f * Hash(i, kind + 280), 2f + 2f * Hash(i, kind + 283));
            }
            return c.Done("agate pocket", polish);
        }

        void AgateAir()
        {
            for (int i = 0; i < 14; i++)
                Wisp(true, i, Around(i * 2.39996f * 1.3f + 1.1f, 15.5f, i * Span / 14f), default, new Vector2(13f, 11f), 0.12f, t => Color.Lerp(Violet(t), t.Accent, 0.4f));
        }

        /// <summary>The Hollow: the last of the bands closing on a space they never filled, crystal round it and light inside.</summary>
        Transform Hollow()
        {
            Transform end = Node("The Hollow", Vector3.zero);
            const int around = 48, rings = 17;
            float Ring(int i, float a)
            {
                // Each band keeps the shape of the one inside it, and forgets a little of it.
                float keep = Mathf.Exp(-i * 0.09f);
                return 8f + 0.75f * i + 0.055f * i * i + keep * (2.1f * Mathf.Sin(a * 2f + 0.7f) + 1.3f * Mathf.Sin(a * 3f + 2f) + 0.8f * Mathf.Sin(a * 5f)) + (i == rings ? 70f : 0f);
            }
            var kits = new MeshKit[tones.Length];
            for (int i = 0; i < kits.Length; i++) kits[i] = new MeshKit();
            for (int i = 0; i < rings; i++)
                for (int k = 0; k < around; k++)
                {
                    float a = k * Tunnel.TwoPi / around, b = (k + 1) * Tunnel.TwoPi / around;
                    Vector3 P(int ring, float at) { float r = Ring(ring, at); return new Vector3(Mathf.Cos(at) * r * 1.15f, Mathf.Sin(at) * r, -0.35f * ring); }
                    float lit = Mathf.Exp(-i / 8f) * 0.85f + 0.2f * (Order[i] / 4f - 0.5f) + 0.08f * Mathf.Sin(a - 0.8f);
                    kits[Mathf.Clamp((int)(lit * kits.Length), 0, kits.Length - 1)].Quad(P(i, a), P(i, b), P(i + 1, b), P(i + 1, a), Vector3.back);
                }
            for (int i = 0; i < kits.Length; i++) MeshKit.Child(end, "Bands", kits[i].Build("bands"), tones[i], Vector3.zero, Vector3.zero);
            var points = new Sculpt();
            for (int i = 0; i < 64; i++)
            {
                float a = i * Tunnel.TwoPi / 64f, r = Ring(0, a) + 0.8f;
                Crystal(points, new Vector3(Mathf.Cos(a) * r * 1.15f, Mathf.Sin(a) * r, 0.6f + 2f * (i % 2)), new Vector3(-Mathf.Cos(a) + 0.3f * (Hash(i, 290) - 0.5f), -Mathf.Sin(a) + 0.3f * (Hash(i, 291) - 0.5f), -0.15f), 0.55f + 0.3f * Hash(i, 292), 2.4f + 2.6f * Hash(i, 293));
            }
            Relief(end, points.Done("hollow points"), tones, new Vector3(-0.3f, 0.6f, -0.6f), -0.1f);
            for (int i = 0; i < core.Length; i++)
                Part(end, "Light", MeshKit.Prism(24, 1f, 0.02f), core[i], new Vector3(0f, 0f, 7f - i * 0.4f), Vector3.zero, new Vector3(13f - 2.6f * i, 11f - 2.4f * i, 1f));
            glow = Flare(end, new Vector3(0f, 0f, -6f), new Vector3(44f, 40f, 1f));
            return end;
        }
    }
}
