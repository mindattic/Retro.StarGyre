using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Stage 67's three districts (RSG-T253). The Forges are the hall itself. Its far wall is a sluice, and through that lies the
    /// Quench: black water under cooling towers, cold light and steam, where red armour plate is let down into the basins. Past a
    /// wall of old slag the works tip what they have no use for: the Heaps, terraces of cinder with fire still running in them.
    /// </summary>
    public sealed partial class FoundryHall
    {
        District[] run;

        District[] Course() => Settle(
            new District
            {
                Name = "The Forges", From = 0f,
                Build = Forges, Mark = () => { Tap(); return end; }
            },
            new District
            {
                Name = "The Quench", From = 0.3f,
                Look = t =>
                {
                    t.Rock = new Color(0.4f, 0.45f, 0.5f); t.Accent = new Color(0.62f, 0.88f, 1f);
                    t.Fog = new Color(0.12f, 0.17f, 0.205f); t.Background = new Color(0.04f, 0.06f, 0.082f);
                    t.FogStart = 28f; t.FogEnd = 160f;
                },
                Air = new Surrounds.Place { Banks = 40, Thick = 0.3f, Size = 32f, Tint = 0.2f, Pale = 0.2f, From = 190f, To = 350f },
                Gate = Sluice, Build = Quench, Mark = Stacks
            },
            new District
            {
                Name = "The Heaps", From = 0.62f,
                Look = t =>
                {
                    t.Rock = new Color(0.36f, 0.29f, 0.27f); t.Accent = new Color(1f, 0.5f, 0.16f);
                    t.Fog = new Color(0.23f, 0.09f, 0.055f); t.Background = new Color(0.07f, 0.03f, 0.036f);
                    t.FogStart = 36f; t.FogEnd = 170f;
                },
                Air = new Surrounds.Place { Banks = 34, Thick = 0.3f, Size = 38f, Tint = 0.3f, From = 185f, To = 355f },
                Gate = SlagWall, Build = Heaps, Mark = Mountain
            });

        /// <summary>One cloud of a plume: it comes up out of its place, spreads, and is gone.</summary>
        sealed class Plume { public Item It; public Transform T; public MeshRenderer R; public Vector3 From, Go; public float Big, Rate, Seed, Strength; public Plate Of; }
        /// <summary>Armour plate on its hoist: up in the air, down into the water, and up again black.</summary>
        sealed class Plate { public Item It; public Transform T; public MeshRenderer R, Glow; public Vector3 At; public float Seed, Steam; }
        sealed class Run { public Item It; public MeshRenderer R, Glow, Fall; public Transform Pot; public Transform[] Sparks; public Vector3 At; public float Seed, Side; }

        readonly List<Plume> plumes = new List<Plume>();
        readonly List<Plate> plates = new List<Plate>();
        readonly List<Run> runs = new List<Run>();
        readonly List<Item> ash = new List<Item>();
        Material stone, damp, metal, water, glint, ember2, cinder, clinker, live, scale, seared, poured;
        MaterialPropertyBlock block;
        MeshRenderer moon, crownGlow, slopeGlow;
        readonly List<MeshRenderer> columns = new List<MeshRenderer>();

        // ---------------------------------------------------------------- shared by the two

        /// <summary>A solid model for the horizon, its faces sorted into tones by how they stand to the light.</summary>
        static void Shaded(Transform on, string name, Mesh m, Material[] tone, Vector3 light, float add = 0f)
        {
            Vector3[] v = m.vertices;
            int[] t = m.triangles;
            var kit = new MeshKit[tone.Length];
            light.Normalize();
            for (int i = 0; i < t.Length; i += 3)
            {
                Vector3 a = v[t[i]], b = v[t[i + 1]], c = v[t[i + 2]], n = Vector3.Cross(b - a, c - a).normalized;
                if (n.z > 0.25f) continue;       // it looks away
                int at = Mathf.Clamp((int)((0.38f + 0.62f * Vector3.Dot(n, light) + add) * tone.Length), 0, tone.Length - 1);
                (kit[at] ??= new MeshKit()).Tri(a, b, c, n);
            }
            for (int i = 0; i < kit.Length; i++) if (kit[i] != null) MeshKit.Child(on, name, kit[i].Build(name), tone[i], Vector3.zero, Vector3.zero);
        }

        void Smoke(Item it, Transform on, Vector3 from, Vector3 go, float big, float rate, float strength, int count, Plate of = null)
        {
            for (int k = 0; k < count; k++)
            {
                Transform t = Part(on, "Plume", Look.CloudCard(k), cloud, from, new Vector3(0f, 0f, 70f * k), Vector3.one * big);
                plumes.Add(new Plume { It = it, T = t, R = t.GetComponent<MeshRenderer>(), From = from, Go = go, Big = big, Rate = rate, Seed = k / (float)count, Strength = strength, Of = of });
            }
        }

        void Outside(float dt)
        {
            foreach (Plate p in plates)
            {
                const float round = 8f;
                float t = Mathf.Repeat(Clock + p.Seed, round), seen = Seen(p.It.Pos.z);
                // Let down slowly, held under while it boils, and drawn up; the next comes red from the furnace side.
                float down = Ease(1.4f, 3.4f, t) * Ease(6.8f, 5f, t), heat = t < 2.6f ? Ease(0f, 0.8f, t) : Mathf.Exp(-1.1f * (t - 2.6f)) * Ease(7.9f, 7f, t);
                p.T.localPosition = p.At + Vector3.down * (14f * down);
                p.T.localRotation = Quaternion.Euler(2f * Mathf.Sin(Clock * 0.9f + p.Seed) * (1f - down), 0f, 0f);
                p.Steam = Ease(1.9f, 2.4f, t) * Ease(7.9f, 6.2f, t);
                // Yellow in the middle while it is new, red as it dies, and the black comes in from the edges.
                Color c = Color.Lerp(new Color(0.55f, 0.16f, 0.1f), Color.white, heat) * 1.25f;
                c.a = Ease(0f, 0.55f, heat);
                Look.Fade(p.R, c, Color.black, 0.999f);
                Look.Fade(p.Glow, new Color(1f, 0.36f, 0.12f) * (0.32f * heat * seen), Color.black, 0.999f);
            }
            foreach (Plume p in plumes)
            {
                float t = Mathf.Repeat(Clock * p.Rate + p.Seed, 1f);
                p.T.localPosition = p.From + p.Go * t + new Vector3(0.6f * Mathf.Sin(Clock * 0.7f + p.Seed * 9f), 0f, 0f);
                p.T.localScale = Vector3.one * (p.Big * (0.55f + 0.9f * t));
                Theme at = p.It.Home.Seen;
                Color c = p.It.Home == run[1] ? Color.Lerp(at.Fog, at.Accent, 0.42f) : Color.Lerp(at.Fog, at.Background, 0.35f + 0.3f * t);
                c.a = p.Strength * (p.Of == null ? 1f : p.Of.Steam) * Ease(0f, 0.18f, t) * Ease(1f, 0.45f, t) * Seen(p.It.Pos.z);
                Look.Fade(p.R, c, Color.black, 0.999f);
            }
            foreach (Run r in runs)
            {
                const float round = 11f;
                float t = Mathf.Repeat(Clock + r.Seed, round), seen = Seen(r.It.Pos.z);
                float tip = Ease(0.8f, 3f, t) * Ease(7.4f, 5.6f, t), hot = Ease(2f, 3.4f, t) * Mathf.Exp(-0.35f * Mathf.Max(0f, t - 5f));
                r.Pot.localRotation = Quaternion.Euler(0f, 0f, r.Side * 74f * tip);
                Color c = r.It.Home.Seen.Accent;
                // The crust stays black: what changes is the fire in its cracks.
                block ??= new MaterialPropertyBlock();
                block.SetColor(LightId, new Color(1f, 0.42f, 0.12f) * (0.35f + 1.5f * hot));
                r.R.SetPropertyBlock(block);
                float pours = Ease(1.7f, 2.4f, t) * Ease(6.8f, 5.9f, t);
                r.Fall.enabled = pours > 0.02f;
                r.Fall.transform.localScale = new Vector3(pours, 1f, pours);
                for (int k = 0; k < r.Sparks.Length; k++)
                {
                    float age = Mathf.Repeat(Clock * 1.1f + k * 0.618f, 1f), lane = Hash(k, 341) - 0.5f;
                    r.Sparks[k].localPosition = r.At + new Vector3(-r.Side * (1f + 4f * Hash(k, 340)) * age, (4f + 5f * Hash(k, 342)) * age - 12f * age * age, 7f * lane * age);
                    r.Sparks[k].localScale = Vector3.one * (0.24f * pours * (1f - age));
                }
                Look.Fade(r.Glow, c * ((0.1f + 0.4f * hot) * seen), Color.black, 0.999f);
            }
            foreach (Item it in ash) it.T.localPosition += new Vector3(0.9f * Mathf.Sin(Clock * 1.3f + it.Pos.x), 0.7f * Mathf.Sin(Clock * 0.8f + it.Pos.x * 2f), 0f);
            Look.Fade(moon, run[1].Seen.Accent * (0.34f * Sight(run[1])), Color.black, 0.999f);
            foreach (MeshRenderer r in columns)
            {
                Color c = Color.Lerp(run[1].Seen.Fog, run[1].Seen.Accent, 0.4f);
                c.a = 0.55f * Sight(run[1]);
                Look.Fade(r, c, Color.black, 0.999f);
            }
            float breath = 1f + 0.1f * Mathf.Sin(Clock * 0.9f);
            Look.Fade(crownGlow, run[2].Seen.Accent * (0.42f * breath * Sight(run[2])), Color.black, 0.999f);
            Look.Fade(slopeGlow, run[2].Seen.Accent * (0.22f * Sight(run[2])), Color.black, 0.999f);
        }

        // ---------------------------------------------------------------- the way into the Quench: a sluice

        async void Sluice()
        {
            Transform g = Node("Sluice", Vector3.zero);
            await Slices.Breath;
            Mesh[] made = Bore((a, u) => 14.5f + 1.2f * Mathf.Abs(u - 0.5f), a => 88f, -11f, 11f, 48, 0.4f, 3, (a, r, face) => face == 0 ? 1 : r < 21f ? 2 : 0);
            var mats = new[] { stone, damp, metal };
            await Slices.Breath;
            for (int i = 0; i < 3; i++) if (made[i] != null) MeshKit.Child(g, "Dam", made[i], mats[i], Vector3.zero, Vector3.zero);
            // Buttresses up both faces, the ring's bolts, and the gate itself drawn up into its slot above.
            var c = new Cast(1f);
            foreach (float z in new[] { -13f, 13f })
            {
                await Slices.Breath;
                foreach (float x in new[] { -46f, -34f, -23f, 23f, 34f, 46f })
                    for (int k = 0; k < 4; k++) c.Box(stone, x, -30f + 20f * k, z, 3.4f, 20.4f, 6f - 1.2f * k);
                for (int k = 0; k < 24; k++) { float a = k * Tunnel.TwoPi / 24f; c.Of(metal).Lump(new Vector3(Mathf.Cos(a) * 18.4f, Mathf.Sin(a) * 18.4f, Mathf.Sign(z) * 11.6f), Vector3.one * 0.7f, Quaternion.identity, 0f, 8, 5); }
                c.Box(metal, 0f, 25f, z, 27f, 11f, 1.6f);
                for (int k = 0; k < 6; k++) c.Box(damp, -11f + 4.4f * k, 25f, z + Mathf.Sign(z) * 0.9f, 0.8f, 11f, 0.8f);
                for (int e = -1; e <= 1; e += 2) c.Pipe(metal, 0.7f, new Vector3(e * 8f, 29f, z), new Vector3(e * 8f, 60f, z)).Box(glint, e * 16.6f, 21f, z + Mathf.Sign(z) * 0.4f, 1.6f, 0.5f, 0.4f);
            }
            c.On(g);
            await Slices.Breath;
            Weld(g);
            await Slices.Breath;
            Portal(g);
        }

        // ---------------------------------------------------------------- the Quench

        async void Quench()
        {
            stone = Solid(t => t.Rock * 0.52f, 0.07f, Surface.Stone, 12f);
            damp = Solid(t => Color.Lerp(t.Rock * 0.38f, t.Background, 0.25f), 0.06f, Surface.Stone, 9f);
            metal = Solid(t => Color.Lerp(t.Rock, t.Fog, 0.2f) * 0.5f, 0.05f, Surface.Plate, 7f);
            water = Solid(t => Color.Lerp(t.Background, t.Accent, 0.16f), 0.4f);
            scale = Solid(t => Color.Lerp(t.Rock * 0.3f, new Color(0.13f, 0.1f, 0.1f), 0.5f), 0.05f, Surface.Plate, 5f);
            seared = Look.Cloud(Color.white, false);
            seared.SetTexture("_BaseMap", Texture2D.whiteTexture);
            glint = Shine(t => t.Accent * 1.3f);
            for (int s = -1; s <= 1; s += 2)
            {
                await Slices.Breath;
                float side = s;
                // Quays in steps, a wet foot to each, then the yards the towers stand in.
                Loft("Quay", Period, 20, r => new[]
                {
                    new Vector2(side * 19.4f, Bed - 2f), new Vector2(side * 19.4f, -18.6f), new Vector2(side * 24f, -18.2f), new Vector2(side * 24.4f, -15.6f), new Vector2(side * 24.8f, -11.4f),
                    new Vector2(side * 34f, -11f), new Vector2(side * 34.6f, -5.6f), new Vector2(side * 110f, -4.6f)
                }, new[] { stone, damp, metal }, (r, e) => e == 0 || e == 3 ? 1 : e == 5 ? 2 : 0, side);
            }
            await Slices.Breath;
            Loft("Water", Period, 10, r => new[] { new Vector2(-19.8f, Bed + 0.4f), new Vector2(0f, Bed + 0.45f), new Vector2(19.8f, Bed + 0.4f) }, new[] { water }, (r, e) => 0, 1f);
            await Slices.Breath;
            for (int i = 0; i < 8; i++) Tower(i);
            await Slices.Breath;
            for (int i = 0; i < 10; i++) Dip(i);
            await Slices.Breath;
            for (int i = 0; i < 5; i++) Spray(i);
            // Steam lying on the water and going over the quays.
            for (int i = 0; i < 24; i++)
            {
                await Slices.Breath;
                Transform t = Node("Steam", Vector3.zero);
                Item it = Stream(t, new Vector3(Mathf.Lerp(-24f, 24f, Hash(i, 200)), -19.5f, Back + (i + 0.5f) * Span / 24f));
                Smoke(it, t, Vector3.zero, new Vector3(3f, 3.4f, 0f), 6.5f + 3f * Hash(i, 201), 0.09f + 0.05f * Hash(i, 202), 0.3f, 2);
            }
        }

        /// <summary>A cooling tower on its slanted legs, drawn in at the waist, breathing steam.</summary>
        void Tower(int i)
        {
            float side = i % 2 * 2f - 1f, x = side * (39f + 7f * Hash(i, 210)), size = 0.85f + 0.3f * Hash(i, 211), high = 50f * size;
            Transform t = Node("Cooling Tower", Vector3.zero);
            Sculpt shell = new Sculpt(), rib = new Sculpt(), leg = new Sculpt(), lamp = new Sculpt();
            float Wide(float u) => size * (10.4f + 6.4f * Mathf.Pow(Mathf.Abs(u - 0.72f) / 0.72f, 1.7f) + (u > 0.72f ? 3.4f * (u - 0.72f) : 0f));
            var foot = new Vector3(x, -5f, 0f);
            var line = new Vector2[13];
            for (int k = 0; k <= 12; k++) line[k] = new Vector2(Wide(k / 12f), 5.4f + high * k / 12f);
            shell.Lathe(line, 26, foot, Quaternion.identity);
            foreach (int k in new[] { 0, 4, 8, 12 }) rib.Lathe(new[] { line[k] + new Vector2(0f, -0.5f), line[k] + new Vector2(0.6f, -0.4f), line[k] + new Vector2(0.6f, 0.4f), line[k] + new Vector2(0f, 0.5f) }, 26, foot, Quaternion.identity);
            for (int k = 0; k < 20; k++)
            {
                float a = k * Tunnel.TwoPi / 20f, b = a + Tunnel.TwoPi / 40f, c = a - Tunnel.TwoPi / 40f, r = line[0].x, w = r + 1.2f;
                Vector3 top = foot + new Vector3(Mathf.Cos(a) * r, 5.6f, Mathf.Sin(a) * r);
                leg.Beam(foot + new Vector3(Mathf.Cos(b) * w, -1f, Mathf.Sin(b) * w), top, 0.55f).Beam(foot + new Vector3(Mathf.Cos(c) * w, -1f, Mathf.Sin(c) * w), top, 0.55f);
                if (k % 5 == 0) lamp.Box(foot + new Vector3(Mathf.Cos(a) * (line[8].x + 0.8f), line[8].y, Mathf.Sin(a) * (line[8].x + 0.8f)), Vector3.one * 0.6f);
            }
            MeshKit.Child(t, "Shell", shell.Done("cooling tower"), stone, Vector3.zero, Vector3.zero);
            MeshKit.Child(t, "Ribs", rib.Done("tower ribs"), damp, Vector3.zero, Vector3.zero);
            MeshKit.Child(t, "Legs", leg.Done("tower legs"), damp, Vector3.zero, Vector3.zero);
            MeshKit.Child(t, "Lamps", lamp.Done("tower lamps"), glint, Vector3.zero, Vector3.zero);
            Item it = Aim(Stream(t, new Vector3(0f, 0f, Back + (i + 0.5f) * Span / 8f)));
            Smoke(it, t, foot + new Vector3(0f, high + 4f, 0f), new Vector3(9f, 17f, 0f), 13f * size, 0.08f, 0.55f, 5);
        }

        /// <summary>A plate on its gantry over the edge of the basin, going down into the water and coming up black.</summary>
        void Dip(int i)
        {
            float side = i % 2 * 2f - 1f;
            Transform t = Node("Quenching Frame", Vector3.zero);
            var c = new Cast(side);
            for (int e = -1; e <= 1; e += 2)
            {
                float z = e * 5.6f;
                c.Block(metal, 22f, -5f, z, 1.5f, 28f, 1.5f, 0.25f).Bar(metal, 22f, 8f, z, 15.6f, 9.4f, z, 0.9f).Bar(metal, 22f, 1.5f, z, 17f, 8.8f, z, 0.45f);
                for (int k = 0; k < 4; k++) c.Bar(damp, 21.4f, -17f + 6f * k, z, 22.6f, -11f + 6f * k, z, 0.3f);
            }
            c.Block(metal, 17.2f, 9.8f, 0f, 2f, 1.5f, 13.4f, 0.3f).Block(damp, 17.2f, 11.4f, 0f, 2.6f, 2f, 3.6f, 0.4f).Bar(metal, 22f, 8.6f, -5.6f, 22f, 8.6f, 5.6f, 0.6f);
            for (int k = 0; k < 3; k++) c.Box(damp, 22f, -8f + 5f * k, 0f, 0.4f, 0.4f, 11f);
            c.Box(glint, 16.1f, 9.8f, -4f, 0.14f, 0.3f, 1.2f);
            c.On(t);
            Weld(t);
            Transform hang = Mover(t, "Hoist", Vector3.zero);
            var h = new Cast(side);
            for (int e = -1; e <= 1; e += 2) h.Bar(metal, 17.2f, 17f, e * 2.8f, 17.2f, 0.2f, e * 2.8f, 0.16f).Box(metal, 17.2f, -0.2f, e * 2.8f, 0.9f, 1.1f, 0.7f);
            h.On(hang);
            Weld(hang);
            // The plate: as thick as a hand is long, bowed to her side, stiffened on the face you see. The heat lies over it.
            const int wide = 10, tall = 8;
            Vector3 P(int k, int j, float up)
            {
                float u = k * 2f / wide - 1f, v = j * 2f / tall - 1f, trim = 1f - 0.2f * Mathf.Pow(Mathf.Abs(v), 5f);
                return c.At(16.9f + 1.5f * u * u + 0.35f * v * v - up, -4.9f + 3.7f * v * (1f - 0.12f * Mathf.Pow(Mathf.Abs(u), 5f)), 4.9f * u * trim);
            }
            Sculpt p = new Sculpt(), ribs = new Sculpt();
            var fire = new List<Vector3>();
            var tint = new List<Color>();
            var tris = new List<int>();
            for (int j = 0; j <= tall; j++)
                for (int k = 0; k <= wide; k++)
                {
                    float u = k * 2f / wide - 1f, v = j * 2f / tall - 1f, hot = Mathf.Clamp01(1.12f - Mathf.Sqrt(u * u * 0.95f + v * v) - 0.16f * Hash(k * 11 + j, i + 330));
                    fire.Add(P(k, j, 0.07f));
                    Color at = Color.Lerp(new Color(0.42f, 0.03f, 0.01f), new Color(1f, 0.3f, 0.06f), Ease(0.05f, 0.5f, hot));
                    at = Color.Lerp(at, new Color(1f, 0.68f, 0.26f), Ease(0.5f, 1f, hot));
                    at.a = Ease(0f, 0.38f, hot);
                    tint.Add(at);
                    if (k == wide || j == tall) continue;
                    int n = j * (wide + 1) + k;
                    tris.AddRange(new[] { n, n + 1, n + wide + 2, n, n + wide + 2, n + wide + 1 });
                    p.Face(P(k, j, 0f), P(k + 1, j, 0f), P(k + 1, j + 1, 0f), P(k, j + 1, 0f), new Vector3(-side, 0f, 0f));
                    p.Face(P(k, j, -0.9f), P(k + 1, j, -0.9f), P(k + 1, j + 1, -0.9f), P(k, j + 1, -0.9f), new Vector3(side, 0f, 0f));
                }
            for (int k = 0; k < wide; k++) foreach (int j in new[] { 0, tall }) p.Face(P(k, j, 0f), P(k + 1, j, 0f), P(k + 1, j, -0.9f), P(k, j, -0.9f), new Vector3(0f, j == 0 ? -1f : 1f, 0f));
            for (int j = 0; j < tall; j++) foreach (int k in new[] { 0, wide }) p.Face(P(k, j, 0f), P(k, j + 1, 0f), P(k, j + 1, -0.9f), P(k, j, -0.9f), new Vector3(0f, 0f, k == 0 ? -1f : 1f));
            foreach (int k in new[] { 2, 5, 8 }) for (int j = 0; j < tall; j++) ribs.Beam(P(k, j, 0.25f), P(k, j + 1, 0.25f), 0.42f);
            foreach (int j in new[] { 2, 6 }) for (int k = 0; k < wide; k++) ribs.Beam(P(k, j, 0.2f), P(k + 1, j, 0.2f), 0.34f);
            for (int e = 0; e < 2; e++) ribs.Lump(P(2 + 6 * e, tall, -0.4f), new Vector3(0.5f, 0.9f, 0.7f), Quaternion.identity, 0f, 8, 5);
            MeshKit.Child(hang, "Plate", p.Done("armour plate"), scale, Vector3.zero, Vector3.zero);
            MeshKit.Child(hang, "Ribs", ribs.Done("plate ribs"), scale, Vector3.zero, Vector3.zero);
            var heat = new Mesh { name = "plate heat" };
            heat.SetVertices(fire);
            heat.SetColors(tint);
            heat.SetUVs(0, new Vector2[fire.Count]);
            heat.SetTriangles(tris, 0);
            heat.RecalculateNormals();
            heat.RecalculateBounds();
            var one = new Plate { T = hang, Seed = i * 3.1f, R = MeshKit.Child(hang, "Heat", heat, seared, Vector3.zero, Vector3.zero).GetComponent<MeshRenderer>() };
            one.Glow = Halo(hang, "Glow", c.At(16.6f, -4.4f, -1f), 17f, 15f);
            one.It = Aim(Stream(t, new Vector3(0f, 0f, Back + (i + 0.5f) * Span / 10f)));
            Smoke(one.It, t, c.At(17.4f, Bed + 1f, -1f), new Vector3(side * 3f, 15f, 0f), 8f, 0.3f, 0.85f, 5, one);
            Smoke(one.It, t, c.At(16f, Bed + 1.4f, -1f), new Vector3(-side * 3f, 3f, -2f), 5f, 0.5f, 0.7f, 3, one);
            plates.Add(one);
        }

        /// <summary>A main carried over the lane on an arch, letting water down at both ends of it.</summary>
        void Spray(int i)
        {
            Transform t = Node("Water Main", Vector3.zero);
            var arch = new Vector3[17];
            var r = new float[17];
            for (int k = 0; k < 17; k++) { float a = Mathf.PI * k / 16f; arch[k] = new Vector3(Mathf.Cos(a) * 28f, -6f + Mathf.Sin(a) * 33f, 0f); r[k] = 1.1f; }
            var s = new Sculpt();
            var trim = new Sculpt();
            s.Tube(arch, r, 9);
            for (int k = 1; k < 16; k += 2) { Vector3 along = (arch[k + 1] - arch[k - 1]).normalized; trim.Tube(new[] { arch[k] - along * 0.35f, arch[k] + along * 0.35f }, new[] { 1.55f, 1.55f }, 10); }
            for (int e = -1; e <= 1; e += 2) trim.Beam(new Vector3(e * 28f, -14f, 0f), new Vector3(e * 28f, -5f, 0f), 2.4f);
            MeshKit.Child(t, "Main", s.Done("water main"), metal, Vector3.zero, Vector3.zero);
            MeshKit.Child(t, "Flanges", trim.Done("main flanges"), damp, Vector3.zero, Vector3.zero);
            Item it = Aim(Stream(t, new Vector3(0f, 0f, Back + (i + 0.3f) * Span / 5f)));
            for (int e = -1; e <= 1; e += 2) Smoke(it, t, new Vector3(e * 21.5f, 13f, -0.4f), new Vector3(0f, -31f, 0f), 4.6f, 0.42f, 0.34f, 6);
        }

        /// <summary>The landmark of the Quench: the great stacks, standing in their own steam, the works' lights cold behind them.</summary>
        Transform Stacks()
        {
            Transform on = Node("The Stacks", Vector3.zero);
            const int tones = 8;
            var tone = new Material[tones];
            for (int i = 0; i < tones; i++) { float u = i / (tones - 1f); tone[i] = Distant(t => Color.Lerp(Color.Lerp(t.Background, t.Fog, 0.6f), Color.Lerp(t.Rock, t.Accent, 0.45f), 0.06f + 0.8f * u * u)); }
            Material lampFar = Distant(t => Color.Lerp(t.Accent, Color.white, 0.3f) * 1.3f);
            var light = new Vector3(0.75f, 0.3f, -0.5f);
            var lamps = new Sculpt();
            for (int n = 0; n < 4; n++)
            {
                float x = new[] { -8f, 31f, -47f, 74f }[n], size = new[] { 1f, 0.76f, 0.66f, 0.52f }[n], high = 74f * size, z = n * 5f;
                var body = new Sculpt();
                var line = new Vector2[15];
                for (int k = 0; k < 15; k++) { float u = k / 14f; line[k] = new Vector2(size * (15.5f + 9.5f * Mathf.Pow(Mathf.Abs(u - 0.74f) / 0.74f, 1.8f) + (u > 0.74f ? 6f * (u - 0.74f) : 0f)), high * u); }
                var foot = new Vector3(x, -17f, z);
                Vector3 P(int k, float a) => foot + new Vector3(Mathf.Cos(a) * line[k].x, line[k].y, Mathf.Sin(a) * line[k].x * 0.25f);
                const int round = 28;
                for (int k = 0; k < 14; k++)
                    for (int j = 0; j < round; j++)
                    {
                        float a = Mathf.PI + j * Mathf.PI / round, b = a + Mathf.PI / round, m = (a + b) * 0.5f;
                        body.Face(P(k, a), P(k, b), P(k + 1, b), P(k + 1, a), new Vector3(Mathf.Cos(m), 0f, Mathf.Sin(m)));
                    }
                Shaded(on, "Stack", body.Done("great stack"), tone, new Vector3(light.x, light.y, light.z * 0.25f), -0.05f * n);
                var legs = new Sculpt();
                for (int j = 0; j < 14; j++)
                {
                    float a = Mathf.PI + j * Mathf.PI / 14f, b = a + Mathf.PI / 28f;
                    legs.Beam(P(0, a), new Vector3(P(0, b).x, -26f, z - 2f), 1f * size).Beam(P(0, a + Mathf.PI / 14f), new Vector3(P(0, b).x, -26f, z - 2f), 1f * size);
                }
                MeshKit.Child(on, "Legs", legs.Done("stack legs"), tone[1], Vector3.zero, Vector3.zero);
                for (int k = 0; k < 3; k++) for (int j = 0; j < 5; j++) lamps.Box(P(4 + 5 * k, Mathf.PI * (1.1f + 0.2f * j)) + Vector3.back * 0.6f, Vector3.one * (0.9f * size));
                for (int k = 0; k < 4; k++) columns.Add(Part(on, "Plume", Look.CloudCard(k + n), cloud, foot + new Vector3(5f * k * size, high + (4f + 13f * k) * size, -1f), new Vector3(0f, 0f, 40f * k), new Vector3(20f + 5f * k, 15f + 3f * k, 1f) * size).GetComponent<MeshRenderer>());
            }
            // Sheds and pipe bridges low between them.
            var low = new Sculpt();
            for (int i = 0; i < 15; i++) { float x = -110f + 16f * i, h = 6f + 9f * Hash(i, 220); low.Box(new Vector3(x, -26f + h * 0.5f, -5f), new Vector3(11f + 5f * Hash(i, 221), h, 1f)).Beam(new Vector3(x, -26f, -5f), new Vector3(x, -18f + h, -5f), 0.8f); if (i % 2 == 0) lamps.Box(new Vector3(x + 2f, -23f + h * 0.5f, -5.7f), new Vector3(3f, 0.5f, 0.2f)); }
            low.Beam(new Vector3(-120f, -13f, -6f), new Vector3(120f, -13f, -6f), 1.4f);
            MeshKit.Child(on, "Sheds", low.Done("quench sheds"), tone[0], Vector3.zero, Vector3.zero);
            MeshKit.Child(on, "Lamps", lamps.Done("stack lamps"), lampFar, Vector3.zero, Vector3.zero);
            moon = Halo(on, "Cold Light", new Vector3(22f, 14f, 22f), 190f, 120f);
            return on;
        }

        // ---------------------------------------------------------------- the way out: a wall of old slag

        async void SlagWall()
        {
            Transform g = Node("Slag Wall", Vector3.zero);
            await Slices.Breath;
            Mesh[] made = Bore((a, u) => 14.4f + 2.6f * Mathf.Abs(Mathf.Sin(a * 3.5f + 2f * u)) + 2.5f * Mathf.Abs(u - 0.5f), a => 84f, -12f, 12f, 52, 3.4f, 3, (a, r, face) => face == 0 ? 2 : r < 24f ? 1 : 0);
            var mats = new[] { cinder, clinker, live };
            await Slices.Breath;
            for (int i = 0; i < 3; i++) if (made[i] != null) MeshKit.Child(g, "Slag", made[i], mats[i], Vector3.zero, Vector3.zero);
            // Old pours that ran down both faces and set there, one over another.
            var c = new Cast(1f);
            for (int i = 0; i < 34; i++)
            {
                await Slices.Breath;
                float a = i * 2.399f, big = 3f + 4f * Hash(i, 230), r = 16f + big * 1.25f + 16f * Hash(i, 231), z = i % 2 == 0 ? -13f : 13f;
                c.Of(i % 3 == 0 ? clinker : cinder).Lump(new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, z), new Vector3(big, big * 1.25f, 3f), Quaternion.Euler(0f, 0f, 12f * (Hash(i, 232) - 0.5f)), 0.14f, 11, 7);
            }
            for (int i = 0; i < 9; i++)
            {
                await Slices.Breath;
                float a = 0.35f + 0.3f * i, r = 21f + 5f * Hash(i, 233);
                var top = new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, -16.4f);
                c.Of(live).Tube(new[] { top, top + new Vector3(0.4f, -2.4f, -0.2f), top + new Vector3(0.1f, -5.5f, 0.2f) }, new[] { 0.5f, 0.4f, 0f }, 6, 0.5f);
            }
            c.On(g);
            await Slices.Breath;
            Weld(g);
            await Slices.Breath;
            Portal(g);
        }

        // ---------------------------------------------------------------- the Heaps

        async void Heaps()
        {
            cinder = Solid(t => t.Rock * 0.34f, 0.04f, Surface.Rock, 10f);
            clinker = Solid(t => Color.Lerp(t.Rock * 0.2f, t.Background, 0.3f), 0.04f, Surface.Rock, 7f);
            Material pale = Solid(t => Color.Lerp(t.Rock, new Color(0.55f, 0.46f, 0.36f), 0.4f) * 0.4f, 0.05f, Surface.Sand, 14f);
            live = Molten(0.72f, 7f, 0.9f);
            Material bright = Molten(0.45f, 5f, 1.6f);
            poured = Molten(0.2f, 4f, 1.9f);
            metal = Solid(t => Color.Lerp(t.Rock, t.Background, 0.3f) * 0.34f, 0.04f, Surface.Plate, 6f);
            stone = Solid(t => Color.Lerp(t.Rock, new Color(0.42f, 0.2f, 0.14f), 0.5f) * 0.36f, 0.04f, Surface.Stone, 8f);
            ember2 = Shine(t => t.Accent * 1.2f);
            const int rows = 44;
            for (int s = -1; s <= 1; s += 2)
            {
                await Slices.Breath;
                float side = s;
                // Tip upon tip: each a long slope at the angle cinder lies at, and a flat where the track once ran.
                float[] x = { 15.5f, 19f, 26f, 31f, 42f, 49f, 66f, 78f, 120f }, y = { Bed - 1f, -17f, -7f, -5.4f, 9f, 11f, 30f, 32f, 26f };
                Loft("Heap", Period, rows, r =>
                {
                    float u = r * Tunnel.TwoPi / rows;
                    var p = new Vector2[x.Length];
                    for (int k = 0; k < p.Length; k++)
                    {
                        float loose = Mathf.Min(1f, k * 0.35f);
                        p[k] = new Vector2(side * (x[k] + loose * (2.4f * Mathf.Sin(u * 2f + s + k * 0.4f) + 1.3f * Mathf.Sin(u * 5f + k) + 1.4f * Hash(r, k + 240))), y[k] + loose * (1.2f * Mathf.Sin(u * 3f + k * 0.7f - s) + 0.9f * Hash(r, k + 250)));
                    }
                    return p;
                }, new[] { cinder, clinker, pale, live }, (r, e) => e == 0 ? 3 : e == 2 || e == 4 || e == 6 ? 2 : e == 1 ? 1 : 0, side);
            }
            // The floor: slag that has skinned over, with one live channel winding down it.
            await Slices.Breath;
            Loft("Slag Field", Period, rows, r =>
            {
                float u = r * Tunnel.TwoPi / rows, mid = 5f * Mathf.Sin(u) + 1.6f * Mathf.Sin(u * 3f);
                return new[]
                {
                    new Vector2(-20f, Bed + 1.2f), new Vector2(-12f, Bed + 0.5f + 0.4f * Hash(r, 260)), new Vector2(mid - 3.4f - Hash(r, 261), Bed + 0.7f), new Vector2(mid - 1.5f - 0.7f * Hash(r, 262), Bed),
                    new Vector2(mid + 1.5f + 0.7f * Hash(r, 263), Bed), new Vector2(mid + 3.4f + Hash(r, 264), Bed + 0.7f), new Vector2(12f, Bed + 0.5f + 0.4f * Hash(r, 265)), new Vector2(20f, Bed + 1.2f)
                };
            }, new[] { clinker, live, bright }, (r, e) => e == 3 ? 2 : e == 2 || e == 4 ? 1 : 0, 1f);
            await Slices.Breath;
            for (int i = 0; i < 8; i++) Tip(i);
            await Slices.Breath;
            for (int i = 0; i < 14; i++) Cone(i);
            await Slices.Breath;
            for (int i = 0; i < 5; i++) Chimney(i);
            Mesh flake = MeshKit.Octa(0.5f, 0.12f, 0.5f);
            for (int i = 0; i < 50; i++)
            {
                await Slices.Breath;
                float size = 0.1f + 0.14f * Hash(i, 270);
                Transform t = Part(transform, "Ash", flake, i % 4 == 0 ? ember2 : pale, Vector3.zero, Vector3.zero, Vector3.one * size);
                ash.Add(Stream(t, Around(6.283f * Hash(i, 271), 15.5f + 12f * Hash(i, 272), Back + (i + 0.5f) * Span / 50f), new Vector3(60f, 90f, 40f), 1.1f + 0.3f * Hash(i, 273)));
            }
        }

        /// <summary>Crust with fire in its cracks: the darker, the more of it has set.</summary>
        Material Molten(float dark, float tile, float veins)
        {
            Material m = Solid(t => Color.Lerp(t.Accent, t.Rock * 0.3f, dark) * 0.5f, 0.3f, Surface.Molten, tile);
            m.SetColor(LightId, new Color(1f, 0.42f, 0.12f) * veins);
            return m;
        }

        /// <summary>A slag pot on the track along the top of the tip, turning over, and its load running down the slope.</summary>
        void Tip(int i)
        {
            float side = i % 2 * 2f - 1f;
            Transform t = Node("Slag Pot", Vector3.zero);
            var c = new Cast(side);
            const float rail = 11.6f, x = 33.6f;
            for (int e = -1; e <= 1; e += 2)
            {
                c.Bar(metal, x + e * 1.4f, rail, -13.6f, x + e * 1.4f, rail, 13.6f, 0.4f).Block(metal, x, rail + 1.6f, e * 3.4f, 3f, 2.4f, 0.9f, 0.3f);
                for (int k = 0; k < 2; k++) c.Bar(clinker, x + e * 1.4f, rail, -7f + 14f * k, x + e * 3.4f, -7f, -7f + 14f * k, 0.7f);
            }
            for (int k = 0; k < 7; k++) c.Box(clinker, x, rail - 0.3f, -12f + 4f * k, 4.4f, 0.3f, 0.7f);
            c.On(t);
            Weld(t);
            Transform pot = Mover(t, "Pot", c.At(x, rail + 3f, 0f));
            var p = new Sculpt();
            p.Lathe(new[] { new Vector2(0f, -2f), new Vector2(1.5f, -1.7f), new Vector2(2.7f, 1.4f), new Vector2(3f, 1.5f), new Vector2(3f, 1.9f), new Vector2(2.5f, 1.9f), new Vector2(1.4f, -1.2f) }, 16, Vector3.zero, Quaternion.identity);
            MeshKit.Child(pot, "Pot", p.Done("slag pot"), metal, Vector3.zero, Vector3.zero);
            // The run: it has built itself banks on the way down the slope, and goes between them under a broken crust.
            Sculpt bank = new Sculpt(), fire = new Sculpt();
            Vector2[] slope = { new Vector2(31f, -3f), new Vector2(28f, -3.7f), new Vector2(25.6f, -5.2f), new Vector2(23f, -9f), new Vector2(20.9f, -12.4f), new Vector2(19.4f, -15f) };
            for (int f = 0; f < 3; f++)
            {
                // One stream as far as the brow, then two or three fingers, none of them the same length.
                const int steps = 14;
                float from = f == 0 ? 0f : 0.34f, to = f == 0 ? 1f : 0.62f + 0.36f * Hash(i, f + 350), aim = f == 0 ? 0f : f == 1 ? 5.5f : -5f;
                var line = new[] { -3.2f, -1.9f, -1.25f, -0.95f, 0f, 0.95f, 1.25f, 1.9f, 3.2f };
                var lift = new[] { -4.5f, 0.2f, 0.75f, 0.25f, 0.42f, 0.25f, 0.75f, 0.2f, -4.5f };
                Vector3 Q(int k, int j)
                {
                    float u = Mathf.Lerp(from, to, k / (float)steps), at = u * (slope.Length - 1.001f), own = k / (float)steps;
                    int n = (int)at;
                    Vector2 a = slope[n], b = slope[n + 1], p2 = Vector2.Lerp(a, b, at - n), way = (b - a).normalized, up = new Vector2(way.y, -way.x);
                    float w = (f == 0 ? 1.15f : 0.8f) * (0.65f + 0.6f * Hash(k, i * 3 + f + 351)) * (k == steps ? 0.3f : 1f), z = aim * own * (0.5f + 0.5f * own) + 1.3f * Mathf.Sin(u * 8f + i * 2f + f) * u;
                    p2 += up * (lift[j] * (j == 0 || j == 8 ? 1f : 0.7f + 0.6f * Hash(k * 9 + j, i + 352)));
                    return c.At(p2.x, p2.y, z + line[j] * w);
                }
                for (int k = 0; k < steps; k++)
                    for (int j = 0; j < 8; j++)
                    {
                        bool hot = j > 2 && j < 5 && (k < steps - 1) && Hash(k * 5 + f, i + 353) > 0.1f;
                        (hot ? fire : bank).Face(Q(k, j), Q(k, j + 1), Q(k + 1, j + 1), Q(k + 1, j), new Vector3(-side, 0.7f, (j - 3.5f) * 0.5f));
                    }
                bank.Lump(Q(steps, 4), new Vector3(1.3f, 1.1f, 1.8f), Quaternion.Euler(0f, 40f * f, 0f), 0.25f, 9, 6);
            }
            MeshKit.Child(t, "Banks", bank.Done("slag banks"), clinker, Vector3.zero, Vector3.zero);
            var pour = new Sculpt();
            pour.Tube(new[] { Vector3.zero, new Vector3(-side * 0.3f, -3f, 0.2f), new Vector3(-side * 0.1f, -7f, -0.2f), new Vector3(0f, -14.6f, 0f) }, new[] { 0.95f, 0.6f, 0.42f, 0.7f }, 8);
            var one = new Run { Pot = pot, Side = side, Seed = i * 3.7f, At = c.At(29.8f, -2.4f, 0f), Sparks = new Transform[9], R = MeshKit.Child(t, "Run", fire.Done("slag run"), live, Vector3.zero, Vector3.zero).GetComponent<MeshRenderer>() };
            one.Fall = MeshKit.Child(t, "Pour", pour.Done("slag pour"), poured, c.At(29.8f, rail + 0.4f, 0f), Vector3.zero).GetComponent<MeshRenderer>();
            for (int k = 0; k < one.Sparks.Length; k++) one.Sparks[k] = Part(t, "Spark", MeshKit.Octa(0.5f, 0.5f, 0.5f), ember2, one.At, Vector3.zero, Vector3.zero);
            one.Glow = Halo(t, "Glow", c.At(25f, -5f, -4f), 34f, 26f);
            one.It = Aim(Stream(t, new Vector3(0f, 0f, Back + (i + 0.5f) * Span / 8f)));
            runs.Add(one);
            Smoke(one.It, t, c.At(27f, 4f, -1f), new Vector3(5f, 17f, 0f), 7f, 0.12f, 0.4f, 3);
        }

        /// <summary>Slag that boiled up through the field and set in rings, one on another.</summary>
        void Cone(int i)
        {
            float side = i % 2 * 2f - 1f, big = 1.5f + 1.5f * Hash(i, 290), x = side * (15f + big + 3f * Hash(i, 291));
            Transform t = Node("Slag Cone", Vector3.zero);
            Sculpt s = new Sculpt(), hotSeam = new Sculpt();
            int rings = 4 + (int)(5f * Hash(i, 292));
            for (int k = 0; k < rings; k++)
            {
                float u = k / (float)rings, w = big * (1.5f - 0.95f * u);
                var at = new Vector3(x + side * 0.25f * k, Bed + 0.8f + 1.25f * k, 0.5f * Mathf.Sin(k * 2f + i));
                s.Lump(at, new Vector3(w, 0.85f, w * 1.15f), Quaternion.Euler(0f, 60f * k, 6f * (Hash(i, k + 293) - 0.5f)), 0.13f, 11, 6);
                if (k % 2 == 0) hotSeam.Lathe(new[] { new Vector2(w * 0.86f, 0.5f), new Vector2(w * 0.84f, 0.72f) }, 11, at, Quaternion.identity);
            }
            MeshKit.Child(t, "Cone", s.Done("slag cone"), i % 3 == 0 ? cinder : clinker, Vector3.zero, Vector3.zero);
            MeshKit.Child(t, "Seams", hotSeam.Done("cone seams"), ember2, Vector3.zero, Vector3.zero);
            Item it = Aim(Stream(t, new Vector3(0f, 0f, Back + (i + 0.6f * Hash(i, 294)) * Span / 14f)));
            if (i % 3 == 0) Smoke(it, t, new Vector3(x, Bed + 1.4f * rings, 0f), new Vector3(3f, 13f, 0f), 3.6f, 0.16f, 0.45f, 4);
        }

        /// <summary>A chimney of the first works, half buried when the tips grew round it.</summary>
        void Chimney(int i)
        {
            float side = i % 2 * 2f - 1f, x = side * (47f + 9f * Hash(i, 300)), lean = side * (1f + 5f * Hash(i, 301)), high = 34f + 18f * Hash(i, 302);
            Transform t = Node("Dead Chimney", Vector3.zero);
            Sculpt s = new Sculpt(), band = new Sculpt();
            Vector3 On(float u) => new Vector3(x + lean * u, 4f + high * u, 0f);
            s.Tube(new[] { On(0f), On(0.5f), On(1f) }, new[] { 4.2f, 3.4f, 2.8f }, 14);
            foreach (float u in new[] { 0.3f, 0.62f, 0.95f }) band.Tube(new[] { On(u - 0.012f), On(u + 0.012f) }, new[] { 4.6f - 1.5f * u, 4.6f - 1.5f * u }, 14);
            // Its lip broken away on one side.
            for (int k = 0; k < 7; k++) { float a = k * 0.6f; s.Box(On(1f) + new Vector3(Mathf.Cos(a) * 2.3f, 0.9f + 0.7f * Hash(i, k + 303), Mathf.Sin(a) * 2.3f), new Vector3(1.3f, 2.4f, 1.3f), Quaternion.Euler(0f, -a * Mathf.Rad2Deg, 0f)); }
            MeshKit.Child(t, "Chimney", s.Done("dead chimney"), stone, Vector3.zero, Vector3.zero);
            MeshKit.Child(t, "Bands", band.Done("chimney bands"), metal, Vector3.zero, Vector3.zero);
            Aim(Stream(t, new Vector3(0f, 0f, Back + (i + 0.4f) * Span / 5f)));
        }

        /// <summary>The landmark of the Heaps: a mountain made of nothing but slag, with fire running down it from the tip at its top.</summary>
        Transform Mountain()
        {
            Transform on = Node("Slag Mountain", Vector3.zero);
            const int tones = 7, across = 46, up = 18;
            var tone = new Material[tones];
            for (int i = 0; i < tones; i++) { float u = i / (tones - 1f); tone[i] = Distant(t => Color.Lerp(Color.Lerp(t.Background, t.Fog, 0.5f), Color.Lerp(t.Rock, t.Accent, 0.4f), 0.04f + 0.75f * u * u)); }
            Material fresh = Distant(t => Color.Lerp(t.Accent, new Color(1f, 0.85f, 0.45f), 0.4f) * 1.35f), old = Distant(t => t.Accent * new Color(0.62f, 0.3f, 0.2f));
            const float peak = 62f;
            // Gullied like any heap of loose stuff, steeper toward the top, with a second shoulder behind to the left.
            float High(float x)
            {
                float a = peak * Mathf.Pow(Mathf.Clamp01(1f - Mathf.Abs(x - 6f) / 92f), 1.25f), b = 40f * Mathf.Pow(Mathf.Clamp01(1f - Mathf.Abs(x + 66f) / 60f), 1.1f);
                return Mathf.Max(a, b);
            }
            Vector3 P(int i, int k)
            {
                float x = Mathf.Lerp(-130f, 130f, i / (float)across), v = k / (float)up, gully = Mathf.Abs(Mathf.Sin(i * 1.9f + 0.7f * Mathf.Sin(k * 0.5f)));
                return new Vector3(x + 1.6f * (Hash(i * 31 + k, 310) - 0.5f), -28f + High(x) * v * (0.96f + 0.05f * Hash(i, 311)), -15f * (1f - v) - 3.4f * gully * (1f - 0.6f * v));
            }
            var body = new Sculpt();
            for (int i = 0; i < across; i++)
                for (int k = 0; k < up; k++) body.Face(P(i, k), P(i + 1, k), P(i + 1, k + 1), P(i, k + 1), new Vector3(0f, 0.4f, -1f));
            Shaded(on, "Mountain", body.Done("slag mountain"), tone, new Vector3(-0.7f, 0.55f, -0.45f), -0.04f);
            // Runs from the crown. No two are alike: they wander, swell, pinch out, and darken as they go down.
            var heat = new[] { fresh, Distant(t => t.Accent * 1.05f), Distant(t => t.Accent * new Color(0.72f, 0.42f, 0.3f)), old };
            var runs3 = new[] { new Sculpt(), new Sculpt(), new Sculpt(), new Sculpt() };
            Sculpt bank = new Sculpt(), raft = new Sculpt();
            void Flow(float x0, float v0, float x1, float v1, float wide, float cool, int seed)
            {
                const int steps = 30;
                Vector3 At(int k, float e)
                {
                    float u = k / (float)steps, v = Mathf.Lerp(v0, v1, u) - 0.012f * Hash(k, seed + 321), swell = 0.5f + 0.5f * Mathf.Sin(u * 11f + seed * 2.1f);
                    float x = Mathf.Lerp(x0, x1, u * (0.55f + 0.45f * u)) + (3.4f * Mathf.Sin(u * 6f + seed) + 1.2f * Mathf.Sin(u * 15f + seed * 3f)) * Mathf.Min(1f, u * 2.5f);
                    float w = wide * (0.25f + 1.5f * swell * swell + 0.7f * u) * (0.7f + 0.6f * Hash(k * 3 + (e < 0f ? 1 : 0), seed + 320)) * Ease(1f, 0.86f, u);
                    return new Vector3(x + e * w, -28f + High(x) * v, -15f * (1f - v) - 5.4f);
                }
                for (int k = 0; k < steps; k++)
                {
                    float u = k / (float)steps;
                    Vector3 back = Vector3.forward * 0.4f;
                    bank.Face(At(k, -2.1f) + back, At(k, 2.1f) + back, At(k + 1, 2.1f) + back, At(k + 1, -2.1f) + back, Vector3.back);
                    int glow = Mathf.Clamp((int)(4f * (cool + (1f - cool) * u) + 1.1f * (Hash(k / 2, seed + 322) - 0.5f)), 0, 3);
                    runs3[Mathf.Min(3, glow + 1)].Face(At(k, -1f), At(k, 1f), At(k + 1, 1f), At(k + 1, -1f), Vector3.back);
                    if (Hash(k, seed + 323) > 0.2f) runs3[glow].Face(At(k, -0.45f) + Vector3.back * 0.3f, At(k, 0.5f) + Vector3.back * 0.3f, At(k + 1, 0.45f) + Vector3.back * 0.3f, At(k + 1, -0.5f) + Vector3.back * 0.3f, Vector3.back);
                    // Crust that has set on it and is riding down.
                    if (Hash(k, seed + 324) > 0.62f) raft.Lump(At(k, 1.2f * (Hash(k, seed + 325) - 0.5f)) + Vector3.back * 0.5f, new Vector3(0.5f + 0.9f * wide * Hash(k, seed + 326), 0.5f, 0.2f), Quaternion.Euler(0f, 0f, 50f * (Hash(k, seed + 327) - 0.5f)), 0.25f, 7, 4);
                }
            }
            Flow(6f, 0.97f, -24f, 0.02f, 1.1f, 0f, 1); Flow(-1f, 0.6f, 9f, 0.16f, 0.65f, 0.35f, 2); Flow(9f, 0.93f, 41f, 0.04f, 0.9f, 0.12f, 4);
            Flow(24f, 0.5f, 22f, 0.12f, 0.5f, 0.5f, 5); Flow(-66f, 0.95f, -52f, 0.12f, 0.75f, 0.4f, 6); Flow(-14f, 0.36f, -42f, 0.05f, 0.5f, 0.55f, 8);
            for (int k = 0; k < 4; k++) MeshKit.Child(on, "Runs", runs3[k].Done("mountain runs"), heat[k], Vector3.zero, Vector3.zero);
            MeshKit.Child(on, "Banks", bank.Done("mountain banks"), tone[0], Vector3.zero, Vector3.zero);
            MeshKit.Child(on, "Crust", raft.Done("mountain crust"), tone[1], Vector3.zero, Vector3.zero);
            // The tipping boom at the summit, black against the glow, and the trestle that climbs to it.
            var iron = new Sculpt();
            Vector3 top = new Vector3(6f, peak - 28.5f, -6f);
            iron.Beam(top + new Vector3(13f, -8f, 0f), top + new Vector3(-13f, 11f, 0f), 1.1f).Beam(top + new Vector3(4f, -4f, 0f), top + new Vector3(6f, 16f, 0f), 1f).Beam(top + new Vector3(6f, 16f, 0f), top + new Vector3(-12f, 11f, 0f), 0.4f).Beam(top + new Vector3(6f, 16f, 0f), top + new Vector3(20f, -10f, 0f), 0.4f);
            for (int k = 0; k < 13; k++)
            {
                float x = 12f + 6.5f * k, y = -28f + High(x);
                iron.Beam(new Vector3(x, y - 3f, -4f), new Vector3(x, y + 3.4f, -4f), 0.55f).Beam(new Vector3(x, y + 3.4f, -4f), new Vector3(x + 6.5f, -28f + High(x + 6.5f) + 3.4f, -4f), 0.7f).Beam(new Vector3(x, y - 1f, -4f), new Vector3(x + 6.5f, -28f + High(x + 6.5f) + 3.4f, -4f), 0.3f);
            }
            MeshKit.Child(on, "Trestle", iron.Done("summit trestle"), tone[0], Vector3.zero, Vector3.zero);
            crownGlow = Halo(on, "Crown Glow", new Vector3(5f, peak - 26f, 12f), 110f, 78f);
            slopeGlow = Halo(on, "Slope Glow", new Vector3(-4f, -6f, -23f), 90f, 60f);
            return on;
        }
    }
}
