using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Stage 33, the Dreaming Nebula (RSG-T284). The Nursery is where the cloud makes stars, each in a broken shell of dust with its light
    /// coming out at the cracks, and one or two out of the shell with the disc still about them. The Weave is what grew between them: strands as long as streets, hung from nothing, with sparks
    /// going up and down them as if it were thinking. The Length is the bottom of the cloud, dark, where the worm lies in loops, all of it sliding by
    /// and no end anywhere. A ribbon of light comes out to fly beside you now and then, and does what you do.
    /// </summary>
    public sealed class DreamingNebula : DreamPlace
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() => Biomes.Own<DreamingNebula>(33);

        protected override int PartOf(int stage) => 0;
        protected override Variant[] Variants() => new[]
        {
            new Variant
            {
                Name = "The Nursery", Rows = Nursery, Air = NurseryAir, Moves = Dream,
                Look = t => { t.Rock = new Color(0.5f, 0.24f, 0.46f); t.Accent = new Color(1f, 0.72f, 0.52f); t.Fog = new Color(0.19f, 0.062f, 0.2f); t.Background = new Color(0.066f, 0.02f, 0.085f); t.FogStart = 32f; t.FogEnd = 172f; }
            },
            new Variant
            {
                Name = "The Weave", Rows = Weave, Air = WeaveAir, Moves = Dream, Gate = Shell,
                Look = t => { t.Rock = new Color(0.2f, 0.42f, 0.5f); t.Accent = new Color(0.5f, 1f, 0.88f); t.Fog = new Color(0.035f, 0.12f, 0.17f); t.Background = new Color(0.012f, 0.04f, 0.066f); t.FogStart = 28f; t.FogEnd = 162f; }
            },
            new Variant
            {
                Name = "The Length", Rows = TheLength, Air = LengthAir, Moves = Dream, Gate = Husk,
                Look = t => { t.Rock = new Color(0.32f, 0.23f, 0.42f); t.Accent = new Color(0.8f, 0.56f, 1f); t.Fog = new Color(0.072f, 0.04f, 0.118f); t.Background = new Color(0.024f, 0.013f, 0.044f); t.FogStart = 30f; t.FogEnd = 166f; }
            }
        };

        Material shade, body, crown, inner, core, strand, thread, spark, fire, seg, belly, pore, husk;
        Material[] dust;

        protected override void Mix()
        {
            shade = Vapour(t => Color.Lerp(t.Rock * 0.38f, t.Fog, 0.45f), 0.2f);
            body = Vapour(t => Color.Lerp(t.Rock * 0.6f, t.Fog, 0.28f), 0.17f);
            crown = Vapour(t => Color.Lerp(t.Rock * 0.9f, t.Accent, 0.14f) * 0.82f, 0.15f);
            dust = new[] { shade, body, crown };
            inner = Vapour(t => Color.Lerp(t.Rock, new Color(1f, 0.5f, 0.24f), 0.7f) * 0.6f, 0.7f);
            core = Shine(t => new Color(1.35f, 1f, 0.72f));
            fire = Painted(0f, t => new Color(0.05f, 0.018f, 0.05f), t => new Color(0.26f, 0.08f, 0.1f), t => new Color(0.72f, 0.27f, 0.16f), t => new Color(1f, 0.64f, 0.38f), t => new Color(1f, 0.86f, 0.66f));
            strand = Solid(t => Color.Lerp(t.Rock, t.Accent, 0.16f) * 0.62f, 0.24f);
            strand.SetFloat("_Smoothness", 0.6f);
            thread = Solid(t => Color.Lerp(t.Rock, new Color(0.62f, 0.34f, 0.66f), 0.5f) * 0.62f, 0.3f);
            spark = Shine(t => Color.Lerp(t.Accent, Color.white, 0.3f) * 1.2f);
            seg = Solid(t => Color.Lerp(t.Rock, new Color(0.15f, 0.1f, 0.2f), 0.45f) * 0.66f, 0.09f);
            seg.SetFloat("_Smoothness", 0.72f);
            belly = Solid(t => Color.Lerp(t.Rock, new Color(0.5f, 0.32f, 0.42f), 0.55f) * 0.56f, 0.16f);
            pore = Shine(t => Color.Lerp(t.Accent, new Color(1f, 0.6f, 0.4f), 0.35f) * 0.85f);
            husk = Solid(t => Color.Lerp(t.Rock, new Color(0.66f, 0.56f, 0.5f), 0.5f) * 0.55f, 0.2f);
            husk.SetFloat("_Smoothness", 0.5f);
        }

        // ---------------------------------------------------------------- what moves

        sealed class Turning { public Transform T; public Vector3 About; public float Rate; public Quaternion Lie; }
        sealed class Pulse { public Transform T; public Vector3[] Line; public float Pace, Late; }
        readonly List<Turning> turning = new List<Turning>();
        readonly List<Pulse> pulses = new List<Pulse>();

        void Dream(float dt, float speed)
        {
            foreach (Turning t in turning) if (t.T.gameObject.activeInHierarchy) t.T.localRotation = t.Lie * Quaternion.AngleAxis(Clock * t.Rate, t.About);
            foreach (Pulse p in pulses)
            {
                if (!p.T.parent.gameObject.activeInHierarchy) continue;
                float u = Mathf.Repeat(Clock * p.Pace + p.Late, 1f), f = u * (p.Line.Length - 1);
                int i = Mathf.Min((int)f, p.Line.Length - 2);
                p.T.localPosition = Vector3.Lerp(p.Line[i], p.Line[i + 1], f - i);
                p.T.localScale = Vector3.one * (0.5f * Mathf.Sin(u * Mathf.PI) + 0.02f);
            }
            Fly(dt);
        }

        Transform Turned(Transform on, Vector3 at, Quaternion lie, Vector3 about, float rate)
        {
            Transform t = Joint(on, at);
            t.localRotation = lie;
            turning.Add(new Turning { T = t, About = about, Rate = rate, Lie = lie });
            return t;
        }

        // ---------------------------------------------------------------- the ribbon that flies beside you

        const int Joined = 34;
        const float Every = 34f, Stays = 15f;
        readonly float[] was = new float[Joined];
        readonly Vector3[] corners = new Vector3[Joined * 4];
        Mesh ribbon;
        MeshRenderer ribboned;
        float flown = 8f;

        /// <summary>It comes in from ahead, lies level across the ring from you, takes every turn you take a moment later, and goes off up the lane again.</summary>
        void Fly(float dt)
        {
            if (ribbon == null) Woven();
            flown += dt;
            float at = Mathf.Repeat(flown, Every) - (Every - Stays);
            bool on = at > 0f && Game.I != null && Game.I.Player != null;
            if (ribboned.enabled != on) ribboned.enabled = on;
            if (!on) return;
            float yours = Game.I.Player.Angle + Mathf.PI * 0.72f;
            if (at <= dt) for (int k = 0; k < Joined; k++) was[k] = yours;
            // Each joint takes the angle of the one ahead of it, so a roll runs down its length.
            was[0] += Mathf.DeltaAngle(was[0] * Mathf.Rad2Deg, yours * Mathf.Rad2Deg) * Mathf.Deg2Rad * (1f - Mathf.Exp(-3.2f * dt));
            for (int k = 1; k < Joined; k++) was[k] += (was[k - 1] - was[k]) * (1f - Mathf.Exp(-22f * dt));
            float far = 120f * (1f - Mathf.SmoothStep(0f, 1f, at / 3.4f)) + 150f * Mathf.SmoothStep(0f, 1f, (at - Stays + 3f) / 3f), seen = Mathf.Clamp01(at / 2f) * Mathf.Clamp01((Stays - at) / 2f);
            for (int k = 0; k < Joined; k++)
            {
                float f = k / (Joined - 1f), z = 5f + far + k * 0.95f, r = 13.2f + 0.7f * Mathf.Sin(Clock * 2.1f - k * 0.3f), a = was[k] + 0.05f * Mathf.Sin(Clock * 1.6f - k * 0.24f);
                Vector3 o = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f), p = o * r + new Vector3(0f, 0f, z) + Rail.Bend(z), side = new Vector3(-o.y, o.x, 0f) * Mathf.Cos(Clock * 1.3f - k * 0.2f) + o * Mathf.Sin(Clock * 1.3f - k * 0.2f);
                float w = 0.95f * Mathf.Sin(Mathf.PI * Mathf.Pow(Mathf.Min(1f, f + 0.02f), 0.6f));
                corners[k * 4] = p - side * w; corners[k * 4 + 1] = p + side * w; corners[k * 4 + 2] = p - side * w * 0.2f; corners[k * 4 + 3] = p + side * w * 0.2f;
            }
            ribbon.vertices = corners;
            Color c = Color.Lerp(Shown.Accent, Color.white, 0.2f) * (0.62f * seen);
            c.a = 1f;
            Look.Fade(ribboned, c, Color.black, 0.999f);
        }

        void Woven()
        {
            var uv = new Vector2[corners.Length];
            var tint = new Color[corners.Length];
            var idx = new int[(Joined - 1) * 12];
            for (int k = 0; k < Joined; k++)
            {
                float f = k / (Joined - 1f), a = Mathf.Clamp01(f * 7f) * Mathf.Pow(1f - f, 0.9f);
                for (int c = 0; c < 4; c++) { uv[k * 4 + c] = new Vector2(c % 2, 0.5f); tint[k * 4 + c] = new Color(1f, 1f, 1f, a * (c < 2 ? 0.34f : 0.8f)); }
                if (k == Joined - 1) break;
                for (int c = 0; c < 2; c++) { int v = k * 4 + c * 2, t = (c * (Joined - 1) + k) * 6; idx[t] = v; idx[t + 1] = v + 1; idx[t + 2] = v + 4; idx[t + 3] = v + 1; idx[t + 4] = v + 5; idx[t + 5] = v + 4; }
            }
            ribbon = new Mesh { name = "ribbon of light", vertices = corners, uv = uv, colors = tint, triangles = idx };
            ribbon.MarkDynamic();
            ribbon.bounds = new Bounds(new Vector3(0f, 0f, 70f), Vector3.one * 400f);
            ribboned = MeshKit.Make("Ribbon", ribbon, Signals.Soft, transform).GetComponent<MeshRenderer>();
            ribboned.enabled = false;
        }

        // ---------------------------------------------------------------- the nursery

        async void Nursery()
        {
            // Two that are out of the shell already, one on either hand, each lying over so that you look down on its disc as it goes by.
            Made disc = Newborn();
            var born = new Vector3[2];
            for (int i = 0; i < 2; i++)
            {
                await Slices.Breath;
                float s = i * 2f - 1f;
                born[i] = new Vector3(s * 45f, i == 0 ? 2f : -9f, (i + 0.3f) * Span * 0.5f);
                Item it = Stand(new Made { Name = "The Newborn" }, born[i]);
                Raised(disc, Turned(it.T, Vector3.zero, Quaternion.Euler(-16f, 0f, s * (i == 0 ? 52f : 40f)), Vector3.up, -7f));
                Wisp(true, i, born[i] + new Vector3(s * 6f, 0f, 6f), default, new Vector2(66f, 54f), 0.2f, m => new Color(1f, 0.5f, 0.3f));
            }
            bool Clear(Vector3 at, float room)
            {
                foreach (Vector3 b in born) { Vector3 d = at - b; d.z = Mathf.Repeat(d.z + Span * 0.5f, Span) - Span * 0.5f; if (d.magnitude < room) return false; }
                return true;
            }
            Made[] cocoon = { Cocoon(0), Cocoon(1), Cocoon(2) };
            for (int i = 0; i < 17; i++)
            {
                await Slices.Breath;
                float a = i * 2.39996f + 0.4f, size = i % 4 == 1 ? 8.5f + 3f * Hash(i, 1) : 3.4f + 2.6f * Hash(i, 2), r = 16f + size * 1.25f + 13f * Hash(i, 3), z = (i + 0.5f) * Span / 17f;
                if (!Clear(new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, z), 21f + size * 1.2f)) continue;
                Item it = Stand(new Made { Name = "Cocoon" }, new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, z));
                Transform t = Turned(it.T, Vector3.zero, Quaternion.Euler(360f * Hash(i, 4), 360f * Hash(i, 5), 0f), Vector3.up, 2.4f * (Hash(i, 6) - 0.5f) + 1.4f);
                t.localScale = Vector3.one * size;
                Raised(cocoon[i % 3], t);
                Wisp(true, i, new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, z - size * 0.6f), default, new Vector2(size * 3f, size * 2.8f), 0.24f, m => new Color(1f, 0.52f, 0.3f));
            }
            // Dust not yet gathered to anything: long bars of it, drawn out the way it is falling.
            Made[] bars = { DustBar(0), DustBar(1) };
            for (int i = 0; i < 16; i++)
            {
                await Slices.Breath;
                float a = i * 2.39996f + 1.9f, r = 30f + 20f * Hash(i, 7);
                if (!Clear(new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, (i + 0.1f) * Span / 16f), 34f)) continue;
                Item it = Stand(new Made { Name = "Dust Bar" }, new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, (i + 0.1f) * Span / 16f));
                Transform t = Joint(it.T, Vector3.zero);
                t.localRotation = Quaternion.Euler(18f * (Hash(i, 8) - 0.5f), 26f * (Hash(i, 9) - 0.5f), a * Mathf.Rad2Deg + 90f + 30f * (Hash(i, 10) - 0.5f));
                t.localScale = Vector3.one * (0.8f + 0.7f * Hash(i, 11));
                Raised(bars[i % 2], t);
            }
        }

        /// <summary>A shell of dust one unit across the half, cracked open in places, lit from within by what is being made there.</summary>
        Made Cocoon(int seed)
        {
            var c = new Cast();
            const int around = 34, down = 20;
            Vector3 Way(int i, int j) { float a = i % around * Tunnel.TwoPi / around, b = Mathf.PI * j / down; return new Vector3(Mathf.Cos(a) * Mathf.Sin(b), Mathf.Cos(b), Mathf.Sin(a) * Mathf.Sin(b)); }
            float At(int i, int j) { Vector3 w = Way(i, j); return 0.8f * Heap(i % around * 8f / around, j * 5f / down + 20f, 8, 991, seed + 20) + 0.55f * Modelling.Noise(w * 1.6f, 11f + seed) + 0.25f * Heap(i % around * 20f / around, j * 13f / down + 20f, 20, 991, seed + 27); }
            var h = new float[around + 1, down + 1];
            for (int i = 0; i <= around; i++) for (int j = 0; j <= down; j++) h[i, j] = At(j == 0 || j == down ? 0 : i, j);
            for (int i = 0; i < around; i++)
                for (int j = 0; j < down; j++)
                {
                    float mean = 0.25f * (h[i, j] + h[i + 1, j] + h[i, j + 1] + h[i + 1, j + 1]);
                    if (mean < 0.42f) continue;
                    Vector3 P(int x, int y, float k) => Way(x, y) * (k + 0.3f * h[x, y]);
                    Vector3 way = Way(i, j) + Way(i + 1, j + 1);
                    c[mean < 0.62f ? shade : mean < 0.95f ? body : crown].Face(P(i, j, 0.7f), P(i + 1, j, 0.7f), P(i + 1, j + 1, 0.7f), P(i, j + 1, 0.7f), way);
                    c[inner].Face(P(i, j, 0.62f), P(i + 1, j, 0.62f), P(i + 1, j + 1, 0.62f), P(i, j + 1, 0.62f), -way);
                }
            c[core].Lump(Vector3.zero, Vector3.one * 0.15f, Quaternion.identity, 0f, 12, 8);
            return c.Done("star's cocoon", shade, body, crown, inner);
        }

        Made DustBar(int seed)
        {
            var c = new Cast();
            for (int i = 0; i < 11; i++)
            {
                float u = i / 10f, r = 1.2f + 3.6f * Mathf.Sin(Mathf.PI * u) * (0.7f + 0.5f * Hash(i, seed + 30));
                c[i % 3 == 0 ? crown : i % 3 == 1 ? body : shade].Lump(new Vector3(-24f + 48f * u, 2.6f * Mathf.Sin(u * 6f + seed), 2.4f * (Hash(i, seed + 31) - 0.5f)), new Vector3(r * 1.9f, r, r * 1.1f), Quaternion.Euler(0f, 0f, 14f * Mathf.Cos(u * 6f + seed)), 0.08f, 16, 10);
            }
            return c.Done("dust bar", shade, body, crown);
        }

        /// <summary>A star not a thousand years old: the disc it is still drawing in, bright toward the middle and wound in two arms, thick dust round the edge, and a thin jet out of either pole.</summary>
        Made Newborn()
        {
            var made = new Made { Name = "newborn" };
            void Lit(Mesh m, System.Func<Vector3, Vector3, float> tone) => made.Parts.Add(new KeyValuePair<Material, Mesh>(fire, Toned(m, tone)));
            Vector3 On(int i, int j, float side)
            {
                float a = i % 96 * Tunnel.TwoPi / 96f, u = j / 30f, r = 1.5f + 16.8f * Mathf.Pow(u, 1.2f);
                return new Vector3(Mathf.Cos(a) * r, side * (0.4f + 1.1f * u * u) + 0.25f * Modelling.Noise(new Vector3(Mathf.Cos(a) * 3f, u * 5f, Mathf.Sin(a) * 3f), 8f), Mathf.Sin(a) * r);
            }
            float Burn(Vector3 v)
            {
                float r = new Vector2(v.x, v.z).magnitude * 2f, a = Mathf.Atan2(v.z, v.x), arm = 0.5f + 0.5f * Mathf.Sin(a * 2f + 7f * Mathf.Log(r));
                return 0.96f * Mathf.Exp(-r / 14f) + 0.26f * arm * Mathf.Exp(-r / 26f) - 0.14f * Mathf.Exp(-(r - 17f) * (r - 17f) / 3f) + 0.05f;
            }
            Lit(Modelling.Sheet("birth disc", 96, 30, (i, j) => On(i, j, 1f), Vector3.up), (v, n) => Burn(v));
            Lit(Modelling.Sheet("birth disc under", 96, 30, (i, j) => On(i, j, -1f), Vector3.down), (v, n) => Burn(v) * 0.7f);
            Mesh ball = new Sculpt().Lump(Vector3.zero, Vector3.one * 2.3f, Quaternion.identity, 0f, 22, 14).Done("newborn");
            Smooth(0.1f, ball);
            Lit(ball, (v, n) => 0.8f + 0.12f * n.y);
            var jet = new Sculpt();
            for (int e = -1; e <= 1; e += 2)
            {
                var p = new Vector3[14];
                var w = new float[14];
                for (int i = 0; i < 14; i++) { float u = i / 13f; p[i] = new Vector3(0.35f * Mathf.Sin(u * 9f), e * (2.4f + 21f * u), 0f); w[i] = (0.26f + 0.45f * u) * (1f + 0.6f * Mathf.Pow(Mathf.Abs(Mathf.Sin(u * 14f)), 4f)) * Mathf.Sqrt(Mathf.Clamp01((1f - u) * 4f)); }
                jet.Tube(p, w, 8);
            }
            Mesh jets = jet.Done("jets");
            Smooth(0.2f, jets);
            Lit(jets, (v, n) => 0.68f - 0.5f * Mathf.Abs(v.y) / 24f);
            var c = new Cast();
            for (int i = 0; i < 64; i++) { float a = i * Tunnel.TwoPi / 64f, r = 18.2f + 1.4f * Hash(i, 34); c[i % 3 == 0 ? body : shade].Lump(new Vector3(Mathf.Cos(a) * r, 0.8f * (Hash(i, 35) - 0.5f), Mathf.Sin(a) * r), new Vector3(1.9f, 1.5f + 0.7f * Hash(i, 36), 1.9f), Quaternion.identity, 0.08f, 10, 7); }
            made.Parts.AddRange(c.Done("disc edge", body, shade).Parts);
            return made;
        }

        async void NurseryAir()
        {
            for (int i = 0; i < 20; i++)
                Wisp(true, i, Around(i * 2.4f, 40f + 14f * Hash(i, 32), i * Span / 20f), new Vector3(0f, 0f, i * 61f), new Vector2(56f, 38f), 0.12f, t => Color.Lerp(t.Rock, new Color(1f, 0.3f, 0.6f), 0.6f));
            await Slices.Breath;
            for (int i = 0; i < 12; i++)
                Wisp(false, i, Around(i * 2.4f + 1.2f, 28f, (i + 0.5f) * Span / 12f), new Vector3(0f, 0f, i * 83f), new Vector2(34f, 15f), 0.24f, t => Color.Lerp(t.Fog, t.Rock, 0.35f));
        }

        // ---------------------------------------------------------------- the weave

        /// <summary>One curtain of the weave on the right-hand side, z across a bay: strands in bundles that part and come together again.</summary>
        Made Curtain(int kind, float half, List<Vector3[]> lines)
        {
            var c = new Cast();
            const int bundles = 5, each = 5, cuts = 20;
            for (int b = 0; b < bundles; b++)
            {
                float x0 = 19.6f + 15f * Hash(b, kind + 40), z0 = -half + (b + 0.5f) * 2f * half / bundles;
                for (int k = 0; k < each; k++)
                {
                    var p = new Vector3[cuts + 1];
                    var w = new float[cuts + 1];
                    float at = k * Tunnel.TwoPi / each, thick = k == 0 ? 0.52f : 0.16f + 0.18f * Hash(b * 7 + k, kind + 41);
                    for (int i = 0; i <= cuts; i++)
                    {
                        float u = i / (float)cuts, y = -46f + 96f * u, open = 0.7f + 2.6f * Mathf.Pow(Mathf.Sin(u * 7f + b + kind), 2f), turn = at + u * 5f * (b % 2 == 0 ? 1f : -1f);
                        // They hang out from the lane where it passes, and sweep in over it far above and below.
                        float x = x0 + 4f * Mathf.Sin(u * 5f + b * 2f + kind) - 9f * Mathf.Pow(Mathf.Abs(u * 2f - 1f), 3f);
                        p[i] = new Vector3(Mathf.Max(x + Mathf.Cos(turn) * open, Mathf.Abs(y) < 14f ? 16f : 4f), y, z0 + 3.4f * Mathf.Sin(u * 4f + b) + Mathf.Sin(turn) * open);
                        w[i] = thick * (1f + 0.5f * Mathf.Pow(Mathf.Sin(u * 23f + k * 2f + b), 8f));
                    }
                    c[k == 0 || (b + k) % 3 != 0 ? strand : thread].Tube(p, w, 6);
                    if (k == 0) lines.Add(p);
                }
                // Where strands meet they have grown together.
                for (int k = 0; k < 3; k++) { int i = 4 + 5 * k + b % 3; Vector3 q = lines[lines.Count - 1][i]; c[strand].Lump(q, new Vector3(1.1f, 1.7f, 1.1f) * (0.7f + 0.5f * Hash(k + b * 3, kind + 42)), Quaternion.identity, 0.06f, 12, 8); }
            }
            return c.Done("curtain", strand, thread);
        }

        async void Weave()
        {
            const int bays = 9;
            var lines = new[] { new List<Vector3[]>(), new List<Vector3[]>(), new List<Vector3[]>() };
            var kinds = new Made[3];
            await Slices.Breath;
            for (int i = 0; i < 3; i++) kinds[i] = Curtain(i, Span / bays * 0.5f, lines[i]);
            await Slices.Breath;
            Mesh drop = MeshKit.Keep("dream spark", () => new Sculpt().Lump(Vector3.zero, Vector3.one, Quaternion.identity, 0f, 8, 6).Done("dream spark"));
            await Slices.Breath;
            for (int i = 0; i < bays; i++)
                for (int s = -1; s <= 1; s += 2)
                {
                    int k = (i + (s > 0 ? 0 : 1)) % 3;
                    Item it = Stand(kinds[k], new Vector3(0f, 0f, (i + 0.5f) * Span / bays), s > 0 ? 0f : 180f);
                    for (int b = 0; b < 5; b += 2)
                    {
                        Transform t = Part(it.T, "Spark", drop, spark, Vector3.zero, Vector3.zero, Vector3.one * 0.02f);
                        pulses.Add(new Pulse { T = t, Line = lines[k][b], Pace = (0.13f + 0.1f * Hash(i * 5 + b, s + 43)) * (Hash(i + b, s + 44) > 0.5f ? 1f : -1f), Late = Hash(i * 3 + b, s + 45) });
                    }
                }
            // Strands that go right across, high over the lane and deep under it.
            for (int kind = 0; kind < 2; kind++)
            {
                await Slices.Breath;
                var c = new Cast();
                for (int k = 0; k < 7; k++)
                {
                    var p = new Vector3[17];
                    var w = new float[17];
                    for (int i = 0; i < 17; i++) { float u = i / 16f; p[i] = new Vector3(-44f + 88f * u, 5f * (1f - Mathf.Pow(u * 2f - 1f, 2f)) * (Hash(k, kind + 46) - 0.4f) + 1.6f * Mathf.Sin(u * 6f + k), 3.6f * Mathf.Sin(u * 4f + k * 1.7f) + 2f * (k - 3)); w[i] = 0.17f + 0.26f * Hash(k, kind + 47); }
                    c[k % 3 == 1 ? thread : strand].Tube(p, w, 6);
                }
                Made across = c.Done("cross strands", strand, thread);
                for (int i = 0; i < 4; i++) Stand(across, new Vector3(0f, kind == 0 ? 26f + 5f * Hash(i, 48) : -28f - 5f * Hash(i, 49), (i + (kind == 0 ? 0.3f : 0.8f)) * Span / 4f));
            }
        }

        async void WeaveAir()
        {
            for (int i = 0; i < 20; i++)
                Wisp(true, i, new Vector3((i % 2 * 2 - 1) * (25f + 12f * Hash(i, 50)), -20f + 40f * Hash(i, 51), i * Span / 20f), new Vector3(0f, 0f, 90f + 30f * (Hash(i, 52) - 0.5f)), new Vector2(44f, 20f), 0.13f, t => t.Accent);
            await Slices.Breath;
            for (int i = 0; i < 12; i++)
                Wisp(false, i, Around(i * 2.4f, 38f, (i + 0.5f) * Span / 12f), new Vector3(0f, 0f, i * 71f), new Vector2(50f, 26f), 0.24f, t => Color.Lerp(t.Fog, t.Rock, 0.4f));
        }

        // ---------------------------------------------------------------- the length

        /// <summary>
        /// A loop of the worm lying in a circle of radius r about its own z, its body thick across the half: plates lapped one over the next, a
        /// paler underside to the inside of the loop, pores down its flank and a few stiff hairs. Turning it slides it along itself.
        /// </summary>
        Made Loop(float r, float thick, int seed)
        {
            var c = new Cast();
            int n = Mathf.RoundToInt(Tunnel.TwoPi * r / (thick * 0.92f));
            const int around = 14;
            float each = Tunnel.TwoPi / n;
            Vector3 P(float a, float b, float w) { float d = r + Mathf.Cos(b) * w; return new Vector3(Mathf.Cos(a) * d, Mathf.Sin(a) * d, Mathf.Sin(b) * w); }
            for (int i = 0; i < n; i++)
            {
                float a = i * each;
                // Each plate rises from under the one before, swells, and ends in a lip.
                float[] at = { 0f, 0.3f, 0.82f, 1.02f, 1.04f }, wide = { 0.86f, 0.98f, 1.03f, 1f, 0.86f };
                for (int j = 0; j < 4; j++)
                    for (int k = 0; k < around; k++)
                    {
                        float b0 = k * Tunnel.TwoPi / around, b1 = (k + 1) * Tunnel.TwoPi / around, bm = (b0 + b1) * 0.5f, a0 = a + at[j] * each, a1 = a + at[j + 1] * each;
                        Vector3 way = new Vector3(Mathf.Cos(a) * Mathf.Cos(bm), Mathf.Sin(a) * Mathf.Cos(bm), Mathf.Sin(bm));
                        if (j == 3) way = new Vector3(-Mathf.Sin(a), Mathf.Cos(a), 0f);
                        c[Mathf.Cos(bm) < -0.45f || j == 3 ? belly : seg].Face(P(a0, b0, wide[j] * thick), P(a0, b1, wide[j] * thick), P(a1, b1, wide[j + 1] * thick), P(a1, b0, wide[j + 1] * thick), way);
                    }
                for (int e = -1; e <= 1; e += 2)
                {
                    float b = e * 1.25f, m = a + 0.5f * each;
                    if (i % 2 == 0) c[pore].Lump(P(m, b, thick * 1.02f), Vector3.one * thick * 0.085f, Quaternion.identity, 0f, 7, 5);
                    if (Hash(i, seed + e + 60) > 0.55f) c[seg].Tube(new[] { P(m, e * 0.7f, thick * 0.96f), P(m + each * 0.5f, e * 0.75f, thick * 1.35f), P(m + each * 1.3f, e * 0.8f, thick * 1.62f) }, new[] { thick * 0.05f, thick * 0.03f, 0f }, 4);
                }
            }
            return c.Done("worm's loop", seg, belly);
        }

        async void TheLength()
        {
            Billows("Deep Dust", Span * 0.5f, 28, 56, 13, 6, 5.6f, 70, (u, v) => Trough(u, 110f, -30f, 34f, 3f), dust, 0.6f, 1f);
            Made over = Loop(43f, 3.3f, 0), beside = Loop(25f, 2.7f, 1);
            // Some come up out of the dust on one hand and go down into it on the other, right over you; some keep to one side.
            for (int i = 0; i < 5; i++)
            {
                await Slices.Breath;
                Item it = Stand(new Made { Name = "Loop" }, new Vector3(5f * (Hash(i, 71) - 0.5f), -22f, (i + 0.3f) * Span / 5f));
                Raised(over, Turned(it.T, Vector3.zero, Quaternion.Euler(7f * (Hash(i, 72) - 0.5f), 34f * (Hash(i, 73) - 0.5f), 0f), Vector3.forward, i % 2 == 0 ? 6.5f : -6.5f));
            }
            for (int i = 0; i < 8; i++)
            {
                await Slices.Breath;
                float s = i % 2 * 2f - 1f;
                Item it = Stand(new Made { Name = "Loop" }, new Vector3(s * (43f + 9f * Hash(i, 74)), -20f + 5f * Hash(i, 75), (i + 0.7f) * Span / 8f));
                Raised(beside, Turned(it.T, Vector3.zero, Quaternion.Euler(0f, s * (52f + 26f * Hash(i, 76)), 0f), Vector3.forward, s * (9f + 4f * Hash(i, 77))));
            }
        }

        async void LengthAir()
        {
            for (int i = 0; i < 18; i++)
                Wisp(false, i, new Vector3(-46f + 92f * Hash(i, 78), -21f, i * Span / 18f), default, new Vector2(42f, 10f), 0.42f, t => Color.Lerp(t.Fog, t.Rock, 0.32f));
            await Slices.Breath;
            for (int i = 0; i < 14; i++)
                Wisp(true, i, Around(i * 2.4f, 36f, (i + 0.5f) * Span / 14f), new Vector3(0f, 0f, i * 57f), new Vector2(50f, 32f), 0.1f, t => t.Accent);
        }

        // ---------------------------------------------------------------- the ways between

        /// <summary>Through the wall of the largest cocoon of all, long since cold.</summary>
        async void Shell()
        {
            Transform g = Node("Cold Shell", Vector3.zero);
            Mouthed(g, 14.8f, 90, shade, body, crown);
            await Slices.Breath;
            Portal(g);
        }

        /// <summary>A skin the worm has cast: hoop after hoop of it, dry and split, caught in the dust, and the way goes through where the worm did.</summary>
        async void Husk()
        {
            Transform g = Node("Cast Skin", Vector3.zero);
            var c = new Cast();
            Mouthed(g, 18.4f, 95, shade, body, crown);
            const int around = 40, hoops = 9;
            for (int h = 0; h < hoops; h++)
            {
                await Slices.Breath;
                float z0 = -15f + 30f * h / hoops, z1 = z0 + 30f / hoops * 1.08f;
                for (int k = 0; k < around; k++)
                {
                    float a = k * Tunnel.TwoPi / around, b = (k + 1) * Tunnel.TwoPi / around;
                    // It split along the back, and the ends are in rags.
                    float torn = Mathf.Abs(Mathf.DeltaAngle(a * Mathf.Rad2Deg, 74f + 5f * Mathf.Sin(h * 1.3f)));
                    if (torn < 13f + 5f * Hash(h, 96) || ((h == 0 || h == hoops - 1) && Hash(k / 2, h + 97) > 0.5f)) continue;
                    Vector3 P(float t, float r, float z) => new Vector3(Mathf.Cos(t) * r, Mathf.Sin(t) * r, z);
                    float zm = Mathf.Lerp(z0, z1, 0.75f);
                    Vector3 o = P((a + b) * 0.5f, 1f, 0f);
                    for (int e = -1; e <= 1; e += 2)
                    {
                        float d = e > 0 ? 0.2f : 0f;
                        c[husk].Face(P(a, 15.4f + d, z0), P(b, 15.4f + d, z0), P(b, 16.6f + d, zm), P(a, 16.6f + d, zm), o * e).Face(P(a, 16.6f + d, zm), P(b, 16.6f + d, zm), P(b, 16f + d, z1), P(a, 16f + d, z1), o * e);
                    }
                }
            }
            await Slices.Breath;
            Raised(c.Done("cast skin", husk, body, crown), g);
            await Slices.Breath;
            Portal(g);
        }
    }
}
