using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static StarGyre.Graft;

namespace StarGyre
{
    /// <summary>
    /// Stage 45, THE BURROWER (RSG-T132): a leviathan of forty-two rings, shingled in glass that fused on it, with a round mouth of
    /// grinding plates set three deep, each ring turning against the last. It runs under the desert as a ridge. Where the ridge stops it breaches: up through the
    /// ring in two places at once, over, and down in front of you to hang there with its gills spread. They are lit only while it hangs.
    /// The whole animal lies on one curve, laid afresh for each leap; what goes through the ring is what is drawn there.
    /// </summary>
    public sealed partial class SandLeviathan : KitBoss
    {
        static readonly Color Blood = new Color(1f, 0.24f, 0.05f), Grit = new Color(0.9f, 0.68f, 0.42f), Glint = new Color(0.6f, 1f, 1f);
        const int Rings = 42, Samples = 150, Teeth = 9, Gills = 5;
        const float Space = 1.62f, Girth = 1.62f, Ground = -20f, Off = 4.6f, Glazed = 1.3f;      // Off: how far from the middle the leap goes by; Glazed: how much its glass adds to its girth

        readonly Transform[] rings = new Transform[Rings];
        readonly Skeleton.Hinge[] lips = new Skeleton.Hinge[7], gills = new Skeleton.Hinge[Gills * 2], fins = new Skeleton.Hinge[Rings * 2];
        readonly Transform[] mills = new Transform[3], combs = new Transform[Gills * 2];
        readonly List<Vector3> way = new List<Vector3>();
        readonly Vector3[] pts = new Vector3[Samples + 1];
        readonly float[] len = new float[Samples + 1];
        readonly List<Transform> flares = new List<Transform>();
        Transform head, ridge, backlight;
        Material flesh, belly, glass, deep, horn, sand;
        Timed hanging;
        float gone, whole, hangAt, laneAt, sway, gape, grind = 90f, mill, sunk = 1f;
        Vector3 ridgeAt = new Vector3(0f, Ground, 90f), ridgeWas;
        LeapLane lane;
        bool up, running, begun;
        float coming;
        int broken;

        protected override Surface Made => Surface.Hide;
        protected override float Uptime => 0.4f;
        protected override float Grade => 0.4f;
        protected override bool HullTurns => false;

        // ---------------------------------------------------------------- the animal

        protected override void Build()
        {
            Body.Radius = R * 0.52f;
            Body.Solid = false;
            flesh = Skins.Of(Surface.Hide, new Color(0.34f, 0.22f, 0.15f), 1.8f, 0.05f);
            belly = Skins.Of(Surface.Hide, new Color(0.5f, 0.37f, 0.26f), 1.6f, 0.06f);
            glass = Skins.Of(Surface.Ice, new Color(0.24f, 0.5f, 0.52f), 2.6f, 0.18f);
            deep = Skins.Of(Surface.Ice, new Color(0.08f, 0.2f, 0.24f), 2.4f, 0.13f);
            horn = Skins.Of(Surface.Hide, new Color(0.13f, 0.1f, 0.1f), 0.8f, 0.04f);
            sand = Skins.Of(Surface.Sand, new Color(0.42f, 0.31f, 0.22f), 4f, 0.08f);
            for (int i = 0; i < Rings; i++) BuildRing(i);
            BuildHead();
            BuildRidge();
            backlight = Around.Backlight(Hull, new Color(0.35f, 0.6f, 1f), 0.34f, R * 3.4f);
            Guard(hanging = new Timed(3f), Core);
            BuildSecond();
            // It is seen first a long way off, crossing over the pan in one leap.
            Lay(P(-34f, Ground - 14f, 62f), P(-30f, Ground, 60f), P(-20f, 2f, 57f), P(-6f, 13f, 54f), P(10f, 9f, 52f), P(22f, -6f, 52f), P(27f, Ground, 52f), P(30f, Ground - 16f, 52f));
            up = true;
        }

        float GirthOf(int i) => Girth * (i == 0 ? 0.98f : i < 26 ? 1f + 0.05f * Mathf.Sin(i * 0.5f) : Mathf.Lerp(1f, 0.16f, Mathf.Pow((i - 26f) / (Rings - 27f), 1.5f)));

        /// <summary>One ring, its +z toward the head: a barrel of muscle, seven shingles of fused glass over its back and sides, a soft belly, a pair of stub
        /// fins that row it through the sand. Four castings, and sizes to suit.</summary>
        void BuildRing(int i)
        {
            int v = i % 4;
            float g = GirthOf(i);
            Transform t = rings[i] = NewNode("Ring " + i), b = Pivot(t, "Barrel", Vector3.zero);
            b.localScale = new Vector3(g, g, 1f);
            Bit(b, "Muscle", Turned("levi muscle", 16, -0.95f, 0.8f, -0.6f, 0.93f, 0f, 0.98f, 0.55f, 0.92f, 0.95f, 0.78f), flesh);
            for (int k = 0; k < 5; k++) { float a = -Mathf.PI * 0.5f + (k - 2) * 0.27f; Bit(b, "Belly", Foundry.Rod("levi belly" + k, 5, 0.15f, 0.11f, Around.At(a, 0.86f, -0.9f), Around.At(a, 0.99f, -0.1f), Around.At(a, 0.84f, 0.85f)), belly); }
            for (int k = 0; k < 7; k++)
            {
                float a = -0.42f + k * 0.664f, h = Forms.Hash(k, v + 141);
                Transform p = Pivot(b, "Shingle", Around.At(a, 0.95f, 0f), Quaternion.LookRotation(Vector3.back, Around.At(a, 1f)));
                // Broad at the front, where it is rooted; melted to a wandering edge behind, and lifted off the next ring's.
                Bit(p, "Glass", Foundry.Hull($"levi shingle{v}{k}", Rib(-0.75f, 0.52f, 0.1f, 0.03f), Rib(-0.3f, 0.68f, 0.24f, 0.07f, 0.06f), Rib(0.45f + 0.15f * h, 0.62f, 0.2f, 0.06f, 0.17f), Rib(0.95f + 0.35f * h, 0.2f + 0.2f * h, 0.07f, 0.02f, 0.28f)), (k + v) % 3 == 0 ? deep : glass);
                if ((k + v) % 2 == 0) Bit(p, "Drip", Foundry.Rod($"levi drip{v}{k % 3}", 5, 0.08f, 0.02f, P(0.1f, 0.2f, -0.2f), P(0.16f, 0.32f, 0.3f), P(0.05f, 0.4f, 0.8f + 0.3f * h)), glass);
            }
            for (int k = 0; k < 6; k++) { float a = k * 1.047f + 0.3f; Bit(b, "Bristle", Foundry.Rod("levi bristle", 4, 0.045f, 0f, P(0f, 0f, 0f), P(0f, 0.22f, -0.16f), P(0f, 0.38f, -0.46f)), horn, Around.At(a, 0.86f, -0.75f), P(0f, 0f, a * Mathf.Rad2Deg - 90f)); }
            for (int s = 0; s < 2; s++)
            {
                if (i < 2 || i > 34) continue;
                float f = s * 2 - 1;
                Transform w = Pivot(b, "Fin", P(f * 0.88f, -0.36f, 0.1f));
                Bit(w, "Fin", Foundry.Sheet("levi fin" + s, 4, 5, (u, y) => P(f * y * 0.55f, -0.24f * y * y, Mathf.Lerp(0.42f - 0.3f * y, -0.42f - 0.62f * y, u)), (u, y) => 0.12f - 0.07f * y), i % 2 == 0 ? deep : flesh);
                for (int k = 0; k < 3; k++) Bit(w, "Spoke", Foundry.Rod($"levi spoke{s}{k}", 4, 0.07f, 0.02f, P(0f, 0.04f, 0.25f - 0.25f * k), P(f * 0.32f, -0.05f, 0.1f - 0.36f * k), P(f * 0.62f, -0.28f, -0.05f - 0.46f * k)), horn);
                Kitbash.Join(w);
                fins[i * 2 + s] = Bones.Bend(w, Vector3.forward * f, -50f, 55f, 2.4f, 0.7f);
            }
            Kitbash.Join(b, fins[i * 2] != null ? new[] { fins[i * 2].T, fins[i * 2 + 1].T } : new Transform[0]);
            if (i == 1) BuildGills(t);
        }

        static Mesh Turned(string key, int sides, params float[] zr) => Shipwright.Turned(key, sides, zr);

        /// <summary>Behind the head, five slits to a side under armoured covers. The covers lift forward and out, and what is under them is the reason it dives.</summary>
        void BuildGills(Transform on)
        {
            Transform seat = Pivot(on, "Gill Seat", P(0f, 0f, 0.1f), Quaternion.Euler(0f, 180f, 0f));        // its -z is toward the head, and so toward you
            Heart("Gills", 100, Blood, 0.3f, -1.2f);
            Ride(Core, seat);
            for (int k = 0; k < Gills * 2; k++)
            {
                float f = k < Gills ? 1f : -1f, a = (k % Gills - 2) * 0.42f + (f > 0f ? 0f : Mathf.PI);
                Transform c = Pivot(on, "Gill Cover", Around.At(a, 1.5f, -0.75f), Quaternion.LookRotation(Vector3.forward, Around.At(a, 1f)));
                Bit(c, "Cover", Foundry.Hull("levi cover" + k % 2, Rib(-0.2f, 0.62f, 0.2f, 0.06f), Rib(0.5f, 0.72f, 0.22f, 0.07f, 0.12f), Rib(1.25f, 0.6f, 0.16f, 0.05f, 0.16f), Rib(1.6f, 0.26f, 0.06f, 0.02f, 0.1f)), k % 2 == 0 ? glass : deep);
                Bit(c, "Hinge", Foundry.Rod("levi cover root", 6, 0.16f, 0.16f, P(-0.3f, 0f, -0.1f), P(0f, 0.08f, -0.14f), P(0.3f, 0f, -0.1f)), flesh);
                Kitbash.Join(c);
                gills[k] = Bones.Bend(c, Vector3.right, -78f, 2f, 2f, 0.65f);
                // The inside of the cover is lined with the same red combs: spread, they stand round behind its mouth where you can see them.
                Transform m = combs[k] = Pivot(Core.T, "Comb", Vector3.zero);
                for (int n = 0; n < 5; n++) Lamp(m, Foundry.Rod("levi comb", 5, 0.085f, 0.03f, P(0f, -0.1f, 0.15f), P(0f, -0.26f, 0.8f), P(0f, -0.16f, 1.42f)), P(-0.24f + 0.12f * n, 0f, -0.05f * Mathf.Abs(n - 2)));
                Transform s = Pivot(seat, "Slit", Vector3.zero, Quaternion.Inverse(seat.localRotation) * Quaternion.LookRotation(Vector3.forward, Around.At(a, 1f)));
                // Each slit is a comb of red filaments between two lips.
                for (int n = 0; n < 6; n++) Lamp(Core.T, Foundry.Rod("levi filament" + n % 3, 4, 0.07f, 0.02f, P(0f, 1.42f, 0f), P(0f, 1.72f, 0.12f), P(0f, 2f + 0.1f * (n % 3), 0.42f)), P(0f, 0f, 0f)).SetParent(s, false);
                for (int n = 0; n < 6; n++) { Transform l = s.GetChild(n); l.localPosition = P(0f, 0f, -0.5f + 0.2f * n); l.localRotation = Quaternion.identity; }
                s.SetParent(Core.T, false);
                Transform lipsOf = Pivot(seat, "Slit Lips", Vector3.zero, s.localRotation);
                for (int e = -1; e <= 1; e += 2) Bit(lipsOf, "Lip", Foundry.Rod("levi gill lip" + e, 5, 0.13f, 0.07f, P(e * 0.17f, 1.5f, -0.8f), P(e * 0.24f, 1.72f, -0.1f), P(e * 0.13f, 1.6f, 0.7f)), belly);
                Kitbash.Join(lipsOf);
                if (k % 2 == 0) flares.Add(MeshKit.Child(seat, "Flare", Look.HaloCard, Look.Halo(Blood, 0.32f), Quaternion.Inverse(seat.localRotation) * Around.At(a, 1.8f, 0.3f), Vector3.zero, 2.6f).transform);
            }
        }

        /// <summary>No eyes and no face: a collar of glass, seven lips that peel back, and in the round of the throat three rings of grinding plates.</summary>
        void BuildHead()
        {
            head = Pivot(rings[0], "Head", P(0f, 0f, 0.85f));
            Bit(head, "Collar", Turned("levi collar", 18, -0.5f, 1.35f, 0f, 1.72f, 0.5f, 1.78f, 0.75f, 1.6f, 0.7f, 1.38f, 0f, 1.3f, -0.9f, 1f, -1.6f, 0f), flesh);
            for (int k = 0; k < 14; k++) { float a = k * Tunnel.TwoPi / 14f; Bit(head, "Gum", Foundry.Rod("levi gum", 5, 0.17f, 0.09f, P(0f, 1.62f, 0.5f), P(0f, 1.42f, 0.86f), P(0f, 1.2f, 0.62f), P(0f, 1f, 0.1f)), belly, Vector3.zero, P(0f, 0f, a * Mathf.Rad2Deg)); }
            Bit(head, "Gullet", MeshKit.Prism(18, 1.05f, 0.05f), horn, P(0f, 0f, -0.85f));
            var own = new List<Transform>();
            for (int m = 0; m < 3; m++)
            {
                Transform t = mills[m] = Pivot(head, "Mill", P(0f, 0f, 0.42f - 0.42f * m));
                own.Add(t);
                float far = 1.34f - 0.24f * m;
                int n = Teeth * 2 - m * 4;
                for (int k = 0; k < n; k++)
                {
                    // A plate rooted in the gum, square across its cutting edge, ribbed, leaning in on the throat.
                    Transform p = Pivot(t, "Plate", Around.At(k * Tunnel.TwoPi / n, far), Quaternion.LookRotation(Around.At(k * Tunnel.TwoPi / n, -1f, -0.28f), Vector3.forward));
                    Bit(p, "Plate", Foundry.Hull($"levi plate{m}", Rib(-0.15f, 0.34f - 0.03f * m, 0.24f, 0.05f), Rib(0.25f, 0.36f - 0.03f * m, 0.2f, 0.04f), Rib(0.56f - 0.06f * m, 0.24f, 0.09f, 0.02f), Rib(0.62f - 0.06f * m, 0.1f, 0.03f, 0.01f)), (k + m) % 3 == 0 ? glass : k % 2 == 0 ? horn : belly);
                }
                Kitbash.Join(t);
            }
            for (int k = 0; k < lips.Length; k++)
            {
                float a = Mathf.PI * 0.5f + k * Tunnel.TwoPi / lips.Length;
                Transform l = Pivot(head, "Lip", Around.At(a, 1.62f, 0.5f), Quaternion.LookRotation(Vector3.forward, Around.At(a, 1f)));
                Bit(l, "Lip", Foundry.Hull("levi lip", Rib(-0.35f, 1.2f, 0.4f, 0.13f, 0.02f), Rib(0.35f, 1.42f, 0.42f, 0.14f, 0.08f), Rib(1.05f, 1f, 0.3f, 0.1f, -0.04f), Rib(1.6f, 0.34f, 0.14f, 0.04f, -0.26f)), flesh);
                Bit(l, "Glass", Foundry.Hull("levi lip glass" + k % 2, Rib(-0.55f, 0.6f, 0.12f, 0.03f, 0.22f), Rib(0.1f, 1f, 0.22f, 0.06f, 0.32f), Rib(0.9f, 0.7f, 0.16f, 0.05f, 0.24f), Rib(1.45f + 0.15f * (k % 2), 0.16f, 0.06f, 0.02f, 0f)), k % 2 == 0 ? glass : deep);
                for (int n = 0; n < 5; n++) Bit(l, "Hook", Foundry.Rod("levi hook", 4, 0.085f, 0f, P(0f, 0f, 0f), P(0f, -0.2f, 0.06f), P(0f, -0.36f, -0.12f)), horn, P(-0.42f + 0.21f * n, -0.13f, 0.95f - 0.2f * Mathf.Abs(n - 2)));
                Kitbash.Join(l);
                lips[k] = Bones.Bend(l, Vector3.right, -96f, 44f, 2f, 0.65f);
                own.Add(l);
            }
            Kitbash.Join(head, own.ToArray());
        }

        /// <summary>What shows of it underground: the sand heaved up in a long back, splitting along the top, plates of the pan tipped up on both sides.</summary>
        void BuildRidge()
        {
            ridge = NewNode("Ridge");
            for (int k = 0; k < 7; k++)
            {
                float b = 2.9f - 0.33f * k;
                Bit(ridge, "Back", MeshKit.Ico(1f, 2, 0.09f, k), sand, P(0.5f * Mathf.Sin(k * 1.9f), 0f, 0.4f + k * 2.3f), P(0f, k * 50f, 0f)).localScale = new Vector3(b * 1.25f, b * 0.75f, b * 1.1f);
                for (int s = -1; s <= 1; s += 2)
                    Bit(ridge, "Crust", Foundry.Hull("levi crust" + k % 3, Rib(0f, 1.9f, 0.3f, 0.08f), Rib(1f, 1.5f, 0.26f, 0.07f, 0.1f), Rib(1.9f, 0.4f, 0.12f, 0.03f, 0.1f)), k % 2 == 0 ? deep : glass, P(s * b * 0.8f, b * 0.35f, k * 2.2f), P(-38f - 9f * (k % 3), s * 70f, 0f));
            }
            Kitbash.Join(ridge);
        }

        // ---------------------------------------------------------------- the curve it lies on

        /// <summary>A smooth curve through these places, measured along its length.</summary>
        void Lay(params Vector3[] through)
        {
            way.Clear(); way.AddRange(through);
            int n = way.Count - 1;
            for (int i = 0; i <= Samples; i++)
            {
                float u = i * n / (float)Samples;
                int k = Mathf.Min(n - 1, (int)u);
                Vector3 a = way[Mathf.Max(0, k - 1)], b = way[k], c = way[k + 1], d = way[Mathf.Min(n, k + 2)];
                float t = u - k;
                pts[i] = 0.5f * (2f * b + (c - a) * t + (2f * a - 5f * b + 4f * c - d) * t * t + (3f * b - a - 3f * c + d) * t * t * t);
                len[i] = i == 0 ? 0f : len[i - 1] + Vector3.Distance(pts[i], pts[i - 1]);
            }
            whole = len[Samples];
            gone = 0f;
        }

        Vector3 On(float s)
        {
            // Before the start and past the end it goes straight on.
            if (s <= 0f) return pts[0] + (pts[0] - pts[1]).normalized * -s;
            if (s >= whole) return pts[Samples] + (pts[Samples] - pts[Samples - 1]).normalized * (s - whole);
            int lo = 0, hi = Samples;
            while (hi - lo > 1) { int mid = (lo + hi) / 2; if (len[mid] <= s) lo = mid; else hi = mid; }
            return Vector3.Lerp(pts[lo], pts[hi], (s - len[lo]) / Mathf.Max(0.0001f, len[hi] - len[lo]));
        }

        /// <summary>How far along the curve it is nearest to a place, looking from one distance on.</summary>
        float Nearest(Vector3 to, float from)
        {
            float best = float.MaxValue, at = 0f;
            for (int i = 0; i <= Samples; i++) { if (len[i] < from) continue; float d = (pts[i] - to).sqrMagnitude; if (d < best) { best = d; at = len[i]; } }
            return at;
        }

        // ---------------------------------------------------------------- the fight

        protected override IEnumerator Round()
        {
            if (Halved)
            {
                // The first goes straight over and down; the second is for you, and it stays.
                yield return Breach(1.5f, 0f);
                yield return Breach(1.2f, 4.1f);
            }
            else yield return Breach(1.9f, 4.4f);
            yield return Wait(0.35f);
        }

        /// <summary>The leap goes by the middle at one side, through the lane you are in and through one other.</summary>
        IEnumerator Breach(float hunt, float hold)
        {
            running = true;
            AudioHub.I.Play(Sfx.WallPass, 0.5f, 0.3f);
            float normal = 0f, side = Random.value < 0.5f ? -1f : 1f;
            for (float t = 0f; t < hunt; t += Time.deltaTime)
            {
                normal = Normal(G.Player.Angle, side);
                Vector3 foot = Foot(normal);
                // It comes up the pan in long slants, and faster than you are.
                Vector3 to = foot + P(9f * Mathf.Sin(t * 3.1f) * (1f - t / hunt), 0f, 46f * Mathf.Pow(1f - t / hunt, 1.5f));
                ridgeAt = Vector3.MoveTowards(ridgeAt, to, Time.deltaTime * 62f);
                yield return null;
            }
            // The ridge stops. Whatever you do now, this is where.
            running = false;
            const float warn = 1.25f, rise = 0.24f;
            Vector2 n = new Vector2(Mathf.Cos(normal), Mathf.Sin(normal)), d = Dir(normal);
            Vector3 footAt = Foot(normal);
            Vector3 C(float along, float z) => P(n.x * Off + d.x * along, n.y * Off + d.y * along, z);
            float s = Mathf.Sign(n.x) == 0f ? 1f : Mathf.Sign(n.x);
            Vector3 mid = C(0f, 0f), over = C(12.5f, 4.5f);
            Vector3 down = footAt + (footAt - C(-10f, 2.4f)).normalized * 30f;
            lane = LeapLane.Mark(G, normal, Off, Girth * Glazed, warn, hold > 0f ? hold + 2.6f : 2.3f);
            for (float t = 0f; t < warn - rise * 0.7f; t += Time.deltaTime)
            {
                ridgeAt = Vector3.Lerp(ridgeAt, footAt, Time.deltaTime * 9f);
                if (Random.value < Time.deltaTime * 34f) Effects.I.Sparkle(ridgeAt + P(Random.Range(-3f, 3f), 2f, 0f), Grit, 4, 3f);
                yield return null;
            }
            if (hold > 0f)
                Lay(down, footAt, C(-10f, 2.4f), mid, C(8.5f, 0.6f), P(over.x * 0.95f, over.y * 0.97f, 5f), P(over.x * 0.7f + s * 0.6f, Mathf.Max(over.y * 0.95f, 8f), 13.5f),
                    P(s * 2.6f, 8.9f, 19.5f), P(s * 1.9f, 7.9f, 23f), P(s, 4.8f, 24.6f), P(s * 0.3f, 1.6f, 23f), P(0f, 0.3f, 19.5f), P(0f, 0f, 14.5f),      // round behind, and back toward you
                    P(-s * 0.5f, -2.8f, 9.8f), P(-s * 1.6f, -8.5f, 9.6f), P(-s * 3.5f, Ground, 16f), P(-s * 5f, Ground - 40f, 34f));
            else Lay(down, footAt, C(-10f, 2.4f), mid, C(8.5f, 0.6f), over, P(over.x * 0.6f - s * 5f, over.y * 0.7f + 3f, 14f), P(-s * 16f, 0f, 24f), P(-s * 22f, Ground, 30f), P(-s * 26f, Ground - 40f, 34f));
            laneAt = Nearest(mid, 0f);
            hangAt = Nearest(P(0f, 0f, 14.5f), laneAt);
            float from = Nearest(footAt, 0f) - 1f;
            gone = from; up = true; sunk = 0f; gape = 0.3f; grind = 420f;          // its lips come through the ring closed in, no wider than the rest of it
            AudioHub.I.Play(Sfx.BigBoom, 0.9f, 0.55f);
            Juice.I.Shake(0.5f);
            Burst(footAt, 1.6f);
            float quick = (laneAt - from) / rise;
            while (gone < laneAt + 12f) { gone += quick * Time.deltaTime; yield return null; }
            gape = 1f;
            if (hold <= 0f)
            {
                for (float pace = quick; gone < whole + Rings * Space - 32f;) { pace = Mathf.MoveTowards(pace, 62f, Time.deltaTime * 260f); gone += pace * Time.deltaTime; yield return null; }
            }
            else
            {
                // Over the top it spends its speed, and comes round in front of you hanging by its own length.
                float a = gone, span = hangAt - a, time = 1f;
                for (float t = 0f; t < time; t += Time.deltaTime) { float u = t / time; gone = a + span * (1f - Mathf.Pow(1f - u, 2.2f)); yield return null; }
                gone = hangAt;
                gape = 0.55f; grind = 150f;
                hanging.Show(hold);
                yield return Wait(hold * 0.3f);
                yield return Spit(Halved ? 5 : 4);
                yield return Wait(Mathf.Max(0.1f, hold * 0.7f - 0.32f * (Halved ? 5 : 4) - 0.5f));
                gape = 0f;          // it shuts its mouth before it goes
                yield return Wait(0.5f);
                hanging.Hide();
                AudioHub.I.Play(Sfx.WallPass, 0.8f, 0.4f);
                bool splashed = false;
                for (float pace = 0f; gone < whole + Rings * Space - 32f;)
                {
                    pace = Mathf.MoveTowards(pace, 66f, Time.deltaTime * 75f);
                    gone += pace * Time.deltaTime;
                    if (!splashed && head.position.y < Ground + 1f) { splashed = true; Burst(head.position, 1.3f); Juice.I.Shake(0.35f); AudioHub.I.Play(Sfx.Boom, 0.8f, 0.5f); }
                    yield return null;
                }
            }
            if (lane != null && !lane.Dead) lane.Clear();
            up = false;
            ridgeAt = P(Mathf.Clamp(head.position.x, -20f, 20f), Ground, 46f);
        }

        /// <summary>The lane you are in is one end of a chord whose middle lies this way from the centre; of the two that do, the steeper.</summary>
        static float Normal(float player, float side)
        {
            float off = Mathf.Acos(Off / Tunnel.RingRadius), a = player + off, b = player - off;
            float da = Mathf.Abs(Mathf.Cos(a)), db = Mathf.Abs(Mathf.Cos(b));
            return Mathf.Abs(da - db) < 0.12f ? (side > 0f ? a : b) : da > db ? a : b;
        }

        /// <summary>Along the chord, and up.</summary>
        static Vector2 Dir(float normal) { var d = new Vector2(-Mathf.Sin(normal), Mathf.Cos(normal)); return d.y < 0f ? -d : d; }

        static Vector3 Foot(float normal)
        {
            Vector2 n = new Vector2(Mathf.Cos(normal), Mathf.Sin(normal)) * Off, d = Dir(normal);
            float along = (Ground - n.y) / Mathf.Max(0.55f, d.y);
            return P(Mathf.Clamp(n.x + d.x * along, -24f, 24f), Ground, 14f);
        }

        void Burst(Vector3 at, float size)
        {
            for (int k = 0; k < 4; k++) Effects.I.Sparkle(at + P(Random.Range(-3f, 3f), k * 1.6f, Random.Range(-2f, 2f)), Grit, 16, 6f * size);
            Effects.I.Debris(at + P(0f, 2f, 0f), new Color(0.5f, 0.75f, 0.75f), 18, 3f * size);
        }

        /// <summary>Ground glass, thrown from the mills either side of you and never at where you hold.</summary>
        IEnumerator Spit(int count)
        {
            grind = 700f;
            yield return Wait(0.32f);
            for (int i = 0; i < count; i++)
            {
                float wide = i % 4 < 2 ? 0.42f : 0.8f;
                G.Shots.FireEnemy(head.position + head.forward * 0.8f, G.Player.Angle + (i % 2 == 0 ? wide : -wide), 14f, 1.1f);
                AudioHub.I.Play(Sfx.Hit, 0.5f, 0.8f);
                lips[i % lips.Length].Kick(-220f);
                yield return Wait(0.32f);
            }
            grind = 150f;
        }

        protected override void OnLit(Part p, bool lit) { if (lit) AudioHub.I.Play(Sfx.Ping, 0.5f, 0.35f); }

        /// <summary>Half gone: a run of its glass has cracked away and it bleeds light from two covers that no longer shut.</summary>
        protected override void OnHalved()
        {
            foreach (int k in new[] { 1, 7 }) { gills[k].Limp = true; gills[k].Droop = -64f; }
            for (int i = 3; i < 9; i++) { Effects.I.Debris(rings[i].position, new Color(0.5f, 0.85f, 0.88f), 9, 2f); Effects.I.Sparkle(rings[i].position, Glint, 8, 2.4f); }
            lips[2].Limp = true; lips[2].Droop = -70f;
            sway = 1f;
            AudioHub.I.Play(Sfx.Boom, 0.8f, 1.5f);
        }

        protected override void OnHurt(float share) => sway = Mathf.Min(1f, sway + share * 6f);

        protected override void Pose(float dt)
        {
            bool open = State == St.Fight && (Form == 2 ? spent && !Turning : hanging.Open(Core));
            CoreOpen = open;
            foreach (Transform f in flares) f.gameObject.SetActive(open);
            if (State == St.Intro)
            {
                // One leap in the distance, while you are told what it is.
                coming += dt;
                gone = 20f + coming * 52f;
                gape = 0.4f;
            }
            else if (State == St.Fight && !begun) { begun = true; up = false; gone = whole + 100f; }
            sway = Mathf.MoveTowards(sway, 0f, dt * 0.35f);
            mill += grind * dt;
            for (int m = 0; m < 3; m++) mills[m].localRotation = Quaternion.Euler(0f, 0f, mill * (m % 2 == 0 ? 1f : -1.3f));
            for (int k = 0; k < lips.Length; k++) lips[k].Aim = Mathf.Lerp(34f, -58f, gape) + (open ? 7f * Mathf.Sin(FightTime * 3f - k * 0.9f) : 0f);
            for (int k = 0; k < gills.Length; k++) gills[k].Aim = open ? -62f + 8f * Breath(FightTime + 0.12f * (k % Gills), 1.1f) : 0f;
            Body.Solid = up && open;
            Around.Fade(backlight, open ? 0f : 40f);
            if (up) Follow(dt);
            for (int k = 0; k < combs.Length; k++) combs[k].SetPositionAndRotation(gills[k].T.position, gills[k].T.rotation);
            // Its tail draws out of the lower place first; what has no body in it any more is safe.
            if (lane != null && !lane.Dead && up)
                for (int k = 0; k < 2; k++)
                {
                    int there = Mathf.Max(0, Mathf.FloorToInt((gone - laneAt - (k == 0 ? -6.5f : 6.5f)) / Space));
                    lane.Wide[k] = there >= Rings ? 0f : GirthOf(there) * Glazed;
                }
            for (int i = 0; i < Rings; i++) if (rings[i].gameObject.activeSelf != (up && i >= broken)) rings[i].gameObject.SetActive(up && i >= broken);
            PoseRidge(dt);
            if (State != St.Fight) return;
            // Where shots go is where its head is.
            Vector3 h = open ? rings[1].position : P(0f, 0f, Z);
            float a = Mathf.Atan2(h.y, h.x), far = new Vector2(h.x, h.y).magnitude;
            CurrentZ = Mathf.Clamp(h.z, 12f, Z);
            BodyAngle = a; BodyOut = Mathf.Min(0.35f, far / Tunnel.ConeRadius(CurrentZ));
        }


        /// <summary>Every ring on the curve, each its own length behind the last; the nearer the head, the more it sways while it hangs.</summary>
        void Follow(float dt)
        {
            float still = Mathf.Clamp01(1f - Mathf.Abs(gone - hangAt) / 9f) * (State == St.Fight ? 1f : 0f), t = FightTime;
            Vector3 Swayed(float s)
            {
                Vector3 p = On(s);
                float near = Mathf.Clamp01((s - laneAt - 12f) / 22f);          // where it goes through the ring it doesn't stir
                if (still <= 0f || near <= 0f) return p;
                float swing = near * near * still, late = (gone - s) * 0.09f;
                return p + P(1.15f * Mathf.Sin(t * 1.05f - late), 0.65f * Mathf.Sin(t * 1.45f - late + 1f), 0.4f * Mathf.Sin(t * 0.8f - late)) * swing
                    + P(Mathf.Sin(t * 11f - late * 5f), Mathf.Sin(t * 9f - late * 5f), 0f) * (sway * swing * 0.45f);
            }
            Vector3 up_ = Vector3.back;
            for (int i = 0; i < Rings; i++)
            {
                float s = gone - i * Space;
                Vector3 at = Swayed(s), dir = Swayed(s + 0.6f) - Swayed(s - 0.6f);
                if (dir.sqrMagnitude < 0.0001f) dir = Vector3.forward;
                if (i == 0 && Mathf.Abs(Vector3.Dot(dir.normalized, up_)) > 0.9f) up_ = Vector3.up;
                Quaternion q = Quaternion.LookRotation(dir, up_);
                up_ = q * Vector3.up;          // handed on down the body, so that it never flips over
                rings[i].SetPositionAndRotation(at, q);
                // Muscle bunches in a wave from head to tail as it moves.
                float bulge = 1f + 0.05f * Mathf.Sin(gone * 0.7f + i * 0.8f + t * 2.4f);
                rings[i].GetChild(0).localScale = new Vector3(GirthOf(i) * bulge, GirthOf(i) * bulge, 1.02f);
                if (fins[i * 2] == null) continue;
                float row = Form == 2 && i < Hooded ? Hood(i) : 26f * Mathf.Sin(gone * 0.5f + t * 3.2f - i * 0.62f);
                fins[i * 2].Aim = row; fins[i * 2 + 1].Aim = row;
            }
        }

        void PoseRidge(float dt)
        {
            bool show = State == St.Fight && !up;
            sunk = Mathf.MoveTowards(sunk, show ? 0f : 1f, dt * (show ? 2.6f : 4f));
            if (ridge.gameObject.activeSelf != sunk < 0.99f) ridge.gameObject.SetActive(sunk < 0.99f);
            Vector3 move = ridgeAt - ridgeWas;
            ridgeWas = ridgeAt;
            // Its long back trails away behind the place where the head is.
            Vector3 back = move.sqrMagnitude > 0.0004f ? -move.normalized : ridge.rotation * Vector3.forward;
            back.y = 0f;
            if (back.sqrMagnitude > 0.01f) ridge.rotation = Quaternion.Slerp(ridge.rotation, Quaternion.LookRotation(back), 1f - Mathf.Exp(-dt * 6f));
            ridge.position = ridgeAt + P(0f, -3.4f * sunk + (running ? 0.35f * Mathf.Sin(Time.time * 17f) : 0.2f * Mathf.Sin(Time.time * 41f)), 0f);
            if (show && move.sqrMagnitude > 0.001f && Random.value < dt * 60f) Effects.I.Sparkle(ridge.position + P(Random.Range(-2f, 2f), 1.6f, 0f), Grit, 4, 3.2f);
        }

        // ---------------------------------------------------------------- its end

        /// <summary>It comes up once more, far out, and can't get down again: it falls along its own dunes, and from the head back every plate on it goes, one ring after
        /// another, and the desert's glass with it.</summary>
        protected override IEnumerator Die()
        {
            if (Form == 2) LetDown();
            CoreOpen = false; hanging.Hide(); running = false;
            Core.T.gameObject.SetActive(false);
            foreach (Transform f in flares) f.gameObject.SetActive(false);
            CurrentZ = Z; BodyOut = 0f;
            gape = 1f; grind = 40f;
            // Off the curve it was shot on, and under.
            for (float pace = 0f, t = 0f; t < 1.3f && up; t += Time.deltaTime) { pace = Mathf.MoveTowards(pace, 72f, Time.deltaTime * 120f); gone += pace * Time.deltaTime; if (gone > whole + Rings * Space * 0.5f) break; yield return null; }
            Burst(P(0f, Ground, 24f), 1.4f);
            up = false;
            yield return Wait(0.5f);
            const float lie = -15.5f;
            Lay(P(-30f, Ground - 40f, 40f), P(-24f, Ground, 38f), P(-19f, -4f, 36f), P(-10f, 9.5f, 34f), P(0f, 9f, 33f), P(8f, -3f, 32f), P(12f, lie, 32f), P(17f, lie, 36f), P(16f, lie, 44f), P(8f, lie, 47f), P(-2f, lie, 44f), P(-12f, lie, 46f), P(-22f, lie, 50f), P(-34f, lie, 52f));
            gone = Nearest(P(-24f, Ground, 38f), 0f); up = true; hangAt = -100f;
            AudioHub.I.Play(Sfx.BigBoom, 0.9f, 0.5f);
            Burst(P(-24f, Ground, 38f), 2f);
            float end = whole - 6f, pace2 = 52f;
            bool fell = false;
            while (gone < end - 0.5f)
            {
                pace2 = Mathf.MoveTowards(pace2, fell ? 5f : 34f, Time.deltaTime * (fell ? 22f : 20f));
                gone += pace2 * Time.deltaTime;
                if (!fell && gone > Nearest(P(12f, lie, 32f), 0f)) { fell = true; Juice.I.Shake(0.8f); AudioHub.I.Play(Sfx.BigBoom, 1f, 0.4f); Burst(P(12f, lie, 32f), 2.4f); }
                if (fell && Random.value < Time.deltaTime * 30f) Effects.I.Sparkle(head.position, Grit, 8, 4f);
                if (fell && pace2 <= 5.1f) break;
                yield return null;
            }
            gape = 0.3f; grind = 0f;
            foreach (Skeleton.Hinge h in lips) { h.Limp = true; h.Droop = -20f; }
            yield return Wait(0.7f);
            for (int i = 0; i < Rings; i++)
            {
                Vector3 at = rings[i].position;
                Effects.I.Debris(at, new Color(0.5f, 0.88f, 0.9f), 9, 2.6f);
                Effects.I.Sparkle(at, Glint, 14, 4f);
                if (i % 3 == 0) { AudioHub.I.Play(Sfx.Hit, 0.8f, 1.5f - 0.02f * i); Juice.I.Shake(0.18f); }
                Breakup.I.Wreck(rings[i], at, P(0f, 2f, 0f), 1.1f, 1.2f, 0.2f, 6);
                broken = i + 1;
                yield return Wait(Mathf.Lerp(0.075f, 0.03f, i / (float)Rings));
            }
            // And out across the pan, farther and farther off.
            for (int k = 0; k < 9; k++)
            {
                for (int s = -1; s <= 1; s += 2) Effects.I.Sparkle(P(s * (12f + 7f * k), lie + 2f, 40f + 8f * k), Glint, 14, 6f);
                AudioHub.I.Play(Sfx.Hit, 0.6f - 0.05f * k, 1.7f - 0.08f * k);
                yield return Wait(0.09f);
            }
            Juice.I.Flash(Glint, 0.25f);
            yield return Wait(0.5f);
            HideAll();
        }
    }

    /// <summary>
    /// The line of the Burrower's leap through the ring (RSG-T132): a straight chord at one side of the middle, as thick as the animal is where it
    /// crosses. A ship between the two places has its nose in the body, so all of that side is marked, and all of it is to be left;
    /// it is deadly from the moment the head comes up through it until the tail is out.
    /// </summary>
    public sealed class LeapLane : Standing
    {
        const float Side = 1.43f;          // how far round from the middle of the leap a ship still touches it, nose and wings and all
        float normal, off;
        /// <summary>How thick the body is now at the lower and at the upper place, in metres; none once it is out.</summary>
        public readonly float[] Wide = new float[2];
        MeshRenderer mark;

        public static LeapLane Mark(Game g, float normal, float off, float thick, float warn, float hold)
        {
            LeapLane l = New<LeapLane>(g.HazardRoot, "Leap Lane", warn, hold, true);
            l.normal = normal; l.off = off / Tunnel.RingRadius; l.Wide[0] = l.Wide[1] = thick;
            l.mark = Mark(l.transform, normal, Side);
            g.AddHazard(l);
            return l;
        }

        /// <summary>The tail is out of it.</summary>
        public void Clear() => Hold = Mathf.Min(Hold, Mathf.Max(0f, Age - WarnTime));

        /// <summary>The pilot's own look ahead: is any of this side still to be kept out of?</summary>
        public override bool Threatens(float angle, float within)
        {
            if (Age + within < LiveFrom || Age > LiveTo) return false;
            float round = Tunnel.Delta(normal, angle);
            if (Mathf.Abs(round) > Side) return false;
            float up = Mathf.Cos(normal) < 0f ? -round : round;
            return (up < 0.25f && Wide[0] > 0f) || (up > -0.25f && Wide[1] > 0f);
        }

        protected override bool Covers(Vector2 p, float hull, float at)
        {
            float along = p.y * Mathf.Cos(normal) - p.x * Mathf.Sin(normal), wide = Wide[along * (Mathf.Cos(normal) < 0f ? -1f : 1f) < 0f ? 0 : 1];
            return wide > 0f && Mathf.Abs(p.x * Mathf.Cos(normal) + p.y * Mathf.Sin(normal) - off) < wide / Tunnel.RingRadius + hull;
        }

        protected override void Draw(float dt) => mark.enabled = Age < WarnTime && Blink;

        protected override void OnStrike()
        {
            float a = Mathf.Acos(off);
            for (int i = -1; i <= 1; i += 2) Effects.I.Sparkle(Tunnel.Ring(normal + i * a), new Color(0.9f, 0.68f, 0.42f), 14, 3f);
        }
    }
}
