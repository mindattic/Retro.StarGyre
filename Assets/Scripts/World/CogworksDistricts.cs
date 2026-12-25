using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Stage 80, The Cogworks (RSG-T282): a timekeeping engine the size of a moon, old iron where the Escapement is watchmaker's work. The
    /// Train is a mill on a giant's scale, wheels lying flat above and below you on shafts as thick as towers, with lit galleries for a
    /// crew that never came. The Strike is where it says the hour: bells in their frames down both sides, green with age, and the hammers
    /// that go along them. The Hours is the face it has cut every one into, terraces of tablets scored in twelves, under a cold light;
    /// the Reckoner stands before the dial at the end of it.
    /// </summary>
    public sealed class CogworksDistricts : Parted
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() => Biomes.Own<CogworksDistricts>(80);

        protected override int PartOf(int stage) => 0;
        protected override Variant[] Variants() => new[]
        {
            new Variant
            {
                Name = "The Train", Rows = Train, Air = TrainAir, Landmark = GreatWheel, Moves = Turn, Closed = true,
                Look = t => { t.Rock = new Color(0.52f, 0.38f, 0.22f); t.Accent = new Color(1f, 0.7f, 0.3f); t.Fog = new Color(0.125f, 0.075f, 0.036f); t.Background = new Color(0.036f, 0.022f, 0.012f); t.FogStart = 34f; t.FogEnd = 158f; }
            },
            new Variant
            {
                Name = "The Strike", Rows = Strike, Air = StrikeAir, Landmark = GreatBell, Moves = Turn, Closed = true, Gate = RingGear,
                Look = t => { t.Rock = new Color(0.36f, 0.42f, 0.36f); t.Accent = new Color(1f, 0.82f, 0.5f); t.Fog = new Color(0.06f, 0.088f, 0.078f); t.Background = new Color(0.018f, 0.028f, 0.026f); t.FogStart = 32f; t.FogEnd = 170f; }
            },
            new Variant
            {
                Name = "The Hours", Rows = Hours, Air = HoursAir, Landmark = Dial, Moves = Turn, Closed = true, Gate = RingGear,
                Look = t => { t.Rock = new Color(0.4f, 0.46f, 0.56f); t.Accent = new Color(0.72f, 0.86f, 1f); t.Fog = new Color(0.07f, 0.092f, 0.132f); t.Background = new Color(0.02f, 0.027f, 0.042f); t.FogStart = 36f; t.FogEnd = 178f; }
            }
        };

        Material iron, worn, black, bronze, stone, cut, lamp, pane;
        Material[] tones, light;

        protected override void Mix()
        {
            iron = Solid(t => Color.Lerp(t.Rock, new Color(0.34f, 0.32f, 0.31f), 0.45f) * 0.5f, 0.07f, Surface.Plate, 17f);
            iron.SetFloat("_Relief", 0.5f);
            worn = Solid(t => Color.Lerp(t.Rock, new Color(0.7f, 0.55f, 0.35f), 0.45f) * 0.48f, 0.08f);
            worn.SetFloat("_Smoothness", 0.7f);
            black = Solid(t => Color.Lerp(t.Rock, t.Fog, 0.7f) * 0.32f, 0.05f);
            bronze = Solid(t => Color.Lerp(new Color(0.3f, 0.4f, 0.31f), t.Rock, 0.35f) * 0.62f, 0.09f, Surface.Sand, 13f);
            bronze.SetFloat("_Gloss", 0.7f);
            bronze.SetFloat("_Relief", 0.4f);
            stone = Solid(t => Color.Lerp(t.Rock, Color.gray, 0.2f) * 0.46f, 0.08f, Surface.Sand, 28f);
            stone.SetFloat("_Relief", 0.4f);
            cut = Solid(t => Color.Lerp(t.Background, t.Rock, 0.12f) * 0.7f, 0.04f);
            lamp = Shine(t => t.Accent * 1.2f);
            pane = Shine(t => Color.Lerp(t.Accent, new Color(1f, 0.62f, 0.24f), 0.6f) * 0.8f);
            tones = Tones(9, (t, u) => Color.Lerp(Color.Lerp(t.Background, t.Fog, 0.5f), Color.Lerp(t.Rock, t.Accent, 0.38f), u * (0.36f + 0.54f * u)));
            light = Tones(4, (t, u) => Color.Lerp(Color.Lerp(t.Fog, t.Accent, 0.28f), Color.Lerp(t.Accent, Color.white, 0.2f), u));
        }

        // ---------------------------------------------------------------- what moves

        sealed class Rotor { public Transform T; public Vector3 About; public float Rate, Start; }
        sealed class Hammer { public Transform T; public float Late; }
        readonly List<Rotor> rotors = new List<Rotor>();
        readonly List<Hammer> hammers = new List<Hammer>();
        readonly List<MeshRenderer> glows = new List<MeshRenderer>();
        Transform clapper, minute, hour;

        /// <summary>Down hard at the start of its time, back slowly.</summary>
        static float Blow(float u) => u < 0.06f ? u / 0.06f : u < 0.7f ? 1f - Mathf.SmoothStep(0f, 1f, (u - 0.1f) / 0.6f) : 0f;

        void Turn(float dt, float speed)
        {
            foreach (Rotor r in rotors) if (r.T.gameObject.activeInHierarchy) r.T.localRotation = Quaternion.AngleAxis(r.Start + r.Rate * Clock, r.About);
            foreach (Hammer h in hammers) if (h.T.gameObject.activeInHierarchy) h.T.localRotation = Quaternion.Euler(0f, 0f, -18f * (1f - Blow(Mathf.Repeat(Clock / 4.8f - h.Late, 1f))));
            if (clapper != null) clapper.localRotation = Quaternion.Euler(0f, 0f, 38f * (1f - Blow(Mathf.Repeat(Clock / 4.8f, 1f))));
            // The minute hand goes a minute in a second, with a tremble as it stops.
            float s = Mathf.Floor(Clock), k = Mathf.Clamp01((Clock - s) * 6f);
            if (minute != null) minute.localRotation = Quaternion.Euler(0f, 0f, -6f * (s + k + (k < 1f ? 0.2f * Mathf.Sin(k * Mathf.PI) : 0f)) - 40f);
            if (hour != null) hour.localRotation = Quaternion.Euler(0f, 0f, -Clock * 0.5f - 200f);
            foreach (MeshRenderer g in glows) Lit(g, Shown.Accent, 0.24f);
        }

        Transform Turning(Made m, Vector3 at, Quaternion lie, float rate, float start)
        {
            Item it = Stand(new Made { Name = m.Name }, new Vector3(0f, 0f, at.z));
            Transform set = Joint(it.T, new Vector3(at.x, at.y, 0f)), t = Joint(set, Vector3.zero);
            set.localRotation = lie;
            Raised(m, t);
            rotors.Add(new Rotor { T = t, About = Vector3.forward, Rate = rate, Start = start });
            return t;
        }

        // ---------------------------------------------------------------- the train

        /// <summary>A mill wheel: cast rim and arms, a walkway bolted round it with its rail, and lamps.</summary>
        Made Millwheel(float r, int teeth, int arms, int kind)
        {
            var c = new Cast();
            Wheelwork.Wheel(c[iron], c[worn], r, teeth, 3.6f, arms, r * 0.075f, 0f, 0.2f);
            // Bolts where the rim's castings meet, a second ring half way out, and struts between the arms.
            for (int k = 0; k < arms; k++)
            {
                Quaternion q = Quaternion.Euler(0f, 0f, (k + 0.5f) * 360f / arms), n = Quaternion.Euler(0f, 0f, 360f * k / arms), m = Quaternion.Euler(0f, 0f, 360f * (k + 1) / arms);
                for (int s = -1; s <= 1; s += 2)
                {
                    c[worn].Box(q * new Vector3(r * 0.83f, 0f, 0f) + Vector3.forward * s * 1.9f, new Vector3(r * 0.13f, r * 0.12f, 0.6f), q);
                    for (int b = 0; b < 4; b++) c[black].Box(q * new Vector3(r * (0.8f + 0.06f * (b % 2)), r * (b / 2 - 0.5f) * 0.07f, 0f) + Vector3.forward * s * 2.3f, Vector3.one * 0.7f, q);
                }
                c[iron].Beam(n * new Vector3(r * 0.45f, 0f, 0f), m * new Vector3(r * 0.45f, 0f, 0f), 1.5f);
                if (k % 2 == kind % 2) c[lamp].Box(n * new Vector3(r * 0.6f, 0f, 0f) + Vector3.forward * 2.2f, new Vector3(1.2f, 0.5f, 0.4f), n).Box(n * new Vector3(r * 0.6f, 0f, 0f) + Vector3.back * 2.2f, new Vector3(1.2f, 0.5f, 0.4f), n);
            }
            return c.Done("mill wheel");
        }

        /// <summary>A shaft standing right up through the works: drum on drum, a lantern pinion, collars, and a gallery of lit rooms round it.</summary>
        Made Shaft(int kind)
        {
            var c = new Cast();
            c[iron].Lathe(new[] { new Vector2(3.2f, -44f), new Vector2(3.2f, -16f), new Vector2(4.6f, -15f), new Vector2(4.6f, -13f), new Vector2(3f, -12f), new Vector2(3f, 11f), new Vector2(4.4f, 12f), new Vector2(4.4f, 14f), new Vector2(3.2f, 15f), new Vector2(3.2f, 44f) }, 20, Vector3.zero, Quaternion.identity);
            float y = kind == 0 ? 2f : -3f;
            // The gallery: floor, windows, roof, and stays under it.
            c[worn].Lathe(new[] { new Vector2(3f, y - 2.6f), new Vector2(6.4f, y - 2.2f), new Vector2(6.4f, y - 1.8f), new Vector2(5.4f, y - 1.8f) }, 20, Vector3.zero, Quaternion.identity).Lathe(new[] { new Vector2(5.4f, y + 1.6f), new Vector2(6.8f, y + 1.7f), new Vector2(3f, y + 3.4f) }, 20, Vector3.zero, Quaternion.identity);
            for (int k = 0; k < 20; k++)
            {
                float a = (k + 0.5f) * Tunnel.TwoPi / 20f;
                Quaternion q = Quaternion.Euler(0f, -a * Mathf.Rad2Deg, 0f);
                Vector3 o = q * Vector3.right;
                c[Hash(k, kind + 5) > 0.4f ? pane : cut].Box(o * 5.1f + Vector3.up * (y - 0.1f), new Vector3(0.3f, 2.5f, 1.1f), q);
                c[iron].Box(o * 5.3f + Vector3.up * (y - 0.1f) + q * Vector3.forward * 0.8f, new Vector3(0.6f, 3.4f, 0.4f), q);
                c[black].Beam(o * 6.3f + Vector3.up * (y - 1.8f), o * 6.3f + Vector3.up * (y - 0.8f), 0.14f);
                // The lantern pinion that drives it, above or below.
                if (k % 2 == 0) c[worn].Tube(new[] { o * 5.2f + Vector3.up * (y - 13f), o * 5.2f + Vector3.up * (y - 6f) }, new[] { 0.55f, 0.55f }, 7);
            }
            foreach (float at in new[] { y - 13.4f, y - 5.6f }) Collar(c[iron], at, 6.2f);
            return c.Done("great shaft");
        }

        static void Collar(Sculpt s, float y, float r) => s.Lathe(new[] { new Vector2(2.9f, y - 0.6f), new Vector2(r, y - 0.6f), new Vector2(r, y + 0.6f), new Vector2(2.9f, y + 0.6f) }, 20, Vector3.zero, Quaternion.identity);

        void Train()
        {
            Made[] wheels = { Millwheel(33f, 66, 8, 0), Millwheel(29f, 58, 6, 1), Millwheel(24f, 48, 8, 2) };
            Made[] shafts = { Shaft(0), Shaft(1) };
            Quaternion flat = Quaternion.Euler(90f, 0f, 0f);
            const int bays = 5;
            for (int i = 0; i < bays; i++)
                for (int s = -1; s <= 1; s += 2)
                {
                    // On every shaft one wheel under your feet, one deeper, and one overhead; the teeth of the two sides cross beneath the lane.
                    float z = (i + (s > 0 ? 0.5f : 0f)) * Span / bays, x = s * 30f;
                    Turning(wheels[i % 2], new Vector3(x, s > 0 ? -20.5f : -25.5f, z), flat, 3.4f * s, 11f * i);
                    Turning(wheels[2], new Vector3(x, s > 0 ? -34f : -31f, z), flat, -5f * s, 17f * i);
                    Turning(wheels[(i + 1) % 2], new Vector3(x, s > 0 ? 25f : 20.5f, z), flat, -3f * s, 5f * i);
                    Stand(shafts[i % 2], new Vector3(x, 0f, z));
                }
            // Upright ones beyond, half in the wall, that carry the motion from floor to floor.
            Made edge = Millwheel(15f, 32, 6, 3);
            for (int i = 0; i < 8; i++) Turning(edge, new Vector3((i % 2 * 2 - 1) * 46f, 0f, (i + 0.25f) * Span / 8f), Quaternion.Euler(0f, 90f, 0f), 4f * (i % 2 * 2 - 1), 9f * i);
            for (int s = -1; s <= 1; s += 2)
                Loft("Mill Wall", Span / 10f, 4, r => { float d = r == 0 ? 2.4f : 0f; return new[] { new Vector2(s * (56f - d), -40f), new Vector2(s * (56f - d), -14f), new Vector2(s * (52f - d), -12f), new Vector2(s * (52f - d), -9f), new Vector2(s * (56f - d), -8f), new Vector2(s * (56f - d), 40f) }; }, new[] { iron, worn }, (r, e) => e == 2 ? 1 : 0, s);
            // Trusses between the shafts, high up, with chains let down from them.
            var over = new Cast();
            Lattice(over[black], over[black], new Vector3(-52f, 36f, 0f), new Vector3(52f, 36f, 0f), 4f, 4f, 4, 14, 0.6f);
            for (int s = -1; s <= 1; s += 2) { Hang(over[worn], new Vector3(s * 14f, 34f, 0f), new Vector3(s * 40f, 34f, 0f), 13f, 0.5f, 10, 5); over[lamp].Box(new Vector3(s * 21f, 33f, 0f), new Vector3(6f, 0.3f, 0.6f)); }
            Made truss = over.Done("mill truss");
            for (int i = 0; i < 8; i++) Stand(truss, new Vector3(0f, 0f, (i + 0.5f) * Span / 8f));
        }

        void TrainAir()
        {
            for (int i = 0; i < 20; i++)
                Wisp(true, i, new Vector3((i % 2 * 2 - 1) * 24f, i % 4 < 2 ? 1f : -4f, (i / 2 + (i % 2) * 0.5f) * Span / 10f), default, new Vector2(18f, 13f), 0.2f, t => t.Accent);
            for (int i = 0; i < 12; i++)
                Wisp(false, i, new Vector3(-30f + 60f * Hash(i, 6), -27f, i * Span / 12f), default, new Vector2(34f, 6f), 0.24f, t => Color.Lerp(t.Fog, t.Accent, 0.08f));
        }

        /// <summary>The Great Wheel, end on: arms like bridges, a second wheel behind it going the other way, and the furnace light between.</summary>
        Transform GreatWheel()
        {
            Transform end = Node("The Great Wheel", Vector3.zero);
            for (int i = 0; i < 4; i++) MeshKit.Child(end, "Light", MeshKit.Arc(i == 0 ? 0f : 0f, 34f - 8f * i, 0f, Tunnel.TwoPi, 48, 0.1f), i == 0 ? tones[3] : light[i - 1], new Vector3(6f, 3f, 14f - 0.4f * i), Vector3.zero);
            void Add(float r, int teeth, int arms, Vector3 at, float rate, float dim, float deep)
            {
                Transform t = Joint(end, at);
                Sculpt rim = new Sculpt(), hub = new Sculpt();
                Wheelwork.Wheel(rim, hub, r, teeth, deep, arms, r * 0.07f, 0f, 0.18f);
                for (int k = 0; k < arms; k++) { Quaternion q = Quaternion.Euler(0f, 0f, (k + 0.5f) * 360f / arms); hub.Box(q * new Vector3(r * 0.84f, 0f, -deep * 0.5f), new Vector3(r * 0.12f, r * 0.11f, 0.8f), q); }
                Relief(t, rim.Done("great rim"), tones, new Vector3(0f, 0.25f, -1f), dim);
                Relief(t, hub.Done("great hub"), tones, new Vector3(0f, 0.25f, -1f), dim - 0.1f);
                rotors.Add(new Rotor { T = t, About = Vector3.forward, Rate = rate });
            }
            Add(24f, 44, 6, new Vector3(16f, 13f, 8f), 5.5f, 0.52f, 3f);
            Add(33f, 60, 8, new Vector3(-6f, -4f, 0f), -4f, 0.26f, 5f);
            Add(9f, 16, 5, new Vector3(-6f, -4f, -4f), -4f, 0.1f, 5f);
            var frame = new Sculpt();
            for (int s = -1; s <= 1; s += 2) frame.Box(new Vector3(s * 47f, 0f, 2f), new Vector3(15f, 96f, 9f)).Box(new Vector3(s * 40f, 0f, -3f), new Vector3(2f, 96f, 3f)).Box(new Vector3(s * 70f, 0f, 10f), new Vector3(40f, 96f, 4f)).Box(new Vector3(0f, s * 46f, 2f), new Vector3(100f, 16f, 9f));
            frame.Box(new Vector3(-6f, -28f, -6f), new Vector3(9f, 44f, 4f)).Box(new Vector3(-6f, -12f, -6.6f), new Vector3(13f, 5f, 5f));
            Relief(end, frame.Done("great frame"), tones, new Vector3(0.4f, 0.5f, -0.6f), 0.38f);
            glows.Add(Flare(end, new Vector3(6f, 3f, -9f), new Vector3(76f, 76f, 1f)));
            return end;
        }

        // ---------------------------------------------------------------- the strike

        static readonly Vector2[] Profile =
        {
            new Vector2(0f, 1.02f), new Vector2(0.3f, 1f), new Vector2(0.47f, 0.92f), new Vector2(0.53f, 0.78f), new Vector2(0.57f, 0.55f), new Vector2(0.64f, 0.33f), new Vector2(0.77f, 0.13f), new Vector2(0.96f, 0f),
            new Vector2(1f, -0.05f), new Vector2(0.95f, -0.07f), new Vector2(0.72f, 0.1f), new Vector2(0.55f, 0.36f), new Vector2(0.46f, 0.76f), new Vector2(0f, 0.86f)
        };

        /// <summary>A bell with its mouth on y 0, r across the half: raised courses round it, the crown it hangs by.</summary>
        static void Bell(Sculpt metal, Sculpt trim, Vector3 at, float r, float tall, int around)
        {
            var line = new Vector2[Profile.Length];
            for (int i = 0; i < line.Length; i++) line[i] = new Vector2(Profile[i].x * r, Profile[i].y * tall);
            metal.Lathe(line, around, at, Quaternion.identity);
            foreach (float y in new[] { 0.17f, 0.24f, 0.7f, 0.76f })
            {
                float w = y < 0.4f ? 0.73f - 0.3f * (y - 0.17f) / 0.3f : 0.555f;
                trim.Lathe(new[] { new Vector2(w * r * 0.98f, (y - 0.015f) * tall), new Vector2(w * r + 0.02f * r, y * tall), new Vector2(w * r * 0.98f, (y + 0.015f) * tall) }, around, at, Quaternion.identity);
            }
            for (int k = 0; k < 4; k++) { Quaternion q = Quaternion.Euler(0f, 90f * k, 0f); trim.Tube(new[] { at + q * new Vector3(0.26f * r, tall, 0f), at + q * new Vector3(0.32f * r, tall * 1.1f, 0f), at + q * new Vector3(0.16f * r, tall * 1.18f, 0f), at + Vector3.up * tall * 1.18f }, new[] { 0.07f * r, 0.07f * r, 0.07f * r, 0.07f * r }, 6); }
        }

        void Strike()
        {
            const int bays = 8;
            // Four sizes, the deepest first; each bay has one hung low and a lighter one over it.
            var low = new Made[4];
            var high = new Made[4];
            for (int i = 0; i < 4; i++)
            {
                Cast a = new Cast(), b = new Cast();
                Bell(a[bronze], a[worn], Vector3.zero, 7.6f - 0.7f * i, 12.4f - i, 30);
                Bell(b[bronze], b[worn], Vector3.zero, 4.6f - 0.4f * i, 7.4f - 0.6f * i, 24);
                low[i] = a.Done("bell", bronze);
                high[i] = b.Done("bell", bronze);
            }
            var frame = new Cast();
            // The bell frame, on the right: raking posts, a headstock to each bell, cross-braces, ladders and a walk.
            for (int e = -1; e <= 1; e += 2)
            {
                float z = e * 10.6f;
                frame[iron].Beam(new Vector3(17.6f, -34f, z), new Vector3(21f, 28f, z), 1.7f).Beam(new Vector3(37f, -34f, z), new Vector3(32f, 28f, z), 1.7f).Beam(new Vector3(18f, -20f, z), new Vector3(36f, 4f, z), 0.8f).Beam(new Vector3(36f, -20f, z), new Vector3(19.4f, 4f, z), 0.8f).Beam(new Vector3(20f, 6f, z), new Vector3(33.6f, 26f, z), 0.7f).Beam(new Vector3(33.6f, 6f, z), new Vector3(20.6f, 26f, z), 0.7f);
                foreach (float y in new[] { 5f, 26f, -19.4f }) frame[iron].Beam(new Vector3(17.6f, y, z), new Vector3(37f, y, z), 1.5f);
            }
            foreach (float y in new[] { 5f, 26f }) { frame[iron].Beam(new Vector3(27f, y, -10.6f), new Vector3(27f, y, 10.6f), 2.2f); frame[worn].Box(new Vector3(27f, y - 1.3f, 0f), new Vector3(3f, 1.2f, 4.4f)); }
            frame[black].Box(new Vector3(18.6f, -19f, 0f), new Vector3(3.4f, 0.3f, 25f));
            for (int k = 0; k < 9; k++) frame[black].Beam(new Vector3(17f, -19f, -12f + 3f * k), new Vector3(17f, -16.6f, -12f + 3f * k), 0.18f);
            frame[black].Beam(new Vector3(17f, -16.6f, -12.4f), new Vector3(17f, -16.6f, 12.4f), 0.2f);
            for (int k = 0; k < 14; k++) frame[black].Beam(new Vector3(34.4f, -18f + 1.7f * k, 10f), new Vector3(35.6f, -18f + 1.7f * k, 10f), 0.2f);
            frame[lamp].Box(new Vector3(18f, 3.6f, 10.6f), new Vector3(0.5f, 1.1f, 0.5f)).Box(new Vector3(18.6f, -18.6f, 0f), new Vector3(0.3f, 0.16f, 8f));
            Made frames = frame.Done("bell frame");
            var arm = new Cast();
            // A hammer that comes down on the bell's lip from the lane's side of it.
            arm[iron].Beam(new Vector3(0f, 0f, 0f), new Vector3(1.2f, -9.4f, 0f), 0.7f).Box(new Vector3(-0.5f, 1.4f, 0f), new Vector3(1.6f, 3f, 1.4f));
            arm[worn].Box(new Vector3(1.4f, -9.8f, 0f), new Vector3(3f, 2f, 2f));
            Made hammer = arm.Done("hammer");
            for (int i = 0; i < bays; i++)
                for (int s = -1; s <= 1; s += 2)
                {
                    float z = (i + (s > 0 ? 0.5f : 0f)) * Span / bays;
                    Item it = Stand(frames, new Vector3(0f, 0f, z), s > 0 ? 0f : 180f);
                    int k = (i + (s > 0 ? 0 : 2)) % 4;
                    Raised(low[k], Joint(it.T, new Vector3(27f, 3.4f - (12.4f - k) * 1.18f, 0f)));
                    Raised(high[k], Joint(it.T, new Vector3(27f, 24.4f - (7.4f - 0.6f * k) * 1.18f, 0f)));
                    Transform h = Joint(it.T, new Vector3(18.4f + 0.7f * k, 2f, 3f));
                    Raised(hammer, h);
                    hammers.Add(new Hammer { T = h, Late = (i * 2 + (s > 0 ? 1 : 0)) / 16f });
                }
            for (int s = -1; s <= 1; s += 2)
                Loft("Tower Wall", Span / 8f, 6, r => { float d = r == 0 ? 3f : 0f; return new[] { new Vector2(s * (44f - d), -42f), new Vector2(s * (44f - d), 20f), new Vector2(s * (36f - d), 36f), new Vector2(0f, 44f - d) }; }, new[] { stone, iron }, (r, e) => r == 0 ? 1 : 0, s);
            // Ropes and the weights on them, hung where nothing passes.
            var rope = new Cast();
            for (int k = 0; k < 3; k++) { float x = -4f + 4f * k; rope[black].Beam(new Vector3(x, 42f, 0f), new Vector3(x, 24f + 3f * k, 0f), 0.22f); Wheelwork.Drum(rope[worn], new[] { new Vector2(0f, 0.1f), new Vector2(1.1f, 0f), new Vector2(1.1f, -0.1f), new Vector2(0f, -0.2f) }, 8, new Vector3(x, 24f + 3f * k, 0f)); rope[iron].Lathe(new[] { new Vector2(0.3f, 1f), new Vector2(1.4f, 0.4f), new Vector2(1.4f, -3.4f), new Vector2(0f, -4f) }, 12, new Vector3(x, 23f + 3f * k, 0f), Quaternion.identity); }
            Made weights = rope.Done("weights");
            for (int i = 0; i < 6; i++) Stand(weights, new Vector3(0f, 0f, (i + 0.4f) * Span / 6f));
        }

        void StrikeAir()
        {
            for (int i = 0; i < 16; i++)
                Wisp(true, i, new Vector3((i % 2 * 2 - 1) * 18f, 3.6f, (i / 2 + (i % 2) * 0.5f) * Span / 8f - 10f), default, new Vector2(15f, 15f), 0.26f, t => t.Accent);
            for (int i = 0; i < 10; i++)
                // Day, from louvres a long way up.
                Wisp(true, i, new Vector3((i % 2 * 2 - 1) * 12f, 22f, (i + 0.5f) * Span / 10f), new Vector3(0f, 0f, i % 2 == 0 ? -28f : 28f), new Vector2(6f, 46f), 0.14f, t => Color.Lerp(t.Rock, new Color(0.8f, 0.95f, 0.9f), 0.5f));
            for (int i = 0; i < 12; i++)
                Wisp(false, i, new Vector3(-22f + 44f * Hash(i, 8), -29f, i * Span / 12f), default, new Vector2(36f, 9f), 0.34f, t => t.Fog * 1.3f);
        }

        /// <summary>The Great Bell: the one that has the hour, in a frame of its own, the hammer drawn back beside it and lamplight in its mouth.</summary>
        Transform GreatBell()
        {
            Transform end = Node("The Great Bell", Vector3.zero);
            var sun = new Vector3(-0.75f, 0.35f, -0.5f);
            var back = new Sculpt();
            // Louvres at the far wall with evening behind them.
            for (int i = 0; i < 13; i++) back.Box(new Vector3(0f, -24f + 5f * i, 16f), new Vector3(64f, 1.7f, 3f), Quaternion.Euler(24f, 0f, 0f));
            Relief(end, back.Done("louvres"), tones, new Vector3(0f, 0.6f, -0.5f), 0.36f);
            var sky = new MeshKit[3];
            for (int i = 0; i < 24; i++) for (int j = 0; j < 14; j++) { float x = -36f + 3f * i, y = -30f + 5f * j, u = Mathf.Exp(-(x - 8f) * (x - 8f) / 700f - (y - 10f) * (y - 10f) / 900f); int k = Mathf.Clamp((int)(u * 2.9f), 0, 2); (sky[k] ??= new MeshKit()).Quad(new Vector3(x, y, 20f), new Vector3(x + 3f, y, 20f), new Vector3(x + 3f, y + 5f, 20f), new Vector3(x, y + 5f, 20f), Vector3.back); }
            for (int k = 0; k < 3; k++) if (sky[k] != null) MeshKit.Child(end, "Evening", sky[k].Build("evening"), k == 0 ? tones[2] : k == 1 ? tones[4] : light[0], Vector3.zero, Vector3.zero);
            Sculpt bell = new Sculpt(), trim = new Sculpt();
            Bell(bell, trim, new Vector3(0f, -15f, 0f), 19f, 31f, 60);
            Relief(end, bell.Done("great bell"), tones, sun, 0.06f);
            Relief(end, trim.Done("great bell courses"), tones, sun, -0.08f);
            // Letters round the waist, worn past reading.
            var letters = new Sculpt();
            for (int i = 0; i < 26; i++) { float a = -Mathf.PI + (i + 0.5f) * Mathf.PI / 26f; if (Hash(i, 9) < 0.16f) continue; float r = 19f * 0.575f; Quaternion q = Quaternion.Euler(0f, -a * Mathf.Rad2Deg, 0f); letters.Box(new Vector3(Mathf.Cos(a) * r, 1f, Mathf.Sin(a) * r), new Vector3(0.6f, 1.9f, 0.7f), q); if (i % 2 == 0) letters.Box(new Vector3(Mathf.Cos(a) * r, 1.7f, Mathf.Sin(a) * r), new Vector3(0.6f, 0.4f, 1.4f), q); }
            Relief(end, letters.Done("great bell letters"), new[] { tones[0], tones[1], tones[2] }, sun);
            var frame = new Sculpt();
            for (int s = -1; s <= 1; s += 2)
            {
                frame.Beam(new Vector3(s * 34f, -46f, -2f), new Vector3(s * 20f, 34f, -2f), 4f).Beam(new Vector3(s * 34f, -46f, 8f), new Vector3(s * 20f, 34f, 8f), 4f).Beam(new Vector3(s * 31f, -28f, -2f), new Vector3(s * 23f, 8f, 8f), 1.8f);
                frame.Box(new Vector3(s * 60f, 0f, 14f), new Vector3(52f, 110f, 4f));
            }
            frame.Box(new Vector3(0f, 26f, 2f), new Vector3(50f, 5.4f, 7f)).Box(new Vector3(0f, 34f, 2f), new Vector3(50f, 3f, 12f)).Box(new Vector3(0f, -32f, 6f), new Vector3(90f, 5f, 12f));
            Relief(end, frame.Done("great frame"), tones, sun, 0.24f);
            clapper = Joint(end, new Vector3(30f, 12f, -5f));
            var h = new Sculpt();
            h.Beam(Vector3.zero, new Vector3(-9f, -22f, 0f), 2f).Box(new Vector3(-10f, -24f, 0f), new Vector3(7f, 5.4f, 5f)).Box(new Vector3(1f, 3f, 0f), new Vector3(4.6f, 7f, 4f));
            Relief(clapper, h.Done("great hammer"), tones, sun, 0.1f);
            for (int i = 0; i < 3; i++) Part(end, "Mouth Light", MeshKit.Prism(30, 1f, 0.02f), light[i], new Vector3(0f, -16.4f - 0.1f * i, -1f), new Vector3(78f, 0f, 0f), new Vector3(14f - 4f * i, 14f - 4f * i, 1f));
            glows.Add(Flare(end, new Vector3(0f, -19f, -12f), new Vector3(52f, 26f, 1f)));
            return end;
        }

        // ---------------------------------------------------------------- the hours

        /// <summary>
        /// A tablet of the record, its face to the lane along -x: a slab in a frame, scored in rows of twelve, eleven strokes and one long,
        /// with the count of the day over them. The last few cut still hold some light.
        /// </summary>
        Made Tablet(int seed, float wide, float tall)
        {
            var c = new Cast();
            c[stone].Box(new Vector3(1.4f, tall * 0.5f, 0f), new Vector3(2.8f, tall, wide));
            c[iron].Box(new Vector3(0.9f, 0.7f, 0f), new Vector3(3.4f, 1.4f, wide + 0.6f)).Box(new Vector3(1f, tall + 0.5f, 0f), new Vector3(3.6f, 1.2f, wide + 0.9f));
            int rows = Mathf.FloorToInt((tall - 6f) / 2.6f);
            float step = (wide - 2.6f) / 12f;
            for (int j = 0; j < rows; j++)
            {
                float y = 3f + j * 2.6f;
                for (int k = 0; k < 12; k++)
                {
                    // A few rows were never finished: whoever's hour it was.
                    if (Hash(j, seed + 20) < 0.14f && k > 3 + (int)(8f * Hash(j, seed + 21))) break;
                    bool struck = k == 11, live = Hash(j * 12 + k, seed + 22) > 0.965f || (j == rows - 1 && seed % 3 == 0 && k < 5);
                    c[live ? pane : cut].Box(new Vector3(-0.02f, y + (struck ? 0.1f : 0f), -wide * 0.5f + 1.3f + (k + 0.5f) * step), new Vector3(0.12f, struck ? 2.1f : 1.5f, struck ? step * 0.42f : step * 0.26f));
                }
            }
            for (int k = 0; k < 5; k++) if (Hash(k, seed + 23) > 0.3f) c[cut].Box(new Vector3(-0.02f, tall - 1.8f, -wide * 0.22f + k * wide * 0.11f), new Vector3(0.12f, 0.9f, wide * 0.06f));
            return c.Done("tablet");
        }

        void Hours()
        {
            Made[] kinds = { Tablet(0, 15f, 24f), Tablet(1, 15f, 27f), Tablet(2, 15f, 21f), Tablet(3, 15f, 25f), Tablet(4, 15f, 23f) };
            // Three terraces of them on either hand, each set back and higher than the last, all leaning away a little.
            for (int s = -1; s <= 1; s += 2)
                for (int row = 0; row < 3; row++)
                {
                    const int n = 12;
                    for (int i = 0; i < n; i++)
                    {
                        Item it = Stand(new Made { Name = "Tablet" }, new Vector3(0f, 0f, (i + 0.5f * (row % 2)) * Span / n), s > 0 ? 0f : 180f);
                        Transform t = Joint(it.T, new Vector3(20f + 13f * row, -19f + 13f * row + 0.4f * Hash(i, row + 24), 0f));
                        t.localRotation = Quaternion.Euler(0f, 0f, -7f - 2f * row);
                        Raised(kinds[(i * 2 + row * 3 + (s > 0 ? 1 : 0)) % 5], t);
                    }
                }
            // The floor: dished iron with the minute track down it, a lamp to every fifth.
            Loft("Terraces", Span / 24f, 3, r =>
            {
                float d = r == 0 ? 0.35f : 0f;
                return new[] { new Vector2(-62f, 10f), new Vector2(-46f, 6f), new Vector2(-45.6f, -6.4f), new Vector2(-33f, -7f), new Vector2(-32.6f, -19f), new Vector2(-19f, -20f), new Vector2(-9f, -21f - d), new Vector2(-8.6f, -21.8f - d), new Vector2(8.6f, -21.8f - d), new Vector2(9f, -21f - d), new Vector2(19f, -20f), new Vector2(32.6f, -19f), new Vector2(33f, -7f), new Vector2(45.6f, -6.4f), new Vector2(46f, 6f), new Vector2(62f, 10f) };
            }, new[] { iron, worn, stone }, (r, e) => e == 7 ? 0 : e == 6 || e == 8 ? 1 : 2, 1f);
            const float period = Span / 12f;
            Transform track = Node("Minutes", Vector3.zero);
            var c = new Cast();
            for (int k = 0; k < 5; k++)
                for (int s = -1; s <= 1; s += 2)
                {
                    c[k == 0 ? worn : black].Box(new Vector3(s * 5.4f, -21.6f, (k + 0.5f) * period / 5f), new Vector3(k == 0 ? 5f : 3f, 0.4f, k == 0 ? 1f : 0.5f));
                    if (k == 0) c[lamp].Box(new Vector3(s * 9.8f, -20.8f, period * 0.1f), new Vector3(0.4f, 0.3f, 1f));
                }
            Raised(c.Done("minutes"), track);
            Strew(track, period);
            Loft("Vault", Span / 6f, 6, r => { float d = r == 0 ? 3f : 0f; var p = new Vector2[17]; for (int i = 0; i < 17; i++) { float a = Mathf.PI * i / 16f; p[i] = new Vector2(Mathf.Cos(a) * (66f - d), 8f + Mathf.Sin(a) * (44f - d)); } return p; }, new[] { stone, iron }, (r, e) => r == 0 || r == 5 ? 1 : 0, 1f);
        }

        void HoursAir()
        {
            for (int i = 0; i < 14; i++)
                Wisp(true, i, new Vector3((i % 2 * 2 - 1) * 14f, 20f, (i + 0.5f) * Span / 14f), new Vector3(0f, 0f, i % 2 == 0 ? -36f : 36f), new Vector2(8f, 50f), 0.13f, t => t.Accent);
            for (int i = 0; i < 14; i++)
                Wisp(false, i, new Vector3(-24f + 48f * Hash(i, 26), -17f, i * Span / 14f), default, new Vector2(30f, 5f), 0.2f, t => t.Fog * 1.4f);
        }

        /// <summary>The Dial: twelve blocks round a sunk dark face, both hands crossing it, and daylight behind its edge only.</summary>
        Transform Dial()
        {
            Transform end = Node("The Dial", Vector3.zero);
            var sun = new Vector3(-0.45f, 0.75f, -0.45f);
            for (int i = 0; i < 3; i++) MeshKit.Child(end, "Edge", MeshKit.Arc(28f, 38f - 2.4f * i, 0f, Tunnel.TwoPi, 72, 0.1f), i == 0 ? tones[4] : light[i - 1], new Vector3(0f, 0f, 8f - 0.3f * i), Vector3.zero);
            var face = new Sculpt();
            Wheelwork.Drum(face, new[] { new Vector2(0f, 2f), new Vector2(14f, 2f), new Vector2(15f, 5f), new Vector2(17f, 5.6f), new Vector2(25.6f, 6.4f), new Vector2(26.4f, 8.4f), new Vector2(31f, 9f), new Vector2(32.6f, 5f) }, 72, Vector3.zero);
            Relief(end, Facing(face.Done("dial")), tones, sun, 0.36f);
            var marks = new Sculpt();
            for (int k = 0; k < 60; k++)
            {
                Quaternion q = Quaternion.Euler(0f, 0f, 6f * k);
                if (k % 5 == 0) marks.Box(q * new Vector3(21.2f, 0f, 0f) + Vector3.back * 0.4f, new Vector3(7f, k % 15 == 0 ? 2.8f : 1.7f, 2.4f), q);
                else marks.Box(q * new Vector3(28.6f, 0f, 0f) + Vector3.back * 2.8f, new Vector3(2.2f, 0.5f, 0.6f), q);
            }
            Relief(end, marks.Done("dial marks"), tones, sun, -0.02f);
            Transform Pointer(float length, float wide, float z)
            {
                Transform t = Joint(end, new Vector3(0f, 0f, z));
                var s = new Sculpt();
                for (int e = -1; e <= 1; e += 2)
                    s.Face(new Vector3(0f, -length * 0.26f, -0.8f), new Vector3(e * wide, 0f, 0f), new Vector3(e * wide * 0.7f, length * 0.7f, 0f), new Vector3(0f, length, -0.3f), new Vector3(e * 0.7f, 0f, -1f)).Face(new Vector3(0f, -length * 0.26f, -0.8f), new Vector3(0f, length, -0.3f), new Vector3(0f, length * 0.4f, -1f), new Vector3(0f, 0f, -1.2f), Vector3.back);
                s.Box(new Vector3(0f, -length * 0.32f, 0f), new Vector3(wide * 2.6f, length * 0.12f, 1.6f));
                Wheelwork.Turned(s, 26, Vector3.zero, wide * 1.9f, 1.4f, 0.3f);
                Relief(t, s.Done("hand"), tones, new Vector3(0f, 0f, -1f), 0.14f);
                return t;
            }
            hour = Pointer(16f, 1.9f, -3f);
            minute = Pointer(25f, 1.3f, -5.4f);
            var wall = new Sculpt();
            for (int s = -1; s <= 1; s += 2) wall.Box(new Vector3(s * 58f, 0f, 4f), new Vector3(38f, 110f, 6f)).Box(new Vector3(s * 41f, 0f, 0f), new Vector3(4f, 110f, 5f)).Box(new Vector3(0f, s * 52f, 4f), new Vector3(90f, 28f, 6f));
            Relief(end, wall.Done("dial wall"), tones, sun, 0.4f);
            glows.Add(Flare(end, new Vector3(0f, 0f, -8f), new Vector3(96f, 96f, 1f)));
            return end;
        }

        /// <summary>A turned shape made looking along +z, set to look back down the lane instead.</summary>
        static Mesh Facing(Mesh m)
        {
            Vector3[] v = m.vertices, n = m.normals;
            for (int i = 0; i < v.Length; i++) { v[i] = new Vector3(-v[i].x, v[i].y, 6f - v[i].z); n[i] = new Vector3(-n[i].x, n[i].y, -n[i].z); }
            m.vertices = v; m.normals = n;
            m.RecalculateBounds();
            return m;
        }

        // ---------------------------------------------------------------- the way between

        /// <summary>Through the middle of a ring gear, teeth inward all round the hole, set in an iron bulkhead with the pinion that turns it.</summary>
        void RingGear()
        {
            Transform g = Node("Ring Gear", Vector3.zero);
            var mats = new[] { iron, black, worn };
            Mesh[] made = Bore((a, u) => 17.4f, a => 95f, -4f, 4f, 60, 0f, mats.Length, (a, r, face) => face == 0 ? 2 : r < 21f ? 2 : 0);
            for (int i = 0; i < made.Length; i++) if (made[i] != null) MeshKit.Child(g, "Bulkhead", made[i], mats[i], Vector3.zero, Vector3.zero);
            var c = new Cast();
            const int teeth = 40;
            for (int k = 0; k < teeth; k++)
            {
                Quaternion q = Quaternion.Euler(0f, 0f, 360f * k / teeth);
                Vector3 P(float r, float s, float z) => q * new Vector3(r, s, z);
                for (int s = -1; s <= 1; s += 2)
                {
                    c[worn].Face(P(17.6f, -0.86f, s * 2.6f), P(17.6f, 0.86f, s * 2.6f), P(14.8f, 0.36f, s * 2.6f), P(14.8f, -0.36f, s * 2.6f), Vector3.forward * s);
                    c[worn].Face(P(17.6f, s * 0.86f, -2.6f), P(17.6f, s * 0.86f, 2.6f), P(14.8f, s * 0.36f, 2.6f), P(14.8f, s * 0.36f, -2.6f), q * Vector3.up * s);
                    if (k % 2 == 0) c[black].Box(P(19.4f, 0f, s * 4.2f), new Vector3(0.9f, 0.9f, 0.7f), q);
                }
                c[worn].Face(P(14.8f, -0.36f, -2.6f), P(14.8f, 0.36f, -2.6f), P(14.8f, 0.36f, 2.6f), P(14.8f, -0.36f, 2.6f), q * Vector3.left);
            }
            for (int s = -1; s <= 1; s += 2)
            {
                Quaternion q = Quaternion.Euler(s * 90f, 0f, 0f);
                c[iron].Lathe(new[] { new Vector2(21f, 0f), new Vector2(21f, 1.6f), new Vector2(23.4f, 1.6f), new Vector2(23.8f, 0f) }, 48, new Vector3(0f, 0f, s * 4f), q);
                for (int e = -1; e <= 1; e += 2)
                {
                    Wheelwork.Turned(c[iron], 26, new Vector3(e * 30f, 13f, s * 5f), 5.6f, 1.6f, 0.2f);
                    Wheelwork.Turned(c[worn], 20, new Vector3(e * 30f, 13f, s * 7f), 2.4f, 1.4f, 0.3f);
                    c[iron].Box(new Vector3(e * 30f, -12f, s * 5f), new Vector3(3f, 44f, 2.4f)).Box(new Vector3(e * 40f, 0f, s * 5f), new Vector3(3f, 90f, 2.4f));
                    c[lamp].Box(new Vector3(e * 26f, -3f, s * 4.6f), new Vector3(0.6f, 4f, 0.5f));
                }
                for (int k = 0; k < 3; k++) c[iron].Box(new Vector3(0f, 27f + 6f * k, s * 5f), new Vector3(110f, 1f, 2f)).Box(new Vector3(0f, -27f - 6f * k, s * 5f), new Vector3(110f, 1f, 2f));
            }
            Raised(c.Done("ring gear"), g);
            Portal(g);
        }
    }
}
