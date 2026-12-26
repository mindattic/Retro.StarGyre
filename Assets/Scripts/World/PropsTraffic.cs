using System.Collections.Generic;
using UnityEngine;
using Random = StarGyre.PropsDice;

namespace StarGyre
{
    /// <summary>A door to the split-rock modelling that places keep to themselves.</summary>
    abstract class PropsRock : StagePlace
    {
        internal static void Halves(int seed, out Mesh shell, out Mesh face) { Split(seed, 3, out shell, out face); Smooth(shell); }
    }

    /// <summary>
    /// What passes in an open sky (RSG-T310), on courses that have nothing to do with the ship: a convoy, a tug with its tow, an asteroid
    /// split in two with a town built across the gap. One at a time. Each comes out of the haze, goes by well to one side and is left
    /// behind; none of it waits on the horizon. The dust-devils of the deserts are here too.
    /// </summary>
    sealed class PropsTraffic
    {
        const float Far = 214f, Behind = -70f;
        const float Nearest = 50f;          // from the rail's middle to any part of it

        struct Ship { public PropDef Def; public Vector3 At; public float Size, Late; public Vector4 Tint; }

        readonly Railscape rail;
        readonly Transform root;
        readonly List<Ship> ships = new List<Ship>();
        internal readonly List<PropDef> Used = new List<PropDef>();
        Transform lead, town;       // drawn as ordinary objects
        Transform one;              // which of them is out
        Vector3 at, course;
        Quaternion faces;
        float wait = 7f, turn, shown, first, behind;       // how far its first and last parts are from where it is
        bool out_;
        int made;           // how much of what may come has been built: a little each frame
        char last;

        internal bool Busy => out_ || twist != null;

        internal PropsTraffic(Railscape rail, Transform root) { this.rail = rail; this.root = root; }

        internal void Clear()
        {
            out_ = false;
            ships.Clear();
            if (one != null) one.gameObject.SetActive(false);
            one = null;
            wait = Random.Range(5f, 9f);
            made = 0;
            Still();
        }

        internal void Tick(float dt, float speed, string sky, float share)
        {
            Blow(dt, share);
            if (sky == "") return;
            if (made < 5) { Make(sky, made++); return; }
            if (!out_)
            {
                if (share <= 0.02f || (wait -= dt * Mathf.Lerp(0.35f, 1f, share)) > 0f) return;
                Send(sky);
                return;
            }
            at += (course - new Vector3(0f, 0f, speed)) * dt;
            turn += dt;
            if (at.z + first < Behind || at.z + behind > Far + 60f)       // gone by, or it has drawn away from a ship that slowed
            {
                out_ = false;
                wait = Random.Range(9f, 18f);
                if (one != null) one.gameObject.SetActive(false);
                one = null;
                return;
            }
            // Never cut off in sight: when there is no time for it, it hurries on by.
            if (share <= 0.02f) at.z -= 60f * dt;
            if (one != null)
            {
                Vector3 p = at + rail.Bend(Mathf.Min(at.z, 200f));
                one.localPosition = p;
                one.localRotation = one == town ? Quaternion.Euler(4f * Mathf.Sin(turn * 0.05f), turn * 1.5f - 20f, 7f) : faces;
            }
        }

        internal void Draw(float clock)
        {
            if (!out_) return;
            foreach (Ship s in ships)
            {
                Vector3 p = at + s.At + new Vector3(0f, 0.35f * Mathf.Sin(clock * 0.4f + s.Late), 0f);
                p += rail.Bend(Mathf.Min(p.z, 200f));
                s.Def.Draw(Matrix4x4.TRS(p, faces, Vector3.one * s.Size), s.Tint, clock, 0f, s.Late);
            }
        }

        static Vector4 Tint(Color c) { if (QualitySettings.activeColorSpace == ColorSpace.Linear) c = c.linear; return new Vector4(c.r, c.g, c.b, 1f); }
        static readonly Color[] Hulls = { new Color(0.32f, 0.33f, 0.35f), new Color(0.36f, 0.29f, 0.2f), new Color(0.22f, 0.28f, 0.33f), new Color(0.33f, 0.2f, 0.16f) };

        void Send(string sky)
        {
            char what = sky[Random.Range(0, sky.Length)];
            if (what == last && sky.Length > 1) what = sky[(sky.IndexOf(what) + 1) % sky.Length];
            last = what;
            out_ = true;
            turn = 0f;
            ships.Clear();
            one = null;
            float side = Random.value < 0.5f ? -1f : 1f, away = Random.Range(60f, 74f), high = Random.Range(-14f, 24f), pace = Mathf.Max(20f, rail.Pace);
            at = new Vector3(side * away, high, Far);
            if (what == 'A' && town != null)
            {
                at.x = side * (Nearest + 25f);
                course = new Vector3(0f, 0f, pace * 0.45f);
                one = town;
            }
            else if (what == 'T')
            {
                // A tug, slow, bearing off across our way behind the haze's edge and never nearer than it started.
                course = new Vector3(side * 1.6f, 0.5f, pace * 0.5f);
                faces = Quaternion.LookRotation(new Vector3(side * 0.12f, 0.03f, 1f));
                PropDef tug = PropShapes.Of("tug"), tow = PropShapes.Of("tow");
                ships.Add(new Ship { Def = tug, Size = 1f, Tint = Tint(Hulls[1]), Late = 1f });
                ships.Add(new Ship { Def = tow, At = faces * new Vector3(0f, -0.4f, -21f), Size = 1f, Tint = Tint(Hulls[Random.Range(0, Hulls.Length)]), Late = 1.4f });
            }
            else
            {
                bool ahead = Random.value < 0.6f;       // going our way, but slower; or coming up out of the deep
                course = new Vector3(0f, 0f, ahead ? pace * 0.55f : -pace * 0.25f);
                faces = Quaternion.LookRotation(new Vector3(0f, 0f, ahead ? 1f : -1f));
                one = lead;
                int n = Random.Range(3, 6);
                PropDef hauler = PropShapes.Of("hauler");
                for (int i = 0; i < n; i++)
                    ships.Add(new Ship { Def = hauler, At = new Vector3(side * (4f + 9f * (i % 2)), -5f + 6f * ((i * 2) % 3) - 2f * i, (i + 1) * 23f * (ahead ? -1f : 1f) * (lead != null ? 1f : 0.9f)), Size = Random.Range(0.85f, 1.1f), Tint = Tint(Hulls[(i + n) % Hulls.Length]), Late = i * 1.7f });
            }
            // All of it has to come out of the haze, whichever end is first.
            first = behind = 0f;
            foreach (Ship s in ships) { first = Mathf.Max(first, s.At.z); behind = Mathf.Min(behind, s.At.z); }
            at.z -= behind;
            if (one != null) { one.localPosition = at + rail.Bend(200f); one.localRotation = faces; one.gameObject.SetActive(true); }
        }

        // ---------------------------------------------------------------- the ships and the town

        static readonly string[] parts = { "hauler", "tug", "tow" };
        void Make(string sky, int step)
        {
            if (step == 0) { Used.Clear(); Shapes(); }
            if (step < 3) { PropDef d = PropShapes.Of(parts[step]); if (PropShapes.Ready(d)) Used.Add(d); }
            else if (step == 3 && sky.IndexOf('C') >= 0 && lead == null)
            {
                lead = Fleet.Make(root, "VoidWhale", 8, Livery.Grey, 21f, 1.2f);
                if (lead != null) lead.gameObject.SetActive(false);
            }
            else if (step == 4 && sky.IndexOf('A') >= 0 && town == null) { town = Town(); town.gameObject.SetActive(false); }
        }

        static bool shaped;
        static void Shapes()
        {
            if (shaped) return;
            shaped = true;
            Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
            Color paint = new Color(0.95f, 0.95f, 0.95f), iron = new Color(0.3f, 0.31f, 0.33f), dark = new Color(0.12f, 0.12f, 0.13f), warm = new Color(1f, 0.75f, 0.42f), blue = new Color(0.45f, 0.75f, 1f);
            // A long spine of containers, the bridge ahead of them and the drives behind.
            PropShapes.Add(new PropDef { Name = "hauler", Tile = 5f }, k => k
                .Add(paint, s =>
                {
                    for (int i = 0; i < 5; i++) for (int j = 0; j < 4; j++) if ((i * 3 + j) % 7 != 5) { float x = j % 2 == 0 ? -1.15f : 1.15f, y = j < 2 ? -1.1f : 1.1f; s.Box(V(x, y, -4.6f + i * 2.5f), V(2f, 1.9f, 2.3f)); }
                    s.Pier(V(0f, 0f, 7.6f), new[] { V(-1.5f, 0.9f, 1.4f), V(-0.4f, 1.6f, 2.1f), V(0.9f, 1.5f, 2f), V(1.9f, 0.9f, 1.1f) }, 0.5f, Quaternion.identity);
                    s.Pier(V(0f, 0f, -7.9f), new[] { V(-1.9f, 1.4f, 1.3f), V(-0.6f, 2f, 1.6f), V(0.9f, 2f, 1.6f), V(1.9f, 1.2f, 1.2f) }, 0.4f, Quaternion.identity);
                }, grime: 0f)
                .Add(iron, s =>
                {
                    for (int a = -1; a <= 1; a += 2) for (int b = -1; b <= 1; b += 2) s.Beam(V(a * 0.22f, b * 0.22f, -7f), V(a * 0.22f, b * 0.22f, 6.4f), 0.14f);
                    for (int i = 0; i < 6; i++) { float z = -5.85f + i * 2.5f; s.Box(V(0f, 0f, z), V(4.5f, 0.16f, 0.14f)).Box(V(0f, 0f, z), V(0.16f, 4.3f, 0.14f)); s.Box(V(0f, 2.1f, z), V(4.4f, 0.12f, 0.12f)).Box(V(0f, -2.1f, z), V(4.4f, 0.12f, 0.12f)); }
                    for (int i = 0; i < 4; i++) { float x = (i % 2 * 2 - 1) * 1f, y = (i / 2 * 2 - 1) * 0.85f; s.Tube(new[] { V(x, y, -9.2f), V(x, y, -9.8f), V(x, y, -10.7f) }, new[] { 0.5f, 0.6f, 0.78f }, 11); }
                    s.Rod(V(0f, 1.9f, 7.2f), V(0f, 3.4f, 7f), 0.05f, 5).Rod(V(0.6f, 1.8f, 7f), V(0.6f, 2.7f, 6.9f), 0.04f, 5).Box(V(0f, 2.05f, -7.9f), V(0.35f, 0.4f, 2.4f));
                }, grime: 0f)
                .Add(warm, s => { for (int i = 0; i < 5; i++) s.Box(V(-0.9f + i * 0.45f, 0.95f, 9.6f), V(0.26f, 0.14f, 0.14f)); for (int e = -1; e <= 1; e += 2) for (int i = 0; i < 3; i++) s.Box(V(e * 1.56f, 0.5f, 6.6f + i * 0.8f), V(0.1f, 0.16f, 0.4f)); }, 0.7f)
                .Add(blue, s => { for (int i = 0; i < 4; i++) { float x = (i % 2 * 2 - 1) * 1f, y = (i / 2 * 2 - 1) * 0.85f; s.Tube(new[] { V(x, y, -10.72f), V(x, y, -10.5f) }, new[] { 0.6f, 0.4f }, 11); } }, 0.9f));
            PropShapes.Add(new PropDef { Name = "tug", Tile = 4f }, k => k
                .Add(paint, s => { s.Pier(V(0f, 0f, 1.4f), new[] { V(-1.1f, 1f, 2f), V(-0.2f, 1.5f, 2.6f), V(0.9f, 1.3f, 2.2f), V(1.2f, 1f, 1.2f), V(2f, 0.75f, 0.8f) }, 0.4f, Quaternion.identity); for (int e = -1; e <= 1; e += 2) s.Tube(new[] { V(e * 2.3f, 0f, 1.6f), V(e * 2.3f, 0f, 0.9f), V(e * 2.3f, 0f, -2.4f), V(e * 2.3f, 0f, -3f) }, new[] { 0.35f, 0.85f, 0.95f, 0.75f }, 13); }, grime: 0f)
                .Add(iron, s => { for (int e = -1; e <= 1; e += 2) { s.Box(V(e * 1.6f, 0.1f, 0f), V(1f, 0.5f, 1.8f)); s.Tube(new[] { V(e * 2.3f, 0f, -2.9f), V(e * 2.3f, 0f, -3.8f) }, new[] { 0.6f, 0.82f }, 13); } s.Box(V(0f, 0.4f, -1.6f), V(0.9f, 0.9f, 0.9f)).Rod(V(0f, 0.3f, -2f), V(0f, -0.1f, -12.5f), 0.07f, 5).Rod(V(0f, 2f, 1f), V(0f, 3.2f, 0.9f), 0.04f, 5); }, grime: 0f)
                .Add(warm, s => { for (int i = 0; i < 3; i++) s.Box(V(-0.45f + i * 0.45f, 1.65f, 2.22f), V(0.32f, 0.2f, 0.06f)); }, 0.7f)
                .Add(blue, s => { for (int e = -1; e <= 1; e += 2) s.Tube(new[] { V(e * 2.3f, 0f, -3.82f), V(e * 2.3f, 0f, -3.6f) }, new[] { 0.64f, 0.4f }, 11); }, 0.9f)
                .Add(new Color(1f, 0.55f, 0.12f), s => s.Lump(V(0f, 3.2f, 0.9f), Vector3.one * 0.14f, Quaternion.identity, 0f, 7, 5), 0.8f));
            // Its tow: three great tanks in a frame.
            PropShapes.Add(new PropDef { Name = "tow", Tile = 5f }, k => k
                .Add(paint, s => { for (int i = 0; i < 3; i++) { float a = i * 2.094f + 0.52f; Vector3 c = V(Mathf.Cos(a) * 1.75f, Mathf.Sin(a) * 1.75f, 0f); s.Tube(new[] { c + V(0f, 0f, -6.2f), c + V(0f, 0f, -5.6f), c + V(0f, 0f, -4.6f), c + V(0f, 0f, 4.6f), c + V(0f, 0f, 5.6f), c + V(0f, 0f, 6.2f) }, new[] { 0.3f, 1f, 1.45f, 1.45f, 1f, 0.3f }, 15); } }, grime: 0f)
                .Add(iron, s => { for (int i = 0; i < 5; i++) { float z = -4.4f + i * 2.2f; s.Hoop(V(0f, 0f, z), Vector3.right, Vector3.up, 3.3f, 0.13f, 24, 5); } for (int i = 0; i < 6; i++) { float a = i * 1.047f; Vector3 c = V(Mathf.Cos(a) * 3.3f, Mathf.Sin(a) * 3.3f, 0f); s.Beam(c + V(0f, 0f, -4.6f), c + V(0f, 0f, 4.6f), 0.16f).Beam(c + V(0f, 0f, 4.6f), V(0f, 0f, 8.6f), 0.1f); } }, grime: 0f)
                .Add(dark, s => s.Box(Vector3.zero, V(0.9f, 0.9f, 10f)), grime: 0f)
                .Add(new Color(1f, 0.3f, 0.16f), s => { for (int i = 0; i < 6; i++) { float a = i * 1.047f; s.Lump(V(Mathf.Cos(a) * 3.45f, Mathf.Sin(a) * 3.45f, i % 2 == 0 ? 4.4f : -4.4f), Vector3.one * 0.15f, Quaternion.identity, 0f, 6, 4); } }, 0.8f));
        }

        /// <summary>One rock, broken long ago, and the town that has grown from both faces until it met in the middle.</summary>
        Transform Town()
        {
            float H(int a, int b) => Mathf.Repeat(Mathf.Sin(a * 12.9898f + b * 78.233f) * 43758.547f, 1f);
            const float r = 15f, gap = 4.6f;
            Transform t = new GameObject("Split Rock").transform;
            t.SetParent(root, false);
            PropsRock.Halves(37, out Mesh shell, out Mesh face);
            Material rock = Skins.Of(Surface.Rock, new Color(0.24f, 0.22f, 0.21f), 11f, 0.06f), raw = Skins.Of(Surface.Rock, new Color(0.31f, 0.27f, 0.24f), 7f, 0.08f);
            Material walls = Skins.Of(Surface.Windows, new Color(0.24f, 0.25f, 0.28f), 5f, 0.08f, new Color(1.5f, 1.05f, 0.6f)), steel = Skins.Of(Surface.Plate, new Color(0.24f, 0.25f, 0.27f), 4f, 0.05f);
            for (int e = -1; e <= 1; e += 2)
            {
                // The second half is the first turned about, so the two were never quite one shape: it broke long ago.
                Quaternion q = e > 0 ? Quaternion.Euler(0f, 0f, 3f) : Quaternion.Euler(0f, 180f, -4f);
                foreach (Mesh m in new[] { shell, face })
                {
                    Transform p = MeshKit.Child(t, "Half", m, m == shell ? rock : raw, new Vector3(e * gap, 0f, 0f), Vector3.zero).transform;
                    p.localRotation = q;
                    p.localScale = Vector3.one * r;
                }
            }
            Sculpt house = new Sculpt(), frame = new Sculpt(), lamps = new Sculpt();
            for (int i = 0; i < 74; i++)
            {
                // Thickest near the middle of the break; every house is rooted in one face or the other.
                float a = i * 2.4f, d = r * 0.56f * Mathf.Sqrt(i / 74f), e = i % 2 * 2 - 1, y = Mathf.Sin(a) * d, z = Mathf.Cos(a) * d;
                float len = 1.4f + (gap - 0.6f) * H(i, 1) * (1.15f - d / r), w = 0.8f + 1.1f * H(i, 2), h = 0.8f + 1.4f * H(i, 3);
                house.Box(new Vector3(e * (gap + 0.8f - len * 0.5f), y, z), new Vector3(len + 1.6f, h, w));
                if (i % 3 == 0) house.Box(new Vector3(e * (gap + 0.2f - len * 0.8f), y + h * 0.5f, z), new Vector3(len * 0.7f, h * 0.8f, w * 0.6f));
                if (i % 5 == 0) { frame.Rod(new Vector3(e * (gap - len), y, z), new Vector3(e * (gap - len - 1.1f), y + 0.2f, z), 0.05f, 5); lamps.Lump(new Vector3(e * (gap - len - 1.1f), y + 0.2f, z), Vector3.one * 0.11f, Quaternion.identity, 0f, 6, 4); }
            }
            for (int i = 0; i < 9; i++)
            {
                // Streets across: decks with lattice under them and a line of lamps.
                float y = -8f + i * 2.05f, z = 7.4f * (H(i, 7) - 0.5f) * Mathf.Cos((i - 4) * 0.33f);
                frame.Box(new Vector3(0f, y, z), new Vector3(gap * 2f + 1.6f, 0.14f, 1.1f));
                for (int k = 0; k < 8; k++) { float x = -gap + k * gap * 0.25f; frame.Beam(new Vector3(x, y - (k % 2 == 0 ? 0f : 0.7f), z), new Vector3(x + gap * 0.25f, y - (k % 2 == 0 ? 0.7f : 0f), z), 0.08f); lamps.Box(new Vector3(x + 0.4f, y + 0.4f, z - 0.55f), new Vector3(0.12f, 0.1f, 0.1f)); }
                frame.Beam(new Vector3(-gap, y - 0.7f, z), new Vector3(gap, y - 0.7f, z), 0.1f);
            }
            for (int e = -1; e <= 1; e += 2) for (int i = 0; i < 3; i++) frame.Rod(new Vector3(-gap - 2f, e * (7f + i * 1.3f), (i - 1) * 3f), new Vector3(gap + 2f, e * (6.4f + i * 1.3f), (i - 1) * 3.4f), 0.24f, 8);       // the ties that hold it
            MeshKit.Child(t, "Houses", house.Done("split town"), walls, Vector3.zero, Vector3.zero);
            MeshKit.Child(t, "Decks", frame.Done("split decks"), steel, Vector3.zero, Vector3.zero);
            MeshKit.Child(t, "Lamps", lamps.Done("split lamps"), Look.Glow(new Color(1f, 0.78f, 0.45f), 1.7f), Vector3.zero, Vector3.zero);
            return t;
        }

        // ---------------------------------------------------------------- dust-devils

        const int Cards = 8;
        Props.Cluster twist;
        Transform devil;
        readonly MeshRenderer[] card = new MeshRenderer[Cards];
        Vector3 foot;
        float blown;

        /// <summary>A dust-devil from this spot on the ground, if there is none about.</summary>
        internal bool Twist(Props.Cluster on, Vector3 at)
        {
            if (twist != null) return false;
            if (devil == null)
            {
                devil = new GameObject("Dust Devil").transform;
                devil.SetParent(root, false);
                Material m = Look.Cloud(Color.white, false);
                for (int i = 0; i < Cards; i++) card[i] = MeshKit.Child(devil, "Dust", Look.CloudCard(i), m, Vector3.zero, Vector3.zero).GetComponent<MeshRenderer>();
            }
            // Its own hold on the ground: the group it was asked for goes on to have props.
            twist = own;
            own.On = on.On; own.In = on.In; own.Drift = on.Drift; own.Moved = on.Moved; own.Z = on.Z; own.LastZ = on.Z;
            foot = at;
            blown = 0f;
            shown = 1f;
            devil.gameObject.SetActive(true);
            return true;
        }
        readonly Props.Cluster own = new Props.Cluster();

        void Still() { twist = null; if (devil != null) devil.gameObject.SetActive(false); }

        void Blow(float dt, float share)
        {
            if (twist == null) return;
            twist.Moved += (rail.Speed + twist.Drift) * dt;
            blown += dt;
            shown = Mathf.MoveTowards(shown, share > 0.1f ? 1f : 0f, dt * 1.5f);
            if (twist.On != null)
            {
                if (!twist.On.gameObject.activeInHierarchy) { Still(); return; }
                twist.Now = twist.On.localToWorldMatrix * twist.In;
            }
            Vector3 p = twist.At(foot, rail);
            if (p.z < Tunnel.CameraZ || p.z > twist.LastZ + 40f || shown <= 0f) { Still(); return; }
            twist.LastZ = p.z;
            // It wanders, away from the rail for the most part, and leans as it goes.
            p.x += Mathf.Sign(foot.x) * (0.8f + 0.8f * Mathf.Sin(blown * 0.6f));
            p.z += 1.4f * Mathf.Sin(blown * 0.45f);
            Color c = Color.Lerp(RenderSettings.fogColor, rail.CurrentTheme.Rock, 0.6f) * 1.25f;
            for (int i = 0; i < Cards; i++)
            {
                float u = i / (Cards - 1f), wide = 0.7f + 2f * u * u + (i == 0 ? 0.9f : 0f), a = blown * (3.4f - 1.6f * u) + i * 1.9f;
                Transform t = card[i].transform;
                t.localPosition = p + new Vector3(0.45f * u * Mathf.Sin(blown * 0.9f + u * 3f) * 2f + 0.22f * Mathf.Cos(a), 0.3f + 6.5f * u, 0.22f * Mathf.Sin(a));
                t.localScale = new Vector3(wide, 0.95f + 0.5f * u, 1f);
                t.localRotation = Quaternion.Euler(0f, 0f, 14f * Mathf.Sin(a));
                c.a = 0.34f * (1f - 0.55f * u) * shown;
                Look.Fade(card[i], c, Color.black, 0.999f);
            }
        }
    }
}
