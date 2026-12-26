using System;
using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Stage 88, Stormwall (RSG-T282): the weather that stands round the bottom of the lane. The Outer Wall is a gorge of thundercloud with the
    /// wreckage of whoever tried it first going round in it. Through the gap is The Moat, a ring of clear air nobody had charted,
    /// spouts standing in it and a line of weather stations still sending, under a second wall taller than the first. That one, The
    /// Living Wall, is dusk-coloured inside and has things swimming in it as long as ships, their own lamps lit; the Thunderhead is theirs.
    /// </summary>
    public sealed class StormwallDistricts : DreamPlace
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() => Biomes.Own<StormwallDistricts>(88);

        protected override int PartOf(int stage) => 0;
        protected override Variant[] Variants() => new[]
        {
            new Variant
            {
                Name = "The Outer Wall", Rows = OuterWall, Air = OuterAir, Moves = Weather, Closed = true,
                Look = t => { t.Rock = new Color(0.34f, 0.4f, 0.54f); t.Accent = new Color(0.62f, 0.84f, 1f); t.Fog = new Color(0.085f, 0.11f, 0.17f); t.Background = t.Fog * 0.92f; t.FogStart = 26f; t.FogEnd = 160f; }
            },
            new Variant
            {
                Name = "The Moat", Rows = Moat, Air = MoatAir, Moves = Weather, Gate = CloudDoor,
                Look = t => { t.Rock = new Color(0.5f, 0.56f, 0.52f); t.Accent = new Color(0.95f, 0.93f, 0.7f); t.Fog = new Color(0.17f, 0.215f, 0.205f); t.Background = new Color(0.085f, 0.115f, 0.115f); t.FogStart = 44f; t.FogEnd = 196f; }
            },
            new Variant
            {
                Name = "The Living Wall", Rows = LivingWall, Air = LivingAir, Moves = Weather, Closed = true, Gate = StormRing,
                Look = t => { t.Rock = new Color(0.4f, 0.27f, 0.42f); t.Accent = new Color(1f, 0.62f, 0.5f); t.Fog = new Color(0.1f, 0.054f, 0.105f); t.Background = t.Fog * 0.92f; t.FogStart = 28f; t.FogEnd = 166f; }
            }
        };

        Material shade, body, crown, iron, plate, paint, lamp, bolt, flash, streak, hide, fin, glowA, glowB;

        protected override void Mix()
        {
            shade = Vapour(t => Color.Lerp(t.Rock * 0.42f, t.Fog, 0.55f), 0.22f);
            body = Vapour(t => Color.Lerp(t.Rock * 0.62f, t.Fog, 0.3f), 0.2f);
            crown = Vapour(t => Color.Lerp(t.Rock * 0.85f, t.Accent, 0.1f) * 0.86f, 0.17f);
            iron = Solid(t => Color.Lerp(t.Rock, new Color(0.2f, 0.2f, 0.22f), 0.7f) * 0.55f, 0.07f, Surface.Plate, 9f);
            iron.SetFloat("_Relief", 0.5f);
            plate = Solid(t => new Color(0.34f, 0.36f, 0.38f) * 0.7f, 0.07f, Surface.Plate, 14f);
            plate.SetFloat("_Relief", 0.6f);
            paint = Solid(t => new Color(0.5f, 0.2f, 0.09f) * 0.7f, 0.08f);
            lamp = Shine(t => new Color(1.25f, 0.8f, 0.4f));
            bolt = Shine(t => new Color(1.1f, 1.25f, 1.6f));
            flash = Look.Halo(new Color(0.6f, 0.76f, 1f), 0.24f);
            streak = Shine(t => Color.Lerp(t.Fog, t.Accent, 0.4f) * 0.8f);
            hide = Solid(t => Color.Lerp(t.Rock, new Color(0.16f, 0.1f, 0.24f), 0.6f) * 0.8f, 0.1f);
            hide.SetFloat("_Smoothness", 0.6f);
            fin = Solid(t => Color.Lerp(t.Rock, new Color(0.5f, 0.2f, 0.3f), 0.5f) * 0.72f, 0.3f);
            glowA = Shine(t => new Color(1.2f, 0.66f, 0.34f));
            glowB = Shine(t => new Color(1f, 0.38f, 0.5f));
        }

        // ---------------------------------------------------------------- cloud

        static KeyValuePair<Vector2, Vector2> Round(float a, float r) { var o = new Vector2(Mathf.Cos(a), Mathf.Sin(a)); return new KeyValuePair<Vector2, Vector2>(o * r, -o); }

        // ---------------------------------------------------------------- lightning, and all that moves

        sealed class Stroke { public GameObject On; public float Every, Late; }
        sealed class Swimmer { public Transform[] Joints; public float[] Size; public float Late, Pace; }
        readonly List<Stroke> strokes = new List<Stroke>();
        readonly List<Swimmer> swimmers = new List<Swimmer>();
        readonly List<KeyValuePair<Transform, float>> turning = new List<KeyValuePair<Transform, float>>();

        void Weather(float dt, float speed)
        {
            foreach (Stroke s in strokes)
            {
                // Down once, dark, and down again a little longer.
                float at = Mathf.Repeat(Clock + s.Late, s.Every);
                bool on = at < 0.08f || at > 0.17f && at < 0.32f;
                if (s.On.activeSelf != on) s.On.SetActive(on);
            }
            foreach (Swimmer w in swimmers)
            {
                if (!w.Joints[0].gameObject.activeInHierarchy) continue;
                // Carried mostly behind its own place, so that none of it is still in view when it is taken away.
                float z = -26f;
                for (int i = 0; i < w.Joints.Length; i++)
                {
                    float u = i / (float)w.Joints.Length, t = Clock * w.Pace + w.Late - i * 0.42f, wide = 0.5f + 2.6f * u;
                    z += 2.35f * w.Size[i];
                    w.Joints[i].localPosition = new Vector3(0.5f * wide * Mathf.Sin(t * 0.6f), wide * Mathf.Sin(t), z);
                    w.Joints[i].localRotation = Quaternion.Euler(17f * (0.4f + u) * Mathf.Cos(t), 0f, 7f * Mathf.Sin(t * 0.6f));
                }
            }
            foreach (var t in turning) if (t.Key.gameObject.activeInHierarchy) t.Key.localRotation = Quaternion.Euler(0f, Clock * t.Value, 0f);
            float beat = Mathf.Repeat(Clock, 5.3f), lit = beat < 0.1f || beat > 0.2f && beat < 0.34f ? 0.4f : 0f;
        }

        /// <summary>A stroke of lightning about 34 long, down through y 0, with what breaks away from it.</summary>
        Made Bolt(int seed)
        {
            var c = new Cast();
            const int n = 17;
            var p = new Vector3[n];
            var w = new float[n];
            for (int i = 0; i < n; i++) { p[i] = new Vector3(3.6f * (Hash(i, seed) - 0.5f) + 2.4f * Mathf.Sin(i * 0.5f + seed), 17f - 34f * i / (n - 1f), 3f * (Hash(i, seed + 1) - 0.5f)); w[i] = 0.2f * (1f - 0.6f * i / n); }
            c[bolt].Tube(p, w, 4);
            for (int b = 0; b < 5; b++)
            {
                int from = 2 + b * 3;
                float side = Hash(b, seed + 2) > 0.5f ? 1f : -1f;
                var q = new Vector3[6];
                var r = new float[6];
                for (int i = 0; i < 6; i++) { q[i] = p[from] + new Vector3(side * (1.5f * i + 0.9f * Hash(i, seed + b + 3)), -1.5f * i + 0.8f * Hash(i, seed + b + 4), 1.2f * (Hash(i, seed + b + 5) - 0.5f) * i); r[i] = 0.1f * (1f - i / 6f); }
                q[0] = p[from];
                c[bolt].Tube(q, r, 3);
            }
            return c.Done("lightning");
        }

        void Strokes(int count, float r, int salt)
        {
            Made[] kinds = { Bolt(salt), Bolt(salt + 11), Bolt(salt + 23) };
            for (int i = 0; i < count; i++)
            {
                float a = i * 2.39996f + salt;
                Item it = Stand(new Made { Name = "Lightning" }, new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, (i + 0.5f) * Span / count));
                // It lies across the wall it is in, never toward the lane.
                Transform t = Joint(it.T, Vector3.zero);
                t.localRotation = Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg + 24f * (Hash(i, salt + 6) - 0.5f));
                Raised(kinds[i % 3], t);
                Part(t, "Flash", Look.HaloCard, flash, new Vector3(0f, 0f, 0.6f), Vector3.zero, new Vector3(19f, 46f, 1f));
                t.gameObject.SetActive(false);
                strokes.Add(new Stroke { On = t.gameObject, Every = 4.6f + 3.7f * Hash(i, salt + 7), Late = 9f * Hash(i, salt + 8) });
            }
        }

        // ---------------------------------------------------------------- the outer wall

        async void OuterWall()
        {
            Billows("Thunderhead", Span * 0.5f, 42, 60, 9, 7, 7.4f, 3, (u, v) =>
            {
                float a = u * Tunnel.TwoPi, w = v * Tunnel.TwoPi;
                return Round(a, 27.5f + 2.6f * Mathf.Sin(a * 2f + w) + 1.5f * Mathf.Sin(a * 3f - w * 2f));
            }, new[] { shade, body, crown }, 0.62f, 0.98f);
            // What tried it before you: spars, skins torn off whole, a boom with its cable, a drum.
            Made[] wreck = { Spar(0), Spar(1), Skin(0), Skin(1), Drum() };
            for (int i = 0; i < 26; i++)
            {
                await Slices.Breath;
                float a = i * 2.39996f + 0.6f, size = 0.55f + 0.55f * Hash(i, 30);
                Transform t = Raised(wreck[i % 5]);
                t.localScale = Vector3.one * size;
                t.localRotation = Quaternion.Euler(360f * Hash(i, 31), 360f * Hash(i, 32), 0f);
                Stream(t, Around(a, 14.4f + 4.6f * size, Back + (i + Hash(i, 33)) * Span / 26f), new Vector3(50f, 34f, 70f) * (Hash(i, 34) - 0.5f), 1f + 0.18f * Hash(i, 35));
            }
            Strokes(9, 20.5f, 1);
            Rainfall(90);
        }

        void Rainfall(int n)
        {
            for (int i = 0; i < n; i++)
                Stream("Rain", MeshKit.Octa(0.03f, 0.03f, 1f), streak, Around(i * 2.39996f + 0.3f, 11.6f + 5f * Hash(i, 36), Back + (i + Hash(i, 37)) * Span / n), new Vector3(9f, 5f, 0f), Vector3.one * (2f + 2.4f * Hash(i, 38)), default, 1.5f + 0.7f * Hash(i, 39));
        }

        Made Spar(int kind)
        {
            var c = new Cast();
            Lattice(c[iron], c[iron], new Vector3(-7f, 0f, 0f), new Vector3(7f, 0.8f, 0f), 1.9f, 1.1f, 4, 8, 0.24f);
            // Bent short at the end where it came away, with a length of the skin still on it.
            c[iron].Tube(new[] { new Vector3(7f, 0.8f, 0f), new Vector3(8.6f, 1.8f, 0.4f), new Vector3(9.4f, 3.4f, 1.2f) }, new[] { 0.3f, 0.24f, 0f }, 5).Tube(new[] { new Vector3(-7f, 0.4f, 0.6f), new Vector3(-8.8f, -0.6f, 1f), new Vector3(-9.2f, -2.4f, 0.4f) }, new[] { 0.26f, 0.2f, 0f }, 5);
            for (int i = 0; i < 3; i++) c[i == 1 ? paint : plate].Box(new Vector3(-4f + 3.1f * i, 1.4f + 0.2f * i, 0.4f * i), new Vector3(2.9f, 0.16f, 3.4f - 0.7f * i), Quaternion.Euler(14f * i - 8f, 6f * i, 12f - 10f * i));
            if (kind == 1) c[plate].Lathe(new[] { new Vector2(0.4f, 0f), new Vector2(3f, 1f), new Vector2(3.2f, 1.2f), new Vector2(0.4f, 0.3f) }, 18, new Vector3(3f, 1.2f, 0f), Quaternion.Euler(30f, 0f, -20f));
            return c.Done("torn spar");
        }

        /// <summary>A length of a ship's side, frames showing at its torn edge.</summary>
        Made Skin(int kind)
        {
            var c = new Cast();
            for (int i = 0; i < 7; i++)
            {
                float a = -0.6f + 0.2f * i, b = a + 0.2f;
                Vector3 P(float t, float z, float r) => new Vector3(Mathf.Sin(t) * r, Mathf.Cos(t) * r - 7f, z);
                float left = -4f + 2.4f * Hash(i, kind + 40), right = 4f - 2.6f * Hash(i, kind + 41);
                foreach (float r in new[] { 7f, 6.7f }) c[r > 6.8f && (i == 2 || i == 3) ? paint : plate].Face(P(a, left, r), P(b, left, r), P(b, right, r), P(a, right, r), new Vector3(Mathf.Sin(a + 0.1f), Mathf.Cos(a + 0.1f), 0f) * (r > 6.8f ? 1f : -1f));
                for (int k = 0; k < 4; k++) c[iron].Beam(P(a, -4.4f + 2.9f * k, 6.4f), P(b, -4.4f + 2.9f * k, 6.4f), 0.4f);
            }
            for (int k = 0; k < 3; k++) c[iron].Beam(new Vector3(-2.4f + 2.4f * k, -0.9f - 0.3f * Mathf.Abs(k - 1), -5.4f + k), new Vector3(-2.4f + 2.4f * k, -0.9f - 0.3f * Mathf.Abs(k - 1), 5f - k), 0.22f);
            return c.Done("torn skin");
        }

        Made Drum()
        {
            var c = new Cast();
            c[paint].Lathe(new[] { new Vector2(0f, 3f), new Vector2(1.7f, 2.7f), new Vector2(2.1f, 2.2f), new Vector2(2.1f, -2.2f), new Vector2(1.7f, -2.7f), new Vector2(0f, -3f) }, 18, Vector3.zero, Quaternion.identity);
            foreach (float y in new[] { -1.8f, 0f, 1.8f }) c[iron].Lathe(new[] { new Vector2(2.1f, y - 0.2f), new Vector2(2.3f, y - 0.16f), new Vector2(2.3f, y + 0.16f), new Vector2(2.1f, y + 0.2f) }, 18, Vector3.zero, Quaternion.identity);
            c[iron].Tube(new[] { new Vector3(0f, 3f, 0f), new Vector3(0.6f, 4.6f, 0f), new Vector3(2.4f, 5.4f, 1f), new Vector3(4f, 4.6f, 2f) }, new[] { 0.14f, 0.12f, 0.12f, 0f }, 4);
            return c.Done("torn drum");
        }

        async void OuterAir()
        {
            // Torn vapour off the heads, so that none of them ends in an edge.
            for (int i = 0; i < 40; i++)
                Wisp(false, i, Around(i * 2.4f, 19.5f + 3f * Hash(i, 42), i * Span / 40f), new Vector3(0f, 0f, i * 77f), new Vector2(26f, 15f), 0.46f, t => Color.Lerp(t.Fog, t.Rock, 0.5f));
            await Slices.Breath;
            for (int i = 0; i < 12; i++)
                Wisp(true, i, Around(i * 2.4f + 1f, 21f, (i + 0.5f) * Span / 12f), default, new Vector2(24f, 20f), 0.16f, t => t.Accent);
        }

        // ---------------------------------------------------------------- the moat

        async void Moat()
        {
            // A floor of low cloud, and the two walls it lies between going up out of sight on either hand.
            Billows("Moat Floor", Span * 0.5f, 34, 64, 17, 8, 5.4f, 60, (u, v) =>
            {
                float k = u * 2f - 1f, f = Mathf.Abs(k), x = k * (0.6f + 0.4f * f) * 96f, slope = 5.2f * Mathf.Pow(f, 4f) * Mathf.Sign(k);
                return new KeyValuePair<Vector2, Vector2>(new Vector2(x, -26.5f + 86f * Mathf.Pow(f, 5f)), new Vector2(-slope, 1f).normalized);
            }, new[] { shade, body, crown }, 0.55f, 0.95f);
            Made[] station = { Station(0), Station(1), Station(2) };
            for (int i = 0; i < 9; i++)
            {
                await Slices.Breath;
                float s = i % 2 * 2f - 1f;
                Item it = Stand(new Made { Name = "Weather Station" }, new Vector3(0f, 0f, (i + 0.5f) * Span / 9f), s > 0f ? 0f : 180f);
                Transform t = Joint(it.T, new Vector3(23.5f + 9f * (i / 2 % 2), -3f + 5f * Hash(i, 61), 0f));
                t.localRotation = Quaternion.Euler(3f * (Hash(i, 62) - 0.5f), 0f, i % 5 == 3 ? -9f : 2f * (Hash(i, 63) - 0.5f));
                Raised(station[i % 3], t);
                Transform cups = Joint(t, new Vector3(0f, 14.4f, 0f));
                Raised(Cups(), cups);
                turning.Add(new KeyValuePair<Transform, float>(cups, 190f + 60f * Hash(i, 64)));
            }
            Made[] spout = { Spout(0), Spout(1) };
            for (int i = 0; i < 7; i++)
            {
                await Slices.Breath;
                float s = i % 2 * -2f + 1f;
                Item it = Stand(new Made { Name = "Spout" }, new Vector3(s * (44f + 16f * Hash(i, 65)), 0f, (i + 0.2f) * Span / 7f));
                Transform t = Joint(it.T, Vector3.zero);
                t.localScale = new Vector3(1f, 1f, 1f) * (0.85f + 0.5f * Hash(i, 66));
                Raised(spout[i % 2], t);
                turning.Add(new KeyValuePair<Transform, float>(t, 74f));
            }
        }

        Made whirl;
        /// <summary>Three cups on their arms, to tell how hard it blows.</summary>
        Made Cups()
        {
            if (whirl != null) return whirl;
            var c = new Cast();
            for (int k = 0; k < 3; k++)
            {
                Quaternion q = Quaternion.Euler(0f, 120f * k, 0f);
                c[iron].Beam(Vector3.zero, q * new Vector3(2.4f, 0f, 0f), 0.12f);
                c[paint].Lathe(new[] { new Vector2(0f, -0.5f), new Vector2(0.36f, -0.36f), new Vector2(0.5f, 0f) }, 10, q * new Vector3(2.5f, 0f, 0f), q * Quaternion.Euler(90f, 0f, 0f));
            }
            return whirl = c.Done("wind cups");
        }

        /// <summary>A weather station: a mast up out of the cloud, its deck and hut at y 0, instruments over it, stays to the anchors nobody can see.</summary>
        Made Station(int kind)
        {
            var c = new Cast();
            Lattice(c[iron], c[iron], new Vector3(0f, -34f, 0f), new Vector3(0f, -0.6f, 0f), 4.6f, 2.6f, 4, 11, 0.32f);
            Lattice(c[iron], c[iron], new Vector3(0f, 3f, 0f), new Vector3(0f, 14f, 0f), 1.3f, 0.5f, 3, 7, 0.14f);
            c[plate].Box(new Vector3(0f, -0.2f, 0f), new Vector3(9.4f, 0.5f, 9.4f)).Box(new Vector3(1.4f, 1.6f, 0.4f), new Vector3(4.4f, 3f, 5f)).Box(new Vector3(1.4f, 3.3f, 0.4f), new Vector3(5f, 0.3f, 5.6f));
            c[paint].Box(new Vector3(0f, -0.6f, 0f), new Vector3(9.8f, 0.4f, 9.8f)).Box(new Vector3(1.4f, 0.4f, 0.4f), new Vector3(4.5f, 0.5f, 5.1f));
            for (int e = -1; e <= 1; e += 2)
            {
                c[lamp].Box(new Vector3(-0.84f, 1.9f, 0.4f + 1.2f * e), new Vector3(0.08f, 0.8f, 1.1f));
                c[kind == 1 ? iron : lamp].Box(new Vector3(1.4f, 1.9f, 0.4f + 2.54f * e), new Vector3(1.6f, 0.8f, 0.08f));
                for (int k = 0; k < 6; k++) { float x = -4.5f + 1.8f * k; c[iron].Beam(new Vector3(x, 0f, 4.5f * e), new Vector3(x, 1.2f, 4.5f * e), 0.09f).Beam(new Vector3(4.5f * e, 0f, x), new Vector3(4.5f * e, 1.2f, x), 0.09f); }
                foreach (float y in new[] { 0.65f, 1.2f }) c[iron].Beam(new Vector3(-4.5f, y, 4.5f * e), new Vector3(4.5f, y, 4.5f * e), 0.08f).Beam(new Vector3(4.5f * e, y, -4.5f), new Vector3(4.5f * e, y, 4.5f), 0.08f);
                for (int k = -1; k <= 1; k += 2) c[iron].Beam(new Vector3(4f * e, -0.6f, 4f * k), new Vector3(1.4f * e, -6f, 1.4f * k), 0.24f).Beam(new Vector3(0.4f * e, 11f, 0.4f * k), new Vector3(e * 15f, -30f, k * 15f), 0.07f);
            }
            // A dish, a slatted box for the thermometers, a rack of rods for the lightning.
            if (kind != 2) c[plate].Lathe(new[] { new Vector2(0f, 0f), new Vector2(1.2f, 0.24f), new Vector2(2.1f, 0.9f), new Vector2(2.2f, 0.86f), new Vector2(1.2f, 0.1f), new Vector2(0f, -0.16f) }, 20, new Vector3(-1.4f, 6.4f, 0f), Quaternion.Euler(0f, 30f * kind, 62f));
            for (int k = 0; k < 6; k++) c[plate].Box(new Vector3(-3f, 0.9f + 0.24f * k, -2.8f), new Vector3(1.3f, 0.1f, 1.3f), Quaternion.Euler(0f, 0f, 14f));
            for (int k = 0; k < 4; k++) c[iron].Beam(new Vector3(-0.6f + 0.6f * k, 3.4f, 2.8f), new Vector3(-1f + 0.9f * k, 8.6f + (k % 2) * 1.6f, 3.2f), 0.09f);
            if (kind == 2) for (int k = 0; k < 4; k++) c[plate].Box(new Vector3(2f + 1.7f * k, 7f, 0f), new Vector3(1.5f, 0.08f, 3f), Quaternion.Euler(18f, 0f, 0f));
            c[lamp].Lump(new Vector3(0f, 14.1f, 0f), Vector3.one * 0.24f, Quaternion.identity, 0f, 7, 5);
            return c.Done("weather station");
        }

        /// <summary>A spout standing between the floor and the sky, fluted round as it turns, opening at both ends.</summary>
        Made Spout(int kind)
        {
            // It turns, so its light is from straight above. Flutes wound up it, and heads thrown out where it touches the floor and where it goes into the sky.
            Vector3 Mid(float u) => new Vector3(2.6f * Mathf.Sin(u * 4.2f + kind) * (1f - u), -28f + 92f * u, 1.8f * Mathf.Cos(u * 5f + kind) * (1f - u));
            float Wide(float u) => 1.9f + 10f * Mathf.Pow(u, 3f) + 6.4f * Mathf.Pow(1f - u, 9f);
            float Flute(float b, float u) { float a = b * Tunnel.TwoPi; return 0.72f + 0.34f * Mathf.Sin(a * 3f - u * 19f + kind) + 0.16f * Mathf.Sin(a * 7f - u * 31f) + (0.9f * Mathf.Pow(1f - u, 8f) + 0.5f * u * u * u) * (Heap(b * 6f, u * 11f, 6, 991, kind + 67) - 0.6f); }
            var m = new Made { Name = "spout" };
            m.Parts.Add(new KeyValuePair<Material, Mesh>(Cloud(shade, body, crown), Limb("spout", 40, 60, Flute, Mid, Wide, 0.4f, Vector3.up)));
            return m;
        }

        async void MoatAir()
        {
            for (int i = 0; i < 18; i++)
                Wisp(false, i, new Vector3(-46f + 92f * Hash(i, 70), -19f, i * Span / 18f), default, new Vector2(46f, 11f), 0.5f, t => Color.Lerp(t.Fog, t.Rock, 0.5f));
            await Slices.Breath;
            for (int i = 0; i < 10; i++)
                // The sun gets down here, a little, and slanting.
                Wisp(true, i, new Vector3((i % 2 * 2 - 1) * (22f + 14f * Hash(i, 71)), 18f, (i + 0.5f) * Span / 10f), new Vector3(0f, 0f, -24f), new Vector2(13f, 78f), 0.1f, t => t.Accent);
            await Slices.Breath;
            for (int i = 0; i < 8; i++)
                Wisp(false, i, new Vector3((i % 2 * 2 - 1) * 58f, 4f, (i + 0.3f) * Span / 8f), new Vector3(0f, 0f, 7f), new Vector2(26f, 74f), 0.24f, t => t.Fog * 1.12f);
        }

        // ---------------------------------------------------------------- the living wall

        async void LivingWall()
        {
            Billows("Living Cloud", Span * 0.5f, 40, 60, 12, 6, 6f, 80, (u, v) =>
            {
                // Three great folds winding along it.
                float a = u * Tunnel.TwoPi, w = v * Tunnel.TwoPi;
                return Round(a, 43f + 6f * Mathf.Sin(a * 3f - w));
            }, new[] { shade, body, crown }, 0.6f, 1f);
            Made head = Head(), trunk = Trunk(), tail = Tail();
            for (int i = 0; i < 5; i++)
            {
                await Slices.Breath;
                float a = i * 2.39996f + 0.5f, r = 23f + 5f * Hash(i, 81), big = 1.15f + 0.6f * Hash(i, 82);
                Item it = Stand(new Made { Name = "Storm Swimmer" }, new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, (i + 0.5f) * Span / 5f), 5f * (Hash(i, 83) - 0.5f));
                it.Mul = 0.86f;
                const int n = 11;
                var s = new Swimmer { Joints = new Transform[n], Size = new float[n], Late = i * 1.9f, Pace = 1.3f - 0.3f * Hash(i, 84) };
                for (int k = 0; k < n; k++)
                {
                    float u = k / (n - 1f);
                    s.Size[k] = big * (k == 0 ? 0.9f : 0.32f + 0.68f * Mathf.Pow(Mathf.Sin(Mathf.PI * Mathf.Pow(1f - 0.93f * u, 1.5f)), 0.6f));
                    s.Joints[k] = Raised(k == 0 ? head : k == n - 1 ? tail : trunk, Joint(it.T, Vector3.zero));
                    s.Joints[k].localScale = Vector3.one * s.Size[k];
                }
                swimmers.Add(s);
            }
            // Small ones in shoals about them, drops of light.
            for (int i = 0; i < 48; i++)
            {
                await Slices.Breath;
                int school = i / 8;
                float a = school * 2.39996f + 1.7f + 0.5f * (Hash(i, 85) - 0.5f);
                Stream("Spark", MeshKit.Octa(0.11f, 0.07f, 0.8f), i % 3 == 0 ? glowB : glowA, Around(a, 15.5f + 6f * Hash(i, 86), Back + (school + 0.5f) * Span / 6f + 22f * (Hash(i, 87) - 0.5f)), Vector3.zero, Vector3.one * (0.7f + 0.8f * Hash(i, 88)), default, 0.8f);
            }
            Strokes(5, 31f, 90);
        }

        // One joint of a swimmer is about 2.4 long, ahead along -z.
        Made Trunk()
        {
            var c = new Cast();
            c[hide].Lump(Vector3.zero, new Vector3(1.25f, 1f, 1.75f), Quaternion.identity, 0f, 16, 10);
            for (int s = -1; s <= 1; s += 2)
            {
                // A long fin runs down either side, a ray to every joint, the skin between them thin enough to glow.
                c[fin].Tube(new[] { new Vector3(s * 1f, 0f, -0.7f), new Vector3(s * 2.5f, 0.1f, -0.1f), new Vector3(s * 3.9f, -0.2f, 1.1f) }, new[] { 0.9f, 0.62f, 0.05f }, 8, 0.12f).Tube(new[] { new Vector3(s * 1f, 0f, 0.6f), new Vector3(s * 2.4f, 0.05f, 1.2f), new Vector3(s * 3.3f, -0.2f, 2.2f) }, new[] { 0.9f, 0.6f, 0.05f }, 8, 0.12f);
                c[glowA].Lump(new Vector3(s * 1.14f, 0.36f, 0f), new Vector3(0.1f, 0.12f, 0.36f), Quaternion.identity, 0f, 7, 5);
                c[glowA].Lump(new Vector3(s * 0.8f, -0.74f, 0.5f), new Vector3(0.1f, 0.1f, 0.2f), Quaternion.identity, 0f, 6, 4);
            }
            c[fin].Tube(new[] { new Vector3(0f, 0.8f, -0.3f), new Vector3(0f, 1.7f, 0.5f), new Vector3(0f, 2.1f, 1.6f) }, new[] { 0.62f, 0.34f, 0f }, 7, 0.16f);
            return c.Done("swimmer joint", hide, fin);
        }

        Made Head()
        {
            var c = new Cast();
            // A long blunt wedge, no eyes to it: feelers with a lamp at the end of each.
            c[hide].Tube(new[] { new Vector3(0f, 0f, 1.6f), new Vector3(0f, 0f, 0f), new Vector3(0f, -0.1f, -2f), new Vector3(0f, -0.3f, -3.8f), new Vector3(0f, -0.4f, -4.5f) }, new[] { 1.2f, 1.45f, 1.3f, 0.7f, 0f }, 16, 0.72f);
            for (int s = -1; s <= 1; s += 2)
                for (int k = 0; k < 2; k++)
                {
                    var tip = new Vector3(s * (2.6f + k), -0.6f - 1.1f * k, -4.6f + 2.4f * k);
                    c[fin].Tube(new[] { new Vector3(s * 0.8f, -0.3f, -2.8f + k), new Vector3(s * (1.7f + 0.6f * k), -0.2f - 0.5f * k, -4.2f + 1.4f * k), tip }, new[] { 0.2f, 0.12f, 0.04f }, 6);
                    c[glowA].Lump(tip, Vector3.one * 0.2f, Quaternion.identity, 0f, 7, 5);
                }
            return c.Done("swimmer head", hide, fin);
        }

        Made Tail()
        {
            var c = new Cast();
            c[hide].Tube(new[] { new Vector3(0f, 0f, -1.6f), new Vector3(0f, 0f, 0.4f), new Vector3(0f, 0f, 3f) }, new[] { 0.9f, 0.6f, 0f }, 12);
            for (int s = -1; s <= 1; s += 2) c[fin].Tube(new[] { new Vector3(0f, 0f, 0.6f), new Vector3(s * 2.4f, 0f, 2.4f), new Vector3(s * 4.6f, 0f, 6f), new Vector3(s * 4.9f, 0f, 9f) }, new[] { 0.9f, 1f, 0.5f, 0f }, 9, 0.14f);
            return c.Done("swimmer tail", hide, fin);
        }

        async void LivingAir()
        {
            for (int i = 0; i < 18; i++)
                Wisp(true, i, Around(i * 2.4f + 0.4f, 34f, i * Span / 18f), new Vector3(0f, 0f, i * 61f), new Vector2(38f, 30f), 0.15f, t => Color.Lerp(t.Accent, new Color(0.9f, 0.3f, 0.6f), 0.5f));
            await Slices.Breath;
            for (int i = 0; i < 32; i++)
                Wisp(false, i, Around(i * 2.4f + 2f, 27f + 5f * Hash(i, 89), (i + 0.5f) * Span / 32f), new Vector3(0f, 0f, i * 83f), new Vector2(36f, 20f), 0.38f, t => Color.Lerp(t.Fog, t.Rock, 0.45f));
        }

        // ---------------------------------------------------------------- the ways between

        /// <summary>Out by the gap itself: a door in the cloud.</summary>
        async void CloudDoor()
        {
            Transform g = Node("Cloud Door", Vector3.zero);
            Mouthed(g, 14.8f, 100, shade, body, crown);
            await Slices.Breath;
            Portal(g);
        }

        /// <summary>A whole ring station the second wall has taken: its hoop stands in the cloud, its lamps lit, half its rods gone.</summary>
        async void StormRing()
        {
            Transform g = Node("Storm Ring", Vector3.zero);
            Mouthed(g, 18f, 110, shade, body, crown);
            var c = new Cast();
            var mats = new[] { plate, iron, paint };
            await Slices.Breath;
            Mesh[] hoop = Bore((a, u) => 14.6f + 0.7f * Mathf.Abs(u * 2f - 1f), a => 18.6f, -5.4f, 5.4f, 60, 0f, 3, (a, r, face) => face == 0 ? 1 : face != 0 && r > 17.4f ? 2 : 0);
            await Slices.Breath;
            for (int i = 0; i < hoop.Length; i++) if (hoop[i] != null) MeshKit.Child(g, "Hoop", hoop[i], mats[i], Vector3.zero, Vector3.zero);
            await Slices.Breath;
            for (int s = -1; s <= 1; s += 2)
                for (int k = 0; k < 24; k++)
                {
                    Quaternion q = Quaternion.Euler(0f, 0f, 15f * k);
                    c[iron].Box(q * new Vector3(16.8f, 0f, s * 5.6f), new Vector3(4f, 0.6f, 0.6f), q);
                    c[Hash(k, s + 120) > 0.34f ? lamp : iron].Box(q * Quaternion.Euler(0f, 0f, 7.5f) * new Vector3(16.6f, 0f, s * 5.5f), new Vector3(0.9f, 1.9f, 0.3f), q * Quaternion.Euler(0f, 0f, 7.5f));
                    if (k % 3 == 0)
                    {
                        // The rods it caught the lightning with: whole, bent over, or gone.
                        float h = Hash(k, s + 121);
                        Vector3 foot = q * new Vector3(18.4f, 0f, s * 4.4f), tip = q * new Vector3(h > 0.45f ? 27f : 23f, h > 0.45f ? 0f : 3.4f, s * (h > 0.45f ? 5f : 8f));
                        c[iron].Tube(new[] { foot, Vector3.Lerp(foot, tip, 0.6f) + q * Vector3.right * 0.9f, tip }, new[] { 0.36f, 0.24f, 0.07f }, 6);
                        if (h > 0.45f) c[paint].Lump(tip, Vector3.one * 0.6f, Quaternion.identity, 0f, 9, 6);
                    }
                }
            await Slices.Breath;
            Raised(c.Done("storm ring"), g);
            await Slices.Breath;
            Portal(g);
        }
    }
}
