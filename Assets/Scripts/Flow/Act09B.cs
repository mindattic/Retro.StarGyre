using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace StarGyre
{
    /// <summary>
    /// Campaign stages 86 to 90, the second half of act 9, LASTLIGHT (RSG-T120, RSG-T141). Everything about them is wired from
    /// here, bosses included, so building one edits no shared file. Build a stage with <see cref="StageKit"/>; until it
    /// has a case below, the campaign flies on to the next stage that is built.
    /// </summary>
    public static class Act09B
    {
        /// <summary>The stage by its campaign number, or null while it isn't built.</summary>
        public static LevelDef Stage(int number)
        {
            switch (number)
            {
                case 86: return TheLongLap();
                case 87: return TheDrownedQuarter();
                // 88  STORMWALL, boss THUNDERHEAD (hand-made already, in Levels; a case here would replace it)
                case 89: return TheEye.Level();
                case 90: return RelayFallingLevel.Make();
                default: return null;
            }
        }

        /// <summary>One BossCatalog.Add&lt;TheBoss&gt;(stage, "its signature in a few words") for each boss.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void RegisterBosses()
        {
            BossCatalog.Add<Pursuer>(86, "laps the ring and leaves its slipstream standing behind it as a solid wall of light");
            BossCatalog.Add<Hydra>(87, "five cannon-headed necks; the power of each one broken goes into the beams of the rest");
            BossCatalog.Add<Argus>(89, "opens its shutter on a slice of the ring and stops every shot in it, yours and its own, until it shuts");
            BossCatalog.Add<CordonFlagship>(90, "holds Outer Relay in its grapples and swings her between you as a shield; the couplings on the far side of her are bare");
            BossCatalog.Add<Thunderhead>(88, "calls a bolt down on you through one of its spines, then all of them in a star, and beats up a wind with its wings");
        }

        static HazardStep Do(float delay, Func<Game, Hazard> make) => new HazardStep().Add(delay, make);
        static SceneStep Show(Action<Game> begin, float wait = 0f) => new SceneStep(begin, wait);

        // ---------------------------------------------------------------- 86

        static LevelDef TheLongLap()
        {
            LevelDef l = StageKit.Open(86);
            l.Theme.Fog = new Color(0.16f, 0.1f, 0.27f);
            // Turns: seconds after the last; what stands there (P one pylon, L or R a board shutting that side of the ring, G boards both
            // sides); how far it leans, in degrees.
            Hazard Turns(Game g, params (float after, char kind, float lean)[] list) => LapPylons.Create(g, list);
            // Traffic: seconds after the last row; the eight lanes from yours round, x where there is a patrol craft, H an armoured transport that has to be passed.
            Hazard Traffic(Game g, params (float after, string lanes)[] rows) => PatrolLanes.Create(g, rows);

            l.Add(Show(g => { Haze.Over(g, l.Theme.Fog, 20f, 150f, 0.85f); Silt.Create(g, new Color(0.75f, 0.6f, 0.95f), new Color(0.1f, 0.07f, 0.17f), 22f); }));
            l.Add(new WaveStep(new WaveSpec { Pattern = "333333333333", Also = "Strafer", Streams = 3, SpinTurns = 1.6f, EnterTime = 2.4f, FormationSpin = 0.32f, DiveEvery = 1.9f, FireEvery = 2.5f, ShotSpeed = 18f, TimeLimit = 14f, From = EntryFrom.Behind }));
            l.Add(new BannerStep("", "Turn markers ahead - the arrows point to open space", 2.2f));
            l.Add(Do(0.1f, g => Turns(g, (0f, 'R', 6f), (2.1f, 'L', -8f), (2f, 'P', 12f), (1.9f, 'R', -10f))));
            l.Add(new BannerStep("", "Patrol craft - shoot them or pass them. Go round the striped ones", 1.9f));
            l.Add(Do(0.1f, g => Traffic(g, (0f, "x--x--x-"), (1.5f, "-xx-xx--"), (1.5f, "Hx-x--xx"), (1.4f, "x-xHx-xx"))));
            l.Add(new WaveStep(new WaveSpec { Pattern = "433433433433", Also = "Flanker Charger", Streams = 3, SpinTurns = -1.7f, EnterTime = 2.4f, FormationSpin = 0.36f, DiveEvery = 1.8f, FireEvery = 2.2f, ShotSpeed = 18.5f, TimeLimit = 15f }));
            // The moment: the lights along the rim leave you, one after another, and go on ahead to the storm.
            l.Add(new BannerStep("", "Searchlights along the rim - they have you", 1.8f));
            l.Add(Show(g => RimWatch.Create(g), 15f));
            StageKit.Breather(l, "The way down is lit - free points", 1.9f);
            l.Add(new BannerStep("", "Last lap - full traffic, and the turns are close together", 1.8f));
            l.Add(new TogetherStep(
                Do(0.1f, g => Turns(g, (0.6f, 'G', 0f), (2.1f, 'R', 14f), (1.8f, 'L', 4f), (1.9f, 'P', -20f), (1.6f, 'G', -12f), (1.9f, 'L', 10f), (1.6f, 'R', -4f))),
                Do(1.2f, g => Traffic(g, (0f, "H-------"), (2.2f, "--x---x-"), (2.2f, "x---x---"), (2.2f, "-x---x--"), (2.2f, "x--H----")))));
            l.Add(new WaveStep(new WaveSpec { Pattern = "43B343B343B343", Also = "Flanker Flanker Lancer", Streams = 4, SpinTurns = 1.8f, TwoRings = true, EnterTime = 2.3f, FormationSpin = 0.42f, DiveEvery = 1.6f, FireEvery = 1.9f, ShotSpeed = 19f, TimeLimit = 17f }));
            StageKit.BossFight(l, 86, "Gate pilot ahead - nobody has ever got past him");
            return l;
        }

        // ---------------------------------------------------------------- 87

        static LevelDef TheDrownedQuarter()
        {
            LevelDef l = StageKit.Open(87);
            l.Theme.Fog = new Color(0.075f, 0.17f, 0.25f);
            // Streets: seconds after the last; what is in the way (r a roof just under you, T a tower on its side across the street, L or
            // R one leaning in from that side); how high it lies.
            Hazard Streets(Game g, params (float after, char kind, float high)[] list) => FloodedStreets.Create(g, list);
            // Surges: seconds after the last; how high the water comes, against the middle of the ring; for how long.
            Hazard Surges(Game g, params (float after, float high, float hold)[] list) => StreetWater.Create(g, list);

            l.Add(new OceanCueStep(OceanPhase.Skim));
            l.Add(Show(g => { Haze.Over(g, l.Theme.Fog, 40f, 175f, 0.6f); if (!Biomes.Owned(87)) LowQuarter.Create(g); Silt.Create(g, new Color(0.5f, 0.7f, 0.8f), new Color(0.08f, 0.14f, 0.19f), 17f); }));
            l.Add(new WaveStep(new WaveSpec { Pattern = "APPAPPAPPAPP", Also = "Swarm", Streams = 3, SpinTurns = 1.4f, EnterTime = 2.6f, FormationSpin = 0.28f, DiveEvery = 2f, FireEvery = 2.6f, ShotSpeed = 17f, TimeLimit = 14f }));
            l.Add(new BannerStep("", "Surge coming down the street - climb above it", 2.2f));
            l.Add(Do(0.1f, g => Surges(g, (0f, -3.6f, 2.2f), (1.6f, -0.6f, 2.4f))));
            l.Add(new BannerStep("", "Towers down across the street", 1.8f));
            l.Add(Do(0.1f, g => Streets(g, (0f, 'r', -3f), (2.4f, 'T', 2f), (2.4f, 'L', 0f), (2.2f, 'r', -1f), (2.3f, 'R', 0f))));
            l.Add(new WaveStep(new WaveSpec { Pattern = "CPSCPSCPSCPS", Also = "Carrier", Streams = 3, SpinTurns = -1.5f, EnterTime = 2.6f, FormationSpin = 0.32f, DiveEvery = 1.9f, FireEvery = 2.3f, ShotSpeed = 17.5f, TimeLimit = 15f }));
            // The moment: a sea hangs over the city, and the fishing fleet is still working it.
            l.Add(new BannerStep("", "Water overhead - and lights on it", 1.8f));
            l.Add(Show(g => HangingFleet.Create(g), 15f));
            l.Add(new BannerStep("", "It won't stand much longer - watch the posts", 1.6f));
            l.Add(new GiveWayStep("RBLRB", 2.4f));      // RSG-T301
            StageKit.Breather(l, "Under the fleet - free points", 1.6f);
            l.Add(new BannerStep("", "The whole quarter is moving - stay off the water", 1.8f));
            l.Add(new TogetherStep(
                Do(0.1f, g => Streets(g, (1f, 'T', 4f), (2.7f, 'L', 0f), (2.5f, 'T', 5.4f), (2.5f, 'R', 0f), (2.5f, 'T', 3.8f), (2.4f, 'L', 0f))),
                Do(0.8f, g => Surges(g, (0f, -4.6f, 3f), (1.4f, -4f, 3f), (1.2f, -3.4f, 3.4f)))));
            l.Add(new WaveStep(new WaveSpec { Pattern = "CAPSCAPSCAPSCA", Also = "Tether Homer Minelayer", Streams = 4, SpinTurns = 1.7f, TwoRings = true, EnterTime = 2.5f, FormationSpin = 0.38f, DiveEvery = 1.7f, FireEvery = 2f, ShotSpeed = 18f, TimeLimit = 17f }));
            StageKit.BossFight(l, 87, "Warship surfacing ahead - five guns, five necks");
            return l;
        }
    }

    // ================================================================ 86

    /// <summary>
    /// The turns of the defence circuit: steel pylons frozen into the ice above and below the lane, latticed and lamped, some
    /// carrying a braced marker board that shuts one side of the ring. The arrows on a board point to the side that is open.
    /// </summary>
    public sealed class LapPylons : Reach
    {
        const float Post = 1.35f, Near = 1.5f, Slot = 4.6f, High = 10.4f, Foot = 15.6f;
        static readonly Color Steel = new Color(0.2f, 0.205f, 0.24f), Shadow = new Color(0.085f, 0.085f, 0.105f), Arrow = new Color(1f, 0.36f, 0.08f);

        public static LapPylons Create(Game g, (float after, char kind, float lean)[] list)
        {
            var c = Begin<LapPylons>(g, "Lap Pylons");
            foreach ((float after, char kind, float lean) in list) c.Add(after, kind, lean * Mathf.Deg2Rad);
            return c;
        }

        protected override float Deep => 1.5f;

        protected override bool Solid(Row r, Vector2 p, float hull, float t)
        {
            Vector2 q = Forge.Turn(-r.At * Mathf.Rad2Deg) * p;
            if (r.Kind == 'P') return Mathf.Abs(q.x) < Post + hull;
            float x = r.Kind == 'L' ? -q.x : r.Kind == 'R' ? q.x : Mathf.Abs(q.x);
            return x > (r.Kind == 'G' ? Slot : Near) - hull && Mathf.Abs(q.y) < High + hull;
        }

        protected override void Build(Row r)
        {
            r.T.localRotation = Forge.Turn(r.At * Mathf.Rad2Deg);
            if (r.Kind == 'P') { Pylon(r.T, 0f); return; }
            if (r.Kind != 'L') Board(r.T, 1f, r.Kind == 'G' ? Slot : Near);
            if (r.Kind != 'R') Board(r.T, -1f, r.Kind == 'G' ? Slot : Near);
        }

        static void Pylon(Transform on, float x)
        {
            Transform t = Smith.Node(on, "Pylon", new Vector3(x, 0f, 0f));
            Act01A.Weld(t, "lap-core", Skins.Of(Surface.Plate, Steel * 0.8f, 3f, 0.05f), s =>
            {
                for (int i = 0; i < 9; i++) s.Box(new Vector3(0f, (i - 4f) * 3.5f, 0f), new Vector3(1.5f, 3.3f, 1.5f));
                for (int e = -1; e <= 1; e += 2) for (int i = 0; i < 10; i++) s.Box(new Vector3(e * 0.8f, (i - 4.5f) * 3.4f, -0.3f), new Vector3(0.3f, 2.2f, 0.5f));
            });
            Act01A.Weld(t, "lap-lattice", Skins.Of(Surface.Plate, Steel * 1.5f, 2f, 0.06f), s =>
            {
                s.Truss(new Vector2(0f, -Foot), new Vector2(0f, Foot), 0f, Post * 2f - 0.24f, 2.4f, 0.24f, 14);
                for (int i = -4; i <= 4; i++) s.Box(new Vector3(0f, i * 3.5f, 0f), new Vector3(Post * 2f, 0.42f, 2.6f));
                // Boots driven into the ice at both ends.
                for (int e = -1; e <= 1; e += 2) for (int k = -1; k <= 1; k += 2) s.Beam(new Vector3(k * 1f, e * 11.6f, 0f), new Vector3(k * 4.2f, e * (Foot + 1f), 0f), 0.42f).Beam(new Vector3(0f, e * 11.6f, k * 0.9f), new Vector3(0f, e * (Foot + 1f), k * 4f), 0.42f);
            });
            Act01A.Weld(t, "lap-hazard", Skins.Of(Surface.Hazard, new Color(0.5f, 0.34f, 0.07f), 1.6f, 0.08f), s => { for (int e = -1; e <= 1; e += 2) s.Box(new Vector3(0f, e * 7.9f, -0.1f), new Vector3(1.9f, 1.7f, 1.95f)); });
            Act01A.Weld(t, "lap-ice", Skins.Of(Surface.Ice, new Color(0.34f, 0.3f, 0.45f), 4f, 0.08f), s =>
            {
                for (int e = -1; e <= 1; e += 2) for (int k = 0; k < 7; k++) s.Lump(new Vector3((k - 3f) * 1.7f, e * (Foot + 0.6f * (k % 2)), 1.4f * (k % 3 - 1)), new Vector3(1.9f, 1.3f, 1.9f), Quaternion.Euler(k * 40f, k * 70f, 0f), 0.28f, 7, 4);
            });
            Act01A.Weld(t, "lap-lamps", Look.Glow(Arrow, 1.8f), s => { for (int i = -4; i <= 4; i++) for (int e = -1; e <= 1; e += 2) s.Box(new Vector3(e * 1.1f, i * 3.5f, -1.36f), new Vector3(0.34f, 0.2f, 0.12f)); });
        }

        /// <summary>A pylon at its open edge, and out from it a braced field of plates with the turn's arrows on it.</summary>
        static void Board(Transform on, float side, float from)
        {
            Transform t = Smith.Node(on, "Board");
            Pylon(t, side * (from + Post));
            string name = side > 0f ? "-r" : "-l", far = name + from;
            float In = from + Post * 2f, Out = In + 12f;
            Act01A.Weld(t, "lap-plates" + far, Skins.Of(Surface.Plate, Shadow * 1.6f, 3f, 0.05f), s =>
            {
                for (int i = 0; i < 4; i++) for (int k = 0; k < 5; k++)
                {
                    float x = In + 1.5f + i * 3f, y = (k - 2f) * 4.1f;
                    s.Box(new Vector3(side * x, y, 0.35f * ((i + k) % 2)), new Vector3(2.88f, 3.95f, 0.5f));
                    s.Box(new Vector3(side * x, y, -0.35f), new Vector3(0.16f, 3.8f, 0.3f));
                }
            });
            Act01A.Weld(t, "lap-braces" + far, Skins.Of(Surface.Plate, Steel * 1.4f, 2f, 0.06f), s =>
            {
                foreach (float y in new[] { -High + 0.3f, 0f, High - 0.3f }) s.Truss(new Vector2(side * (In - 1f), y), new Vector2(side * Out, y), 0.1f, 1.1f, 1.7f, 0.2f, 6);
                s.Beam(new Vector3(side * In, -9f, 1.1f), new Vector3(side * Out, 9f, 1.1f), 0.4f).Beam(new Vector3(side * In, 9f, 1.1f), new Vector3(side * Out, -9f, 1.1f), 0.4f);
                // It hangs off a second mast further out, and stays run from there up and down to the ice.
                s.Truss(new Vector2(side * Out, -Foot), new Vector2(side * Out, Foot), 0f, 1.8f, 1.8f, 0.22f, 12);
                for (int e = -1; e <= 1; e += 2) s.Beam(new Vector3(side * Out, e * 9f, 0f), new Vector3(side * (Out + 9f), e * (Foot + 1f), 3f), 0.2f);
            });
            Act01A.Weld(t, "lap-arrows" + far, Look.Glow(Arrow, 1.35f), s =>
            {
                // Chevrons pointing in, to the way through.
                for (int k = 0; k < 2; k++) for (int i = 0; i < 3; i++)
                {
                    float x = In + 1.6f + i * 3.4f, y = (k == 0 ? 1f : -1f) * 4.7f;
                    s.Beam(new Vector3(side * x, y, -0.62f), new Vector3(side * (x + 1.7f), y + 2f, -0.62f), 0.5f).Beam(new Vector3(side * x, y, -0.62f), new Vector3(side * (x + 1.7f), y - 2f, -0.62f), 0.5f);
                }
            });
        }
    }

    /// <summary>
    /// Patrol craft on the same circuit, going your way and slower: cutters in rows of eight lanes, weaving together, and among them
    /// armoured transports. They are all as solid as anything. A cutter comes apart if you shoot it enough; a transport, striped across its tail,
    /// turns every shot and has to be passed.
    /// </summary>
    public sealed class PatrolLanes : Hazard
    {
        const int Lanes = 8, Toughness = 16;
        const float Closing = 27f, Sway = 0.2f, Half = 3.3f, Wide = 1.75f, Big = 1.25f;
        sealed class Craft { public float A, Z, Beat; public int Hp = Toughness, N; public Transform T; public Transform[] Flame; public bool Heavy, Gone, Hit; }
        readonly List<Craft> craft = new List<Craft>();
        float age;

        public static PatrolLanes Create(Game g, (float after, string lanes)[] rows)
        {
            var go = new GameObject("Patrol Lanes");
            go.transform.SetParent(g.HazardRoot, false);
            var p = go.AddComponent<PatrolLanes>();
            float z = 158f, you = g.Player.Angle;
            for (int r = 0; r < rows.Length; r++)
            {
                z += rows[r].after * Closing;
                for (int k = 0; k < Lanes; k++) if (rows[r].lanes[k] != '-') p.craft.Add(new Craft { Heavy = rows[r].lanes[k] == 'H', A = you + k * Tunnel.TwoPi / Lanes, Z = z + 3f * (Forms.Hash(k, r) - 0.5f), Beat = r * 1.7f, N = p.craft.Count });
            }
            return p;
        }

        float Where(Craft c, float t) => c.A + Sway * Mathf.Sin(t * 1.15f + c.Beat);

        public override void Tick(float dt, Game game)
        {
            age += dt;
            PlayerShip ship = game.Player;
            bool any = false;
            foreach (Craft c in craft)
            {
                if (c.Gone) continue;
                any = true;
                c.Z -= Closing * dt;
                if (c.Z > 168f) continue;
                if (c.T == null) Build(c);
                float a = Where(c, age), going = Sway * 1.15f * Mathf.Cos(age * 1.15f + c.Beat);
                c.T.localPosition = Tide.Lane(c.Z) + (Vector3)Yard.At(a, Tunnel.RingRadius, c.Z);
                c.T.localRotation = Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg + 90f) * Quaternion.Euler(2f * Mathf.Sin(age * 1.7f + c.N), going * 40f, -going * 90f);
                for (int k = 0; k < c.Flame.Length; k++) c.Flame[k].localScale = new Vector3(1f, 0.85f + 0.2f * Mathf.Sin(age * 43f + k * 2f + c.N), 1f);
                if (c.Z < -24f) { c.Gone = true; Destroy(c.T.gameObject); continue; }
                if (!c.Hit && ship.Alive && Mathf.Abs(c.Z - ship.Position.z) < Half && ((Vector2)ship.Position - (Vector2)Yard.At(a, Tunnel.RingRadius)).magnitude < Wide + HullHalf * 0.8f) { c.Hit = true; game.PlayerCrash(); }
            }
            if (!any) Remove();
        }

        public override bool Threatens(float angle, float within)
        {
            foreach (Craft c in craft)
            {
                if (c.Gone || c.Z < -Half - 0.5f || c.Z > Closing * within + Half) continue;
                float t = age + Mathf.Max(0f, c.Z / Closing);
                if (Mathf.Abs(Tunnel.Delta(Where(c, t), angle)) < (Wide + 1.5f) / Tunnel.RingRadius) return true;
            }
            return false;
        }

        public override bool ShotHits(float angle, float prevZ, float zz, Vector3 a, Vector3 b, int damage, Game game)
        {
            Craft hit = null;
            foreach (Craft c in craft) if (!c.Gone && c.T != null && c.Z > 2f && c.Z >= prevZ && c.Z <= zz && Mathf.Abs(Tunnel.Delta(Where(c, age), angle)) < 0.2f && (hit == null || c.Z < hit.Z)) hit = c;
            if (hit == null) return false;
            if (hit.Heavy)
            {
                Effects.I.Sparks(b, new Color(0.7f, 0.8f, 1f), 2);
                AudioHub.I.Play(Sfx.Ping, 0.25f);
                return true;
            }
            Effects.I.Sparks(b, Yard.Gold, 2);
            if ((hit.Hp -= damage) > 0) return true;
            Vector3 at = hit.T.position;
            Vfx.I.Fireball(at, 2f, Yard.Hot);
            Breakup.I.Wreck(hit.T, at, new Vector3(0f, 0f, -Closing * 0.6f), 1.5f, 1.5f, 0.4f, 24);
            hit.T.gameObject.SetActive(false);
            Destroy(hit.T.gameObject);
            hit.Gone = true;
            AudioHub.I.Play(Sfx.Boom, 0.7f, 0.9f);
            game.AddScore(200, at);
            return true;
        }

        void Build(Craft c)
        {
            c.T = Smith.Node(transform, c.Heavy ? "Transport" : "Cutter");
            c.T.localScale = Vector3.one * Big;
            Mesh plume = MeshKit.Keep("cutter plume", () => Smith.Membrane(new[] { new Vector2(0.2f, 0f), new Vector2(0.28f, 0.3f), new Vector2(0.16f, 1.1f), new Vector2(0f, 2.3f) }, 10, 1f, 1, 0f));
            c.Flame = new Transform[2];
            for (int k = 0; k < 2; k++) c.Flame[k] = MeshKit.Child(c.T, "Flame", plume, Flare, new Vector3(k == 0 ? -1.05f : 1.05f, c.Heavy ? -0.35f : -0.1f, -2.75f), new Vector3(-90f, 0f, 0f)).transform;
            if (c.Heavy) { Transport(c.T); return; }
            Transform body = Smith.Node(c.T, "Body");
            Color paint = c.N % 3 == 0 ? new Color(1.3f, 1.25f, 1.4f) : new Color(0.75f, 0.85f, 1.2f), under = new Color(0.7f, 0.7f, 0.8f);
            Kitbash.Of("StriderOx_Core").Fill(1.5f, 1.35f, 5.2f).Paint(Livery.Grey, paint, 0.4f).Put(body);
            Kitbash.Of("Bridge_Window").Fill(1.1f, 0.6f, 1.6f).Paint(Livery.Grey, paint, 1f).Put(body, new Vector3(0f, 0.75f, 0.7f));
            for (int s = -1; s <= 1; s += 2)
            {
                Kitbash.Of("HyperFalcon_Engine").Fill(0.75f, 1f, 3.4f).Mirror(s < 0).Paint(Livery.Grey, under, 0f).Put(body, new Vector3(s * 1.05f, -0.1f, -0.9f));
                Kitbash.Of("StarSparrow_Thruster").Fill(0.7f, 0.7f, 0.5f).Paint(Livery.Grey, under, 0f).Put(body, new Vector3(s * 1.05f, -0.1f, -2.6f));
                Kitbash.Of("StriderOx_Fin").Fill(0.14f, 1.2f, 0.9f).Pivot(0f, -1f, 0f).Paint(Livery.Grey, paint, 0f).Put(body, new Vector3(s * 0.6f, 0.5f, -1.8f), new Vector3(0f, 0f, s * -24f));
            }
            Kitbash.Join(body);
            Act01A.Weld(c.T, "cutter-bar", Look.Glow(c.N % 2 == 0 ? new Color(1f, 0.1f, 0.06f) : new Color(0.12f, 0.35f, 1f), 1.8f), s => s.Box(new Vector3(0f, 1.1f, 0.1f), new Vector3(0.8f, 0.12f, 0.18f)).Box(new Vector3(0f, 0.35f, -2.62f), new Vector3(0.7f, 0.09f, 0.08f)));
        }

        /// <summary>An armoured transport: a long hold under lapped slabs, low engines either side, and hazard stripes and amber lamps across its tail,
        /// which is the end of it you see. No bigger than a cutter, so the same room clears it.</summary>
        static void Transport(Transform on)
        {
            Transform body = Smith.Node(on, "Body");
            Color dark = new Color(0.34f, 0.34f, 0.4f);
            Kitbash.Of("GalacticLeopard_Main_Storage").Fill(1.9f, 1.5f, 5.1f).Paint(Livery.Grey, dark, 0f).Put(body);
            Kitbash.Of("Bridge_Window").Fill(1f, 0.5f, 1.2f).Paint(Livery.Grey, dark, 1f).Put(body, new Vector3(0f, 0.85f, 1.7f));
            for (int s = -1; s <= 1; s += 2) Kitbash.Of("HyperFalcon_Engine").Fill(0.7f, 0.8f, 3f).Mirror(s < 0).Paint(Livery.Grey, dark * 0.8f, 0f).Put(body, new Vector3(s * 1.02f, -0.35f, -1.1f));
            Kitbash.Join(body);
            Act01A.Weld(on, "transport-armour", Skins.Of(Surface.Plate, new Color(0.2f, 0.2f, 0.235f), 5f, 0.06f), s =>
            {
                for (int k = 0; k < 4; k++)
                {
                    float z = -1.9f + k * 1.25f;
                    s.Box(new Vector3(0f, 0.86f, z), new Vector3(1.7f, 0.14f, 1.16f), Quaternion.Euler(-3f, 0f, 0f));
                    for (int e = -1; e <= 1; e += 2) s.Box(new Vector3(e * 1.12f, 0.36f, z), new Vector3(0.15f, 1f, 1.16f), Quaternion.Euler(0f, e * 3f, e * 14f));
                }
                s.Box(new Vector3(0f, 0f, -2.5f), new Vector3(1.8f, 1.3f, 0.16f)).Box(new Vector3(0f, -0.82f, 0f), new Vector3(1.2f, 0.16f, 4.6f));
            });
            Act01A.Weld(on, "transport-stripes", Skins.Of(Surface.Hazard, new Color(0.62f, 0.4f, 0.07f), 0.9f, 0.16f), s =>
            {
                for (int e = -1; e <= 1; e += 2) s.Box(new Vector3(0f, e * 0.47f, -2.6f), new Vector3(1.8f, 0.3f, 0.06f));
            });
            Act01A.Weld(on, "transport-lamps", Look.Glow(new Color(1f, 0.55f, 0.1f), 1.8f), s =>
            {
                for (int e = -1; e <= 1; e += 2) s.Box(new Vector3(e * 0.72f, 1f, -2.3f), new Vector3(0.2f, 0.16f, 0.16f));
                s.Box(new Vector3(0f, 0f, -2.6f), new Vector3(1.3f, 0.08f, 0.06f));
            });
        }

        static Material flare;
        static Material Flare => flare != null ? flare : flare = Look.Halo(new Color(0.45f, 0.6f, 1f), 2f);
    }

    /// <summary>
    /// The stage's set piece. Watch towers all along the rim, their decks crowded, every searchlight on you. Then, one tower after another,
    /// the beams let go of you and swing to the storm that turns ahead, until they are all pointing out the same way in.
    /// </summary>
    public sealed class RimWatch : StageScene
    {
        const int Towers = 18, Arms = 26;
        const float Pitch = 24f, Lasts = 11.5f, Turn = 5.2f;
        sealed class Tower { public Transform T, Head, Beam; public MeshRenderer Light, Glare; public float Z, Side, Off, Seen; public Quaternion Aim = Quaternion.identity; public int N; }
        readonly List<Tower> towers = new List<Tower>();
        readonly MeshRenderer[] cloud = new MeshRenderer[Arms];
        MeshRenderer flash;
        static readonly Vector3 Eye = new Vector3(0f, -4f, 72f);

        public static void Create(Game g)
        {
            var w = Begin<RimWatch>(g, "Rim Watch");
            Material soft = Look.Cloud(Color.white, true);
            for (int i = 0; i < Arms; i++) w.cloud[i] = MeshKit.Child(w.transform, "Storm", Look.CloudCard(i), soft, Vector3.zero, Vector3.zero).GetComponent<MeshRenderer>();
            w.flash = MeshKit.Child(w.transform, "Lightning", Look.HaloCard, Look.Halo(new Color(0.6f, 0.8f, 1f), 1f), Eye, Vector3.zero, 30f).GetComponent<MeshRenderer>();
            for (int i = 0; i < Towers; i++) w.Add(i);
            w.Step(0f);
        }

        void Add(int i)
        {
            float side = i % 2 == 0 ? 1f : -1f;
            var t = new Tower { T = Smith.Node(transform, "Tower"), Z = 150f + i * Pitch * 0.5f, Side = side, Off = 5f * Forms.Hash(i, 3), N = i };
            Act01A.Weld(t.T, "rim-shaft", Skins.Of(Surface.Plate, new Color(0.2f, 0.19f, 0.25f), 3.4f, 0.06f, new Color(1f, 0.7f, 0.4f)), s =>
            {
                s.Lathe(new[] { new Vector2(3.4f, -13f), new Vector2(2.2f, -11f), new Vector2(1.5f, -4f), new Vector2(1.5f, -0.6f), new Vector2(3.6f, 0f), new Vector2(3.9f, 0.5f), new Vector2(3.7f, 0.6f), new Vector2(0f, 0.6f) }, 10, Vector3.zero, Quaternion.identity);
                for (int k = 0; k < 5; k++) { float a = k * Tunnel.TwoPi / 5f; s.Beam(new Vector3(Mathf.Cos(a) * 1.4f, -4f, Mathf.Sin(a) * 1.4f), new Vector3(Mathf.Cos(a) * 3.5f, -0.1f, Mathf.Sin(a) * 3.5f), 0.3f); }
                s.Box(new Vector3(0f, 1.5f, 0f), new Vector3(2f, 1.8f, 2f)).Box(new Vector3(0f, 2.5f, 0f), new Vector3(2.5f, 0.24f, 2.5f)).Beam(new Vector3(0.9f, 2.5f, 0.9f), new Vector3(0.9f, 5.4f, 0.9f), 0.12f);
                for (int k = 0; k < 16; k++) { float a = k * Tunnel.TwoPi / 16f, b = a + Tunnel.TwoPi / 16f; Vector3 P(float q, float y) => new Vector3(Mathf.Cos(q) * 3.75f, y, Mathf.Sin(q) * 3.75f); s.Beam(P(a, 0.6f), P(a, 1.5f), 0.08f).Beam(P(a, 1.5f), P(b, 1.5f), 0.09f); }
            });
            Act01A.Weld(t.T, "rim-windows", Look.Glow(new Color(1f, 0.62f, 0.3f), 1.2f), s =>
            {
                for (int k = 0; k < 4; k++) s.Box(Quaternion.Euler(0f, k * 90f, 0f) * new Vector3(0f, 1.7f, 1.02f), new Vector3(1.4f, 0.5f, 0.06f), Quaternion.Euler(0f, k * 90f, 0f));
                for (int k = 0; k < 9; k++) { float a = k * 2.4f, y = -9f + k * 0.85f, r = Mathf.Lerp(2f, 1.5f, k / 8f) + 0.06f; s.Box(new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r), new Vector3(0.1f, 0.3f, 0.5f), Quaternion.Euler(0f, -a * Mathf.Rad2Deg, 0f)); }
            });
            // Everybody has come out to see: a deck full of people along the rail.
            Act01A.Weld(t.T, "rim-people-" + i % 3, Look.Lit(new Color(0.16f, 0.15f, 0.2f), 0.2f), s =>
            {
                for (int k = 0; k < 17; k++)
                {
                    float a = k * Tunnel.TwoPi / 17f + 0.2f * Forms.Hash(k, i % 3), r = 3.1f - 0.7f * Forms.Hash(k, 9), h = 0.86f + 0.2f * Forms.Hash(k, i % 3 + 4);
                    var foot = new Vector3(Mathf.Cos(a) * r, 0.6f, Mathf.Sin(a) * r);
                    Quaternion q = Quaternion.Euler(0f, -a * Mathf.Rad2Deg, 0f);
                    s.Box(foot + new Vector3(0f, h * 0.5f, 0f), new Vector3(0.24f, h, 0.36f), q).Lump(foot + new Vector3(0f, h + 0.16f, 0f), Vector3.one * 0.15f, q, 0f, 6, 4);
                    if (k % 4 == 0) s.Beam(foot + new Vector3(0f, h * 0.85f, 0f), foot + new Vector3(Mathf.Cos(a) * 0.35f, h + 0.5f, Mathf.Sin(a) * 0.35f), 0.1f);
                }
            });
            t.Head = Smith.Node(t.T, "Searchlight", new Vector3(0f, 3.5f, 0f));
            Act01A.Weld(t.Head, "rim-lamp", Smith.Plate(new Color(0.24f, 0.24f, 0.28f), 1.5f), s => s.Lathe(new[] { new Vector2(0f, -1f), new Vector2(0.7f, -0.8f), new Vector2(1f, 0f), new Vector2(1.05f, 0.7f), new Vector2(0.9f, 0.72f), new Vector2(0.8f, 0.2f) }, 14, Vector3.zero, Quaternion.Euler(90f, 0f, 0f)).Beam(new Vector3(-1.2f, -1f, 0f), new Vector3(-1.2f, 0.2f, 0f), 0.22f).Beam(new Vector3(1.2f, -1f, 0f), new Vector3(1.2f, 0.2f, 0f), 0.22f));
            Act01A.Weld(t.Head, "rim-lens", Look.Glow(new Color(1f, 0.93f, 0.78f), 1.7f), s => s.Lathe(new[] { new Vector2(0f, 0.5f), new Vector2(0.86f, 0.42f) }, 14, Vector3.zero, Quaternion.Euler(90f, 0f, 0f)));
            t.Light = MeshKit.Child(t.Head, "Beam", MeshKit.Keep("rim beam", Shaft), Look.Halo(new Color(1f, 0.9f, 0.72f), 1f), new Vector3(0f, 0f, 0.7f), Vector3.zero).GetComponent<MeshRenderer>();
            t.Glare = MeshKit.Child(t.Head, "Glare", Look.HaloCard, Look.Halo(new Color(1f, 0.9f, 0.72f), 1f), new Vector3(0f, 0f, 0.8f), Vector3.zero, 6f).GetComponent<MeshRenderer>();
            towers.Add(t);
        }

        /// <summary>A beam of light, thinning to nothing as it goes and soft at its edges, along +z.</summary>
        static Mesh Shaft()
        {
            var v = new List<Vector3>(); var c = new List<Color>(); var u = new List<Vector2>(); var t = new List<int>();
            const int Rings = 8, Across = 4;
            // Four thin sheets through its middle, so that it reads as a body of light from any side.
            for (int p = 0; p < 4; p++)
            {
                float a = p * Mathf.PI / 4f; var side = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
                int first = v.Count;
                for (int i = 0; i <= Rings; i++) for (int k = 0; k <= Across; k++)
                {
                    float z = i / (float)Rings, x = k * 2f / Across - 1f;
                    v.Add(side * (x * Mathf.Lerp(0.8f, 5.2f, z)) + new Vector3(0f, 0f, z * 86f));
                    c.Add(Color.white * (0.5f * (1f - z) * (1f - z) * (1f - x * x)));
                    u.Add(new Vector2(0.5f, 0.5f));
                }
                for (int i = 0; i < Rings; i++) for (int k = 0; k < Across; k++) { int q = first + i * (Across + 1) + k, r = q + Across + 1; t.AddRange(new[] { q, r, q + 1, q + 1, r, r + 1, q, q + 1, r, q + 1, r + 1, r }); }
            }
            var m = new Mesh { name = "shaft" };
            m.SetVertices(v); m.SetColors(c); m.SetUVs(0, u); m.SetTriangles(t, 0); m.RecalculateNormals(); m.RecalculateBounds();
            return m;
        }

        protected override void Step(float dt)
        {
            bool any = false;
            foreach (Tower t in towers)
            {
                t.Z -= Rail * dt;
                if (t.Z < -34f)
                {
                    if (Age < Lasts && !Ending) t.Z += Towers * Pitch * 0.5f;
                    else { t.T.gameObject.SetActive(false); continue; }
                }
                any = true;
                t.T.localPosition = Tide.Lane(t.Z) + new Vector3(t.Side * (15.5f + t.Off), -3.5f + 2f * Forms.Hash(t.N, 7), t.Z);
                t.T.localRotation = Quaternion.Euler(0f, 0f, t.Side * -5f);
                // First on you, a little behind you, as a hand on a lamp would be; then away, nearest towers last.
                float go = Tunnel.EaseInOut((Age - Turn - 0.16f * (t.N % 9)) / 1.3f);
                Vector3 you = G.Player.Position + new Vector3(Mathf.Sin(Age * 0.9f + t.N), Mathf.Cos(Age * 1.1f + t.N * 2f), 0f) * 1.2f, at = Vector3.Lerp(you, Eye + new Vector3(4f * Mathf.Sin(Age * 0.5f + t.N), 0f, 0f), go);
                Quaternion want = Quaternion.LookRotation(at - t.Head.position);
                t.Aim = dt <= 0f ? want : Quaternion.Slerp(t.Aim, want, 1f - Mathf.Exp(-dt * 5f));
                t.Head.rotation = t.Aim;
                float seen = Mathf.Clamp01((132f - t.Z) / 40f) * Mathf.Clamp01((t.Z + 14f) / 16f);
                Look.Fade(t.Light, new Color(1f, 0.9f, 0.72f) * (0.55f * seen), Color.black, 0.999f);
                t.Glare.transform.rotation = Quaternion.identity;
                float faces = Mathf.Clamp01(-(t.Aim * Vector3.forward).z);
                Look.Fade(t.Glare, new Color(1f, 0.9f, 0.72f) * (seen * (0.12f + 0.75f * faces)), Color.black, 0.999f);
            }
            // The storm: arms of cloud winding in on a dark middle, lit from inside.
            float up = Mathf.Clamp01((Age - 2.5f) / 3f) * Mathf.Clamp01((Lasts + 6f - Age) / 3f), bolt = Mathf.Pow(Mathf.PerlinNoise(Age * 3.1f, 4f), 6f) * 6f;
            for (int i = 0; i < Arms; i++)
            {
                float along = (i / 2) / (Arms / 2f - 1f), a = (i % 2) * Mathf.PI + along * 5.4f - Age * 0.16f, r = Mathf.Lerp(5f, 30f, along);
                cloud[i].transform.localPosition = Eye + new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r * 0.55f, Mathf.Sin(a) * r * 0.2f);
                cloud[i].transform.localScale = new Vector3(1.5f, 0.75f, 1f) * Mathf.Lerp(4.5f, 11f, along);
                cloud[i].transform.localRotation = Quaternion.Euler(0f, 0f, a * 20f);
                Color c = Color.Lerp(new Color(0.42f, 0.55f, 0.8f), new Color(0.16f, 0.15f, 0.32f), along) * (0.62f + bolt * (1f - along) * 0.5f);
                Look.Fade(cloud[i], new Color(c.r * up, c.g * up, c.b * up, 0.8f * up), Color.black, 0.999f);
            }
            Look.Fade(flash, new Color(0.5f, 0.7f, 1f) * (up * (0.16f + 0.25f * bolt)), Color.black, 0.999f);
            if (!any && Age > Lasts + 6f) Destroy(gameObject);
        }

        protected override void OnDestroy() { foreach (Tower t in towers) { Destroy(t.Light.sharedMaterial); Destroy(t.Glare.sharedMaterial); } }
    }

    // ================================================================ 87

    /// <summary>What the drowned quarter is built with.</summary>
    static class Quarter
    {
        public const float Water = -11f;
        public static readonly Color Brick = new Color(0.2f, 0.15f, 0.14f), Plaster = new Color(0.21f, 0.23f, 0.24f), Lamp = new Color(1f, 0.6f, 0.24f);

        static Material Wall(int kind) => Skins.Of(Surface.Stone, (kind % 3 == 0 ? Brick : kind % 3 == 1 ? Plaster : new Color(0.13f, 0.185f, 0.2f)) * 1.15f, 5f, 0.05f);

        /// <summary>A block of flats with its foot at y 0: floors on a frame, balconies, stairs up the outside, a crowded roof. Its street front is at -z. A bare one has lost
        /// everything that stood on it or hung off its end.</summary>
        public static void Block(Transform on, int kind, float wide, float high, float deep, bool bare = false)
        {
            int floors = Mathf.Max(2, Mathf.RoundToInt(high / 3f)), bays = Mathf.Max(2, Mathf.RoundToInt(wide / 2.6f));
            float rise = high / floors, bay = wide / bays;
            string name = $"quarter-{kind}-{wide}-{high}-{deep}-{bare}";
            Act01A.Weld(on, name + "-wall", Wall(kind), s =>
            {
                s.Box(new Vector3(0f, high * 0.5f, 0f), new Vector3(wide - 0.5f, high, deep - 0.5f));
                for (int f = 0; f <= floors; f++) s.Box(new Vector3(0f, f * rise, 0f), new Vector3(wide + 0.25f, 0.42f, deep + 0.25f));
                for (int e = -1; e <= 1; e += 2) for (int b = 0; b <= bays; b++) s.Box(new Vector3((b - bays * 0.5f) * bay, high * 0.5f, e * deep * 0.5f), new Vector3(0.42f, high, 0.34f));
                for (int e = -1; e <= 1; e += 2) for (int b = 0; b <= 2; b++) s.Box(new Vector3(e * wide * 0.5f, high * 0.5f, (b - 1f) * deep * 0.5f), new Vector3(0.34f, high, 0.5f));
                // Parapet, stair head, chimneys.
                for (int e = -1; e <= 1; e += 2) s.Box(new Vector3(0f, high + 0.4f, e * deep * 0.5f), new Vector3(wide + 0.3f, 0.9f, 0.3f)).Box(new Vector3(e * wide * 0.5f, high + 0.4f, 0f), new Vector3(0.3f, 0.9f, deep));
                if (bare) return;
                s.Box(new Vector3(-wide * 0.22f, high + 1.2f, deep * 0.12f), new Vector3(wide * 0.26f, 2.3f, deep * 0.4f)).Box(new Vector3(wide * 0.3f, high + 1.3f, deep * 0.2f), new Vector3(0.7f, 2.4f, 1.6f));
            });
            Act01A.Weld(on, name + "-dark", Look.Lit(new Color(0.025f, 0.04f, 0.055f), 0.1f), s =>
            {
                for (int f = 0; f < floors; f++)
                {
                    for (int e = -1; e <= 1; e += 2) for (int b = 0; b < bays; b++) if (!Home(kind, f, b, e)) s.Box(new Vector3((b + 0.5f - bays * 0.5f) * bay, (f + 0.52f) * rise, e * (deep * 0.5f - 0.2f)), new Vector3(bay * 0.6f, rise * 0.52f, 0.12f));
                    for (int e = -1; e <= 1; e += 2) for (int b = 0; b < 2; b++) if (!Home(kind + 3, f, b, e)) s.Box(new Vector3(e * (wide * 0.5f - 0.2f), (f + 0.52f) * rise, (b - 0.5f) * deep * 0.5f), new Vector3(0.12f, rise * 0.5f, deep * 0.26f));
                }
            });
            Act01A.Weld(on, name + "-lit", Look.Glow(Lamp, 0.8f), s =>
            {
                for (int f = 0; f < floors; f++)
                {
                    for (int e = -1; e <= 1; e += 2) for (int b = 0; b < bays; b++) if (Home(kind, f, b, e)) for (int h = -1; h <= 1; h += 2) s.Box(new Vector3((b + 0.5f - bays * 0.5f) * bay + h * bay * 0.155f, (f + 0.52f) * rise, e * (deep * 0.5f - 0.2f)), new Vector3(bay * 0.27f, rise * 0.5f, 0.12f));
                    for (int e = -1; e <= 1; e += 2) for (int b = 0; b < 2; b++) if (Home(kind + 3, f, b, e)) s.Box(new Vector3(e * (wide * 0.5f - 0.2f), (f + 0.52f) * rise, (b - 0.5f) * deep * 0.5f), new Vector3(0.12f, rise * 0.5f, deep * 0.24f));
                }
            });
            Act01A.Weld(on, name + "-iron", Smith.Plate(new Color(0.17f, 0.115f, 0.09f), 2f), s =>
            {
                for (int f = 1; f < floors; f++) for (int b = 0; b < bays; b++)
                {
                    if (Forms.Hash(kind * 7 + f, b) < 0.5f) continue;
                    float x = (b + 0.5f - bays * 0.5f) * bay, y = f * rise + 0.25f;
                    s.Box(new Vector3(x, y, -deep * 0.5f - 0.6f), new Vector3(bay * 0.8f, 0.14f, 1f)).Beam(new Vector3(x - bay * 0.4f, y + 0.9f, -deep * 0.5f - 1.08f), new Vector3(x + bay * 0.4f, y + 0.9f, -deep * 0.5f - 1.08f), 0.09f);
                    for (int k = -2; k <= 2; k++) s.Beam(new Vector3(x + k * bay * 0.19f, y, -deep * 0.5f - 1.08f), new Vector3(x + k * bay * 0.19f, y + 0.9f, -deep * 0.5f - 1.08f), 0.06f);
                }
                if (bare) return;
                // A water tank on legs, aerials, and a fire stair down one end.
                var tank = new Vector3(wide * 0.12f, high + 2.6f, -deep * 0.15f);
                s.Lathe(new[] { new Vector2(0f, 1.5f), new Vector2(1.05f, 0.95f), new Vector2(1f, -0.9f), new Vector2(0f, -0.9f) }, 10, tank, Quaternion.identity);
                for (int e = 0; e < 4; e++) s.Beam(tank + new Vector3(e < 2 ? -0.7f : 0.7f, -0.9f, e % 2 == 0 ? -0.7f : 0.7f), tank + new Vector3(e < 2 ? -0.85f : 0.85f, -2.5f, e % 2 == 0 ? -0.85f : 0.85f), 0.13f);
                s.Beam(new Vector3(-wide * 0.3f, high, 0.4f), new Vector3(-wide * 0.3f, high + 6f, 0.4f), 0.12f).Beam(new Vector3(-wide * 0.3f - 0.8f, high + 5f, 0.4f), new Vector3(-wide * 0.3f + 0.8f, high + 5f, 0.4f), 0.07f).Beam(new Vector3(-wide * 0.3f - 0.6f, high + 4.3f, 0.4f), new Vector3(-wide * 0.3f + 0.6f, high + 4.3f, 0.4f), 0.07f);
                for (int f = 0; f < floors; f++) s.Beam(new Vector3(wide * 0.5f + 0.5f, f * rise, (f % 2 == 0 ? -1f : 1f) * deep * 0.3f), new Vector3(wide * 0.5f + 0.5f, (f + 1) * rise, (f % 2 == 0 ? 1f : -1f) * deep * 0.3f), 0.26f);
            });
        }

        static bool Home(int kind, int floor, int bay, int e) => Forms.Hash(kind * 31 + floor * 5, bay + e * 3) > 0.74f;

        /// <summary>Broken water standing round something at the waterline.</summary>
        public static void Wash(Transform on, float wide, float deep) => Act01A.Weld(on, $"quarter-wash-{wide}-{deep}", Look.Lit(new Color(0.36f, 0.5f, 0.56f), 0.25f), s =>
        {
            for (int i = 0; i < 18; i++)
            {
                float u = i / 18f * 4f; int e = (int)u; float k = u - e - 0.5f;
                Vector3 p = e == 0 ? new Vector3(k * wide, 0f, -deep * 0.5f - 0.3f) : e == 1 ? new Vector3(wide * 0.5f + 0.3f, 0f, k * deep) : e == 2 ? new Vector3(-k * wide, 0f, deep * 0.5f + 0.3f) : new Vector3(-wide * 0.5f - 0.3f, 0f, -k * deep);
                s.Lump(p, new Vector3(1.5f, 0.32f, 1.1f) * (0.7f + 0.6f * Forms.Hash(i, 2)), Quaternion.Euler(0f, 57f * i, 0f), 0.3f, 6, 4);
            }
        });
    }

    /// <summary>The quarter itself: two rows of flats up to their upper floors in the sea, some of them leaning, lamps in the windows that are still
    /// lived in, and walkways roped from roof to roof.</summary>
    public sealed class LowQuarter : StageScene
    {
        const int Count = 26;
        const float Pitch = 15f;
        sealed class House { public Transform T, Wash; public float Z, Side, Off, Lean, Down; }
        readonly List<House> houses = new List<House>();
        readonly List<MeshRenderer> hidden = new List<MeshRenderer>();
        static LowQuarter live;
        bool draining;
        float fallen;

        /// <summary>The Hydra is sunk: the sea in the streets begins to go down, and the walls come up out of it.</summary>
        public static void Drain() { if (live != null) live.draining = true; }

        public static void Create(Game g)
        {
            var q = live = Begin<LowQuarter>(g, "Low Quarter");
            for (int i = 0; i < Count; i++)
            {
                float side = i % 2 == 0 ? 1f : -1f;
                int k = i % 6;
                float wide = 11f + 2f * (k % 3), high = 18f + 5f * ((k * 2) % 5), deep = 11f;
                var h = new House { T = Smith.Node(q.transform, "House"), Side = side, Z = -16f + (i / 2 + (side > 0f ? 0f : 0.5f)) * Pitch, Off = 18.6f + 5f * Forms.Hash(i, 2), Lean = i % 4 == 1 ? 9f : i % 7 == 3 ? -6f : 0f, Down = -6f - 6f * Forms.Hash(i, 6) };
                Transform b = Smith.Node(h.T, "Block");
                b.localRotation = Quaternion.Euler(0f, side * 90f, 0f);      // its front to the street
                Quarter.Block(b, k, wide, high, deep);
                Transform w = Smith.Node(h.T, "Wash");
                w.localRotation = b.localRotation;
                w.localPosition = new Vector3(0f, -h.Down + 0.3f, 0f);
                h.Wash = w;
                Quarter.Wash(w, wide, deep);
                q.houses.Add(h);
            }
            // The open sea's rock spires have no business in a street.
            if (Railscape.I != null) foreach (MeshRenderer r in Railscape.I.GetComponentsInChildren<MeshRenderer>(true)) if (r.name == "Spire") { r.enabled = false; q.hidden.Add(r); }
            q.Step(0f);
        }

        protected override void Step(float dt)
        {
            if (draining) fallen = Mathf.Min(5f, fallen + dt * 1.1f);
            foreach (House h in houses)
            {
                h.Z -= Rail * dt;
                if (h.Z < -26f) h.Z += Count / 2 * Pitch;
                h.T.localPosition = Tide.Lane(h.Z) + new Vector3(h.Side * h.Off, Quarter.Water + h.Down + fallen, h.Z);
                h.T.localRotation = Quaternion.Euler(0f, 0f, -h.Side * h.Lean * 0.4f);
                h.Wash.localPosition = new Vector3(0f, 0.3f - h.Down - fallen, 0f);
            }
        }

        protected override void OnDestroy() { foreach (MeshRenderer r in hidden) if (r != null) r.enabled = true; }     // all it is made of is kept
    }

    /// <summary>
    /// What stands in the flooded streets: a roof just under the way you fly, a tower fallen across from one row of houses to
    /// the other, or one that has come down on its neighbour and leans half across the ring.
    /// </summary>
    public sealed class FloodedStreets : Reach
    {
        const float Thick = 2.3f, Lip = 2.4f;

        public static FloodedStreets Create(Game g, (float after, char kind, float high)[] list)
        {
            var c = Begin<FloodedStreets>(g, "Flooded Streets");
            foreach ((float after, char kind, float high) in list) { Row r = c.Add(after, kind, 0f); r.Swing = high; }
            return c;
        }

        protected override float Deep => 2.6f;
        const float Tilt = 7f, Slump = 24f;

        // A fallen tower lies a little out of level; a leaning one is judged square to its own face.
        protected override bool Solid(Row r, Vector2 p, float hull, float t)
        {
            if (r.Kind == 'r') return p.y < r.Swing + hull;
            if (r.Kind == 'T') { Vector2 q = Forge.Turn(-Way(r) * Tilt) * (p - new Vector2(0f, r.Swing)); return Mathf.Abs(q.y) < Thick + hull; }
            float s = r.Kind == 'R' ? 1f : -1f;
            Vector2 n = Forge.Turn(s * Slump) * new Vector2(s, 0f);
            return Vector2.Dot(p, n) > Lip - hull;
        }

        static float Way(Row r) => r.N % 2 == 0 ? 1f : -1f;

        protected override void Build(Row r)
        {
            if (r.Kind == 'r')
            {
                // Its roof stands Swing above the middle; the foot is far down in the water.
                Transform b = Smith.Node(r.T, "Roof", new Vector3(0f, r.Swing - 15f - 0.85f, 0f));
                Block(b, 40 + r.N % 2, 27f, 15f, 5f);
                Transform w = Smith.Node(r.T, "Wash", new Vector3(0f, Quarter.Water + 0.3f, 0f));
                Quarter.Wash(w, 27f, 5f);
                return;
            }
            if (r.Kind == 'T')
            {
                Transform b = Smith.Node(r.T, "Fallen Tower", new Vector3(0f, r.Swing, 0f));
                b.localRotation = Forge.Turn(Way(r) * Tilt + 90f);
                Transform lie = Smith.Node(b, "Lie", new Vector3(0f, -21f, 0f));
                Block(lie, 43 + r.N % 2, Thick * 2f - 0.25f, 42f, 4.8f, true);
                Rubble(r.T, new Vector3(-15f, r.Swing - Way(r) * 2f, 0f)); Rubble(r.T, new Vector3(15f, r.Swing + Way(r) * 2f, 0f));
                return;
            }
            float s = r.Kind == 'R' ? 1f : -1f;
            Transform lean = Smith.Node(r.T, "Leaning Tower");
            lean.localRotation = Forge.Turn(s * Slump);
            Transform stand = Smith.Node(lean, "Stand", new Vector3(s * (Lip + 6.6f), -21f, 0f));
            Block(stand, 46 + r.N % 2, 13f, 38f, 5f);
            Rubble(r.T, new Vector3(s * 15f, -11f, 0f));
        }

        static void Block(Transform on, int kind, float wide, float high, float deep, bool lying = false)
        {
            Quarter.Block(on, kind, wide, high, deep, true);
            // Weed and water still running off what the sea has had.
            Act01A.Weld(on, $"street-weed-{wide}-{high}", Skins.Of(Surface.Hide, new Color(0.06f, 0.13f, 0.075f), 1.6f, 0.05f), s =>
            {
                for (int i = 0; i < 26; i++)
                {
                    float x = (Forms.Hash(i, 1) - 0.5f) * wide * 0.94f, y = high * (0.12f + 0.86f * Forms.Hash(i, 2)), l = 1f + 2f * Forms.Hash(i, 3);
                    Vector3 down = lying ? Vector3.right * (x > 0f ? 1f : -1f) * 0.4f + Vector3.up * 0.3f : Vector3.down;
                    var root = new Vector3(x, y, -deep * 0.5f - 0.24f);
                    s.Tube(new[] { root, root + down * l * 0.5f + new Vector3(0.12f, 0f, -0.1f), root + down * l }, new[] { 0.2f, 0.15f, 0f }, 5, 0.4f);
                }
            });
        }

        static void Rubble(Transform on, Vector3 at)
        {
            Transform t = Smith.Node(on, "Rubble", at);
            Act01A.Weld(t, "street-rubble", Skins.Of(Surface.Stone, Quarter.Plaster * 0.95f, 4f, 0.05f), s =>
            {
                for (int i = 0; i < 16; i++) s.Box(new Vector3(6f * (Forms.Hash(i, 1) - 0.5f), 7f * (Forms.Hash(i, 2) - 0.5f), 5f * (Forms.Hash(i, 3) - 0.5f)), new Vector3(2.6f, 0.7f, 2f) * (0.6f + 0.8f * Forms.Hash(i, 4)), Quaternion.Euler(140f * Forms.Hash(i, 5), 160f * Forms.Hash(i, 6), 90f * Forms.Hash(i, 7)));
                for (int i = 0; i < 12; i++) { var p = new Vector3(5f * (Forms.Hash(i, 11) - 0.5f), 6f * (Forms.Hash(i, 12) - 0.5f), -2.4f); s.Beam(p, p + new Vector3(2f * (Forms.Hash(i, 13) - 0.5f), 2f * (Forms.Hash(i, 14) - 0.5f), -1.2f), 0.1f); }
            });
        }
    }

    /// <summary>
    /// The water in the streets lifting: a front that comes down between the houses, and behind it the whole sea a storey or two higher.
    /// It is as solid as the ground to a ship at this speed.
    /// </summary>
    public sealed class StreetWater : Hazard
    {
        const int Nx = 27, Nz = 58;
        const float Wide = 62f, Pitch = 3.1f, Back = -18f, Front = 62f, Slope = 26f, Climb = 1.1f;
        readonly List<Vector3> surges = new List<Vector3>();      // when it is at the ring, how high, until when
        readonly Vector3[] grid = new Vector3[Nx * Nz];
        Weave water, foam;
        Weave[] sheets;
        internal static readonly Vector2[] Kinds = { new Vector2(0f, 0.45f), new Vector2(0.9f, 1f) };
        float age, flown, last, hurt;

        public static StreetWater Create(Game g, (float after, float high, float hold)[] list)
        {
            var go = new GameObject("Street Water");
            go.transform.SetParent(g.HazardRoot, false);
            var w = go.AddComponent<StreetWater>();
            float at = 170f / Front + 0.2f;
            foreach ((float after, float high, float hold) in list)
            {
                at += after;
                w.surges.Add(new Vector3(at, high, at + Climb + hold));
                at += Climb + hold + Climb;
            }
            w.last = at;
            Material wet = Weave.Water(new Color(0.03f, 0.1f, 0.15f), new Color(0.085f, 0.32f, 0.42f), new Color(0.5f, 0.68f, 0.74f));
            w.water = new Weave(go.transform, "Surge", wet);
            w.foam = new Weave(go.transform, "Crest", wet);
            w.sheets = new[] { w.water, w.foam };
            AudioHub.I.Play(Sfx.Warning, 0.5f, 0.6f);
            return w;
        }

        /// <summary>How high it stands at this depth, t from now.</summary>
        float Level(float z, float t)
        {
            float when = age + t - z / Front, up = 0f;
            foreach (Vector3 s in surges) up = Mathf.Max(up, (s.y - Quarter.Water) * Tunnel.EaseInOut((when - s.x) / Climb + 0.5f) * (1f - Tunnel.EaseInOut((when - s.z) / Climb)));
            return Quarter.Water - 1.4f + up * (1f + 1.4f / 8f);
        }

        public override void Tick(float dt, Game game)
        {
            age += dt; flown += Tide.Pace * dt; hurt -= dt;
            Draw();
            PlayerShip ship = game.Player;
            if (hurt <= 0f && ship.Alive && ship.Position.y < Level(ship.Position.z, 0f) + 0.15f)
            {
                hurt = 0.7f;
                Effects.I.Burst(ship.Position, new Color(0.5f, 0.7f, 0.8f), 2f, 14, false);
                game.PlayerCrash();
            }
            if (age > last + 1f) Remove();
        }

        void Draw()
        {
            int row = Mathf.FloorToInt(flown / Pitch);
            float slip = Mathf.Repeat(flown, Pitch);
            for (int k = 0; k < Nz; k++)
            {
                float z = Back + k * Pitch - slip, level = Level(z, 0f);
                Vector3 lane = Tide.Lane(z);
                for (int i = 0; i < Nx; i++)
                {
                    float x = (i / (Nx - 1f) - 0.5f) * Wide, n = Forms.Hash(i, (row + k) % 97) - 0.5f;
                    // Kept calm where it is judged, so that it kills where it is seen.
                    float rough = Mathf.Lerp(0.3f, 1f, Mathf.Clamp01(Mathf.Abs(z) / 14f)), h = 0.5f * Mathf.Sin(x * 0.33f + (row + k) * 0.9f + age * 2.1f) + 0.7f * n;
                    grid[k * Nx + i] = new Vector3(x + 1.2f * n, level + h * rough - 0.25f, z) + lane;
                }
            }
            water.Clear(); foam.Clear();
            for (int k = 0; k + 1 < Nz; k++)
            {
                float z = Back + k * Pitch - slip, rise = Level(z, 0f) - Level(z + Pitch, 0f);
                bool under = Mathf.Max(Level(z, 0f), Level(z + Pitch, 0f)) < Quarter.Water - 0.9f;
                if (under) continue;
                for (int i = 0; i + 1 < Nx; i++)
                {
                    Vector3 a = grid[k * Nx + i], b = grid[k * Nx + i + 1], c = grid[(k + 1) * Nx + i], d = grid[(k + 1) * Nx + i + 1];
                    // Where the front stands steep it is torn white, in streaks that hold together as they come.
                    Weave Of(int t) => Mathf.Abs(rise) > 0.5f && Mathf.PerlinNoise(i * 0.31f + t * 0.4f + 7f, (row + k) * 0.23f + t * 0.3f) + 0.22f * (Forms.Hash(i * 2 + t, row + k) - 0.5f) > 0.66f - Mathf.Abs(rise) * 0.05f ? foam : water;
                    if ((i + k + row) % 2 == 0) { Of(0).Tri(a, c, b); Of(1).Tri(b, c, d); } else { Of(0).Tri(a, c, d); Of(1).Tri(a, d, b); }
                }
            }
            Weave.Wet(sheets, Kinds);
        }

        public override bool Threatens(float angle, float within)
        {
            float y = Mathf.Sin(angle) * Tunnel.RingRadius, reach = Mathf.Max(within, 0.9f);
            for (float t = 0f; t <= reach; t += 0.12f) if (y < Level(0f, t) + 1.6f) return true;
            return false;
        }

        public override bool ShotHits(float angle, float prevZ, float zz, Vector3 a, Vector3 b, int damage, Game game)
        {
            if (b.y - Tide.Lane(zz).y > Level(zz, 0f)) return false;
            Effects.I.Sparks(b, new Color(0.5f, 0.75f, 0.85f), 2);
            return true;
        }

        void OnDestroy() => Brine.Release(gameObject);
    }

    /// <summary>
    /// The stage's set piece: another sea hanging over the city, and on the underside of it the fishing fleet, going the other way about its
    /// work, masts down, nets out, lamps lit, signalling a count from one boat to the next.
    /// </summary>
    public sealed class HangingFleet : StageScene
    {
        const int Count = 11, Nx = 15, Nz = 40;
        const float High = 19.5f, Wide = 78f, Pitch = 4.6f, Back = -18f, Lasts = 13f;
        sealed class Boat { public Transform T, Net; public float Z, X, Beat; public MeshRenderer Lamp; public bool Heard; }
        readonly List<Boat> boats = new List<Boat>();
        readonly Vector3[] grid = new Vector3[Nx * Nz];
        Weave sea, foam;
        Weave[] sheets;
        float flown;
        // A number, sent and sent again.
        const string Message = "1110111011100010100010101000000000";

        public static void Create(Game g)
        {
            var f = Begin<HangingFleet>(g, "Hanging Fleet");
            Material wet = Weave.Water(new Color(0.03f, 0.1f, 0.14f), new Color(0.07f, 0.26f, 0.35f), new Color(0.45f, 0.6f, 0.66f));
            f.sea = new Weave(f.transform, "Hanging Sea", wet);
            f.foam = new Weave(f.transform, "White Water", wet);
            f.sheets = new[] { f.sea, f.foam };
            for (int i = 0; i < Count; i++)
            {
                var b = new Boat { T = Smith.Node(f.transform, "Boat"), Z = 172f + i * 15f, X = (i % 3 - 1) * 11f + 3f * (Forms.Hash(i) - 0.5f), Beat = i * 0.41f };
                Vessel.Make(b.T, i % 4 == 2 ? 2 : 1, i, out b.Lamp);
                // Her net, hung out from the derrick and trailing off behind on its floats.
                b.Net = Smith.Node(b.T, "Net", new Vector3(0f, 3.4f, -4.4f));
                Act01A.Weld(b.Net, "fleet-net", Look.Lit(new Color(0.24f, 0.29f, 0.25f), 0.2f), s =>
                {
                    Vector3 P(float u, float v) => new Vector3((u - 0.5f) * (3.4f - 2.2f * v), -1.6f * v * v + 1.4f * Mathf.Sin(u * Mathf.PI) * v, -7.5f * v);
                    for (int k = 0; k <= 6; k++) for (int j = 0; j < 6; j++) s.Beam(P(k / 6f, j / 6f), P(k / 6f, (j + 1) / 6f), 0.06f);
                    for (int j = 1; j <= 6; j++) for (int k = 0; k < 6; k++) s.Beam(P(k / 6f, j / 6f), P((k + 1) / 6f, j / 6f), 0.06f);
                    for (int k = 0; k <= 6; k += 2) s.Lump(P(k / 6f, 0f), Vector3.one * 0.24f, Quaternion.identity, 0f, 6, 4);
                });
                // Her crew: at the rail and on the foredeck.
                Act01A.Weld(b.T, "fleet-crew", Look.Lit(new Color(0.42f, 0.27f, 0.08f), 0.25f), s =>
                {
                    for (int k = 0; k < 4; k++) { var p = new Vector3(k % 2 == 0 ? 0.8f : -0.75f, 1f, k < 2 ? -2.6f + k * 1.3f : 2.4f + k * 0.4f); s.Box(p + new Vector3(0f, 0.55f, 0f), new Vector3(0.36f, 1.1f, 0.3f)).Lump(p + new Vector3(0f, 1.28f, 0f), Vector3.one * 0.19f, Quaternion.identity, 0f, 6, 4).Beam(p + new Vector3(0f, 0.95f, 0f), p + new Vector3(0.1f, 1.5f, k % 2 == 0 ? 0.5f : -0.5f), 0.12f); }
                });
                f.boats.Add(b);
            }
            f.Step(0f);
        }

        static float Swell(float x, float s, float t) => 0.9f * Mathf.Sin(x * 0.2f + s * 0.11f + t * 1.3f) + 0.5f * Mathf.Sin(x * 0.11f - s * 0.19f - t);

        protected override void Step(float dt)
        {
            flown += Rail * dt;
            // It comes over from ahead and passes off behind.
            float edge = 172f - flown, end = 172f + (Lasts * Rail) - flown;
            int row = Mathf.FloorToInt(flown / Pitch);
            float slip = Mathf.Repeat(flown, Pitch);
            for (int k = 0; k < Nz; k++)
            {
                float z = Back + k * Pitch - slip;
                Vector3 lane = Tide.Lane(z);
                float away = Mathf.Max(0f, Mathf.Max(edge - z, z - end)) * 0.5f;        // its edges curl up out of sight
                for (int i = 0; i < Nx; i++)
                {
                    float x = (i / (Nx - 1f) - 0.5f) * Wide, n = Forms.Hash(i, (row + k) % 97) - 0.5f;
                    grid[k * Nx + i] = new Vector3(x + 2f * n, High + Swell(x, z + flown, Age) + 0.9f * n + 0.004f * x * x + away * away * 0.2f, z) + lane;
                }
            }
            sea.Clear(); foam.Clear();
            for (int k = 0; k + 1 < Nz; k++)
            {
                float z = Back + k * Pitch - slip;
                if (z < edge - 22f || z > end + 22f) continue;
                for (int i = 0; i + 1 < Nx; i++)
                {
                    Vector3 a = grid[k * Nx + i], b = grid[k * Nx + i + 1], c = grid[(k + 1) * Nx + i], d = grid[(k + 1) * Nx + i + 1];
                    Weave w = Forms.Hash(i * 5 + 1, (row + k) % 211) < 0.07f || Mathf.Abs(z - edge) < 7f ? foam : sea;
                    if ((i + k + row) % 2 == 0) { w.Tri(a, b, c); w.Tri(b, d, c); } else { w.Tri(a, d, c); w.Tri(a, b, d); }
                }
            }
            Weave.Wet(sheets, StreetWater.Kinds);
            foreach (Boat b in boats)
            {
                b.Z -= Rail * 0.86f * dt;
                bool on = b.Z > -30f && b.Z < 172f;
                if (b.T.gameObject.activeSelf != on) b.T.gameObject.SetActive(on);
                if (!on) continue;
                float roll = 6f * Mathf.Sin(Age * 1.05f + b.Beat * 5f);
                b.T.localPosition = Tide.Lane(b.Z) + new Vector3(b.X, High + Swell(b.X, b.Z + flown, Age) - 0.35f, b.Z);
                b.T.localRotation = Quaternion.Euler(4f * Mathf.Sin(Age * 0.8f + b.Beat * 3f), 180f, 180f + roll);
                b.Net.localRotation = Quaternion.Euler(6f * Mathf.Sin(Age * 1.4f + b.Beat), 5f * Mathf.Sin(Age * 0.9f + b.Beat * 2f), 0f);
                bool send = b.Z < 90f && Message[(int)((Age * 6.5f + b.Beat * 7f) % Message.Length)] == '1';
                float near = Mathf.Clamp01((118f - b.Z) / 30f);
                b.Lamp.enabled = near > 0f;
                b.Lamp.transform.rotation = Quaternion.identity;
                b.Lamp.transform.localScale = Vector3.one * (send ? 4.6f : 1.4f);
                Look.Fade(b.Lamp, new Color(1f, 0.85f, 0.6f) * ((send ? 0.9f : 0.3f) * near), Color.black, 0.999f);
                if (!b.Heard && b.Z < 46f) { b.Heard = true; AudioHub.I.Play(Sfx.Ping, 0.4f, 1.3f); }
            }
            if (Age > Lasts + 11f) Destroy(gameObject);
        }

        protected override void OnDestroy()
        {
            // The boats' hulls and the woven water are its own; the welded nets and crews are kept for next time.
            foreach (Boat b in boats) foreach (string keep in new[] { "fleet-net", "fleet-crew" }) foreach (MeshFilter m in b.T.GetComponentsInChildren<MeshFilter>(true)) if (m.name == keep) m.sharedMesh = null;
            Brine.Release(gameObject);
        }
    }
}
