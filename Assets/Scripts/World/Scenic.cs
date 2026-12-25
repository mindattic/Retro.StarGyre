using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// The base for the scenery of stages 80, 82, 88, 93 and 100 (RSG-T91): things streaming past along the rail, wrapping round at
    /// whichever end they leave, plus landmarks that hold still far ahead. Scenery never collides, so all of it stays
    /// well outside the ring and is kept dim beside the red-edged things that do.
    /// </summary>
    public abstract partial class Scenic : MonoBehaviour
    {
        protected internal const float Back = Tunnel.CameraZ - 14f, Front = 190f, Span = Front - Back;

        protected internal sealed class Item
        {
            public Transform T;
            public Vector3 Pos, Spin;
            public float Mul = 1f;
            /// <summary>For its far shape (RSG-T216): since when it has been where it is, and whether it comes back somewhere else.</summary>
            public float Born = -9f;
            public bool Restless;
            /// <summary>The district it belongs to, or null (RSG-T252).</summary>
            internal District Home;
            internal FarShapes.Piece[] Pieces;
        }

        protected Railscape Rail;
        protected readonly List<Item> Items = new List<Item>();
        protected float Clock;
        internal IReadOnlyList<Item> Streamed => Items;

        public void Init(Railscape rail)
        {
            Rail = rail;
            Build();
        }

        protected abstract void Build();
        /// <summary>Anything beyond scrolling: landmarks, lights, weather. Runs after the fog is set.</summary>
        protected virtual void Frame(float dt, float speed) { }
        /// <summary>Take the sector's colours, for scenery several sectors share (RSG-T103). Runs each time it is shown.</summary>
        protected virtual void Dress(Theme t)
        {
            float fog = Mathf.Clamp(Mathf.InverseLerp(t.FogStart, t.FogEnd, LandmarkZ - Tunnel.CameraZ), 0f, 0.93f);
            foreach (var kv in distant)
            {
                Color c = kv.Value;
                for (int i = 0; i < 3; i++) c[i] = Mathf.Max(0f, (c[i] - t.Fog[i] * fog) / (1f - fog));
                c.a = 1f;
                kv.Key.SetColor("_BaseColor", c);
            }
        }
        protected const float LandmarkZ = 112f;
        readonly List<KeyValuePair<Material, Color>> distant = new List<KeyValuePair<Material, Color>>();
        /// <summary>A colour for a landmark at LandmarkZ, seen through the haze as it is given: the fog's share is made up beforehand.</summary>
        protected Material Hazed(Color c)
        {
            Material m = SkyDome.Keep(new Material(Look.Glow(Color.white, 1f)));
            distant.Add(new KeyValuePair<Material, Color>(m, c));
            return m;
        }
        /// <summary>A streaming thing has just gone round to the far end again.</summary>
        protected virtual void Wrapped(Item it) { }

        public void Show(bool on)
        {
            gameObject.SetActive(on);
            if (on) { Clock = 0f; Dress(Rail.CurrentTheme); StandIn(); FarShapes.Showing(this); }
        }

        public void Tick(float dt, float speed)
        {
            Clock += dt;
            if (run != null) Travel(dt, speed);
            Theme t = Air(Rail.CurrentTheme);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = t.Fog;
            RenderSettings.fogStartDistance = t.FogStart;
            RenderSettings.fogEndDistance = t.FogEnd;
            if (Juice.I != null) Juice.I.Cam.backgroundColor = t.Background;
            foreach (Item it in Items)
            {
                it.Pos.z -= speed * it.Mul * dt;
                if (it.Pos.z < Back) { it.Pos.z += Span; if (it.Restless) it.Born = Time.time; Round(it); }
                else if (it.Pos.z > Front) { it.Pos.z -= Span; Round(it); }
                it.T.localPosition = it.Pos + Rail.Bend(Mathf.Min(it.Pos.z, 200f));
                if (it.Spin != Vector3.zero) it.T.Rotate(it.Spin * dt, Space.Self);
            }
            Frame(dt, speed);
        }

        void Round(Item it)
        {
            if (it.Home != null) it.T.gameObject.SetActive(Shows(it.Home, it.Pos.z));
            Wrapped(it);
        }

        protected Item Stream(Transform t, Vector3 pos, Vector3 spin = default, float mul = 1f)
        {
            t.SetParent(transform, false);
            var it = new Item { T = t, Pos = pos, Spin = spin, Mul = mul, Home = making };
            Items.Add(it);
            return it;
        }

        protected Item Stream(string name, Mesh mesh, Material mat, Vector3 pos, Vector3 euler, Vector3 scale, Vector3 spin = default, float mul = 1f)
        {
            Transform t = Part(transform, name, mesh, mat, pos, euler, scale);
            return Stream(t, pos, spin, mul);
        }

        protected static Transform Part(Transform parent, string name, Mesh mesh, Material mat, Vector3 pos, Vector3 euler, Vector3 scale)
        {
            Transform t = MeshKit.Child(parent, name, mesh, mat, pos, euler).transform;
            t.localScale = scale;
            return t;
        }

        protected Transform Node(string name, Vector3 pos)
        {
            Transform t = new GameObject(name).transform;
            t.SetParent(transform, false);
            t.localPosition = pos;
            return t;
        }

        /// <summary>Keeps a landmark on the rail's horizon.</summary>
        protected void Horizon(Transform t, float z)
        {
            if (t != landmark) { landmark = t; SkyDome.Landmark(t); }
            t.localPosition = new Vector3(0f, 0f, z) + Rail.Bend(z) * 0.8f;
        }
        Transform landmark;

        protected static Vector3 Around(float angle, float radius, float z) => new Vector3(Mathf.Cos(angle) * radius, Mathf.Sin(angle) * radius, z);
        protected static float AnyZ => Back + Random.value * Span;
        protected static float AnyAngle => Random.value * Tunnel.TwoPi;

        /// <summary>A gear wheel in XY.</summary>
        protected static Mesh Gear(int teeth, float depth)
        {
            var poly = new List<Vector2>();
            for (int i = 0; i < teeth; i++)
                for (int k = 0; k < 4; k++)
                {
                    float a = (i + (k == 0 ? 0f : k == 1 ? 0.18f : k == 2 ? 0.45f : 0.63f)) * Tunnel.TwoPi / teeth;
                    float r = k == 1 || k == 2 ? 1f : 0.82f;
                    poly.Add(new Vector2(Mathf.Cos(a) * r, Mathf.Sin(a) * r));
                }
            return MeshKit.Extrude("gear", poly, depth, 0.2f);
        }
    }

    /// <summary>The Cogworks (stage 80): inside a timekeeping engine the size of a moon, its master wheel turning at the far end.</summary>
    public sealed class Clockwork : Scenic
    {
        static readonly Color Brass = new Color(0.5f, 0.34f, 0.13f), DarkBrass = new Color(0.24f, 0.16f, 0.09f), Glow = new Color(1f, 0.75f, 0.35f);
        Transform face, slow, quick;

        protected override void Build()
        {
            Mesh[] gears = { Gear(12, 0.16f), Gear(18, 0.12f), Gear(26, 0.1f) };
            Material[] metal = { Skins.Of(Surface.Plate, Brass * 1.3f, 4f, 0.1f), Skins.Of(Surface.Plate, DarkBrass * 1.4f, 3f, 0.08f), Skins.Of(Surface.Plate, new Color(0.5f, 0.28f, 0.16f), 5f, 0.08f) };
            for (int i = 0; i < 26; i++)
            {
                // Meshed in pairs: neighbours turn opposite ways.
                float r = Random.Range(5f, 13f), a = i * 2.4f, dir = i % 2 == 0 ? 1f : -1f;
                Transform g = Node("Gear", Vector3.zero);
                Part(g, "Wheel", gears[i % 3], metal[i % 3], Vector3.zero, Vector3.zero, new Vector3(r, r, r * 0.7f));
                Part(g, "Boss", MeshKit.Prism(8, 0.3f, 0.3f), metal[1], new Vector3(0f, 0f, -r * 0.08f), Vector3.zero, new Vector3(r, r, r * 0.6f));
                Part(g, "Pin", MeshKit.Octa(0.5f, 0.5f, 0.3f), Look.Glow(Glow, 1.1f), new Vector3(0f, 0f, -r * 0.2f), Vector3.zero, Vector3.one * (r * 0.14f));
                Stream(g, Around(a, 14.5f + r, Back + (i + 0.5f) * Span / 26f), new Vector3(0f, 0f, dir * 160f / r));
            }
            for (int i = 0; i < 10; i++)
                Stream("Shaft", MeshKit.Prism(8, 1f, 1f), metal[1], Around(i * Tunnel.TwoPi / 10f + 0.3f, 17f, AnyZ), Vector3.zero, new Vector3(1.1f, 1.1f, Random.Range(24f, 40f)));

            // The master wheel: a dark plated drum, twelve driven pistons round it, a furnace at the hub, and two armatures.
            face = Node("Master Wheel", Vector3.zero);
            Material iron = Hazed(new Color(0.055f, 0.038f, 0.028f)), worn = Hazed(new Color(0.34f, 0.23f, 0.12f)), hot = Hazed(new Color(1.2f, 0.48f, 0.15f));
            Part(face, "Drum", MeshKit.Prism(24, 1f, 0.02f), Hazed(new Color(0.19f, 0.13f, 0.08f)), Vector3.zero, Vector3.zero, Vector3.one * 30f);
            Part(face, "Teeth", gears[2], worn, new Vector3(0f, 0f, 1.5f), Vector3.zero, new Vector3(34f, 34f, 8f));
            Part(face, "Inner Wheel", gears[1], worn, new Vector3(0f, 0f, -1.6f), Vector3.zero, new Vector3(12f, 12f, 9f));
            Part(face, "Hub", MeshKit.Prism(8, 1f, 1f), iron, new Vector3(0f, 0f, -3.4f), Vector3.zero, new Vector3(5.4f, 5.4f, 3f));
            Part(face, "Furnace", MeshKit.Prism(8, 1f, 1f), hot, new Vector3(0f, 0f, -5f), Vector3.zero, new Vector3(2.4f, 2.4f, 0.4f));
            for (int i = 0; i < 12; i++)
            {
                float a = i * Tunnel.TwoPi / 12f, turn = a * Mathf.Rad2Deg;
                bool main = i % 3 == 0;
                Part(face, "Cylinder", MeshKit.Box(Vector3.one), iron, Around(a, 25f, -2f), new Vector3(0f, 0f, turn), new Vector3(main ? 9f : 7f, main ? 4.4f : 2.8f, 3f));
                Part(face, "Rod", MeshKit.Box(Vector3.one), worn, Around(a, 18.5f, -2f), new Vector3(0f, 0f, turn), new Vector3(7f, 1f, 1f));
                if (main) Part(face, "Vent", MeshKit.Box(Vector3.one), hot, Around(a, 26f, -3.7f), new Vector3(0f, 0f, turn), new Vector3(4.4f, 0.7f, 0.2f));
            }
            face.localScale = Vector3.one * 0.85f;
            slow = Armature(15f, 3.4f);
            quick = Armature(22f, 2.2f);

            Transform Armature(float length, float width)
            {
                // A tapering girder with a cutter head at one end and its counterweight at the other.
                Transform h = new GameObject("Armature").transform;
                h.SetParent(face, false);
                h.localPosition = new Vector3(0f, 0f, -6f);
                var s = new Sculpt();
                for (int k = -1; k <= 1; k += 2) s.Beam(new Vector3(k * width * 0.5f, -length * 0.3f, 0f), new Vector3(k * width * 0.22f, length, 0f), width * 0.3f);
                for (int k = 0; k < 6; k++)
                {
                    float y = length * (0.12f + 0.15f * k), w = Mathf.Lerp(width * 0.5f, width * 0.22f, 0.3f + 0.12f * k);
                    s.Beam(new Vector3(-w * (k % 2 * 2 - 1), y, 0f), new Vector3(w * (k % 2 * 2 - 1), y + length * 0.13f, 0f), width * 0.16f);
                }
                s.Box(new Vector3(0f, -length * 0.38f, 0f), new Vector3(width * 2.2f, length * 0.22f, 2f)).Box(new Vector3(0f, length, 0f), new Vector3(width * 1.1f, width * 1.5f, 1.6f), Quaternion.Euler(0f, 0f, 45f));
                Part(h, "Girder", s.Done("armature"), iron, Vector3.zero, Vector3.zero, Vector3.one);
                return h;
            }
        }

        protected override void Frame(float dt, float speed)
        {
            Horizon(face, LandmarkZ);
            // The long armature steps with a small overshoot, like a real escapement.
            float step = Mathf.Floor(Clock), k = Mathf.Clamp01((Clock - step) * 7f);
            float over = k < 1f ? Mathf.Sin(k * Mathf.PI) * 0.25f : 0f;
            quick.localRotation = Quaternion.Euler(0f, 0f, -(step + k + over) * 6f);
            slow.localRotation = Quaternion.Euler(0f, 0f, -Clock * 0.5f + 40f);
        }
    }

    /// <summary>The Neon Mile (stage 82): between the towers of a night city, toward a swollen, dying star.</summary>
    public sealed class City : Scenic
    {
        static readonly Color[] Neon = { new Color(1f, 0.15f, 0.6f), new Color(0.2f, 0.9f, 1f), new Color(0.6f, 0.3f, 1f), new Color(1f, 0.6f, 0.15f) };
        Transform sun;

        protected override void Build()
        {
            Mesh box = MeshKit.Box(Vector3.one);
            // Real windows by the hundred (RSG-T173): warm offices, cold ones, and a pink block now and then.
            Material[] wall =
            {
                Skins.Of(Surface.Windows, new Color(0.1f, 0.09f, 0.17f), 12f, 0.05f, new Color(1.5f, 1f, 0.5f)),
                Skins.Of(Surface.Windows, new Color(0.07f, 0.1f, 0.17f), 14f, 0.05f, new Color(0.55f, 1.1f, 1.5f)),
                Skins.Of(Surface.Windows, new Color(0.13f, 0.08f, 0.16f), 10f, 0.05f, new Color(1.4f, 0.7f, 0.9f))
            };
            Material car = Skins.Of(Surface.Plate, new Color(0.12f, 0.12f, 0.18f), 3f);
            for (int i = 0; i < 44; i++)
            {
                int side = i % 2 == 0 ? -1 : 1;
                bool back = i % 4 >= 2;
                float w = Random.Range(7f, 12f), h = Random.Range(26f, 60f), d = Random.Range(7f, 13f);
                Transform b = Node("Tower", Vector3.zero);
                Part(b, "Block", box, wall[i % 3], Vector3.zero, Vector3.zero, new Vector3(w, h, d));
                Color c = Neon[Random.Range(0, Neon.Length)];
                // Lit floors on the face toward you and the face over the street.
                for (int k = 0; k < 2; k++)
                {
                    float y = Random.Range(-h * 0.45f, h * 0.45f);
                    Part(b, "Floor", box, Look.Glow(k == 0 ? c : Color.Lerp(new Color(1f, 0.8f, 0.5f), c, 0.3f), k == 0 ? 1.3f : 0.55f), new Vector3(0f, y, 0f), Vector3.zero, new Vector3(w * 1.01f, k == 0 ? 0.7f : 0.28f, d * 1.01f));
                }
                if (i % 3 == 0) Part(b, "Sign", box, Look.Glow(c, 1.5f), new Vector3(-side * (w * 0.5f + 0.5f), Random.Range(-6f, 8f), -d * 0.5f), Vector3.zero, new Vector3(0.3f, 7f, 1.6f));
                Stream(b, new Vector3(side * ((back ? 32f : 18.5f) + w * 0.5f), h * 0.5f - 24f + (back ? 6f : 0f), Back + (i + 0.5f) * Span / 44f));
            }
            Material road = Look.Glow(Neon[1], 0.8f), dash = Look.Glow(Color.white, 0.8f);
            for (int i = 0; i < 14; i++)
            {
                float z = Back + i * Span / 14f;
                Stream("Dash", box, dash, new Vector3(0f, -17f, z), Vector3.zero, new Vector3(0.5f, 0.05f, 5f));
                Stream("Kerb", box, road, new Vector3(-13f, -17f, z), Vector3.zero, new Vector3(0.22f, 0.12f, 9f));
                Stream("Kerb", box, road, new Vector3(13f, -17f, z), Vector3.zero, new Vector3(0.22f, 0.12f, 9f));
            }
            // Traffic above and below: some you overtake, some that comes the other way.
            for (int i = 0; i < 30; i++)
            {
                bool toward = i % 2 == 0;
                Transform flier = Node("Car", Vector3.zero);
                Part(flier, "Body", box, car, Vector3.zero, Vector3.zero, new Vector3(1.3f, 0.5f, 2.8f));
                Part(flier, "Lights", box, Look.Glow(toward ? new Color(0.9f, 0.95f, 1f) : new Color(1f, 0.15f, 0.2f), 1.6f), new Vector3(0f, 0f, -1.45f), Vector3.zero, new Vector3(1.1f, 0.18f, 0.1f));
                float x = (toward ? -1f : 1f) * Random.Range(3f, 11f), y = i % 3 == 0 ? Random.Range(15f, 19f) : Random.Range(-16.5f, -14.5f);
                Stream(flier, new Vector3(x, y, AnyZ), default, toward ? Random.Range(1.5f, 1.9f) : Random.Range(0.35f, 0.6f));
            }
            sun = Node("Sun", Vector3.zero);
            // The star: solid, banded and darker toward the limb and the foot, half lost in the city's haze.
            const int bands = 36;
            const float r = 16.5f;     // it has to stand clear between the towers, or the ones lost in the haze would cut its edge
            Material[] heat = new Material[6];
            for (int i = 0; i < heat.Length; i++) heat[i] = Hazed(Color.Lerp(new Color(0.42f, 0.06f, 0.1f), new Color(1.05f, 0.4f, 0.16f), i / 5f));
            for (int layer = 0; layer < 3; layer++)
            {
                float size = r * (1f - layer * 0.13f);
                var k = new MeshKit[heat.Length];
                for (int i = 0; i < bands; i++)
                {
                    float y0 = Mathf.Lerp(-size, size, i / (float)bands), y1 = Mathf.Lerp(-size, size, (i + 1f) / bands), x0 = Mathf.Sqrt(Mathf.Max(0f, size * size - y0 * y0)), x1 = Mathf.Sqrt(Mathf.Max(0f, size * size - y1 * y1));
                    int h = Mathf.Clamp((int)(Mathf.InverseLerp(-r, r, y0) * 3.6f + 0.4f * Mathf.Sin(i * 1.9f) + layer), 0, heat.Length - 1);
                    (k[h] ?? (k[h] = new MeshKit())).Quad(new Vector3(-x0, y0, 0f), new Vector3(x0, y0, 0f), new Vector3(x1, y1, 0f), new Vector3(-x1, y1, 0f), Vector3.back);
                }
                for (int h = 0; h < k.Length; h++) if (k[h] != null) Part(sun, "Star", k[h].Build("star"), heat[h], new Vector3(0f, 0f, -layer * 0.5f), Vector3.zero, Vector3.one);
            }
        }

        protected override void Frame(float dt, float speed)
        {
            Horizon(sun, LandmarkZ);
            sun.localPosition += new Vector3(0f, 10f, 0f);
        }
    }

    /// <summary>The Stormwall (stage 88): down the throat of a hurricane, the clouds lit from inside.</summary>
    public sealed class Storm : Scenic
    {
        static Color Tone(float r, float g, float b) => new Color(r, g, b, 0.8f);
        readonly List<Item> rain = new List<Item>();
        Transform eye;
        float flash, next = 1.5f;

        protected override void Build()
        {
            Material[] mats = { Look.Cloud(Tone(0.17f, 0.2f, 0.31f), false), Look.Cloud(Tone(0.1f, 0.12f, 0.2f), false), Look.Cloud(Tone(0.26f, 0.29f, 0.44f), false) };
            for (int i = 0; i < 92; i++)
            {
                float a = i * 2.399f, size = Random.Range(3.5f, 8f), r = 13.5f + size + Random.Range(0f, 9f);
                Stream("Cloud", Look.CloudCard(i), mats[i % 3], Around(a, r, Back + (i + 0.5f) * Span / 92f), new Vector3(0f, 0f, Random.Range(0f, 360f)),
                    new Vector3(size * 1.9f, size * 1.6f, 1f), new Vector3(0f, 0f, Random.Range(-9f, 9f)), Random.Range(0.9f, 1.1f));
            }
            Material drop = Look.Glow(new Color(0.55f, 0.75f, 1f), 0.55f);
            for (int i = 0; i < 70; i++)
                rain.Add(Stream("Rain", MeshKit.Box(Vector3.one), drop, Around(AnyAngle, Random.Range(10f, 15f), AnyZ), Vector3.zero, new Vector3(0.05f, 0.05f, Random.Range(3f, 6f)), default, Random.Range(2.2f, 3f)));
            eye = Node("Eye", Vector3.zero);
            // The eye is cloud (RSG-T248): three long arms winding in on a pale light, each card drawn out along its arm.
            Material pale = Look.Cloud(new Color(0.1f, 0.17f, 0.3f, 0.55f), true), dim = Look.Cloud(new Color(0.045f, 0.075f, 0.16f, 0.6f), true);
            for (int arm = 0; arm < 3; arm++)
                for (int k = 0; k < 20; k++)
                {
                    float a = arm * Tunnel.TwoPi / 3f + k * 0.27f, r = 5f + k * 1.75f, size = 3.2f + k * 0.5f;
                    Part(eye, "Swirl", Look.CloudCard(arm + k), k < 8 ? pale : dim, Around(a, r, k * 0.15f), new Vector3(0f, 0f, a * Mathf.Rad2Deg + 68f), new Vector3(size * 2f, size * 0.95f, 1f));
                }
            for (int k = 0; k < 3; k++) Part(eye, "Heart", Look.CloudCard(k), pale, new Vector3(0f, 0f, -0.5f), new Vector3(0f, 0f, k * 120f), Vector3.one * (6f + k * 2f));
        }

        protected override void Frame(float dt, float speed)
        {
            Horizon(eye, 125f);
            eye.Rotate(0f, 0f, 9f * dt, Space.Self);
            next -= dt;
            if (next <= 0f)
            {
                next = Random.Range(1.2f, 4f);
                flash = Random.Range(0.6f, 1f);
                AudioHub.I.Play(Sfx.BigBoom, 0.14f, 0.55f);
            }
            flash = Mathf.Max(0f, flash - dt * 2.6f);
            float f = flash * (0.6f + 0.4f * Mathf.Sin(Clock * 60f));
            RenderSettings.fogColor = Color.Lerp(RenderSettings.fogColor, new Color(0.5f, 0.65f, 0.95f), f * 0.55f);
            if (Juice.I != null) Juice.I.Cam.backgroundColor = Color.Lerp(Juice.I.Cam.backgroundColor, new Color(0.3f, 0.4f, 0.65f), f * 0.5f);
        }
    }

    /// <summary>The Prism Halls (stage 93): light folded back on itself. Everything repeats six times round, and turns.</summary>
    public sealed class Prisms : Scenic
    {
        const int Fold = 6;
        readonly List<MeshRenderer> glass = new List<MeshRenderer>();
        readonly List<float> hue = new List<float>();

        protected override void Build()
        {
            for (int s = 0; s < 22; s++)
            {
                Transform ring = Node("Pattern", Vector3.zero);
                float r = Random.Range(15f, 21f), size = Random.Range(2f, 4.2f), lean = Random.Range(-40f, 40f), h = s / 22f;
                Mesh mesh = s % 3 == 0 ? MeshKit.Prism(3, 1f, 0.5f) : s % 3 == 1 ? MeshKit.Octa(0.6f, 1.6f, 0.6f) : MeshKit.Pyramid(4, 0.8f, 2f);
                for (int i = 0; i < Fold; i++)
                    for (int m = -1; m <= 1; m += 2)     // each sixth is mirrored down its middle
                    {
                        float a = i * Tunnel.TwoPi / Fold + m * (0.12f + 0.05f * (s % 4));
                        Transform p = Part(ring, "Glass", mesh, Look.Lit(Color.HSVToRGB(h, 0.7f, 0.7f), 0.55f), Around(a, r, 0f), new Vector3(0f, 0f, a * Mathf.Rad2Deg + 90f + m * lean), Vector3.one * size);
                        glass.Add(p.GetComponent<MeshRenderer>());
                        hue.Add(h);
                    }
                Stream(ring, new Vector3(0f, 0f, Back + (s + 0.5f) * Span / 22f), new Vector3(0f, 0f, s % 2 == 0 ? 16f : -16f));
            }
            Mesh frame = MeshKit.Arc(0.97f, 1f, 0f, Tunnel.TwoPi, Fold, 0.03f);
            for (int i = 0; i < 7; i++)
                Stream("Frame", frame, Look.Glow(Color.HSVToRGB(i / 7f, 0.55f, 1f), 0.3f), new Vector3(0f, 0f, Back + (i + 0.5f) * Span / 7f), Vector3.zero, Vector3.one * 24f, new Vector3(0f, 0f, i % 2 == 0 ? 22f : -22f));
        }

        int turn;
        protected override void Frame(float dt, float speed)
        {
            // The colours wheel round: a slice of the glass each frame, so the cost stays flat.
            // It fades back while the Kaleidoscope is up, which is made of the same glass and has to stand out.
            float value = Game.I != null && Game.I.Boss != null ? 0.12f : 0.42f;
            for (int k = 0; k < 40; k++)
            {
                turn = (turn + 1) % glass.Count;
                Color c = Color.HSVToRGB(Mathf.Repeat(hue[turn] + Clock * 0.06f, 1f), 0.7f, value);
                Look.Fade(glass[turn], c, c * 0.45f, 0.999f);
            }
        }
    }

    /// <summary>The Event Horizon (stage 100): falling toward a black hole that grows for as long as you fly.</summary>
    public sealed class BlackHole : Scenic
    {
        Transform hole, disc, halo;

        protected override void Build()
        {
            for (int i = 0; i < 46; i++)
            {
                float size = Random.Range(0.8f, 3.6f);
                Stream("Wreckage", i % 3 == 0 ? MeshKit.Box(new Vector3(1.6f, 0.4f, 0.9f)) : MeshKit.Ico(1f, 1, 0.35f, i % 6), Look.Lit(i % 3 == 0 ? new Color(0.25f, 0.24f, 0.3f) : new Color(0.24f, 0.18f, 0.26f), 0.1f),
                    Around(AnyAngle, Random.Range(15f, 34f), AnyZ), Random.insideUnitSphere * 180f, Vector3.one * size, Random.insideUnitSphere * 70f, Random.Range(0.8f, 1.3f));
            }
            Mesh box = MeshKit.Box(Vector3.one);
            for (int i = 0; i < 90; i++)
                Stream("Light", box, Look.Glow(Color.Lerp(new Color(1f, 0.6f, 0.25f), new Color(0.65f, 0.5f, 1f), Random.value), 0.8f), Around(AnyAngle, Random.Range(11f, 40f), AnyZ), Vector3.zero, new Vector3(0.06f, 0.06f, Random.Range(3f, 9f)), default, Random.Range(1.4f, 2.4f));

            hole = Node("Black Hole", Vector3.zero);
            Part(hole, "Shadow", MeshKit.Ico(1f, 2), Look.Glow(new Color(0f, 0f, 0f, 1f), 1f), Vector3.zero, Vector3.zero, Vector3.one);
            halo = Part(hole, "Light Ring", MeshKit.Arc(1.02f, 1.1f, 0f, Tunnel.TwoPi, 64, 0.02f), Look.Glow(new Color(1f, 0.85f, 0.6f), 2f), new Vector3(0f, 0f, -0.2f), Vector3.zero, Vector3.one);
            disc = new GameObject("Disc").transform;
            disc.SetParent(hole, false);
            disc.localRotation = Quaternion.Euler(76f, 0f, 18f);
            for (int i = 0; i < 9; i++)
            {
                float r = 1.3f + i * 0.17f;
                Color c = Color.Lerp(new Color(1f, 0.9f, 0.7f), new Color(0.9f, 0.2f, 0.12f), i / 8f);
                Part(disc, "Band", MeshKit.Arc(r, r + 0.12f, i * 1.3f, Tunnel.TwoPi * 0.86f, 48, 0.02f), Look.Glow(c, 1.7f - i * 0.13f), Vector3.zero, Vector3.zero, Vector3.one);
            }
        }

        protected override void Frame(float dt, float speed)
        {
            Horizon(hole, 126f);
            float size = 11f + 14f * Mathf.Clamp01(Clock / 220f);
            hole.localScale = Vector3.one * size;
            for (int i = 0; i < disc.childCount; i++) disc.GetChild(i).Rotate(0f, 0f, (95f - i * 8f) * dt, Space.Self);
            halo.localScale = Vector3.one * (1f + 0.012f * Mathf.Sin(Clock * 7f));
        }
    }
}
