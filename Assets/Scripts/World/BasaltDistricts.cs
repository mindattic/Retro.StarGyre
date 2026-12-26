using System;
using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// The further stretches of stage 39 (RSG-T253; stage 47's are in ShaftDistricts.cs). The gorge of columns leaves its
    /// Terraces for the Sea Cave, where the same columns hang from the roof over black water and the only light is the mouth,
    /// and comes out on the Causeway: a shore paved in hexagons, surf going up between the stacks, and a rosette of columns with
    /// the last sun in the heart of it.
    /// </summary>
    public sealed partial class Basalt
    {
        static readonly Color Slate = new Color(0.27f, 0.32f, 0.37f), Sea = new Color(0.09f, 0.15f, 0.18f), Low = new Color(1f, 0.74f, 0.42f);

        District[] OverGround() => Settle(
            new District { Name = "The Terraces", From = 0f, Build = Gorge, Mark = GreatOrgan },
            new District
            {
                Name = "The Sea Cave", From = 0.3f, Gate = () => Cliff(true), Build = SeaCave, Mark = CaveMouth, Closed = true,
                Look = t =>
                {
                    t.Rock = Color.Lerp(t.Rock, Slate, 0.7f);
                    t.Accent = new Color(0.62f, 0.86f, 0.9f);
                    t.Fog = new Color(0.035f, 0.062f, 0.075f);
                    t.Background = new Color(0.016f, 0.03f, 0.038f);
                    t.FogStart = 24f; t.FogEnd = 150f;
                },
                Air = new Surrounds.Place { Banks = 12, Thick = 0.14f, Size = 18f, From = 200f, To = 340f, Tint = 0.25f }
            },
            new District
            {
                Name = "The Causeway", From = 0.62f, Gate = () => Cliff(false), Build = Causeway, Mark = Rosette,
                Look = t =>
                {
                    t.Rock = Color.Lerp(t.Rock, new Color(0.33f, 0.32f, 0.35f), 0.75f);
                    t.Accent = Low;
                    t.Fog = new Color(0.155f, 0.125f, 0.118f);
                    t.Background = new Color(0.05f, 0.052f, 0.068f);
                    t.FogStart = 44f; t.FogEnd = 190f;
                },
                Air = new Surrounds.Place { Banks = 34, Thick = 0.3f, Size = 30f, From = 200f, To = 340f, Tint = 0.3f }
            });

        // ---------------------------------------------------------------- the way in, and the way out

        /// <summary>
        /// A cliff of columns across the way with a pointed cave in it: on either side of that they stand full height, and over it
        /// their lower ends hang broken. Where it opens to the shore the cliff has half come down.
        /// </summary>
        void Cliff(bool going)
        {
            const float size = 2.7f, open = 19.5f;
            int seed = going ? 5 : 11;
            float Arch(float x) => Mathf.Max((going ? 27f : 31f) - 0.62f * Mathf.Abs(x), Mathf.Sqrt(Mathf.Max(0f, 230f - x * x)));
            bool Deep(Vector2 c) => Mathf.Abs(c.y) > 9f;
            float Standing(int q, int r)
            {
                Vector2 c = Columns.At(size, q, r);
                float ax = Mathf.Abs(c.x);
                if (Deep(c) || ax < open) return float.NaN;
                // Heaped at its foot, stepping up to the height of the cliff.
                float front = c.y < -3f ? Mathf.Clamp01((ax - open) / 16f) * 40f - 14f : 200f;
                float high = going ? 96f : 52f - 0.35f * ax + 16f * Mathf.Sin(ax * 0.13f + 1f);
                return Mathf.Min(front, high) - 6f * Hash(q * 3 + seed, r * 7);
            }
            float Hanging(int q, int r)
            {
                Vector2 c = Columns.At(size, q, r);
                if (Mathf.Abs(c.x) >= open + size) return Closed;
                if (Deep(c)) return float.NaN;
                return -(Arch(c.x) + size + (going ? 3f : 9f) * Hash(q * 5 + seed, r * 3) * (0.35f + Mathf.Abs(c.x) / open));
            }
            var k = new Columns(4, size, 5.5f, -46f, seed + 200);
            k.Fill(-25, 25, -18, 18, Standing, (q, r) => Tone(q, r, seed));
            var hung = new Columns(4, size, 5.5f, going ? -98f : -58f, seed + 210, p => new Vector3(p.x, -p.y, p.z), k.Kits);
            hung.Fill(-6, 6, -8, 8, Hanging, (q, r) => Tone(q, r, seed + 1));
            Transform g = Dressed(going ? "Cave Front" : "Fallen Front", Done(k.Kits, "column-cliff"), rock);
            if (!going)
            {
                // What fell, lying outside in bundles.
                Mesh[] down = Bundle(1.7f, 2, -12f, 12f, 4f, 4f, 215);
                for (int i = 0; i < 8; i++)
                {
                    float s = i % 2 * 2f - 1f;
                    Transform t = Dressed("Fallen Columns", down, rock);
                    t.SetParent(g, false);
                    t.localPosition = new Vector3(s * (29f + 9f * Hash(i, 216)), -20f + 3f * (i / 2), 16f + 4f * i);
                    t.localRotation = Quaternion.Euler(78f + 20f * Hash(i, 217), s * (10f + 25f * Hash(i, 218)), 0f);
                }
            }
            Portal(g);
        }

        // ---------------------------------------------------------------- the Sea Cave

        const float Tide = -20.6f;
        readonly List<Length> seas = new List<Length>();
        readonly List<(Item It, MeshRenderer R, float Late, Vector3 At)> sprays = new List<(Item, MeshRenderer, float, Vector3)>();
        Material sprayed;

        async void SeaCave()
        {
            Quarry();
            var side = new Mesh[3][];
            var roof = new Mesh[3][];
            await Slices.Breath;
            for (int i = 0; i < 3; i++) { side[i] = CaveWall(i); roof[i] = CaveRoof(i); }
            int[] kinds = { 0, 1, 2, 0, 2, 1, 0, 1, 2, 1, 2 };
            for (int i = 0; i < Sections; i++)
            {
                await Slices.Breath;
                float z = Back + (i + 0.5f) * Long;
                for (int s = 0; s < 2; s++)
                {
                    Transform t = Dressed("Cave Wall", side[kinds[(i + s * 4) % Sections]], rock);
                    t.localRotation = Quaternion.Euler(0f, s * 180f, 0f);
                    Aim(Stream(t, new Vector3(0f, 0f, z)));
                }
                Transform o = Dressed("Hanging Columns", roof[kinds[(i + 2) % Sections]], rock);
                o.localRotation = Quaternion.Euler(0f, i % 2 * 180f, 0f);
                Aim(Stream(o, new Vector3(0f, 0f, z)));
            }
            Water(Tide, 30f, 0.35f);
            Foam(Tide, 16.4f, 1.1f);
            // The swell runs in and breaks along the feet of the walls.
            await Slices.Breath;
            for (int i = 0; i < 14; i++) Spray(i, 14, new Vector3((i % 2 * 2f - 1f) * (17f + 2f * Hash(i, 230)), Tide + 1.5f, 5f));
        }

        static bool Outside(float size, int q, int r) { float z = Columns.At(size, q, r).y; return z < -Long * 0.5f - 0.01f || z >= Long * 0.5f - 0.01f; }

        /// <summary>A stretch of the cave's right-hand wall: whole columns from the water to the roof, with broken ones before them like a landing.</summary>
        static Mesh[] CaveWall(int kind)
        {
            const int rows = 8;
            float size = Long / (rows * Root3);
            float Top(int q, int r)
            {
                Vector2 c = Columns.At(size, q, r);
                if (c.x < 15.6f) return float.NaN;
                if (c.x > 27f) return Closed;
                if (Mathf.Abs(c.y) > Long * 0.5f + 0.01f) return Top(q, r - (int)Mathf.Sign(c.y) * rows) - 3f;
                float along = c.y / Long + 0.5f, bay = 2.6f * Mathf.Sin(along * Mathf.PI) * (kind == 1 ? 1.4f : kind == 2 ? 0.3f : 0.8f), back = c.x - 19f - bay;
                if (back > 0f) return 36f;
                float h = -17.5f + 1.9f * Mathf.Floor((c.x - 15f) / 2f) + 3f * Hash(q * 3 + kind, r * 5);
                // Here and there one still stands that the rest have gone from round.
                return Hash(q + kind * 3, r * 11 + 2) < 0.06f ? h + 9f : h;
            }
            var k = new Columns(4, size, 3.6f, -30f, kind + 120);
            k.Fill(5, 12, -16, 8, Top, (q, r) => Outside(size, q, r) ? Skip : Tone(q, r, kind + 6));
            return Done(k.Kits, "cave-wall");
        }

        /// <summary>The roof: the lower ends of columns whose feet fell into the sea, in a vault that rises to a point.</summary>
        static Mesh[] CaveRoof(int kind)
        {
            const int rows = 7;
            float size = Long / (rows * Root3);
            float Top(int q, int r)
            {
                Vector2 c = Columns.At(size, q, r);
                float ax = Mathf.Abs(c.x);
                if (ax > 25f) return Closed;
                if (Mathf.Abs(c.y) > Long * 0.5f + 0.01f) return Top(q, r - (int)Mathf.Sign(c.y) * rows) - 2f;
                float vault = 27f - 0.55f * ax + 2.2f * Mathf.Sin(c.x * 0.5f + kind * 2f) * Mathf.Cos(c.y / Long * Mathf.PI), hang = Hash(q * 7 + kind, r * 3) < 0.13f ? 4.5f : 0f;
                float y = vault + 3f * Hash(q + kind * 5, r * 7) - hang;
                return -Mathf.Max(y, Mathf.Sqrt(Mathf.Max(0f, 16.4f * 16.4f - ax * ax)));
            }
            var k = new Columns(4, size, 3.6f, -44f, kind + 130, p => new Vector3(p.x, -p.y, p.z));
            k.Fill(-10, 10, -13, 13, Top, (q, r) => Outside(size, q, r) ? Skip : Tone(q, r, kind + 9));
            return Done(k.Kits, "cave-roof");
        }

        /// <summary>Water, dark, in long slow swells, with the light ahead lying down the middle of it in soft broken pools.</summary>
        void Water(float level, float half, float swell)
        {
            Material deep = Solid(t => Color.Lerp(Color.Lerp(t.Background, t.Fog, 0.5f), Sea, 0.6f), 0.35f);
            const int lanes = 24, rows = 44;
            Length[] sheet = Loft("Water", Span * 0.5f, rows, r =>
            {
                float u = r / (float)rows * Tunnel.TwoPi;
                var o = new Vector2[lanes + 1];
                for (int i = 0; i <= lanes; i++)
                {
                    float x = i / (float)lanes * 2f - 1f, near = 0.4f + 0.6f * Mathf.Abs(x);
                    o[i] = new Vector2(half * x * near, level + swell * (Mathf.Sin(u * 6f + i * 0.35f) + 0.5f * Mathf.Sin(u * 11f - i * 0.8f)));
                }
                return o;
            }, new[] { deep }, (r, e) => 0, 1f);
            Smooth(sheet);
            seas.AddRange(sheet);
            // Each pool of light is wider and fainter than the last where the swell has spread it, and small ones glint among them.
            float over = level + swell * 1.5f + 0.1f;
            for (int i = 0; i < 20; i++)
                Pool(i, 20, new Vector3(2.4f * Mathf.Sin(i * 2.4f) + 3f * (Hash(i, 290) - 0.5f), over, 0f), new Vector2(7f + 7f * Hash(i, 291), 13f + 7f * Hash(i, 292)), 0.13f, false);
            for (int i = 0; i < 28; i++)
                Pool(i, 28, new Vector3(13f * (Hash(i, 293) - 0.5f) * (0.5f + Hash(i, 294)), over + 0.05f, 0f), new Vector2(1.6f + 2.2f * Hash(i, 295), 0.7f + 0.8f * Hash(i, 296)), 0.3f, false);
        }

        readonly List<(Item It, MeshRenderer R, float Late, float Strong, bool White)> pools = new List<(Item, MeshRenderer, float, float, bool)>();
        Material shine;

        /// <summary>A soft patch lying on the water: light, or white water that hides what is under it.</summary>
        void Pool(int i, int of, Vector3 at, Vector2 size, float strong, bool white)
        {
            if (shine == null) shine = Look.Halo(Color.white, 1f);
            if (sprayed == null) sprayed = Look.Cloud(Color.white, false);
            Transform t = Node(white ? "Foam" : "Pool", Vector3.zero);
            // A cloud's card is two across and a halo's one.
            Transform card = Part(t, "Card", white ? Look.CloudCard(i) : Look.HaloCard, white ? sprayed : shine, Vector3.zero, new Vector3(90f, 0f, 0f), new Vector3(size.x, size.y, 1f) * (white ? 0.5f : 1f));
            Item it = Aim(Stream(t, new Vector3(at.x, at.y, Back + (i + 0.5f) * Span / of)));
            pools.Add((it, card.GetComponent<MeshRenderer>(), Hash(i, of + 297), strong, white));
        }

        static void Smooth(Length[] pieces)
        {
            var made = new Mesh[pieces.Length];
            for (int i = 0; i < made.Length; i++) made[i] = pieces[i].Mesh;
            Modelling.Smooth(made);
        }

        /// <summary>White water where the sea meets the stone on either side: loose rafts of it, coming and going.</summary>
        void Foam(float level, float x, float wide)
        {
            for (int s = -1; s <= 1; s += 2)
                for (int i = 0; i < 22; i++)
                    Pool(i, 22, new Vector3(s * (x - 1.2f * wide * Hash(i, s + 300)), level + 0.75f + 0.02f * (i % 3), 0f), new Vector2(wide * (3.4f + 2.6f * Hash(i, s + 303)), 11f + 7f * Hash(i, s + 306)), 0.3f, true);
        }

        /// <summary>Where a sea breaks: at gives across, up and how large it goes up.</summary>
        void Spray(int i, int of, Vector3 at)
        {
            if (sprayed == null) sprayed = Look.Cloud(Color.white, false);
            Item it = Stream("Spray", Look.CloudCard(i), sprayed, new Vector3(at.x, at.y, Back + (i + 0.5f) * Span / of), Vector3.zero, Vector3.zero);
            sprays.Add((it, it.T.GetComponent<MeshRenderer>(), Hash(i, of + 240), at));
        }

        /// <summary>A hexagonal column seen from the front, for landmarks: its three near sides from one point to another, in drums, with its end.</summary>
        static void Bar(MeshKit[] on, Vector3 a, Vector3 b, float wide, int left, int front, int right, int end, int seed)
        {
            Vector3 along = b - a, side = Vector3.Cross(along.normalized, Vector3.back);
            // Always the same side to the left, whichever way it points.
            if (side.x < 0f || (Mathf.Abs(side.x) < 0.01f && side.y < 0f)) side = -side;
            float length = along.magnitude;
            along /= length;
            Vector3 P(int k, float at, float w) => a + along * at + side * ((k == 0 ? -1f : k == 1 ? -0.5f : k == 2 ? 0.5f : 1f) * wide * w) + Vector3.back * (k == 0 || k == 3 ? 0f : wide * 0.8f * w);
            int[] tone = { left, front, right };
            float y = 0f, w0 = 1f;
            for (int d = 0; y < length - 0.01f; d++)
            {
                float to = Mathf.Min(length, y + wide * (2.6f + 2.4f * Hash(d * 5, seed)));
                for (int k = 0; k < 3; k++) on[tone[k]].Quad(P(k, y, w0), P(k + 1, y, w0), P(k + 1, to, 0.94f), P(k, to, 0.94f), Vector3.back);
                y = to; w0 = 0.99f - 0.05f * Hash(d, seed + 3);
            }
            Vector3 mid = a + along * (length + wide * 0.35f) + Vector3.back * wide * 0.3f;
            for (int k = 0; k < 3; k++) on[end].Tri(P(k, length, 0.94f), P(k + 1, length, 0.94f), mid, Vector3.back);
        }

        static MeshKit[] Kits(int n) { var k = new MeshKit[n]; for (int i = 0; i < n; i++) k[i] = new MeshKit(); return k; }
        static void Hang(Transform on, string name, MeshKit[] kits, Material[] mats)
        {
            for (int i = 0; i < kits.Length; i++) { Mesh m = kits[i].Build(name); if (m.vertexCount > 0) MeshKit.Child(on, name, m, mats[i], Vector3.zero, Vector3.zero); }
        }

        /// <summary>The landmark of the Sea Cave: its mouth, tall and pointed between black columns, with the pale sky and the sea outside.</summary>
        Transform CaveMouth()
        {
            Transform end = Node("The Mouth", Vector3.zero);
            end.localScale = Vector3.one * 0.76f;       // so that all of the arch shows inside the cave
            Material[] mats =
            {
                Distant(t => Color.Lerp(t.Background, t.Rock, 0.05f)), Distant(t => Color.Lerp(t.Background, t.Rock, 0.16f)), Distant(t => Color.Lerp(t.Fog, t.Rock, 0.3f)),
                Distant(t => Color.Lerp(t.Rock, t.Accent, 0.4f) * 0.7f), Distant(t => Color.Lerp(t.Rock, t.Accent, 0.75f) * 0.95f)
            };
            MeshKit[] kit = Kits(mats.Length);
            float Arch(float x) => 37f - 0.05f * x * x - 0.9f * Mathf.Abs(x);
            for (int rank = 0; rank < 3; rank++)
                for (int i = -24; i <= 24; i++)
                {
                    // Each rank farther out toward the day stands a little farther in, and takes more of the light.
                    float wide = 2f - rank * 0.25f, x = (i + 0.5f * (rank % 2)) * wide * 1.72f, z = -9f + rank * 4f, half = 19f - rank * 2.6f, ax = Mathf.Abs(x);
                    int lit = ax < half + 6f ? 2 + rank : 1 + rank, front = Mathf.Min(rank, 1);
                    if (ax > half) Bar(kit, new Vector3(x, -34f, z), new Vector3(x, 92f, z), wide, x > 0f ? lit : 0, front, x < 0f ? lit : 0, 1, i + rank * 60 + 100);
                    else Bar(kit, new Vector3(x, 92f, z), new Vector3(x, Arch(x) + 5f - rank * 3.4f + 5f * Hash(i * 3, rank + 250), z), wide, x > 0f ? 1 + rank : 0, front, x < 0f ? 1 + rank : 0, 2 + rank, i + rank * 70 + 100);
                }
            for (int i = 0; i < 16; i++)
            {
                // Broken ones along the water's edge.
                float s = i % 2 * 2f - 1f, x = s * (12f + 8f * Hash(i, 255)), y = Mathf.Lerp(-19f, -9f, Hash(i, 256) * Mathf.InverseLerp(12f, 20f, Mathf.Abs(x)));
                Bar(kit, new Vector3(x, -34f, -10f), new Vector3(x, y, -10f), 1.5f, s > 0f ? 2 : 0, 1, s < 0f ? 2 : 0, 3, i + 300);
            }
            Hang(end, "Mouth Columns", kit, mats);
            // Outside: the sky in bands, brightest low down; the sea, and one stack standing in it.
            float[] at = { -13f, -10f, -5.5f, 0f, 7f, 16f, 27f, 50f };
            for (int i = 0; i + 1 < at.Length; i++)
            {
                float u = Mathf.Sqrt(i / (at.Length - 2f));
                var band = new MeshKit();
                band.Quad(new Vector3(-30f, at[i], 9f), new Vector3(30f, at[i], 9f), new Vector3(30f, at[i + 1], 9f), new Vector3(-30f, at[i + 1], 9f), Vector3.back);
                MeshKit.Child(end, "Sky", band.Build("cave sky"), Distant(t => Color.Lerp(Color.Lerp(t.Accent, new Color(1f, 0.95f, 0.85f), 0.6f) * 1.15f, Color.Lerp(t.Fog, t.Accent, 0.5f) * 0.8f, u)), Vector3.zero, Vector3.zero);
            }
            MeshKit sea = new MeshKit(), glint = new MeshKit();
            sea.Quad(new Vector3(-30f, -40f, 8.5f), new Vector3(30f, -40f, 8.5f), new Vector3(30f, -12.6f, 8.5f), new Vector3(-30f, -12.6f, 8.5f), Vector3.back);
            for (int i = 0; i < 46; i++)
            {
                float v = i / 46f, y = Mathf.Lerp(-12.9f, -31f, v * v), w = (1.2f + 6f * Hash(i, 260)) * (0.5f + v), x = 3f + (Hash(i, 261) - 0.5f) * (9f + 14f * v);
                glint.Quad(new Vector3(x - w, y, 8f), new Vector3(x, y - 0.12f - 0.2f * v, 8f), new Vector3(x + w, y, 8f), new Vector3(x, y + 0.12f + 0.2f * v, 8f), Vector3.back);
            }
            MeshKit.Child(end, "Sea", sea.Build("cave sea"), Distant(t => Color.Lerp(Sea, t.Accent, 0.3f) * 0.8f), Vector3.zero, Vector3.zero);
            MeshKit.Child(end, "Glints", glint.Build("cave glints"), Distant(t => Color.Lerp(t.Accent, Color.white, 0.55f)), Vector3.zero, Vector3.zero);
            MeshKit[] stack = Kits(2);
            for (int i = 0; i < 9; i++)
            {
                float x = -6.5f + i * 0.95f, top = -2f + 8f * Mathf.Exp(-(i - 3f) * (i - 3f) / 5f) - 2f * Hash(i, 265);
                Bar(stack, new Vector3(x, -14f, 7.8f), new Vector3(x, top, 7.8f), 0.6f, 0, 0, 1, 1, i + 320);
            }
            Hang(end, "Sea Stack", stack, new[] { Distant(t => Color.Lerp(t.Fog, t.Rock, 0.5f) * 0.9f), Distant(t => Color.Lerp(t.Rock, t.Accent, 0.5f) * 0.8f) });
            var day = new Veil(Making, end);
            veils.Add(day);
            day.Glow(new Vector3(2f, 0f, -12f), new Vector3(70f, 84f, 1f), t => t.Accent * 0.2f);
            day.Glow(new Vector3(2f, -20f, -13f), new Vector3(64f, 20f, 1f), t => t.Accent * 0.14f);
            return end;
        }

        // ---------------------------------------------------------------- the Causeway

        async void Causeway()
        {
            Quarry();
            var pave = new Mesh[4][];
            await Slices.Breath;
            for (int i = 0; i < 4; i++) pave[i] = Paving(i);
            int[] kinds = { 0, 1, 2, 3, 1, 0, 3, 2, 0, 1, 3 };
            for (int i = 0; i < Sections; i++)
            {
                await Slices.Breath;
                Transform t = Dressed("Causeway", pave[kinds[i]], rock);
                t.localRotation = Quaternion.Euler(0f, i % 2 * 180f, 0f);
                Aim(Stream(t, new Vector3(0f, 0f, Back + (i + 0.5f) * Long)));
            }
            Mesh[][] stack = { Bundle(1.9f, 2, -30f, 9f, 9f, 3.4f, 281), Bundle(1.7f, 3, -30f, 3f, 14f, 3.2f, 282), Bundle(2.1f, 2, -30f, 21f, 8f, 4f, 283) };
            for (int i = 0; i < 12; i++)
            {
                await Slices.Breath;
                float s = i % 2 * 2f - 1f;
                Transform t = Dressed("Sea Stack", stack[i % 3], rock);
                t.localRotation = Quaternion.Euler(3f * Mathf.Sin(i * 2f), i * 67f, 4f * Mathf.Sin(i * 1.3f));
                Stream(t, new Vector3(s * (27f + 14f * Hash(i, 284)), 0f, Back + (i + 0.5f) * Span / 12f));
            }
            Stacks();
            WindSeen();
            Water(-22.8f, 128f, 0.5f);
            Foam(-22.8f, 11.5f, 1.5f);
            await Slices.Breath;
            for (int i = 0; i < 20; i++) Spray(i, 20, new Vector3((i % 2 * 2f - 1f) * (14.5f + 9f * Hash(i, 285)), -18.5f, 8f));
        }

        /// <summary>A stretch of the paving, both sides at once: hexagons in shelves going up out of the water, worn low where the lane of sea runs through.</summary>
        static Mesh[] Paving(int kind)
        {
            const int rows = 6;
            float size = Long / (rows * Root3);
            float Top(int q, int r)
            {
                Vector2 c = Columns.At(size, q, r);
                if (Mathf.Abs(c.x) > 52f) return float.NaN;
                if (Mathf.Abs(c.y) > Long * 0.5f + 0.01f) return Top(q, r - (int)Mathf.Sign(c.y) * rows) - 1.5f;
                float edge = Mathf.Cos(c.y / Long * Mathf.PI), ax = Mathf.Abs(c.x) + 2.5f * edge * Mathf.Sin(kind * 2f + Mathf.Sign(c.x));
                float shelf = Mathf.Floor((ax - 9f) / (kind % 2 == 0 ? 4.6f : 6.5f));
                if (shelf < 0f) return -26f + 1.5f * Hash(q, r + kind);
                float h = -23.4f + shelf * (kind % 2 == 0 ? 2.1f : 2.7f) + 1.5f * Hash(q * 3 + kind, r * 5);
                // Pools where some have sunk, and here and there a few standing on.
                float odd = Hash(q * 7 + kind, r * 3 + 1);
                return odd < 0.07f ? h - 2.4f : odd > 0.95f && ax > 17f ? h + 5f : h;
            }
            var k = new Columns(4, size, 2.8f, -32f, kind + 140);
            k.Fill(-17, 17, -14, 14, Top, (q, r) => Outside(size, q, r) ? Skip : new Vector2Int(Tone(q, r, kind).x, Hash(q, r + kind) < 0.4f ? 1 : 2));
            return Done(k.Kits, "paving");
        }

        /// <summary>The landmark of the Causeway: columns that grew outward from one point, like the rays of a sun, with the sun itself low in the heart of them.</summary>
        Transform Rosette()
        {
            Transform end = Node("The Rosette", Vector3.zero);
            const int tones = 7;
            var mats = new Material[tones];
            for (int i = 0; i < tones; i++)
            {
                float u = i / (tones - 1f);
                mats[i] = Distant(t => Color.Lerp(Color.Lerp(t.Fog, t.Rock, 0.12f) * 0.55f, Color.Lerp(t.Rock, t.Accent, 0.72f) * 1.05f, u * u * 0.75f + 0.25f * u));
            }
            MeshKit[] kit = Kits(tones), cliff = Kits(tones);
            var heart = new Vector3(-3f, 1f, 0f);
            float[] from = { 9f, 21f, 34f }, to = { 25f, 38f, 53f };
            int[] many = { 30, 48, 66 };
            int T(float l) => Mathf.Clamp((int)(l * tones), 0, tones - 1);
            for (int ring = 0; ring < 3; ring++)
                for (int i = 0; i < many[ring]; i++)
                {
                    float a = (i + 0.5f * (ring % 2)) / many[ring] * Tunnel.TwoPi, wide = Tunnel.TwoPi * (from[ring] + 0.5f * (to[ring] - from[ring])) / many[ring] * 0.5f;
                    var way = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
                    // Broken short toward the right, where the sea has had it; whole overhead.
                    float reach = to[ring] + 5f * Hash(i, ring + 290) - (Mathf.Cos(a - 0.35f) > 0.8f ? 13f : 0f) * (ring == 2 ? 1f : 0.3f) + 7f * Mathf.Exp(-(a - 2f) * (a - 2f) * 3f) * ring;
                    if (reach < from[ring] + 4f) continue;
                    // Lit from the heart, less and less as they go out, and on the upper side of each by what is left in the sky.
                    float near = 0.9f - ring * 0.22f, sky = way.x > 0f ? 0.22f : -0.05f;
                    Bar(kit, heart + way * from[ring] + Vector3.forward * (ring * 3.5f), heart + way * reach + Vector3.forward * (ring * 3.5f), wide,
                        T(near - 0.45f + sky), T(near - 0.12f - 0.2f * Hash(i, ring + 293)), T(near - 0.23f - sky), T(near - 0.5f), i + ring * 100);
                }
            Hang(end, "Rosette", kit, mats);
            // The cliff it stands in, going down on both sides in broken ranks.
            for (int i = 0; i < 58; i++)
            {
                float x = (i - 28.5f) * 3.6f, top = -6f - 9f * Mathf.InverseLerp(30f, 100f, Mathf.Abs(x)) + 8f * Hash(i, 296) - 11f * Mathf.Exp(-(x + 3f) * (x + 3f) / 160f);
                Bar(cliff, new Vector3(x, -42f, -4f - (i & 1)), new Vector3(x, top, -4f - (i & 1)), 2.1f, x > 0f ? 2 : 0, 1, x > 0f ? 0 : 2, 3, i + 700);
            }
            Hang(end, "Rosette Cliff", cliff, mats);
            Part(end, "Sun", MeshKit.Prism(28, 1f, 0.02f), Distant(t => Color.Lerp(t.Accent, Color.white, 0.5f) * 1.9f), heart + new Vector3(0.6f, -1.2f, 14f), Vector3.zero, new Vector3(4.6f, 4.6f, 1f));
            var glow = new Veil(Making, end);
            veils.Add(glow);
            glow.Glow(heart + Vector3.back * 6f, new Vector3(58f, 58f, 1f), t => t.Accent * 0.34f);
            glow.Glow(new Vector3(heart.x, -21f, -8f), new Vector3(120f, 20f, 1f), t => t.Accent * 0.15f);
            return end;
        }

        void Shore()
        {
            foreach (Length l in seas) l.Drift = 5f;            // the swell comes in to meet you
            foreach (var p in pools)
            {
                Theme t = p.It.Home.Seen;
                float z = p.It.Pos.z, seen = Ease(-14f, 4f, z) * (1f - Ease(80f, 112f, z)), beat = 0.62f + 0.38f * Mathf.Sin(Clock * (p.White ? 0.7f : 1.1f) + p.Late * 40f);
                Color c = p.White ? Color.Lerp(Color.Lerp(t.Fog, Color.white, 0.22f), t.Accent, 0.2f) : t.Accent * (p.Strong * beat * seen);
                c.a = p.White ? p.Strong * beat * seen : 1f;
                Look.Fade(p.R, c, Color.black, 0.999f);
            }
            foreach (var s in sprays)
            {
                // A sea breaks: up fast, then blown away and falling.
                float u = Mathf.Repeat(Clock * 0.21f + s.Late, 1f), up = 1f - Mathf.Exp(-u * 9f), size = s.At.z * (0.35f + 0.9f * up), z = s.It.Pos.z;
                s.It.Pos.x = s.At.x + Mathf.Sign(s.At.x) * 3f * u;
                s.It.Pos.y = s.At.y + s.At.z * (0.75f * up - 0.9f * u * u);
                s.It.T.localScale = new Vector3(size * 1.15f, size, 1f);
                Theme t = s.It.Home.Seen;
                Color c = Color.Lerp(Color.Lerp(t.Fog, Color.white, 0.3f), t.Accent, 0.25f);
                c.a = 0.62f * Ease(0f, 0.05f, u) * (1f - Ease(0.25f, 0.8f, u)) * Ease(-6f, 14f, z) * (1f - Ease(90f, 140f, z));
                Look.Fade(s.R, c, Color.black, 0.999f);
            }
        }
    }
}
