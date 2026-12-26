using System.Collections.Generic;
using UnityEngine;
using static StarGyre.Shipwright;

namespace StarGyre
{
    /// <summary>
    /// Stage 69, NO STOPPING (RSG-T137). The cut to the Citadel, flown at full burn. Six Cordon cutters come the other way over your head. Then the
    /// walls close it by turns: a strip of floor lights runs red up to a gate, and the ram in that wall slams out across half the way. Left, right,
    /// left; later both at once, with only the top and the bottom open.
    /// </summary>
    static class NoStopping
    {
        public static LevelDef Level()
        {
            LevelDef l = StageKit.Open(69);
            Hazard Ram(Game g, int side, float speed = 40f) => WallRam.Create(g.HazardRoot, side, speed);

            l.Add(new SceneStep(SixCutters.Come, 3.6f));
            l.Add(new WaveStep(new WaveSpec { Pattern = "3G33G33G3", Also = "PackLeader", Streams = 3, SpinTurns = 1.3f, EnterTime = 2.2f, FormationSpin = 0.5f, DiveEvery = 1.9f, FireEvery = 2.4f, ShotSpeed = 17f, TimeLimit = 17f }));
            l.Add(new BannerStep("", "Red floor, then the wall comes out", 1.9f));
            l.Add(new HazardStep()
                .Add(0.2f, g => Ram(g, -1))
                .Add(2.3f, g => Ram(g, 1))
                .Add(2.1f, g => Ram(g, -1))
                .Add(1.9f, g => Ram(g, 1)));
            l.Add(new TogetherStep(
                new HazardStep()
                    .Add(1f, g => Ram(g, 1))
                    .Add(2.8f, g => Ram(g, 0))
                    .Add(2.8f, g => Ram(g, -1))
                    .Add(2.8f, g => Ram(g, 0)),
                new WaveStep(new WaveSpec { Pattern = "3E3E3E3E", Also = "Minelayer", Streams = 2, SpinTurns = -1.2f, FormationSpin = -0.45f, DiveEvery = 2.1f, FireEvery = 2.4f, ShotSpeed = 17f, TimeLimit = 18f })));

            // The names: the pace stays up, but nothing comes out of these walls.
            l.Add(new WaveStep(new WaveSpec { Pattern = "4P4P4P4P4P", Also = "BomberWing", Streams = 4, SpinTurns = 1.5f, FormationSpin = 0.4f, DiveEvery = 1.8f, FireEvery = 2.2f, ShotSpeed = 18f, TimeLimit = 20f }));
            StageKit.Breather(l, "Every name is a ship they claimed", 1.7f);
            l.Add(new WaveStep(new WaveSpec { Pattern = "4C44C44C44C4", Also = "Decoy Minelayer", Streams = 3, SpinTurns = -1.7f, TwoRings = true, FormationSpin = 0.45f, DiveEvery = 1.6f, FireEvery = 2.1f, ShotSpeed = 18f, FireWhileEntering = true, TimeLimit = 21f }));

            // The last run down to the Citadel, gate after gate.
            l.Add(new BannerStep("", "No stopping", 1.5f));
            l.Add(new HazardStep()
                .Add(0.2f, g => Ram(g, -1, 44f))
                .Add(1.8f, g => Ram(g, 1, 44f))
                .Add(1.7f, g => Ram(g, -1, 44f))
                .Add(1.8f, g => Ram(g, 0, 44f))
                .Add(1.8f, g => Ram(g, 1, 44f))
                .Add(1.65f, g => Ram(g, -1, 44f))
                .Add(1.65f, g => Ram(g, 1, 44f))
                .Add(1.8f, g => Ram(g, 0, 44f)));
            l.Add(new WaveStep(new WaveSpec { Pattern = "K3P3K3P3K3P3", Also = "PackLeader NetCaster", Streams = 4, SpinTurns = 1.8f, FormationSpin = 0.5f, DiveEvery = 1.6f, FireEvery = 2f, ShotSpeed = 19f, TimeLimit = 20f }));
            StageKit.BossFight(l, 69, "She counts what you leave alive");
            return l;
        }
    }

    /// <summary>
    /// A ram in the wall of the cut (RSG-T137): a tower stands on the floor against each wall that has one, with a steel block the height of the lane
    /// in its mouth. The floor ahead of it lights red, light after light toward the gate; then the block slams out across half the way, and is
    /// standing there a good second before you reach it. Tower and block are solid. Sizes are in ring radii.
    /// </summary>
    public sealed class WallRam : Fixture
    {
        const float Thick = 0.55f, Tall = 1.5f, Home = 1.88f;       // half its depth; half its height; where its face waits
        const float SlidesFrom = 1.62f, SlidesFor = 0.34f, LightsFrom = 3.4f;       // seconds before it is level with you
        const int Lights = 7;
        static readonly List<WallRam> flying = new List<WallRam>();

        sealed class Side { public int S; public Transform Block; public MeshRenderer Edge; public MeshRenderer[] Floor; public float Out; public bool Slammed; }
        readonly List<Side> sides = new List<Side>();
        Material dead, red;
        bool warned;

        /// <summary>side: 1 or -1 for the one wall, right or left; 0 for both, which leaves the top and the bottom.</summary>
        public static WallRam Create(Transform parent, int side, float speed)
        {
            var go = new GameObject("Wall Ram");
            go.transform.SetParent(parent, false);
            var o = go.AddComponent<WallRam>();
            Color rock = StarGyre.Place.Tint(Kin.Truss);
            Material tower = Skins.Of(Surface.Plate, rock * 0.62f, 0.7f, 0.05f), works = Skins.Of(Surface.Plate, rock * 0.34f, 0.45f, 0.04f), steel = Skins.Of(Surface.Plate, rock * 1.05f, 0.5f, 0.06f);
            Material stripes = Skins.Of(Surface.Hazard, new Color(0.5f, 0.42f, 0.36f), 0.5f, 0.06f);
            o.dead = Look.Lit(new Color(0.09f, 0.015f, 0.012f), 0.03f);
            o.red = Look.Glow(new Color(1f, 0.13f, 0.07f), 2.2f);
            for (int s = -1; s <= 1; s += 2)
            {
                if (side != 0 && side != s) continue;
                int e = s;
                var d = new Side { S = s, Out = side == 0 ? 0.42f : -0.1f, Floor = new MeshRenderer[Lights] };
                Bit(go.transform, "Tower", MeshKit.Keep("ram tower" + s, () => TowerMesh(e)), tower);
                Bit(go.transform, "Slide", MeshKit.Keep("ram slide" + s, () => SlideMesh(e)), works);
                Bit(go.transform, "Mouth", MeshKit.Keep("ram mouth" + s, () => MouthMesh(e)), stripes);
                Bit(go.transform, "Light Beds", MeshKit.Keep("ram beds" + s, () => BedMesh(e)), works);
                for (int i = 0; i < Lights; i++) d.Floor[i] = Bit(go.transform, "Floor Light", MeshKit.Box(new Vector3(0.86f, 0.03f, 0.34f)), o.dead, new Vector3(s * 0.98f, -3.035f, LightZ(i))).GetComponent<MeshRenderer>();
                d.Block = Joint(go.transform, "Block", new Vector3(s * Home, 0f, 0f));
                Bit(d.Block, "Body", MeshKit.Keep("ram body" + s, () => BlockMesh(e)), steel);
                Bit(d.Block, "Works", MeshKit.Keep("ram works" + s, () => BlockWorksMesh(e)), works);
                Bit(d.Block, "Head", MeshKit.Keep("ram head" + s, () => HeadMesh(e)), stripes);
                d.Edge = Bit(d.Block, "Edge", MeshKit.Keep("ram edge" + s, () => EdgeMesh(e)), o.dead).GetComponent<MeshRenderer>();
                o.sides.Add(d);
            }
            o.Join(speed);
            flying.Add(o);
            return o;
        }

        void OnDestroy() => flying.Remove(this);

        static float LightZ(int i) => -1.3f - (Lights - 1 - i) * 0.72f;     // the last of them is at the gate's foot

        // ---------------------------------------------------------------- the shapes: x runs in from the wall, z the way you fly

        /// <summary>Two piers a side from the floor to above the lane, tied over and under the mouth and braced back to the wall.</summary>
        static Mesh TowerMesh(int e)
        {
            var s = new Sculpt();
            Vector3 V(float x, float y, float z) => new Vector3(e * x, y, z);
            for (int k = -1; k <= 1; k += 2)
            {
                float z = k * 0.76f;
                s.Box(V(2.26f, 0.3f, z), new Vector3(0.6f, 7f, 0.26f)).Box(V(1.95f, 0.1f, z), new Vector3(0.12f, 4.6f, 0.34f));
                s.Box(V(2.26f, -3.05f, z), new Vector3(0.95f, 0.62f, 0.42f)).Box(V(2.3f, 3.86f, z), new Vector3(0.8f, 0.22f, 0.36f));
                for (int i = 0; i < 4; i++) s.Box(V(1.94f, -2.6f + 1.72f * i, z), new Vector3(0.2f, 0.12f, 0.4f));
                s.Beam(V(2.5f, 3.6f, z), V(3.3f, 1.9f, z), 0.13f).Beam(V(2.5f, -1.8f, z), V(3.3f, -3.3f, z), 0.13f);
            }
            for (int k = -1; k <= 1; k += 2)
            {
                s.Box(V(2.3f, k * 1.82f, 0f), new Vector3(0.66f, 0.42f, 1.5f)).Box(V(2.02f, k * 1.7f, 0f), new Vector3(0.24f, 0.2f, 1.3f));
                s.Beam(V(2.2f, k * 2.05f, -0.7f), V(2.2f, k * 3f, 0.7f), 0.1f).Beam(V(2.2f, k * 2.05f, 0.7f), V(2.2f, k * 3f, -0.7f), 0.1f);
            }
            s.Box(V(2.3f, 3.1f, 0f), new Vector3(0.5f, 0.24f, 1.4f)).Box(V(2.4f, -3.3f, 0f), new Vector3(1.4f, 0.3f, 2.2f));
            return s.Done("ram tower");
        }

        /// <summary>The sleeve the block runs in, out behind the tower, with the two rams that drive it.</summary>
        static Mesh SlideMesh(int e)
        {
            var s = new Sculpt();
            Vector3 V(float x, float y, float z) => new Vector3(e * x, y, z);
            for (int k = -1; k <= 1; k += 2)
            {
                s.Box(V(3.35f, k * 1.64f, 0f), new Vector3(1.6f, 0.13f, 1.2f));
                for (int i = 0; i < 4; i++) s.Box(V(2.75f + 0.42f * i, k * 1.76f, 0f), new Vector3(0.1f, 0.2f, 1.3f)).Beam(V(2.75f + 0.42f * i, -1.7f, k * 0.63f), V(2.75f + 0.42f * i, 1.7f, k * 0.63f), 0.09f);
                s.Tube(new[] { V(2.5f, k * 0.72f, 0f), V(4.15f, k * 0.72f, 0f) }, new[] { 0.2f, 0.2f }, 8);
                s.Beam(V(3.9f, -1.7f, k * 0.5f), V(3.9f, -3.4f, k * 0.6f), 0.15f);
            }
            s.Box(V(4.18f, 0f, 0f), new Vector3(0.14f, 3.5f, 1.3f));
            return s.Done("ram slide");
        }

        /// <summary>The painted frame round the mouth.</summary>
        static Mesh MouthMesh(int e)
        {
            var s = new Sculpt();
            for (int k = -1; k <= 1; k += 2) s.Box(new Vector3(e * 1.99f, k * 1.585f, -0.915f), new Vector3(0.26f, 0.12f, 0.05f)).Box(new Vector3(e * 2.24f, k * 0.8f, -0.905f), new Vector3(0.3f, 1.4f, 0.03f));
            return s.Done("ram mouth");
        }

        /// <summary>What the floor lights are let into, with their footing.</summary>
        static Mesh BedMesh(int e)
        {
            var s = new Sculpt();
            for (int i = 0; i < Lights; i++)
            {
                float z = LightZ(i);
                s.Box(new Vector3(e * 0.98f, -3.17f, z), new Vector3(1.04f, 0.24f, 0.5f));
                for (int k = -1; k <= 1; k += 2) s.Box(new Vector3(e * (0.98f + k * 0.49f), -3.04f, z), new Vector3(0.06f, 0.08f, 0.5f));
            }
            for (int k = -1; k <= 1; k += 2) s.Box(new Vector3(e * (0.98f + k * 0.4f), -3.2f, LightZ(3)), new Vector3(0.1f, 0.16f, 0.72f * Lights));
            return s.Done("ram beds");
        }

        /// <summary>The block, from its face at x 0 back into the wall: three courses of plate with deep joints.</summary>
        static Mesh BlockMesh(int e)
        {
            var s = new Sculpt();
            for (int k = -1; k <= 1; k++)
                for (int i = 0; i < 3; i++)
                    s.Box(new Vector3(e * (0.52f + 0.68f * i), k * 0.96f, 0f), new Vector3(0.64f, 0.9f, 1f));
            for (int f = -1; f <= 1; f += 2)
                for (int i = 0; i < 3; i++) s.Box(new Vector3(e * (0.52f + 0.68f * i), 0f, f * 0.515f), new Vector3(0.4f, 0.56f, 0.05f)).Box(new Vector3(e * (0.52f + 0.68f * i), 0.96f, f * 0.51f), new Vector3(0.44f, 0.12f, 0.05f)).Box(new Vector3(e * (0.52f + 0.68f * i), -0.96f, f * 0.51f), new Vector3(0.44f, 0.12f, 0.05f));
            return s.Done("ram body");
        }

        static Mesh BlockWorksMesh(int e)
        {
            var s = new Sculpt();
            s.Box(new Vector3(e * 1.16f, 0f, 0f), new Vector3(2.1f, 2.76f, 0.9f));
            for (int k = -1; k <= 1; k += 2) { s.Box(new Vector3(e * 1.16f, k * 1.45f, 0f), new Vector3(2.1f, 0.1f, 0.34f)); for (int i = 0; i < 9; i++) s.Box(new Vector3(e * (0.3f + 0.21f * i), k * 1.45f, -0.26f), new Vector3(0.09f, 0.08f, 0.2f)); }
            return s.Done("ram works");
        }

        /// <summary>Its face: a painted bumper with teeth of plate across it.</summary>
        static Mesh HeadMesh(int e)
        {
            var s = new Sculpt();
            s.Box(new Vector3(e * 0.12f, 0f, 0f), new Vector3(0.16f, 2.96f, Thick * 2f));
            for (int k = -3; k <= 3; k++) s.Box(new Vector3(e * 0.03f, k * 0.42f, 0f), new Vector3(0.06f, 0.2f, Thick * 1.8f));
            return s.Done("ram head");
        }

        static Mesh EdgeMesh(int e)
        {
            var s = new Sculpt();
            s.Box(new Vector3(e * 0.12f, 0f, -0.565f), new Vector3(0.07f, 2.7f, 0.03f));
            return s.Done("ram edge");
        }

        // ---------------------------------------------------------------- how it moves, and what it hits

        float Off => Depth / Mathf.Max(6f, Rush);

        /// <summary>Where a block's face is: it goes out harder and harder, and stops dead.</summary>
        float Face(Side d)
        {
            float k = Mathf.Clamp01((SlidesFrom - Off) / SlidesFor);
            float ring = k < 1f ? 0f : 0.02f * Mathf.Exp(-(SlidesFrom - SlidesFor - Off) * 9f) * Mathf.Abs(Mathf.Sin((SlidesFrom - SlidesFor - Off) * 40f));
            return Mathf.Lerp(Home, d.Out, k * k) + ring;
        }

        public override void Tick(float dt, Game game)
        {
            Fly(dt);
            float off = Off;
            if (!warned && off < LightsFrom) { warned = true; AudioHub.I.Play(Sfx.Warning, 0.4f, 0.9f); }
            foreach (Side d in sides)
            {
                d.Block.localPosition = new Vector3(d.S * Face(d), 0f, 0f);
                bool lit = off < LightsFrom, slid = off < SlidesFrom - SlidesFor;
                // The lights run up to the gate, faster as it nears, and stay on once the block is out.
                float run = Mathf.Repeat((LightsFrom - off) * 2.1f, 1.25f) * Lights;
                for (int i = 0; i < Lights; i++) Show(d.Floor[i], lit && (off < SlidesFrom || run >= i && run < i + 3.2f));
                Show(d.Edge, lit && (slid || Mathf.Repeat(off * 5f, 1f) < 0.5f));
                if (!slid || d.Slammed) continue;
                d.Slammed = true;
                AudioHub.I.Play(Sfx.Boom, 0.55f, 0.6f);
                Juice.I.Shake(0.1f);
                for (int k = -1; k <= 1; k += 2) Effects.I.Sparks(transform.TransformPoint(new Vector3(d.S * 1.9f, k * 1.45f, -0.5f)), new Color(1f, 0.75f, 0.4f), 4);
            }
            if (Cross(game, Depth, Thick * Tunnel.RingRadius) == Pass.Cleared)
            {
                AudioHub.I.Play(Sfx.WallPass, 0.8f, 0.7f);
                game.AddScore(sides.Count > 1 ? 400 : 300, game.Player.Position);
                Juice.I.Shake(0.15f);
            }
            if (Past && Depth < Tunnel.CameraZ - 14f) Remove();
        }

        void Show(MeshRenderer r, bool lit)
        {
            Material m = lit ? red : dead;
            if (r.sharedMaterial != m) r.sharedMaterial = m;
        }

        protected override bool Touches(Vector2 p, float hull)
        {
            foreach (Side d in sides) if (Meet(d, Face(d), p, hull)) return true;
            return false;
        }

        static bool Meet(Side d, float face, Vector2 p, float hull)
        {
            float x = p.x * d.S;
            return x > face - hull && Mathf.Abs(p.y) < Tall + hull || x > 1.88f - hull;
        }

        // A whole wing, and a little over; and as it will be when it is here.
        const float Wing = 0.17f;
        bool Shuts(float angle)
        {
            var p = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            foreach (Side d in sides) if (Meet(d, d.Out, p, Wing)) return true;
            return false;
        }

        public override bool Threatens(float angle, float within)
        {
            const float deep = Thick * Tunnel.RingRadius;
            return Depth > -deep - 0.5f && Depth - deep < Rush * within && Shuts(angle);
        }

        /// <summary>Only the next one to arrive says where to be: well inside what it leaves open, by the shorter way.</summary>
        public override float LaneAt(float angle)
        {
            const float deep = Thick * Tunnel.RingRadius;
            foreach (WallRam f in flying) if (f != this && f.Depth > -deep - 0.5f && f.Depth < Depth) return float.NaN;
            if (Depth < -deep - 0.5f || Off > 2.2f) return float.NaN;
            float mid, room;
            if (sides.Count > 1) { mid = Mathf.Sin(angle) >= 0f ? Mathf.PI * 0.5f : -Mathf.PI * 0.5f; room = 0.12f; }
            else { mid = sides[0].S > 0 ? Mathf.PI : 0f; room = 0.8f; }
            float d = Tunnel.Delta(angle, mid);
            float to = Mathf.Sign(d) * Mathf.Max(0f, Mathf.Abs(d) - room);
            return Tunnel.Wrap(angle + Mathf.Clamp(to, -1.3f, 1.3f));
        }

        public override bool ShotHits(float angle, float prevZ, float zz, Vector3 a, Vector3 b, int damage, Game game)
        {
            if (!Meets(Depth - Thick * Tunnel.RingRadius, prevZ, zz, a, b, out Vector3 where)) return false;
            Effects.I.Sparks(where, new Color(1f, 0.8f, 0.55f), 2);
            return true;
        }
    }

    /// <summary>
    /// The six cutters sent to collect Krill (RSG-T137): they come up out of the haze in line, the other way from you, and go over your head at full
    /// burn. They are well above the ring, and never turn a gun on you.
    /// </summary>
    public sealed class SixCutters : StageScene
    {
        const int Count = 6;
        const float Speed = 74f, Apart = 15f, From = 205f, Over = 17.5f;
        readonly Transform[] ships = new Transform[Count];
        readonly bool[] heard = new bool[Count];

        public static void Come(Game g)
        {
            SixCutters s = Begin<SixCutters>(g, "Six Cutters");
            Material grey = null, dark = null;
            for (int i = 0; i < Count; i++)
            {
                Transform t = s.ships[i] = Joint(s.transform, "Cutter", Vector3.zero), h = Joint(t, "Hull", Vector3.zero);
                Transform stock = Fleet.Make(h, "GalaxyRaptor", 0, Livery.Red, 8f, 1.2f);
                if (stock != null) Brighten(stock, new Color(2.2f, 2f, 2f), 1.4f);
                else
                {
                    grey ??= Skins.Of(Surface.Plate, new Color(0.34f, 0.35f, 0.39f), 0.9f, 0.05f);
                    dark ??= Skins.Of(Surface.Plate, new Color(0.3f, 0.07f, 0.06f), 0.8f, 0.05f);
                    Bit(h, "Body", Foundry.Hull("cutter body", Rib(-3.6f, 1.4f, 1.1f, 0.3f), Rib(-1f, 2f, 1.4f, 0.4f), Rib(2.4f, 1.2f, 0.9f, 0.25f), Rib(4.4f, 0.3f, 0.3f, 0.08f)), grey);
                    for (int e = -1; e <= 1; e += 2) Bit(h, "Wing", Foundry.Sheet("cutter wing" + e, 5, 2, (u, v) => new Vector3(e * (0.8f + 2.8f * u), 0.2f * u, Mathf.Lerp(-3f, 0.8f - 2.6f * u, v)), (u, v) => 0.16f), dark);
                }
                for (int e = -1; e <= 1; e += 2) Exhaust.Make(t, 0.42f, 4.4f, new Color(1f, 0.45f, 0.2f), new Vector3(e * 0.7f, 0f, -3.7f), Quaternion.identity);
            }
            s.Step(0f);
        }

        protected override void Step(float dt)
        {
            bool any = false;
            for (int i = 0; i < Count; i++)
            {
                Transform t = ships[i];
                float z = From + i * Apart - Speed * Age;
                bool seen = z > -45f;
                if (t.gameObject.activeSelf != seen) t.gameObject.SetActive(seen);
                if (!seen) continue;
                any = true;
                // In line astern, each a little to one side of the last.
                float x = (i % 2 == 0 ? -1f : 1f) * 3.4f, y = Over + 1.1f * Mathf.Sin(Age * 0.9f + i * 1.7f) * 0.5f;
                Vector3 bend = Bend(Mathf.Max(0f, z)) - Bend(0f), on = Bend(Mathf.Max(0f, z) + 4f) - Bend(0f);
                t.position = new Vector3(x, y, z) + bend * Mathf.SmoothStep(0f, 1f, z / 14f);
                Vector3 way = new Vector3(bend.x - on.x, bend.y - on.y, -4f);
                t.rotation = Quaternion.LookRotation(z > 14f ? way : Vector3.back) * Quaternion.Euler(0f, 0f, 7f * Mathf.Sin(Age * 0.8f + i));
                if (heard[i] || z > 6f) continue;
                heard[i] = true;
                AudioHub.I.Play(Sfx.WallPass, 0.7f, 0.55f);
                Juice.I.Shake(0.12f);
            }
            if (!any) Destroy(gameObject);
        }
    }
}
