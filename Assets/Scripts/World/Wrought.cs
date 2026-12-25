using System;
using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// What the places of RSG-T279 share on top of the Cordon's own works: cladding laid in courses round a gate, windings and hoops
    /// round the lane, the owned ships at their moorings, small ships by the hundred, and a planet's round side for a landmark.
    /// </summary>
    public abstract class Wrought : CordonWorks
    {
        /// <summary>Turns a lathe's axis along the lane.</summary>
        protected static readonly Quaternion Onward = Quaternion.Euler(90f, 0f, 0f);

        /// <summary>
        /// Plate laid in courses over the near face of a gate, broken joints, all round a hole: hole gives how far the opening runs at
        /// an angle. The first sculpt takes nearly all of it and the second a plate here and there.
        /// </summary>
        protected static void Cladding(Sculpt most, Sculpt some, Func<float, float> hole, float wide, float up, float down, float z, float cell, float tall, int salt, float relief = 0.7f)
        {
            int across = Mathf.CeilToInt(2f * wide / cell), high = Mathf.CeilToInt((up + down) / tall);
            for (int k = 0; k < high; k++)
                for (int i = 0; i <= across; i++)
                {
                    var c = new Vector2(-wide + (i + 0.5f * (k % 2)) * cell, -down + (k + 0.5f) * tall);
                    var near = new Vector2(Mathf.Max(0f, Mathf.Abs(c.x) - cell * 0.5f), Mathf.Max(0f, Mathf.Abs(c.y) - tall * 0.5f));
                    if (near.magnitude < hole(Mathf.Atan2(c.y, c.x)) + 0.4f) continue;
                    Slab(Hash(i + 57 * k, salt) > 0.9f ? some : most, new Vector3(c.x, c.y, z - relief * Hash(i + 57 * k, salt + 1)), new Vector3(cell - 0.26f, tall - 0.26f, 2f), 0.3f);
                }
        }

        /// <summary>A stout bar bent round the lane from one angle to another.</summary>
        protected static void Round(Sculpt s, float r, float z, float thick, float from = 0f, float to = Tunnel.TwoPi, int parts = 40, int sides = 7, float flat = 1f)
        {
            var p = new Vector3[parts + 1];
            var w = new float[parts + 1];
            for (int i = 0; i <= parts; i++) { p[i] = Around(Mathf.Lerp(from, to, i / (float)parts), r, z); w[i] = thick; }
            s.Tube(p, w, sides, flat);
        }

        readonly HashSet<Transform> stood = new HashSet<Transform>();

        /// <summary>A model by its kind, in any order: the kind itself the first time it is asked for, and a copy of it after that.</summary>
        protected Transform Again(Transform[] kinds, int which)
        {
            Transform kind = kinds[which % kinds.Length];
            if (stood.Add(kind)) return kind;
            Transform t = Instantiate(kind.gameObject).transform;
            t.name = kind.name;
            return t;
        }

        /// <summary>
        /// An owned hull lying along the lane at an angle round it, gap clear of it whatever its beam. Its place on the node is the
        /// middle, so what holds it can be built onto the node first. turn 0 has it going our way.
        /// </summary>
        protected Item Moored(Transform node, string family, int pick, Livery livery, float length, float glow, float angle, float gap, float z, float turn, float mul = 1f)
        {
            Transform hull = Fleet.Make(node, family, pick, livery, length, glow);
            var half = new Vector3(length * 0.2f, length * 0.12f, length * 0.5f);
            if (hull != null)
            {
                hull.localRotation = Quaternion.Euler(0f, turn, 0f);
                half = Vector3.zero;
                foreach (MeshFilter f in hull.GetComponentsInChildren<MeshFilter>())
                {
                    Bounds b = f.sharedMesh.bounds;
                    for (int i = 0; i < 8; i++)
                    {
                        Vector3 c = node.InverseTransformPoint(f.transform.TransformPoint(b.center + Vector3.Scale(b.extents, new Vector3((i & 1) * 2 - 1, (i >> 1 & 1) * 2 - 1, (i >> 2) * 2 - 1))));
                        half = Vector3.Max(half, new Vector3(Mathf.Abs(c.x), Mathf.Abs(c.y), Mathf.Abs(c.z)));
                    }
                }
            }
            // Square to the way, so its near corner is what counts, and the rail swings in toward a long one.
            float reach = Mathf.Abs(Mathf.Cos(angle)) * half.x + Mathf.Abs(Mathf.Sin(angle)) * half.y;
            Item it = Aim(Stream(node, Around(angle, Mathf.Max(gap, 13.6f + 0.008f * half.z * half.z) + reach, Back + Mathf.Repeat(z, Span))));
            it.Mul = mul;
            return it;
        }

        /// <summary>A small ship for a crowd, its bow along q's z: a raked hull, a stepped bridge aft, holds or tanks or a boom.</summary>
        protected static void Hulk(Sculpt hull, Sculpt dark, Vector3 at, Quaternion q, float size, int seed)
        {
            Vector3 P(float x, float y, float z) => at + q * new Vector3(x, y, z) * size;
            float fat = 0.11f + 0.05f * Hash(seed, 2791);
            hull.Tube(new[] { P(0f, 0f, -0.5f), P(0f, 0f, -0.42f), P(0f, 0f, 0.26f), P(0f, 0.015f, 0.42f), P(0f, 0.035f, 0.5f) }, new[] { fat * 0.7f * size, fat * size, fat * size, fat * 0.62f * size, 0f }, 8, 0.72f);
            float aft = Hash(seed, 2792) > 0.6f ? 0.02f : -0.32f;
            hull.Box(P(0f, 0.11f, aft), new Vector3(0.15f, 0.09f, 0.2f) * size, q).Box(P(0f, 0.17f, aft - 0.02f), new Vector3(0.1f, 0.06f, 0.11f) * size, q);
            int kind = (int)(Hash(seed, 2793) * 2.99f);
            for (int i = 0; i < 3; i++)
            {
                Vector3 c = P(0f, 0.085f, 0.26f - 0.16f * i);
                if (kind == 0) dark.Box(c, new Vector3(0.17f, 0.06f, 0.12f) * size, q);
                else if (kind == 1) dark.Lump(c, Vector3.one * 0.075f * size, q, 0f, 7, 4);
            }
            if (kind == 2) dark.Beam(P(0f, 0.08f, 0.2f), P(0f, 0.27f, -0.06f), 0.022f * size).Beam(P(0f, 0.08f, 0.1f), P(0f, 0.24f, 0.12f), 0.03f * size);
            for (int e = -1; e <= 1; e += 2) dark.Tube(new[] { P(e * 0.06f, 0f, -0.42f), P(e * 0.06f, 0f, -0.56f) }, new[] { 0.045f * size, 0.055f * size }, 6);
        }

        /// <summary>The side of a planet that faces us, smooth, shaded by tone(place on it, 1 across; which way it faces).</summary>
        protected static void Planet(Transform on, string name, Vector3 at, float r, float flat, Material ramp, Func<Vector3, float> tone)
        {
            const int across = 56, up = 40;
            Mesh m = Modelling.Sheet(name, across, up, (i, j) =>
            {
                float a = Mathf.PI * i / across, b = Mathf.PI * (j / (float)up - 0.5f);
                return new Vector3(-Mathf.Cos(a) * Mathf.Cos(b), Mathf.Sin(b), -Mathf.Sin(a) * Mathf.Cos(b) * flat) * r;
            }, Vector3.back);
            Transform t = Joint(on, at);
            Modelling.Shade(t, m, ramp, (v, n) => tone(new Vector3(v.x, v.y, v.z / flat) / r));
        }

        /// <summary>Lights in the lane's own colours that come and go: a riding light, a lamp about to fail.</summary>
        protected sealed class Riding { public MeshRenderer R; public Color C; public float Late, Pace; }
        readonly List<Riding> riding = new List<Riding>();
        static Material halo;

        /// <summary>A lamp's soft light. pace is how often a second it shines, or 0 for one that burns steadily.</summary>
        protected MeshRenderer Lantern(Transform on, Vector3 at, float size, Color c, float late, float pace)
        {
            // One that burns steadily has its colour in its material, so that a copy of what it hangs on is lit too.
            if (pace <= 0f) return Lit(on, at, size, size, c, 1f);
            if (halo == null) halo = Look.Halo(Color.white, 1f);
            MeshRenderer r = Part(on, "Light", Look.HaloCard, halo, at, Vector3.zero, new Vector3(size, size, 1f)).GetComponent<MeshRenderer>();
            riding.Add(new Riding { R = r, C = c, Late = late, Pace = pace });
            Look.Fade(r, c, Color.black, 0.999f);
            return r;
        }

        protected sealed override void Live(float dt, float speed)
        {
            foreach (Riding l in riding)
            {
                if (!l.R.gameObject.activeInHierarchy) continue;
                float on = 0.12f + 0.88f * Mathf.Pow(0.5f + 0.5f * Mathf.Sin((Clock * l.Pace + l.Late) * Tunnel.TwoPi), 5f);
                Look.Fade(l.R, l.C * on, Color.black, 0.999f);
            }
            Going(dt);
        }
        protected virtual void Going(float dt) { }
    }
}
