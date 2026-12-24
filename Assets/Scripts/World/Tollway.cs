using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// The Cordon's line (RSG-T146, RSG-T172): two freight ramps wind round the lane in a double helix with armoured haulers
    /// still running on them, fortified gates stand across the way and lift their barrier arms one after another as you
    /// come, stripped ships ride the belts either side under a hull press, and on the horizon stands the hold itself, tier on
    /// tier of docking arms with seized hulls hung from them.
    /// </summary>
    public sealed class Tollway : Winding
    {
        protected override Surface StoneIs => Surface.Plate;
        protected override float StoneTile => 12f;

        // Three turns to the span, so whatever streams keeps its place against the ramps for good.
        const float Pitch = Span / 3f, Road = 21.5f;
        sealed class Post { public Item It; public Transform Arm, Stop, Go; public float Turn, Up; }
        sealed class Hauler { public Item It; public float Strand, Lane, Way; }
        sealed class Press { public Transform Head; public float Phase; }
        readonly List<Post> posts = new List<Post>();
        readonly List<Hauler> haulers = new List<Hauler>();
        readonly List<Press> presses = new List<Press>();
        Material line, white, go, dark, stripe;
        Length ramp;
        float wound;
        Transform hold;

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
                Gate(Back + i * Pitch + 0.5f, i);
                for (int s = -1; s <= 1; s += 2) Stamp(s, Back + (i + 0.25f) * Pitch, i);
            }
            for (int i = 0; i < 26; i++) Goods(i);
            for (int i = 0; i < 22; i++) Traffic(i);
            Hold();
        }

        protected override void Dress(Theme t)
        {
            base.Dress(t);
            // It is all indoors and lit from everywhere: more light of its own than rock in the open has.
            foreach (Material m in Stone) m.SetColor("_EmissionColor", m.GetColor("_BaseColor") * 0.3f);
        }

        // ---------------------------------------------------------------- the ground

        /// <summary>The floor of the yard far below, its walls, and the belts.</summary>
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
                    // Two rails for the haulers to run on.
                    for (int s = -1; s <= 1; s += 2) Beam(paint, Stone[3], Way(i / (float)dashes, s * 2.3f), Way((i + 0.9f) / dashes, s * 2.3f), 0.5f, 0.35f);
                    // Marker lights a long way apart, so the ramp never draws a hoop of light round the lane.
                    if (i % 4 == 0) for (int s = -1; s <= 1; s += 2) Beam(paint, line, Kerb(i, s), Kerb(i + 0.22f, s), 0.22f, 0.22f);
                    Vector3 Kerb(float n, int s) => Around((n / dashes + k * 0.5f) * Tunnel.TwoPi, Road - 1.15f, n / dashes * Pitch + s * 4.8f);
                    Vector3 Way(float u, float off) => Around((u + k * 0.5f) * Tunnel.TwoPi, Road - 0.1f, u * Pitch + off);
                }
            Strew(paint, Pitch);
        }

        static Vector2[] Box(float near, float far, float at, float half) => new[] { new Vector2(near, at - half), new Vector2(far, at - half), new Vector2(far, at + half), new Vector2(near, at + half) };

        void Traffic(int i)
        {
            Transform c = Node("Hauler", Vector3.zero);
            // Every fifth is a freight carrier, the rest are its escort: sloped armour, a turret, one slit of light ahead.
            bool freight = i % 5 == 2;
            float len = freight ? 6.4f : 3.6f, high = freight ? 1.5f : 0.75f;
            Material plate = Stone[1 + i % 3];
            Block(c, plate, new Vector3(0f, 0.35f + high * 0.5f, -0.2f), new Vector3(1.9f, high, len - 0.6f));
            Block(c, plate, new Vector3(0f, 0.3f + high * 0.45f, len * 0.5f - 0.35f), new Vector3(1.7f, high * 0.8f, 0.9f), new Vector3(32f, 0f, 0f));
            for (int s = -1; s <= 1; s += 2) Block(c, dark, new Vector3(s * 1.02f, 0.4f, -0.1f), new Vector3(0.3f, 0.7f, len));
            float deck = 0.35f + high;
            if (freight) for (int k = 0; k < 3; k++) Block(c, k == 1 ? dark : Stone[3], new Vector3(0f, deck + 0.12f, -1.9f + k * 1.6f), new Vector3(1.75f, 0.3f, 1.3f));
            Block(c, dark, new Vector3(0f, deck + 0.25f, freight ? 2f : -0.3f), new Vector3(1f, 0.5f, 1.2f));
            for (int s = -1; s <= 1; s += 2) Beam(c, Girder, new Vector3(s * 0.22f, deck + 0.3f, freight ? 2.4f : 0.1f), new Vector3(s * 0.22f, deck + 0.42f, freight ? 4f : 1.8f), 0.13f, 0.13f);
            Block(c, go, new Vector3(0f, 0.75f, len * 0.5f + 0.05f), new Vector3(0.9f, 0.12f, 0.2f));
            Block(c, line, new Vector3(0f, 0.7f, -len * 0.5f + 0.05f), new Vector3(1.2f, 0.18f, 0.2f));
            Weld(c);
            c.localScale = Vector3.one * 1.45f;
            // One ramp goes down, the other comes back up.
            int strand = i % 2;
            Item it = Stream(c, new Vector3(Road, 0f, Back + (i + Random.value * 0.6f) * Span / 22f), default, strand == 0 ? Random.Range(0.62f, 0.72f) : Random.Range(1.3f, 1.45f));
            haulers.Add(new Hauler { It = it, Strand = strand * 0.5f, Lane = i / 2 % 2 == 0 ? 2.3f : -2.3f, Way = strand == 0 ? 1f : -1f });
        }

        // ---------------------------------------------------------------- the gates

        /// <summary>A gantry right across the way: gun posts under it and on top of it, and a barrier arm at every one.</summary>
        void Gate(float z, int kind)
        {
            Transform p = Node("Gate", Vector3.zero);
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
            // Three twin-gun turrets on the crossbeam, trained up the lane.
            for (int k = -1; k <= 1; k++)
            {
                var at = new Vector3(k * 14f, 21.4f, -2.4f);
                Block(p, Stone[1], at + new Vector3(0f, -1f, 0.6f), new Vector3(8f, 1.4f, 7f));
                Block(p, dark, at + new Vector3(0f, 1f, 0.8f), new Vector3(6f, 2.8f, 5f));
                Block(p, Stone[2], at + new Vector3(0f, 1.1f, -1.9f), new Vector3(5.4f, 2.6f, 2f), new Vector3(-28f, 0f, 0f));
                Block(p, Stone[3], at + new Vector3(0f, 2.7f, 1f), new Vector3(4.6f, 0.7f, 3.6f));
                for (int s = -1; s <= 1; s += 2)
                {
                    Beam(p, Girder, at + new Vector3(s * 1.4f, 1.1f, -2f), at + new Vector3(s * 1.4f, 0.4f, -9f), 0.8f, 0.8f);
                    Beam(p, dark, at + new Vector3(s * 1.4f, 0.4f, -8.6f), at + new Vector3(s * 1.4f, 0.25f, -10f), 1.1f, 1.1f);
                }
                Block(p, line, at + new Vector3(0f, 2.1f, -2.6f), new Vector3(1.8f, 0.3f, 0.3f));
            }
            for (int i = 0; i < 11; i++)
            {
                float x = (i - 5) * 9f;
                Bunker(p, new Vector3(x, -20.6f, 0f));
                if (Mathf.Abs(i - 5) > 2) Bunker(p, new Vector3(x, 19.4f, 0f));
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

        void Bunker(Transform p, Vector3 at)
        {
            Block(p, Stone[2], at + new Vector3(0f, 1.2f, 0f), new Vector3(3.8f, 2.4f, 5.6f));
            Block(p, Stone[1], at + new Vector3(0f, 1.4f, -2.9f), new Vector3(3.6f, 2.6f, 1.2f), new Vector3(-30f, 0f, 0f));
            Block(p, dark, at + new Vector3(0f, 2.9f, 0f), new Vector3(3f, 1.1f, 4.6f));
            Block(p, line, at + new Vector3(0f, 2.95f, -2.35f), new Vector3(2.2f, 0.22f, 0.2f));
            Block(p, Stone[3], at + new Vector3(0f, 3.7f, 0f), new Vector3(4.2f, 0.7f, 6f));
            Beam(p, Girder, at + new Vector3(0f, 2.5f, -2.2f), at + new Vector3(0f, 2.3f, -5.6f), 0.45f, 0.45f);
        }

        void Barrier(Transform p, Item it, Vector3 hinge, float turn)
        {
            Transform arm = Joint(p, hinge), pole = Joint(arm, Vector3.zero);
            const float long_ = 5f;
            Block(pole, Stone[3], new Vector3(long_ * 0.5f, 0f, 0f), new Vector3(long_, 0.9f, 0.7f));
            for (int k = 0; k < 3; k++) Block(pole, dark, new Vector3((k + 0.5f) * long_ / 3f, 0f, -0.1f), new Vector3(0.5f, 1.2f, 0.8f));
            Block(pole, line, new Vector3(long_ * 0.5f, -0.3f, -0.4f), new Vector3(long_ * 0.9f, 0.14f, 0.1f));
            Block(pole, Girder, new Vector3(-0.7f, 0f, 0f), new Vector3(1.2f, 0.9f, 0.7f));
            Weld(pole);
            Transform stop = Part(p, "Stop", MeshKit.Octa(0.55f, 0.55f, 0.3f), line, hinge + new Vector3(-2.3f, 2.5f, -1.8f), Vector3.zero, Vector3.one);
            Transform on = Part(p, "Go", MeshKit.Octa(0.7f, 0.7f, 0.3f), go, hinge + new Vector3(-2.3f, 2.5f, -1.8f), Vector3.zero, Vector3.one);
            posts.Add(new Post { It = it, Arm = arm, Stop = stop, Go = on, Turn = turn });
        }

        // ---------------------------------------------------------------- the stripping yard

        /// <summary>The hull press: a block of iron that comes down on whatever is under it.</summary>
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

        /// <summary>What was cut out of the seized ships: sealed cargo, warheads in their cradle, drive nozzles, a fighter with its wings off.</summary>
        void Goods(int i)
        {
            Transform g = Node("Goods", Vector3.zero);
            int side = i % 2 * 2 - 1, kind = i % 13;
            if (kind == 4)
            {
                // Three warheads in a cradle.
                for (int k = -1; k <= 1; k++)
                {
                    var at = new Vector3(k * 2.1f, k == 0 ? 3.6f : 1.9f, 0f);
                    Part(g, "Casing", MeshKit.Prism(8, 1f, 1f), Stone[2], at, Vector3.zero, new Vector3(0.95f, 0.95f, 6.4f));
                    Spire(g, Stone[3], at + new Vector3(0f, 0f, -3.2f), new Vector3(0.95f, 2.2f, 0.95f), new Vector3(-90f, 0f, 0f), 8);
                    Part(g, "Band", MeshKit.Prism(8, 1f, 1f), line, at + new Vector3(0f, 0f, -2.2f), Vector3.zero, new Vector3(1f, 1f, 0.25f));
                    for (int f = 0; f < 2; f++) Block(g, dark, at + new Vector3(0f, 0f, 2.8f), new Vector3(2.7f, 0.18f, 1.2f), new Vector3(0f, 0f, 45f + f * 90f));
                }
                for (int s = -1; s <= 1; s += 2) Block(g, dark, new Vector3(0f, 0.7f, s * 1.8f), new Vector3(6.6f, 1.4f, 0.6f));
            }
            else if (kind == 7)
            {
                // A drive nozzle, unbolted, its throat still toward you.
                Part(g, "Drive", MeshKit.Prism(10, 1f, 1f), Stone[1], new Vector3(0f, 3.4f, 1.6f), Vector3.zero, new Vector3(2.5f, 2.5f, 4.4f));
                Part(g, "Bell", MeshKit.Prism(12, 1f, 1f), Stone[2], new Vector3(0f, 3.4f, -1.6f), Vector3.zero, new Vector3(3.2f, 3.2f, 1.6f));
                Part(g, "Throat", MeshKit.Prism(12, 1f, 1f), dark, new Vector3(0f, 3.4f, -2.45f), Vector3.zero, new Vector3(2.6f, 2.6f, 0.2f));
                for (int k = 0; k < 6; k++) Block(g, Stone[3], new Vector3(0f, 3.4f, 0f) + Around(k * Tunnel.TwoPi / 6f, 2.75f, 1.2f), new Vector3(0.5f, 0.5f, 4f));
                for (int s = -1; s <= 1; s += 2) Block(g, dark, new Vector3(s * 1.9f, 0.6f, 0.8f), new Vector3(0.8f, 1.3f, 4.6f));
            }
            else if (kind == 10)
            {
                // A fighter: fuselage, canopy, one stub of wing left.
                Part(g, "Fuselage", MeshKit.Octa(1.5f, 1.2f, 5f), Stone[2], new Vector3(0f, 2.2f, 0f), Vector3.zero, Vector3.one);
                Part(g, "Canopy", MeshKit.Octa(0.7f, 0.7f, 1.6f), dark, new Vector3(0f, 3.1f, -1.4f), Vector3.zero, Vector3.one);
                Block(g, Stone[1], new Vector3(1.9f, 2f, 1.4f), new Vector3(2.4f, 0.25f, 2.6f), new Vector3(0f, 28f, 6f));
                Block(g, Stone[1], new Vector3(-1.3f, 2f, 1.4f), new Vector3(1f, 0.25f, 2.2f), new Vector3(0f, -28f, -4f));
                Block(g, Stone[3], new Vector3(0f, 3.8f, 3f), new Vector3(0.25f, 2.6f, 1.6f), new Vector3(-24f, 0f, 0f));
                for (int s = -1; s <= 1; s += 2) Block(g, dark, new Vector3(0f, 0.6f, s * 2f), new Vector3(4f, 1.2f, 0.6f));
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
                    Block(c, line, new Vector3(w * 0.22f, y * 0.5f, -w * 0.52f), new Vector3(w * 0.3f, 0.22f, 0.12f));
                    top += y;
                }
            }
            Weld(g);
            g.localRotation = Quaternion.Euler(0f, side * 16f, 0f);
            Aim(Stream(g, new Vector3(side * 34f, -15.3f, Back + (i + 0.5f) * Span / 26f), default, 0.78f));
        }

        // ---------------------------------------------------------------- the horizon

        /// <summary>The hold: a tower as tall as the sky, docking arms on every tier, and what the Cordon has taken hanging from them.</summary>
        void Hold()
        {
            Material core = Distant(t => Color.Lerp(t.Fog, t.Background, 0.5f)), side = Distant(t => Color.Lerp(t.Fog, t.Rock, 0.5f)), pale = Distant(t => Color.Lerp(t.Fog, t.Rock, 0.72f)), lamp = Distant(t => t.Accent * 1.1f);
            hold = Node("Hold", Vector3.zero);
            Part(hold, "Mast", MeshKit.Pyramid(8, 1f, 1f), side, new Vector3(0f, -46f, 0f), Vector3.zero, new Vector3(9f, 118f, 9f));
            for (int k = 0; k < 6; k++)
            {
                float y = -30f + k * 13f, wide = 9.5f - k * 1.1f, reach = 27f - k * 2.6f;
                Part(hold, "Tier", MeshKit.Prism(8, 1f, 1f), pale, new Vector3(0f, y, 0f), new Vector3(90f, 0f, 0f), new Vector3(wide, wide, 2.6f));
                Part(hold, "Tier Foot", MeshKit.Prism(8, 1f, 1f), core, new Vector3(0f, y - 2.6f, 0f), new Vector3(90f, 0f, 0f), new Vector3(wide * 0.8f, wide * 0.8f, 3f));
                for (int n = 0; n < 4; n++)
                {
                    // An arm, its brace, and the ship under it: some long, some broken short.
                    Transform arm = Joint(hold, new Vector3(0f, y, 0f));
                    arm.localRotation = Quaternion.Euler(0f, n * 90f + k * 37f, 0f);
                    float far = reach * (0.8f + 0.3f * Hash(k, n + 60)), long_ = 7f + 7f * Hash(k, n + 64);
                    Beam(arm, side, Vector3.zero, new Vector3(0f, 0f, far), 1.3f, 1.1f);
                    Beam(arm, side, new Vector3(0f, -6f, wide * 0.4f), new Vector3(0f, -0.4f, far * 0.7f), 0.6f, 0.6f);
                    for (int s = -1; s <= 1; s += 2) Beam(arm, core, new Vector3(0f, 0f, far - 1f + s * 1.6f), new Vector3(0f, -3f, far - 1f + s * 1.6f), 0.4f, 0.4f);
                    Transform ship = Joint(arm, new Vector3(0f, -4.2f, far - 1f));
                    ship.localRotation = Quaternion.Euler(0f, 90f, (Hash(k, n + 68) - 0.5f) * 16f);
                    Part(ship, "Hull", MeshKit.Octa(1.4f, 1.3f, long_ * 0.5f), pale, Vector3.zero, Vector3.zero, Vector3.one);
                    Block(ship, core, new Vector3(0f, 0f, long_ * 0.2f), new Vector3(2.4f, 2f, long_ * 0.35f));
                    Block(ship, pale, new Vector3(0f, 1.5f, long_ * 0.12f), new Vector3(0.9f, 1.5f, 1.8f));
                    Block(arm, lamp, new Vector3(0f, 0.9f, far), new Vector3(0.7f, 0.5f, 0.7f));
                }
            }
            Weld(hold);
        }

        // ---------------------------------------------------------------- motion

        protected override void Live(float dt, float speed)
        {
            wound = ramp.Off;
            foreach (Hauler c in haulers)
            {
                float z = c.It.Pos.z, a = At(z - c.Lane, c.Strand);
                Vector3 inward = -Around(a, 1f, 0f), ahead = new Vector3(-Mathf.Sin(a) * Tunnel.TwoPi * Road / Pitch, Mathf.Cos(a) * Tunnel.TwoPi * Road / Pitch, 1f);
                c.It.T.localPosition = Around(a, Road, z) + Rail.Bend(z);
                c.It.T.localRotation = Quaternion.LookRotation(ahead * c.Way, inward);
            }
            foreach (Post b in posts)
            {
                float z = b.It.Pos.z, up = Ease(74f - b.Turn * 3.2f, 60f - b.Turn * 3.2f, z);
                // Quick, and a little past the stop.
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
            Horizon(hold, FarOff);
            hold.localPosition += new Vector3(0f, 6f, 0f);
            hold.localRotation = Quaternion.Euler(0f, -Clock * 4f, 0f);
        }

        /// <summary>The angle a ramp has got to at depth z.</summary>
        float At(float z, float strand) => ((z + wound - Back) / Pitch + strand) * Tunnel.TwoPi;
    }
}
