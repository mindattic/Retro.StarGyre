using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Where the machine builds its own parts (RSG-T254, stage 79): swept clean, all of it in order, and nobody in it, ever. On the
    /// Line the arms stand folded over an empty track and the lamps come on row by row ahead of you, up to a hull half made in its
    /// cradle. In the Turning Shop shafts as thick as a ship lie in their lathes and go slowly round. The Store is what has been
    /// finished and never sent for: rings, fans and frames hung nose to tail, to a pair of doors a little way open.
    /// </summary>
    public sealed class AssemblyHall : Parted
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() => Biomes.Add<AssemblyHall>(Scenery.AssemblyHall, new Biome
        {
            FogStart = 36f, FogEnd = 166f, Natural = Kin.Plate, Beams = Kin.Truss, Room = 12f,
            Round = new Surrounds.Place { Banks = 6, Thick = 0.08f, Size = 24f, From = 230f, To = 310f }
        });

        const float Floor = -18.5f, Roof = 27f;
        const int Bays = 11;
        const float Long = Span / Bays;

        protected override int PartOf(int stage) => 0;
        protected override Variant[] Variants() => new[]
        {
            new Variant { Name = "The Line", Rows = Line, Air = LineAir, Landmark = HalfHull, Moves = Waking, Closed = true },
            new Variant { Name = "The Turning Shop", Rows = Shop, Air = ShopAir, Landmark = FacePlate, Moves = Turning, Closed = true, Gate = Shutter },
            new Variant { Name = "The Store", Rows = Store, Air = StoreAir, Landmark = Doors, Moves = Waiting, Closed = true, Gate = Shutter }
        };

        Material floor, wall, frame, enamel, bright, dark, mark, glass, finished;
        readonly Material[] row = new Material[Bays];
        Material[] tones, light;

        protected override void Mix()
        {
            floor = Solid(t => Color.Lerp(t.Rock, t.Fog, 0.35f) * 0.4f, 0.05f);
            floor.SetFloat("_Smoothness", 0.88f);
            ShipMirror.Sheen(floor, 0.45f);
            wall = Solid(t => Color.Lerp(t.Rock, t.Fog, 0.45f) * 0.4f, 0.06f, Surface.Plate, 22f);
            frame = Solid(t => Color.Lerp(t.Rock, new Color(0.3f, 0.33f, 0.36f), 0.5f) * 0.46f, 0.06f);
            // The colour everything that moves here is painted.
            enamel = Solid(t => Color.Lerp(t.Rock, new Color(0.75f, 0.42f, 0.08f), 0.65f) * 0.6f, 0.08f);
            enamel.SetFloat("_Smoothness", 0.6f);
            bright = Solid(t => Color.Lerp(t.Rock, new Color(0.62f, 0.66f, 0.7f), 0.75f) * 0.56f, 0.08f);
            bright.SetFloat("_Smoothness", 0.9f);
            dark = Solid(t => Color.Lerp(t.Rock, t.Fog, 0.8f) * 0.26f, 0.05f);
            mark = Solid(t => Color.Lerp(t.Rock, t.Accent, 0.6f) * 0.62f, 0.14f);
            finished = Solid(t => Color.Lerp(t.Rock, Color.white, 0.35f) * 0.48f, 0.07f, Surface.Plate, 13f);
            glass = Shine(t => t.Accent * 0.9f);
            for (int i = 0; i < Bays; i++) row[i] = Shine(t => t.Accent);
            tones = Tones(9, (t, u) => Color.Lerp(Color.Lerp(t.Background, t.Fog, 0.5f), Color.Lerp(t.Rock, t.Accent, 0.35f), u * (0.35f + 0.6f * u)));
            light = Tones(4, (t, u) => Color.Lerp(Color.Lerp(t.Fog, t.Accent, 0.5f), Color.Lerp(t.Accent, Color.white, 0.5f) * 1.25f, u));
        }

        // ---------------------------------------------------------------- the hall

        readonly List<Item> strips = new List<Item>();
        readonly List<MeshRenderer> tubes = new List<MeshRenderer>(), washes = new List<MeshRenderer>();

        /// <summary>The building: portal frames, a sheeted roof, a floor you could eat off, and a row of lamps across each bay.</summary>
        void Building(float wide)
        {
            Loft("Shop Floor", Span / 4f, 2, r => new[] { new Vector2(-wide, Floor), new Vector2(-15.6f, Floor), new Vector2(-15.5f, Floor - 0.5f), new Vector2(15.5f, Floor - 0.5f), new Vector2(15.6f, Floor), new Vector2(wide, Floor) }, new[] { floor, dark }, (r, e) => e == 1 || e == 3 ? 1 : 0, 1f);
            Loft("Sheeting", Long, 4, r => new[] { new Vector2(wide, Floor), new Vector2(wide, Roof - 5f), new Vector2(wide - 7f, Roof + 1f), new Vector2(0f, Roof + 6f), new Vector2(7f - wide, Roof + 1f), new Vector2(-wide, Roof - 5f), new Vector2(-wide, Floor) }, new[] { wall, dark }, (r, e) => e == 2 || e == 3 ? 1 : 0, 1f);
            var c = new Cast();
            for (int s = -1; s <= 1; s += 2)
            {
                float x = s * (wide - 1f);
                c[frame].Box(new Vector3(x, (Floor + Roof) * 0.5f - 3f, 0f), new Vector3(0.36f, Roof - Floor - 6f, 1.8f)).Box(new Vector3(x - 0.8f * s, (Floor + Roof) * 0.5f - 3f, 0.8f), new Vector3(1.6f, Roof - Floor - 6f, 0.24f)).Box(new Vector3(x - 0.8f * s, (Floor + Roof) * 0.5f - 3f, -0.8f), new Vector3(1.6f, Roof - Floor - 6f, 0.24f));
                c[frame].Beam(new Vector3(x, Roof - 5f, 0f), new Vector3(s * (wide - 8f), Roof + 0.4f, 0f), 1.4f);
                // The roof truss: top and bottom chords and the web between.
                c[frame].Beam(new Vector3(s * (wide - 8f), Roof, 0f), new Vector3(0f, Roof, 0f), 0.7f).Beam(new Vector3(s * (wide - 8f), Roof + 0.4f, 0f), new Vector3(0f, Roof + 5f, 0f), 0.7f);
                for (int k = 0; k < 6; k++) { float a = s * (wide - 8f) * k / 6f, b = s * (wide - 8f) * (k + 0.5f) / 6f; c[frame].Beam(new Vector3(a, Roof, 0f), new Vector3(b, Roof + 5f - 4.6f * (k + 0.5f) / 6f, 0f), 0.34f).Beam(new Vector3(b, Roof + 5f - 4.6f * (k + 0.5f) / 6f, 0f), new Vector3(s * (wide - 8f) * (k + 1f) / 6f, Roof, 0f), 0.34f); }
                // Crane rail on brackets, all the way.
                c[enamel].Box(new Vector3(s * (wide - 3.4f), Roof - 8f, Long * 0.5f), new Vector3(0.9f, 1.4f, Long));
                c[frame].Beam(new Vector3(x, Roof - 11f, 0f), new Vector3(s * (wide - 3.4f), Roof - 8.8f, 0f), 0.6f);
            }
            Made portal = c.Done("portal frame");
            Material halo = Look.Halo(Color.white, 1f);
            Mesh tube = new Sculpt().Box(new Vector3(0f, Roof - 1f, 0f), new Vector3(34f, 0.24f, 0.7f)).Done("lamp row");
            Mesh hood = new Sculpt().Box(new Vector3(0f, Roof - 0.6f, 0f), new Vector3(35f, 0.6f, 1.5f)).Done("lamp hood");
            for (int i = 0; i < Bays; i++)
            {
                Stand(portal, new Vector3(0f, 0f, i * Long));
                Transform t = Node("Lamp Row", Vector3.zero);
                Part(t, "Hood", hood, frame, Vector3.zero, Vector3.zero, Vector3.one);
                tubes.Add(Part(t, "Tube", tube, row[i], Vector3.zero, Vector3.zero, Vector3.one).GetComponent<MeshRenderer>());
                washes.Add(Part(t, "Wash", Look.HaloCard, halo, new Vector3(0f, 8f, 0f), Vector3.zero, new Vector3(74f, 60f, 1f)).GetComponent<MeshRenderer>());
                strips.Add(Aim(Stream(t, new Vector3(0f, 0f, Back + (i + 0.5f) * Long))));
            }
        }

        /// <summary>The lamps of a part, which are made Bays to a part in order. on(z) is how far lit a row is, by how far ahead of you it stands.</summary>
        void Rows(int part, System.Func<float, float> on)
        {
            Color c = Color.Lerp(Shown.Accent, Color.white, 0.35f);
            for (int i = part * Bays; i < (part + 1) * Bays; i++)
            {
                if (!strips[i].T.gameObject.activeSelf) continue;
                float z = strips[i].Pos.z, k = on(z);
                Look.Fade(tubes[i], Color.Lerp(Shown.Fog * 0.7f, c * 1.5f, k), Color.black, 0.999f);
                Color wash = c * (0.1f * k * Seen(z));
                wash.a = 1f;
                Look.Fade(washes[i], wash, Color.black, 0.999f);
            }
        }

        // ---------------------------------------------------------------- the line

        /// <summary>A length of the track: two rails, the pallet chain between them, and lines painted where nobody must stand.</summary>
        void Track()
        {
            const float period = Span / 40f;
            Transform one = Node("Track", Vector3.zero);
            for (int s = -1; s <= 1; s += 2)
            {
                Block(one, bright, new Vector3(s * 7f, Floor - 0.1f, period * 0.5f), new Vector3(0.7f, 0.8f, period + 0.02f));
                Block(one, frame, new Vector3(s * 7f, Floor - 0.42f, period * 0.5f), new Vector3(2f, 0.2f, 1f));
                Block(one, mark, new Vector3(s * 16.6f, Floor + 0.03f, period * 0.5f), new Vector3(0.4f, 0.06f, period * 0.62f));
            }
            Block(one, frame, new Vector3(0f, Floor - 0.36f, period * 0.5f), new Vector3(1.6f, 0.3f, period * 0.7f));
            Block(one, bright, new Vector3(0f, Floor - 0.14f, period * 0.5f), new Vector3(0.5f, 0.24f, period * 0.5f));
            Strew(one, period);
        }

        sealed class Reach { public Transform Turn, Upper, Fore, Hand; public float Seed, Side; }
        readonly List<Reach> arms = new List<Reach>();

        /// <summary>
        /// A working arm on its pedestal, folded: turntable, shoulder, upper arm with its counterweight, fore arm, wrist and gripper,
        /// each on its own joint. It keeps its reach outside the lane whatever it does.
        /// </summary>
        void Arm(Vector3 at, float side, float seed, Made[] kit)
        {
            Item it = Stand(kit[0], at, side > 0f ? 0f : 180f);
            var a = new Reach { Seed = seed, Side = side };
            a.Turn = Joint(it.T, new Vector3(0f, Floor + 3f, 0f)); Raised(kit[1], a.Turn);
            a.Upper = Joint(a.Turn, new Vector3(0f, 2.6f, 0f)); Raised(kit[2], a.Upper);
            a.Fore = Joint(a.Upper, new Vector3(0f, 8.4f, 0f)); Raised(kit[3], a.Fore);
            a.Hand = Joint(a.Fore, new Vector3(0f, 6.8f, 0f)); Raised(kit[4], a.Hand);
            arms.Add(a);
        }

        Made[] ArmKit()
        {
            var foot = new Cast();
            foot[frame].Box(new Vector3(0f, Floor + 0.4f, 0f), new Vector3(5f, 0.8f, 5f)).Lathe(new[] { new Vector2(2.2f, Floor + 0.8f), new Vector2(1.8f, Floor + 1.2f), new Vector2(1.8f, Floor + 2.6f), new Vector2(2.3f, Floor + 3f), new Vector2(0f, Floor + 3f) }, 18, Vector3.zero, Quaternion.identity);
            for (int k = 0; k < 4; k++) foot[bright].Box(new Vector3((k % 2 * 2 - 1) * 2f, Floor + 0.9f, (k / 2 * 2 - 1) * 2f), Vector3.one * 0.4f);
            foot[mark].Box(new Vector3(-2.52f, Floor + 0.4f, 0f), new Vector3(0.06f, 0.4f, 4f));
            var turn = new Cast();
            turn[enamel].Lathe(new[] { new Vector2(2.2f, 0f), new Vector2(2.2f, 0.7f), new Vector2(1.7f, 1f), new Vector2(0f, 1f) }, 18, Vector3.zero, Quaternion.identity);
            for (int s = -1; s <= 1; s += 2) turn[enamel].Box(new Vector3(0f, 1.8f, s * 1.3f), new Vector3(2.2f, 2.6f, 0.5f)).Tube(new[] { new Vector3(0f, 2.6f, s * 1.1f), new Vector3(0f, 2.6f, s * 1.9f) }, new[] { 1.1f, 1.1f }, 14);
            var upper = new Cast();
            upper[enamel].Box(new Vector3(0f, 4f, 0.75f), new Vector3(1.5f, 8f, 0.4f)).Box(new Vector3(0f, 4f, -0.75f), new Vector3(1.5f, 8f, 0.4f)).Box(new Vector3(0f, 3.4f, 0f), new Vector3(1f, 1f, 1.4f)).Box(new Vector3(0f, 6f, 0f), new Vector3(1f, 0.8f, 1.4f));
            upper[frame].Box(new Vector3(0.4f, -1.9f, 0f), new Vector3(2.4f, 1.9f, 1.8f)).Tube(new[] { new Vector3(-1f, 0.6f, 0f), new Vector3(-0.9f, 4.4f, 0f) }, new[] { 0.36f, 0.36f }, 8);
            upper[bright].Tube(new[] { new Vector3(-0.9f, 4.4f, 0f), new Vector3(-0.6f, 7f, 0f) }, new[] { 0.2f, 0.2f }, 8).Tube(new[] { new Vector3(0f, 8.4f, -1.3f), new Vector3(0f, 8.4f, 1.3f) }, new[] { 0.95f, 0.95f }, 14);
            var fore = new Cast();
            fore[enamel].Box(new Vector3(0f, 0.2f, 0f), new Vector3(1.7f, 2.4f, 1f)).Tube(new[] { new Vector3(0f, 1.2f, 0f), new Vector3(0f, 6f, 0f) }, new[] { 0.72f, 0.46f }, 10);
            fore[frame].Box(new Vector3(0.7f, -0.8f, 0f), new Vector3(1f, 1.6f, 1.3f)).Tube(new[] { new Vector3(0.7f, 1f, 0.5f), new Vector3(0.9f, 3f, 0.6f), new Vector3(0.4f, 6f, 0.3f) }, new[] { 0.13f, 0.13f, 0.13f }, 6);
            fore[bright].Lathe(new[] { new Vector2(0.5f, 5.8f), new Vector2(0.7f, 6f), new Vector2(0.7f, 6.5f), new Vector2(0f, 6.8f) }, 12, Vector3.zero, Quaternion.identity);
            var hand = new Cast();
            hand[frame].Box(new Vector3(0f, 0.3f, 0f), new Vector3(0.9f, 0.6f, 2.2f));
            for (int s = -1; s <= 1; s += 2) hand[bright].Box(new Vector3(0f, 1.2f, s * 0.8f), new Vector3(0.6f, 1.4f, 0.26f)).Box(new Vector3(0f, 1.9f, s * 0.6f), new Vector3(0.6f, 0.24f, 0.5f));
            hand[glass].Box(new Vector3(-0.5f, 0.3f, 0f), new Vector3(0.06f, 0.16f, 0.6f));
            return new[] { foot.Done("arm foot"), turn.Done("arm turntable"), upper.Done("upper arm"), fore.Done("fore arm"), hand.Done("arm hand") };
        }

        async void Line()
        {
            Building(38f);
            Track();
            Made[] kit = ArmKit();
            await Slices.Breath;
            for (int i = 0; i < 9; i++) for (int s = -1; s <= 1; s += 2) Arm(new Vector3(s * 23f, 0f, (i + (s > 0 ? 0.25f : 0.75f)) * Span / 9f), s, Hash(i, s + 10), kit);
            // The jigs a hull is held in: horseshoe frames standing open, with their clamps drawn back.
            var jig = new Cast();
            const int n = 18;
            await Slices.Breath;
            for (int s = 0; s < 2; s++)
                for (int k = 0; k < n; k++)
                {
                    float a = Mathf.Lerp(-0.62f, Mathf.PI + 0.62f, k / (float)n), b = Mathf.Lerp(-0.62f, Mathf.PI + 0.62f, (k + 1f) / n), r = s == 0 ? 17f : 19.4f;
                    Vector3 P(float t) => new Vector3(Mathf.Cos(t) * r, Mathf.Sin(t) * r - 1f, 0f);
                    jig[s == 0 ? bright : enamel].Beam(P(a), P(b), s == 0 ? 0.8f : 1.2f);
                    if (s == 0 && k % 2 == 0) jig[frame].Beam(P(a), P(a) * 1.14f, 0.5f);
                    if (s == 0 && k % 3 == 1) jig[frame].Box(P(a) * 1.02f, new Vector3(1.4f, 1.8f, 2.2f), Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg));
                }
            await Slices.Breath;
            for (int s = -1; s <= 1; s += 2) jig[frame].Box(new Vector3(s * 16.6f, Floor + 1.4f, 0f), new Vector3(6f, 2.8f, 4f)).Box(new Vector3(s * 16.6f, Floor + 3.2f, 0f), new Vector3(4f, 1f, 3f));
            await Slices.Breath;
            Made horseshoe = jig.Done("jig");
            await Slices.Breath;
            for (int i = 0; i < 5; i++) Stand(horseshoe, new Vector3(0f, 0f, (i + 0.5f) * Span / 5f));
            // Benches of parts along the walls, each thing in its own place.
            var bench = new Cast();
            bench[frame].Box(new Vector3(33f, Floor + 2.4f, 0f), new Vector3(4.6f, 0.4f, 15f)).Box(new Vector3(35f, Floor + 5.6f, 0f), new Vector3(0.4f, 6.4f, 15f));
            await Slices.Breath;
            for (int k = 0; k < 5; k++) bench[frame].Box(new Vector3(33f, Floor + 1.1f, -7f + 3.5f * k), new Vector3(4f, 2.2f, 0.3f));
            await Slices.Breath;
            for (int k = 0; k < 7; k++) { bench[bright].Lathe(new[] { new Vector2(0f, 0f), new Vector2(0.8f, 0f), new Vector2(0.8f, 0.8f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1.8f), new Vector2(0f, 1.9f) }, 12, new Vector3(32.6f, Floor + 2.6f, -6.4f + 2.1f * k), Quaternion.identity); bench[mark].Box(new Vector3(34.7f, Floor + 7f, -6.4f + 2.1f * k), new Vector3(0.1f, 0.6f, 1.4f)); }
            await Slices.Breath;
            Made parts = bench.Done("bench");
            await Slices.Breath;
            for (int i = 0; i < Bays; i++) for (int s = -1; s <= 1; s += 2) Stand(parts, new Vector3(0f, 0f, (i + 0.5f) * Long), s > 0 ? 0f : 180f);
        }

        void LineAir()
        {
            // Their light again in the floor.
            for (int i = 0; i < 14; i++)
                Wisp(true, i, new Vector3(0f, Floor + 0.2f, i * Span / 14f), new Vector3(90f, 0f, 0f), new Vector2(38f, 10f), 0.1f, t => t.Accent);
        }

        void Waking(float dt, float speed)
        {
            // Out of the dark the rows strike one after another, away from you, and after a while begin again.
            float front = -20f + Mathf.Repeat(Clock, 11f) * 24f;
            Rows(0, z =>
            {
                float late = (front - z) / 24f;
                if (late < 0f) return 0.06f;
                return late < 0.4f ? (Mathf.Repeat(late * 14f, 1f) < 0.55f ? 0.9f : 0.2f) : 1f - 0.94f * Ease(9f, 10.4f, Clock % 11f);
            });
            foreach (Reach a in arms) Pose(a, true);
            Lit(work, Shown.Accent, 0.24f);
        }

        void Pose(Reach a, bool busy)
        {
            // Folded back, over to the bench, down, and home: each joint sets off a little after the one before it.
            float t = busy ? Mathf.Repeat(Clock / 9f + a.Seed, 1f) : 0f;
            float Go(float from, float to, float home, float lag) => Ease(from + lag, to + lag, t) * (1f - Ease(home + lag, home + 0.16f + lag, t));
            float over = Go(0.1f, 0.24f, 0.62f, 0f), down = Go(0.2f, 0.34f, 0.56f, 0.02f), grip = Go(0.36f, 0.4f, 0.5f, 0f);
            a.Turn.localRotation = Quaternion.Euler(0f, 64f * over * (a.Seed > 0.5f ? 1f : -1f), 0f);
            a.Upper.localRotation = Quaternion.Euler(0f, 0f, -16f - 24f * down);
            a.Fore.localRotation = Quaternion.Euler(0f, 0f, -118f + 40f * down);
            a.Hand.localRotation = Quaternion.Euler(70f * grip, 0f, -44f + 14f * down);
        }

        MeshRenderer work;

        /// <summary>The Half Hull: a ship on the line with her keel laid and her frames up, plated as far as the shoulders and no farther.</summary>
        Transform HalfHull()
        {
            Transform end = Node("The Half Hull", Vector3.zero);
            var sun = new Vector3(-0.35f, 0.85f, -0.4f);
            var bones = new Sculpt();
            var skin = new Sculpt();
            Quaternion q = Quaternion.Euler(7f, 32f, 0f);
            var at = new Vector3(0f, -4f, 4f);
            const int frames = 17, around = 18;
            Vector3 P(int i, int k, float f = 1f)
            {
                float u = i / (frames - 1f), a = -Mathf.PI * 0.5f + k * Tunnel.TwoPi / around, fat = Mathf.Pow(Mathf.Sin(Mathf.PI * Mathf.Clamp01(0.06f + 0.8f * u)), 0.6f);
                return at + q * new Vector3(Mathf.Cos(a) * 9.4f * fat * f, Mathf.Sin(a) * 7f * fat * f * (Mathf.Sin(a) > 0f ? 0.8f : 1f), -30f + 58f * u);
            }
            for (int i = 0; i < frames; i++)
            {
                for (int k = 0; k < around; k++)
                {
                    bones.Beam(P(i, k), P(i, k + 1), 0.62f);
                    if (k % 3 == 0 && i + 1 < frames) bones.Beam(P(i, k), P(i + 1, k), 0.44f);
                    // Plated from the stem back, the last strakes ragged where the work stopped; never finished along the top.
                    float done = 7.4f - 3.6f * Hash(k / 2, 20) - (k > 6 && k < 12 ? 2f : 0f);
                    if (i + 1 >= frames || i > done) continue;
                    Vector3 o = P(i, k) + P(i + 1, k + 1) - 2f * (at + q * new Vector3(0f, 0f, -30f + 58f * (i + 0.5f) / (frames - 1f)));
                    skin.Face(P(i, k, 1.06f), P(i, k + 1, 1.06f), P(i + 1, k + 1, 1.06f), P(i + 1, k, 1.06f), o);
                    if (k % 2 == 0) skin.Beam(P(i, k, 1.07f), P(i + 1, k, 1.07f), 0.22f);
                }
                if (i % 2 == 0) bones.Beam(P(i, 5), P(i, 13), 0.4f).Beam(P(i, 0), P(i, 9), 0.4f);
            }
            bones.Beam(P(0, 0), P(frames - 1, 0), 1.7f);
            Relief(end, bones.Done("hull frames"), tones, sun, 0.14f);
            Relief(end, skin.Done("hull plating"), tones, sun, -0.06f);
            // The cradle, the staging round her, and two arms of the hall's own standing over the break.
            var iron = new Sculpt();
            for (int i = 1; i < 6; i++) { Vector3 keel = P(i * 3 - 1, 0); iron.Box(new Vector3(keel.x, (keel.y + Floor - 5f) * 0.5f, keel.z), new Vector3(4.4f, keel.y - Floor + 5f, 2.4f), q).Beam(new Vector3(keel.x - 7f, Floor - 5f, keel.z), P(i * 3 - 1, 16), 0.8f).Beam(new Vector3(keel.x + 7f, Floor - 5f, keel.z), P(i * 3 - 1, 2), 0.8f); }
            for (int s = -1; s <= 1; s += 2)
            {
                Lattice(iron, iron, new Vector3(s * 27f, Floor - 5f, -2f), new Vector3(s * 27f, 28f, -2f), 4.4f, 4f, 4, 9, 0.6f);
                for (int k = 0; k < 4; k++) iron.Box(new Vector3(s * 24f, Floor + 3f + 9f * k, -2f), new Vector3(10f, 0.5f, 5f));
                iron.Beam(new Vector3(s * 24f, 22f, -2f), new Vector3(s * 11f, 16f, -5f), 1.4f).Beam(new Vector3(s * 11f, 16f, -5f), new Vector3(s * 7f, 7f, -7f), 1f).Lump(new Vector3(s * 11f, 16f, -5f), Vector3.one * 1.5f, Quaternion.identity, 0f, 10, 6);
                iron.Box(new Vector3(s * 60f, 4f, 26f), new Vector3(44f, 60f, 2f));
            }
            iron.Box(new Vector3(0f, 29f, -2f), new Vector3(62f, 3f, 5f)).Box(new Vector3(0f, Floor - 6f, 0f), new Vector3(150f, 2f, 60f));
            Relief(end, iron.Done("cradle and staging"), tones, sun, 0.3f);
            // The far wall, lit from its own lamps, so that every frame stands clear against it.
            var back = new MeshKit[light.Length + 1];
            for (int i = 0; i < 16; i++)
                for (int j = 0; j < 9; j++)
                {
                    float x = -40f + 5f * i, y = Floor - 5f + 6f * j, u = Mathf.Exp(-(x + 2f) * (x + 2f) / 900f - (y - 4f) * (y - 4f) / 460f);
                    int k = Mathf.Clamp((int)(u * 3.2f), 0, 2);
                    (back[k] ??= new MeshKit()).Quad(new Vector3(x, y, 40f), new Vector3(x + 4.8f, y, 40f), new Vector3(x + 4.8f, y + 5.8f, 40f), new Vector3(x, y + 5.8f, 40f), Vector3.back);
                }
            for (int k = 0; k < 3; k++) if (back[k] != null) MeshKit.Child(end, "Far Wall", back[k].Build("far wall"), k == 0 ? tones[3] : light[k - 1], Vector3.zero, Vector3.zero);
            work = Flare(end, new Vector3(0f, 6f, 20f), new Vector3(96f, 60f, 1f));
            return end;
        }

        // ---------------------------------------------------------------- the turning shop

        readonly List<KeyValuePair<Transform, float>> shafts = new List<KeyValuePair<Transform, float>>();

        /// <summary>A shaft between centres, along the lane: journals, flanges, a stretch cut in flats, and one end still rough from the forge.</summary>
        Made Spun(int kind, float half)
        {
            var c = new Cast();
            Quaternion q = Quaternion.Euler(90f, 0f, 0f);
            float[] at = { -1f, -0.86f, -0.84f, -0.5f, -0.48f, -0.4f, -0.38f, 0.06f, 0.1f, 0.5f, 0.52f, 0.62f, 0.64f, 1f }, wide = { 2f, 2f, 3.6f, 3.6f, 4.6f, 4.6f, 3.4f, 3.4f, 4f, 4f, 4.8f, 4.8f, 3f, 3f };
            var line = new List<Vector2>();
            for (int i = 0; i < at.Length; i++) line.Add(new Vector2(wide[i], at[i] * half));
            c[bright].Lathe(line.ToArray(), 28, Vector3.zero, q);
            // Flats, so that you can see it turn.
            for (int k = 0; k < 4 + kind; k++)
            {
                Quaternion z = Quaternion.Euler(0f, 0f, 360f * k / (4 + kind));
                c[finished].Box(z * new Vector3(4.3f, 0f, 0f) + Vector3.forward * half * 0.3f, new Vector3(0.7f, 3.4f, half * 0.34f), z);
                c[frame].Box(z * new Vector3(4.7f, 0f, 0f) - Vector3.forward * half * 0.44f, new Vector3(0.6f, 0.9f, 0.9f), z);
            }
            for (int i = 0; i < 6; i++) c[dark].Lathe(new[] { new Vector2(3.62f, -0.06f), new Vector2(3.68f, 0f), new Vector2(3.62f, 0.06f) }, 28, Vector3.forward * half * (-0.8f + 0.05f * i), q);
            return c.Done("shaft", bright);
        }

        /// <summary>The lathe it lies in, on the right: bed, headstock with its chuck, tailstock, steadies, and the tool on its slide.</summary>
        Made Lathe(float half)
        {
            var c = new Cast();
            const float x = 21.6f, y = -7f;
            c[enamel].Box(new Vector3(x, Floor + 1.8f, 0f), new Vector3(9f, 3.6f, half * 2f)).Box(new Vector3(x - 3f, Floor + 4f, 0f), new Vector3(1f, 0.9f, half * 2f)).Box(new Vector3(x + 3f, Floor + 4f, 0f), new Vector3(1f, 0.9f, half * 2f));
            for (int k = 0; k < 6; k++) c[frame].Box(new Vector3(x - 4.6f, Floor + 1.8f, half * (-0.84f + 0.336f * k)), new Vector3(0.3f, 2.6f, 1.2f));
            c[enamel].Box(new Vector3(x + 0.6f, y - 0.5f, -half + 0.6f), new Vector3(9.4f, 14f, 3f)).Box(new Vector3(x + 1f, y + 7f, -half + 0.6f), new Vector3(6f, 1.4f, 2.4f)).Box(new Vector3(x + 0.8f, y - 3.4f, half - 1f), new Vector3(6f, 9f, 2.4f));
            c[bright].Tube(new[] { new Vector3(x, y, half - 2.8f), new Vector3(x, y, half - 1f) }, new[] { 0.3f, 1.4f }, 12);
            c[frame].Lathe(new[] { new Vector2(0f, 1.4f), new Vector2(5.2f, 1.2f), new Vector2(5.4f, 0f), new Vector2(5.4f, -0.6f) }, 24, new Vector3(x, y, -half + 2.4f), Quaternion.Euler(90f, 0f, 0f));
            // The tool slide, and the bright curl that has been lying under it for longer than there have been people.
            c[frame].Box(new Vector3(x + 5.6f, y - 2f, 1f), new Vector3(3f, 9f, 5f)).Box(new Vector3(x + 5f, y, 1f), new Vector3(2.6f, 1.2f, 1.4f));
            c[mark].Box(new Vector3(x - 4.8f, Floor + 3.3f, 0f), new Vector3(0.1f, 0.36f, half * 1.9f));
            c[glass].Box(new Vector3(x - 1.8f, y + 5.4f, -half - 0.95f), new Vector3(2f, 0.4f, 0.1f));
            var p = new Vector3[40];
            var w = new float[40];
            for (int i = 0; i < 40; i++) { p[i] = new Vector3(x + 1.6f + 0.6f * Mathf.Cos(i * 0.9f), Floor + 4.6f + 0.6f * Mathf.Sin(i * 0.9f), -4f + 0.2f * i); w[i] = i == 0 || i == 39 ? 0f : 0.11f; }
            c[bright].Tube(p, w, 4);
            return c.Done("lathe");
        }

        async void Shop()
        {
            Building(36f);
            Track();
            const int n = 8;
            const float half = Span / n * 0.5f - 2.2f;
            Made bed = Lathe(half);
            Made[] turned = { Spun(0, half - 2.6f), Spun(1, half - 2.6f), Spun(2, half - 2.6f) };
            await Slices.Breath;
            for (int i = 0; i < n; i++)
                for (int s = -1; s <= 1; s += 2)
                {
                    float z = (i + (s > 0 ? 0.5f : 0f)) * Span / n;
                    Stand(bed, new Vector3(0f, 0f, z), s > 0 ? 0f : 180f);
                    Item it = Stand(new Made { Name = "Shaft" }, new Vector3(s * 21.6f, -7f, z));
                    Transform t = Joint(it.T, Vector3.zero);
                    Raised(turned[(i + (s > 0 ? 0 : 1)) % 3], t);
                    shafts.Add(new KeyValuePair<Transform, float>(t, Hash(i, s + 30) < 0.3f ? 0f : s * (22f + 14f * Hash(i, s + 31))));
                }
            // Travelling cranes across the hall, one with a rough shaft in its slings, high above the lane.
            var crane = new Cast();
            await Slices.Breath;
            for (int e = -1; e <= 1; e += 2) crane[enamel].Box(new Vector3(0f, 21f, e * 2f), new Vector3(66f, 2.2f, 0.6f)).Box(new Vector3(0f, 22.2f, e * 2f), new Vector3(66f, 0.3f, 1.4f)).Box(new Vector3(e * 32.4f, 20.4f, 0f), new Vector3(2f, 1.8f, 7f));
            crane[frame].Box(new Vector3(-12f, 23f, 0f), new Vector3(5f, 2f, 5f)).Tube(new[] { new Vector3(-12f, 24.4f, -1.8f), new Vector3(-12f, 24.4f, 1.8f) }, new[] { 1f, 1f }, 12);
            crane[mark].Box(new Vector3(0f, 21f, -2.36f), new Vector3(30f, 0.7f, 0.1f));
            await Slices.Breath;
            Made over = crane.Done("crane");
            await Slices.Breath;
            for (int i = 0; i < 4; i++) Stand(over, new Vector3(0f, 0f, (i + 0.5f) * Span / 4f), i % 2 * 180f);
        }

        async void ShopAir()
        {
            for (int i = 0; i < 16; i++)
                Wisp(true, i, new Vector3((i % 2 * 2 - 1) * 19f, -2f, i / 2 * Span / 8f), default, new Vector2(15f, 13f), 0.13f, t => t.Accent);
            await Slices.Breath;
            for (int i = 0; i < 12; i++)
                Wisp(true, i, new Vector3(0f, Floor + 0.2f, i * Span / 12f), new Vector3(90f, 0f, 0f), new Vector2(36f, 9f), 0.08f, t => t.Accent);
        }

        void Turning(float dt, float speed)
        {
            foreach (var kv in shafts) if (kv.Value != 0f) kv.Key.localRotation = Quaternion.Euler(0f, 0f, kv.Value * Clock);
            Rows(1, z => 0.8f);
            if (plate != null) plate.localRotation = Quaternion.Euler(0f, 0f, Clock * 8f);
            Lit(cut, Color.Lerp(Shown.Accent, Color.white, 0.4f), 0.5f + 0.16f * Mathf.Sin(Clock * 23f) * Mathf.Sin(Clock * 7f));
        }
        Transform plate;
        MeshRenderer cut;

        /// <summary>The Face Plate: the largest lathe of all, end on: a disc across the whole hall with a ring for some greater machine on it, and a tool at the cut.</summary>
        Transform FacePlate()
        {
            Transform end = Node("The Face Plate", Vector3.zero);
            var sun = new Vector3(-0.4f, 0.7f, -0.5f);
            const float r = 23f;
            var at = new Vector3(0f, 2f, 0f);
            plate = Joint(end, at);
            // Turned faces take the light in fans; ring by ring, that turn with nothing.
            var fans = new MeshKit[tones.Length];
            for (int i = 0; i < 9; i++)
                for (int k = 0; k < 72; k++)
                {
                    float a = k * Tunnel.TwoPi / 72f, b = (k + 1) * Tunnel.TwoPi / 72f, r0 = r * i / 9f, r1 = r * (i + 0.94f) / 9f, lit = 0.42f + 0.34f * Mathf.Pow(Mathf.Abs(Mathf.Cos(a - 0.9f - 0.12f * i)), 6f) - (i % 3 == 0 ? 0.14f : 0f);
                    Vector3 P(float t, float f) => at + new Vector3(Mathf.Cos(t) * f, Mathf.Sin(t) * f, 1.4f);
                    (fans[Mathf.Clamp((int)(lit * tones.Length), 0, tones.Length - 1)] ??= new MeshKit()).Quad(P(a, r0), P(b, r0), P(b, r1), P(a, r1), Vector3.back);
                }
            for (int i = 0; i < fans.Length; i++) if (fans[i] != null) MeshKit.Child(end, "Face", fans[i].Build("face plate"), tones[i], Vector3.zero, Vector3.zero);
            var held = new Sculpt();
            // What turns: the ring being cut, the jaws that hold it, slots and bolts.
            held.Lathe(new[] { new Vector2(13f, 0f), new Vector2(13f, 4.4f), new Vector2(14f, 5f), new Vector2(17f, 5f), new Vector2(17.6f, 4.2f), new Vector2(17.6f, 0f) }, 48, Vector3.zero, Quaternion.Euler(-90f, 0f, 0f));
            for (int k = 0; k < 8; k++)
            {
                Quaternion z = Quaternion.Euler(0f, 0f, 45f * k);
                held.Box(z * new Vector3(19.4f, 0f, -1.6f), new Vector3(4f, 3f, 3.6f), z).Box(z * new Vector3(20.4f, 0f, -3.8f), new Vector3(1.6f, 1.6f, 1f), z).Box(z * new Vector3(7f, 0f, 0f), new Vector3(8f, 0.9f, 0.6f), z);
            }
            held.Lathe(new[] { new Vector2(0f, 3.4f), new Vector2(1.6f, 3f), new Vector2(3f, 1.4f), new Vector2(3.4f, 0f) }, 20, Vector3.zero, Quaternion.Euler(-90f, 0f, 0f));
            Relief(plate, held.Done("held ring"), tones, new Vector3(0f, 0f, -1f), 0.24f);
            var iron = new Sculpt();
            for (int s = -1; s <= 1; s += 2)
            {
                iron.Box(new Vector3(s * 31f, 2f, 0f), new Vector3(11f, 56f, 9f)).Box(new Vector3(s * 26.4f, 2f, -4f), new Vector3(2f, 56f, 2f)).Box(new Vector3(s * 62f, 2f, 5f), new Vector3(50f, 60f, 2f));
                for (int k = 0; k < 7; k++) iron.Box(new Vector3(s * 31f, Floor + 2f + 7f * k, -4.8f), new Vector3(9f, 0.7f, 1f));
            }
            iron.Box(new Vector3(0f, 30f, -1f), new Vector3(76f, 5f, 8f)).Box(new Vector3(0f, -26f, 0f), new Vector3(76f, 9f, 10f));
            // The cross slide with its tool against the ring.
            iron.Box(new Vector3(0f, 21f, -9f), new Vector3(56f, 3f, 2.4f)).Box(new Vector3(9f, 19.6f, -10f), new Vector3(6f, 8f, 3f)).Box(new Vector3(9f, 15.6f, -8.6f), new Vector3(1.6f, 3f, 1.6f));
            Relief(end, iron.Done("face lathe"), tones, sun, 0.24f);
            cut = Flare(end, new Vector3(9f, 14.4f, -11f), new Vector3(9f, 9f, 1f));
            return end;
        }

        // ---------------------------------------------------------------- the store

        /// <summary>What hangs in the store, a kind of thing to each: a fan, a great ring, a hull frame, an engine bell.</summary>
        Made Kept(int kind)
        {
            var c = new Cast();
            Quaternion q = Quaternion.Euler(90f, 0f, 0f);
            if (kind == 0)
            {
                for (int k = 0; k < 14; k++)
                {
                    // Blades that twist from root to tip.
                    Quaternion z = Quaternion.Euler(0f, 0f, 360f * k / 14f);
                    Vector3 B(float r, float s, float lead) => z * new Vector3(r, s, lead);
                    c[finished].Sheet(B(1.8f, -0.5f, -0.9f), B(1.8f, 0.5f, 0.9f), B(4f, 1f, 0.7f), B(4f, -0.6f, -0.8f)).Sheet(B(4f, -0.6f, -0.8f), B(4f, 1f, 0.7f), B(6.4f, 1.5f, 0.24f), B(6.4f, -0.4f, -0.4f));
                }
                c[bright].Lathe(new[] { new Vector2(0f, -2.4f), new Vector2(1f, -1.9f), new Vector2(1.9f, -0.8f), new Vector2(1.9f, 1f), new Vector2(0f, 1f) }, 20, Vector3.zero, q).Lathe(new[] { new Vector2(6.5f, -0.9f), new Vector2(6.9f, -0.9f), new Vector2(6.9f, 0.9f), new Vector2(6.5f, 0.9f) }, 36, Vector3.zero, q);
            }
            else if (kind == 1)
            {
                c[finished].Lathe(new[] { new Vector2(5f, -1.3f), new Vector2(6.6f, -1.3f), new Vector2(7f, -0.8f), new Vector2(7f, 0.8f), new Vector2(6.6f, 1.3f), new Vector2(5f, 1.3f), new Vector2(5f, -1.3f) }, 40, Vector3.zero, q);
                for (int k = 0; k < 20; k++) { Quaternion z = Quaternion.Euler(0f, 0f, 18f * k); c[bright].Box(z * new Vector3(5.8f, 0f, -1.4f), new Vector3(0.5f, 0.5f, 0.3f), z).Box(z * new Vector3(7.1f, 0f, 0f), new Vector3(0.5f, 1f, 1.1f), z); }
            }
            else if (kind == 2)
            {
                // A frame for some hull, like all the others for it.
                const int n = 16;
                for (int k = 0; k < n; k++)
                {
                    Vector3 P(int i, float f) { float a = i * Tunnel.TwoPi / n; return new Vector3(Mathf.Cos(a) * 6.6f * f, Mathf.Sin(a) * 5.4f * f * (Mathf.Sin(a) < 0f ? 1.15f : 0.86f), 0f); }
                    c[finished].Beam(P(k, 1f), P(k + 1, 1f), 0.7f).Beam(P(k, 0.8f), P(k + 1, 0.8f), 0.4f);
                    c[frame].Beam(P(k, 0.8f), P(k, 1f), 0.3f).Beam(P(k, 0.8f), P(k + 1, 1f), 0.24f);
                }
                c[finished].Beam(new Vector3(-5.2f, -0.6f, 0f), new Vector3(5.2f, -0.6f, 0f), 0.5f);
            }
            else
            {
                c[finished].Lathe(new[] { new Vector2(5.8f, -4f), new Vector2(5.4f, -2.8f), new Vector2(3.6f, 0.4f), new Vector2(2f, 2.4f), new Vector2(1.7f, 3.4f), new Vector2(2.3f, 4.2f), new Vector2(2.3f, 5.4f), new Vector2(0f, 5.8f) }, 28, Vector3.zero, q);
                for (int i = 0; i < 5; i++) c[bright].Lathe(new[] { new Vector2(5.4f - 0.72f * i, -2.8f + 1.1f * i), new Vector2(5.8f - 0.72f * i, -2.7f + 1.1f * i), new Vector2(5.3f - 0.72f * i, -2.5f + 1.1f * i) }, 28, Vector3.zero, q);
            }
            // Its hanger, two straps and a tag.
            c[enamel].Beam(new Vector3(-3f, 5.4f, 0f), new Vector3(0f, 9.6f, 0f), 0.3f).Beam(new Vector3(3f, 5.4f, 0f), new Vector3(0f, 9.6f, 0f), 0.3f).Box(new Vector3(0f, 10f, 0f), new Vector3(1.4f, 1.2f, 1.8f));
            c[mark].Box(new Vector3(0f, 8f, -0.2f), new Vector3(0.9f, 0.6f, 0.08f));
            return c.Done("kept part");
        }

        async void Store()
        {
            Building(46f);
            Track();
            Made[] kinds = { Kept(0), Kept(1), Kept(2), Kept(3) };
            // Two tiers of rail each side. Things of one kind hang together, face on, one close behind another.
            await Slices.Breath;
            for (int s = -1; s <= 1; s += 2)
                for (int tier = 0; tier < 2; tier++)
                    for (int line = 0; line < 2; line++)
                    {
                        int n = line == 0 ? 20 : 14;
                        for (int i = 0; i < n; i++)
                            Stand(kinds[(i / (line == 0 ? 5 : 4) + tier * 2 + (s > 0 ? 1 : 0) + line) % 4], new Vector3(s * (22.6f + 15.4f * line), tier == 0 ? -10.4f : 7.6f, (i + 0.5f * line) * Span / n));
                    }
            Transform rails = Node("Store Rails", Vector3.zero);
            await Slices.Breath;
            for (int s = -1; s <= 1; s += 2)
                foreach (float x in new[] { 22.6f, 38f })
                    foreach (float y in new[] { 0.6f, 18.6f })
                    {
                        Block(rails, frame, new Vector3(s * x, y, 5f), new Vector3(1.1f, 0.6f, 10.02f));
                        Block(rails, frame, new Vector3(s * (x + 4f), y + 0.6f, 5f), new Vector3(9f, 0.5f, 0.5f));
                    }
            await Slices.Breath;
            Strew(rails, 10f);
            var post = new Cast();
            await Slices.Breath;
            for (int s = -1; s <= 1; s += 2) post[frame].Box(new Vector3(s * 30.3f, 2f, 0f), new Vector3(1f, 42f, 1.4f)).Box(new Vector3(s * 30.3f, Floor + 0.5f, 0f), new Vector3(2.8f, 1f, 3f)).Box(new Vector3(s * 30.3f, 1.2f, 0f), new Vector3(16f, 0.6f, 0.8f)).Box(new Vector3(s * 30.3f, 19.2f, 0f), new Vector3(16f, 0.6f, 0.8f));
            await Slices.Breath;
            Made posts = post.Done("store post");
            await Slices.Breath;
            for (int i = 0; i < Bays; i++) Stand(posts, new Vector3(0f, 0f, (i + 0.5f) * Long));
        }

        void StoreAir()
        {
            for (int i = 0; i < 12; i++)
                Wisp(true, i, new Vector3(0f, Floor + 0.2f, i * Span / 12f), new Vector3(90f, 0f, 0f), new Vector2(38f, 12f), 0.1f, t => t.Accent);
        }

        void Waiting(float dt, float speed)
        {
            // Only the row you are under is on; the rest wait.
            Rows(2, z => 0.08f + 0.92f * Ease(76f, 40f, z));
            Lit(day, Color.Lerp(Shown.Accent, Color.white, 0.2f), 0.17f);
            Lit(spill, Shown.Accent, 0.1f);
        }
        MeshRenderer day, spill;

        /// <summary>The Doors: two leaves the height of the hall, ribbed and barred, run back a ship's width from one another, and light in the gap.</summary>
        Transform Doors()
        {
            Transform end = Node("The Doors", Vector3.zero);
            var sun = new Vector3(0f, 0.6f, -0.6f);
            const float gap = 5.5f, top = 32f, foot = -25f;
            for (int i = 0; i < 4; i++) { float w = gap * (1.06f - 0.2f * i); var k = new MeshKit(); k.Quad(new Vector3(-w, foot, 6f - i * 0.3f), new Vector3(w, foot, 6f - i * 0.3f), new Vector3(w, top, 6f - i * 0.3f), new Vector3(-w, top, 6f - i * 0.3f), Vector3.back); MeshKit.Child(end, "Beyond", k.Build("beyond"), i == 0 ? tones[6] : light[i - 1], Vector3.zero, Vector3.zero); }
            var leaf = new Sculpt();
            var edge = new Sculpt();
            for (int s = -1; s <= 1; s += 2)
            {
                float mid = s * (gap + 15f);
                leaf.Box(new Vector3(mid, 3.5f, 1f), new Vector3(30f, top - foot, 3f));
                for (int k = 0; k < 7; k++) leaf.Box(new Vector3(mid, foot + 4f + 8.4f * k, -1.2f), new Vector3(30f, 1.6f, 1.6f));
                for (int k = 0; k < 6; k++) leaf.Box(new Vector3(s * (gap + 1.4f + 5.4f * k), 3.5f, -1.6f), new Vector3(k == 0 ? 2.8f : 1.1f, top - foot, 2.4f));
                for (int j = 0; j < 6; j++) for (int k = 0; k < 5; k++) if ((j + k) % 2 == 0) leaf.Beam(new Vector3(s * (gap + 1.8f + 5.4f * k), foot + 4.4f + 8.4f * j, -1f), new Vector3(s * (gap + 6.4f + 5.4f * k), foot + 11.6f + 8.4f * j, -1f), 0.6f);
                // Interlocking teeth down the meeting edge, and the locks that would take them.
                for (int k = 0; k < 9; k++) leaf.Box(new Vector3(s * (gap - 0.7f), foot + 4f + 6.4f * k + (s > 0 ? 3.2f : 0f), 0.4f), new Vector3(1.8f, 2.6f, 2.6f));
                edge.Box(new Vector3(s * gap, 3.5f, -2.9f), new Vector3(0.26f, top - foot, 0.2f));
                leaf.Box(new Vector3(s * 62f, 3.5f, 4f), new Vector3(52f, 62f, 3f)).Box(new Vector3(s * 38f, 3.5f, -1f), new Vector3(5f, 64f, 8f));
            }
            leaf.Box(new Vector3(0f, top + 2f, -1f), new Vector3(92f, 6f, 9f)).Box(new Vector3(0f, foot - 2f, -1f), new Vector3(92f, 5f, 9f));
            Relief(end, leaf.Done("hall doors"), tones, sun, 0.16f);
            Relief(end, edge.Done("door edge"), new[] { light[2] }, Vector3.back);
            var spillOn = new MeshKit();
            spillOn.Quad(new Vector3(-gap, Floor + 0.2f, -2f), new Vector3(gap, Floor + 0.2f, -2f), new Vector3(gap * 2.4f, Floor - 1f, -30f), new Vector3(-gap * 2.4f, Floor - 1f, -30f), Vector3.up);
            MeshKit.Child(end, "Spill", spillOn.Build("spill"), light[0], Vector3.zero, Vector3.zero);
            day = Flare(end, new Vector3(0f, 4f, -7f), new Vector3(34f, 86f, 1f));
            spill = Flare(end, new Vector3(0f, 4f, -8f), new Vector3(92f, 70f, 1f));
            return end;
        }

        // ---------------------------------------------------------------- the way between

        /// <summary>
        /// A fire shutter between two halls: six leaves of plate that close on a point, each on its own track and drawn back as far as it
        /// goes, with the rams that drive it and a lamp at the head of every one.
        /// </summary>
        async void Shutter()
        {
            Transform g = Node("Shutter", Vector3.zero);
            var mats = new[] { wall, frame, enamel };
            await Slices.Breath;
            Mesh[] made = Bore((a, u) =>
            {
                // Six straight sides, as wide as the leaves leave it.
                float k = Mathf.Repeat(a, Mathf.PI / 3f) - Mathf.PI / 6f;
                return 15f / Mathf.Cos(k);
            }, a => 95f, -4f, 4f, 60, 0f, mats.Length, (a, r, face) => face == 0 ? 2 : r < 19f ? 1 : 0);
            await Slices.Breath;
            for (int i = 0; i < made.Length; i++) if (made[i] != null) MeshKit.Child(g, "Wall", made[i], mats[i], Vector3.zero, Vector3.zero);
            var c = new Cast();
            await Slices.Breath;
            for (int end = -1; end <= 1; end += 2)
                for (int k = 0; k < 6; k++)
                {
                    Quaternion z = Quaternion.Euler(0f, 0f, 60f * k + 30f);
                    Vector3 P(float o, float s, float deep) => z * new Vector3(o, s, 0f) + Vector3.forward * end * (4f + deep);
                    c[enamel].Box(P(18.6f, 0f, 0.7f), new Vector3(5.4f, 15f, 1.4f), z).Box(P(16.4f, 0f, 1.6f), new Vector3(0.9f, 16f, 0.8f), z);
                    for (int s = -1; s <= 1; s += 2)
                    {
                        c[frame].Box(P(24f, s * 7.6f, 1f), new Vector3(15f, 1f, 2f), z);
                        c[bright].Tube(new[] { P(21f, s * 4f, 2f), P(26f, s * 4f, 2f) }, new[] { 0.42f, 0.42f }, 8);
                        c[frame].Tube(new[] { P(25.4f, s * 4f, 2f), P(32f, s * 4f, 2f) }, new[] { 0.85f, 0.85f }, 10);
                    }
                    // Warning stripes along the closing edge, laid slantwise.
                    for (int i = 0; i < 6; i++) c[i % 2 == 0 ? mark : dark].Box(P(17.8f, -6.2f + 2.5f * i, 1.44f), new Vector3(1.6f, 2.4f, 0.06f), z);
                    c[glass].Box(P(33.4f, 0f, 1f), new Vector3(0.6f, 3f, 0.5f), z);
                    c[frame].Box(P(33f, 0f, 0.8f), new Vector3(2.4f, 17f, 1.6f), z);
                }
            await Slices.Breath;
            Raised(c.Done("shutter leaves"), g);
            await Slices.Breath;
            Portal(g);
        }
    }
}
