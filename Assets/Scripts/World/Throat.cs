using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// The last gorge (RSG-T254, stage 97): a belt of asteroids drawn out into a rope and wound down to the machine, hot from grinding
    /// on itself. In the Winding the walls are three great arms of rock twisting round the lane with the melt showing between them
    /// and boulders turning over in it. In the Shear two faces of the gorge slide past each other, slab on slab, white where
    /// they touch. At the Lip the walls come apart into streams of rubble, and between them is the machine itself: three rings turning
    /// round one small captive star.
    /// </summary>
    public sealed class Throat : Parted
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() => Biomes.Add<Throat>(Scenery.Throat, new Biome
        {
            FogStart = 30f, FogEnd = 162f, Natural = Kin.Rock, Beams = Kin.Rock, Room = 12f,
            Round = new Surrounds.Place { Banks = 22, Thick = 0.2f, Size = 26f, Tint = 0.3f }
        });

        const float Period = Span * 0.5f, Clearing = 15f;

        protected override int PartOf(int stage) => 0;
        protected override Variant[] Variants() => new[]
        {
            new Variant { Name = "The Winding", Rows = Winds, Air = WindsAir, Landmark = Maw, Moves = Grind, Closed = true },
            new Variant { Name = "The Shear", Rows = Shear, Air = ShearAir, Landmark = Cleft, Moves = Grind, Closed = true, Gate = Choke },
            new Variant { Name = "The Lip", Rows = Lip, Air = LipAir, Landmark = Machine, Moves = Rings, Gate = Choke, Look = t => { t.Fog *= 0.55f; t.Background *= 0.6f; t.FogStart += 16f; t.FogEnd += 24f; } }
        };

        readonly Material[] rock = new Material[4];
        Material melt, crust, white, ember, spark;
        Material[] tones, heat, metal;

        protected override void Mix()
        {
            for (int i = 0; i < rock.Length; i++)
            {
                float u = i / (rock.Length - 1f);
                rock[i] = Solid(t => Color.Lerp(t.Rock * 0.34f, Color.Lerp(t.Rock, t.Accent, 0.12f) * 0.62f, u), 0.05f + 0.09f * u, Surface.Rock, 38f - 6f * i);
                rock[i].SetFloat("_Calm", 2f);
            }
            melt = Veined(Solid(t => Color.Lerp(t.Rock, new Color(0.8f, 0.16f, 0.03f), 0.7f) * 0.5f, 0.5f, Surface.Molten, 17f), t => Color.Lerp(new Color(1f, 0.3f, 0.06f), t.Accent, 0.45f) * 1.3f);
            crust = Veined(Solid(t => t.Rock * 0.3f, 0.06f, Surface.Molten, 11f), t => Color.Lerp(new Color(1f, 0.26f, 0.05f), t.Accent, 0.3f) * 0.8f);
            white = Shine(t => Color.Lerp(t.Accent, Color.white, 0.5f) * 1.5f);
            ember = Shine(t => Color.Lerp(new Color(1f, 0.3f, 0.06f), t.Accent, 0.35f) * 1.1f);
            spark = Shine(t => Color.Lerp(t.Accent, Color.white, 0.3f) * 1.5f);
            tones = Tones(9, (t, u) => Color.Lerp(Color.Lerp(t.Background, t.Fog, 0.4f), Color.Lerp(Color.Lerp(t.Rock, new Color(1f, 0.35f, 0.1f), 0.5f), t.Accent, 0.4f * u), u * (0.3f + 0.65f * u)));
            heat = Tones(5, (t, u) => Color.Lerp(new Color(0.75f, 0.13f, 0.03f), Color.Lerp(t.Accent, Color.white, 0.6f) * 1.5f, u));
            metal = Tones(8, (t, u) => Color.Lerp(Color.Lerp(t.Background, new Color(0.05f, 0.05f, 0.07f), 0.5f), Color.Lerp(new Color(0.55f, 0.52f, 0.5f), t.Accent, 0.45f), u * (0.25f + 0.7f * u)));
        }

        // ---------------------------------------------------------------- the winding

        /// <summary>Three arms twist round the lane; this is how far out the rock is at an angle and a place along them, and how near an arm's crest.</summary>
        static float Arm(float a, float z, out float crest)
        {
            float u = z / Period * Tunnel.TwoPi, k = Mathf.Sin(a * 3f - u * 3f);
            crest = 0.5f + 0.5f * k;
            float lumps = 1.5f * Mathf.Sin(a * 7f - u * 2f + 1f) + 1.1f * Mathf.Sin(a * 5f + u * 6f);
            return Mathf.Max(Clearing, 24.5f - 7.4f * Mathf.Pow(crest, 0.7f) + lumps * (0.5f + 0.5f * crest));
        }

        async void Winds()
        {
            const int rows = 44, around = 44;
            float step = Period / rows;
            await Slices.Breath;
            Loft("Arms", Period, rows, r =>
            {
                var p = new Vector2[around + 1];
                for (int k = 0; k <= around; k++)
                {
                    // Broken, not turned: every corner is pushed out by its own amount.
                    float a = k % around * Tunnel.TwoPi / around, f = Arm(a, r * step, out _) + 1.7f * Hash(k % around, r + 5);
                    p[k] = new Vector2(Mathf.Cos(a) * f, Mathf.Sin(a) * f);
                }
                return p;
            }, new[] { rock[0], rock[1], rock[2], rock[3], crust, melt }, (r, e) =>
            {
                Arm((e + 0.5f) * Tunnel.TwoPi / around, (r + 0.5f) * step, out float crest);
                float h = Hash(r / 2 * 7 + e / 2, 6);
                return crest < 0.1f ? 5 : crest < 0.24f + 0.12f * h ? 4 : Mathf.Clamp((int)(crest * 3.4f + 1.4f * (h - 0.5f)), 0, 3);
            }, 1f);
            // Boulders caught in the grooves between the arms, still turning over in the melt.
            var kinds = new[] { Boulder(0), Boulder(1), Boulder(2), Boulder(3) };
            for (int i = 0; i < 54; i++)
            {
                await Slices.Breath;
                float z = (i + 0.5f) * Span / 54f, size = 0.8f + 1.9f * Hash(i, 12) * Hash(i, 13);
                float a = z / Period * Tunnel.TwoPi + (i % 3) * Tunnel.TwoPi / 3f - Mathf.PI / 6f + 0.3f * (Hash(i, 14) - 0.5f);
                Transform t = Raised(kinds[i % 4]);
                t.localScale = Vector3.one * size;
                Stream(t, Around(a, 22f - 0.4f * size, Back + z), new Vector3(30f, 50f, 20f) * (Hash(i, 15) - 0.5f) * 1.4f);
            }
            Embers(40);
        }
        static float AnyTurn(int i) => i * 2.39996f;

        /// <summary>A boulder split by the heat: rough facets, with bright cracks standing in its shadowed side.</summary>
        Made Boulder(int seed)
        {
            var c = new Cast();
            Random.State was = Random.state;
            Random.InitState(97 + seed);
            c[seed % 2 == 0 ? rock[2] : crust].Lump(Vector3.zero, new Vector3(1.9f, 1.4f, 1.6f), Quaternion.Euler(0f, 40f * seed, 20f), 0.22f, 8, 6);
            for (int i = 0; i < 3; i++) c[rock[1 + i % 3]].Lump(new Vector3(Mathf.Cos(i * 2.2f + seed), 0.4f * i - 0.4f, Mathf.Sin(i * 2.2f + seed)) * 1.2f, new Vector3(0.9f, 0.7f, 0.8f), Quaternion.Euler(30f * i, 70f * i, 0f), 0.24f, 6, 4);
            Random.state = was;
            for (int i = 0; i < 4; i++)
            {
                // A crack runs over the rock in short straight pieces and comes to a point.
                float a = i * 1.6f + seed;
                Vector3 On(float u) { var d = new Vector3(Mathf.Cos(a + u * 0.8f), -0.5f + u, Mathf.Sin(a + u * 0.8f + 0.2f * Mathf.Sin(u * 9f))).normalized; return Vector3.Scale(d, new Vector3(1.96f, 1.46f, 1.66f)); }
                c[ember].Tube(new[] { On(0f), On(0.3f), On(0.6f), On(0.9f) }, new[] { 0f, 0.09f, 0.06f, 0f }, 4);
            }
            return c.Done("hot boulder");
        }

        /// <summary>Sparks pulled down the gorge past you, long and thin.</summary>
        void Embers(int n)
        {
            for (int i = 0; i < n; i++)
                Stream("Spark", MeshKit.Octa(0.05f, 0.05f, 1f), spark, Around(AnyTurn(i) + 1f, 11.5f + 5f * Hash(i, 17), Back + (i + Hash(i, 18)) * Span / n), Vector3.zero, Vector3.one * (0.8f + 1.2f * Hash(i, 19)), default, 1.5f + 0.9f * Hash(i, 20));
        }

        async void WindsAir()
        {
            for (int i = 0; i < 24; i++)
            {
                await Slices.Breath;
                // The melt lights the hollows between the arms.
                float z = i * Span / 24f, u = Mathf.Repeat(z, Period) / Period * Tunnel.TwoPi, a = u + (i % 3) * Tunnel.TwoPi / 3f - Mathf.PI / 6f;
                Wisp(true, i, Around(a, 20f, z), new Vector3(0f, 0f, a * Mathf.Rad2Deg), new Vector2(13f, 19f), 0.26f, t => Color.Lerp(new Color(1f, 0.28f, 0.06f), t.Accent, 0.3f));
            }
        }

        readonly List<MeshRenderer> fires = new List<MeshRenderer>();
        void Grind(float dt, float speed)
        {
            foreach (MeshRenderer f in fires) Lit(f, Color.Lerp(new Color(1f, 0.4f, 0.12f), Shown.Accent, 0.5f), 0.42f + 0.06f * Mathf.Sin(Clock * 2.3f) * Mathf.Sin(Clock * 1.1f));
            foreach (var s in slabs)
            {
                // A slab holds, slips a man's height all at once, and holds again.
                float at = Clock / 2.6f + s.Value;
                float u = at - Mathf.Floor(at);
                s.Key.localPosition = new Vector3(0f, 0f, 2.4f * (Mathf.Floor(at) % 2f == 0f ? Ease(0f, 0.16f, u) : 1f - Ease(0f, 0.16f, u)));
            }
            if (whirl != null) whirl.localRotation = Quaternion.Euler(0f, 0f, -Clock * 14f);
        }
        Transform whirl;

        /// <summary>The Maw: the arms closing in on each other far down, wound tight, with the glare of the machine behind.</summary>
        Transform Maw()
        {
            Transform end = Node("The Maw", Vector3.zero);
            whirl = Joint(end, Vector3.zero);
            const int around = 60, rings = 16;
            var kits = new MeshKit[tones.Length];
            var hot = new MeshKit[heat.Length];
            Vector3 P(int i, int k)
            {
                float a = k % around * Tunnel.TwoPi / around, r = 6.4f * Mathf.Pow(1.19f, i), arm = Mathf.Sin(a * 3f + i * 0.62f);
                return new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * (r * (1f + 0.05f * (Hash(k % around, i + 30) - 0.5f))) + Vector3.back * (0.35f * r + 2.2f * arm * Mathf.Min(1f, r / 20f));
            }
            for (int i = 0; i < rings; i++)
                for (int k = 0; k < around; k++)
                {
                    float a = (k + 0.5f) * Tunnel.TwoPi / around, arm = 0.5f + 0.5f * Mathf.Sin(a * 3f + (i + 0.5f) * 0.62f), near = Mathf.Exp(-i / 5.5f), h = Hash(k / 2, i + 31);
                    if (arm < 0.2f + 0.1f * h) { int m = Mathf.Clamp((int)((near * 1.1f + 0.25f * (0.3f - arm)) * heat.Length), 0, heat.Length - 1); (hot[m] ??= new MeshKit()).Quad(P(i, k), P(i, k + 1), P(i + 1, k + 1), P(i + 1, k), Vector3.back); }
                    else { int m = Mathf.Clamp((int)((0.8f * near + 0.3f * (1f - arm) * near + 0.16f * h) * tones.Length), 0, tones.Length - 1); (kits[m] ??= new MeshKit()).Quad(P(i, k), P(i, k + 1), P(i + 1, k + 1), P(i + 1, k), Vector3.back); }
                }
            for (int i = 0; i < kits.Length; i++) if (kits[i] != null) MeshKit.Child(whirl, "Arms", kits[i].Build("maw arms"), tones[i], Vector3.zero, Vector3.zero);
            for (int i = 0; i < hot.Length; i++) if (hot[i] != null) MeshKit.Child(whirl, "Melt", hot[i].Build("maw melt"), heat[i], Vector3.zero, Vector3.zero);
            for (int i = 0; i < 3; i++) Part(end, "Glare", MeshKit.Prism(28, 1f, 0.02f), heat[2 + i], new Vector3(0f, 0f, 1f - i * 0.4f), Vector3.zero, Vector3.one * (7f - 2f * i));
            fires.Add(Flare(end, new Vector3(0f, 0f, -14f), new Vector3(46f, 46f, 1f)));
            return end;
        }

        // ---------------------------------------------------------------- the shear

        readonly List<KeyValuePair<Transform, float>> slabs = new List<KeyValuePair<Transform, float>>();

        /// <summary>
        /// Slabs of the right-hand face: thick beds of rock standing nearly on end, stepped one behind another, broken along the top,
        /// with a white seam between two that are still moving.
        /// </summary>
        Made Slab(int kind)
        {
            var c = new Cast();
            const float half = Span / 22f;
            float y = -34f;
            for (int i = 0; y < 40f; i++)
            {
                float tall = 4.5f + 5f * Hash(i, kind + 40), mid = y + tall * 0.5f;
                // Held back round the lane, leaning in over it higher up and under it below.
                float clear = Mathf.Abs(mid) < 21f ? Mathf.Sqrt(Mathf.Max(0f, 21f * 21f - mid * mid)) * 0.76f : 0f, x = Mathf.Max(clear, 16.4f - 0.16f * Mathf.Abs(mid)) + 1.8f * Hash(i, kind + 41);
                const int cuts = 3;
                for (int k = 0; k < cuts; k++)
                {
                    float z0 = -half + k * half * 2f / cuts, step = 1.3f * Hash(i * 3 + k, kind + 42), deep = 9f;
                    c[rock[(i + (Hash(i, k + kind + 43) > 0.6f ? 1 : 0)) % 4]].Box(new Vector3(x + step + deep * 0.5f, mid, z0 + half / cuts), new Vector3(deep, tall - 0.34f, half * 2f / cuts - 0.1f), Quaternion.Euler(3f * (Hash(i, k + 44) - 0.5f), 7f * (Hash(i, k + 45) - 0.5f), 2f * (Hash(k, i + 46) - 0.5f)));
                    // Pieces hanging off its lower edge.
                    if (Hash(i + k * 5, kind + 47) > 0.45f) c[rock[3]].Lump(new Vector3(x + step + 0.6f, y + 0.5f, z0 + half / cuts), new Vector3(0.9f, 0.7f, 1.8f), Quaternion.Euler(0f, 0f, 20f), 0.24f, 6, 4);
                }
                bool alive = Hash(i, kind + 48) > 0.42f;
                c[alive ? white : ember].Box(new Vector3(x + 5.2f, y + tall, 0f), new Vector3(8.2f, alive ? 0.26f : 0.34f, half * 2f));
                c[melt].Box(new Vector3(x + 6.4f, y + tall, 0f), new Vector3(9f, 0.5f, half * 2f));
                y += tall;
            }
            return c.Done("sheared slabs");
        }

        async void Shear()
        {
            Made[] kinds = { Slab(0), Slab(1), Slab(2), Slab(3) };
            const int bays = 11;
            await Slices.Breath;
            for (int i = 0; i < bays; i++)
                for (int s = -1; s <= 1; s += 2)
                {
                    Item it = Stand(new Made { Name = "Slabs" }, new Vector3(0f, 0f, (i + (s > 0 ? 0.5f : 0f)) * Span / bays), s > 0 ? 0f : 180f);
                    Transform t = Joint(it.T, Vector3.zero);
                    Raised(kinds[(i * 3 + (s > 0 ? 0 : 1)) % 4], t);
                    slabs.Add(new KeyValuePair<Transform, float>(t, Hash(i, s + 50) * 2f));
                }
            // The cleft goes on down under you, to the melt it is grinding out.
            await Slices.Breath;
            Loft("Root", Period, 22, r =>
            {
                var p = new Vector2[9];
                for (int i = 0; i < 9; i++) p[i] = new Vector2(-24f + 6f * i, -33f + 1.6f * Hash(i, r + 51));
                return p;
            }, new[] { melt, crust }, (r, e) => Hash(r / 2, e / 2 + 52) > 0.55f ? 1 : 0, 1f);
            // Wedges jammed across, high over the lane and far under it.
            var wedges = new[] { Wedge(0), Wedge(1), Wedge(2) };
            await Slices.Breath;
            for (int i = 0; i < 9; i++) Stand(wedges[i % 3], new Vector3(0f, i % 3 == 1 ? -27f : 25f + 3f * Hash(i, 53), (i + 0.4f) * Span / 9f), i % 2 * 180f);
            Embers(34);
        }

        Made Wedge(int seed)
        {
            var c = new Cast();
            for (int i = 0; i < 6; i++)
            {
                float x = -20f + 8f * i, r = 3.2f + 1.6f * Hash(i, seed + 54);
                c[rock[(i + seed) % 4]].Lump(new Vector3(x, 1.6f * Mathf.Sin(i * 1.3f + seed), 2f * (Hash(i, seed + 55) - 0.5f)), new Vector3(r * 1.7f, r * 0.8f, r), Quaternion.Euler(20f * Hash(i, seed + 56), 40f * i, 16f * (Hash(i, seed + 57) - 0.5f)), 0.2f, 7, 5);
                if (i % 2 == 0) c[ember].Tube(new[] { new Vector3(x + 2f, -2.6f, -2.4f), new Vector3(x + 3.4f, -0.4f, -3.3f), new Vector3(x + 4f, 1.6f, -2.8f) }, new[] { 0f, 0.16f, 0f }, 4);
            }
            return c.Done("jammed wedge");
        }

        async void ShearAir()
        {
            for (int i = 0; i < 22; i++)
                Wisp(true, i, new Vector3((i % 2 * 2 - 1) * 16.5f, -20f + 36f * Hash(i, 58), i * Span / 22f), default, new Vector2(12f, 5f), 0.3f, t => Color.Lerp(new Color(1f, 0.36f, 0.08f), t.Accent, 0.4f));
            await Slices.Breath;
            for (int i = 0; i < 10; i++)
                Wisp(true, i, new Vector3(0f, -25f, i * Span / 10f), new Vector3(90f, 0f, 0f), new Vector2(36f, 24f), 0.26f, t => new Color(1f, 0.26f, 0.05f));
        }

        /// <summary>The Cleft: the two faces meeting at the end along one crooked line, open by a hair, white from top to bottom.</summary>
        Transform Cleft()
        {
            Transform end = Node("The Cleft", Vector3.zero);
            const int rows = 30;
            const float foot = -46f, step = 3.3f;
            float[] off = { 0f, 1.2f, 3.2f, 6.4f, 11f, 18f, 29f, 48f, 90f };
            float Line(int r) => (r % 5 < 3 ? 3.2f : -2.4f) + 2f * Mathf.Sin(r * 0.7f) + 1.6f * (Hash(r, 60) - 0.5f);
            float Gap(int r) => 0.9f + 2.5f * Mathf.Exp(-(r - 14f) * (r - 14f) / 26f) + 0.5f * Hash(r, 61);
            var kits = new MeshKit[tones.Length];
            var glare = new MeshKit[heat.Length];
            for (int r = 0; r < rows; r++)
            {
                float y0 = foot + r * step, y1 = y0 + step;
                for (int s = -1; s <= 1; s += 2)
                    for (int c = 0; c + 1 < off.Length; c++)
                    {
                        // Beds run straight across, each stepped against its neighbour, brightest at the seam.
                        float back = -0.05f * off[c] - 1.6f * Hash(r / 2, c + s + 62), lit = 0.95f * Mathf.Exp(-off[c] / 8f) * (0.7f + 0.3f * Hash(r, s + 63)) + 0.14f * Hash(r, c + 64);
                        (kits[Mathf.Clamp((int)(lit * tones.Length), 0, tones.Length - 1)] ??= new MeshKit()).Quad(new Vector3(Line(r) + s * (Gap(r) + off[c]), y0 + 0.16f, back), new Vector3(Line(r) + s * (Gap(r) + off[c + 1]), y0 + 0.16f, back), new Vector3(Line(r) + s * (Gap(r) + off[c + 1]), y1, back), new Vector3(Line(r) + s * (Gap(r) + off[c]), y1, back), Vector3.back);
                    }
                int h = Mathf.Clamp((int)(5f * Mathf.Exp(-(r - 14f) * (r - 14f) / 90f)), 0, 4);
                (glare[h] ??= new MeshKit()).Quad(new Vector3(Line(r) - Gap(r) - 2f, y0, 3f), new Vector3(Line(r) + Gap(r) + 2f, y0, 3f), new Vector3(Line(r) + Gap(r) + 2f, y1, 3f), new Vector3(Line(r) - Gap(r) - 2f, y1, 3f), Vector3.back);
            }
            var seams = new MeshKit();
            seams.Quad(new Vector3(-95f, foot, 4f), new Vector3(95f, foot, 4f), new Vector3(95f, foot + rows * step, 4f), new Vector3(-95f, foot + rows * step, 4f), Vector3.back);
            MeshKit.Child(end, "Seams", seams.Build("seams"), heat[0], Vector3.zero, Vector3.zero);
            for (int i = 0; i < kits.Length; i++) if (kits[i] != null) MeshKit.Child(end, "Beds", kits[i].Build("cleft beds"), tones[i], Vector3.zero, Vector3.zero);
            for (int i = 0; i < glare.Length; i++) if (glare[i] != null) MeshKit.Child(end, "Glare", glare[i].Build("cleft glare"), heat[i], Vector3.zero, Vector3.zero);
            fires.Add(Flare(end, new Vector3(1f, 1f, -8f), new Vector3(36f, 92f, 1f)));
            return end;
        }

        // ---------------------------------------------------------------- the lip

        async void Lip()
        {
            // What is left of the walls: two streams of rubble winding out on either hand, near thick and far thin.
            var kinds = new[] { Boulder(4), Boulder(5), Boulder(6), Boulder(7) };
            for (int i = 0; i < 150; i++)
            {
                await Slices.Breath;
                int arm = i % 2;
                float z = (i + Hash(i, 70)) * Span / 150f, wind = z / Span * Tunnel.TwoPi + arm * Mathf.PI, spread = Hash(i, 71) * Hash(i, 72), off = 22f + 34f * spread, a = wind + 1.1f * (Hash(i, 73) - 0.5f);
                float size = i % 13 == 0 ? 4f + 2f * Hash(i, 74) : 0.5f + 1.7f * Hash(i, 75) * Hash(i, 76);
                Transform t = Raised(kinds[i % 4]);
                t.localScale = Vector3.one * size;
                t.localRotation = Quaternion.Euler(360f * Hash(i, 77), 360f * Hash(i, 78), 0f);
                Stream(t, Around(a, off + size * 2f, Back + z), new Vector3(26f, 34f, 12f) * (Hash(i, 79) - 0.5f) * (size > 3f ? 0.4f : 1.6f), 0.9f + 0.16f * Hash(i, 80));
            }
            // Broken headlands of the gorge, still hot on the side that came away.
            var heads = new[] { Headland(0), Headland(1), Headland(2) };
            for (int i = 0; i < 9; i++)
            {
                await Slices.Breath;
                float a = AnyTurn(i) + 0.4f;
                Item it = Stand(heads[i % 3], new Vector3(Mathf.Cos(a) * 37f, Mathf.Sin(a) * 37f, (i + 0.5f) * Span / 9f));
                for (int k = 0; k < it.T.childCount; k++) it.T.GetChild(k).localRotation = Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg);
            }
            Embers(46);
        }

        /// <summary>A headland, its face to the lane along -x: beds stepped back from a broken nose, and melt in the breaks.</summary>
        Made Headland(int seed)
        {
            var c = new Cast();
            for (int i = 0; i < 9; i++)
            {
                float r = 4.4f + 3.4f * Hash(i, seed + 90), a = i * 2.4f;
                c[rock[i % 4]].Lump(new Vector3(6f + 5f * Hash(i, seed + 91), Mathf.Sin(a) * 9f, Mathf.Cos(a) * 6f), new Vector3(r * 1.4f, r * 0.8f, r), Quaternion.Euler(24f * Hash(i, 92), 50f * i, 20f * (Hash(i, 93) - 0.5f)), 0.2f, 8, 6);
            }
            for (int i = 0; i < 7; i++) c[i % 2 == 0 ? crust : melt].Lump(new Vector3(4f + 4f * Hash(i, seed + 94), -8f + 16f * Hash(i, seed + 95), -5f + 10f * Hash(i, seed + 96)), Vector3.one * (2.6f + 1.4f * Hash(i, seed + 97)), Quaternion.identity, 0.14f, 8, 5);
            return c.Done("headland");
        }

        async void LipAir()
        {
            for (int i = 0; i < 20; i++)
            {
                await Slices.Breath;
                float z = i * Span / 20f, a = z / Span * Tunnel.TwoPi + i % 2 * Mathf.PI;
                Wisp(true, i, Around(a, 34f, z), new Vector3(0f, 0f, a * Mathf.Rad2Deg), new Vector2(34f, 26f), 0.16f, t => Color.Lerp(new Color(1f, 0.3f, 0.07f), t.Accent, 0.4f));
            }
        }

        readonly Transform[] rings = new Transform[3];
        MeshRenderer star, glareStar;
        // How each ring is hung, and how fast it goes round its own axis and tips about the one it is hung on.
        static readonly Vector3[] Hung = { new Vector3(66f, 0f, 12f), new Vector3(24f, 58f, 0f), new Vector3(-38f, -26f, 40f) };

        void Rings(float dt, float speed)
        {
            for (int i = 0; i < 3; i++) rings[i].localRotation = Quaternion.Euler(Hung[i]) * Quaternion.AngleAxis(Clock * (i == 1 ? -7f : 5f + 2f * i), i == 0 ? Vector3.up : Vector3.right) * Quaternion.AngleAxis(Clock * (9f - 2f * i), Vector3.forward);
            Lit(star, Color.Lerp(Shown.Accent, Color.white, 0.55f), 1.15f);
            Lit(glareStar, Color.Lerp(Shown.Accent, new Color(1f, 0.5f, 0.2f), 0.3f), 0.5f);
        }

        /// <summary>The recall machine, seen for the first time: three rings one inside another, each on its own axis, and the star in the middle of them.</summary>
        Transform Machine()
        {
            Transform end = Node("The Machine", Vector3.zero);
            float[] radius = { 37f, 28.5f, 20.5f };
            for (int i = 0; i < 3; i++)
            {
                rings[i] = Joint(end, Vector3.zero);
                float r = radius[i], w = 1.9f - 0.3f * i;
                const int n = 60;
                var frame = new Sculpt();
                var hot = new Sculpt();
                // Built like a wheel for a world: a box girder in panels, flanges, engines in fours, and its inner face lit by what it holds.
                for (int k = 0; k < n; k++)
                {
                    float a = (k + 0.5f) * Tunnel.TwoPi / n, chord = r * Tunnel.TwoPi / n;
                    Quaternion q = Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg);
                    Vector3 o = q * Vector3.right;
                    bool heavy = k % 15 < 3;
                    frame.Box(o * r, new Vector3(w * (heavy ? 1.7f : 1f), chord * 0.94f, w * (heavy ? 2.5f : 1.7f)), q);
                    for (int s = -1; s <= 1; s += 2) frame.Box(o * (r + 0.5f * w) + Vector3.forward * s * w * 1.05f, new Vector3(w * 0.5f, chord * 1.02f, w * 0.4f), q);
                    if (k % 5 == 0) frame.Box(o * (r + w * 0.9f), new Vector3(w * 0.9f, chord * 0.5f, w * 1.2f), q);
                    if (heavy) frame.Box(o * (r - w * 1.1f), new Vector3(w * 0.9f, chord * 0.7f, w * 0.9f), q);
                    hot.Box(o * (r - w * 0.54f), new Vector3(0.14f, chord * 0.8f, w * 0.7f), q);
                }
                Relief(rings[i], frame.Done("machine ring"), metal, new Vector3(-0.2f, 0.3f, -0.9f), 0.12f);
                Relief(rings[i], hot.Done("machine light"), new[] { heat[3] }, Vector3.back);
            }
            Relief(end, new Sculpt().Lump(Vector3.zero, Vector3.one * 5.2f, Quaternion.identity, 0f, 24, 16).Done("captive star"), new[] { heat[4] }, Vector3.back);
            glareStar = Flare(end, new Vector3(0f, 0f, -6f), new Vector3(96f, 96f, 1f));
            star = Flare(end, new Vector3(0f, 0f, -7f), new Vector3(30f, 30f, 1f));
            // The stream it feeds on, drawn in from either side to a point.
            for (int s = -1; s <= 1; s += 2)
            {
                var p = new Vector3[14];
                var w = new float[14];
                for (int k = 0; k < 14; k++) { float u = k / 13f, a = s * 2.6f * u + (s > 0 ? 0.3f : Mathf.PI + 0.3f), r = Mathf.Lerp(86f, 6f, Mathf.Pow(u, 0.6f)); p[k] = new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r * 0.34f - 4f * (1f - u), 14f * (1f - u)); w[k] = k == 13 ? 0f : 2.6f * (1f - u) + 0.3f; }
                Relief(end, new Sculpt().Tube(p, w, 6, 0.4f).Done("infall"), new[] { heat[0], heat[1], heat[2] }, new Vector3(0f, 0.6f, -0.6f));
            }
            return end;
        }

        // ---------------------------------------------------------------- the way between

        /// <summary>Where the gorge has all but shut: a collar of rock fused together, cracked through and bright in the cracks.</summary>
        async void Choke()
        {
            Transform g = Node("Choke", Vector3.zero);
            var mats = new[] { rock[0], rock[1], rock[2], crust, melt };
            await Slices.Breath;
            Mesh[] made = Bore((a, u) => 15f + 2.4f * Hash(Mathf.RoundToInt(a * 7.6f), 100) + 1.6f * Mathf.Abs(Mathf.Sin(a * 2f + u * 3f)) + 3f * (2f * u - 1f) * (2f * u - 1f), a => 95f, -12f, 12f, 48, 6f, mats.Length, (a, r, face) =>
            {
                float h = Hash((int)(a * 7.6f), (int)(r * 0.3f) + 101 + face);
                return face == 0 ? (h > 0.66f ? 4 : 3) : h > 0.88f ? 4 : h > 0.7f ? 3 : (int)(h * 4.2f);
            });
            await Slices.Breath;
            for (int i = 0; i < made.Length; i++) if (made[i] != null) MeshKit.Child(g, "Rock", made[i], mats[i], Vector3.zero, Vector3.zero);
            var c = new Cast();
            await Slices.Breath;
            for (int end = -1; end <= 1; end += 2)
                for (int i = 0; i < 26; i++)
                {
                    // Boulders welded into both faces, crowding the mouth.
                    float a = i * Tunnel.TwoPi / 26f + 0.1f * Hash(i, 102), size = 2f + 2.6f * Hash(i, 103 + end), r = 19.5f + size + 5f * Hash(i, 106 + end);
                    c[rock[i % 4]].Lump(new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, end * (14f + 3f * Hash(i, 109))), new Vector3(size * 1.2f, size, size * 1.3f), Quaternion.Euler(40f * i, 70f * i, 0f), 0.22f, 7, 5);
                }
            await Slices.Breath;
            Raised(c.Done("welded boulders"), g);
            await Slices.Breath;
            Portal(g);
        }
    }
}
