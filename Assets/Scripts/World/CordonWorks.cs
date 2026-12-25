using System;
using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// What the Cordon builds with (RSG-T271), for the places of act 7 that one stage has to itself: bevelled armour, plated walls,
    /// walls laid the length of the way on both hands, gates cut square through a mass, lattice, and the ships it has taken.
    /// </summary>
    public abstract class CordonWorks : Theatre
    {
        protected static readonly Vector3 Sun = new Vector3(0.45f, 0.72f, -0.5f);

        /// <summary>A block with its edges cut back: nothing here is a bare box.</summary>
        protected static Sculpt Slab(Sculpt s, Vector3 c, Vector3 size, float cut, Quaternion? turned = null)
        {
            Quaternion q = turned ?? Quaternion.identity;
            Vector3 h = size * 0.5f;
            cut = Mathf.Min(cut, 0.45f * Mathf.Min(size.x, Mathf.Min(size.y, size.z)));
            Vector3 P(float x, float y, float z, int flat)
            {
                Vector3 p = new Vector3(x * h.x, y * h.y, z * h.z);
                for (int i = 0; i < 3; i++) if (i != flat) p[i] -= Mathf.Sign(p[i]) * cut;
                return c + q * p;
            }
            for (int a = -1; a <= 1; a += 2)
            {
                s.Face(P(a, -1, -1, 0), P(a, 1, -1, 0), P(a, 1, 1, 0), P(a, -1, 1, 0), q * new Vector3(a, 0f, 0f));
                s.Face(P(-1, a, -1, 1), P(1, a, -1, 1), P(1, a, 1, 1), P(-1, a, 1, 1), q * new Vector3(0f, a, 0f));
                s.Face(P(-1, -1, a, 2), P(1, -1, a, 2), P(1, 1, a, 2), P(-1, 1, a, 2), q * new Vector3(0f, 0f, a));
                for (int b = -1; b <= 1; b += 2)
                {
                    s.Face(P(a, b, -1, 0), P(a, b, 1, 0), P(a, b, 1, 1), P(a, b, -1, 1), q * new Vector3(a, b, 0f));
                    s.Face(P(a, -1, b, 0), P(a, 1, b, 0), P(a, 1, b, 2), P(a, -1, b, 2), q * new Vector3(a, 0f, b));
                    s.Face(P(-1, a, b, 1), P(1, a, b, 1), P(1, a, b, 2), P(-1, a, b, 2), q * new Vector3(0f, a, b));
                    for (int d = -1; d <= 1; d += 2) s.Face(P(a, b, d, 0), P(a, b, d, 1), P(a, b, d, 2), P(a, b, d, 2), q * new Vector3(a, b, d));
                }
            }
            return s;
        }

        /// <summary>A wall of plates that looks along -x, from x outward: no two neighbours stand equally far out.</summary>
        protected static void Plated(Func<int, Sculpt> tone, float x, float y0, float y1, float z0, float z1, int high, int along, int salt, float relief = 0.7f, float missing = 0f)
        {
            float h = (y1 - y0) / high, w = (z1 - z0) / along;
            for (int i = 0; i < high; i++)
                for (int k = 0; k < along; k++)
                {
                    if (Hash(i * 31 + k, salt + 2) < missing) continue;
                    float proud = relief * (0.15f + 0.85f * Hash(i * 31 + k, salt)) + 0.06f * ((i + k) % 2);
                    Slab(tone((int)(Hash(i * 31 + k, salt + 1) * 2.99f)), new Vector3(x + relief - proud + 0.6f, y0 + (i + 0.5f) * h, z0 + (k + 0.5f) * w), new Vector3(1.2f, h - 0.14f, w - 0.14f), 0.22f);
                }
        }

        /// <summary>An open girder from a to b, square in section, braced on its sides.</summary>
        protected static void Lattice(Sculpt s, Vector3 a, Vector3 b, float wide, float thick, int bays)
        {
            Quaternion q = Quaternion.LookRotation(b - a, Mathf.Abs((b - a).normalized.y) > 0.9f ? Vector3.forward : Vector3.up);
            Vector3 At(int corner, float u) => Vector3.Lerp(a, b, u) + q * new Vector3((corner == 0 || corner == 3 ? -0.5f : 0.5f) * wide, (corner < 2 ? -0.5f : 0.5f) * wide, 0f);
            for (int e = 0; e < 4; e++)
            {
                s.Beam(At(e, 0f), At(e, 1f), thick);
                for (int i = 0; i < bays; i++) s.Beam(At((i + e) % 2 == 0 ? e : (e + 1) % 4, i / (float)bays), At((i + e) % 2 == 0 ? (e + 1) % 4 : e, (i + 1f) / bays), thick * 0.55f);
            }
        }

        /// <summary>A cable hung from a to b.</summary>
        protected static void Slung(Sculpt s, Vector3 a, Vector3 b, float dip, float thick, int bits = 7)
        {
            var p = new Vector3[bits + 1];
            var r = new float[bits + 1];
            for (int i = 0; i <= bits; i++) { float u = i / (float)bits; p[i] = Vector3.Lerp(a, b, u) + Vector3.down * (dip * 4f * u * (1f - u)); r[i] = thick; }
            s.Tube(p, r, 5);
        }

        /// <summary>The same long wall on both hands. The outline is the right one's, from its foot up.</summary>
        protected Length[] Sides(string name, float period, int rows, Func<int, Vector2[]> right, Material[] mats, Func<int, int, int> shade)
        {
            Length[] a = Loft(name, period, rows, right, mats, shade, 1f);
            Length[] b = Loft(name, period, rows, r => Array.ConvertAll(right(r), p => new Vector2(-p.x, p.y)), mats, shade, -1f);
            var all = new Length[a.Length + b.Length];
            a.CopyTo(all, 0);
            b.CopyTo(all, a.Length);
            return all;
        }

        /// <summary>The nearest hole there is with corners: how far its edge lies at an angle, w and h its half width and height.</summary>
        protected static float Square(float a, float w, float h, float corner = 6f)
        {
            float c = Mathf.Abs(Mathf.Cos(a)), s = Mathf.Abs(Mathf.Sin(a)), flat = Mathf.Min(w / Mathf.Max(0.01f, c), h / Mathf.Max(0.01f, s));
            return Mathf.Min(flat, (w + h - corner) / (c + s));
        }

        /// <summary>A gate's mass, right across the way: as wide as wide, up and down as far as those say, with a hole through it.</summary>
        protected void Mass(Transform on, Material[] mats, Func<float, float, float> hole, float near, float far, float wide, float up, float down, float rough, Func<float, float, int, int> tone, int around = 64)
        {
            Mesh[] made = Bore(hole, a =>
            {
                float c = Mathf.Max(0.02f, Mathf.Abs(Mathf.Cos(a))), s = Mathf.Sin(a);
                return Mathf.Min(wide / c, (s > 0f ? up : down) / Mathf.Max(0.02f, Mathf.Abs(s)));
            }, near, far, around, rough, mats.Length, tone);
            for (int i = 0; i < made.Length; i++) if (made[i] != null) MeshKit.Child(on, "Mass", made[i], mats[i], Vector3.zero, Vector3.zero);
        }

        /// <summary>Put the pieces of a gate or a landmark on it, a mesh for each material.</summary>
        protected void Dressed(Transform on, string name, Action<Func<Material, Sculpt>> cut)
        {
            Transform t = Model(name, cut);
            while (t.childCount > 0) t.GetChild(0).SetParent(on, false);
            DestroyImmediate(t.gameObject);
        }

        /// <summary>Stand models down both sides, evenly, first one kind and then the next.</summary>
        protected void Ranks(Transform[] kinds, int each, float gap, float y, float shift, float size = 1f)
        {
            for (int i = 0; i < each * 2; i++) Beside(Pick(kinds, i), i % 2 == 0 ? 1f : -1f, y, gap, (i / 2 + shift + (i % 2) * 0.0f) * Span / each, size);
        }

        /// <summary>Stand something right across the way: it has to leave the lane open by itself.</summary>
        protected Item Astride(Transform t, float z)
        {
            t.localRotation = Quaternion.identity;
            return Aim(Stream(t, new Vector3(0f, 0f, Back + Mathf.Repeat(z, Span))));
        }

        /// <summary>A landmark's solid parts, shaded.</summary>
        protected static void Shape(Transform on, string name, Material[] tones, Action<Sculpt> cut, float dim = 0.1f)
        {
            var s = new Sculpt();
            cut(s);
            Relief(on, s.Done(name), tones, Sun, dim);
        }

        // ---------------------------------------------------------------- the ships it has taken

        /// <summary>
        /// A ship from bow (+z) to stern, some 40 long, pieced from hull parts: 0 a bulk carrier with her holds in a row, 1 a liner
        /// with a tall bridge, 2 a gunboat, 3 a tanker. stripped leaves her frames showing where the plate has been cut off.
        /// </summary>
        protected Transform Taken(int kind, Material hull, Material dark, Material trim, Material lamp, bool stripped = false)
        {
            Transform t = Model("Taken Ship", of =>
            {
                Sculpt h = of(hull), d = of(dark), m = of(trim);
                float w = kind == 2 ? 3.6f : 4.6f, tall = kind == 1 ? 4.4f : 3.4f;
                float back = stripped ? -4f : -17f;
                // The hull, station by station: a flat deck, a hard chine, a keel, and a raked bow.
                float[] z = { back, -9f, 2f, 12f, 18f, 22f }, beam = { 0.86f, 1f, 1f, 0.86f, 0.52f, 0.06f }, deep = { 0.8f, 1f, 1f, 0.9f, 0.62f, 0.2f };
                if (stripped) z[1] = 0f;
                Vector3 On(int i, int e)
                {
                    float x = e == 0 || e == 5 ? 0.82f : e == 1 || e == 4 ? 1f : 0.42f, y = e == 0 || e == 5 ? 0.55f : e == 1 || e == 4 ? 0.1f : -1f;
                    return new Vector3((e < 3 ? 1f : -1f) * x * w * beam[i], (y > 0f ? y + (i > 3 ? 0.16f * (i - 3) : 0f) : y * deep[i]) * tall, z[i]);
                }
                for (int i = 0; i + 1 < z.Length; i++)
                    for (int e = 0; e < 6; e++)
                    {
                        Vector3 a = On(i, e), b = On(i, (e + 1) % 6), c = On(i + 1, (e + 1) % 6), g = On(i + 1, e);
                        (e == 1 || e == 3 ? d : h).Face(a, b, c, g, (a + b + c + g) * 0.25f - new Vector3(0f, 0f, (z[i] + z[i + 1]) * 0.5f));
                    }
                for (int e = 1; e < 5; e++) d.Face(On(0, 0), On(0, e), On(0, e + 1), On(0, e + 1), Vector3.back);
                // Belts along the chine, and frames under the deck's edge.
                for (int s = -1; s <= 1; s += 2)
                {
                    Slab(m, new Vector3(s * w * 1.01f, 0.1f * tall, (back + 11f) * 0.5f), new Vector3(0.7f, 0.8f, 11f - back), 0.2f);
                    for (int i = 0; i < 6; i++) { float at = Mathf.Lerp(back + 1f, 10f, i / 5f); Slab(d, new Vector3(s * w * 0.98f, 0.36f * tall, at), new Vector3(0.8f, 1.5f, 0.7f), 0.18f); }
                }
                if (stripped)
                    for (int i = 0; i < 6; i++)
                    {
                        // Ribs standing bare, one stringer still holding them.
                        float at = -5.6f - i * 2.3f, u = 0.98f - 0.03f * i;
                        for (int e = 0; e < 6; e++) if (Hash(e, i + kind * 7 + 700) > 0.14f + 0.05f * i) { Vector3 a = On(1, e) * u, b = On(1, (e + 1) % 6) * u; a.z = b.z = at; d.Beam(a, b, 0.42f); }
                        if (i < 5) for (int s = -1; s <= 1; s += 2) d.Beam(new Vector3(s * w * u, 0.1f * tall, at + 2.3f), new Vector3(s * w * u, 0.1f * tall, at - 2.3f), 0.34f);
                    }
                float deck = 0.55f * tall;
                if (kind == 0) for (int i = 0; i < (stripped ? 2 : 4); i++) { float at = 9f - i * 5.4f; Slab(m, new Vector3(0f, deck + 0.9f, at), new Vector3(w * 1.42f, 1.9f, 4.6f), 0.5f); Slab(d, new Vector3(0f, deck + 2f, at), new Vector3(w * 1.1f, 0.5f, 3.6f), 0.2f); }
                if (kind == 1) for (int i = 0; i < 4; i++) { Slab(i % 2 == 0 ? h : m, new Vector3(0f, deck + 0.8f + 1.6f * i, 1f - i * 0.9f), new Vector3(w * (1.5f - 0.22f * i), 1.5f, 15f - 3f * i), 0.4f); for (int s = -1; s <= 1; s += 2) for (int k = 0; k < 8 - 2 * i; k++) if (Hash(k + 8 * i, 705 + s) > 0.3f) of(lamp).Box(new Vector3(s * w * (0.75f - 0.11f * i), deck + 0.9f + 1.6f * i, 1f - i * 0.9f + (k - 3.5f + i) * 1.4f), new Vector3(0.2f, 0.42f, 0.7f)); }
                if (kind == 3) for (int i = 0; i < (stripped ? 1 : 3); i++) d.Lathe(new[] { new Vector2(0f, 0f), new Vector2(2.4f, 0.5f), new Vector2(3f, 1.6f), new Vector2(3f, 3.4f), new Vector2(2.4f, 4.5f), new Vector2(0f, 5f) }, 14, new Vector3(0f, deck + 2f, 7.5f - i * 6.6f), Quaternion.Euler(90f, 0f, 0f));
                of(lamp).Box(new Vector3(w * 0.86f, 0.42f * tall, 13f), new Vector3(0.3f, 0.3f, 1f)).Box(new Vector3(-w * 0.86f, 0.42f * tall, 13f), new Vector3(0.3f, 0.3f, 1f));
                m.Beam(new Vector3(0.6f, deck, 13f), new Vector3(0.6f, deck + 5f, 12f), 0.24f).Beam(new Vector3(-1f, deck + 3.6f, 12.3f), new Vector3(2.2f, deck + 3.6f, 12.3f), 0.18f);
            }, new Material[0]);
            float top = 0.55f * (kind == 1 ? 4.4f : 3.4f);
            if (kind != 1) Kitbash.Of(kind == 2 ? "CraizanStar_Bridge" : "Bridge_Cockpit").Wide(kind == 2 ? 3.6f : 5f).Coat(hull).Put(t, new Vector3(0f, top + 1.4f, stripped ? 1f : kind == 2 ? 3f : -13f));
            if (kind == 2) for (int i = 0; i < 2; i++) { Kitbash.Of("Bridge_TurretHexagonal").Wide(3.2f).Coat(trim).Put(t, new Vector3(0f, top + 0.4f, 8f - i * 11f)); Kitbash.Of("CraizanStar_TurretBarrel").Deep(5f).Coat(dark).Put(t, new Vector3(0f, top + 1.3f, 10.6f - i * 11f)); }
            if (!stripped) for (int s = -1; s <= 1; s += 2) Kitbash.Of("Cylinderical_Thruster").Wide(3.6f).Coat(dark).Put(t, new Vector3(s * 2.1f, -0.4f, -18f));
            Weld(t);
            return t;
        }
    }
}
