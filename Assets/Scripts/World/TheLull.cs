using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Stage 40, The Lull (RSG-T284): the middle of the Dreaming, where nothing stirs. The Still is dust settled so flat that it gives back
    /// everything standing over it, and the lane goes through an arch and its likeness. The Listeners are the ships that came this far and stopped, and every dish on every one of them comes round to
    /// follow you. The Middle is the hollow all the voices are in, its walls standing in rings like sand on a struck plate; it is dark and has no
    /// colour, so that the Mimic's lamps are the only ones, blue or gold.
    /// </summary>
    public sealed class TheLull : DreamPlace
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() => Biomes.Own<TheLull>(40);

        protected override int PartOf(int stage) => 0;
        protected override Variant[] Variants() => new[]
        {
            new Variant
            {
                Name = "The Still", Rows = Still, Air = StillAir, Moves = Listen,
                Look = t => { t.Rock = new Color(0.5f, 0.44f, 0.56f); t.Accent = new Color(1f, 0.89f, 0.74f); t.Fog = new Color(0.255f, 0.205f, 0.29f); t.Background = new Color(0.12f, 0.092f, 0.16f); t.FogStart = 42f; t.FogEnd = 188f; }
            },
            new Variant
            {
                Name = "The Listeners", Rows = Listeners, Air = ListenersAir, Moves = Listen, Gate = StillDoor,
                Look = t => { t.Rock = new Color(0.38f, 0.42f, 0.44f); t.Accent = new Color(0.85f, 0.94f, 0.86f); t.Fog = new Color(0.1f, 0.13f, 0.142f); t.Background = new Color(0.036f, 0.05f, 0.06f); t.FogStart = 36f; t.FogEnd = 178f; }
            },
            new Variant
            {
                Name = "The Middle", Rows = Middle, Air = MiddleAir, Moves = Listen, Gate = Horn,
                Look = t => { t.Rock = new Color(0.33f, 0.3f, 0.36f); t.Accent = new Color(0.74f, 0.68f, 0.78f); t.Fog = new Color(0.074f, 0.064f, 0.084f); t.Background = new Color(0.026f, 0.022f, 0.031f); t.FogStart = 34f; t.FogEnd = 172f; }
            }
        };

        Material shade, body, crown, twin, hull, plate, iron, dish, dead, lamp, smooth, groove;

        protected override void Mix()
        {
            shade = Vapour(t => Color.Lerp(t.Rock * 0.42f, t.Fog, 0.5f), 0.2f);
            body = Vapour(t => Color.Lerp(t.Rock * 0.62f, t.Fog, 0.3f), 0.17f);
            crown = Vapour(t => Color.Lerp(t.Rock * 0.86f, t.Accent, 0.1f) * 0.84f, 0.15f);
            // What stands in the still dust upside down: the same, seen through it.
            twin = Vapour(t => Color.Lerp(t.Rock * 0.55f, t.Fog, 0.62f) * 0.9f, 0.24f);
            hull = Solid(t => Color.Lerp(t.Rock, new Color(0.3f, 0.32f, 0.32f), 0.5f) * 0.48f, 0.07f, Surface.Plate, 16f);
            hull.SetFloat("_Relief", 0.4f);
            plate = Solid(t => Color.Lerp(t.Rock, new Color(0.52f, 0.52f, 0.5f), 0.5f) * 0.5f, 0.08f);
            iron = Solid(t => t.Rock * 0.32f, 0.06f);
            dish = Solid(t => Color.Lerp(t.Rock, new Color(0.66f, 0.66f, 0.62f), 0.55f) * 0.54f, 0.1f);
            dish.SetFloat("_Smoothness", 0.55f);
            dead = Solid(t => t.Rock * 0.16f, 0.04f);
            lamp = Shine(t => t.Accent * 0.95f);
            smooth = Vapour(t => Color.Lerp(t.Rock * 0.62f, t.Fog, 0.3f), 0.13f);
            groove = Vapour(t => Color.Lerp(t.Rock * 0.3f, t.Fog, 0.4f), 0.13f);
        }

        // ---------------------------------------------------------------- what moves

        sealed class Ear { public Transform T; public Item On; public float Slow; }
        readonly List<Ear> ears = new List<Ear>();
        readonly List<KeyValuePair<Item, GameObject>> left = new List<KeyValuePair<Item, GameObject>>();
        RelayMirage relay;
        float look;

        void Listen(float dt, float speed)
        {
            Vector3 you = Vector3.zero;
            if (Game.I != null && Game.I.Player != null) { float a = Game.I.Player.Angle; you = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * 8f; }
            foreach (Ear e in ears)
            {
                if (!e.T.gameObject.activeInHierarchy) continue;
                Vector3 way = you - (e.On.Pos + e.On.T.localRotation * Offset(e.T, e.On.T));
                Quaternion to = Quaternion.Inverse(e.T.parent.rotation) * Quaternion.LookRotation(way);
                e.T.localRotation = Quaternion.RotateTowards(e.T.localRotation, to, e.Slow * dt);
            }
            // Outer Relay goes by on the left when it shows itself; nothing of this place comes in on that side until it has gone.
            look -= dt;
            if (look <= 0f) { look = 0.5f; relay = Object.FindFirstObjectByType<RelayMirage>(); }
            bool there = relay != null;
            foreach (var s in left)
            {
                if (s.Key.Pos.z < 160f) continue;
                if (s.Value.activeSelf == there) s.Value.SetActive(!there);
            }
        }
        static Vector3 Offset(Transform t, Transform on) => on.InverseTransformPoint(t.position);

        // ---------------------------------------------------------------- the still

        const float Level = -13.6f;

        async void Still()
        {
            // There is no surface to see, only everything over it modelled again underneath.
            Made[] spires = new Made[5], below = new Made[5];
            await Slices.Breath;
            for (int i = 0; i < 5; i++) { spires[i] = Spires(i); below[i] = Under(spires[i]); }
            // The Double Arch: half of it stands and half is its likeness, and between them they close a ring that the lane goes through.
            Made arch = Arch(1f, Cloud(shade, body, crown)), likeness = Arch(-1f, Painted(0f, t => Color.Lerp(t.Background, t.Fog, 0.75f), t => Color.Lerp(t.Fog, t.Rock, 0.36f), t => Color.Lerp(t.Fog, t.Accent, 0.4f)));
            const float each = Span * 0.5f;
            for (int i = 0; i < 2; i++)
            {
                await Slices.Breath;
                Item it = Stand(new Made { Name = "The Double Arch" }, new Vector3(0f, 0f, (i + 0.5f) * each));
                Transform t = Joint(it.T, new Vector3(0f, Level, 0f));
                t.localRotation = Quaternion.Euler(0f, i == 0 ? 12f : 192f, 0f);
                Raised(arch, t);
                Raised(likeness, t);
                left.Add(new KeyValuePair<Item, GameObject>(it, t.gameObject));
            }
            for (int i = 0; i < 22; i++)
            {
                await Slices.Breath;
                if (Mathf.Abs(Mathf.Repeat((i + 0.5f) * Span / 22f, each) - each * 0.5f) < 12f) continue;
                float s = i % 2 * 2f - 1f, far = i % 3 == 2 ? 40f + 34f * Hash(i, 1) : 23.5f + 10f * Hash(i, 2);
                int k = (i * 2 + i / 5) % 5;
                Item it = Stand(new Made { Name = "Spires" }, new Vector3(0f, 0f, (i + 0.5f) * Span / 22f));
                Transform t = Joint(it.T, new Vector3(s * far, Level, 0f));
                t.localScale = Vector3.one * (i % 3 == 2 ? 1.5f + 0.8f * Hash(i, 3) : 0.7f + 0.45f * Hash(i, 3));
                // Its double must stand true beneath it, so it is turned about its height and no other way.
                t.localRotation = Quaternion.Euler(0f, 360f * Hash(i, 4), 0f);
                Raised(spires[k], t);
                Raised(below[k], t);
                if (s < 0f) left.Add(new KeyValuePair<Item, GameObject>(it, t.gameObject));
            }
            // Rings lying on it, very wide, from something that touched it once.
            var c = new Cast();
            await Slices.Breath;
            for (int k = 0; k < 4; k++) { float r = 4f + 3.4f * k; c[twin].Lathe(new[] { new Vector2(r, 0f), new Vector2(r + 0.34f, 0.1f), new Vector2(r + 0.68f, 0f) }, 44, Vector3.zero, Quaternion.identity); }
            await Slices.Breath;
            Made rings = c.Done("still rings", twin);
            await Slices.Breath;
            for (int i = 0; i < 7; i++) Stand(rings, new Vector3(-26f + 52f * Hash(i, 5), Level + 0.05f, (i + 0.3f) * Span / 7f));
        }

        /// <summary>Spires of dust that has settled grain on grain, foot at y 0: each waisted and capped, standing in twos and threes.</summary>
        Made Spires(int kind)
        {
            var c = new Cast();
            int n = 2 + kind % 3;
            for (int k = 0; k < n; k++)
            {
                float tall = (k == 0 ? 15f : 6f) + 8f * Hash(k, kind + 10), a = k * 2.2f + kind, r = 1.3f + 0.9f * Hash(k, kind + 11);
                Vector3 at = k == 0 ? Vector3.zero : new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * (2.6f + 1.1f * k);
                var line = new Vector2[27];
                for (int i = 0; i < 27; i++)
                {
                    float u = i / 26f;
                    line[i] = new Vector2(i == 26 ? 0f : r * (0.5f + 1.7f * Mathf.Pow(1f - u, 7f) + 0.36f * Mathf.Exp(-(u - 0.9f) * (u - 0.9f) / 0.004f) + 0.1f * Mathf.Sin(u * 38f + kind) + 0.05f * Mathf.Sin(u * 97f)), tall * u);
                }
                c[k == 0 ? crown : body].Lathe(line, 16, at, Quaternion.identity);
                c[body].Lump(at, new Vector3(r * 3f, 0.7f, r * 2.7f), Quaternion.identity, 0.03f, 18, 7);
            }
            Made m = c.Done("still spires", crown, body);
            foreach (var p in m.Parts)
            {
                Vector3[] v = p.Value.vertices;
                for (int i = 0; i < v.Length; i++) if (v[i].y < 0f) v[i].y = 0f;
                p.Value.vertices = v;
            }
            return m;
        }

        /// <summary>The same things upside down below y 0, all of one stuff.</summary>
        Made Under(Made of)
        {
            var m = new Made { Name = "in the still" };
            foreach (var p in of.Parts) { Mesh u = Mirrored(p.Value, -0.02f); Smooth(0.3f, u); m.Parts.Add(new KeyValuePair<Material, Mesh>(twin, u)); }
            return m;
        }

        async void StillAir()
        {
            for (int i = 0; i < 14; i++)
                Wisp(false, i, new Vector3(-60f + 120f * Hash(i, 12), Level + 2.4f, i * Span / 14f), default, new Vector2(58f, 3.4f), 0.4f, t => Color.Lerp(t.Fog, t.Accent, 0.2f));
            await Slices.Breath;
            for (int i = 0; i < 10; i++)
                Wisp(false, i, new Vector3(-60f + 120f * Hash(i, 13), 32f + 10f * Hash(i, 14), (i + 0.5f) * Span / 10f), default, new Vector2(80f, 9f), 0.26f, t => Color.Lerp(t.Fog, t.Accent, 0.14f));
        }

        /// <summary>An arch of the settled dust, 35 to its crown, bedded like stone and thickest at the feet; up is -1 for what lies under it.</summary>
        static Made Arch(float up, Material mat)
        {
            Mesh m = Modelling.Sheet("double arch", 96, 24, (i, j) =>
            {
                float a = Mathf.PI * i / 96f, b = j % 24 * Tunnel.TwoPi / 24f, thick = 3.7f + 4.6f * Mathf.Pow(Mathf.Abs(Mathf.Cos(a)), 3f) + Mathf.Sin(a * 9f) * Mathf.Sin(a * 4f), beds = 1f + 0.06f * Mathf.Sin(a * 41f + Mathf.Sin(b));
                Vector3 o = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f), p = o * 35f + (o * Mathf.Cos(b) + Vector3.forward * Mathf.Sin(b) * 0.8f) * thick * beds;
                return new Vector3(p.x, up * p.y, p.z);
            }, Vector3.zero);
            Outward(m, v => { Vector3 mid = new Vector3(v.x, v.y, 0f).normalized * 35f; return v - mid; });
            Vector3 sun = new Vector3(-0.6f, 0.5f, -0.45f).normalized;
            var made = new Made { Name = "double arch" };
            made.Parts.Add(new KeyValuePair<Material, Mesh>(mat, Toned(m, (v, n) => 0.12f + 0.72f * Sun(new Vector3(n.x, n.y * up, n.z), sun))));
            return made;
        }

        /// <summary>Turn round whatever triangles of a closed skin face in, by the way that is out at a place, and find its normals again.</summary>
        static void Outward(Mesh m, System.Func<Vector3, Vector3> way)
        {
            Vector3[] v = m.vertices;
            int[] t = m.triangles;
            for (int i = 0; i < t.Length; i += 3)
            {
                Vector3 a = v[t[i]], b = v[t[i + 1]], c = v[t[i + 2]];
                if (Vector3.Dot(Vector3.Cross(b - a, c - a), way((a + b + c) / 3f)) < 0f) { int was = t[i + 1]; t[i + 1] = t[i + 2]; t[i + 2] = was; }
            }
            m.triangles = t;
            m.RecalculateNormals();
        }

        // ---------------------------------------------------------------- the listeners

        /// <summary>A dish one unit across the half, its mouth to +z: the bowl with its ribs and rim, the horn on three legs, the yoke behind.</summary>
        Made Bowl()
        {
            var c = new Cast();
            Quaternion q = Quaternion.Euler(90f, 0f, 0f);
            c[dish].Lathe(new[] { new Vector2(0.08f, -0.02f), new Vector2(0.4f, 0.05f), new Vector2(0.72f, 0.18f), new Vector2(1f, 0.38f), new Vector2(1.02f, 0.36f), new Vector2(0.74f, 0.13f), new Vector2(0.4f, -0.01f), new Vector2(0.08f, -0.08f) }, 28, Vector3.zero, q);
            for (int k = 0; k < 12; k++)
            {
                Quaternion a = Quaternion.Euler(0f, 0f, 30f * k);
                c[iron].Beam(a * new Vector3(0.1f, 0f, -0.14f), a * new Vector3(0.6f, 0f, 0.02f), 0.05f).Beam(a * new Vector3(0.6f, 0f, 0.02f), a * new Vector3(1f, 0f, 0.33f), 0.04f);
                if (k % 4 == 0) c[iron].Beam(a * new Vector3(0.7f, 0f, 0.16f), new Vector3(0f, 0f, 0.84f), 0.035f);
            }
            c[plate].Tube(new[] { new Vector3(0f, 0f, 0.96f), new Vector3(0f, 0f, 0.86f), new Vector3(0f, 0f, 0.74f) }, new[] { 0.05f, 0.08f, 0.11f }, 10);
            c[plate].Box(new Vector3(0f, 0f, -0.22f), new Vector3(0.36f, 0.3f, 0.3f));
            return c.Done("listening dish", dish);
        }

        /// <summary>Four sorts of ship that stopped here, bow to -z: a survey ship, a freighter, a tug and a long tanker.</summary>
        Made Stopped(int kind)
        {
            var c = new Cast();
            float l = kind == 0 ? 17f : kind == 1 ? 24f : kind == 2 ? 9f : 28f, w = kind == 0 ? 3.4f : kind == 1 ? 5.4f : kind == 2 ? 3.4f : 4.4f;
            Hull(c[hull], c[plate], new[] { new Vector4(-l, w * 0.16f, 0.2f * w, w * 0.9f), new Vector4(-l * 0.8f, w * 0.62f, -0.4f * w, w * 0.8f), new Vector4(-l * 0.35f, w, -0.7f * w, w * 0.72f), new Vector4(l * 0.55f, w, -0.74f * w, w * 0.72f), new Vector4(l * 0.9f, w * 0.78f, -0.5f * w, w * 0.84f), new Vector4(l, w * 0.6f, -0.2f * w, w * 0.86f) });
            float d = w * 0.7f;
            if (kind == 0) { c[plate].Box(new Vector3(0f, d + 1.4f, 2f), new Vector3(4f, 2.8f, 9f)).Box(new Vector3(0f, d + 3.6f, 0f), new Vector3(4.8f, 1.7f, 4f)); c[iron].Beam(new Vector3(0f, d + 4f, 3f), new Vector3(0f, d + 12f, 3.6f), 0.3f); }
            else if (kind == 1) { for (int k = 0; k < 4; k++) for (int e = -1; e <= 1; e += 2) if (Hash(k, e + 20) > 0.25f) c[k % 2 == 0 ? iron : plate].Box(new Vector3(e * 2.5f, d + 1.5f, -14f + 7f * k), new Vector3(4.4f, 3.2f, 6.2f)); c[plate].Box(new Vector3(0f, d + 3f, 17f), new Vector3(8.6f, 6f, 6f)); }
            else if (kind == 2) { c[plate].Box(new Vector3(0f, d + 1.6f, -1f), new Vector3(3.8f, 3.4f, 5f)); c[iron].Tube(new[] { new Vector3(0f, d, 4f), new Vector3(0f, d + 3.4f, 4.6f) }, new[] { 1f, 0.9f }, 12).Box(new Vector3(0f, 0.6f, -l), new Vector3(3f, 2f, 1.4f)); }
            else { for (int k = 0; k < 5; k++) c[hull].Lump(new Vector3(0f, d + 0.6f, -19f + 8.4f * k), new Vector3(3.8f, 3f, 4f), Quaternion.identity, 0f, 18, 10); c[plate].Box(new Vector3(0f, d + 2.6f, 23f), new Vector3(7f, 5.4f, 5f)); }
            for (int e = -1; e <= 1; e += 2)
            {
                c[iron].Tube(new[] { new Vector3(e * w * 0.5f, 0f, l - 1f), new Vector3(e * w * 0.5f, 0f, l + 1.4f) }, new[] { w * 0.26f, w * 0.34f }, 14);
                // Ports along her side, all of them dark but one or two.
                for (int k = 0; k < 11; k++) c[Hash(k, kind * 3 + e + 21) > 0.92f ? lamp : dead].Box(new Vector3(e * w * 0.985f, w * 0.34f, -l * 0.32f + k * l * 0.076f), new Vector3(0.16f, 0.5f, 0.7f));
            }
            return c.Done("stopped ship");
        }

        async void Listeners()
        {
            Billows("Listeners' Dust", Span * 0.5f, 26, 54, 13, 6, 4.6f, 30, (u, v) => Trough(u, 130f, -31f, 28f, 3f), new[] { shade, body, crown }, 0.62f, 1.05f);
            Made bowl = Bowl();
            Made[] ships = { Stopped(0), Stopped(1), Stopped(2), Stopped(3) };
            // Where a dish stands on each of them, and how big it is.
            var seat = new[] { new[] { new Vector4(0f, 15.6f, 3.6f, 3.6f), new Vector4(0f, 4.6f, -8f, 1.7f) }, new[] { new Vector4(0f, 12f, 17f, 3f), new Vector4(3f, 5f, -17f, 1.4f) }, new[] { new Vector4(0f, 7.4f, -1f, 2.2f) }, new[] { new Vector4(0f, 10.6f, 23f, 3.2f), new Vector4(0f, 6f, -24f, 1.6f) } };
            for (int i = 0; i < 18; i++)
            {
                await Slices.Breath;
                int k = (i * 3 + i / 4) % 4;
                float s = i % 2 * 2f - 1f, x = s * (32f + 24f * Hash(i, 22)), y = -17f + 42f * Hash(i, 23);
                Item it = Stand(new Made { Name = "Listener" }, new Vector3(0f, 0f, (i + 0.5f) * Span / 18f));
                Transform t = Joint(it.T, new Vector3(x, y, 0f));
                t.localRotation = Quaternion.Euler(24f * (Hash(i, 24) - 0.5f), 180f * Mathf.Floor(2f * Hash(i, 25)) + 40f * (Hash(i, 26) - 0.5f), 40f * (Hash(i, 27) - 0.5f));
                Raised(ships[k], t);
                foreach (Vector4 at in seat[k])
                {
                    Transform mount = Joint(t, at), ear = Joint(mount, Vector3.zero);
                    ear.localScale = Vector3.one * at.w;
                    ear.localRotation = Quaternion.Euler(0f, 360f * Hash(i, 28), 0f);
                    Raised(bowl, ear);
                    ears.Add(new Ear { T = ear, On = it, Slow = 22f + 12f * Hash(i, 29) });
                }
                if (s < 0f) left.Add(new KeyValuePair<Item, GameObject>(it, t.gameObject));
            }
        }

        async void ListenersAir()
        {
            for (int i = 0; i < 16; i++)
                Wisp(false, i, new Vector3(-54f + 108f * Hash(i, 31), -23f, i * Span / 16f), default, new Vector2(50f, 8f), 0.34f, t => Color.Lerp(t.Fog, t.Rock, 0.36f));
            await Slices.Breath;
            for (int i = 0; i < 12; i++)
                Wisp(false, i, Around(0.4f + 2.4f * Hash(i, 32), 40f, (i + 0.5f) * Span / 12f), new Vector3(0f, 0f, 24f * (Hash(i, 33) - 0.5f)), new Vector2(66f, 18f), 0.22f, t => Color.Lerp(t.Fog, t.Accent, 0.1f));
        }

        // ---------------------------------------------------------------- the middle

        /// <summary>How high the standing wave is at an angle and a place along the lane: still lines where it crosses nothing, heaped between them.</summary>
        static float Wave(float a, float v) => Mathf.Abs(Mathf.Cos(a * 4f) * Mathf.Cos(v * Tunnel.TwoPi * 4f) + 0.8f * Mathf.Cos(a * 6f) * Mathf.Cos(v * Tunnel.TwoPi * 2f)) / 1.8f;

        async void Middle()
        {
            const int rows = 44, around = 72;
            await Slices.Breath;
            Length[] wall = Loft("Struck Wall", Span * 0.5f, rows, r =>
            {
                var p = new Vector2[around + 1];
                for (int k = 0; k <= around; k++)
                {
                    float a = k % around * Tunnel.TwoPi / around, f = 41f + 3f * Mathf.Sin(a * 2f + r * Tunnel.TwoPi / rows) - 7f * Mathf.Pow(1f - Wave(a, r / (float)rows), 3f);
                    p[k] = new Vector2(Mathf.Cos(a) * f, Mathf.Sin(a) * f);
                }
                return p;
            }, new[] { groove, smooth }, (r, e) => Wave((e + 0.5f) * Tunnel.TwoPi / around, (r + 0.5f) / rows) > 0.5f ? 0 : 1, 1f);
            await Slices.Breath;
            Smooth(0.1f, System.Array.ConvertAll(wall, l => l.Mesh));
            // Grains of it that hang where they were shaken to: rings of beads round the lane, none of them moving.
            Made[] beads = { Beads(0), Beads(1), Beads(2) };
            await Slices.Breath;
            for (int i = 0; i < 9; i++) Stand(beads[i % 3], new Vector3(0f, 0f, (i + 0.5f) * Span / 9f));
        }

        Made Beads(int kind)
        {
            var c = new Cast();
            float r = 21f + 5f * kind;
            int n = 26 + 6 * kind;
            for (int k = 0; k < n; k++)
            {
                float a = k * Tunnel.TwoPi / n, size = 0.35f + 1.15f * Mathf.Pow(Mathf.Abs(Mathf.Cos(a * (3f + kind))), 2f);
                if (Hash(k, kind + 40) < 0.07f) continue;
                c[k % 2 == 0 ? body : smooth].Lump(new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, 1.6f * Mathf.Sin(a * (3f + kind) * 2f)), new Vector3(size, size * 0.94f, size), Quaternion.identity, 0.02f, 14, 10);
            }
            return c.Done("still beads", body, smooth);
        }

        async void MiddleAir()
        {
            for (int i = 0; i < 14; i++)
                Wisp(false, i, Around(i * 2.4f, 31f, i * Span / 14f), new Vector3(0f, 0f, i * 71f), new Vector2(44f, 18f), 0.22f, t => Color.Lerp(t.Fog, t.Rock, 0.26f));
            await Slices.Breath;
            for (int i = 0; i < 8; i++)
                Wisp(true, i, Around(i * 2.4f + 1f, 38f, (i + 0.5f) * Span / 8f), default, new Vector2(56f, 46f), 0.06f, t => t.Accent);
        }

        // ---------------------------------------------------------------- the ways between

        async void StillDoor()
        {
            Transform g = Node("Dust Door", Vector3.zero);
            Mouthed(g, 14.8f, 50, shade, body, crown);
            await Slices.Breath;
            Portal(g);
        }

        /// <summary>
        /// The Horn: something built to hear with, wider than any ship here; the way goes in at its mouth and out through where the ear would be.
        /// </summary>
        async void Horn()
        {
            Transform g = Node("The Horn", Vector3.zero);
            var c = new Cast();
            const int petals = 24;
            var line = new[] { new Vector2(14.7f, 7f), new Vector2(14.7f, 2f), new Vector2(15.6f, -2f), new Vector2(18f, -6.4f), new Vector2(23f, -11f), new Vector2(32f, -15.4f), new Vector2(46f, -18.4f), new Vector2(50f, -18f) };
            for (int k = 0; k < petals; k++)
            {
                await Slices.Breath;
                float a0 = k * Tunnel.TwoPi / petals, a1 = (k + 1) * Tunnel.TwoPi / petals;
                for (int i = 0; i + 1 < line.Length; i++)
                    for (int h = 0; h < 3; h++)
                    {
                        // Each petal is a shallow gutter, so that the seams stand up between them.
                        float u0 = h / 3f, u1 = (h + 1f) / 3f;
                        Vector3 P(float u, Vector2 p) { float a = Mathf.Lerp(a0, a1, u), d = Mathf.Sin(u * Mathf.PI) * 0.045f * (p.x - 14f); return new Vector3(Mathf.Cos(a) * (p.x + d * 0.3f), Mathf.Sin(a) * (p.x + d * 0.3f), p.y + d); }
                        Vector2 l = line[i], n = line[i + 1];
                        float am = Mathf.Lerp(a0, a1, (u0 + u1) * 0.5f);
                        Vector3 way = new Vector3(-Mathf.Cos(am) * Mathf.Abs(n.y - l.y), -Mathf.Sin(am) * Mathf.Abs(n.y - l.y), -Mathf.Abs(n.x - l.x));
                        Material m = (k + i) % 7 == 3 ? hull : plate;
                        c[m].Face(P(u0, l), P(u1, l), P(u1, n), P(u0, n), way);
                        c[iron].Face(P(u0, l) + Vector3.forward * 0.3f, P(u1, l) + Vector3.forward * 0.3f, P(u1, n) + Vector3.forward * 0.3f, P(u0, n) + Vector3.forward * 0.3f, -way);
                    }
                Quaternion q = Quaternion.Euler(0f, 0f, a0 * Mathf.Rad2Deg);
                for (int i = 1; i + 1 < line.Length; i++) c[iron].Beam(q * new Vector3(line[i].x, 0f, line[i].y - 0.2f), q * new Vector3(line[i + 1].x, 0f, line[i + 1].y - 0.2f), 0.5f);
                // Struts behind it, back to the wall it is hung in.
                c[iron].Beam(q * new Vector3(31f, 0f, -14.6f), q * new Vector3(26f, 0f, 8f), 0.6f).Beam(q * new Vector3(45f, 0f, -17.8f), q * new Vector3(38f, 0f, 8f), 0.6f);
            }
            await Slices.Breath;
            for (int s = 0; s < 3; s++) c[iron].Lathe(new[] { new Vector2(17.6f + 9f * s, -0.4f), new Vector2(18.6f + 9f * s, -0.4f), new Vector2(18.6f + 9f * s, 0.4f), new Vector2(17.6f + 9f * s, 0.4f), new Vector2(17.6f + 9f * s, -0.4f) }, 48, new Vector3(0f, 0f, 5f), Quaternion.Euler(90f, 0f, 0f));
            await Slices.Breath;
            Raised(c.Done("horn"), g);
            var mats = new[] { shade, body };
            await Slices.Breath;
            Mesh[] made = Bore((a, u) => 15.2f + 1.2f * u, a => 95f, 7f, 13f, 72, 2.6f, 2, (a, r, face) => face == 0 || r < 24f ? 0 : 1);
            await Slices.Breath;
            for (int i = 0; i < made.Length; i++) if (made[i] != null) { Smooth(0.1f, made[i]); MeshKit.Child(g, "Wall", made[i], mats[i], Vector3.zero, Vector3.zero); }
            await Slices.Breath;
            Portal(g);
        }
    }
}
