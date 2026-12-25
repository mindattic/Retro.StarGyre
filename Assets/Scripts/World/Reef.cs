using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// A living reef (RSG-T151), one place in two moods. Under a warm palette it is a coral canyon: walls of staghorn,
    /// fans, tables and tube sponges that roll about the way as it winds, with coral arches thrown across. Under a green
    /// one the walls sink to a sea floor and a forest of kelp stands on it. Shoals wheel, light falls in long shafts, a
    /// wide ray goes slowly over, and far ahead something shelled and older than the reef opens and shuts its jaws.
    /// </summary>
    public sealed class Reef : Wayside
    {
        const int Sections = 11, Hues = 5, Strands = 5, Bends = 40, Fish = 80;
        const float Long = Span / Sections, Keep = Clear + 0.9f;      // the extra is what a section strays from the rail's curve
        const float Floor = -24f, KelpLow = -34f, KelpHigh = 38f;
        const float RayFrom = -62f, RayTo = 150f, RayRest = 7f;

        readonly Material[] coral = new Material[Hues];
        Material bed, tip, polyp, weed, weedDark;
        readonly List<Item> canyon = new List<Item>(), forest = new List<Item>(), always = new List<Item>();

        protected override void Raise()
        {
            // One palette turned round the wheel: every kind of coral has a colour of its own, whatever the stage's are.
            bed = Paint(t => Color.Lerp(t.Rock, t.Fog, 0.5f), 0.3f, Surface.Sand, 12f);
            coral[0] = Paint(t => Shift(t.Rock, 0f, 1.05f, 1.2f), 0.55f);
            coral[1] = Paint(t => Shift(t.Rock, 0.09f, 1.1f, 1.15f), 0.42f);
            coral[2] = Paint(t => Shift(t.Rock, -0.14f, 0.85f, 1.05f), 0.55f);
            coral[3] = Paint(t => Color.Lerp(t.Accent, t.Rock, 0.25f), 0.4f);
            coral[4] = Paint(t => Shift(t.Rock, 0.48f, 0.75f, 0.95f), 0.5f);
            tip = Shine(t => Color.Lerp(t.Accent, Color.white, 0.15f) * 1.25f);
            polyp = Shine(t => Color.Lerp(t.Accent, t.Rock, 0.2f) * 0.75f);
            weed = Paint(t => Leaf(t, 1f), 0.4f);
            weedDark = Paint(t => Leaf(t, 0.65f), 0.3f);

            var tall = new Mesh[4][];
            var low = new Mesh[3][];
            for (int i = 0; i < tall.Length; i++) tall[i] = Section(i, true);
            for (int i = 0; i < low.Length; i++) low[i] = Section(i, false);
            for (int i = 0; i < Sections; i++)
            {
                float z = Back + (i + 0.5f) * Long;
                // The canyon rolls about the way as it goes: first one wall leans over you, then the other.
                Quaternion turn = Quaternion.Euler(0f, i % 2 == 0 ? 0f : 180f, (i % 2 == 0 ? 1f : -1f) * (24f * Wave(z, 1) + 9f * Wave(z, 3, 1f)));
                canyon.Add(Dressed("Canyon", tall[i * 3 % 4], new Vector3(0f, 0f, z), turn));
                forest.Add(Dressed("Sea Floor", low[i % 3], new Vector3(0f, 0f, z), Quaternion.Euler(0f, i % 2 == 0 ? 0f : 180f, 0f)));
            }
            Mesh[] arch = CoralArch(0), other = CoralArch(1);
            for (int i = 0; i < 4; i++)
                canyon.Add(Dressed("Coral Arch", i % 2 == 0 ? arch : other, new Vector3(0f, 0f, Back + (i + 0.35f) * Span / 4f), Quaternion.Euler(0f, i * 13f - 18f, i * 37f % 50f - 25f)));
            Pinnacles();
            Forest();
            Shoals();
            Shafts();
            Sparks();
            Ray();
            Shell();
        }

        static Color Leaf(Theme t, float light)
        {
            Color.RGBToHSV(t.Rock, out float h, out _, out _);
            Color c = Color.Lerp(new Color(0.34f, 0.5f, 0.14f), Color.HSVToRGB(h, 0.6f, 0.8f), Green(t) ? 0.6f : 0.12f);
            return Color.Lerp(c, t.Accent, 0.18f) * light;
        }
        bool green;

        /// <summary>
        /// Only the mood that is showing, and only what has come out of the haze: a piece still wholly behind the veil
        /// cannot be seen, but would cut its shape out of the shell standing beyond it.
        /// </summary>
        void Hide()
        {
            foreach (Item it in canyon) Turn(it, !green);
            foreach (Item it in forest) Turn(it, green);
            foreach (Item it in always) Turn(it, true);
        }
        static void Turn(Item it, bool on)
        {
            on &= it.Pos.z < SkyDome.VeilEnd + Tunnel.CameraZ + Long * 0.6f;
            if (it.T.gameObject.activeSelf != on) it.T.gameObject.SetActive(on);
        }

        static bool Green(Theme t) => t.Rock.g > t.Rock.r;

        protected override void Dress(Theme t)
        {
            base.Dress(t);
            bool green = Green(t);
            this.green = green;
            Hide();
            Set(throat, t.Accent * 0.5f);
            light = Color.Lerp(t.Accent, new Color(0.75f, 1f, 0.95f), 0.45f) * (green ? 0.34f : 0.24f);
            light.a = 1f;
            rayAt = RayFrom - 14f * 3f;
        }

        // ---------------------------------------------------------------- coral

        /// <summary>The solids of one piece of reef, sorted by what they are painted with: the bed, the five hues, the glow.</summary>
        internal sealed class Colony
        {
            public readonly Sculpt Bed = new Sculpt(), Glow = new Sculpt();
            public readonly Sculpt[] Hue = { new Sculpt(), new Sculpt(), new Sculpt(), new Sculpt(), new Sculpt() };

            /// <summary>The meshes, with anything that grew too near the rail's middle pressed back out of the way.</summary>
            public Mesh[] Done(string name, bool aboutRail)
            {
                var m = new Mesh[Hues + 2];
                m[0] = Bed.Done(name);
                for (int i = 0; i < Hues; i++) m[i + 1] = Hue[i].Done(name + "-coral");
                m[Hues + 1] = Glow.Done(name + "-glow");
                if (aboutRail)
                    foreach (Mesh k in m)
                    {
                        Vector3[] v = k.vertices;
                        for (int i = 0; i < v.Length; i++)
                        {
                            float r = Mathf.Sqrt(v[i].x * v[i].x + v[i].y * v[i].y);
                            if (r < Keep) { float s = Keep / Mathf.Max(r, 0.01f); v[i].x *= s; v[i].y *= s; }
                        }
                        k.vertices = v;
                        k.RecalculateBounds();
                    }
                return m;
            }
        }

        Item Dressed(string name, Mesh[] m, Vector3 pos, Quaternion turn)
        {
            Transform t = Node(name, Vector3.zero);
            Fill(t, m);
            return Lay(t, pos, turn);
        }

        void Fill(Transform t, Mesh[] m)
        {
            for (int i = 0; i < m.Length; i++)
                if (m[i].vertexCount > 0) Part(t, "Reef", m[i], i == 0 ? bed : i <= Hues ? coral[i - 1] : polyp, Vector3.zero, Vector3.zero, Vector3.one);
        }

        /// <summary>The bed's cross-section: u runs from the left rim (-1) under you to the right rim (1). Both ends of every section match.</summary>
        static Vector2 Bed(float u, float z, int kind, bool tall)
        {
            float mid = Mathf.Sin((z / Long + 0.5f) * Mathf.PI), turn = z / Long * Tunnel.TwoPi, k = kind * 1.9f;
            if (!tall)
            {
                float x = u * 78f;
                return new Vector2(x, Floor + 1.1f * Mathf.Sin(x * 0.17f) + mid * 1.6f * Mathf.Sin(x * 0.11f + k) + 0.7f * Mathf.Sin(x * 0.4f + turn) + 6f * u * u);
            }
            float rim = 0.9f + mid * 0.13f * Mathf.Sin(k * 2.3f + (u > 0f ? 2f : 0f));
            float swing = 150f * Mathf.Abs(u) * rim, a = (-90f + 150f * u * rim) * Mathf.Deg2Rad;
            float r = 22.5f / Mathf.Max(0.42f, Mathf.Cos(Mathf.Max(0f, swing - 90f) * Mathf.Deg2Rad));
            r += 1f * Mathf.Sin(a * 7f) + 0.7f * Mathf.Sin(a * 11f + turn) + mid * (1.6f * Mathf.Sin(a * 3f + k) + 0.9f * Mathf.Sin(a * 8f + k * 2f));
            return new Vector2(Mathf.Cos(a) * r, Mathf.Sin(a) * r);
        }

        static Mesh[] Section(int kind, bool tall)
        {
            var c = new Colony();
            const int across = 44, along = 7;
            Vector3 At(int i, int k)
            {
                float z = Mathf.Lerp(-Long * 0.54f, Long * 0.54f, k / (float)along);
                Vector2 p = Bed(Mathf.Clamp(i / (float)across * 2f - 1f, -1f, 1f), Mathf.Clamp(z, -Long * 0.5f, Long * 0.5f), kind, tall);
                if (i < 0 || i > across) p += new Vector2(i < 0 ? -22f : 22f, tall ? -3f : 0f);     // the rim runs off level
                return new Vector3(p.x, p.y, z);
            }
            for (int i = -1; i <= across; i++)
                for (int k = 0; k < along; k++)
                {
                    Vector3 p = At(i, k), q = At(i + 1, k);
                    Vector3 over = tall && i >= 0 && i < across ? new Vector3(-p.x - q.x, -p.y - q.y, 0f) : Vector3.up;
                    c.Bed.Face(p, q, At(i + 1, k + 1), At(i, k + 1), over);
                }

            int heads = tall ? 34 : 30;
            for (int i = 0; i < heads; i++)
            {
                float u = tall ? ((i + Random.value) / heads * 2f - 1f) * 0.97f : Mathf.Sign(i % 2 - 0.5f) * Mathf.Pow(Random.value, 1.3f) * 0.9f;
                float z = Random.Range(-0.46f, 0.46f) * Long;
                Vector2 p = Bed(u, z, kind, tall);
                Vector3 inward = tall ? new Vector3(-p.x, -p.y, 0f).normalized : Vector3.up;
                Vector3 up = (inward + Vector3.up * (tall ? 0.75f : 0f) + Random.insideUnitSphere * 0.25f).normalized;
                float room = Mathf.Min(p.magnitude - Keep, 14f);
                Plant(c, i + kind, new Vector3(p.x, p.y, z) - inward * 0.6f, up, Mathf.Clamp(room * Random.Range(0.65f, 1f), 3f, 11f));
            }
            // Low growth between the big heads: brain coral, knobs and polyps, so no wall is bare.
            for (int i = 0; i < 60; i++)
            {
                float u = Random.Range(-0.97f, 0.97f), z = Random.Range(-0.5f, 0.5f) * Long, w = Random.Range(0.5f, 1.9f);
                Vector2 p = Bed(u, z, kind, tall);
                Vector3 inward = tall ? new Vector3(-p.x, -p.y, 0f).normalized : Vector3.up, at = new Vector3(p.x, p.y, z);
                if (i % 5 != 0) c.Hue[(i * 7 + kind) % Hues].Lump(at, new Vector3(w, w * 0.75f, w), Quaternion.FromToRotation(Vector3.up, inward), 0.16f, 7, 4);
                else for (int k = 0; k < 6; k++) c.Glow.Lump(at + inward * 0.5f + Random.insideUnitSphere * 1.6f, Vector3.one * Random.Range(0.09f, 0.2f), Quaternion.identity, 0f, 4, 2);
            }
            return c.Done(tall ? "canyon" : "sea-floor", true);
        }

        internal static void Plant(Colony c, int kind, Vector3 at, Vector3 up, float size)
        {
            switch (kind % 5)
            {
                case 0: case 3: Staghorn(c, at, up, size, kind % 2 == 0 ? 0 : 3); break;
                case 1: Fan(c, at, up, size * 1.05f, kind % 3 == 0 ? 0 : 2); break;
                case 2: Tables(c, at, up, size, 1); break;
                default: Tubes(c, at, up, size, 4); break;
            }
        }

        internal static void Staghorn(Colony c, Vector3 at, Vector3 up, float size, int hue)
        {
            for (int i = 0; i < 3; i++) Branch(c, hue, at, (up + Random.insideUnitSphere * 0.75f).normalized, up, size * 0.4f, size * 0.062f, 3);
        }

        static void Branch(Colony c, int hue, Vector3 at, Vector3 way, Vector3 up, float len, float thick, int left)
        {
            Vector3 end = at + way * len, mid = (at + end) * 0.5f + Random.insideUnitSphere * len * 0.12f;
            bool last = left == 0;
            c.Hue[hue].Tube(new[] { at, mid, end }, new[] { thick, thick * 0.86f, last ? 0f : thick * 0.72f }, last ? 3 : 5);
            if (last) { if (Random.value < 0.5f) c.Glow.Lump(end - way * thick, Vector3.one * thick * 0.7f, Quaternion.identity, 0f, 4, 2); return; }
            int n = left == 3 ? 3 : 2;
            for (int i = 0; i < n; i++)
                Branch(c, hue, end - way * thick * 0.4f, (way + Random.insideUnitSphere * 0.85f + up * 0.3f).normalized, up, len * Random.Range(0.6f, 0.82f), thick * 0.7f, left - 1);
        }

        /// <summary>A sea fan: ribs spreading from one stem in a single plane, laced together, seen face on.</summary>
        internal static void Fan(Colony c, Vector3 at, Vector3 up, float size, int hue)
        {
            Vector3 side = Quaternion.AngleAxis(Random.Range(-35f, 35f), up) * Vector3.Cross(up, Vector3.forward).normalized, thin = Vector3.Cross(side, up);
            const int ribs = 13, rows = 9;
            float lobe = Random.value * 6f, cup = Random.Range(-0.16f, 0.16f);
            Vector3 P(float a, float r)
            {
                float turn = Mathf.Lerp(-1.15f, 1.15f, a / ribs), reach = size * (0.86f + 0.14f * Mathf.Sin(turn * 4f + lobe)) * (1f - 0.12f * turn * turn) * r;
                return at + (up * Mathf.Cos(turn) + side * Mathf.Sin(turn)) * reach + thin * (cup * size * r * r * Mathf.Cos(turn * 2f));
            }
            for (int i = 0; i <= ribs; i++)
            {
                float t = size * (i % 3 == 0 ? 0.02f : 0.012f);
                c.Hue[hue].Tube(new[] { P(i, 0f), P(i + 0.12f, 0.5f), P(i, 1.03f) }, new[] { t * 1.6f, t, 0f }, 4);
            }
            for (int i = 0; i < ribs; i++)
                for (int k = 2; k < rows; k++)
                {
                    if (Random.value < 0.13f) continue;     // torn here and there
                    float r0 = (k + 0.14f) / rows, r1 = (k + 0.86f) / rows;
                    c.Hue[hue].Sheet(P(i + 0.12f, r0), P(i + 0.88f, r0), P(i + 0.88f, r1), P(i + 0.12f, r1));
                }
            c.Hue[hue].Tube(new[] { at - up, at + up * size * 0.22f }, new[] { size * 0.06f, size * 0.035f }, 5);
        }

        internal static void Tables(Colony c, Vector3 at, Vector3 up, float size, int hue)
        {
            int tiers = Random.Range(2, 5);
            Vector3 p = at;
            for (int i = 0; i < tiers; i++)
            {
                float w = size * Mathf.Lerp(0.62f, 0.34f, i / (float)tiers) * Random.Range(0.85f, 1.15f), h = size * 0.8f / tiers;
                Vector3 top = p + up * h + Vector3.ProjectOnPlane(Random.insideUnitSphere, up) * w * 0.35f;
                c.Hue[hue].Tube(new[] { p, top }, new[] { w * 0.16f, w * 0.3f }, 6);
                Quaternion q = Quaternion.Slerp(Quaternion.FromToRotation(Vector3.up, up), Quaternion.identity, 0.6f) * Quaternion.Euler(Random.Range(-9f, 9f), Random.Range(0f, 90f), Random.Range(-9f, 9f));
                c.Hue[hue].Lathe(new[] { new Vector2(w * 0.2f, -w * 0.12f), new Vector2(w * 0.72f, 0f), new Vector2(w, w * 0.1f), new Vector2(w * 0.94f, w * 0.17f), new Vector2(w * 0.5f, w * 0.07f), new Vector2(0f, w * 0.05f) }, 13, top, q);
                for (int k = 0; k < 5; k++)
                {
                    float a = k * Tunnel.TwoPi / 5f + i;
                    c.Glow.Lump(top + q * new Vector3(Mathf.Cos(a) * w, w * 0.12f, Mathf.Sin(a) * w), Vector3.one * w * 0.035f, Quaternion.identity, 0f, 4, 2);
                }
                p = top;
            }
        }

        internal static void Tubes(Colony c, Vector3 at, Vector3 up, float size, int hue)
        {
            int n = Random.Range(5, 9);
            for (int i = 0; i < n; i++)
            {
                float h = size * Random.Range(0.4f, 0.95f), w = size * Random.Range(0.075f, 0.115f);
                Quaternion q = Quaternion.FromToRotation(Vector3.up, (up + Random.insideUnitSphere * 0.5f).normalized);
                Vector3 foot = at + Vector3.ProjectOnPlane(Random.insideUnitSphere, up) * size * 0.2f;
                c.Hue[hue].Lathe(new[] { new Vector2(w * 0.6f, 0f), new Vector2(w * 0.85f, h * 0.35f), new Vector2(w * 0.8f, h * 0.7f), new Vector2(w * 1.25f, h), new Vector2(w * 0.95f, h * 0.99f), new Vector2(w * 0.7f, h * 0.86f) }, 9, foot, q);
                c.Glow.Lathe(new[] { new Vector2(w * 0.72f, h * 0.88f), new Vector2(0f, h * 0.88f) }, 7, foot, q);
            }
        }

        /// <summary>Coral that has met overhead: a rough hoop round the way, grown all over.</summary>
        static Mesh[] CoralArch(int kind)
        {
            var c = new Colony();
            const int n = 22;
            var p = new Vector3[n];
            var r = new float[n];
            for (int i = 0; i < n; i++)
            {
                float a = Mathf.Lerp(-0.5f, Mathf.PI + 0.5f, i / (n - 1f)), far = 23f + 2f * Mathf.Sin(a * 3f + kind * 2f);
                p[i] = new Vector3(Mathf.Cos(a) * far * 1.05f, Mathf.Sin(a) * far, 2.5f * Mathf.Sin(a * 2f + kind));
                r[i] = 2.1f + 1.7f * Mathf.Abs(Mathf.Cos(a)) + 0.5f * Mathf.Sin(i * 2.1f);
            }
            c.Bed.Tube(p, r, 9);
            for (int i = 1; i < n - 1; i++)
            {
                Vector3 outward = new Vector3(p[i].x, p[i].y, 0f).normalized, near = Vector3.back * r[i] * 0.7f;
                if (i % 2 == 1) Plant(c, i * 2 + kind, p[i] + outward * r[i] * 0.7f, (outward + Vector3.up * 0.5f + Random.insideUnitSphere * 0.3f).normalized, Random.Range(4f, 7.5f));
                if (i % 2 == 0) Plant(c, i + 1 + kind, p[i] + near, (Vector3.back * 0.6f + outward * 0.8f + Random.insideUnitSphere * 0.3f).normalized, Random.Range(3f, 4.5f));
                for (int k = 0; k < 3; k++) c.Hue[(i + k * 2) % Hues].Lump(p[i] + Random.onUnitSphere * r[i] * 0.85f, Vector3.one * Random.Range(0.5f, 1.3f), Quaternion.identity, 0.16f, 7, 4);
                // Fine threads let down from the underside, each to a point.
                float drop = Mathf.Min(4f, p[i].magnitude - r[i] - Keep - 0.3f);
                if (p[i].y > 12f && drop > 0.8f) c.Hue[4].Tube(new[] { p[i] - outward * r[i] * 0.8f, p[i] - outward * (r[i] + drop) }, new[] { 0.22f, 0f }, 4);
            }
            return c.Done("coral-arch", true);
        }

        /// <summary>Reef towers standing off behind the walls, for depth.</summary>
        void Pinnacles()
        {
            var made = new Mesh[3][];
            for (int m = 0; m < made.Length; m++)
            {
                var c = new Colony();
                for (int i = 0; i < 6; i++)
                {
                    float w = 11f - i * 1.4f, y = -44f + i * 12f;
                    Vector3 at = new Vector3(Mathf.Sin(i * 1.7f + m) * 3f, y, Mathf.Cos(i * 2.3f + m) * 3f);
                    c.Bed.Lump(at, new Vector3(w, 9.5f, w), Quaternion.Euler(0f, i * 40f, 0f), 0.2f, 10, 6);
                    for (int k = 0; k < 1 + i % 2; k++)
                    {
                        float a = k * 2.1f + i + m;
                        Vector3 o = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                        Plant(c, i + k * 2 + m, at + o * w * 0.8f, (o + Vector3.up).normalized, Random.Range(6f, 10f));
                    }
                }
                Plant(c, 2, new Vector3(0f, 22f, 0f), Vector3.up, 15f);
                made[m] = c.Done("pinnacle", false);
            }
            for (int i = 0; i < 14; i++)
            {
                Transform t = Node("Pinnacle", Vector3.zero);
                Fill(t, made[i % 3]);
                always.Add(Stream(t, new Vector3((i % 2 == 0 ? -1f : 1f) * (54f + i * 7f % 24f), -8f + 7f * Mathf.Sin(i * 1.9f), Back + (i + 0.5f) * Span / 14f)));
                t.localRotation = Quaternion.Euler(0f, i * 73f, 0f);
            }
        }

        // ---------------------------------------------------------------- kelp

        sealed class Sway { public Mesh Mesh; public Vector3[] Rest, Now; public float Phase; }
        readonly List<Sway> sways = new List<Sway>();
        readonly Vector2[] lean = new Vector2[Bends + 1];

        void Forest()
        {
            const int kinds = 3;
            var stalk = new Mesh[kinds];
            var leaves = new Mesh[kinds];
            var floats = new Mesh[kinds];
            for (int m = 0; m < kinds; m++)
            {
                Sculpt s = new Sculpt(), l = new Sculpt(), g = new Sculpt();
                for (int i = 0; i < Strands; i++)
                {
                    float x = (i - 2) * 0.8f + Random.Range(-0.2f, 0.2f), z = Random.Range(-3.5f, 3.5f), top = KelpHigh - Random.Range(0f, 20f), wind = Random.value * 6f;
                    const int n = 12;
                    var p = new Vector3[n + 1];
                    var r = new float[n + 1];
                    for (int k = 0; k <= n; k++)
                    {
                        float u = k / (float)n;
                        p[k] = new Vector3(x + 0.4f * Mathf.Sin(u * 7f + wind), Mathf.Lerp(KelpLow, top, u), z + 0.4f * Mathf.Cos(u * 7f + wind));
                        r[k] = 0.2f * Mathf.Pow(Mathf.Max(0f, Mathf.Sin(u * Mathf.PI)), 0.4f);      // to a point at both ends
                    }
                    r[0] = r[n] = 0f;
                    s.Tube(p, r, 4);
                    const int blades = 30;
                    for (int k = 1; k < blades; k++)
                    {
                        float u = k / (float)blades, a = k * 2.4f + wind, size = 3.3f * Mathf.Pow(Mathf.Sin(u * Mathf.PI), 0.5f);
                        int j = Mathf.Min((int)(u * n), n - 1);
                        Vector3 root = Vector3.Lerp(p[j], p[j + 1], u * n - j), o = new Vector3(Mathf.Cos(a) * 0.8f, 0f, Mathf.Sin(a) * 0.6f);
                        Vector3 end = root + o * size * 0.72f + Vector3.up * size * 0.62f, mid = root + o * size * 0.42f + Vector3.up * size * 0.36f, wide = (Vector3.up * 0.6f - o * 0.5f) * size * 0.2f + Vector3.Cross(o, Vector3.up) * size * 0.07f;
                        l.Sheet(root, mid - wide, end, mid + wide);     // a long blade, pointed at both ends
                        if (k % 4 == 0) g.Lump(root + o * 0.35f, new Vector3(0.17f, 0.26f, 0.17f), Quaternion.identity, 0f, 5, 3);
                    }
                }
                stalk[m] = Swaying(s.Done("kelp-stalk"), m);
                leaves[m] = Swaying(l.Done("kelp-blades"), m);
                floats[m] = Swaying(g.Done("kelp-floats"), m);
            }
            // The near rows open and close like curtains as the way winds; behind them it is kelp as far as you can see.
            const int near = 26, deep = 44;
            for (int i = 0; i < near + deep; i++)
            {
                bool close = i < near;
                int s = i % 2 == 0 ? -1 : 1;
                float z = close ? Back + (i + 0.5f) * Span / near : Back + (i - near + 0.5f) * Span / deep;
                float x = close ? 19.8f + 2.6f * (1f + Wave(z, 2, s)) : Random.Range(27f, 66f);
                Transform t = Node("Kelp", Vector3.zero);
                int m = i * 5 % kinds;
                Part(t, "Stalks", stalk[m], weedDark, Vector3.zero, Vector3.zero, Vector3.one);
                Part(t, "Blades", leaves[m], i % 3 == 0 ? weedDark : weed, Vector3.zero, Vector3.zero, Vector3.one);
                if (close) Part(t, "Floats", floats[m], polyp, Vector3.zero, Vector3.zero, Vector3.one);
                t.localScale = new Vector3(1f, Random.Range(0.9f, 1.15f), i % 4 < 2 ? 1f : -1f);
                (close && i % 5 == 0 ? always : forest).Add(Stream(t, new Vector3(s * x, Random.Range(-3f, 3f), z)));       // the canyon keeps a few stands
            }
        }

        Mesh Swaying(Mesh m, int kind)
        {
            m.MarkDynamic();
            Vector3[] v = m.vertices;
            sways.Add(new Sway { Mesh = m, Rest = v, Now = (Vector3[])v.Clone(), Phase = kind * 0.5f });
            Bounds b = m.bounds;
            b.Expand(new Vector3(6f, 0f, 4f));
            m.bounds = b;
            return m;
        }

        /// <summary>The swell goes up every strand together, all leaning one way: nothing at the root, most at the top.</summary>
        void SwayKelp()
        {
            float last = -1f;
            foreach (Sway s in sways)
            {
                if (s.Phase != last)
                {
                    last = s.Phase;
                    for (int i = 0; i <= Bends; i++)
                    {
                        float h = i / (float)Bends, a = Clock * 0.85f - h * 3.2f + s.Phase;
                        lean[i] = new Vector2(1.9f * Mathf.Sin(a) + 0.35f * Mathf.Sin(a * 2.3f), 1.1f * Mathf.Cos(a * 0.8f)) * Mathf.Sqrt(h);
                    }
                }
                Vector3[] from = s.Rest, to = s.Now;
                for (int i = 0; i < from.Length; i++)
                {
                    float at = Mathf.Clamp((from[i].y - KelpLow) / (KelpHigh - KelpLow), 0f, 0.999f) * Bends;
                    int k = (int)at;
                    float f = at - k;
                    to[i].x = from[i].x + lean[k].x + (lean[k + 1].x - lean[k].x) * f;
                    to[i].z = from[i].z + lean[k].y + (lean[k + 1].y - lean[k].y) * f;
                }
                s.Mesh.vertices = to;
            }
        }

        // ---------------------------------------------------------------- what swims

        Mesh shoal;
        Vector3[] shoalAt;
        readonly float[] fishTurn = new float[Fish], fishHigh = new float[Fish], fishWide = new float[Fish];

        void Shoals()
        {
            shoal = new Mesh { name = "shoal" };
            shoal.MarkDynamic();
            shoalAt = new Vector3[Fish * 8];
            var idx = new List<int>();
            int[] one = { 0, 1, 2, 0, 2, 3, 0, 3, 4, 0, 4, 1, 5, 2, 1, 5, 3, 2, 5, 4, 3, 5, 1, 4, 5, 6, 7, 5, 7, 6 };
            for (int i = 0; i < Fish; i++)
            {
                fishTurn[i] = i * 2.399f;
                fishHigh[i] = Random.Range(-1f, 1f);
                fishWide[i] = Mathf.Sqrt(Random.Range(0.02f, 1f));
                foreach (int k in one) idx.Add(i * 8 + k);
            }
            Swim();
            shoal.triangles = idx.ToArray();
            shoal.bounds = new Bounds(Vector3.zero, new Vector3(9f, 7f, 18f));
            for (int i = 0; i < 9; i++)
            {
                Transform t = Node("Shoal", Vector3.zero);
                Part(t, "Fish", shoal, coral[i % 3 == 0 ? 3 : i % 3 == 1 ? 4 : 1], Vector3.zero, Vector3.zero, Vector3.one);
                float a = Mathf.Lerp(12f, 168f, i * 5 % 9 / 8f) * Mathf.Deg2Rad;
                Lay(t, Around(a, 17.6f + i % 3 * 1.6f, Back + (i + 0.5f) * Span / 9f), Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg - 90f), 0.8f + i % 4 * 0.07f);
            }
        }

        /// <summary>A shoal wheels in a long loop, every fish nose to tail: they all turn, and flash, together.</summary>
        void Swim()
        {
            for (int i = 0; i < Fish; i++)
            {
                float a = fishTurn[i] + Clock * 0.75f, w = fishWide[i];
                Vector3 c = new Vector3(Mathf.Cos(a) * 3.1f * w, fishHigh[i] * 1.7f + 0.7f * Mathf.Sin(a * 2f + 1f), Mathf.Sin(a) * 7f * w);
                Vector3 f = new Vector3(-Mathf.Sin(a) * 3.1f, 0f, Mathf.Cos(a) * 7f).normalized, r = new Vector3(f.z, 0f, -f.x);
                float flick = Mathf.Sin(Clock * 9f + i * 1.3f) * 0.16f;
                int v = i * 8;
                shoalAt[v] = c + f * 0.62f;
                shoalAt[v + 1] = c + Vector3.up * 0.26f;
                shoalAt[v + 2] = c + r * 0.1f;
                shoalAt[v + 3] = c - Vector3.up * 0.24f;
                shoalAt[v + 4] = c - r * 0.1f;
                shoalAt[v + 5] = c - f * 0.5f + r * flick * 0.4f;
                shoalAt[v + 6] = c - f * 0.92f + r * flick + Vector3.up * 0.26f;
                shoalAt[v + 7] = c - f * 0.92f + r * flick - Vector3.up * 0.26f;
            }
            shoal.vertices = shoalAt;
        }

        const int Wing = 28, Chord = 8;
        Transform ray, tail;
        Mesh back, belly;
        readonly Vector3[] backAt = new Vector3[(Wing + 1) * (Chord + 1)], bellyAt = new Vector3[(Wing + 1) * (Chord + 1)];
        float rayAt;

        void Ray()
        {
            ray = Node("Ray", Vector3.zero);
            back = new Mesh { name = "ray-back" };
            belly = new Mesh { name = "ray-belly" };
            back.MarkDynamic();
            belly.MarkDynamic();
            Beat();
            var up = new List<int>();
            var down = new List<int>();
            for (int i = 0; i < Wing; i++)
                for (int k = 0; k < Chord; k++)
                {
                    int a = i * (Chord + 1) + k, b = a + Chord + 1;
                    up.AddRange(new[] { a, a + 1, b + 1, a, b + 1, b });
                    down.AddRange(new[] { a, b + 1, a + 1, a, b, b + 1 });
                }
            back.triangles = up.ToArray();
            belly.triangles = down.ToArray();
            back.bounds = belly.bounds = new Bounds(Vector3.zero, new Vector3(56f, 18f, 24f));
            Part(ray, "Back", back, Paint(t => Color.Lerp(t.Fog, t.Rock, 0.2f) * 0.55f, 0.1f), Vector3.zero, Vector3.zero, Vector3.one);
            Material pale = Paint(t => Color.Lerp(Color.Lerp(t.Fog, Color.white, 0.55f), t.Accent, 0.12f) * 4f);     // in its own shade: painted bright to look pale
            Part(ray, "Belly", belly, pale, Vector3.zero, Vector3.zero, Vector3.one);
            var g = new Sculpt();
            var h = new Sculpt();
            for (int s = -1; s <= 1; s += 2)
            {
                for (int i = 0; i < 5; i++) g.Tube(new[] { new Vector3(s * 1.8f, -2.05f, 3.4f - i * 1.1f), new Vector3(s * 2.9f, -2.12f, 3.2f - i * 1.15f), new Vector3(s * 4f, -1.95f, 2.7f - i * 1.2f) }, new[] { 0f, 0.16f, 0f }, 4);
                h.Tube(new[] { new Vector3(s * 2.6f, -0.2f, 6.4f), new Vector3(s * 3.1f, -0.5f, 8.6f), new Vector3(s * 2.3f, -1f, 10.6f) }, new[] { 0.9f, 0.6f, 0f }, 6, 0.5f);
            }
            Part(ray, "Gills", g.Done("ray-gills"), tip, Vector3.zero, Vector3.zero, Vector3.one);
            Part(ray, "Horns", h.Done("ray-horns"), pale, Vector3.zero, Vector3.zero, Vector3.one);
            tail = new GameObject("Tail").transform;
            tail.SetParent(ray, false);
            tail.localPosition = new Vector3(0f, 0f, -7f);
            Part(tail, "Whip", new Sculpt().Tube(new[] { new Vector3(0f, 0f, 1.5f), new Vector3(0f, 0.2f, -7f), new Vector3(0f, -0.3f, -15f), new Vector3(0f, 0.6f, -25f) }, new[] { 0.7f, 0.4f, 0.22f, 0f }, 6).Done("ray-tail"), pale, Vector3.zero, Vector3.zero, Vector3.one);
        }

        /// <summary>One stroke of the wings, rolling out from the body to the tips.</summary>
        void Beat()
        {
            for (int i = 0; i <= Wing; i++)
            {
                float u = i / (float)Wing * 2f - 1f, a = Mathf.Abs(u);
                float lead = 7f * (1f - Mathf.Pow(a, 1.6f)) - 6f * a * a, trail = -8f + 10f * a - 8f * a * a;
                float lift = 5.5f * Mathf.Sin(Clock * 1.25f - a * 1.7f) * Mathf.Pow(a, 1.5f), thick = 2f * Mathf.Pow(1f - a, 1.6f) + 0.3f * (1f - a);
                for (int k = 0; k <= Chord; k++)
                {
                    float v = k / (float)Chord, t = thick * Mathf.Sqrt(4f * v * (1f - v));
                    int at = i * (Chord + 1) + k;
                    backAt[at] = new Vector3(u * 24f, lift + t, Mathf.Lerp(trail, lead, v));
                    bellyAt[at] = new Vector3(u * 24f, lift - t * 0.9f, Mathf.Lerp(trail, lead, v));
                }
            }
            back.vertices = backAt;
            belly.vertices = bellyAt;
        }

        // ---------------------------------------------------------------- light

        sealed class Shaft { public Item It; public MeshRenderer R; public float Beat; }
        readonly List<Shaft> shafts = new List<Shaft>();
        Color light;

        void Shafts()
        {
            // Soft at the sides and running out to nothing below, by where on the soft dot each corner looks.
            var m = new Mesh { name = "shaft" };
            float[] y = { 1f, 0.45f, -1f }, at = { 0f, 0.5f, 1f };
            var v = new Vector3[9];
            var uv = new Vector2[9];
            var c = new Color[9];
            for (int i = 0; i < 9; i++)
            {
                int row = i / 3;
                float x = i % 3 - 1f;
                v[i] = new Vector3(x * (0.32f + 0.18f * (1f - y[row]) * 0.5f), y[row] * 0.5f, 0f);
                uv[i] = new Vector2(x * 0.5f + 0.5f, at[row]);
                c[i] = Color.white;
            }
            m.vertices = v; m.uv = uv; m.colors = c;
            m.triangles = new[] { 0, 1, 4, 0, 4, 3, 1, 2, 5, 1, 5, 4, 3, 4, 7, 3, 7, 6, 4, 5, 8, 4, 8, 7 };
            m.RecalculateBounds();
            Material mat = Look.Halo(Color.white, 1f);
            const int n = 18;
            for (int i = 0; i < n; i++)
            {
                float w = 7f + i * 5 % 4 * 2.5f, tilt = -17f - i % 3 * 3f, off = (i % 2 == 0 ? -1f : 1f) * (Clear + w * 0.5f + 1.5f + i / 2 % 4 * 7f);
                Quaternion q = Quaternion.Euler(0f, 0f, tilt);
                Vector3 pos = q * new Vector3(off, 0f, 0f);
                Transform t = Part(transform, "Shaft", m, mat, pos, Vector3.zero, new Vector3(w, 110f, 1f));
                t.localRotation = q;
                shafts.Add(new Shaft { It = Stream(t, new Vector3(pos.x, pos.y, Back + (i + 0.5f) * Span / n)), R = t.GetComponent<MeshRenderer>(), Beat = i * 1.7f });
            }
        }

        void ShineDown()
        {
            foreach (Shaft s in shafts)
            {
                // Nothing hides these with distance, so they come up out of the dark by themselves and go again before they reach you.
                float z = s.It.Pos.z, k = Mathf.SmoothStep(0f, 1f, (118f - z) / 60f) * Mathf.SmoothStep(0f, 1f, (z + 6f) / 30f);
                s.R.enabled = k > 0.003f;
                if (s.R.enabled) Look.Fade(s.R, light, Color.black, k * 0.98f * (0.75f + 0.25f * Mathf.Sin(Clock * 0.9f + s.Beat)));
            }
        }

        readonly List<Item> sparks = new List<Item>();

        /// <summary>Lit specks on the current, turning slowly about the way.</summary>
        void Sparks()
        {
            var s = new Sculpt();
            for (int i = 0; i < 22; i++) s.Lump(Around(AnyAngle, Random.Range(Keep + 0.4f, 34f), Random.Range(-14f, 14f)), Vector3.one * Random.Range(0.06f, 0.16f), Quaternion.identity, 0f, 4, 2);
            Mesh m = s.Done("sparks");
            for (int i = 0; i < 8; i++) sparks.Add(Lay("Sparks", m, tip, new Vector3(0f, 0f, Back + (i + 0.5f) * Span / 8f), Quaternion.identity, Vector3.one));
        }

        // ---------------------------------------------------------------- the jaws ahead

        Transform shell, lid;
        Material throat;

        void Shell()
        {
            shell = Node("Shell Jaws", Vector3.zero);
            Material outside = Paint(t => Color.Lerp(t.Fog, Shift(t.Rock, 0.04f, 0.8f, 1.2f), 0.7f) * 3f, 1f), inside = Paint(t => Color.Lerp(Color.Lerp(t.Fog, Color.white, 0.5f), t.Accent, 0.3f) * 3f, 1f), tooth = Paint(t => Color.Lerp(Color.Lerp(t.Fog, new Color(0.62f, 0.55f, 0.42f), 0.55f), t.Rock, 0.3f) * 1.7f, 1f);
            Mesh skin = Valve(0.7f, false), lining = Valve(0f, false), lip = Valve(0f, true);
            lid = new GameObject("Lid").transform;
            lid.SetParent(shell, false);
            Transform bowl = new GameObject("Bowl").transform;
            bowl.SetParent(shell, false);
            bowl.localRotation = Quaternion.Euler(-98f, 0f, 0f);
            bowl.localScale = new Vector3(1f, 0.8f, -1f);
            Material lure = Shine(t => t.Accent * 1.6f), dark = Paint(t => Color.Lerp(t.Fog, t.Background, 0.6f), 1f);
            throat = Look.Halo(Color.white, 1f);
            // Drawn after the veil. Set on the materials themselves: SkyDome.Landmark would take copies, which miss later palettes.
            int far = SkyDome.Landmark(throat).renderQueue;
            foreach (Material m in new[] { outside, inside, tooth, lure, dark, throat }) m.renderQueue = far;
            foreach (Transform t in new[] { lid, bowl })
            {
                Part(t, "Skin", skin, outside, Vector3.zero, Vector3.zero, Vector3.one);
                Part(t, "Lining", lining, inside, Vector3.zero, Vector3.zero, Vector3.one);
                Part(t, "Teeth", lip, tooth, Vector3.zero, Vector3.zero, Vector3.one);
            }
            // The throat between the valves: a dark swell with a few lights in it, uneven, to draw things in.
            Part(shell, "Throat", MeshKit.Ico(1f, 2, 0.18f, 4), dark, new Vector3(0f, 1f, -6f), Vector3.zero, new Vector3(13f, 7f, 5f));
            for (int i = 0; i < 7; i++) Part(shell, "Lure", MeshKit.Ico(1f, 1), lure, new Vector3(-9f + i * 3f + (i * 7 % 3 - 1) * 0.8f, 1.5f + i * 5 % 4 * 1.1f, -11.5f), Vector3.zero, Vector3.one * (0.4f + i * 3 % 4 * 0.16f));
            Part(shell, "Throat Glow", Look.HaloCard, throat, new Vector3(0f, 2f, -14f), Vector3.zero, new Vector3(34f, 18f, 1f));
        }

        /// <summary>One valve standing on its hinge, hollow toward you, its ribs fanned; or the fangs along its lip, curving inward.</summary>
        static Mesh Valve(float behind, bool lip)
        {
            const int fan = 88, rows = 10, ribs = 11;
            var s = new Sculpt();
            Vector3 P(int i, float r)
            {
                float u = i / (float)fan * 2f - 1f, a = u * 1.45f, rib = Mathf.Abs(Mathf.Cos(u * ribs * Mathf.PI * 0.5f));
                float reach = 31f * r * (1f - 0.14f * u * u) * (1f + 0.055f * rib * r);
                return new Vector3(Mathf.Sin(a) * reach * 1.12f, Mathf.Cos(a) * reach, 7.5f * Mathf.Sin(Mathf.Min(1f, r * 1.02f) * Mathf.PI * 0.86f) * (1f - 0.5f * u * u) + rib * 1.5f * r + behind);
            }
            for (int i = 0; i < fan; i++)
            {
                if (lip)
                {
                    if (i % 4 != 2 || i % 28 == 10) continue;
                    Vector3 root = P(i, 0.97f), inward = new Vector3(-root.x, -root.y, 0f).normalized;
                    float tall = 3f + 10f * Mathf.Pow(Mathf.Abs(Mathf.Sin(i * 2.3f)), 1.6f), lean = 3f * Mathf.Sin(i * 1.1f);
                    s.Tube(new[] { root, root + inward * tall * 0.15f + Vector3.back * tall * 0.55f, root + inward * tall * 0.55f + Vector3.back * tall + Vector3.right * lean }, new[] { 1f, 0.62f, 0f }, 5);
                    continue;
                }
                for (int k = 0; k < rows; k++)
                {
                    float r0 = Mathf.Max(0.02f, k / (float)rows), r1 = (k + 1f) / rows;
                    s.Sheet(P(i, r0), P(i + 1, r0), P(i + 1, r1), P(i, r1));
                }
            }
            return s.Done("valve");
        }

        protected override void Live(float dt, float speed)
        {
            Hide();
            SwayKelp();
            Swim();
            shoal.RecalculateNormals();
            ShineDown();
            for (int i = 0; i < sparks.Count; i++) Rest(sparks[i], Quaternion.Euler(0f, 0f, Clock * (i % 2 == 0 ? 7f : -5f) + i * 47f));

            // The ray comes from behind, over your head, and takes its time. It is well into the haze before it starts again.
            rayAt += dt * 14f;
            if (rayAt > RayTo) rayAt = RayFrom - RayRest * 14f;
            bool here = rayAt > RayFrom;
            if (ray.gameObject.activeSelf != here) ray.gameObject.SetActive(here);
            if (here)
            {
                Beat();
                back.RecalculateNormals();
                belly.RecalculateNormals();
                Vector2 turn = Rail.TurnAhead(rayAt);
                ray.localPosition = Rail.Bend(rayAt) + new Vector3(5f * Mathf.Sin(rayAt * 0.03f), 25f + 1.2f * Mathf.Sin(Clock * 1.25f + 2.6f), rayAt);
                ray.localRotation = Heading(rayAt) * Quaternion.Euler(0f, 0f, Mathf.Clamp(-turn.x * 8f, -14f, 14f));
                tail.localRotation = Quaternion.Euler(4f * Mathf.Sin(Clock * 1.25f - 1.5f), 9f * Mathf.Sin(Clock * 0.8f), 0f);
            }

            Horizon(shell, 122f);
            shell.localPosition += new Vector3(0f, 4f, 0f);
            lid.localRotation = Quaternion.Euler(6f + 7f * Mathf.Sin(Clock * 0.5f), 0f, 0f);
        }
    }
}
