using System;
using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// A place made for one stage alone (RSG-T253), where other stages keep the scenery they share. It registers itself with
    /// Biomes.Own and is nothing but its districts. What the stage's scenery is called stays the same, so its walls, its
    /// waves and its stars do too.
    /// </summary>
    public abstract class StagePlace : Winding
    {
        District[] run;
        readonly List<Veil> veils = new List<Veil>();
        readonly List<(MeshRenderer R, Color C, float Late, float Pace, District Of)> lights = new List<(MeshRenderer, Color, float, float, District)>();

        protected abstract District[] Stretch();

        protected sealed override void Raise() => run = Settle(Stretch());
        protected sealed override void Dress(Theme t) { Take(run, t); base.Dress(t); }

        protected sealed override void Live(float dt, float speed)
        {
            foreach (Veil v in veils) v.Show(Marked == v.Of, Sight(v.Of));
            foreach (var l in lights)
            {
                // A beacon comes and goes by the clock; a welder's arc (no pace) stutters and stops.
                float on = l.Pace > 0f ? Mathf.Pow(0.5f + 0.5f * Mathf.Sin((Clock * l.Pace + l.Late) * Tunnel.TwoPi), 6f) * 0.9f + 0.1f
                    : Mathf.PerlinNoise(Clock * 0.5f, l.Late * 31f) < 0.42f ? 0f : 0.35f + 0.65f * Mathf.PerlinNoise(Clock * 23f, l.Late * 17f);
                Look.Fade(l.R, l.C * on, Color.black, 0.999f);
            }
            Moving(dt);
        }
        protected virtual void Moving(float dt) { }

        private protected Veil Before(Transform landmark) { var v = new Veil(Making, landmark); veils.Add(v); return v; }

        static Material soft;

        /// <summary>A small lamp with its glow: pace is how often it shines in a second, or 0 for a welder's arc.</summary>
        protected void Light(Transform on, Vector3 at, float size, Color c, float late, float pace)
        {
            lights.Add((Part(on, "Lamp", MeshKit.Octa(0.5f, 0.5f, 0.5f), Look.Glow(Color.white, 1f), at, Vector3.zero, Vector3.one * size).GetComponent<MeshRenderer>(), c * 2f, late, pace, Making));
            lights.Add((Part(on, "Glow", Look.HaloCard, soft != null ? soft : soft = Look.Halo(Color.white, 1f), at + Vector3.back * size, Vector3.zero, Vector3.one * size * (pace > 0f ? 7f : 13f)).GetComponent<MeshRenderer>(), c * 0.5f, late, pace, Making));
        }

        // ---------------------------------------------------------------- modelling

        protected static Transform Put(Transform on, string name, Material m, Action<Sculpt> make)
        {
            var s = new Sculpt();
            make(s);
            return Part(on, name, s.Done(name), m, Vector3.zero, Vector3.zero, Vector3.one);
        }

        /// <summary>An open girder of four chords from a to b, braced on all its sides.</summary>
        protected static void Lattice(Sculpt s, Vector3 a, Vector3 b, float wide, float high, float thick, int bays)
        {
            Vector3 d = (b - a).normalized, side = Vector3.Cross(Mathf.Abs(d.y) > 0.9f ? Vector3.forward : Vector3.up, d).normalized, up = Vector3.Cross(d, side);
            Vector3 P(int c, float u) => Vector3.Lerp(a, b, u) + side * ((c == 0 || c == 3 ? -0.5f : 0.5f) * wide) + up * ((c < 2 ? -0.5f : 0.5f) * high);
            for (int c = 0; c < 4; c++)
            {
                s.Beam(P(c, 0f), P(c, 1f), thick);
                for (int i = 0; i < bays; i++)
                {
                    int to = (c + 1) % 4;
                    float u0 = i / (float)bays, u1 = (i + 1f) / bays;
                    s.Beam(P(i % 2 == 0 ? c : to, u0), P(i % 2 == 0 ? to : c, u1), thick * 0.5f);
                }
            }
            for (int e = 0; e < 2; e++) for (int c = 0; c < 4; c++) s.Beam(P(c, e), P((c + 1) % 4, e), thick);
        }

        /// <summary>A cable from a to b that hangs by dip in the middle.</summary>
        protected static void Cable(Sculpt s, Vector3 a, Vector3 b, float dip, float thick, int bits = 8)
        {
            Vector3 At(float u) => Vector3.Lerp(a, b, u) + Vector3.down * (dip * 4f * u * (1f - u));
            for (int i = 0; i < bits; i++) s.Beam(At(i / (float)bits), At((i + 1.04f) / bits), thick);
        }

        /// <summary>A ship's chain: links turned a quarter about, one to the next.</summary>
        protected static void Chain(Sculpt s, Vector3 a, Vector3 b, float dip, float link)
        {
            int n = Mathf.Max(2, Mathf.RoundToInt(Vector3.Distance(a, b) / (link * 1.45f)));
            Vector3 At(float u) => Vector3.Lerp(a, b, u) + Vector3.down * (dip * 4f * u * (1f - u));
            for (int i = 0; i < n; i++)
            {
                Vector3 p = At(i / (float)n), q = At((i + 1f) / n), d = (q - p).normalized;
                Quaternion turn = Quaternion.LookRotation(d, Mathf.Abs(d.y) > 0.9f ? Vector3.right : Vector3.up) * Quaternion.Euler(0f, 0f, i % 2 * 90f);
                Vector3 x = turn * Vector3.right * (link * 0.34f), m = (p + q) * 0.5f, z = d * (link * 0.95f);
                float thick = link * 0.27f;
                for (int k = -1; k <= 1; k += 2)
                {
                    s.Beam(m + x * k - z * 0.7f, m + x * k + z * 0.7f, thick);
                    s.Beam(m + x * k + z * 0.7f, m + z, thick).Beam(m + x * k - z * 0.7f, m - z, thick);
                }
                s.Beam(m - x, m + x, thick * 0.7f);       // the stud across
            }
        }

        static float Lie(Vector3 p, float at) => (Mathf.PerlinNoise(p.x + at, p.y + at * 1.7f) + Mathf.PerlinNoise(p.y + at * 2.3f, p.z + at) + Mathf.PerlinNoise(p.z + at * 0.6f, p.x + at * 3.1f)) / 1.5f - 1f;

        /// <summary>
        /// A rock of the sky, no part of it more than 1 from its middle: lumps on lumps, faces it was broken along, and the bowls
        /// of old strikes. fine 2 for small ones, 4 for one that fills the view.
        /// </summary>
        protected static Mesh Crag(int seed, int fine, int faces = 5, int bowls = 5) => MeshKit.Keep($"crag{seed}/{fine}/{faces}/{bowls}", () =>
        {
            Mesh from = MeshKit.Ico(1f, fine);
            Vector3[] v = from.vertices;
            Vector3 Way(int k) { float y = Hash(k, seed + 31) * 2f - 1f, a = Hash(k, seed + 47) * Tunnel.TwoPi, r = Mathf.Sqrt(1f - y * y); return new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r); }
            float most = 0f;
            for (int i = 0; i < v.Length; i++)
            {
                Vector3 d = v[i].normalized;
                float r = 1f + 0.34f * Lie(d * 1.1f, 20f + seed * 3.7f) + 0.14f * Lie(d * 2.9f, 50f + seed) + (fine > 2 ? 0.05f * Lie(d * 7.3f, 90f + seed) : 0f);
                for (int k = 0; k < bowls; k++)
                {
                    float wide = 0.22f + 0.3f * Hash(k, seed + 61), u = Vector3.Angle(d, Way(k + 40)) * Mathf.Deg2Rad / wide;
                    if (u < 1.35f) r += wide * (u < 1f ? -0.3f * (1f - u * u) + 0.07f * u * u * u : 0.07f * (1.35f - u) / 0.35f);
                }
                for (int k = 0; k < faces; k++)
                {
                    float q = Vector3.Dot(d, Way(k)) * r, flat = 0.6f + 0.25f * Hash(k, seed + 83);
                    if (q > flat) r *= Mathf.Lerp(1f, flat / q, 0.88f);
                }
                v[i] = d * r;
                most = Mathf.Max(most, r);
            }
            for (int i = 0; i < v.Length; i++) v[i] /= most;
            var m = new Mesh { name = "crag", vertices = v, triangles = from.triangles };
            m.RecalculateNormals();
            if (fine > 2) Modelling.Smooth(m);
            m.RecalculateBounds();
            return m;
        });

        /// <summary>A rock split in two along the plane across x: the half on the far side of it, and the broken face, which looks along -x.</summary>
        protected static void Split(int seed, int fine, out Mesh shell, out Mesh face)
        {
            Mesh from = Crag(seed, fine, 4, 3);
            Vector3[] v = from.vertices;
            int[] t = from.triangles;
            MeshKit a = new MeshKit(), b = new MeshKit();
            Vector3 Cut(Vector3 p) { if (p.x > 0f) return p; p.x = 0.09f * Lie(new Vector3(0f, p.y, p.z) * 4f, 70f + seed); return p; }
            for (int i = 0; i < t.Length; i += 3)
            {
                Vector3 p = v[t[i]], q = v[t[i + 1]], r = v[t[i + 2]];
                bool gone = p.x <= 0f && q.x <= 0f && r.x <= 0f;
                p = Cut(p); q = Cut(q); r = Cut(r);
                if (gone) b.Tri(p, q, r, Vector3.left); else a.TriFrom(p, q, r, new Vector3(0.25f, 0f, 0f));
            }
            shell = a.Build("half rock");
            face = b.Build("broken face");
        }

        /// <summary>-1 to 1, smooth round the clock and along: how far a rough hole's wall stands out or in.</summary>
        protected static float Uneven(float a, float along) => Mathf.PerlinNoise(5f + Mathf.Cos(a) * 1.8f + along, 5f + Mathf.Sin(a) * 1.8f + along * 0.7f) * 2f - 1f;

        /// <summary>Stand a node out from the rail's middle at an angle, z along it, turning with the bend.</summary>
        protected Item Stand(Transform t, float x, float y, float z) => Aim(Stream(t, new Vector3(x, y, z)));

        protected Item Tumble(string name, Mesh mesh, Material m, Vector3 at, Vector3 size, int seed, float spin) =>
            Stream(name, mesh, m, at, new Vector3(Hash(seed, 1), Hash(seed, 2), Hash(seed, 3)) * 360f, size, (new Vector3(Hash(seed, 4), Hash(seed, 5), Hash(seed, 6)) * 2f - Vector3.one) * spin);
    }
}
