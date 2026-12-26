using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Beneath a hundred stacked decks (RSG-T225). Stage 65 is the freight road at the bottom, shut in: a lit road below, a
    /// girdered soffit above, heavy piers flicking past on both sides, sodium lamps in strict rhythm, armoured haulers in the
    /// side lanes, and slots in the roof that show more decks over it; at the end stands the gate of the Line, with its guns.
    /// Stage 83 takes the lid off and drops the floor away: the ends of decks at every height, armoured towers with slits for
    /// windows, bridges crossing at every angle with trains on the far ones, and ahead the Pit, cold light standing up out of
    /// the bottom of the city. The rain there is the stage's own. Stage 65 goes on into the Cistern and the Interchange (RSG-T253).
    /// </summary>
    public sealed partial class Underpass : Winding
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() => Biomes.Add<Underpass>(Scenery.Underpass, new Biome
        {
            FogStart = 30f, FogEnd = 150f, Natural = Kin.Stone, Beams = Kin.Truss, Room = 12f,
            Round = new Surrounds.Place { Banks = 24, Thick = 0.22f, Size = 20f, Tint = 0.32f }
        }, (83, new Biome
        {
            FogStart = 28f, FogEnd = 150f, Natural = Kin.Plate, Beams = Kin.Truss, Room = 13f,
            Round = new Surrounds.Place { Ground = Surface.Plate, Y = -84f, Rough = 0f, Rise = 40f, Reach = 50f, Tile = 24f, Tone = 0.35f, Lights = 1.6f, Banks = 36, Thick = 0.28f, Size = 32f, Tint = 0.3f, From = 190f, To = 350f }
        }));

        const float Period = Span * 0.5f, Road = -14.4f, Soffit = 14.6f;
        const int Rows = 40, FarTones = 6;

        sealed class Soft { public Item It; public MeshRenderer R; public float Strength; public bool Cool; }
        sealed class Train { public Transform T; public float Pace, Seed; }
        sealed class Set
        {
            public bool Open;
            public readonly List<GameObject> All = new List<GameObject>();
            public readonly List<Soft> Lights = new List<Soft>();
            public readonly List<Train> Trains = new List<Train>();
            public readonly List<Transform> Guns = new List<Transform>();
            public readonly List<MeshRenderer> Beams = new List<MeshRenderer>();
            public readonly List<Drop> Drops = new List<Drop>();
            public District[] Run;
            public Transform End, FarTrain;
        }
        readonly Dictionary<bool, Set> sets = new Dictionary<bool, Set>();
        Set now;
        Material tar, patch, stone, pale, steel, dark, rust, stripe, armour, lamp, dash, cold, warm, red, ray;
        Color sodium, chill;

        protected override void Raise()
        {
            ray = Look.Halo(Color.white, 1f);
        }

        /// <summary>One palette serves every part: the lamps are the accent under the lid, and what little warmth there is without it. Made anew for each district, in its colours.</summary>
        void Palette()
        {
            tar = Finish.On(Solid(t => t.Rock * 0.3f, 0.08f, Surface.Stone, 9f), Finish.Kind.Asphalt, 0.5f);
            patch = Finish.On(Solid(t => t.Rock * 0.21f, 0.06f, Surface.Stone, 7f), Finish.Kind.Asphalt, 0.55f);
            stone = Finish.On(Solid(t => t.Rock * 0.46f, 0.08f, Surface.Stone, 14f), Finish.Kind.Concrete, 0.2f);
            pale = Finish.On(Solid(t => Color.Lerp(t.Rock, t.Accent, 0.1f) * 0.58f, 0.1f, Surface.Stone, 11f), Finish.Kind.Concrete, 0.2f);
            steel = Solid(t => t.Rock * 0.5f, 0.08f, Surface.Plate, 5f);
            dark = Solid(t => Color.Lerp(t.Rock, t.Background, 0.55f) * 0.5f, 0.06f, Surface.Plate, 4f);
            rust = Solid(t => Color.Lerp(t.Rock, new Color(0.5f, 0.24f, 0.12f), 0.5f) * 0.5f, 0.08f, Surface.Plate, 5f);
            armour = Solid(t => Color.Lerp(t.Rock, t.Fog, 0.35f) * 0.55f, 0.1f, Surface.Plate, 9f);
            stripe = Solid(t => Color.Lerp(t.Accent, Color.white, 0.1f) * 0.42f, 0.12f, Surface.Hazard, 2.4f);
            lamp = Shine(t => t.Accent * 2f);
            dash = Shine(t => Color.Lerp(t.Rock, Color.white, 0.4f) * 0.6f);
            cold = Shine(t => Color.Lerp(t.Accent, Color.white, 0.35f) * 1.3f);
            warm = Shine(t => Color.Lerp(t.Accent, new Color(1f, 0.55f, 0.2f), 0.85f) * 1.2f);
            red = Shine(t => new Color(1.7f, 0.22f, 0.12f));
        }

        protected override void Dress(Theme t)
        {
            bool open = t.Stage == 83;
            if (!sets.TryGetValue(open, out now))
            {
                sets[open] = now = new Set { Open = open };
                int first = transform.childCount;
                if (open) { Palette(); Well(); } else now.Run = Course();
                Then(() => { for (int i = first; i < transform.childCount; i++) now.All.Add(transform.GetChild(i).gameObject); });
            }
            foreach (Set s in sets.Values) foreach (GameObject g in s.All) g.SetActive(s == now);
            Take(now.Run, t);
            base.Dress(t);
            sodium = open ? Color.Lerp(t.Accent, new Color(1f, 0.6f, 0.28f), 0.8f) : t.Accent;
            chill = Color.Lerp(t.Accent, Color.white, 0.15f);
        }

        // ---------------------------------------------------------------- shapes

        /// <summary>Joins outlines, one after another, into a closed body.</summary>
        static void Skin(MeshKit k, Vector3[][] cuts)
        {
            int n = cuts[0].Length;
            Vector3 Mid(Vector3[] c) { Vector3 s = Vector3.zero; foreach (Vector3 v in c) s += v; return s / c.Length; }
            for (int i = 0; i + 1 < cuts.Length; i++)
            {
                Vector3 inside = (Mid(cuts[i]) + Mid(cuts[i + 1])) * 0.5f;
                for (int e = 0; e < n; e++)
                {
                    int f = (e + 1) % n;
                    Vector3 a = cuts[i][e], b = cuts[i][f], c = cuts[i + 1][f], d = cuts[i + 1][e], side = Vector3.Cross(c - a, d - b);
                    if (side.sqrMagnitude < 1e-8f) continue;
                    if (Vector3.Dot(side, (a + b + c + d) * 0.25f - inside) < 0f) side = -side;
                    k.Quad(a, b, c, d, side);
                }
            }
            Vector3 first = Mid(cuts[0]), last = Mid(cuts[cuts.Length - 1]);
            for (int e = 0; e < n; e++)
            {
                int f = (e + 1) % n;
                k.Tri(cuts[0][e], cuts[0][f], first, first - Mid(cuts[1]));
                k.Tri(cuts[cuts.Length - 1][e], cuts[cuts.Length - 1][f], last, last - Mid(cuts[cuts.Length - 2]));
            }
        }

        static Vector2[] Eight(float x, float y, float cut) => new[]
        {
            new Vector2(-x + cut, -y), new Vector2(x - cut, -y), new Vector2(x, -y + cut), new Vector2(x, y - cut),
            new Vector2(x - cut, y), new Vector2(-x + cut, y), new Vector2(-x, y - cut), new Vector2(-x, -y + cut)
        };

        /// <summary>Something standing: eight-sided cuts of it at each height (height, half width, half depth, corner).</summary>
        static void Column(MeshKit k, Vector3 at, params Vector4[] cuts) =>
            Skin(k, System.Array.ConvertAll(cuts, c => System.Array.ConvertAll(Eight(c.y, c.z, c.w), p => at + new Vector3(p.x, c.x, p.y))));
        /// <summary>Something lying along the way: cuts at each depth (depth, half width, half height, corner), centred in height at y.</summary>
        static void Hull(MeshKit k, Vector3 at, params Vector4[] cuts) =>
            Skin(k, System.Array.ConvertAll(cuts, c => System.Array.ConvertAll(Eight(c.y, c.z, c.w), p => at + new Vector3(p.x, p.y, c.x))));

        static void Put(Transform on, string name, MeshKit k, Material m) => MeshKit.Child(on, name, k.Build("underpass " + name), m, Vector3.zero, Vector3.zero);
        static void Put(Transform on, string name, Sculpt s, Material m) => MeshKit.Child(on, name, s.Done("underpass " + name), m, Vector3.zero, Vector3.zero);

        MeshRenderer Glow(Transform on, Vector3 at, Vector3 euler, Vector2 size) => Part(on, "Light", Look.HaloCard, ray, at, euler, new Vector3(size.x, size.y, 1f)).GetComponent<MeshRenderer>();
        void Light(Item it, MeshRenderer r, float strength, bool cool = false) => now.Lights.Add(new Soft { It = it, R = r, Strength = strength, Cool = cool });
        Item Stand(Transform t, float z) => Aim(Stream(t, new Vector3(0f, 0f, Back + z)));

        // ================================================================ 65: the lid shut

        static bool Slot(int r) => r >= 7 && r < 14 || r >= 27 && r < 32;
        static bool HighSlot(int r) => r >= 9 && r < 12 || r >= 15 && r < 18;

        async void Shut()
        {
            Palette();
            Tube();
            const int lines = 10;
            await Slices.Breath;
            for (int i = 0; i < lines; i++) PierLine(i, (i + 0.5f) * Span / lines);
            await Slices.Breath;
            for (int i = 0; i < 20; i++) Sodium(i, i * Span / 20f);
            await Slices.Breath;
            for (int i = 0; i < 8; i++) Haul(i);
            await Slices.Breath;
            for (int i = 0; i < 7; i++) Overdeck(i);
        }

        /// <summary>The road, the soffit, the deck above that, and the walls outside the side lanes.</summary>
        void Tube()
        {
            Vector2[] half = { new Vector2(0f, -14.2f), new Vector2(13.3f, Road), new Vector2(14.3f, -14.8f), new Vector2(14.5f, -13.8f), new Vector2(20.6f, -13.8f), new Vector2(20.8f, Road), new Vector2(30.4f, Road), new Vector2(30.6f, -13.8f), new Vector2(35.6f, -13.8f), new Vector2(35.8f, Road), new Vector2(45f, Road) };
            var road = new Vector2[half.Length * 2 - 1];
            for (int i = 0; i < half.Length; i++) { road[half.Length - 1 + i] = half[i]; road[half.Length - 1 - i] = new Vector2(-half[i].x, half[i].y); }
            Loft("Road", Period, Rows, r => road, new[] { tar, pale, dark }, (r, e) =>
            {
                int k = e >= half.Length - 1 ? e - half.Length + 1 : half.Length - 2 - e;
                return k == 1 ? 2 : k == 2 || k == 3 || k == 4 || k == 6 || k == 7 || k == 8 ? 1 : 0;
            }, 1f);

            Vector2[] Deck(float foot, float deep, float pitch, float wide)
            {
                var p = new List<Vector2> { new Vector2(-46f, foot + deep) };
                for (int g = -Mathf.FloorToInt(44f / pitch); g <= Mathf.FloorToInt(44f / pitch); g++)
                {
                    // A girder: web, and a bottom flange a little broader.
                    float x = g * pitch;
                    p.Add(new Vector2(x - wide * 0.3f, foot + deep)); p.Add(new Vector2(x - wide * 0.3f, foot + 0.7f)); p.Add(new Vector2(x - wide * 0.5f, foot + 0.5f)); p.Add(new Vector2(x - wide * 0.5f, foot));
                    p.Add(new Vector2(x + wide * 0.5f, foot)); p.Add(new Vector2(x + wide * 0.5f, foot + 0.5f)); p.Add(new Vector2(x + wide * 0.3f, foot + 0.7f)); p.Add(new Vector2(x + wide * 0.3f, foot + deep));
                }
                p.Add(new Vector2(46f, foot + deep));
                return p.ToArray();
            }
            Vector2[] low = Deck(Soffit, 3.6f, 7.2f, 1.9f), high = Deck(31f, 4f, 11f, 2.4f);
            Loft("Soffit", Period, Rows, r => low, new[] { stone, steel }, (r, e) => Slot(r) && Mathf.Abs(low[e].x) < 37f ? -1 : e % 8 == 0 ? 0 : 1, -1f);
            Loft("Upper Soffit", Period, Rows / 2, r => high, new[] { stone, dark }, (r, e) => HighSlot(r) && Mathf.Abs(high[e].x) < 30f ? -1 : e % 8 == 0 ? 0 : 1, -1f);

            Vector2[] wall = { new Vector2(45f, Road), new Vector2(43.4f, -13.2f), new Vector2(43.4f, -7f), new Vector2(44.6f, -6.4f), new Vector2(44.6f, 3f), new Vector2(43f, 3.6f), new Vector2(43f, 5.6f), new Vector2(45f, 6.4f), new Vector2(45f, 18.6f) };
            Vector2[] over = { new Vector2(44f, 18f), new Vector2(44f, 23f), new Vector2(42.6f, 23.4f), new Vector2(42.6f, 25f), new Vector2(44f, 25.6f), new Vector2(44f, 36f) };
            for (int s = -1; s <= 1; s += 2)
            {
                float side = s;
                Vector2[] mine = System.Array.ConvertAll(wall, p => new Vector2(p.x * side, p.y)), upper = System.Array.ConvertAll(over, p => new Vector2(p.x * side, p.y));
                Loft("Side Wall", Period, Rows / 2, r => mine, new[] { stone, dark, pale }, (r, e) => e == 3 ? 1 : e == 5 ? 2 : 0, side);
                Loft("Upper Wall", Period, Rows / 4, r => upper, new[] { stone, dark }, (r, e) => e == 2 ? 1 : 0, side);
                // Cable tray and two pipes, hung along under the girders.
                Vector2[] tray = { new Vector2(12.6f, 13.7f), new Vector2(12.6f, 13.2f), new Vector2(14f, 13.2f), new Vector2(14f, 13.7f), new Vector2(12.6f, 13.7f) };
                Loft("Cable Tray", Period, Rows / 2, r => System.Array.ConvertAll(tray, p => new Vector2(p.x * side, p.y)), new[] { dark }, (r, e) => 0, -side);
                for (int k = 0; k < 2; k++)
                {
                    float x = 22.6f + k * 1.3f, fat = 0.5f - 0.12f * k;
                    Loft("Pipe", Period, Rows / 2, r =>
                    {
                        var p = new Vector2[7];
                        for (int e = 0; e < 7; e++) { float a = e % 6 * Tunnel.TwoPi / 6f; p[e] = new Vector2((x + Mathf.Cos(a) * fat) * side, 13.2f + Mathf.Sin(a) * fat); }
                        return p;
                    }, new[] { rust }, (r, e) => 0, -side);
                }
            }

            Transform d = Node("Road Dress", Vector3.zero);
            var paint = new MeshKit();
            var edge = new MeshKit();
            void Mark(MeshKit k, float x, float z, float wide, float run) => k.Quad(new Vector3(x - wide, Road + 0.24f, z), new Vector3(x + wide, Road + 0.24f, z), new Vector3(x + wide, Road + 0.24f, z + run), new Vector3(x - wide, Road + 0.24f, z + run), Vector3.up);
            for (int i = 0; i < 10; i++)
                for (int s = -1; s <= 1; s += 2)
                {
                    Mark(paint, s * 4.6f, i * 11f, 0.14f, 5f);
                    Mark(paint, s * 25.6f, i * 11f, 0.12f, 4f);
                    Mark(edge, s * 12.9f, i * 11f, 0.1f, 9.6f);
                }
            // The road is laid in slabs under its tar: a joint across every half bay, the seam between lanes, and places dug up and filled.
            var joint = new MeshKit();
            var fill = new MeshKit();
            void Lay(MeshKit k, float x, float z, float wide, float run, float up)
            {
                // The road is crowned, so it goes down in two halves.
                float Y(float at) => Mathf.Lerp(-14.2f, Road, Mathf.Abs(at) / 13.3f) + up;
                float a = x - wide, b = x + wide, mid = a < 0f && b > 0f ? 0f : x;
                k.Quad(new Vector3(a, Y(a), z), new Vector3(mid, Y(mid), z), new Vector3(mid, Y(mid), z + run), new Vector3(a, Y(a), z + run), Vector3.up);
                k.Quad(new Vector3(mid, Y(mid), z), new Vector3(b, Y(b), z), new Vector3(b, Y(b), z + run), new Vector3(mid, Y(mid), z + run), Vector3.up);
            }
            for (int i = 0; i < 10; i++)
            {
                Lay(joint, 0f, i * 11f + 7.4f, 13f, 0.16f, 0.03f);
                for (int s = -1; s <= 1; s += 2) Lay(joint, s * 4.1f, i * 11f, 0.05f, 11f, 0.025f);
                if (i % 3 != 1) Lay(fill, (Hash(i, 90) - 0.5f) * 19f, i * 11f + 8f * Hash(i, 91), 0.9f + 1.4f * Hash(i, 92), 2.4f + 5f * Hash(i, 93), 0.02f);
            }
            Put(d, "Road Joints", joint, dark);
            Put(d, "Road Patches", fill, patch);
            Put(d, "Lane Marks", paint, dash);
            Put(d, "Edge Lines", edge, lamp);
            // The ends of the slots: a deep beam across, its lip striped, and a pair of chutes where the deck above drains through.
            var beams = new Sculpt();
            var lips = new Sculpt();
            float step = Period / Rows;
            foreach (int r in new[] { 7, 14, 27, 32 })
            {
                float z = r * step;
                beams.Box(new Vector3(0f, 17f, z), new Vector3(78f, 4.6f, 1.6f));
                lips.Box(new Vector3(0f, 14.9f, z - 0.05f), new Vector3(77f, 0.7f, 1.8f));
            }
            Put(d, "Slot Beams", beams, steel);
            Put(d, "Slot Lips", lips, stripe);
            var rib = new MeshKit();
            for (int i = 0; i < 10; i++)
                for (int s = -1; s <= 1; s += 2)
                    Column(rib, new Vector3(s * 44f, 0f, i * 11f + 5f), new Vector4(Road, 2.2f, 1.1f, 0.3f), new Vector4(-8f, 1.7f, 0.9f, 0.3f), new Vector4(10f, 1.5f, 0.8f, 0.3f), new Vector4(18f, 3.4f, 1f, 0.3f));
            Put(d, "Wall Ribs", rib, pale);
            Strew(d, Period);
        }

        /// <summary>A row of piers across the road, two each side, and the crosshead they carry.</summary>
        void PierLine(int i, float z)
        {
            Transform t = Node("Pier Line", Vector3.zero);
            var body = new MeshKit();
            var band = new MeshKit();
            var iron = new Sculpt();
            var pipes = new Sculpt();
            var lights = new Sculpt();
            var glow = new Sculpt();
            for (int s = -1; s <= 1; s += 2)
            {
                var at = new Vector3(s * 17.6f, 0f, 0f);
                Column(body, at, new Vector4(-13.9f, 2.9f, 3.3f, 0.8f), new Vector4(-11.6f, 2.9f, 3.3f, 0.8f), new Vector4(-11f, 2.3f, 2.6f, 0.7f), new Vector4(8.4f, 2.15f, 2.4f, 0.7f), new Vector4(9f, 2.5f, 2.8f, 0.7f), new Vector4(9.8f, 2.5f, 2.8f, 0.7f), new Vector4(13.4f, 4.7f, 3.1f, 0.8f), new Vector4(15f, 4.8f, 3.1f, 0.8f));
                Column(band, at, new Vector4(-10.4f, 2.42f, 2.72f, 0.72f), new Vector4(-7.6f, 2.4f, 2.7f, 0.72f));
                Column(body, new Vector3(s * 33f, 0f, 0f), new Vector4(-13.9f, 2.4f, 3f, 0.7f), new Vector4(-11.6f, 2.4f, 3f, 0.7f), new Vector4(-11f, 1.9f, 2.4f, 0.6f), new Vector4(9f, 1.8f, 2.2f, 0.6f), new Vector4(13.4f, 3.8f, 2.9f, 0.7f), new Vector4(15f, 3.8f, 2.9f, 0.7f));
                // On each: a drain running down it, a cabinet, conduits, a lamp in a cage.
                float face = -2.75f;
                pipes.Tube(new[] { new Vector3(s * 19f, 13f, face - 0.3f), new Vector3(s * 18.7f, 9.6f, face - 0.4f), new Vector3(s * 18.7f, -10.6f, face - 0.3f), new Vector3(s * 19.4f, -12.6f, face - 1f), new Vector3(s * 19.8f, -13.6f, face - 1.2f) }, new[] { 0.32f, 0.32f, 0.32f, 0.32f, 0.4f }, 7);
                for (int k = 0; k < 5; k++) iron.Box(new Vector3(s * 18.7f, -8f + k * 4.2f, face - 0.2f), new Vector3(0.95f, 0.22f, 0.8f));
                iron.Box(new Vector3(s * 17f, -5f, face - 0.1f), new Vector3(1.5f, 2.3f, 0.7f)).Box(new Vector3(s * 17f, -3.75f, face - 0.2f), new Vector3(1.8f, 0.16f, 1f));
                iron.Beam(new Vector3(s * 16.8f, -3.8f, face), new Vector3(s * 16.8f, 8.6f, face), 0.13f).Beam(new Vector3(s * 17.1f, -3.8f, face), new Vector3(s * 17.1f, 8.6f, face), 0.13f);
                lights.Box(new Vector3(s * 17f, -4.3f, face - 0.5f), new Vector3(0.9f, 0.14f, 0.08f));
                iron.Box(new Vector3(s * 17.5f, 6.9f, face - 0.4f), new Vector3(1.3f, 0.2f, 0.9f));
                if (i % 2 == 0) lights.Box(new Vector3(s * 17.5f, 6.55f, face - 0.45f), new Vector3(1f, 0.4f, 0.5f));
            }
            // The crosshead, haunched over the piers, with a walkway of plates bolted under it out of the lane.
            var head = new Sculpt();
            head.Box(new Vector3(0f, 16.4f, 0f), new Vector3(90f, 3.6f, 3f)).Box(new Vector3(0f, 14.75f, 0f), new Vector3(90f, 0.5f, 3.6f));
            for (int k = -8; k <= 8; k++) iron.Box(new Vector3(k * 5f + 1f, 16.4f, -1.62f), new Vector3(0.35f, 3.2f, 0.4f));
            Put(t, "Pier", body, stone);
            Put(t, "Crosshead", head, pale);
            Put(t, "Hazard Band", band, stripe);
            Put(t, "Ironwork", iron, dark);
            Put(t, "Drains", pipes, rust);
            Put(t, "Pier Lamps", lights, lamp);

            if (i % 3 == 0)
            {
                // Clearance, on the face of the beam you pass under.
                var plate = new Sculpt().Box(new Vector3(0f, 16.6f, -1.95f), new Vector3(10f, 2.7f, 0.3f)).Box(new Vector3(-7.6f, 16.6f, -1.95f), new Vector3(2f, 2f, 0.3f)).Box(new Vector3(7.6f, 16.6f, -1.95f), new Vector3(2f, 2f, 0.3f));
                Put(t, "Clearance Board", plate, dark);
                Word(t, "CLEAR 28", new Vector3(0f, 16.6f, -2.15f), 0.17f, lamp);
                for (int s = -1; s <= 1; s += 2) Part(t, "Clearance Lamp", MeshKit.Prism(10, 0.6f, 0.2f), i % 2 == 0 ? red : lamp, new Vector3(s * 7.6f, 16.6f, -2.15f), Vector3.zero, Vector3.one);
            }
            else
            {
                // Direction boards over the side lanes, hung on two arms.
                float s = i % 2 * 2f - 1f;
                var board = new Sculpt().Box(new Vector3(s * 25.6f, 10.6f, -2f), new Vector3(9.4f, 3.4f, 0.3f)).Beam(new Vector3(s * 22.4f, 15f, -1.6f), new Vector3(s * 22.4f, 9.2f, -1.7f), 0.3f).Beam(new Vector3(s * 28.8f, 15f, -1.6f), new Vector3(s * 28.8f, 9.2f, -1.7f), 0.3f).Box(new Vector3(s * 25.6f, 12.5f, -2.5f), new Vector3(9.4f, 0.2f, 1.2f));
                Put(t, "Board", board, steel);
                Word(t, new[] { "LINE 12", "DEPOT 4", "ARSENAL", "CORDON" }[i % 4], new Vector3(s * 25.6f, 11.1f, -2.2f), 0.18f, dash);
                for (int k = 0; k < 4; k++) glow.Beam(new Vector3(s * (23f + k * 1.3f), 9.5f, -2.2f), new Vector3(s * (23.6f + k * 1.3f), 9.8f, -2.2f), 0.13f).Beam(new Vector3(s * (23.6f + k * 1.3f), 9.8f, -2.2f), new Vector3(s * (23f + k * 1.3f), 10.1f, -2.2f), 0.13f);
                Put(t, "Chevrons", glow, lamp);
            }
            Stand(t, z);
        }

        static void Word(Transform on, string text, Vector3 middle, float pitch, Material m)
        {
            Mesh w = Lastlight.Words(text, pitch);
            Part(on, "Words", w, m, middle - new Vector3(w.bounds.center.x, w.bounds.center.y, 0f), Vector3.zero, Vector3.one);
        }

        /// <summary>A pair of sodium lamps under the girders, the haze below each and the pool it makes on the road.</summary>
        void Sodium(int i, float z)
        {
            Transform t = Node("Road Lamp", Vector3.zero);
            var shell = new MeshKit();
            var bulb = new Sculpt();
            var halos = new List<MeshRenderer>();
            var hazes = new List<MeshRenderer>();
            var pools = new List<MeshRenderer>();
            for (int s = -1; s <= 1; s += 2)
            {
                float x = s * 9.4f;
                Hull(shell, new Vector3(x, 14f, 0f), new Vector4(-1.7f, 0.35f, 0.16f, 0.06f), new Vector4(-1.4f, 0.75f, 0.3f, 0.12f), new Vector4(1.4f, 0.75f, 0.3f, 0.12f), new Vector4(1.7f, 0.35f, 0.16f, 0.06f));
                bulb.Box(new Vector3(x, 13.66f, 0f), new Vector3(0.95f, 0.12f, 2.5f)).Box(new Vector3(x, 13.95f, -1.62f), new Vector3(0.5f, 0.2f, 0.12f));
                halos.Add(Glow(t, new Vector3(x, 13.3f, -1.8f), Vector3.zero, new Vector2(8f, 5f)));
                hazes.Add(Glow(t, new Vector3(x * 0.92f, 2f, 0f), Vector3.zero, new Vector2(13f, 36f)));
                pools.Add(Glow(t, new Vector3(x * 0.8f, Road + 0.45f, 0f), new Vector3(90f, 0f, 0f), new Vector2(17f, 11f)));
            }
            Put(t, "Lamp Housing", shell, dark);
            Put(t, "Lamp", bulb, lamp);
            Item it = Stand(t, z);
            foreach (MeshRenderer r in halos) Light(it, r, 0.55f);
            foreach (MeshRenderer r in hazes) Light(it, r, 0.075f);
            foreach (MeshRenderer r in pools) Light(it, r, 0.36f);
        }

        /// <summary>An armoured hauler: a wedge of a tractor and two holds on hidden wheels. On the left they come at you lit; on the right you overhaul them, drives burning.</summary>
        void Haul(int i)
        {
            bool toward = i % 2 == 0;
            float x = (toward ? -1f : 1f) * 25.6f, floor = Road + 0.3f;
            Transform t = Node("Hauler", Vector3.zero), h = Joint(t, new Vector3(x, 0f, 0f));
            if (toward) h.localRotation = Quaternion.Euler(0f, 180f, 0f);
            var body = new MeshKit();
            var frame = new Sculpt();
            var trim = new Sculpt();
            var tail = new Sculpt();
            var head = new Sculpt();
            // Its nose is along +z.
            Hull(body, new Vector3(0f, floor + 3f, 0f), new Vector4(7f, 2.7f, 2.2f, 0.7f), new Vector4(7.6f, 3f, 2.5f, 0.8f), new Vector4(11f, 3f, 2.4f, 0.9f), new Vector4(13.6f, 2.5f, 1.5f, 0.7f), new Vector4(14.6f, 2.1f, 0.9f, 0.4f));
            Hull(body, new Vector3(0f, floor + 5.7f, 0f), new Vector4(7.8f, 2.2f, 0.9f, 0.4f), new Vector4(9.4f, 2.3f, 1f, 0.5f), new Vector4(11.6f, 1.7f, 0.5f, 0.3f));
            for (int b = 0; b < 2; b++)
            {
                float mid = 0.6f - b * 12.2f;
                if (i % 4 < 2) Hull(body, new Vector3(0f, floor + 4.4f, mid), new Vector4(-5.4f, 2.6f, 2.8f, 0.9f), new Vector4(-4.9f, 3.1f, 3.3f, 1f), new Vector4(4.9f, 3.1f, 3.3f, 1f), new Vector4(5.4f, 2.6f, 2.8f, 0.9f));
                else Kitbash.Of("GalacticLeopard_Main_Hold").Fill(6.2f, 6.6f, 10.8f).Coat(armour).Put(h, new Vector3(0f, floor + 4.4f, mid));
                for (int k = 0; k < 6; k++)
                {
                    float z = mid - 4.4f + k * 1.76f;
                    for (int s = -1; s <= 1; s += 2) frame.Box(new Vector3(s * 3.12f, floor + 4.2f, z), new Vector3(0.3f, 5.2f, 0.4f));
                    frame.Box(new Vector3(0f, floor + 7.72f, z), new Vector3(4.6f, 0.3f, 0.4f));
                }
                for (int s = -1; s <= 1; s += 2)
                {
                    trim.Box(new Vector3(s * 3.24f, floor + 1.7f, mid), new Vector3(0.22f, 0.24f, 9.6f));
                    frame.Box(new Vector3(s * 2.9f, floor + 0.85f, mid), new Vector3(0.36f, 1.2f, 10f));
                }
                Kitbash.Of("HyperFalcon_Vents").Fill(3f, 0.6f, 3f).Coat(dark).Put(h, new Vector3(0f, floor + 7.9f, mid));
                for (int w = 0; w < 4; w++) for (int s = -1; s <= 1; s += 2) Part(h, "Wheel", MeshKit.Prism(12, 0.95f, 0.8f), dark, new Vector3(s * 2.5f, floor + 0.75f, mid - 3.9f + w * 2.6f), new Vector3(0f, 90f, 0f), Vector3.one);
                // Bellows between the hulls.
                for (int k = 0; k < 3; k++) frame.Box(new Vector3(0f, floor + 3.6f, mid + 5.5f + k * 0.5f), new Vector3(3.6f - k % 2 * 0.6f, 4f - k % 2 * 0.6f, 0.3f));
            }
            for (int w = 0; w < 2; w++) for (int s = -1; s <= 1; s += 2) Part(h, "Wheel", MeshKit.Prism(12, 1f, 0.9f), dark, new Vector3(s * 2.55f, floor + 0.75f, 9f + w * 2.7f), new Vector3(0f, 90f, 0f), Vector3.one);
            // Drives at the stern, stacked two by two.
            const float stern = -17.2f;
            for (int k = 0; k < 4; k++)
            {
                var at = new Vector3(k % 2 * 2.6f - 1.3f, floor + 3f + k / 2 * 2.7f, stern);
                Hull(body, at, new Vector4(-1.7f, 1.15f, 1.15f, 0.5f), new Vector4(-0.9f, 0.9f, 0.9f, 0.4f), new Vector4(0.4f, 1.1f, 1.1f, 0.5f));
                Part(h, "Drive", MeshKit.Prism(8, 0.85f, 0.1f), red, at + Vector3.back * 1.75f, Vector3.zero, Vector3.one);
            }
            for (int s = -1; s <= 1; s += 2)
            {
                tail.Box(new Vector3(s * 2.9f, floor + 7.4f, stern + 0.6f), new Vector3(0.3f, 0.3f, 0.2f)).Box(new Vector3(s * 2.9f, floor + 1.5f, stern + 0.6f), new Vector3(0.9f, 0.25f, 0.2f));
                head.Box(new Vector3(s * 1.5f, floor + 2.7f, 14.65f), new Vector3(0.9f, 0.34f, 0.2f));
            }
            head.Box(new Vector3(0f, floor + 5.75f, 11.45f), new Vector3(2.6f, 0.2f, 0.5f));
            Put(h, "Hull", body, i % 4 == 1 ? rust : armour);
            Put(h, "Frames", frame, dark);
            Put(h, "Side Lamps", trim, lamp);
            Put(h, "Tail Lamps", tail, red);
            Put(h, "Headlamps", head, cold);
            Weld(h);
            MeshRenderer flare = Glow(t, new Vector3(x, floor + (toward ? 2.7f : 4.4f), toward ? -15.4f : -19.4f), Vector3.zero, toward ? new Vector2(13f, 6f) : new Vector2(15f, 13f));
            MeshRenderer wash = Glow(t, new Vector3(x, Road + 0.5f, toward ? -22f : -24f), new Vector3(90f, 0f, 0f), new Vector2(11f, 20f));
            Item it = Aim(Stream(t, new Vector3(0f, 0f, Back + (i + 0.5f) * Span / 8f), default, toward ? 1.55f : 0.5f));
            Light(it, flare, toward ? 0.7f : 0.9f);
            Light(it, wash, 0.4f);
        }

        /// <summary>What the slots in the roof show: another road crossing over, on its own trusses, and another over that.</summary>
        void Overdeck(int i)
        {
            Transform t = Node("Deck Above", Vector3.zero), d = Joint(t, new Vector3(0f, 25.4f + 2.6f * Hash(i, 1) + (i % 2) * 20f, 0f));
            d.localRotation = Quaternion.Euler(0f, 70f * (Hash(i, 2) - 0.5f), 5f * (Hash(i, 3) - 0.5f));
            Span1(d, i, 84f, false);
            Weld(d);
            Stand(t, (i + Hash(i, 4)) * Span / 7f);
        }

        /// <summary>A bridge lying along x: a road on two deep trusses, with rails, lamps and pipes.</summary>
        void Span1(Transform on, int seed, float length, bool line)
        {
            var truss = new Sculpt();
            var deck = new Sculpt();
            var lights = new Sculpt();
            const float wide = 4f, deep = 3.6f;
            int bays = Mathf.RoundToInt(length / 6f);
            deck.Box(new Vector3(0f, 0.3f, 0f), new Vector3(length, 0.6f, wide * 2f)).Box(new Vector3(0f, 0.7f, -wide), new Vector3(length, 0.9f, 0.35f)).Box(new Vector3(0f, 0.7f, wide), new Vector3(length, 0.9f, 0.35f));
            for (int s = -1; s <= 1; s += 2)
            {
                float z = s * (wide - 0.6f);
                truss.Box(new Vector3(0f, -deep, z), new Vector3(length, 0.6f, 0.7f)).Box(new Vector3(0f, -0.2f, z), new Vector3(length, 0.5f, 0.8f));
                for (int k = 0; k < bays; k++)
                {
                    float a = (k / (float)bays - 0.5f) * length, b = a + length / bays;
                    truss.Beam(new Vector3(a, -deep, z), new Vector3(a, 0f, z), 0.34f);
                    if (k % 2 == 0) truss.Beam(new Vector3(a, -deep, z), new Vector3(b, 0f, z), 0.4f); else truss.Beam(new Vector3(a, 0f, z), new Vector3(b, -deep, z), 0.4f);
                    if (s > 0 && k % 2 == 0) truss.Beam(new Vector3(a, -deep, -z), new Vector3(b, -deep, z), 0.28f);
                    if (s < 0 && k % 3 == seed % 3) lights.Box(new Vector3(a, -deep - 0.4f, z), new Vector3(1.4f, 0.24f, 0.4f));
                }
            }
            for (int k = 0; k < 3; k++) truss.Tube(new[] { new Vector3(-length * 0.5f, -1.2f - k * 0.6f, -wide - 0.3f), new Vector3(length * 0.5f, -1.2f - k * 0.6f, -wide - 0.3f) }, new[] { 0.22f, 0.22f }, 6);
            Put(on, "Deck", deck, line ? steel : stone);
            Put(on, "Truss", truss, seed % 3 == 0 ? rust : dark);
            Put(on, "Bridge Lamps", lights, line && seed % 2 == 0 ? cold : warm);
        }

        /// <summary>The gate of the Line: a battered wall across the end of the road, two bastions, blast doors drawn back, and guns.</summary>
        Transform Gate()
        {
            Transform end = Node("Line Gate", Vector3.zero);
            end.localScale = Vector3.one * 0.62f;       // all of it has to stand between the road and the soffit
            var far = new Material[FarTones];
            for (int i = 0; i < FarTones; i++)
            {
                float u = i / (FarTones - 1f);
                far[i] = Distant(t => Color.Lerp(Color.Lerp(t.Background, t.Fog, 0.35f + 0.5f * u), Color.Lerp(t.Rock, t.Accent, 0.55f), u * u * 0.85f));
            }
            Material light = Distant(t => t.Accent * 1.7f), inner = Distant(t => Color.Lerp(t.Background, t.Accent, 0.42f)), warn = Distant(t => new Color(1.7f, 0.2f, 0.12f));
            var kit = new MeshKit[FarTones];
            for (int i = 0; i < FarTones; i++) kit[i] = new MeshKit();
            void Plate(int tone, float x0, float x1, float y0, float y1, float z, float back = 0f) => kit[Mathf.Clamp(tone, 0, FarTones - 1)].Quad(new Vector3(x0, y0, z), new Vector3(x1, y0, z), new Vector3(x1, y1, z + back), new Vector3(x0, y1, z + back), Vector3.back);
            // The curtain wall in courses of plate, brightest where the lamps along its foot reach.
            const float ground = -17f;
            for (int c = -14; c < 14; c++)
                for (int r = 0; r < 11; r++)
                {
                    float x = c * 6f, y = ground + r * 5f;
                    if (Mathf.Abs(x + 3f) < 15f && y < 14f) continue;
                    Plate((int)(3.4f - r * 0.32f + 1.5f * (Hash(c, r) - 0.5f)), x + 0.12f, x + 5.88f, y + 0.12f, y + 4.88f, 2f);
                }
            Plate(0, -90f, 90f, ground, 60f, 3f);
            for (int s = -1; s <= 1; s += 2)
            {
                // A bastion in three tiers, each set back, each with ribs, a parapet and a slit.
                float[] low = { ground, 1f, 13f }, top = { 1f, 13f, 23f }, outer = { 42f, 38f, 33f }, inside = { 16f, 17.5f, 19.5f };
                for (int k = 0; k < 3; k++)
                {
                    float z = -12f + k * 3.6f;
                    const int bays = 7;
                    for (int b = 0; b < bays; b++)
                    {
                        float x0 = Mathf.Lerp(inside[k], outer[k], b / (float)bays), x1 = Mathf.Lerp(inside[k], outer[k], (b + 1f) / bays);
                        int tone = b == 0 ? 4 : 3 - b / 3;
                        Plate(tone, s * x0, s * (x1 - 0.7f), low[k], low[k] + (top[k] - low[k]) * 0.55f, z, 1.2f);
                        Plate(tone - 1, s * x0, s * (x1 - 0.7f), low[k] + (top[k] - low[k]) * 0.55f, top[k], z + 1.2f, 0.8f);
                        Plate(Mathf.Min(5, tone + 1), s * (x1 - 0.7f), s * x1, low[k], top[k], z - 0.6f, 1.6f);
                        Plate(1, s * x0, s * x1, top[k], top[k] + (b % 2 == 0 ? 2f : 1.1f), z + 1f);
                    }
                    Part(end, "Slit", MeshKit.Box(Vector3.one), light, new Vector3(s * (inside[k] + outer[k]) * 0.5f, top[k] - 2.4f, z + 0.6f), Vector3.zero, new Vector3((outer[k] - inside[k]) * 0.62f, 0.4f, 0.2f));
                    // The gun box on it: a hood with two barrels, on a pivot of its own.
                    Transform gun = Joint(end, new Vector3(s * Mathf.Lerp(inside[k], outer[k], 0.42f), top[k] - 6f, z - 1f));
                    var hood = new MeshKit();
                    Hull(hood, Vector3.zero, new Vector4(-3f, 2.1f, 1.3f, 0.5f), new Vector4(-2.4f, 2.8f, 1.9f, 0.7f), new Vector4(2f, 3.1f, 2.2f, 0.7f));
                    var barrels = new Sculpt();
                    for (int b = -1; b <= 1; b += 2) barrels.Tube(new[] { new Vector3(b * 1.05f, -0.2f, -2.4f), new Vector3(b * 1.05f, -0.2f, -8f), new Vector3(b * 1.05f, -0.2f, -8f), new Vector3(b * 1.05f, -0.2f, -9.4f) }, new[] { 0.42f, 0.32f, 0.55f, 0.55f }, 8);
                    Put(gun, "Gun Hood", hood, far[2]);
                    Put(gun, "Barrels", barrels, far[0]);
                    Part(gun, "Gun Lamp", MeshKit.Octa(0.35f, 0.35f, 0.2f), warn, new Vector3(0f, 1.5f, -3f), Vector3.zero, Vector3.one);
                    now.Guns.Add(gun);
                }
                // The door on this side, run back in its track, its edge striped.
                for (int k = 0; k < 6; k++) Plate(k % 2 == 0 ? 5 : 0, s * 11.6f, s * 13f, ground + k * 5f, ground + (k + 1f) * 5f, -5f);
                Plate(2, s * 13f, s * 17f, ground, 13f, -4.6f);
            }
            // The mouth: frames of light going away down the tunnel.
            Plate(0, -13f, 13f, ground, 13f, 1.6f);
            var mouth = new Sculpt();
            for (int k = 0; k < 5; k++)
            {
                float w = 10.6f * Mathf.Pow(0.72f, k), h = 12f * Mathf.Pow(0.72f, k), y = -2f - 2.6f * (1f - Mathf.Pow(0.72f, k)), thick = 0.5f * Mathf.Pow(0.75f, k), z = 1.3f - k * 0.05f;
                mouth.Box(new Vector3(-w, y, z), new Vector3(thick, h * 2f, 0.1f)).Box(new Vector3(w, y, z), new Vector3(thick, h * 2f, 0.1f)).Box(new Vector3(0f, y + h, z), new Vector3(w * 2f, thick, 0.1f));
            }
            Put(end, "Mouth", mouth, inner);
            // Over it a lintel, the clearance lamps in a row, and its name.
            for (int k = 0; k < 9; k++) Plate(k % 2 == 0 ? 4 : 3, -18f + k * 4f, -14.2f + k * 4f, 13f, 21.5f, -8f, 1f);
            Plate(1, -19f, 19f, 21.5f, 23f, -8.6f);
            var row = new Sculpt();
            for (int k = -5; k <= 5; k++) row.Box(new Vector3(k * 2.4f, 13.5f, -8.6f), new Vector3(1.3f, 0.6f, 0.2f));
            Put(end, "Clearance Lamps", row, light);
            Word(end, "LINE 12", new Vector3(0f, 17.8f, -8.9f), 0.5f, light);
            for (int i = 0; i < FarTones; i++) Put(end, "Gate", kit[i], far[i]);
            for (int k = 0; k < 2; k++) now.Beams.Add(Glow(end, new Vector3(k * 60f - 30f, 25f, -14f), Vector3.zero, new Vector2(9f, 74f)));
            now.Beams.Add(Glow(end, new Vector3(0f, -3f, -14f), Vector3.zero, new Vector2(60f, 44f)));
            return end;
        }

        // ================================================================ 83: the lid off

        void Well()
        {
            for (int i = 0; i < 24; i++) Shelf(i);
            for (int i = 0; i < 14; i++) Tower(i);
            for (int i = 0; i < 13; i++) Bridge(i);
            for (int i = 0; i < 7; i++)
            {
                // Light coming up between the decks.
                Transform t = Node("Light Below", Vector3.zero);
                MeshRenderer r = Glow(t, new Vector3(50f * (Hash(i, 5) - 0.5f), -58f, 0f), Vector3.zero, new Vector2(110f, 78f));
                Light(Stream(t, new Vector3(0f, 0f, Back + (i + 0.5f) * Span / 7f)), r, 0.13f, true);
            }
            Pit();
        }

        /// <summary>The end of a deck, cut off beside the well: rails, lamps, joists, pipes under it, and stairs down to the next.</summary>
        void Shelf(int i)
        {
            float side = i % 2 * 2f - 1f, y = Mathf.Lerp(-19f, 21f, Mathf.Repeat(i * 0.382f + 0.1f, 1f)), run = 13f + 9f * Hash(i, 10), wide = 12f + 6f * Hash(i, 11), z0 = -run * 0.5f;
            float near = Mathf.Max(15.2f + 3.6f * Hash(i, 12), Mathf.Abs(y) < 1f ? 16f : 0f);
            Transform t = Node("Deck End", Vector3.zero);
            Vector3 P(float x, float up, float z) => new Vector3(side * (near + x), y + up, z0 + z);
            var slab = new Sculpt();
            var iron = new Sculpt();
            var pipe = new Sculpt();
            var lights = new Sculpt();
            slab.Box(P(wide * 0.5f, 0f, run * 0.5f), new Vector3(wide, 0.7f, run)).Box(P(wide * 0.5f, 0.42f, run * 0.5f), new Vector3(wide - 1.2f, 0.16f, run - 1.2f));
            // Edge channels, and joists showing under it.
            iron.Box(P(0.1f, -0.15f, run * 0.5f), new Vector3(0.4f, 1.3f, run + 0.4f)).Box(P(wide * 0.5f, -0.15f, 0f), new Vector3(wide, 1.3f, 0.4f)).Box(P(wide * 0.5f, -0.15f, run), new Vector3(wide, 1.3f, 0.4f));
            int joists = Mathf.RoundToInt(run / 2.2f);
            for (int k = 0; k <= joists; k++) iron.Box(P(wide * 0.5f, -0.8f, run * k / joists), new Vector3(wide, 0.9f, 0.24f));
            // Two brackets back to whatever holds it up.
            for (int k = 0; k < 2; k++)
            {
                float z = run * (0.22f + 0.56f * k);
                iron.Beam(P(2f, -1f, z), P(wide * 0.95f, -7.5f, z), 0.55f).Beam(P(wide * 0.45f, -1f, z), P(wide * 0.52f, -4f, z), 0.35f).Beam(P(wide * 0.95f, 0f, z), P(wide * 0.95f, -9f, z), 0.7f);
            }
            int posts = Mathf.RoundToInt(run / 1.6f);
            for (int k = 0; k <= posts; k++)
            {
                float z = run * k / posts;
                iron.Beam(P(0.25f, 0.3f, z), P(0.25f, 1.6f, z), 0.1f);
                if (k % 4 == 1) { iron.Beam(P(0.3f, 0.3f, z), P(0.3f, 3f, z), 0.14f).Beam(P(0.3f, 3f, z), P(1.4f, 3.15f, z), 0.12f); lights.Box(P(1.3f, 3f, z), new Vector3(0.9f, 0.14f, 0.3f)); }
            }
            for (int h = 1; h <= 3; h++) iron.Beam(P(0.25f, 0.4f + h * 0.4f, 0f), P(0.25f, 0.4f + h * 0.4f, run), 0.06f).Beam(P(0.25f, 0.4f + h * 0.4f, 0f), P(wide, 0.4f + h * 0.4f, 0f), 0.06f);
            for (int k = 0; k < 3; k++) pipe.Tube(new[] { P(1.6f + k, -1.6f - 0.2f * k, -3f), P(1.6f + k, -1.6f - 0.2f * k, run * 0.8f), P(1.9f + k, -2.4f, run * 0.92f), P(2f + k, -12f - 2f * k, run * 0.95f) }, new[] { 0.3f - 0.05f * k, 0.3f - 0.05f * k, 0.3f - 0.05f * k, 0.3f - 0.05f * k }, 7);
            if (i % 3 == 0)
            {
                // A flight down along the outer side, back under the deck.
                for (int k = 0; k < 14; k++) iron.Box(P(wide * 0.6f, -0.6f - k * 0.45f, -0.4f - k * 0.55f), new Vector3(1.8f, 0.12f, 0.6f));
                for (int s = -1; s <= 1; s += 2) iron.Beam(P(wide * 0.6f + s * 0.95f, -0.4f, -0.2f), P(wide * 0.6f + s * 0.95f, -6.8f, -7.8f), 0.3f).Beam(P(wide * 0.6f + s * 0.95f, 0.8f, -0.2f), P(wide * 0.6f + s * 0.95f, -5.6f, -7.8f), 0.08f);
            }
            else if (i % 3 == 1)
            {
                // A plant room set back on it: shutters, vents, one amber lamp.
                var room = new MeshKit();
                Column(room, P(wide * 0.68f, 0f, run * 0.5f), new Vector4(0.4f, 3f, 3.6f, 0.4f), new Vector4(3.6f, 3f, 3.6f, 0.4f), new Vector4(3.8f, 3.3f, 3.9f, 0.4f), new Vector4(4.3f, 3.3f, 3.9f, 0.4f), new Vector4(5f, 2.4f, 3f, 0.4f));
                Put(t, "Plant Room", room, armour);
                for (int k = 0; k < 6; k++) iron.Box(P(wide * 0.68f - 3.05f, 1f + k * 0.38f, run * 0.5f), new Vector3(0.12f, 0.14f, 4f));
                Kitbash.Of("HyperFalcon_Vents").Fill(2.6f, 0.7f, 3f).Coat(dark).Put(t, P(wide * 0.68f, 5.2f, run * 0.5f));
            }
            Put(t, "Slab", slab, steel);
            Put(t, "Ironwork", iron, i % 4 == 2 ? rust : dark);
            Put(t, "Pipes", pipe, i % 2 == 0 ? rust : steel);
            bool cool = i % 3 != 1;
            Put(t, "Deck Lamps", lights, cool ? cold : warm);
            MeshRenderer wet = Glow(t, P(3f, 0.62f, run * 0.5f), new Vector3(90f, 0f, 0f), new Vector2(7f, run * 0.95f));
            Light(Stand(t, (i + 0.5f) * Span / 24f), wet, 0.32f, cool);
        }

        /// <summary>An armoured tower going down into the light and up into the dark: stepped, ribbed, with slits and never a window.</summary>
        void Tower(int i, float farther = 0f)
        {
            float side = i % 2 * 2f - 1f, x = side * (34f + farther + 5f * (i / 2 % 2) * 2.6f + 5f * Hash(i, 20)), broad = 6f + 3f * Hash(i, 21), deep = 6f + 2.5f * Hash(i, 22), top = 34f + 40f * Hash(i, 23), cut = 1.5f;
            Transform t = Node("Tower", Vector3.zero);
            var body = new MeshKit();
            var foot = new MeshKit();
            var rib = new Sculpt();
            var slits = new Sculpt();
            var at = new Vector3(x, 0f, 0f);
            Column(foot, at, new Vector4(-86f, broad * 1.5f, deep * 1.5f, cut), new Vector4(-52f, broad * 1.35f, deep * 1.35f, cut), new Vector4(-49f, broad * 1.12f, deep * 1.12f, cut), new Vector4(-22f, broad * 1.1f, deep * 1.1f, cut));
            float y = -22f, w = broad, d = deep;
            var cuts = new List<Vector4>();
            for (int k = 0; y < top; k++)
            {
                // Each stage of it: a plinth, a shaft, a heavy cornice, and the next set in a little.
                float h = 13f + 9f * Hash(i * 9 + k, 24);
                cuts.Add(new Vector4(y, w * 1.1f, d * 1.1f, cut)); cuts.Add(new Vector4(y + 1.4f, w * 1.1f, d * 1.1f, cut)); cuts.Add(new Vector4(y + 2f, w, d, cut));
                cuts.Add(new Vector4(y + h - 1.6f, w * 0.97f, d * 0.97f, cut)); cuts.Add(new Vector4(y + h - 0.8f, w * 1.12f, d * 1.12f, cut)); cuts.Add(new Vector4(y + h, w * 1.12f, d * 1.12f, cut));
                int bays = 4;
                for (int b = 0; b <= bays; b++) rib.Box(new Vector3(x + Mathf.Lerp(-w + cut, w - cut, b / (float)bays), y + h * 0.5f, -d - 0.1f), new Vector3(0.6f, h - 3f, 0.7f)).Box(new Vector3(x - side * (w + 0.1f), y + h * 0.5f, Mathf.Lerp(-d + cut, d - cut, b / (float)bays)), new Vector3(0.7f, h - 3f, 0.6f));
                for (int r = 0; r < 3; r++)
                    for (int b = 0; b < bays; b++)
                    {
                        if (Hash(i * 40 + k * 12 + r * 4 + b, 25) > 0.42f) continue;
                        float up = y + 3.6f + r * (h - 6f) / 2.4f, u = (b + 0.5f) / bays;
                        slits.Box(new Vector3(x + Mathf.Lerp(-w + cut, w - cut, u), up, -d - 0.12f), new Vector3((w - cut) * 0.3f, 0.26f, 0.16f));
                        if (b % 2 == r % 2) slits.Box(new Vector3(x - side * (w + 0.12f), up, Mathf.Lerp(-d + cut, d - cut, u)), new Vector3(0.16f, 0.26f, (d - cut) * 0.3f));
                    }
                y += h; w *= 0.86f; d *= 0.88f;
            }
            Skin(body, System.Array.ConvertAll(cuts.ToArray(), c => System.Array.ConvertAll(Eight(c.y, c.z, c.w), p => at + new Vector3(p.x, c.x, p.y))));
            // A bundle of pipes down its corner, and masts on the roof.
            for (int k = 0; k < 4; k++) rib.Tube(new[] { new Vector3(x + side * (broad * 0.2f + k * 0.9f), top * 0.5f, -deep - 1f), new Vector3(x + side * (broad * 0.2f + k * 0.9f), -60f, -deep * 1.3f - 1f) }, new[] { 0.32f, 0.36f }, 6);
            for (int k = 0; k < 3; k++) rib.Beam(new Vector3(x + (k - 1) * w * 0.5f, y - 0.5f, 0f), new Vector3(x + (k - 1) * w * 0.5f, y + 6f + 4f * Hash(i, k + 26), 0f), 0.3f);
            Put(t, "Tower", body, armour);
            Put(t, "Tower Foot", foot, pale);
            Put(t, "Ribs", rib, dark);
            Put(t, "Slits", slits, i % 3 == 0 ? warm : cold);
            Stand(t, (i + 0.5f * Hash(i, 29)) * Span / 14f);
        }

        /// <summary>A deck right across the well, above you or below, at its own angle. Trains run only on those well away from the lane.</summary>
        void Bridge(int i)
        {
            bool under = i % 5 < 3;
            float off = 23f + 34f * Hash(i, 30);
            Transform t = Node("Crossing Deck", Vector3.zero), d = Joint(t, new Vector3(0f, under ? -off : off + 2f, 0f));
            d.localRotation = Quaternion.Euler(0f, 80f * (Hash(i, 31) - 0.5f), 9f * (Hash(i, 32) - 0.5f));
            const float length = 210f;
            Span1(d, i, length, i % 2 == 0);
            Weld(d);
            Item it = Stand(t, (i + 0.5f) * Span / 13f);
            if (i % 2 != 0 || off < 27f) return;
            Transform train = Joint(d, Vector3.zero);
            var car = new MeshKit();
            var trim = new Sculpt();
            var glow = new Sculpt();
            for (int c = 0; c < 5; c++)
            {
                float x = (c - 2) * 10.4f;
                Skin(car, System.Array.ConvertAll(new[] { new Vector4(-4.9f, 1.3f, 1.5f, 0.5f), new Vector4(-4.5f, 1.6f, 1.9f, 0.6f), new Vector4(4.5f, 1.6f, 1.9f, 0.6f), new Vector4(4.9f, 1.3f, 1.5f, 0.5f) }, k => System.Array.ConvertAll(Eight(k.y, k.z, k.w), p => new Vector3(x + k.x, 3f + p.y, p.x))));
                for (int s = -1; s <= 1; s += 2)
                {
                    trim.Box(new Vector3(x, 1.3f, s * 1.3f), new Vector3(7.6f, 0.7f, 0.5f));
                    for (int w = 0; w < 4; w++) glow.Box(new Vector3(x - 3.2f + w * 2.1f, 3.5f, s * 1.62f), new Vector3(1.6f, 0.5f, 0.08f));
                }
                trim.Box(new Vector3(x, 5.05f, 0f), new Vector3(5f, 0.35f, 1.6f)).Box(new Vector3(x + 5.2f, 2.8f, 0f), new Vector3(0.8f, 2f, 1.9f));
            }
            Put(train, "Cars", car, steel);
            Put(train, "Bogies", trim, dark);
            Put(train, "Train Windows", glow, warm);
            for (int s = -1; s <= 1; s += 2) Part(train, "Headlamp", MeshKit.Octa(0.35f, 0.35f, 0.35f), s > 0 == (i % 4 == 0) ? cold : red, new Vector3(s * 25.8f, 2.6f, 0f), Vector3.zero, Vector3.one);
            now.Trains.Add(new Train { T = train, Pace = (i % 4 == 0 ? 1f : -1f) * (17f + 8f * Hash(i, 33)), Seed = 210f * Hash(i, 34) });
        }

        /// <summary>The Pit: the whole well going down to its light, which stands up through it with the city's decks black across.</summary>
        void Pit()
        {
            Transform end = now.End = Node("The Pit", Vector3.zero);
            var far = new Material[FarTones];
            for (int i = 0; i < FarTones; i++)
            {
                float u = i / (FarTones - 1f);
                far[i] = Distant(t => Color.Lerp(Color.Lerp(t.Background * 0.8f, t.Fog, 0.25f + 0.75f * u), Color.Lerp(t.Fog, t.Accent, 0.6f), u * u * 0.9f));
            }
            var beam = new Material[FarTones];
            for (int i = 0; i < FarTones; i++)
            {
                float u = i / (FarTones - 1f);
                beam[i] = Distant(t => Color.Lerp(Color.Lerp(t.Fog, t.Accent, 0.12f), Color.Lerp(t.Accent, Color.white, 0.5f) * 1.25f, u * u));
            }
            Material black = Distant(t => t.Background * 0.7f), spark = Distant(t => Color.Lerp(t.Accent, Color.white, 0.3f) * 1.1f), amber = Distant(t => new Color(1.2f, 0.62f, 0.25f));
            const float foot = -74f, step = 5.2f;
            const int rows = 29;
            var light = new MeshKit[FarTones];
            var wall = new MeshKit[FarTones];
            for (int i = 0; i < FarTones; i++) { light[i] = new MeshKit(); wall[i] = new MeshKit(); }
            float Gap(int r, int side) => 13f + 7f * Hash(r, side + 40) + 0.05f * (foot + r * step + 74f);
            var bars = new Sculpt();
            var dots = new Sculpt();
            var few = new Sculpt();
            for (int r = 0; r < rows; r++)
            {
                float y0 = foot + r * step, y1 = y0 + step, up = r / (rows - 1f);
                // The light: whitest at its heart and at the bottom.
                float[] wide = { 30f, 15f, 9.5f, 5f };
                for (int k = 0; k < wide.Length; k++)
                    light[Mathf.Clamp((int)((1.05f - up) * (1.6f + k * 1.25f)), 0, FarTones - 1)].Quad(new Vector3(-wide[k], y0, 9f - k), new Vector3(wide[k], y0, 9f - k), new Vector3(wide[k], y1, 9f - k), new Vector3(-wide[k], y1, 9f - k), Vector3.back);
                for (int side = -1; side <= 1; side += 2)
                {
                    // Either side of it the stacked levels, end on: dark slabs, and between them rooms that catch the light.
                    float gap = Gap(r, side), x = gap;
                    for (int c = 0; c < 9; c++)
                    {
                        float next = x + 3f + c * 2.2f + 3f * Hash(r * 9 + c, side + 42), near = Mathf.Exp(-(x - gap) / 13f) * (1.1f - 0.75f * up);
                        wall[Mathf.Clamp((int)((near + 0.3f * (Hash(r * 9 + c, side + 44) - 0.5f)) * FarTones), 0, FarTones - 1)].Quad(new Vector3(side * x, y0, 0f), new Vector3(side * next, y0, 0f), new Vector3(side * next, y1, 0f), new Vector3(side * x, y1, 0f), Vector3.back);
                        if (Hash(r * 9 + c, side + 46) > 0.62f) (Hash(c, r + 47) > 0.7f ? few : dots).Box(new Vector3(side * (x + next) * 0.5f, y0 + step * 0.45f, -0.6f), new Vector3((next - x) * 0.4f, 0.32f, 0.1f));
                        x = next;
                    }
                    bars.Box(new Vector3(side * (gap + 45f - 2f * Hash(r, side + 48)), y0, -0.8f), new Vector3(94f, 0.9f + 0.8f * Hash(r, side + 49), 1f));
                    if (r % 3 == 1) bars.Beam(new Vector3(side * (gap - 1f), y0, -0.8f), new Vector3(side * (gap + 9f), y0 - step * 1.6f, -0.8f), 0.8f);
                }
            }
            // Bridges over the light, black against it, each on a truss.
            for (int k = 0; k < 6; k++)
            {
                float y = new[] { -46f, -29f, -15f, 9f, 24f, 45f }[k], tilt = 7f * (Hash(k, 50) - 0.5f), deep = 2.2f + 1.4f * Hash(k, 51);
                Vector3 a = new Vector3(-30f, y - tilt, -2f - k * 0.3f), b = new Vector3(30f, y + tilt, -2f - k * 0.3f), down = Vector3.down * deep;
                bars.Beam(a, b, 1.1f).Beam(a + down, b + down, 0.6f);
                const int bays = 14;
                for (int j = 0; j < bays; j++) { Vector3 p = Vector3.Lerp(a, b, j / (float)bays), q = Vector3.Lerp(a, b, (j + 1f) / bays); bars.Beam(j % 2 == 0 ? p : p + down, j % 2 == 0 ? q + down : q, 0.4f); }
            }
            for (int i = 0; i < FarTones; i++) { Put(end, "Pit Light", light[i], beam[i]); Put(end, "Levels", wall[i], far[i]); }
            Put(end, "Decks", bars, black);
            Put(end, "Lights", dots, spark);
            Put(end, "Lights", few, amber);
            now.FarTrain = Joint(end, Vector3.zero);
            var cars = new Sculpt();
            var panes = new Sculpt();
            for (int c = 0; c < 4; c++) { cars.Box(new Vector3(c * 5.4f, 1.5f, 0f), new Vector3(5f, 2f, 0.6f)); panes.Box(new Vector3(c * 5.4f, 1.7f, -0.4f), new Vector3(4f, 0.45f, 0.1f)); }
            Put(now.FarTrain, "Far Train", cars, black);
            Put(now.FarTrain, "Far Train Windows", panes, amber);
            now.Beams.Add(Glow(end, new Vector3(0f, -34f, -6f), Vector3.zero, new Vector2(64f, 150f)));
            now.Beams.Add(Glow(end, new Vector3(0f, -64f, -7f), Vector3.zero, new Vector2(150f, 74f)));
        }

        // ---------------------------------------------------------------- motion

        static float Seen(float z) => Ease(114f, 72f, z) * Ease(-13f, 6f, z);

        protected override void Live(float dt, float speed)
        {
            foreach (Soft s in now.Lights) Look.Fade(s.R, Hue(s.It.Home, s.Cool) * (s.Strength * Seen(s.It.Pos.z)), Color.black, 0.999f);
            foreach (Train t in now.Trains)
            {
                // On from one end of its deck to the other, both ends far outside the view.
                float x = Mathf.Repeat(t.Seed + t.Pace * Clock, 270f) - 135f;
                t.T.localPosition = new Vector3(x, 0f, 0f);
                t.T.gameObject.SetActive(Mathf.Abs(x) < 104f);
            }
            Falling();
            if (now.Open)
            {
                Horizon(now.End, FarOff);
                float u = Mathf.Repeat(Clock / 16f, 1f), tilt = 7f * (Hash(3, 50) - 0.5f), x = Mathf.Lerp(-48f, 32f, u);
                now.FarTrain.localPosition = new Vector3(x, 9.6f + tilt * x / 30f, -1.6f);
                now.FarTrain.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(tilt, 30f) * Mathf.Rad2Deg);
                Look.Fade(now.Beams[0], chill * 0.3f, Color.black, 0.999f);
                Look.Fade(now.Beams[1], chill * 0.5f, Color.black, 0.999f);
                return;
            }
            Beyond();
            float sight = Sight(now.Run[0]);
            for (int i = 0; i < now.Guns.Count; i++)
            {
                // Each holds an aim, then swings to the next.
                float t = Clock / 3.4f + i * 0.37f;
                int beat = (int)t;
                float swing = Ease(0f, 0.28f, t - beat);
                now.Guns[i].localRotation = Quaternion.Euler(Mathf.Lerp(Dip(i, beat), Dip(i, beat + 1), swing), Mathf.Lerp(Turn(i, beat), Turn(i, beat + 1), swing), 0f);
            }
            for (int i = 0; i < 2; i++)
            {
                float side = i * 2f - 1f;
                Transform b = now.Beams[i].transform;
                b.localRotation = Quaternion.Euler(0f, 0f, side * (52f + 20f * Mathf.Sin(Clock * 0.42f + i)));
                b.localPosition = new Vector3(side * 26f, 22f, -14f);
                Look.Fade(now.Beams[i], sodium * (0.22f * sight), Color.black, 0.999f);
            }
            Look.Fade(now.Beams[2], sodium * (0.26f * sight), Color.black, 0.999f);
        }
        static float Turn(int i, int beat) => 34f * (Hash(i, beat % 50 + 60) - 0.5f) + (i < 3 ? 12f : -12f);
        static float Dip(int i, int beat) => -4f * Hash(i, beat % 50 + 120);
    }
}
