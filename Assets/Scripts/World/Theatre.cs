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
            foreach (Bounds b in Boxes(t))
            {
                near = Mathf.Min(near, b.min.x);
                half = Mathf.Max(half, Mathf.Max(-b.min.z, b.max.z) * size);
            }
            return Mathf.Max(gap, Room + Bows * half * half) - near * size;
        }

        /// <summary>Let a model drift by, turned any way and turning over: gap is what is left between it and the rail.</summary>
        protected Item Adrift(Transform t, float angle, float gap, float z, float size, Vector3 turned, Vector3 spin = default)
        {
            float far = 0f;
            foreach (Bounds b in Boxes(t)) far = Mathf.Max(far, (new Vector3(Mathf.Abs(b.center.x), Mathf.Abs(b.center.y), Mathf.Abs(b.center.z)) + b.extents).magnitude);
            t.localRotation = Quaternion.Euler(turned);
            t.localScale = Vector3.one * size;
            return Stream(t, Around(angle, Mathf.Max(gap, Room) + far * size, Back + Mathf.Repeat(z, Span)), spin);
        }

        /// <summary>
        /// Stand a model at a place across the way, turned any way, and square to the rail. It is pushed out along the line from the
        /// rail to that place until the whole of it is clear, so at may be nearer than it can really come.
        /// </summary>
        protected Item Set(Transform t, Vector2 at, float z, Vector3 turned, float size = 1f, bool door = false)
        {
            t.localRotation = Quaternion.Euler(turned);
            t.localScale = Vector3.one * size;
            Vector2 way = at.normalized;
            float near = float.MaxValue, half = 0f;
            foreach (Bounds b in Boxes(t))
                for (int i = 0; i < 8; i++)
                {
                    Vector3 p = t.localRotation * ((b.center + Vector3.Scale(b.extents, new Vector3((i & 1) * 2 - 1, (i >> 1 & 1) * 2 - 1, (i >> 2) * 2 - 1))) * size);
                    near = Mathf.Min(near, Vector2.Dot(p, way));
                    half = Mathf.Max(half, Mathf.Abs(p.z));
                }
            Vector3 there = way * Mathf.Max(at.magnitude, Room + Bows * half * half - near);
            if (!door) return Aim(Stream(t, new Vector3(there.x, there.y, Back + Mathf.Repeat(z, Span))));
            // Part of a gate: it stands on a node of its own, which rides in with the edge.
            Transform on = Node(t.name, Vector3.zero);
            t.SetParent(on, false);
            t.localPosition = there;
            Portal(on, z);
            return null;
        }

        static bool Solid(MeshFilter f) => f.sharedMesh != Look.HaloCard;

        /// <summary>The boxes round what a model is made of, in its own measure.</summary>
        static IEnumerable<Bounds> Boxes(Transform t)
        {
            Matrix4x4 home = t.worldToLocalMatrix;
            foreach (MeshFilter f in t.GetComponentsInChildren<MeshFilter>())
            {
                if (!Solid(f)) continue;
                Bounds b = f.sharedMesh.bounds, all = default;
                if (f.transform.parent == t && f.transform.localPosition == Vector3.zero && f.transform.localRotation == Quaternion.identity && f.transform.localScale == Vector3.one) { yield return b; continue; }
                Matrix4x4 m = home * f.transform.localToWorldMatrix;
                for (int i = 0; i < 8; i++)
                {
                    Vector3 p = m.MultiplyPoint3x4(b.center + Vector3.Scale(b.extents, new Vector3((i & 1) * 2 - 1, (i >> 1 & 1) * 2 - 1, (i >> 2) * 2 - 1)));
                    if (i == 0) all = new Bounds(p, Vector3.zero); else all.Encapsulate(p);
                }
                yield return all;
            }
        }

        /// <summary>One of the painted warships (Fleet), bow along +z, or a plain one of the metals given where that pack is missing. glow 0 is a dead ship.</summary>
        protected Transform Vessel(string family, int pick, Livery livery, float length, float glow, Material plain, Material works)
        {
            Transform t = Fleet.Make(transform, family, pick, livery, length, glow);
            return t != null ? t : Model(family, of => Flagship(of(plain), of(works), Vector3.zero, Quaternion.identity, length, pick));
        }

        /// <summary>
        /// A whole ship of the line, her middle at o and her bow along +z: a long hull with sheer to it and a belt along her sides, a stepped
        /// bridge with masts, five turrets, casemates and four drives. One under 24 long is for the far end of a line, and has only her shape.
        /// </summary>
        protected static void Flagship(Sculpt hull, Sculpt works, Vector3 o, Quaternion q, float length, int seed)
        {
            bool near = length >= 24f;
            int stations = near ? 20 : 8;
            float wide = 0.075f * length, high = 0.085f * length;
            float Beam(float u) => wide * (u < 0.14f ? Mathf.Lerp(0.74f, 1f, u / 0.14f) : 1f - 0.95f * Mathf.Pow(Mathf.Max(0f, (u - 0.36f) / 0.64f), 2.1f));
            float Deck(float u) => high * (0.34f + 0.3f * u * u + 0.1f * Mathf.Pow(1f - u, 4f));
            float Keel(float u) => -high * (0.95f - 0.75f * Mathf.Pow(u, 5f));
            Vector3 P(float x, float y, float u) => o + q * new Vector3(x, y, (u - 0.5f) * length);
            Vector3 On(int k, float u)
            {
                float b = Beam(u), d = Deck(u), f = Keel(u);
                switch (k % 8)
                {
                    case 0: return P(b * 0.9f, d, u);
                    case 1: return P(b * 1.05f, d * 0.2f, u);
                    case 2: return P(b * 0.8f, f * 0.55f, u);
                    case 3: return P(b * 0.22f, f, u);
                    case 4: return P(-b * 0.22f, f, u);
                    case 5: return P(-b * 0.8f, f * 0.55f, u);
                    case 6: return P(-b * 1.05f, d * 0.2f, u);
                    default: return P(-b * 0.9f, d, u);
                }
            }
            for (int i = 0; i < stations; i++)
            {
                float u = i / (float)stations, w = (i + 1f) / stations;
                Vector3 mid = P(0f, 0f, (u + w) * 0.5f);
                for (int k = 0; k < 8; k++) { Vector3 a = On(k, u), c = On(k + 1, w); hull.Face(a, On(k + 1, u), c, On(k, w), (a + c) * 0.5f - mid); }
                // The belt, and the frames showing through the plate under it.
                if (near && i > 1 && i < stations - 4)
                    for (int e = -1; e <= 1; e += 2)
                    {
                        float b = Beam((u + w) * 0.5f);
                        works.Box(P(e * b * 1.03f, Deck(u) * 0.12f, (u + w) * 0.5f), new Vector3(wide * 0.16f, high * 0.3f, length / stations * 0.94f), q);
                        if (i % 2 == 0) works.Beam(P(e * b * 1.02f, 0f, w), P(e * b * 0.8f, Keel(w) * 0.55f, w), 0.07f * high);
                    }
            }
            for (int k = 0; k < 8; k++) hull.Face(On(k, 0f), On(k + 1, 0f), P(0f, 0f, 0f), P(0f, 0f, 0f), q * Vector3.back);
            // The bridge, set back step by step, with its masts.
            float foot = Deck(0.4f);
            for (int k = 0; k < 5; k++) (k % 2 == 1 ? works : hull).Box(P(0f, foot + high * (0.16f + 0.3f * k), 0.39f - 0.006f * k), new Vector3(wide * (1.3f - 0.24f * k), high * 0.32f, length * (0.17f - 0.028f * k)), q);
            works.Box(P(0f, foot + high * 1.66f, 0.4f), new Vector3(wide * 1.15f, high * 0.12f, length * 0.03f), q).Beam(P(0f, foot + high * 1.5f, 0.37f), P(0f, foot + high * 2.9f, 0.35f), 0.07f * high).Beam(P(-wide * 0.4f, foot + high * 2.4f, 0.358f), P(wide * 0.4f, foot + high * 2.4f, 0.358f), 0.05f * high);
            for (int k = 0; k < 2; k++) works.Tube(new[] { P(0f, foot, 0.27f - 0.07f * k), P(0f, foot + high * (0.95f - 0.2f * k), 0.262f - 0.07f * k) }, new[] { wide * 0.34f, wide * 0.27f }, 8);
            // Her guns: turrets on the middle line, laid out to one side or the other, and casemates below.
            float[] stand = { 0.11f, 0.52f, 0.62f, 0.72f, 0.8f };
            for (int n = 0; n < stand.Length; n++)
            {
                float u = stand[n], big = wide * Mathf.Min(1f, Beam(u) / wide + 0.1f) * 0.62f, base0 = Deck(u) + (n == 1 ? high * 0.26f : 0f);
                works.Tube(new[] { P(0f, Deck(u) - high * 0.1f, u), P(0f, base0 + high * 0.1f, u) }, new[] { big, big * 0.94f }, 10);
                Quaternion lay = q * Quaternion.Euler(-7f - 5f * Hash(n, seed), (n == 0 ? 180f : 0f) + 50f * (Hash(n, seed + 1) - 0.5f), 0f);
                Vector3 at = P(0f, base0 + high * 0.24f, u);
                hull.Box(at, new Vector3(big * 1.45f, high * 0.28f, big * 1.7f), lay);
                if (near) for (int e = -1; e <= 1; e++) works.Tube(new[] { at + lay * new Vector3(e * big * 0.42f, 0f, big * 0.7f), at + lay * new Vector3(e * big * 0.42f, 0f, big * 2.9f) }, new[] { 0.05f * high, 0.035f * high }, 6);
            }
            if (!near) return;
            for (int n = 0; n < 7; n++)
                for (int e = -1; e <= 1; e += 2)
                {
                    float u = 0.2f + 0.075f * n;
                    Vector3 at = P(e * Beam(u) * 0.98f, -high * 0.22f, u);
                    hull.Lump(at, new Vector3(0.12f, 0.12f, 0.16f) * high, q, 0f, 8, 5);
                    works.Beam(at, at + q * new Vector3(e * 0.45f, 0.1f, 0.12f) * high, 0.05f * high);
                }
            for (int k = 0; k < 4; k++) works.Tube(new[] { P((k % 2 * 2 - 1) * wide * 0.33f, (k / 2 * 2 - 1) * high * 0.24f - high * 0.2f, 0.02f), P((k % 2 * 2 - 1) * wide * 0.34f, (k / 2 * 2 - 1) * high * 0.25f - high * 0.2f, -0.05f) }, new[] { wide * 0.2f, wide * 0.3f }, 9);
        }

        /// <summary>A landmark's shape shaded smoothly in a run of colours (Ramp), with the grime of old plate on it.</summary>
        protected static void Painted(Transform on, Mesh from, Material ramp, Vector3 sun, float dim = 0f)
        {
            sun = sun.normalized;
            Modelling.Shade(on, from, ramp, (v, n) => 0.08f + 0.05f * n.y + 0.8f * Ease(-0.15f, 1f, Vector3.Dot(n, sun)) + 0.14f * Modelling.Noise(v * 0.13f, 41f) - dim);
        }

        /// <summary>An open girder of four chords from a to b, braced on every side.</summary>
        protected static void Girders(Sculpt s, Vector3 a, Vector3 b, float wide, float thick, int bays)
        {
            Vector3 d = (b - a).normalized, side = Vector3.Cross(Mathf.Abs(d.y) > 0.9f ? Vector3.forward : Vector3.up, d).normalized, up = Vector3.Cross(d, side);
            Vector3 P(int c, float u) => Vector3.Lerp(a, b, u) + (side * (c == 0 || c == 3 ? -0.5f : 0.5f) + up * (c < 2 ? -0.5f : 0.5f)) * wide;
            for (int c = 0; c < 4; c++)
            {
                s.Beam(P(c, 0f), P(c, 1f), thick);
                for (int i = 0; i < bays; i++) s.Beam(P(i % 2 == 0 ? c : (c + 1) % 4, i / (float)bays), P(i % 2 == 0 ? (c + 1) % 4 : c, (i + 1f) / bays), thick * 0.55f);
            }
        }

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
