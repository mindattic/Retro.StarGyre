using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// The shapes a kit boss is put together from (RSG-T111): each adds one flat-shaded mesh, or a ring of them, under a
    /// node. Sizes are world units; R is the radius of the cone of fire at the boss's depth, so R * 0.8 nearly fills it.
    /// The player looks along +Z, so what faces them is at negative z.
    /// </summary>
    public abstract partial class KitBoss
    {
        const string LampName = "Lamp";

        protected float R => Tunnel.ConeRadius(Z);

        static Vector3 Polar(float angle, float radius, float z = 0f) => new Vector3(Mathf.Cos(angle) * radius, Mathf.Sin(angle) * radius, z);

        /// <summary>A many-sided disc facing down the tunnel.</summary>
        protected Transform Drum(Transform on, int sides, float radius, float depth, Color color, float z = 0f, float turn = 0f)
            => MeshKit.Child(on, "Drum", MeshKit.Prism(sides, radius, depth, turn), Metal(color, 0f), new Vector3(0f, 0f, z), Vector3.zero).transform;

        /// <summary>A flat ring, or part of one; glow above 0 makes it light instead of metal.</summary>
        protected Transform Band(Transform on, float inner, float outer, float depth, Color color, float glow = 0f, float z = 0f, float start = 0f, float sweep = Tunnel.TwoPi)
            => MeshKit.Child(on, "Band", MeshKit.Arc(inner, outer, start, sweep, Mathf.Max(3, Mathf.CeilToInt(sweep * 6f)), depth), Metal(color, glow), new Vector3(0f, 0f, z), Vector3.zero).transform;

        /// <summary>A box, turned about the tunnel's axis.</summary>
        protected Transform Slab(Transform on, Vector3 size, Vector3 at, Color color, float degrees = 0f, float glow = 0f)
            => MeshKit.Child(on, "Slab", MeshKit.Box(size), Metal(color, glow), at, new Vector3(0f, 0f, degrees)).transform;

        /// <summary>A low-poly ball; lumpy above 0 makes it rock.</summary>
        protected Transform Ball(Transform on, float radius, Vector3 at, Color color, float glow = 0f, float lumpy = 0f, int seed = 0)
            => MeshKit.Child(on, "Ball", MeshKit.Ico(radius, 1, lumpy, seed), Metal(color, glow), at, Vector3.zero).transform;

        /// <summary>Bars from one radius to another, evenly round the centre: spokes, legs, arms.</summary>
        protected Transform[] Spokes(Transform on, int count, float from, float to, float width, Color color, float z = 0f, float first = 0f, float glow = 0f)
        {
            var made = new Transform[count];
            for (int i = 0; i < count; i++)
            {
                float a = first + i * Tunnel.TwoPi / count;
                made[i] = Slab(on, new Vector3(to - from, width, width), Polar(a, (from + to) * 0.5f, z), color, a * Mathf.Rad2Deg, glow);
            }
            return made;
        }

        /// <summary>Points sticking outward, evenly round the centre: thorns, teeth (a negative length points them in).</summary>
        protected Transform[] Spikes(Transform on, int count, float radius, float length, float thick, Color color, float z = 0f, float first = 0f)
        {
            var made = new Transform[count];
            for (int i = 0; i < count; i++)
            {
                float a = first + i * Tunnel.TwoPi / count;
                made[i] = MeshKit.Child(on, "Spike", MeshKit.Pyramid(4, thick, Mathf.Abs(length)), Look.Lit(color, 0.05f), Polar(a, radius, z), new Vector3(0f, 0f, a * Mathf.Rad2Deg + (length < 0f ? 90f : -90f))).transform;
            }
            return made;
        }

        /// <summary>Small lights round a circle: windows, rivets, runway lamps. They are decoration, never lit by a lock.</summary>
        protected Transform[] Studs(Transform on, int count, float radius, float size, Color color, float z, float glow = 1.8f)
        {
            var made = new Transform[count];
            for (int i = 0; i < count; i++)
            {
                float a = i * Tunnel.TwoPi / count;
                made[i] = Slab(on, Vector3.one * size, Polar(a, radius, z), color, a * Mathf.Rad2Deg, glow);
            }
            return made;
        }

        /// <summary>Armour leaves closed over the middle; swing them with <see cref="Fold"/>.</summary>
        protected Transform[] Petals(Transform on, int count, float radius, float depth, Color color, float z)
        {
            var made = new Transform[count];
            for (int i = 0; i < count; i++)
            {
                float step = Tunnel.TwoPi / count;
                made[i] = MeshKit.Child(on, "Petal", MeshKit.Arc(0.02f, radius, i * step + 0.03f, step - 0.06f, 4, depth), Look.Lit(color, 0.04f), new Vector3(0f, 0f, z), Vector3.zero).transform;
            }
            return made;
        }

        /// <summary>Slide petals outward: 0 shut, 1 clear of what they cover.</summary>
        protected static void Fold(Transform[] petals, float radius, float open)
        {
            for (int i = 0; i < petals.Length; i++)
            {
                Vector3 at = Polar((i + 0.5f) * Tunnel.TwoPi / petals.Length, radius * open);
                at.z = petals[i].localPosition.z;
                petals[i].localPosition = at;
            }
        }

        /// <summary>The light on a weak point: dark while it is shut, bright in the weak point's colour while it can be hurt.
        /// It must be under the weak point's own transform.</summary>
        protected static Transform Lamp(Transform on, Mesh mesh, Vector3 at)
            => MeshKit.Child(on, LampName, mesh, Look.Lit(Color.black), at, Vector3.zero).transform;

        /// <summary>A weak point on the rim, with a housing to build on. Health is its share of the boss's whole.</summary>
        protected Part WeakPoint(string name, float angle, float half, int share, Color color, float outward = 1f, float z = -1.2f, float size = 1.2f)
        {
            Part p = AddPart(name, NewNode(name), angle, half, share, color, size, outward);
            p.ZOffset = z;
            return p;
        }

        /// <summary>The core at the middle of the body: it is hurt only while CoreOpen (and its lock, if it has one, agrees).</summary>
        protected Part Heart(string name, int share, Color color, float radius, float z = -0.8f)
        {
            Transform t = NewNode(name);
            t.localPosition = new Vector3(0f, 0f, z);
            Lamp(t, MeshKit.Ico(radius, 1), Vector3.zero);
            return Core = new Part { Name = name, T = t, Hp = share, Max = share, Color = color, Size = 2.2f };
        }

        /// <summary>What this boss is made of (RSG-T173): plated unless it says otherwise. Its seams' lights take the hull's own hue.</summary>
        protected virtual Surface Made => Surface.Plate;
        protected virtual float MadeTile => 2.6f;
        Material Metal(Color color, float glow)
        {
            if (glow > 0f) return Look.Glow(color, glow);
            Color.RGBToHSV(color, out float h, out float s, out _);
            return Skins.Of(Made, color * 1.15f, MadeTile, 0.05f, Color.HSVToRGB(h, Mathf.Min(1f, s + 0.25f), 1f) * 1.5f);
        }
    }
}
