using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// The Spiral Toll (RSG-T146): two motorways wind round the lane like a double helix with the traffic still on them,
    /// booth plazas stand across the way and lift their barriers one after another as you come, confiscated goods ride
    /// the belts either side under a stamping press, and on the horizon the whole road goes round and up the great
    /// corkscrew interchange.
    /// </summary>
    public sealed class Tollway : Winding
    {
        protected override Surface StoneIs => Surface.Plate;
        protected override float StoneTile => 12f;

        // Three turns to the span, so whatever streams keeps its place against the ramps for good.
        const float Pitch = Span / 3f, Road = 21.5f;
        sealed class Booth { public Item It; public Transform Arm, Stop, Go; public float Turn, Up; }
        sealed class Car { public Item It; public float Strand, Lane, Way; }
        sealed class Press { public Transform Head; public float Phase; }
        readonly List<Booth> booths = new List<Booth>();
        readonly List<Car> cars = new List<Car>();
        readonly List<Press> presses = new List<Press>();
        Material line, white, go, dark, stripe;
        Length ramp;
        float wound;
        Transform screw;

        protected override void Raise()
        {
            line = Shine(t => t.Accent * 1.15f);
            white = Shine(t => Color.Lerp(t.Rock, Color.white, 0.55f) * 0.75f);
            go = Shine(t => Color.Lerp(t.Accent, Color.white, 0.75f) * 1.5f);
            dark = Solid(t => t.Rock * 0.34f, 0.16f, Surface.Plate, 12f);
            stripe = Solid(t => Color.Lerp(t.Rock, Color.white, 0.6f), 0.25f);
            Yard();
            Ramps();
            for (int i = 0; i < 3; i++)
            {
                Plaza(Back + i * Pitch + 0.5f, i);
                for (int s = -1; s <= 1; s += 2) Stamp(s, Back + (i + 0.25f) * Pitch, i);
            }
            for (int i = 0; i < 26; i++) Goods(i);
            for (int i = 0; i < 22; i++) Traffic(i);
            Interchange();
        }

        protected override void Dress(Theme t)
        {
            base.Dress(t);
            // It is all indoors and lit from everywhere: more light of its own than rock in the open has.
            foreach (Material m in Stone) m.SetColor("_EmissionColor", m.GetColor("_BaseColor") * 0.3f);
        }

        // ---------------------------------------------------------------- the ground

        /// <summary>The floor of the shed far below, its walls, and the belts.</summary>
        void Yard()
        {
            Loft("Shed", 110f, 20, r =>
            {
                float pier = r % 5 < 2 ? 4f : 0f;
                return new[]
                {
                    new Vector2(-54f, 58f), new Vector2(-66f + pier, 44f), new Vector2(-66f + pier, 6f), new Vector2(-60f + pier, 3f), new Vector2(-60f + pier, -30f), new Vector2(-44f, -32f),
                    new Vector2(-16f, -32f), new Vector2(-15f, -30.6f), new Vector2(15f, -30.6f), new Vector2(16f, -32f),
                    new Vector2(44f, -32f), new Vector2(60f - pier, -30f), new Vector2(60f - pier, 3f), new Vector2(66f - pier, 6f), new Vector2(66f - pier, 44f), new Vector2(54f, 58f)
                };
            }, new[] { dark, Stone[0], Stone[1], Stone[2] }, (r, e) => e == 7 ? 0 : e == 6 || e == 8 || e == 2 || e == 12 ? 3 : e > 3 && e < 11 ? 1 : r % 5 < 2 ? 2 : r % 5 == 3 ? 0 : 1, 1f);

            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * 34f;
                Loft("Belt", 55f, 22, r => new[] { new Vector2(x - 5.6f, -20f), new Vector2(x - 5.6f, -14.6f), new Vector2(x - 4.6f, -14.6f), new Vector2(x - 4.6f, -15.4f), new Vector2(x + 4.6f, -15.4f), new Vector2(x + 4.6f, -14.6f), new Vector2(x + 5.6f, -14.6f), new Vector2(x + 5.6f, -20f) },
                    new[] { dark, Stone[2], Stone[3] }, (r, e) => e == 3 ? (r % 2 == 0 ? 0 : 1) : e == 1 || e == 5 ? 2 : 1, 1f, -9f);
            }

            Transform yard = Node("Yard", Vector3.zero);
            for (int i = 0; i < 10; i++)
            {
                float z = i * 11f;
                for (int k = -1; k <= 1; k++) Block(yard, white, new Vector3(k * 7.5f, -30.5f, z + 3f), new Vector3(0.5f, 0.1f, 5f));
                for (int s = -1; s <= 1; s += 2)
                {
                    // Belt legs, and strings of windows high in the walls.
                    Block(yard, Girder, new Vector3(s * 34f, -26f, z), new Vector3(7f, 12f, 1.2f));
                    if (i % 5 != 0) for (int k = 0; k < 3; k++) if (Hash(i, k + s) > 0.3f) Block(yard, k == 1 ? line : white, new Vector3(s * 57f, 14f + k * 9f, z), new Vector3(0.3f, 0.7f, 6f));
                }
            }
            Strew(yard, 110f);
        }

        // ---------------------------------------------------------------- the ramps

        void Ramps()
        {
            for (int k = 0; k < 2; k++)
            {
                float at = k * Pitch * 0.5f;
                Length deck = Lay("Ramp", Coil(Box(Road, Road + 1.3f, at, 4.6f), Pitch, 1f, 40, Span + Pitch), dark, Pitch);
                if (k == 0) ramp = deck;
                Lay("Ramp Rib", Coil(Box(Road + 1.2f, Road + 2.6f, at, 1.7f), Pitch, 1f, 40, Span + Pitch), Stone[2], Pitch);
                for (int s = -1; s <= 1; s += 2)
                    Lay("Parapet", Coil(Box(Road - 1.1f, Road + 1.6f, at + s * 4.8f, 0.35f), Pitch, 1f, 40, Span + Pitch), Stone[3], Pitch);
            }
            Transform paint = Node("Paint", Vector3.zero);
            const int dashes = 24;
            for (int k = 0; k < 2; k++)
                for (int i = 0; i < dashes; i++)
                {
                    Vector3 a = Way(i / (float)dashes), b = Way((i + 0.45f) / dashes);
                    Beam(paint, white, a, b, 0.3f, 0.3f);
                    // Kerb lights in short lengths, so the road reads as a road and never as a hoop.
                    for (int s = -1; s <= 1; s += 2)
                        for (int d = 0; d < 2; d++) Beam(paint, line, Kerb(i + d * 0.5f, s), Kerb(i + d * 0.5f + 0.26f, s), 0.22f, 0.22f);
                    Vector3 Kerb(float n, int s) => Around((n / dashes + k * 0.5f) * Tunnel.TwoPi, Road - 1.15f, n / dashes * Pitch + s * 4.8f);
                    Vector3 Way(float u) => Around((u + k * 0.5f) * Tunnel.TwoPi, Road - 0.02f, u * Pitch);
                }
            Strew(paint, Pitch);
        }

        static Vector2[] Box(float near, float far, float at, float half) => new[] { new Vector2(near, at - half), new Vector2(far, at - half), new Vector2(far, at + half), new Vector2(near, at + half) };

        void Traffic(int i)
        {
            Transform c = Node("Car", Vector3.zero);
            bool lorry = i % 5 == 2;
            float len = lorry ? 6.4f : 3.4f, high = lorry ? 1.9f : 0.8f;
            Material paint = Stone[1 + i % 3];
            Block(c, paint, new Vector3(0f, 0.35f + high * 0.5f, lorry ? -0.7f : 0f), new Vector3(1.7f, high, lorry ? len - 1.6f : len));
            if (lorry) Block(c, stripe, new Vector3(0f, 1f, len * 0.5f - 0.6f), new Vector3(1.6f, 1.4f, 1.3f));
            else Block(c, dark, new Vector3(0f, 1.4f, -0.2f), new Vector3(1.35f, 0.65f, 1.7f));
            for (int s = -1; s <= 1; s += 2)
            {
                Block(c, go, new Vector3(s * 0.55f, 0.75f, len * 0.5f + 0.05f), new Vector3(0.42f, 0.3f, 0.15f));
                Block(c, line, new Vector3(s * 0.55f, 0.75f, -len * 0.5f - 0.05f), new Vector3(0.5f, 0.24f, 0.15f));
            }
            Weld(c);
            c.localScale = Vector3.one * 1.45f;
            // One road goes down, the other comes back up it.
            int strand = i % 2;
            Item it = Stream(c, new Vector3(Road, 0f, Back + (i + Random.value * 0.6f) * Span / 22f), default, strand == 0 ? Random.Range(0.62f, 0.72f) : Random.Range(1.3f, 1.45f));
            cars.Add(new Car { It = it, Strand = strand * 0.5f, Lane = i / 2 % 2 == 0 ? 2.3f : -2.3f, Way = strand == 0 ? 1f : -1f });
        }

        // ---------------------------------------------------------------- the plazas

        /// <summary>A gantry right across the way: booths under it, booths on top of it, and a barrier at every one.</summary>
        void Plaza(float z, int kind)
        {
            Transform p = Node("Plaza", Vector3.zero);
            Block(p, Stone[1], new Vector3(0f, -21.4f, 0f), new Vector3(104f, 1.6f, 13f));
            Block(p, Stone[3], new Vector3(0f, -20.9f, -6.6f), new Vector3(104f, 0.7f, 0.5f));
            Block(p, Stone[2], new Vector3(0f, 18.4f, 0f), new Vector3(112f, 2f, 11f));
            Block(p, Stone[0], new Vector3(0f, 16.9f, 0f), new Vector3(108f, 1.2f, 8f));
            Block(p, line, new Vector3(0f, 18.4f, -5.6f), new Vector3(112f, 0.35f, 0.2f));
            for (int s = -1; s <= 1; s += 2)
            {
                // Pairs of piers either side of where each ramp goes through.
                foreach (float x in new[] { 16.4f, 28f, 44f })
                    for (int d = -1; d <= 1; d += 2)
                    {
                        Block(p, Stone[2], new Vector3(s * x, -2f, d * 4f), new Vector3(1.5f, 38f, 1.5f));
                        Beam(p, Stone[3], new Vector3(s * x, 10f, d * 4f), new Vector3(s * (x + (x < 20f ? 3.6f : -5f)), 17f, d * 4f), 0.8f, 0.8f);
                    }
                for (int k = 0; k < 3; k++) Block(p, stripe, new Vector3(s * 16.4f, -18f + k * 2.6f, -4.85f), new Vector3(1.6f, 1.2f, 0.2f));
                Block(p, Stone[1], new Vector3(s * 56f, 0f, 0f), new Vector3(8f, 60f, 12f));
                Spire(p, Stone[2], new Vector3(s * 56f, 30f, 0f), new Vector3(6f, 15f, 6f), new Vector3(0f, 45f, 0f), 4);
            }
            // The sign: three great arrowheads pointing down the road.
            for (int k = -1; k <= 1; k++)
            {
                var at = new Vector3(k * 14f, 24.5f - Mathf.Abs(k) * 1.2f, -3.2f);
                Part(p, "Board", MeshKit.Prism(6, 5.4f, 0.8f), dark, at + new Vector3(0f, 0f, 0.5f), Vector3.zero, Vector3.one);
                for (int j = 0; j < 2; j++)
                    for (int s = -1; s <= 1; s += 2) Beam(p, line, at + new Vector3(s * 2.6f, 2.6f - j * 2.4f, 0f), at + new Vector3(0f, 0.2f - j * 2.4f, 0f), 0.6f, 0.4f);
                Beam(p, Girder, at + new Vector3(0f, -5f, 1.4f), new Vector3(at.x, 19f, -1.8f), 0.8f, 0.8f);
            }
            for (int i = 0; i < 11; i++)
            {
                float x = (i - 5) * 9f;
                Cabin(p, new Vector3(x, -20.6f, 0f));
                if (Mathf.Abs(i - 5) > 2) Cabin(p, new Vector3(x, 19.4f, 0f));
                Part(p, "Down Light", MeshKit.Octa(1f, 0.35f, 0.35f), white, new Vector3(x + 4.5f, 16.2f, -4.2f), Vector3.zero, Vector3.one * 1.1f);
            }
            Weld(p);
            Item it = Aim(Stream(p, new Vector3(0f, 0f, z)));
            for (int i = 0; i < 10; i++)
            {
                float x = (i - 5) * 9f + 2.3f;
                // They go up in a wave, outward from the middle or along the line.
                float turn = kind == 1 ? i * 0.9f : Mathf.Abs(i - 4.5f) * 1.8f;
                Barrier(p, it, new Vector3(x, -17.8f, -1.4f), turn);
                if (Mathf.Abs(i - 4.5f) > 2.6f) Barrier(p, it, new Vector3(x, 22.2f, -1.4f), turn + 2f);
            }
        }

        void Cabin(Transform p, Vector3 at)
        {
            Block(p, Stone[2], at + new Vector3(0f, 1f, 0f), new Vector3(3.2f, 2f, 5f));
            Block(p, white, at + new Vector3(0f, 2.65f, 0f), new Vector3(2.7f, 1.2f, 4.4f));
            for (int k = -1; k <= 1; k++) Block(p, Stone[0], at + new Vector3(k * 1.35f, 2.65f, 0f), new Vector3(0.35f, 1.4f, 4.7f));
            Block(p, Stone[3], at + new Vector3(0f, 3.6f, 0f), new Vector3(4.2f, 0.6f, 6.2f));
            Part(p, "Nose", MeshKit.Prism(3, 1.7f, 1.3f, Mathf.PI * 0.5f), stripe, at + new Vector3(0f, 0.7f, -3.4f), Vector3.zero, Vector3.one);
        }

        void Barrier(Transform p, Item it, Vector3 hinge, float turn)
        {
            Transform arm = Joint(p, hinge), pole = Joint(arm, Vector3.zero);
            const float long_ = 5f;
            for (int k = 0; k < 5; k++) Block(pole, k % 2 == 0 ? line : stripe, new Vector3((k + 0.5f) * long_ / 5f, 0f, 0f), new Vector3(long_ / 5f, 0.45f, 0.35f));
            Block(pole, Girder, new Vector3(-0.7f, 0f, 0f), new Vector3(1.2f, 0.9f, 0.7f));
            Weld(pole);
            Transform stop = Part(p, "Stop", MeshKit.Octa(0.55f, 0.55f, 0.3f), line, hinge + new Vector3(-2.3f, 2.5f, -1.8f), Vector3.zero, Vector3.one);
            Transform on = Part(p, "Go", MeshKit.Octa(0.7f, 0.7f, 0.3f), go, hinge + new Vector3(-2.3f, 2.5f, -1.8f), Vector3.zero, Vector3.one);
            booths.Add(new Booth { It = it, Arm = arm, Stop = stop, Go = on, Turn = turn });
        }

        // ---------------------------------------------------------------- the customs shed

        /// <summary>The press: a block of iron the size of a house that comes down on whatever is under it.</summary>
        void Stamp(int side, float z, int kind)
        {
            Transform p = Node("Press", Vector3.zero);
            for (int s = -1; s <= 1; s += 2)
            {
                Block(p, Stone[1], new Vector3(s * 7.6f, 0f, 0f), new Vector3(2.4f, 44f, 6f));
                Block(p, Stone[3], new Vector3(s * 7.6f, -14f, -3.1f), new Vector3(2.8f, 1f, 0.6f));
                Block(p, line, new Vector3(s * 7.6f, 3f, -3.1f), new Vector3(0.35f, 20f, 0.2f));
            }
            Block(p, Stone[2], new Vector3(0f, 21f, 0f), new Vector3(20f, 5f, 8f));
            Part(p, "Wheel", Gear(12, 0.2f), Stone[3], new Vector3(0f, 21f, -4.6f), Vector3.zero, Vector3.one * 4.4f);
            Weld(p);
            Transform head = Joint(p, new Vector3(0f, 6f, 0f));
            Block(head, Girder, new Vector3(0f, 11f, 0f), new Vector3(2.6f, 18f, 2.6f));
            Block(head, Stone[3], new Vector3(0f, 1.2f, 0f), new Vector3(12f, 4f, 7.6f));
            for (int k = 0; k < 6; k++) Block(head, k % 2 == 0 ? stripe : dark, new Vector3((k - 2.5f) * 2f, 0f, -3.9f), new Vector3(1.2f, 1.5f, 0.2f), new Vector3(0f, 0f, -28f));
            Block(head, line, new Vector3(0f, -1.1f, 0f), new Vector3(10f, 0.6f, 6.4f));
            Weld(head);
            presses.Add(new Press { Head = head, Phase = kind * 0.37f + (side > 0 ? 0.5f : 0f) });
            Aim(Stream(p, new Vector3(side * 34f, 0f, z)));
        }

        /// <summary>What was taken off people on the way down: mostly crates, a piano, a bear.</summary>
        void Goods(int i)
        {
            Transform g = Node("Goods", Vector3.zero);
            int side = i % 2 * 2 - 1, kind = i % 13;
            if (kind == 4)
            {
                // A grand piano with its lid up.
                Block(g, dark, new Vector3(0f, 2.9f, 0f), new Vector3(6f, 1.3f, 5.6f));
                Block(g, dark, new Vector3(1.5f, 5.4f, 1f), new Vector3(5.6f, 0.25f, 5f), new Vector3(0f, 0f, 42f));
                Block(g, white, new Vector3(-3.3f, 2.8f, 0f), new Vector3(1.1f, 0.3f, 5f));
                for (int k = 0; k < 3; k++) Spire(g, Stone[2], new Vector3(k == 2 ? 2f : -2f, 2.4f, k == 0 ? -2f : k == 1 ? 2f : 0f), new Vector3(0.6f, 2.4f, 0.6f), new Vector3(180f, 0f, 0f), 4);
            }
            else if (kind == 7)
            {
                // A stuffed bear, sitting down, waiting its turn.
                Lump(g, Stone[2], new Vector3(0f, 2.6f, 0f), new Vector3(2.6f, 2.8f, 2.3f));
                Lump(g, Stone[2], new Vector3(0f, 6.2f, -0.2f), Vector3.one * 1.9f);
                Lump(g, Stone[3], new Vector3(0f, 5.8f, -1.8f), Vector3.one * 0.8f);
                for (int s = -1; s <= 1; s += 2)
                {
                    Lump(g, Stone[3], new Vector3(s * 1.4f, 7.8f, 0f), Vector3.one * 0.7f);
                    Lump(g, Stone[1], new Vector3(s * 1.7f, 1f, -2.4f), new Vector3(1f, 1f, 1.9f));
                    Lump(g, Stone[1], new Vector3(s * 2.6f, 3.6f, -0.8f), new Vector3(0.8f, 1.7f, 0.9f));
                    Lump(g, white, new Vector3(s * 0.65f, 6.6f, -1.9f), Vector3.one * 0.22f);
                }
            }
            else
            {
                float a = 4.2f + 2.6f * Hash(i, 1), h = 3.6f + 3f * Hash(i, 2), top = 0f;
                for (int k = 0; k <= (Hash(i, 3) > 0.55f ? 1 : 0); k++)
                {
                    float w = k == 0 ? a : a * 0.62f, y = h * (k == 0 ? 1f : 0.6f);
                    Transform c = Joint(g, new Vector3(0f, top, 0f));
                    c.localRotation = Quaternion.Euler(0f, (Hash(i, 4 + k) - 0.5f) * 36f, 0f);
                    Block(c, Stone[(i + k) % 3], new Vector3(0f, y * 0.5f, 0f), new Vector3(w, y, w));
                    for (int s = -1; s <= 1; s += 2)
                    {
                        Block(c, Stone[3], new Vector3(s * w * 0.46f, y * 0.5f, 0f), new Vector3(w * 0.12f, y * 1.03f, w * 1.05f));
                        Block(c, Stone[3], new Vector3(0f, y * (0.5f + s * 0.45f), 0f), new Vector3(w * 1.03f, y * 0.1f, w * 1.05f));
                    }
                    Part(c, "Seal", MeshKit.Star(8, 1f, 0.7f, 0.1f), line, new Vector3(0f, y * 0.5f, -w * 0.53f), new Vector3(0f, 0f, 14f), Vector3.one * w * 0.2f);
                    top += y;
                }
            }
            Weld(g);
            g.localRotation = Quaternion.Euler(0f, side * 16f, 0f);
            Aim(Stream(g, new Vector3(side * 34f, -15.3f, Back + (i + 0.5f) * Span / 26f), default, 0.78f));
        }

        // ---------------------------------------------------------------- the horizon

        /// <summary>The interchange: a road that climbs round and round itself, wider at every turn, and never gets off.</summary>
        void Interchange()
        {
            Material bed = Distant(t => Color.Lerp(t.Fog, t.Background, 0.45f)), side = Distant(t => Color.Lerp(t.Fog, t.Rock, 0.62f)), edge = Distant(t => t.Accent * 1.1f), lamp = Distant(t => Color.Lerp(t.Accent, Color.white, 0.6f) * 1.1f);
            screw = Node("Interchange", Vector3.zero);
            const int n = 260;
            const float turns = 7f;
            for (int k = 0; k < 2; k++)
            {
                MeshKit deck = new MeshKit(), wall = new MeshKit(), glow = new MeshKit();
                float hand = k * Mathf.PI;
                for (int i = 0; i < n; i++)
                {
                    float a = i / (float)n, b = (i + 1f) / n;
                    deck.Quad(P(a, 0f, 0f), P(a, 1f, 0f), P(b, 1f, 0f), P(b, 0f, 0f), Vector3.down);
                    deck.Quad(P(a, 0f, 0.05f), P(a, 1f, 0.05f), P(b, 1f, 0.05f), P(b, 0f, 0.05f), Vector3.up);
                    Vector3 outward = P(a, 1f, 0f) - P(a, 0f, 0f);
                    wall.Quad(P(a, 1f, 0f), P(b, 1f, 0f), P(b, 1f, 1.7f), P(a, 1f, 1.7f), outward);
                    wall.Quad(P(a, 0f, 0f), P(b, 0f, 0f), P(b, 0f, 1.2f), P(a, 0f, 1.2f), -outward);
                    glow.Quad(P(a, 1.01f, 1.7f), P(b, 1.01f, 1.7f), P(b, 1.01f, 2.15f), P(a, 1.01f, 2.15f), outward);
                    if (i % 9 == 4) Part(screw, "Lamp", MeshKit.Octa(1f, 1f, 1f), lamp, P(a, 1.02f, 0.9f), Vector3.zero, Vector3.one * 0.55f);
                }
                MeshKit.Make("Deck", deck.Build("deck"), bed, screw);
                MeshKit.Make("Wall", wall.Build("wall"), side, screw);
                MeshKit.Make("Edge", glow.Build("edge"), edge, screw);

                Vector3 P(float u, float across, float up)
                {
                    // To a point at both ends.
                    float full = Mathf.Min(1f, 10f * Mathf.Min(u, 1f - u)), ang = u * turns * Mathf.PI + hand;
                    float r = 7f + 26f * Mathf.Pow(u, 1.5f) + (across - 0.5f) * 8f * full;
                    return new Vector3(Mathf.Cos(ang) * r, -38f + 84f * u + up * full, Mathf.Sin(ang) * r);
                }
            }
            Part(screw, "Mast", MeshKit.Pyramid(8, 1f, 1f), side, new Vector3(0f, -46f, 0f), Vector3.zero, new Vector3(4f, 110f, 4f));
            Weld(screw);
        }

        // ---------------------------------------------------------------- motion

        protected override void Live(float dt, float speed)
        {
            wound = ramp.Off;
            foreach (Car c in cars)
            {
                float z = c.It.Pos.z, a = At(z - c.Lane, c.Strand);
                Vector3 inward = -Around(a, 1f, 0f), ahead = new Vector3(-Mathf.Sin(a) * Tunnel.TwoPi * Road / Pitch, Mathf.Cos(a) * Tunnel.TwoPi * Road / Pitch, 1f);
                c.It.T.localPosition = Around(a, Road, z) + Rail.Bend(z);
                c.It.T.localRotation = Quaternion.LookRotation(ahead * c.Way, inward);
            }
            foreach (Booth b in booths)
            {
                float z = b.It.Pos.z, up = Ease(74f - b.Turn * 3.2f, 60f - b.Turn * 3.2f, z);
                // Quick, with a bounce at the top.
                b.Up = up + Mathf.Sin(up * Mathf.PI) * 0.12f;
                b.Arm.localRotation = Quaternion.Euler(0f, 0f, b.Up * 86f);
                bool open = up > 0.15f;
                if (b.Go.gameObject.activeSelf != open) { b.Go.gameObject.SetActive(open); b.Stop.gameObject.SetActive(!open); }
            }
            foreach (Press p in presses)
            {
                // Up slowly, a wait, and down all at once.
                float t = Mathf.Repeat(Clock * 0.55f + p.Phase, 1f);
                float high = t < 0.1f ? 1f - (t / 0.1f) * (t / 0.1f) : t < 0.3f ? 0f : Ease(0.3f, 0.85f, t);
                p.Head.localPosition = new Vector3(0f, Mathf.Lerp(-7f, 6f, high), 0f);
            }
            Horizon(screw, FarOff);
            screw.localPosition += new Vector3(0f, 6f, 0f);
            screw.localRotation = Quaternion.Euler(0f, -Clock * 20f, 0f);
        }

        /// <summary>The angle a ramp has got to at depth z.</summary>
        float At(float z, float strand) => ((z + wound - Back) / Pitch + strand) * Tunnel.TwoPi;
    }
}
