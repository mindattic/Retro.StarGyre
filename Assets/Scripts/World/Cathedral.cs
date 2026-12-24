using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// A canyon the Called have carved into a temple (RSG-T123, RSG-T172): a stair climbs away on both sides, hooded giants
    /// stand in the walls with a slit of light where a face should be, bell towers lean together over the lane with a bridge
    /// between their belfries, and at the far end stands the great front with its window lit. The pilgrims on the steps lift
    /// their lamps as you come by.
    /// </summary>
    public sealed class Cathedral : Winding
    {
        protected override Surface StoneIs => Surface.Stone;
        protected override float StoneTile => 12f;

        const float Bay = 220f / 6f;
        sealed class Crowd { public Item It; public Transform Lamps; public float Phase; }
        readonly List<Crowd> crowds = new List<Crowd>();
        readonly List<Transform> bells = new List<Transform>(), lanterns = new List<Transform>();
        readonly List<Item> embers = new List<Item>();
        readonly Material[] robe = new Material[4];     // worn smooth, so the giants stand out from the masonry behind them
        Material flame, bronze, shadow;
        Transform front;

        protected override void Raise()
        {
            flame = Shine(t => Color.Lerp(t.Accent, new Color(1f, 0.72f, 0.35f), 0.35f) * 1.5f);
            bronze = Solid(t => Color.Lerp(t.Accent, t.Rock, 0.55f) * 0.65f, 0.15f);
            shadow = Solid(t => t.Rock * 0.16f, 0.1f);
            for (int i = 0; i < robe.Length; i++) { float tone = 0.3f + 0.11f * i; robe[i] = Solid(t => Color.Lerp(t.Rock, t.Background, 0.25f) * tone, 0.12f); }
            Walls();
            for (int i = 0; i < 6; i++)
            {
                float z = Back + i * Bay;
                Giant(-1, i, z + Bay * 0.2f);
                Giant(1, i + 3, z + Bay * 0.35f);
                if (i % 2 == 0) Rib(z + Bay * 0.78f);
                else Belfries(z + Bay * 0.8f);
            }
            for (int i = 0; i < 30; i++) Pilgrims(i);
            for (int i = 0; i < 40; i++)
                embers.Add(Stream("Ember", MeshKit.Octa(1f, 1.6f, 1f), flame, new Vector3((i % 2 * 2 - 1) * Random.Range(13f, 24f), Random.Range(-18f, 22f), AnyZ), Vector3.zero, Vector3.one * Random.Range(0.05f, 0.11f)));
            WestFront();
        }

        static readonly Vector2[] Stair =
        {
            new Vector2(0f, -25f), new Vector2(13f, -25f), new Vector2(13f, -22f), new Vector2(17f, -22f), new Vector2(17f, -19f), new Vector2(21f, -19f), new Vector2(21f, -16f),
            new Vector2(29f, -16f), new Vector2(29f, 7f), new Vector2(27.5f, 8.5f), new Vector2(27.5f, 11f), new Vector2(33f, 12f), new Vector2(33f, 32f), new Vector2(30.5f, 33.5f), new Vector2(30.5f, 36f), new Vector2(46f, 40f)
        };

        void Walls()
        {
            const float period = 110f;
            for (int s = -1; s <= 1; s += 2)
            {
                int side = s;
                Loft("Nave", period, 22, r =>
                {
                    var p = new Vector2[Stair.Length];
                    for (int i = 0; i < p.Length; i++)
                        // The walls stand in and out bay by bay: niches between piers.
                        p[i] = new Vector2((Stair[i].x + (i >= 8 && r % 4 < 2 ? 3.2f : 0f)) * side, Stair[i].y);
                    return p;
                }, Stone, (r, e) => e == 0 ? (r % 2 == 0 ? 1 : 0) : e < 7 ? (e % 2 == 0 ? 2 : 1) : e == 9 || e == 13 ? 3 : r % 4 == 1 || r % 4 == 3 ? 0 : 1 + (int)(Hash(r, e + side) * 1.9f), side);

                // Candles by the hundred along the treads, and tall slit windows alight in the piers.
                Transform lights = Node("Candles", Vector3.zero);
                for (int i = 0; i < 88; i++)
                {
                    int tread = i % 3;
                    float x = side * (13.7f + tread * 4f), y = -22f + tread * 3f, h = 0.4f + Hash(i, 3) * 0.7f, z = i * period / 88f + Hash(i, 7);
                    Block(lights, Stone[3], new Vector3(x, y + h * 0.5f, z), new Vector3(0.2f, h, 0.2f));
                    Part(lights, "Flame", MeshKit.Octa(0.5f, 1f, 0.5f), flame, new Vector3(x, y + h + 0.24f, z), Vector3.zero, Vector3.one * 0.28f);
                }
                for (int i = 0; i < 5; i++)
                {
                    float z = (i * 4 + 1f) * period / 22f - 2.5f;
                    Block(lights, Lamp, new Vector3(side * 28.95f, -2f, z), new Vector3(0.2f, 9f, 0.7f));
                    Block(lights, Lamp, new Vector3(side * 32.9f, 21f, z), new Vector3(0.2f, 11f, 0.8f));
                    Spire(lights, Stone[3], new Vector3(side * 31f, 36f, z), new Vector3(2.2f, 12f, 2.2f), default, 4);
                }
                Strew(lights, period);
            }
        }

        /// <summary>A hooded giant of the wall, thirty-odd units tall, turned to whoever is coming.</summary>
        void Giant(int side, int kind, float z)
        {
            Transform s = Node("Giant", Vector3.zero);
            Block(s, robe[1], new Vector3(0f, 1f, 0f), new Vector3(12f, 2f, 9f));
            Block(s, robe[2], new Vector3(0f, 2.4f, 0f), new Vector3(10.5f, 0.9f, 8f));
            Spire(s, robe[2], new Vector3(0f, 2.6f, 0f), new Vector3(5.6f, 46f, 4.6f), default, 9);
            for (int i = -2; i <= 2; i++) Beam(s, robe[i % 2 == 0 ? 3 : 1], new Vector3(i * 2f, 2.8f, -4.1f + Mathf.Abs(i) * 0.7f), new Vector3(i * 1.05f, 21f, -2.3f + Mathf.Abs(i) * 0.3f), 0.9f, 0.8f);
            Lump(s, robe[2], new Vector3(0f, 22.5f, 0.2f), new Vector3(5.4f, 3.3f, 3.5f), kind);
            for (int k = -1; k <= 1; k += 2)
            {
                Beam(s, robe[3], new Vector3(k * 4.7f, 21.8f, -0.6f), new Vector3(k * 3.9f, 15.5f, -3.2f), 2.3f, 2.5f);
                Beam(s, robe[2], new Vector3(k * 4.2f, 15.4f, -2.6f), new Vector3(k * 0.7f, 17.4f, -5f), 2.1f, 1.9f);
                Block(s, robe[3], new Vector3(k * 0.42f, 19f, -5.2f), new Vector3(0.7f, 3.2f, 1.1f), new Vector3(-12f, 0f, k * 7f));
            }
            // An empty cowl: a heavy pointed hood, dark inside, with one upright slit of light. Two blades stand up behind it.
            for (int k = -1; k <= 1; k += 2)
            {
                Spire(s, robe[1], new Vector3(k * 4.4f, 22f, 2f), new Vector3(1.5f, 15f, 0.8f), new Vector3(0f, 0f, k * -11f), 4);
                Beam(s, robe[3], new Vector3(k * 2.9f, 23.6f, -2.6f), new Vector3(k * 2.3f, 31.2f, -2.9f), 1.5f, 1.7f);
                Beam(s, robe[3], new Vector3(k * 2.4f, 30.8f, -2.9f), new Vector3(0f, 35.4f, -2.2f), 1.5f, 1.8f);
            }
            Lump(s, robe[1], new Vector3(0f, 28.8f, 0.9f), new Vector3(3.9f, 6.4f, 3.3f), 0, 0f, 2);
            Spire(s, robe[1], new Vector3(0f, 32f, 0.6f), new Vector3(3f, 7.5f, 2.6f), new Vector3(8f, 0f, 0f), 6);
            Spire(s, shadow, new Vector3(0f, 23.8f, -2.5f), new Vector3(2.7f, 11.2f, 0.9f), default, 6);
            Lump(s, shadow, new Vector3(0f, 26.6f, -2.3f), new Vector3(2.5f, 3.4f, 1.1f));
            Block(s, flame, new Vector3(0f, 27.4f, -3.6f), new Vector3(0.3f, 3.4f, 0.2f));
            if (kind % 3 == 0) Block(s, robe[3], new Vector3(0f, 12f, -4.4f), new Vector3(1.6f, 13f, 0.7f), new Vector3(-5f, 0f, 0f));
            else if (kind % 3 == 1)
            {
                Beam(s, bronze, new Vector3(5.4f, 2f, -4f), new Vector3(5.4f, 32f, -4f), 0.6f, 0.6f);
                Part(s, "Blade", MeshKit.Octa(1f, 3.6f, 0.4f), bronze, new Vector3(5.4f, 34f, -4f), Vector3.zero, Vector3.one);
            }
            else for (int k = -1; k <= 1; k += 2) Spire(s, robe[3], new Vector3(k * 2.4f, 33f, 0.6f), new Vector3(0.9f, 7f, 0.9f), new Vector3(0f, 0f, -k * 7f), 4);
            Weld(s);
            s.localRotation = Quaternion.Euler(0f, side * 24f, 0f);
            Aim(Stream(s, new Vector3(side * 23.8f, -16f, z)));
        }

        /// <summary>A pointed rib right across the nave with a lantern swinging from its boss.</summary>
        void Rib(float z)
        {
            Transform a = Node("Rib", Vector3.zero);
            const float centre = 10f, radius = 29f, spring = -1f;
            float top = Mathf.Acos(centre / radius);
            for (int s = -1; s <= 1; s += 2)
            {
                for (int d = 0; d < 2; d++)
                {
                    Vector3 last = Vector3.zero;
                    for (int i = 0; i <= 9; i++)
                    {
                        float t = top * i / 9f, r = radius + d * 2f;
                        var p = new Vector3(s * (Mathf.Cos(t) * r - centre), spring + Mathf.Sin(t) * r, d * 0.4f);
                        if (i > 0) Beam(a, Stone[d == 0 ? 3 : 1], last, p, d == 0 ? 1.3f : 3.4f, 1.9f);
                        last = p;
                    }
                }
                for (int k = -1; k <= 1; k++) Block(a, Stone[2 + k * k], new Vector3(s * (19.6f + Mathf.Abs(k) * 0.5f), -11f, k * 1.2f), new Vector3(1.5f, 21f, 1.3f));
                Block(a, Stone[3], new Vector3(s * 19.8f, -0.8f, 0f), new Vector3(3.8f, 1.6f, 4.8f));
                Block(a, Stone[1], new Vector3(s * 19.8f, -20.5f, 0f), new Vector3(4.4f, 3f, 5.4f));
            }
            Part(a, "Boss", MeshKit.Star(8, 1f, 0.6f, 0.6f), bronze, new Vector3(0f, 27f, -1.4f), Vector3.zero, Vector3.one * 2.4f);
            Weld(a);
            Transform hang = Joint(a, new Vector3(0f, 26f, 0f));
            Transform lamp = Joint(hang, Vector3.zero);
            Block(lamp, Girder, new Vector3(0f, -3f, 0f), new Vector3(0.14f, 6f, 0.14f));
            Part(lamp, "Light", MeshKit.Octa(1f, 1.5f, 1f), flame, new Vector3(0f, -7f, 0f), Vector3.zero, Vector3.one * 0.95f);
            for (int k = 0; k < 4; k++) Block(lamp, bronze, new Vector3((k % 2 * 2 - 1) * 0.75f, -7f, (k / 2 * 2 - 1) * 0.75f), new Vector3(0.16f, 2.8f, 0.16f));
            Spire(lamp, bronze, new Vector3(0f, -5.7f, 0f), new Vector3(1.5f, 1.5f, 1.5f), default, 4);
            Weld(lamp);
            lanterns.Add(hang);
            Aim(Stream(a, new Vector3(0f, 0f, z)));
        }

        /// <summary>Two bell towers leaning together, a bridge slung between their belfries, bells swinging in both.</summary>
        void Belfries(float z)
        {
            Transform pair = Node("Belfries", Vector3.zero);
            var hung = new List<Transform>();
            for (int s = -1; s <= 1; s += 2)
            {
                Transform t = Joint(pair, new Vector3(s * 25.5f, -20f, 0f));
                t.localRotation = Quaternion.Euler(0f, 0f, s * 7f);
                Block(t, Stone[1], new Vector3(0f, 16f, 0f), new Vector3(8f, 34f, 8f));
                Block(t, Stone[0], new Vector3(0f, 39f, 2.6f), new Vector3(7f, 11f, 1f));
                for (int k = 0; k < 4; k++)
                {
                    float x = (k % 2 * 2 - 1) * 3.7f, d = (k / 2 * 2 - 1) * 3.7f;
                    Block(t, Stone[2], new Vector3(x * 1.1f, 14f, d * 1.1f), new Vector3(1.7f, 34f, 1.7f));
                    Block(t, Stone[3], new Vector3(x, 39f, d), new Vector3(1.3f, 11f, 1.3f));
                    Spire(t, Stone[2], new Vector3(x * 1.1f, 45.5f, d * 1.1f), new Vector3(1.1f, 5f, 1.1f), default, 4);
                }
                for (int k = 0; k < 3; k++) Block(t, Stone[3], new Vector3(0f, 6f + k * 13.4f, 0f), new Vector3(9.4f, 0.9f, 9.4f));
                for (int k = 0; k < 2; k++) Block(t, Lamp, new Vector3(0f, 12.5f + k * 13f, -4.1f), new Vector3(1f, 5f, 0.2f));
                Block(t, Stone[3], new Vector3(0f, 45f, 0f), new Vector3(9.6f, 1f, 9.6f));
                Spire(t, Stone[1], new Vector3(0f, 45.4f, 0f), new Vector3(5.4f, 15f, 5.4f), new Vector3(0f, 45f, 0f), 4);
                Part(t, "Finial", MeshKit.Octa(0.6f, 1.6f, 0.6f), flame, new Vector3(0f, 61f, 0f), Vector3.zero, Vector3.one);
            }
            // The bridge: a shallow arch of stone from belfry to belfry.
            Vector3 was = Vector3.zero;
            for (int i = 0; i <= 8; i++)
            {
                float u = i / 4f - 1f;
                var p = new Vector3(u * 18f, 17.2f + 2.4f * (1f - u * u), 0f);
                if (i > 0)
                {
                    Beam(pair, Stone[2], was, p, 3.6f, 1.1f);
                    for (int k = -1; k <= 1; k += 2) Beam(pair, Stone[3], was + new Vector3(0f, 1.6f, k * 1.7f), p + new Vector3(0f, 1.6f, k * 1.7f), 0.35f, 0.4f);
                    Block(pair, Stone[3], p + new Vector3(-2.2f, 0.7f, -1.7f), new Vector3(0.4f, 1.7f, 0.4f));
                    if (i % 2 == 0) Part(pair, "Light", MeshKit.Octa(0.5f, 0.9f, 0.5f), flame, p + new Vector3(-2.2f, 2.4f, -1.7f), Vector3.zero, Vector3.one * 0.8f);
                }
                was = p;
            }
            Weld(pair);
            for (int s = -1; s <= 1; s += 2)
            {
                Transform yoke = Joint(pair, new Vector3(s * 20.2f, 23.2f, 0f));
                Transform bell = Joint(yoke, Vector3.zero);
                Spire(bell, bronze, new Vector3(0f, -5f, 0f), new Vector3(2.5f, 6.4f, 2.5f), default, 10);
                Lump(bell, bronze, new Vector3(0f, -2f, 0f), new Vector3(1.55f, 1.8f, 1.55f));
                Part(bell, "Lip", MeshKit.Prism(10, 2.75f, 0.7f), bronze, new Vector3(0f, -5f, 0f), new Vector3(90f, 0f, 0f), Vector3.one);
                Lump(bell, flame, new Vector3(0f, -5.8f, 0f), Vector3.one * 0.6f);
                Weld(bell);
                bells.Add(yoke);
            }
            Aim(Stream(pair, new Vector3(0f, 0f, z)));
        }

        void Pilgrims(int i)
        {
            int side = i % 2 * 2 - 1, tread = i / 2 % 3;
            Transform g = Node("Pilgrims", Vector3.zero);
            var at = new Vector3[7];
            for (int k = 0; k < at.Length; k++)
            {
                at[k] = new Vector3(Random.Range(-0.8f, 0.8f), 0f, (k - 3f) * 0.95f + Random.Range(-0.25f, 0.25f));
                float h = Random.Range(1.5f, 2f);
                at[k].y = h;
                Spire(g, Stone[k % 2], new Vector3(at[k].x, 0f, at[k].z), new Vector3(0.55f, h * 1.15f, 0.55f), default, 5);
                Lump(g, Stone[3], at[k], Vector3.one * 0.3f, 0, 0f, 0);
            }
            Weld(g);
            Transform lamps = Joint(g, Vector3.zero);
            for (int k = 0; k < at.Length; k++) Part(lamps, "Lamp", MeshKit.Octa(0.5f, 0.75f, 0.5f), flame, at[k] + new Vector3(-side * 0.55f, -0.8f, -0.2f), Vector3.zero, Vector3.one * 0.5f);
            Weld(lamps);
            Item it = Stream(g, new Vector3(side * (15.2f + tread * 4f), -22f + tread * 3f, Back + (i + 0.5f) * Span / 30f));
            Aim(it);
            crowds.Add(new Crowd { It = it, Lamps = lamps, Phase = i * 1.7f });
        }

        /// <summary>The great west front, always ahead: the lane runs in at its door.</summary>
        void WestFront()
        {
            Material stone = Distant(t => Color.Lerp(t.Fog, t.Rock, 0.34f)), dark = Distant(t => Color.Lerp(t.Fog, t.Background, 0.3f)),
                     pale = Distant(t => Color.Lerp(t.Fog, t.Rock, 0.62f)), glass = Distant(t => Color.Lerp(t.Accent, t.Rock, 0.25f) * 0.95f), hot = Distant(t => t.Accent * 1.25f);
            front = Node("West Front", Vector3.zero);
            Block(front, stone, new Vector3(0f, -6f, 3f), new Vector3(46f, 62f, 1f));
            Part(front, "Gable", MeshKit.Prism(3, 1f, 0.02f, Mathf.PI * 0.5f), stone, new Vector3(0f, 31f, 3f), Vector3.zero, new Vector3(27f, 17f, 1f));
            for (int s = -1; s <= 1; s += 2)
            {
                Block(front, dark, new Vector3(s * 29f, 0f, 2f), new Vector3(15f, 74f, 1f));
                for (int k = -1; k <= 1; k++) Block(front, stone, new Vector3(s * 29f + k * 6.6f, 2f, 1.4f), new Vector3(1.6f, 80f, 0.6f));
                Spire(front, stone, new Vector3(s * 29f, 37f, 2f), new Vector3(8.6f, 40f, 1f), default, 4);
                for (int k = 0; k < 3; k++) Block(front, glass, new Vector3(s * 29f, 26f - k * 21f, 0.8f), new Vector3(2.2f, 11f, 0.3f));
                for (int k = 0; k < 4; k++) Block(front, pale, new Vector3(s * (6f + k * 4.6f), -9.5f, 1.8f), new Vector3(1.6f, 6f, 0.5f));
            }
            Block(front, pale, new Vector3(0f, -5.4f, 1.8f), new Vector3(45f, 1f, 0.6f));
            Block(front, pale, new Vector3(0f, -14f, 1.8f), new Vector3(45f, 1f, 0.6f));
            // The rose: petals, not a hoop.
            for (int i = 0; i < 12; i++)
            {
                float a = i * Tunnel.TwoPi / 12f;
                Part(front, "Petal", MeshKit.Octa(1f, 1f, 0.05f), i % 2 == 0 ? glass : pale, new Vector3(0f, 11f, 1.2f) + Around(a, 8f, 0f), new Vector3(0f, 0f, a * Mathf.Rad2Deg), new Vector3(4.6f, 1.75f, 1f));
                Part(front, "Petal", MeshKit.Octa(1f, 1f, 0.05f), hot, new Vector3(0f, 11f, 1.1f) + Around(a + 0.26f, 11.6f, 0f), new Vector3(0f, 0f, a * Mathf.Rad2Deg + 15f), new Vector3(1.4f, 1f, 1f));
            }
            Part(front, "Heart", MeshKit.Star(12, 1f, 0.6f, 0.05f), hot, new Vector3(0f, 11f, 1f), Vector3.zero, Vector3.one * 3.2f);
            // The open door, light pouring out of it.
            Block(front, glass, new Vector3(0f, -29f, 1.5f), new Vector3(15f, 17f, 0.4f));
            Part(front, "Door Head", MeshKit.Prism(3, 1f, 0.02f, Mathf.PI * 0.5f), glass, new Vector3(0f, -17.5f, 1.5f), Vector3.zero, new Vector3(8.66f, 6f, 1f));
            Weld(front);
        }

        protected override void Live(float dt, float speed)
        {
            Horizon(front, FarOff);
            front.localPosition += new Vector3(0f, 21f, 0f);
            foreach (Crowd c in crowds)
            {
                float up = Ease(78f, 34f, c.It.Pos.z);
                c.Lamps.localPosition = new Vector3(0f, up * 2.1f + Mathf.Sin(Clock * 2.6f + c.Phase) * 0.14f * up, 0f);
            }
            for (int i = 0; i < bells.Count; i++) bells[i].localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(Clock * 2.1f + i * 0.9f) * 26f);
            for (int i = 0; i < lanterns.Count; i++) lanterns[i].localRotation = Quaternion.Euler(Mathf.Sin(Clock * 1.1f + i) * 5f, 0f, Mathf.Sin(Clock * 1.4f + i * 2f) * 9f);
            for (int i = 0; i < embers.Count; i++)
            {
                Item e = embers[i];
                e.Pos.y += (0.8f + 0.05f * i) * dt;
                if (e.Pos.y > 24f) e.Pos.y = -20f;
            }
        }
    }
}
