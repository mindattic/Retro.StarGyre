using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// A slot worn through rock by water and wind (RSG-T224): smooth, banded walls scooped into flutes, leaning over the lane
    /// first from one side and then from the other, until the sky is one crooked thread of light. The light comes down by
    /// bouncing, so the walls glow low down and go dark above. Boulders are wedged in the top of it, arches of rock left
    /// standing across it, and sand runs off its ledges. At the end stands the Keyhole, a tall bright split with the sun in it.
    /// Stage 8 is red rock with dust blowing through: past the slot it goes under the rock, through a cavern of worn columns lit by
    /// holes in its roof, and comes out among the rock towers of the Sinks (RSG-T252). Stage 36 is cut in fine ripples by sound, and every few seconds a note
    /// goes down it and shakes the dust off the walls.
    /// </summary>
    public sealed partial class SlotCanyon : Winding
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() => Biomes.Add<SlotCanyon>(Scenery.SlotCanyon, new Biome
        {
            FogStart = 28f, FogEnd = 150f, Natural = Kin.Rock, Beams = Kin.Rock, Room = 12f,
            Round = new Surrounds.Place { Banks = 22, Thick = 0.2f, Size = 22f, Tint = 0.25f, From = 205f, To = 335f }
        });

        const float Period = Span * 0.5f, Bed = -20.5f, Open = 13.9f;       // the ring's clear space, with room to spare
        const int Rows = 30, Tones = 6, Lights = 4;
        const float NoteEvery = 4.4f, NoteSpeed = 72f;
        // Where the beds of rock divide, foot to rim: close together where they are seen best.
        static readonly float[] Strata = { -24f, -19f, -15.5f, -12.5f, -10f, -7.5f, -5f, -2f, 1f, 4f, 7f, 9.5f, 12f, 14.5f, 18f, 22f, 27f, 34f, 44f, 58f, 80f };

        sealed class Soft { public Item It; public MeshRenderer R; public float Strength; }
        sealed class Pour { public bool Wet; public Item It; public Transform[] Sheets; public MeshRenderer[] R; public float Drop, Seed; }
        sealed class Set
        {
            public bool Ringing;
            public District[] Run;
            public readonly List<GameObject> All = new List<GameObject>();
            public readonly List<Soft> Shafts = new List<Soft>(), Dust = new List<Soft>();
            public readonly List<Pour> Pours = new List<Pour>();
            public readonly List<MeshRenderer> Note = new List<MeshRenderer>();
            public Length Wall;
            public Transform End;
            public MeshRenderer Sun, Beam;
            public Material[] Rock;
            public Material Thread;
        }
        readonly Dictionary<bool, Set> sets = new Dictionary<bool, Set>();
        Set now;
        Material cloud, ray;
        Color sand, dust, sun;

        protected override void Raise()
        {
            cloud = Look.Cloud(Color.white, false);
            ray = Look.Halo(Color.white, 1f);
        }

        protected override void Dress(Theme t)
        {
            bool ringing = t.Stage == 36;
            if (!sets.TryGetValue(ringing, out now))
            {
                sets[ringing] = now = new Set { Ringing = ringing };
                int first = transform.childCount;
                if (ringing) { Carve(); Keyhole(); }
                else now.Run = Course();
                for (int i = first; i < transform.childCount; i++) now.All.Add(transform.GetChild(i).gameObject);
            }
            foreach (Set s in sets.Values) foreach (GameObject g in s.All) g.SetActive(s == now);
            Take(now.Run, t);
            base.Dress(t);
            sand = Color.Lerp(t.Rock, t.Accent, 0.5f);
            dust = Dusty(t);
            sun = Color.Lerp(t.Accent, Color.white, 0.2f);
        }

        /// <summary>The rock's six tones, dark to light, in the colours of whichever district is being made.</summary>
        void Palette(float tile)
        {
            Material Tone(System.Func<Theme, Color> mix, float glow)
            {
                Material m = Solid(mix, glow, Surface.Sand, tile);
                m.SetFloat("_Calm", 3.5f);      // fine ridges would shimmer far off
                return m;
            }
            // Dark at the rim, warmer and lighter toward the foot, where the light collects.
            now.Rock = new[]
            {
                Tone(t => Color.Lerp(t.Rock * 0.24f, t.Background, 0.3f), 0.04f), Tone(t => t.Rock * 0.36f, 0.06f), Tone(t => t.Rock * 0.52f, 0.1f),
                Tone(t => Color.Lerp(t.Rock, t.Accent, 0.08f) * 0.66f, 0.16f), Tone(t => Color.Lerp(t.Rock, t.Accent, 0.2f) * 0.76f, 0.24f), Tone(t => Color.Lerp(t.Rock, t.Accent, 0.36f) * 0.82f, 0.34f)
            };
            now.Thread = Shine(t => Color.Lerp(t.Accent, Color.white, 0.25f) * 1.1f);
        }

        void Carve()
        {
            Palette(now.Ringing ? 7f : 17f);
            Walls();
            for (int i = 0; i < 12; i++) Fin(i);
            for (int i = 0; i < 3; i++) Arch(i);
            for (int i = 0; i < 7; i++) Wedged(i);
            for (int i = 0; i < 8; i++) Ledge(i);
            for (int i = 0; i < 14; i++) Boulders(i);
            for (int i = 0; i < 9; i++) Shaft(i);
            Drift();
        }

        // ---------------------------------------------------------------- the shape of it

        static float Hump(float z, float at, float wide)
        {
            float d = Mathf.Repeat(z - at + Period * 0.5f, Period) - Period * 0.5f;
            return Mathf.Exp(-d * d / (wide * wide));
        }

        /// <summary>How far the crack has wandered to one side at a height, z into the period: nothing low down, a long way above.</summary>
        static float Lean(float y, float z)
        {
            float u = z / Period * Tunnel.TwoPi;
            return (12f * Mathf.Sin(u * 2f) + 4f * Mathf.Sin(u * 3f + 1f)) * Ease(6f, 38f, y);
        }

        /// <summary>Half the width of the crack there: open below, with chambers in it, and closing overhead.</summary>
        static float Half(float y, float z) => Mathf.Lerp(16.6f + 8f * Hump(z, 34f, 11f) + 4f * Hump(z, 88f, 8f), 4.2f, Ease(8f, 34f, y)) + 3f * Mathf.Exp(-(y + 12f) * (y + 12f) / 40f);

        /// <summary>Where a wall's face is, side +1 or -1. It never comes into the ring's own space.</summary>
        float Face(float side, float y, float z)
        {
            float u = z / Period * Tunnel.TwoPi, half = Half(y, z), size = half / 16.6f;
            float flute = now.Ringing
                ? 1.5f * Mathf.Abs(Mathf.Sin(y * 0.42f + 1.1f * Mathf.Sin(u + side) + u * 1.5f)) + 0.6f * Mathf.Sin(u * 6f + y * 0.3f)
                : 2.6f * Mathf.Abs(Mathf.Sin(y * 0.17f + 1.5f * Mathf.Sin(u + side * 1.3f) + u * side)) + 0.8f * Mathf.Sin(u * 5f + y * 0.45f + side);
            float x = Lean(y, z) * side + half - flute * size + 0.8f * size;
            if (Mathf.Abs(y) < Open) x = Mathf.Max(x, Mathf.Sqrt(Open * Open - y * y));
            return side * x;
        }

        static float Beds(float y, float z, float side) => y > 60f || y < -20f ? y : y + 1.3f * Mathf.Sin(z / Period * Tunnel.TwoPi * 2f + side) + 0.5f * Mathf.Sin(z / Period * Tunnel.TwoPi * 5f);

        void Walls()
        {
            float step = Period / Rows;
            for (int s = -1; s <= 1; s += 2)
            {
                float side = s;
                Length[] made = Loft("Wall", Period, Rows, r =>
                {
                    var p = new Vector2[Strata.Length];
                    for (int i = 0; i < p.Length; i++) { float y = Beds(Strata[i], r * step, side); p[i] = new Vector2(Face(side, y, r * step), y); }
                    return p;
                }, now.Rock, (r, e) => Shade(e, side), side);
                Smooth(made);
                now.Wall = made[0];
            }
            // The bed, banked up against the walls: the same beds of rock worn flat, their edges winding along it.
            int[] worn = now.Ringing ? new[] { 2, 1, 3, 2, 4, 2, 3, 4, 2, 5, 3, 4, 2, 3, 1, 2 } : new[] { 2, 3, 4, 4, 3, 4, 5, 4, 3, 4, 4, 3, 4, 5, 3, 2 };
            Smooth(Loft("Sand", Period, Rows, r =>
            {
                float z = r * step, u = z / Period * Tunnel.TwoPi, left = Face(-1f, Bed, z) - 1.5f, right = Face(1f, Bed, z) + 1.5f;
                var p = new Vector2[17];
                for (int i = 0; i < 17; i++)
                {
                    float k = i / 8f - 1f, wind = 1.6f * Mathf.Sin(u * 2f + i * 0.8f) + 1.1f * Mathf.Sin(u * 5f - i * 0.6f) + 1.2f * (Hash(i, 12) - 0.5f);
                    float x = Mathf.Lerp(left, right, i / 16f) + wind * Mathf.Min(1f, 2.5f * (1f - Mathf.Abs(k)));
                    p[i] = new Vector2(x, Bed + 3.4f * k * k * k * k + 0.55f * Mathf.Sin(u * 7f + x * 0.35f) + 0.7f * Mathf.Sin(u * 2f + k * 2f));
                }
                return p;
            }, now.Rock, (r, e) => worn[e], 1f));
            // The thread of sky.
            Loft("Sky", Period, Rows, r =>
            {
                float at = Lean(80f, r * step), wide = 2.2f + 1.2f * Hash(r, 11);
                return new[] { new Vector2(at - wide, 82f), new Vector2(at + wide, 82f) };
            }, new[] { now.Thread }, (r, e) => 0, -1f);
        }

        /// <summary>How light a bed of the wall is, by which bed it is: the lower the lighter.</summary>
        int Shade(int bed, float side)
        {
            float y = (Strata[bed] + Strata[bed + 1]) * 0.5f, light = y < 0f ? 4f : Mathf.Lerp(4f, 0.3f, Mathf.InverseLerp(0f, 34f, y));
            if (bed == Strata.Length - 2) light = 2.4f;      // the rim is out in the sun
            light += now.Ringing ? (bed % 2 == 0 ? 0.8f : -0.9f) : 2.2f * (Hash(bed, (int)side + 3) - 0.55f);
            return Mathf.Clamp(Mathf.RoundToInt(light), 0, Tones - 1);
        }

        /// <summary>Round off a surface: every corner shared by several faces is lit as one.</summary>
        static void Smooth(params Mesh[] meshes)
        {
            var sum = new Dictionary<Vector3Int, Vector3>();
            Vector3Int Key(Vector3 v) => Vector3Int.RoundToInt(v * 40f);
            foreach (Mesh m in meshes)
            {
                Vector3[] v = m.vertices, n = m.normals;
                for (int i = 0; i < v.Length; i++) { Vector3Int k = Key(v[i]); sum.TryGetValue(k, out Vector3 was); sum[k] = was + n[i]; }
            }
            foreach (Mesh m in meshes)
            {
                Vector3[] v = m.vertices, n = m.normals;
                for (int i = 0; i < v.Length; i++) n[i] = sum[Key(v[i])].normalized;
                m.normals = n;
            }
        }
        static void Smooth(Length[] pieces)
        {
            var m = new Mesh[pieces.Length];
            for (int i = 0; i < m.Length; i++) m[i] = pieces[i].Mesh;
            Smooth(m);
        }
        void Rock(Transform on, Sculpt s, int tone)
        {
            Mesh m = s.Done("slot rock");
            Smooth(m);
            MeshKit.Child(on, "Rock", m, now.Rock[tone], Vector3.zero, Vector3.zero);
        }

        // ---------------------------------------------------------------- what stands in it

        /// <summary>A rib the water went round, running from the bed right up the wall. These are what shows of the walls far off.</summary>
        void Fin(int i)
        {
            float side = i % 2 * 2f - 1f, z = (i + 0.3f + 0.4f * Hash(i, 20)) * Span / 12f, wide = 3.2f + 1.8f * Hash(i, 21);
            Transform f = Node("Fin", Vector3.zero);
            const int around = 14;
            int n = Strata.Length;
            var p = new Vector3[n];
            var thick = new float[n];
            for (int k = 0; k < n; k++)
            {
                float y = Beds(Strata[k], Mathf.Repeat(z, Period), side), r = wide * (1f + 0.22f * Mathf.Sin(y * 0.23f + i)) * (y > 40f ? 0.7f : 1f), x = Mathf.Abs(Face(side, y, Mathf.Repeat(z, Period)));
                // Its nose stands out of the wall, but no nearer the ring than the wall may.
                if (Mathf.Abs(y) < Open + 1f) x = Mathf.Max(x - 0.4f, Mathf.Sqrt(Mathf.Max(0f, Open * Open - y * y)) - 0.2f + r);
                p[k] = new Vector3(y > Open + 1f ? Face(side, y, Mathf.Repeat(z, Period)) + side * r * 0.3f : side * x, y, 0f);
                thick[k] = r;
            }
            Mesh whole = new Sculpt().Tube(p, thick, around, 1.25f).Done("fin");
            Smooth(whole);
            // The wall's own beds run on through it: the tube is made ring by ring, so each one is a stretch of the mesh.
            Vector3[] v = whole.vertices, face = whole.normals;
            var at = new List<Vector3>[Tones];
            var lit = new List<Vector3>[Tones];
            for (int k = 0; k < v.Length; k++)
            {
                int tone = Shade(Mathf.Min(k / (around * 6), n - 2), side);
                (at[tone] ??= new List<Vector3>()).Add(v[k]);
                (lit[tone] ??= new List<Vector3>()).Add(face[k]);
            }
            Destroy(whole);
            for (int tone = 0; tone < Tones; tone++)
            {
                if (at[tone] == null) continue;
                var turn = new int[at[tone].Count];
                for (int k = 0; k < turn.Length; k++) turn[k] = k;
                var m = new Mesh { name = "fin" };
                m.SetVertices(at[tone]); m.SetNormals(lit[tone]); m.SetTriangles(turn, 0); m.RecalculateBounds();
                MeshKit.Child(f, "Rock", m, now.Rock[tone], Vector3.zero, Vector3.zero);
            }
            Aim(Stream(f, new Vector3(0f, 0f, Back + z)));
        }

        /// <summary>A bridge of rock left when the slot was cut under it, smooth and thin in the middle.</summary>
        void Arch(int i)
        {
            float z = new[] { 52f, 118f, 176f }[i], into = Mathf.Repeat(z, Period), left = Face(-1f, 14f, into) - 4f, right = Face(1f, 14f, into) + 4f;
            Transform a = Node("Arch", Vector3.zero);
            for (int layer = 0; layer < 2; layer++)
            {
                // Two beds of it, the under one paler where the light gets up to it.
                const int n = 13;
                var p = new Vector3[n];
                var thick = new float[n];
                for (int k = 0; k < n; k++)
                {
                    float t = k / (n - 1f), up = Mathf.Sin(t * Mathf.PI);
                    p[k] = new Vector3(Mathf.Lerp(left, right, t), 13.4f + (6.6f + i) * up + layer * (1.6f - 0.3f * up) + 0.35f * Mathf.Sin(k * 1.7f + i), 2f * Mathf.Sin(t * 5f + i) + layer * 0.5f);
                    thick[k] = (4.4f - 2.2f * up) * (1f + 0.1f * Mathf.Sin(k * 2.3f + i)) * (layer == 0 ? 1f : 0.92f);
                }
                Rock(a, new Sculpt().Tube(p, thick, 12, 1.5f), layer == 0 ? 3 : 1);
            }
            Aim(Stream(a, new Vector3(0f, 0f, Back + z)));
        }

        /// <summary>Boulders that fell in at the top and stuck where the slot was too narrow for them.</summary>
        void Wedged(int i)
        {
            float z = (i + 0.5f) * Span / 7f, into = Mathf.Repeat(z, Period), y = 26f + 7f * Hash(i, 30), half = Half(y, into);
            Transform b = Node("Chockstone", Vector3.zero);
            var s = new Sculpt();
            float size = half * 1.12f;
            s.Lump(new Vector3(Lean(y, into), y, 0f), new Vector3(size, size * 0.72f, size * 0.95f), Quaternion.Euler(20f * Hash(i, 31), 360f * Hash(i, 32), 24f * (Hash(i, 33) - 0.5f)), 0.09f, 12, 8);
            Rock(b, s, 1);
            // Smaller ones caught against it.
            var few = new Sculpt();
            for (int k = 0; k < 4; k++)
            {
                float r = size * (0.26f + 0.2f * Hash(i * 4 + k, 34)), up = y + size * (0.35f + 0.25f * k), at = Lean(up, into) + (k % 2 * 2 - 1) * Half(up, into) * 0.5f;
                few.Lump(new Vector3(at, up, (Hash(i * 4 + k, 35) - 0.5f) * size), new Vector3(r, r * 0.8f, r), Quaternion.Euler(0f, 360f * Hash(k, i + 36), 30f * Hash(k, i + 37)), 0.12f, 9, 6);
            }
            Rock(b, few, 2);
            Aim(Stream(b, new Vector3(0f, 0f, Back + z)));
        }

        /// <summary>A shelf where a hard bed stands out, with sand running off its lip onto a heap below.</summary>
        void Ledge(int i)
        {
            float side = i % 2 * 2f - 1f, z = (i + 0.75f) * Span / 8f, into = Mathf.Repeat(z, Period), y = 5f + 5f * Hash(i, 40);
            float lip = Mathf.Max(Mathf.Abs(Face(side, y, into)) - 3f, Open - 0.6f);
            Transform l = Node("Ledge", Vector3.zero);
            var s = new Sculpt();
            // Three thin beds, the middle one hardest and longest.
            for (int k = 0; k < 3; k++)
                s.Lump(new Vector3(side * (lip + 5f + 0.7f * Mathf.Abs(k - 1)), y - 0.9f + 0.8f * k, 0.4f * k), new Vector3(5f, 0.75f, 5.2f - 0.7f * Mathf.Abs(k - 1)), Quaternion.Euler(0f, 24f * k, side * 3f), 0.07f, 12, 6);
            Rock(l, s, 3);
            Rock(l, new Sculpt().Lump(new Vector3(side * (lip + 4.2f), y + 1.2f, 0f), new Vector3(3.6f, 0.9f, 3.8f), Quaternion.identity, 0.06f, 10, 5), 5);
            Rock(l, new Sculpt().Lump(new Vector3(side * (lip + 0.8f), Bed + 0.2f, 0f), new Vector3(3.8f, 2.6f, 3.9f), Quaternion.identity, 0.05f, 12, 6), 5);
            var pour = new Pour { Sheets = new Transform[5], R = new MeshRenderer[5], Drop = y + 0.4f - Bed - 1.6f, Seed = Hash(i, 41) };
            for (int k = 0; k < 5; k++)
            {
                pour.Sheets[k] = Part(l, "Falling Sand", Look.CloudCard(k), cloud, new Vector3(side * (lip + 0.2f), y, -1.2f + 0.5f * k), Vector3.zero, new Vector3(1f, 4.6f, 1f));
                pour.R[k] = pour.Sheets[k].GetComponent<MeshRenderer>();
            }
            pour.It = Aim(Stream(l, new Vector3(0f, 0f, Back + z)));
            now.Pours.Add(pour);
        }

        /// <summary>Worn boulders half sunk in the sand at the foot of the walls.</summary>
        void Boulders(int i)
        {
            float side = i % 2 * 2f - 1f, z = (i + Hash(i, 50)) * Span / 14f;
            Transform b = Node("Boulders", Vector3.zero);
            var s = new Sculpt();
            for (int k = 0; k < 3; k++)
            {
                float r = (1.1f + 1.5f * Hash(i, k + 51)) * (k == 0 ? 1.2f : 0.7f);
                s.Lump(new Vector3(side * (12.5f - k * 2.6f), Bed + 0.8f, (Hash(i, k + 54) - 0.5f) * 6f), new Vector3(r, r * 0.75f, r * 1.15f), Quaternion.Euler(0f, 360f * Hash(i, k + 57), 14f), 0.1f, 10, 7);
            }
            Rock(b, s, 2 + i % 2);
            Aim(Stream(b, new Vector3(0f, 0f, Back + z)));
        }

        // ---------------------------------------------------------------- light and dust

        /// <summary>Sun that has found its way down: a slanting shaft, and the patch it makes on the sand.</summary>
        void Shaft(int i)
        {
            float z = (i + 0.2f + 0.5f * Hash(i, 60)) * Span / 9f, into = Mathf.Repeat(z, Period), from = Lean(40f, into), to = -Mathf.Sign(from) * (6f + 5f * Hash(i, 61));
            Transform s = Node("Sunbeam", Vector3.zero);
            var top = new Vector2(from, 44f);
            var foot = new Vector2(to, Bed + 1f);
            Transform beam = Part(s, "Beam", Look.HaloCard, ray, (top + foot) * 0.5f, new Vector3(0f, 0f, Mathf.Atan2(top.x - foot.x, foot.y - top.y) * Mathf.Rad2Deg + 180f), new Vector3(5f + 4f * Hash(i, 62), (top - foot).magnitude * 1.25f, 1f));
            Transform pool = Part(s, "Pool", Look.HaloCard, ray, new Vector3(foot.x, Bed + 1.5f, 0f), new Vector3(90f, 0f, 0f), new Vector3(11f, 9f, 1f));
            Item it = Aim(Stream(s, new Vector3(0f, 0f, Back + z)));
            now.Shafts.Add(new Soft { It = it, R = beam.GetComponent<MeshRenderer>(), Strength = 0.11f });
            now.Shafts.Add(new Soft { It = it, R = pool.GetComponent<MeshRenderer>(), Strength = 0.3f });
        }

        void Drift()
        {
            int count = now.Ringing ? 8 : 20;
            for (int i = 0; i < count; i++)
            {
                // Blown along the walls and the bed, a little faster than you are met by the rock.
                float a = Mathf.Lerp(-3.4f, 0.26f, Hash(i, 70));
                Transform t = Part(transform, "Dust", Look.CloudCard(i), cloud, Vector3.zero, new Vector3(0f, 0f, 30f * (Hash(i, 71) - 0.5f)), new Vector3(6f + 5f * Hash(i, 72), 2.4f + 2f * Hash(i, 73), 1f));
                Item it = Stream(t, Around(a, 14.5f, Back + (i + 0.5f) * Span / count), default, 1.15f + 0.25f * Hash(i, 74));
                now.Dust.Add(new Soft { It = it, R = t.GetComponent<MeshRenderer>(), Strength = 0.1f + 0.12f * Hash(i, 75) });
            }
            if (!now.Ringing) return;
            for (int i = 0; i < 34; i++) now.Note.Add(Part(transform, "Shaken Dust", Look.CloudCard(i), cloud, Vector3.zero, new Vector3(0f, 0f, 360f * Hash(i, 76)), Vector3.one).GetComponent<MeshRenderer>());
        }

        // ---------------------------------------------------------------- the horizon

        // The Keyhole: a worn chamber at the foot of a tall crooked split.
        static float Gap(float y) => 1.3f + 6.6f * Mathf.Exp(-(y + 10f) * (y + 10f) / 95f) + 0.7f * Hash(Mathf.RoundToInt(y), 80);
        static float Split(float y) => (4.2f * Mathf.Sin(y * 0.085f - 0.6f) + 1.6f * Mathf.Sin(y * 0.23f)) * Ease(-2f, 22f, y);

        /// <summary>The end of the last bend, seen as the light leaves it: rock that glows by the split and goes dark away from it.</summary>
        Transform Keyhole()
        {
            Transform end = now.End = Node("Keyhole", Vector3.zero);
            var tone = new Material[Tones];
            for (int i = 0; i < Tones; i++)
            {
                float u = i / (Tones - 1f);
                tone[i] = Distant(t => Color.Lerp(Color.Lerp(t.Background, t.Fog, 0.45f), Color.Lerp(t.Rock, t.Accent, 0.12f + 0.4f * u), u * (0.45f + 0.55f * u)));
            }
            var light = new Material[Lights];
            for (int i = 0; i < Lights; i++)
            {
                float u = i / (Lights - 1f);
                light[i] = Distant(t => Color.Lerp(Color.Lerp(t.Rock, t.Accent, 0.75f) * 0.95f, Color.Lerp(t.Accent, Color.white, 0.45f) * 1.35f, u));
            }
            var rock = new MeshKit[Tones];
            var sky = new MeshKit[Lights];
            for (int i = 0; i < Tones; i++) rock[i] = new MeshKit();
            for (int i = 0; i < Lights; i++) sky[i] = new MeshKit();
            float[] off = { 0f, 0.7f, 1.8f, 3.6f, 6.5f, 11f, 18f, 30f, 52f, 90f };
            const float foot = -28f, step = 3.4f;
            const int rows = 34;
            Vector3 P(int side, int r, int c)
            {
                float y = foot + r * step, push = c == 0 ? 0f : off[c] * 0.16f;
                // The beds dip away from the split, and wave, as the ones beside you do.
                return new Vector3(Split(y) + side * (Gap(y) + off[c] + push * (Hash(r * 11 + c, side + 82) - 0.5f)), y + (c == 0 ? 0f : 0.05f * off[c] * Mathf.Sin(c + r * 0.3f)), -0.03f * off[c]);
            }
            for (int r = 0; r < rows; r++)
            {
                for (int side = -1; side <= 1; side += 2)
                    for (int c = 0; c + 1 < off.Length; c++)
                    {
                        // Strongest round the chamber, and one side takes more of it than the other.
                        float y = foot + (r + 0.5f) * step, near = Mathf.Exp(-off[c] / (y < 6f ? 9f : 4f)), lit = near * (side > 0 ? 1.05f : 0.72f) + 0.08f * (Hash(r, side + 84) - 0.5f);
                        rock[Mathf.Clamp((int)(lit * Tones), 0, Tones - 1)].Quad(P(side, r, c), P(side, r, c + 1), P(side, r + 1, c + 1), P(side, r + 1, c), Vector3.back);
                    }
                float y0 = foot + r * step, y1 = y0 + step, mid = (y0 + y1) * 0.5f;
                int band = Mathf.Clamp((int)(Mathf.InverseLerp(-22f, 22f, mid) * Lights), 0, Lights - 1);
                sky[band].Quad(new Vector3(Split(y0) - Gap(y0) - 1f, y0, 3f), new Vector3(Split(y0) + Gap(y0) + 1f, y0, 3f), new Vector3(Split(y1) + Gap(y1) + 1f, y1, 3f), new Vector3(Split(y1) - Gap(y1) - 1f, y1, 3f), Vector3.back);
            }
            // Light run out over the sand toward you, and a stone or two standing dark in the mouth.
            sky[1].Quad(new Vector3(-6f, Bed, 1f), new Vector3(6f, Bed, 1f), new Vector3(9f, Bed - 1.6f, -12f), new Vector3(-10f, Bed - 1.6f, -12f), Vector3.up);
            var stones = new Sculpt();
            stones.Lump(new Vector3(-4.4f, Bed + 0.6f, -2f), new Vector3(2.4f, 2f, 1f), Quaternion.Euler(0f, 0f, 12f), 0.12f, 9, 6).Lump(new Vector3(3.6f, Bed - 0.2f, -2.4f), new Vector3(1.7f, 1.2f, 1f), Quaternion.identity, 0.12f, 9, 6);
            for (int i = 0; i < Tones; i++) MeshKit.Child(end, "Rock", rock[i].Build("keyhole rock"), tone[i], Vector3.zero, Vector3.zero);
            for (int i = 0; i < Lights; i++) MeshKit.Child(end, "Light", sky[i].Build("keyhole light"), light[i], Vector3.zero, Vector3.zero);
            MeshKit.Child(end, "Stones", stones.Done("stones"), tone[0], Vector3.zero, Vector3.zero);
            now.Sun = Part(end, "Sun", Look.HaloCard, ray, new Vector3(0f, -6f, -3f), Vector3.zero, new Vector3(46f, 56f, 1f)).GetComponent<MeshRenderer>();
            now.Beam = Part(end, "Standing Sun", Look.HaloCard, ray, new Vector3(1.5f, 8f, -4f), new Vector3(0f, 0f, -9f), new Vector3(11f, 84f, 1f)).GetComponent<MeshRenderer>();
            return end;
        }

        // ---------------------------------------------------------------- motion

        /// <summary>Soft things can't be hidden by distance: they come up out of nothing, and thin away as you reach them.</summary>
        static float Seen(float z) => Ease(112f, 68f, z) * Ease(-12f, 10f, z);

        void Tint(MeshRenderer r, Color c, float alpha) { c.a = alpha; Look.Fade(r, c, Color.black, 0.999f); }

        protected override void Live(float dt, float speed)
        {
            foreach (Soft s in now.Shafts) Look.Fade(s.R, Sun(s.It.Home) * (s.Strength * Seen(s.It.Pos.z)), Color.black, 0.999f);
            foreach (Soft s in now.Dust) Tint(s.R, s.It.Home == null ? dust : Dusty(s.It.Home.Seen), s.Strength * Seen(s.It.Pos.z));
            foreach (Pour p in now.Pours)
            {
                float seen = Seen(p.It.Pos.z);
                for (int k = 0; k < p.Sheets.Length; k++)
                {
                    // Each sheet falls quicker and thins out as it goes.
                    float t = Mathf.Repeat(Clock * 0.62f + p.Seed + k / (float)p.Sheets.Length, 1f), down = 0.35f * t + 0.65f * t * t;
                    Vector3 at = p.Sheets[k].localPosition;
                    p.Sheets[k].localPosition = new Vector3(at.x, Bed + 1.6f + p.Drop * (1f - down), at.z);
                    p.Sheets[k].localScale = new Vector3(0.75f + 0.8f * t, 3.2f + 2.6f * t, 1f);
                    Tint(p.R[k], p.Wet ? Wet(p.It.Home.Seen) : sand, (p.Wet ? 0.4f : 0.62f) * seen * Ease(0f, 0.12f, t) * (1f - Ease(0.7f, 1f, t)));
                }
            }
            if (now.Run != null) { Beyond(); return; }
            Horizon(now.End, FarOff);
            Look.Fade(now.Sun, sun * 0.3f, Color.black, 0.999f);
            Look.Fade(now.Beam, sun * 0.42f, Color.black, 0.999f);
            if (now.Ringing) Ring();
        }

        /// <summary>A note goes down the slot from behind you: a ragged collar of dust jumps off the walls where it passes, and hangs a moment.</summary>
        void Ring()
        {
            float t = Mathf.Repeat(Clock, NoteEvery), front = Back + t * NoteSpeed;
            int beat = (int)(Clock / NoteEvery), side = now.Note.Count / 2;
            for (int i = 0; i < now.Note.Count; i++)
            {
                float s = i < side ? -1f : 1f, y = Mathf.Lerp(-17f, 24f, (i % side + Hash(i, beat + 90)) / side), late = 9f * Hash(i, beat + 91), z = front - late;
                float into = Mathf.Repeat(z - Back + now.Wall.Off, Period), hang = late / 9f;
                // It comes off the wall and spreads, and the farther behind the note the more it has.
                float x = Face(s, y, into) - s * (0.4f + 1.4f * hang);
                Transform d = now.Note[i].transform;
                d.localPosition = new Vector3(x, y - 1.2f * hang, z) + Rail.Bend(z);
                d.localScale = new Vector3(1.6f + 2.2f * hang, 1.3f + 1.6f * hang, 1f);
                Tint(now.Note[i], Color.Lerp(dust, sun, 0.55f), 0.5f * (1f - 0.7f * hang) * Seen(z));
            }
        }
    }
}
