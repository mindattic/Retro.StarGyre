using System;
using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// A place in open space that one stage has to itself (RSG-T253), all of it districts. There are no walls to build on, so what it
    /// is made of stands round the rail or drifts by. Both ways of placing a model keep the whole of it clear of the ring, whatever
    /// its shape: it is set back by however far it reaches.
    /// </summary>
    public abstract class Theatre : Winding
    {
        const float Room = 13.4f;       // the nearest anything solid comes to the rail
        const float Bows = 0.008f;      // how far the rail swings in toward a straight thing, by the square of its half length
        District[] course;

        protected abstract District[] Course();
        protected sealed override void Raise() => course = Settle(Course());

        protected override void Dress(Theme t)
        {
            Take(course, t);
            base.Dress(t);
        }

        /// <summary>Cut a model, a mesh for each material it is made of. Those listed last are rounded off.</summary>
        protected Transform Model(string name, Action<Func<Material, Sculpt>> cut, params Material[] rounded)
        {
            var by = new Dictionary<Material, Sculpt>();
            cut(m => by.TryGetValue(m, out Sculpt s) ? s : by[m] = new Sculpt());
            Transform t = Node(name, Vector3.zero);
            foreach (var kv in by)
            {
                Mesh m = kv.Value.Done(name);
                if (Array.IndexOf(rounded, kv.Key) >= 0) Smooth(m);
                Part(t, name, m, kv.Key, Vector3.zero, Vector3.zero, Vector3.one);
            }
            return t;
        }

        /// <summary>One of several models: each is used itself the first time round, and copied after that.</summary>
        protected static Transform Pick(Transform[] kinds, int i)
        {
            Transform kind = kinds[i % kinds.Length];
            if (i < kinds.Length) return kind;
            Transform t = Instantiate(kind.gameObject).transform;
            t.name = kind.name;
            return t;
        }

        /// <summary>Stand a model beside the rail at an angle round it, square to the way. It is cut with +x pointing away from the rail.</summary>
        protected Item Flank(Transform t, float angle, float gap, float z, float size = 1f)
        {
            t.localRotation = Quaternion.Euler(0f, 0f, angle * Mathf.Rad2Deg);
            t.localScale = Vector3.one * size;
            return Aim(Stream(t, Around(angle, SetBack(t, gap, size), Back + Mathf.Repeat(z, Span))));
        }

        /// <summary>The same to the right (side 1) or, as in a mirror, to the left (-1): for what has a top and a bottom.</summary>
        protected Item Beside(Transform t, float side, float y, float gap, float z, float size = 1f)
        {
            t.localRotation = Quaternion.identity;
            t.localScale = new Vector3(side, 1f, 1f) * size;
            return Aim(Stream(t, new Vector3(side * SetBack(t, gap, size), y, Back + Mathf.Repeat(z, Span))));
        }

        static float SetBack(Transform t, float gap, float size)
        {
            float near = float.MaxValue, half = 0f;
            foreach (MeshFilter f in t.GetComponentsInChildren<MeshFilter>())
            {
                if (!Solid(f)) continue;
                Bounds b = f.sharedMesh.bounds;
                near = Mathf.Min(near, b.min.x);
                half = Mathf.Max(half, Mathf.Max(-b.min.z, b.max.z) * size);
            }
            return Mathf.Max(gap, Room + Bows * half * half) - near * size;
        }

        /// <summary>Let a model drift by, turned any way and turning over: gap is what is left between it and the rail.</summary>
        protected Item Adrift(Transform t, float angle, float gap, float z, float size, Vector3 turned, Vector3 spin = default)
        {
            float far = 0f;
            foreach (MeshFilter f in t.GetComponentsInChildren<MeshFilter>())
            {
                if (!Solid(f)) continue;
                Bounds b = f.sharedMesh.bounds;
                far = Mathf.Max(far, (new Vector3(Mathf.Abs(b.center.x), Mathf.Abs(b.center.y), Mathf.Abs(b.center.z)) + b.extents).magnitude);
            }
            t.localRotation = Quaternion.Euler(turned);
            t.localScale = Vector3.one * size;
            return Stream(t, Around(angle, Mathf.Max(gap, Room) + far * size, Back + Mathf.Repeat(z, Span)), spin);
        }

        static bool Solid(MeshFilter f) => f.sharedMesh != Look.HaloCard;

        /// <summary>A soft light on something. It takes its colour once, so it is for lamps and embers and not for what flickers.</summary>
        protected static MeshRenderer Lit(Transform on, Vector3 at, float wide, float high, Color c, float strength)
            => Part(on, "Light", Look.HaloCard, Look.Halo(c, strength), at, Vector3.zero, new Vector3(wide, high, 1f)).GetComponent<MeshRenderer>();

        /// <summary>Tones for a landmark, dark to light.</summary>
        protected Material[] Tones(int many, Func<Theme, Color> dark, Func<Theme, Color> light, float curve = 1.4f)
        {
            var m = new Material[many];
            for (int i = 0; i < many; i++) { float u = Mathf.Pow(i / (many - 1f), curve); m[i] = Distant(t => Color.Lerp(dark(t), light(t), u)); }
            return m;
        }

        /// <summary>Specks of whatever is in the air, outside the ring.</summary>
        protected void Specks(int many, Material m, Vector3 size, Vector3 spin, float far, float mul, int salt)
        {
            Mesh speck = MeshKit.Octa(1f, 1f, 1f);
            for (int i = 0; i < many; i++)
                Stream("Speck", speck, m, Around(Hash(i, salt) * Tunnel.TwoPi, Mathf.Lerp(13f, far, Hash(i, salt + 1)), Back + (i + Hash(i, salt + 2)) * Span / many),
                    spin == Vector3.zero ? Vector3.zero : new Vector3(Hash(i, salt + 3), Hash(i, salt + 4), 0f) * 360f, size * (0.6f + 0.8f * Hash(i, salt + 5)), spin, mul * (0.9f + 0.2f * Hash(i, salt + 6)));
        }

        /// <summary>The edge of a torn thing: a radius that wanders round the way, never inside least.</summary>
        protected static float Torn(float angle, float least, float by, int salt)
        {
            float u = Mathf.Repeat(angle / Tunnel.TwoPi, 1f) * 22f;
            int i = (int)u;
            return least + by * Mathf.Lerp(Hash(i % 22, salt), Hash((i + 1) % 22, salt), u - i);
        }

        /// <summary>A warship's hull lying along +z from a torn end at o: plating strake by strake with ribs, decks and a hot edge where it is gone.</summary>
        protected static void Wreck(Sculpt light, Sculpt dark, Sculpt bones, Sculpt hot, Vector3 o, Quaternion q, float wide, float high, float length, float taper, int seed)
        {
            const int strakes = 16, bays = 11;
            float Girth(float u) => Mathf.Max(0.06f, 1f - taper * Mathf.Pow(u, 2.4f));
            Vector3 On(int k, float u, float swell = 1f)
            {
                float a = (k + 0.5f) * Tunnel.TwoPi / strakes, c = Mathf.Cos(a), s = Mathf.Sin(a), g = Girth(u) * swell;
                // Slab sides, a flat deck and a keel.
                return o + q * new Vector3(Mathf.Sign(c) * Mathf.Pow(Mathf.Abs(c), 0.55f) * wide * g, (s > 0f ? Mathf.Pow(s, 0.5f) : -Mathf.Pow(-s, 1.1f) * 1.15f) * high * g, u * length);
            }
            for (int k = 0; k < strakes; k++)
            {
                float torn = 0.05f + 0.3f * Hash(k / 2, seed) * (0.6f + 0.4f * Hash(k, seed + 1));
                Sculpt of = k % 4 == 1 || k % 8 == 6 ? dark : light;
                for (int b = 0; b < bays; b++)
                {
                    float u0 = Mathf.Max(torn, b / (float)bays), u1 = (b + 1f) / bays;
                    if (u1 <= torn) continue;
                    Vector3 a0 = On(k, u0), b0 = On(k + 1, u0), a1 = On(k, u1), b1 = On(k + 1, u1);
                    of.Sheet(a0, b0, b1, a1);
                    if (u0 == torn) hot.Beam(a0, b0, 0.012f * length + 0.05f);
                }
            }
            for (int n = 0; n < 6; n++)
            {
                float u = 0.01f + n * 0.065f;
                for (int k = 0; k < strakes; k++) if (Hash(k + n * 17, seed + 2) > 0.16f) bones.Beam(On(k, u, 0.95f), On(k + 1, u, 0.95f), 0.05f * high);
            }
            for (int k = 0; k < strakes; k += 3) bones.Beam(On(k, 0f, 0.95f), On(k, 0.4f, 0.95f), 0.05f * high);
            for (int d = -1; d <= 1; d++)
            {
                float from = -0.05f * Hash(d + 3, seed + 3) + 0.03f, y = d * high * 0.46f;
                dark.Box(o + q * new Vector3(0f, y, (from + 0.4f) * 0.5f * length), new Vector3(wide * 1.5f, 0.05f * high, (0.4f - from) * length), q);
                for (int n = 0; n < 3; n++) bones.Box(o + q * new Vector3((n - 1) * wide * 0.5f, y + high * 0.22f, (0.06f + 0.04f * n) * length), new Vector3(0.05f * high, high * 0.44f, 0.05f * high), q);
            }
        }

        /// <summary>What stands on a warship's deck: a stepped bridge and turrets in line, for a hull made by Wreck.</summary>
        protected static void Topside(Sculpt light, Sculpt dark, Vector3 o, Quaternion q, float wide, float high, float length)
        {
            Vector3 P(float x, float y, float u) => o + q * new Vector3(x * wide, high * (1f + y), u * length);
            for (int k = 0; k < 3; k++) (k == 1 ? dark : light).Box(P(0f, 0.22f + 0.42f * k, 0.52f + 0.012f * k), new Vector3(wide * (1f - 0.25f * k), high * 0.44f, length * (0.15f - 0.035f * k)), q);
            light.Beam(P(0f, 1.2f, 0.54f), P(0.06f, 2.1f, 0.55f), 0.06f * high);
            foreach (float u in new[] { 0.33f, 0.72f })
            {
                dark.Tube(new[] { P(0f, -0.05f, u), P(0f, 0.32f, u) }, new[] { wide * 0.42f, wide * 0.36f }, 10);
                for (int e = -1; e <= 1; e += 2) dark.Tube(new[] { P(e * 0.16f, 0.2f, u + 0.02f), P(e * 0.16f, 0.36f, u + 0.12f) }, new[] { 0.07f * high, 0.05f * high }, 6);
            }
        }
    }
}
