using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static StarGyre.Shipwright;

namespace StarGyre
{
    /// <summary>An owned hull in paint of our own mixing (RSG-T135): the pack's livery with a tint worked into it, on a copy of its material, so
    /// that it lasts through the entrance and through every flash.</summary>
    static class Refit
    {
        static readonly Dictionary<string, Material> coats = new Dictionary<string, Material>();

        /// <summary>Nose along +z about its middle. Where the pack isn't here, without puts it together from parts.</summary>
        public static Transform Ship(Transform on, string family, int pick, float length, float glow, Color tint, Action<Transform> without)
        {
            Transform ship = SiegeYard.Ship(on, family, pick, Livery.Grey, length, glow, Vector3.zero, without);
            foreach (MeshRenderer r in ship.GetComponentsInChildren<MeshRenderer>())
            {
                Material was = r.sharedMaterial;
                if (was == null || !was.name.StartsWith("fleet-")) continue;
                string key = was.name + tint;
                if (!coats.TryGetValue(key, out Material m) || m == null)
                {
                    m = new Material(was) { name = key };
                    Color c = m.GetColor("_BaseColor") * tint;
                    c.a = 1f;
                    m.SetColor("_BaseColor", c);
                    coats[key] = m;
                }
                r.sharedMaterial = m;
            }
            return ship;
        }

        /// <summary>Turned about the way to the player: x runs out from the middle at this angle.</summary>
        public static Vector3 Spoke(float angle) => new Vector3(0f, 0f, angle * Mathf.Rad2Deg);
    }

    /// <summary>
    /// Stage 56, THE BELL SHAFT: FIREBRAND (RSG-T135), a narrow-waisted incendiary gunship on a grapple cable. She swings the width of the shaft on it,
    /// and at the end of every swing her fins flare to stop her, the armour over her bow gapes and she leans in to light one more of the eight burners
    /// that stand round the ring. When the last is lit they all go up together, except where one has been shot out. The burner in her bow
    /// is bare for as long as she leans. When the cable parts there is nothing under her but the shaft.
    /// </summary>
    public sealed class Firebrand : KitBoss
    {
        static readonly Color Fire = new Color(1f, 0.42f, 0.08f), White = new Color(1f, 0.78f, 0.42f);
        const int Fins = 4, Jaws = 5, Pots = 8;
        /// <summary>The cable from what it is made fast to down to her, how high that is, and how far she swings on it, in radians.</summary>
        const float Cable = 17f, Hook = 16.2f, Wide = 0.4f;

        sealed class Fin { public Skeleton.Hinge Root, Tip; }

        readonly Fin[] fins = new Fin[Fins];
        readonly Skeleton.Hinge[] jaws = new Skeleton.Hinge[Jaws];
        readonly Transform[] drives = new Transform[3];
        readonly List<MeshRenderer> gills = new List<MeshRenderer>();
        Skeleton.Float keel;
        Skeleton.Hinge neck;
        Transform rig, ship, line, muzzle, seat;
        Timed bare;
        SoftBeam torch;
        BurnerRing pots;
        float swing = -Wide, swingRate, lean, gape, brake, heat, torchFor, side = 1f, smoke, parted = -1f;
        Vector3 torchAt;

        protected override float Uptime => 0.26f;
        protected override bool HullTurns => false;

        // ---------------------------------------------------------------- the body: bow along her own +z, turned to face you

        protected override void Build()
        {
            Body.Radius = 3.1f;
            Material scorched = Skins.Of(Surface.Plate, new Color(0.3f, 0.12f, 0.08f), 3f, 0.05f), iron = Skins.Of(Surface.Plate, new Color(0.13f, 0.12f, 0.13f), 2.2f, 0.05f), brass = Skins.Of(Surface.Plate, new Color(0.46f, 0.29f, 0.12f), 2f, 0.08f);
            rig = NewNode("Rig");
            ship = Joint(rig, "Ship", Vector3.zero, P(24f, 180f, 0f));
            Refit.Ship(ship, "CraizanStar", 3, 12.6f, 2.4f, new Color(0.86f, 0.42f, 0.32f), t =>
            {
                // Two bodies and the waist between them.
                Of("CraizanStar_Base2", scorched).Fill(3.6f, 1.3f, 5.6f).Put(t, P(0f, 0f, 3.2f));
                Of("CraizanStar_Base3", scorched).Fill(4.6f, 1.5f, 5.4f).Put(t, P(0f, 0f, -3.4f));
                Of("CraizanStar_Thruster", iron).Fill(1.3f, 1.3f, 3f).Put(t, P(0f, 0f, -5.4f));
                Works("CraizanStar_Bridge", 0.4f).Fit(1.5f).Put(t, P(0f, 0.9f, 2.6f));
            });
            BuildWinch(iron, brass);
            BuildBow(scorched, iron, brass);
            for (int i = 0; i < Fins; i++) BuildFin(i, scorched, iron, brass);
            BuildGills(iron);
            for (int k = 0; k < drives.Length; k++) drives[k] = Exhaust.Make(ship, 0.34f, 3f, Fire, P((k - 1f) * 0.95f, 0.1f, -6.2f), Quaternion.identity);
            keel = Bones.Hang(rig, 0.9f, 0.8f);
            keel.Breath = 0.1f;
            keel.Roll = 0.8f;

            Heart("Burner", 100, Fire, 0.1f);
            Bit(Core.T, "Lamp", Turned("firebrand burner", 14, -0.5f, 0.2f, 0.1f, 0.34f, 0.34f, 0.62f, 0.44f, 0.6f, 0.2f, 0.26f, -0.1f, 0.14f, -0.1f, 0f), Look.Lit(Color.black));
            Ride(Core, seat);
            bare = Guard(new Timed(0.8f), Core);
            CoreOpen = true;
            torch = new SoftBeam(NewNode("Torch"), Fire, 5);
        }

        /// <summary>The winch on her back, in a yoke over the waist, and the cable that goes up from it further than can be seen.</summary>
        void BuildWinch(Material iron, Material brass)
        {
            Transform w = Joint(ship, "Winch", P(0f, 0.95f, 0.2f));
            for (int e = -1; e <= 1; e += 2)
            {
                Bit(w, "Cheek", Foundry.Hull("firebrand cheek", Rib(-0.14f, 1.5f, 1.3f, 0.3f), Rib(0.14f, 1.5f, 1.3f, 0.3f)), iron, P(0.72f * e, 0.25f, 0f), P(0f, 90f, 0f));
                Bit(w, "Stay", Foundry.Rod("firebrand stay" + e, 6, 0.13f, 0.1f, P(0.72f * e, 0.2f, 0.5f), P(1.1f * e, -0.3f, 1.5f), P(1.2f * e, -0.75f, 2.4f)), brass);
            }
            Bit(w, "Drum", Turned("firebrand drum", 16, -0.66f, 0f, -0.66f, 0.62f, -0.5f, 0.62f, -0.5f, 0.42f, 0.5f, 0.42f, 0.5f, 0.62f, 0.66f, 0.62f, 0.66f, 0f), brass, P(0f, 0.35f, 0f), P(0f, 90f, 0f));
            for (int k = 0; k < 6; k++) Bit(w, "Turn", Turned("firebrand turn", 14, -0.06f, 0.42f, 0f, 0.53f, 0.06f, 0.42f), iron, P(-0.4f + 0.16f * k, 0.35f, 0f), P(0f, 90f, 0f));
            Kitbash.Join(w);
            line = Joint(NewNode("Cable"), "Line", Vector3.zero);
            for (int n = 0; n < 3; n++)
            {
                var path = new Vector3[29];
                for (int i = 0; i < path.Length; i++) path[i] = Forge.Polar(n * Tunnel.TwoPi / 3f + i * 0.8f, 0.09f) + P(0f, 0f, i * 1.6f);
                Bit(line, "Strand", Foundry.Rod("firebrand strand" + n, 5, 0.08f, 0.08f, path), iron);
            }
            Kitbash.Join(line);
        }

        /// <summary>The bow: a short neck on a trunnion with the burner at its end, fuel lines looped round it and five plates shut over it.</summary>
        void BuildBow(Material scorched, Material iron, Material brass)
        {
            Transform yoke = Joint(ship, "Yoke", P(0f, -0.3f, 4.7f));
            Knuckle(yoke, 0.8f, 0.5f, brass);
            Transform n = Joint(yoke, "Neck", Vector3.zero);
            Transform still = Joint(n, "Works", Vector3.zero);
            Bit(still, "Barrel", Turned("firebrand neck", 14, 0f, 0.42f, 0.3f, 0.55f, 1.1f, 0.5f, 1.2f, 0.72f, 1.5f, 0.78f, 1.7f, 0.7f, 1.7f, 0.5f), iron);
            for (int k = 0; k < 3; k++) Bit(still, "Hoop", Turned("firebrand hoop", 14, -0.05f, 0.5f, -0.05f, 0.62f, 0.05f, 0.62f, 0.05f, 0.5f), brass, P(0f, 0f, 0.45f + 0.25f * k));
            for (int e = -1; e <= 1; e += 2) Bit(still, "Fuel line", Foundry.Rod("firebrand fuel" + e, 6, 0.1f, 0.1f, P(0.5f * e, 0.5f, -0.9f), P(0.95f * e, 0.55f, -0.1f), P(0.9f * e, 0.3f, 0.8f), P(0.6f * e, 0.15f, 1.45f)), brass);
            Kitbash.Join(still);
            seat = Joint(n, "Seat", P(0f, 0f, 1.75f));
            muzzle = Joint(n, "Muzzle", P(0f, 0f, 2.2f));
            for (int k = 0; k < Jaws; k++)
            {
                float a = k * Tunnel.TwoPi / Jaws + Mathf.PI * 0.5f;
                Transform root = Joint(n, "Jaw root", Forge.Polar(a, 0.74f, 1.5f), Refit.Spoke(a)), jaw = Joint(root, "Jaw", Vector3.zero);
                Bit(jaw, "Plate", Foundry.Sheet("firebrand jaw", 4, 5, (u, v) => { float b = (u - 0.5f) * 1.16f, r = Mathf.Lerp(0.8f, 0.12f, v * v); return P(Mathf.Cos(b) * r - 0.74f, Mathf.Sin(b) * r, v * 1.35f); }, (u, v) => 0.09f), scorched);
                Bit(jaw, "Ridge", Foundry.Rod("firebrand ridge", 5, 0.1f, 0.04f, P(0.1f, 0f, 0f), P(0.02f, 0f, 0.7f), P(-0.5f, 0f, 1.35f)), brass);
                Knuckle(jaw, 0.22f, 0.12f, iron);
                Kitbash.Join(jaw);
                jaws[k] = Bones.Bend(jaw, Vector3.up, -6f, 88f, 3.4f, 0.75f);
            }
            neck = Bones.Bend(n, Vector3.right, -20f, 34f, 1.8f, 0.8f);
        }

        /// <summary>One of the four fins, in two lengths, standing out crosswise abaft the waist: they lie back along her as she flies and fling open to stop her.</summary>
        void BuildFin(int i, Material scorched, Material iron, Material brass)
        {
            float a = (i + 0.5f) * Mathf.PI * 0.5f;
            Transform root = Joint(ship, "Fin root", Forge.Polar(a, 0.95f, -1.7f), Refit.Spoke(a)), first = Joint(root, "Fin", Vector3.zero), tip = Joint(first, "Tip", P(2.7f, 0f, 0f));
            Transform one = Joint(first, "Works", Vector3.zero);
            Knuckle(one, 0.34f, 0.3f, brass);
            Bit(one, "Spar", Foundry.Hull("firebrand spar", Rib(0f, 0.42f, 0.42f, 0.1f), Rib(1.3f, 0.34f, 0.3f, 0.08f), Rib(2.7f, 0.4f, 0.36f, 0.1f)), iron, default, P(0f, 90f, 0f));
            Bit(one, "Blade", Foundry.Sheet("firebrand blade", 6, 3, (u, v) => P(0.3f + 2.4f * u, 0f, -0.2f - v * (1.5f + 0.5f * Mathf.Sin(u * Mathf.PI))), (u, v) => 0.11f * (1f - 0.6f * v)), scorched);
            Kitbash.Join(one);
            Knuckle(tip, 0.26f, 0.22f, brass);
            Bit(tip, "Blade", Foundry.Sheet("firebrand tip", 6, 3, (u, v) => P(0.1f + 2.7f * u, 0f, 0.2f - 1.1f * u * u - v * 1.7f * (1f - 0.86f * u)), (u, v) => 0.09f * (1f - 0.7f * v)), scorched);
            Bit(tip, "Edge", Foundry.Rod("firebrand edge", 5, 0.1f, 0.02f, P(0f, 0f, 0.2f), P(1.45f, 0f, -0.05f), P(2.8f, 0f, -0.9f)), brass);
            Kitbash.Join(tip);
            fins[i] = new Fin { Root = Bones.Bend(first, Vector3.up, -20f, 80f, 1.5f, 0.7f), Tip = Bones.Bend(tip, Vector3.up, -20f, 70f, 1.9f, 0.7f) };
        }

        /// <summary>The slots in her flanks, louvred, with the fire showing between them.</summary>
        void BuildGills(Material iron)
        {
            Transform g = Joint(ship, "Louvres", Vector3.zero);
            for (int e = -1; e <= 1; e += 2)
                for (int k = 0; k < 5; k++)
                {
                    Vector3 at = P((1.05f + 0.1f * Mathf.Abs(k - 2f)) * e, 0.62f, 3.9f - 0.42f * k);
                    Bit(g, "Louvre", Foundry.Hull("firebrand louvre", Rib(-0.1f, 0.8f, 0.05f, 0.02f, 0.1f), Rib(0.1f, 0.9f, 0.09f, 0.03f, -0.02f)), iron, at, P(-28f, 0f, -14f * e));
                    MeshRenderer glow = Signals.Light(ship, "Gill", Look.HaloCard, at + P(0f, 0.12f, -0.2f));
                    glow.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                    glow.transform.localScale = P(1.3f, 0.42f, 1f);
                    gills.Add(glow);
                }
            Kitbash.Join(g);
        }

        // ---------------------------------------------------------------- the fight

        protected override IEnumerator Round()
        {
            if (pots == null || pots.Dead) { pots = BurnerRing.Create(G.HazardRoot, Pots, Fire, () => State == St.Fight); G.AddHazard(pots); yield return Wait(BurnerRing.Arrives); }
            bool late = Halved;
            int each = late ? 2 : 1, swings = Pots / each;
            for (int n = 0; n < swings; n++)
            {
                yield return Across(late ? 0.72f : 0.82f, late && n % 2 == 1);
                // The end of the swing: brake, gape, lean in, light it.
                bare.Show(late ? 0.95f : 0.85f);
                gape = 1f;
                AudioHub.I.Play(Sfx.Flick, 0.6f, 0.5f);
                for (int k = 0; k < each; k++)
                {
                    int next = pots.Next(side);
                    if (next < 0) break;
                    lean = Mathf.Sin(pots.AngleOf(next));
                    yield return Wait(k == 0 ? 0.26f : 0.12f);
                    torchAt = pots.PlaceOf(next);
                    torchFor = 0.3f;
                    keel.Kick(P(0f, 0f, 1.6f), P(9f, 0f, 0f));
                    AudioHub.I.Play(Sfx.Roll, 0.6f, 0.5f);
                    yield return Wait(0.16f);
                    pots.Light(next);
                }
                yield return Wait(late ? 0.36f : 0.44f);
                gape = 0f; lean = 0f;
            }
            // The last is lit: she hangs back out of the way of it.
            heat = 1f;
            keel.Shift = P(0f, 0.5f, 3f);
            yield return pots.Flare(G, late ? 1.15f : 1.35f);
            keel.Shift = Vector3.zero;
            heat = 0f;
            yield return Wait(0.5f);
        }

        /// <summary>One swing to the other side: she lets herself go, comes down through the middle at her fastest and climbs to a stop. She fires as she passes.</summary>
        IEnumerator Across(float seconds, bool rakes)
        {
            float from = swing, to = swing > 0f ? -Wide : Wide;
            side = Mathf.Sign(to);
            bool fired = false;
            for (float t = 0f; t < seconds;)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / seconds), was = swing;
                swing = Mathf.Lerp(from, to, 0.5f - 0.5f * Mathf.Cos(u * Mathf.PI));       // as a weight on a line goes
                swingRate = Time.deltaTime > 0f ? (swing - was) / Time.deltaTime : 0f;
                brake = Mathf.InverseLerp(0.62f, 0.9f, u);
                if (!fired && u > 0.42f)
                {
                    fired = true;
                    if (rakes) Column(G.Player.Angle, 0.24f, Fire, 0.75f, 0.35f);
                    else StartCoroutine(AimedBurst(() => muzzle.position, Halved ? 3 : 2, 0.13f, 15f, () => State != St.Fight));
                }
                yield return null;
            }
            swingRate = 0f;
            StartCoroutine(EaseBrake());
        }

        IEnumerator EaseBrake() { yield return Wait(0.35f); brake = 0f; }

        protected override void OnHalved()
        {
            // One fin is shot through at the root and trails from now on.
            fins[2].Root.Limp = true;
            fins[2].Root.Droop = 62f;
            keel.Kick(P(1.5f, -1f, 2f), P(-10f, 0f, 26f));
            AudioHub.I.Play(Sfx.BigBoom, 0.8f, 0.8f);
            Juice.I.Shake(0.4f);
        }

        // ---------------------------------------------------------------- how she moves

        /// <summary>Puts her at the end of the line, wherever it has swung to.</summary>
        void Hang()
        {
            var at = new Vector2(Mathf.Sin(swing) * Cable, Hook - Mathf.Cos(swing) * Cable);
            BodyAngle = Mathf.Atan2(at.y, at.x);
            BodyOut = at.magnitude / Tunnel.ConeRadius(Z);
        }

        protected override void Pose(float dt)
        {
            bool dying = State == St.Dying;
            if (!dying)
            {
                Hang();
                // Hung from the line, she lies square to it, and leans to what she is lighting.
                keel.Lean = P(-lean * 16f, side * gape * 13f, swing * Mathf.Rad2Deg * 0.8f - swingRate * 7f);
            }
            neck.Aim = gape * 10f - lean * 14f;
            for (int k = 0; k < Jaws; k++) jaws[k].Aim = gape * (72f + 6f * Mathf.Sin(Time.time * 21f + k * 2f));
            for (int i = 0; i < Fins; i++)
            {
                // Swept back along her, then thrown wide; the tips follow.
                float idle = 4f * Mathf.Sin(FightTime * 1.7f - i * 0.6f);
                fins[i].Root.Aim = Mathf.Lerp(58f, 4f, Mathf.Max(brake, gape * 0.7f)) + idle;
                fins[i].Tip.Aim = Mathf.Lerp(46f, -8f, Mathf.Max(brake, gape * 0.5f)) + idle;
            }
            float burn = 0.7f + 0.8f * Mathf.Clamp01(Mathf.Abs(swingRate) * 1.4f);
            foreach (Transform d in drives) d.localScale = Vector3.one * (dying ? 0.4f : burn);
            float glow = (0.4f + 0.7f * gape + 0.9f * heat) * (dying ? 0.5f : 1f) * Mathf.Clamp01(1f - (CurrentZ - Z) / 28f);
            for (int i = 0; i < gills.Count; i++) Signals.Tint(gills[i], Fire * (glow * (0.8f + 0.35f * Mathf.PerlinNoise(Time.time * 7f, i * 3.1f))));

            // The cable runs from her winch to where it is made fast and on up out of sight; parted, the end of it whips away.
            if (line != null && parted < 0f)
            {
                Vector3 low = ship.TransformPoint(P(0f, 1.6f, 0.2f));
                line.position = low;
                line.rotation = Quaternion.LookRotation(P(0f, Hook, CurrentZ) - low, Vector3.back);
            }
            else if (line != null)
            {
                parted += dt;
                line.position += P(Mathf.Sin(parted * 13f) * 3f, 26f * parted, 0f) * dt;
                line.Rotate(0f, Mathf.Cos(parted * 11f) * 90f * dt, 0f, Space.Self);
            }

            torchFor -= dt;
            float power = torchFor > 0f && !dying ? Mathf.Clamp01(torchFor * 9f) : 0f;
            Vector3 mouth = muzzle.position, end = power > 0f ? torchAt : mouth + muzzle.forward * 0.6f;
            torch.Show(mouth, end, end, 0.3f, power, dying ? 0f : gape * 0.7f, 1f);
            smoke -= dt;
            if (smoke < 0f && (Halved || dying))
            {
                smoke = dying ? 0.05f : 0.16f;
                Vfx.I.Burn(ship.TransformPoint(P(UnityEngine.Random.Range(-1.5f, 1.5f), 0.4f, UnityEngine.Random.Range(-5f, 4f))), dying ? 1.7f : 0.9f, UnityEngine.Random.value);
            }
        }

        protected override IEnumerator Die()
        {
            // She tries for the other wall. Half way over, the line goes.
            gape = 0f; brake = 1f; heat = 0f;
            float from = swing;
            Vfx.I.Fireball(ship.TransformPoint(P(0f, 1.2f, 0.2f)), 1.6f, Fire);
            for (float t = 0f; t < 1.1f; t += Time.deltaTime)
            {
                swing = Mathf.Lerp(from, from * -0.35f, Tunnel.EaseInOut(t / 1.1f));
                Hang();
                if (UnityEngine.Random.value < 0.25f) Effects.I.Sparks(ship.TransformPoint(P(0f, 1.6f, 0.2f)), White, 2);
                yield return null;
            }
            parted = 0f;
            Transform cable = line.parent;
            cable.SetParent(transform.parent, true);
            Effects.I.Sparks(ship.TransformPoint(P(0f, 1.6f, 0.2f)), White, 14);
            AudioHub.I.Play(Sfx.Hit, 1f, 0.35f);
            Juice.I.Shake(0.5f);
            keel.Kick(P(0f, 2f, 0f), P(24f, 0f, 40f));
            for (int i = 0; i < Fins; i++) { fins[i].Root.Limp = true; fins[i].Root.Droop = 20f + 14f * i; fins[i].Tip.Limp = true; fins[i].Tip.Droop = 30f; }
            yield return Wait(0.25f);
            yield return FallAway(3.1f);
            HideAll();
            Brine.Release(cable.gameObject);
            Destroy(cable.gameObject);
            yield return Wait(0.6f);
        }
    }

    /// <summary>
    /// The eight burners Firebrand lights (RSG-T135): iron pots on brackets run in from the walls of the shaft to stand just ahead of the ring. A lit
    /// one can be shot out; when she calls them up, every one still lit fills its slice of the ring with fire. The ring's own fire is a
    /// <see cref="LightFan"/>, so what is marked is what burns, and a roll goes through it.
    /// </summary>
    public sealed class BurnerRing : Hazard
    {
        sealed class Pot { public Transform T; public MeshRenderer Flame, Halo; public float Angle, Glow, Smoke; public int Hp; public bool Lit, Out; }

        internal const float Arrives = 1.2f;
        const float Depth = 6.5f, Off = 1.24f, Outside = 24f;     // how far ahead of the ring they stand; how far out, on the cone of fire; how far they come
        const int Toughness = 14;
        Pot[] pots;
        Func<bool> on;
        Color color;
        float age, gone, surge;

        internal static BurnerRing Create(Transform parent, int count, Color color, Func<bool> on)
        {
            var b = new GameObject("Burner Ring").AddComponent<BurnerRing>();
            b.transform.SetParent(parent, false);
            b.on = on; b.color = color;
            b.pots = new Pot[count];
            for (int i = 0; i < count; i++) b.pots[i] = b.Make((i + 0.5f) * Tunnel.TwoPi / count);
            b.Place();
            return b;
        }

        Pot Make(float angle)
        {
            var p = new Pot { Angle = angle, T = Smith.Node(transform, "Burner") };
            p.T.localRotation = Quaternion.Euler(Refit.Spoke(angle));
            Transform still = Smith.Node(p.T, "Iron");
            Material iron = Skins.Of(Surface.Plate, new Color(0.17f, 0.15f, 0.15f), 2f, 0.05f), brass = Skins.Of(Surface.Plate, new Color(0.42f, 0.27f, 0.12f), 2f, 0.08f);
            // Its mouth looks in at the ring; behind it the feed pipe, a lattice bracket and a valve.
            Bit(still, "Pot", Turned("shaft burner", 14, -0.5f, 0f, -0.5f, 0.4f, -0.2f, 0.72f, 0.3f, 0.86f, 0.44f, 0.8f, 0.3f, 0.62f, 0f, 0.4f, 0f, 0f), iron, default, P(0f, -90f, 0f));
            Bit(still, "Band", Turned("shaft burner band", 14, 0.02f, 0.78f, 0.02f, 0.9f, 0.16f, 0.94f, 0.16f, 0.82f), brass, default, P(0f, -90f, 0f));
            Bit(still, "Bracket", Lastlight.Lattice(26f, 0.8f, 0.13f, 18), iron, P(0.9f, 0f, 0.5f));
            Bit(still, "Feed", Foundry.Rod("shaft burner feed", 7, 0.2f, 0.2f, P(0.4f, 0f, 0f), P(1.6f, 0f, -0.2f), P(4f, 0f, -0.25f), P(27f, 0f, -0.25f)), brass);
            Bit(still, "Valve", Turned("shaft burner valve", 10, -0.12f, 0f, -0.12f, 0.42f, 0.12f, 0.42f, 0.12f, 0f), brass, P(2.4f, 0f, -0.55f));
            Kitbash.Join(still);
            p.Flame = Signals.Light(p.T, "Flame", Signals.Tail, P(-0.2f, 0f, 0f));
            p.Halo = Signals.Light(p.T, "Halo", Look.HaloCard, P(-0.3f, 0f, -0.6f));
            return p;
        }

        internal float AngleOf(int i) => pots[i].Angle;
        internal Vector3 PlaceOf(int i) => pots[i].T.position;

        /// <summary>The next to light on this side of the shaft, or on the other when this side is done; -1 when they all are.</summary>
        internal int Next(float side)
        {
            int best = -1;
            float near = float.MaxValue;
            for (int i = 0; i < pots.Length; i++)
            {
                if (pots[i].Lit || pots[i].Out) continue;
                float score = (Mathf.Cos(pots[i].Angle) * side > 0f ? 0f : 10f) + UnityEngine.Random.value;
                if (score < near) { near = score; best = i; }
            }
            return best;
        }

        internal void Light(int i)
        {
            Pot p = pots[i];
            p.Lit = true; p.Hp = Toughness; p.Glow = 2.2f;
            Effects.I.Burst(p.T.position, color, 0.8f, 8, false);
            AudioHub.I.Play(Sfx.Boom, 0.45f, 1.5f);
        }

        /// <summary>All that are lit go up at once, after so long a warning; then they are all burnt out and stand ready again. With none dark,
        /// only a roll gets through.</summary>
        internal IEnumerator Flare(Game g, float warn)
        {
            var lit = new List<float>();
            foreach (Pot p in pots) if (p.Lit) lit.Add(p.Angle);
            const float hold = 0.36f;
            if (lit.Count > 0) g.AddHazard(LightFan.Create(g.HazardRoot, 0.3f, lit.ToArray(), Mathf.PI / pots.Length + 0.005f, 0f, warn, hold, color));
            for (float t = 0f; t < warn; t += Time.deltaTime) { surge = Mathf.Max(0.01f, t / warn); yield return null; }
            surge = 1f;
            AudioHub.I.Play(Sfx.BigBoom, 0.8f, 0.8f);
            foreach (Pot p in pots) if (p.Lit) { Vfx.I.Fireball(Tunnel.Ring(p.Angle) * 1.05f, 1.5f, color); p.Glow = 4f; }
            for (float t = 0f; t < hold; t += Time.deltaTime)
            {
                foreach (Pot p in pots) if (p.Lit && UnityEngine.Random.value < 0.3f) Vfx.I.Burn(Tunnel.Ring(p.Angle + UnityEngine.Random.Range(-0.36f, 0.36f)), 1.7f, UnityEngine.Random.value * 0.5f);
                yield return null;
            }
            surge = 0f;
            foreach (Pot p in pots) p.Lit = p.Out = false;
        }

        void Place()
        {
            // Run in from the walls, and drawn back out to them when she is dead.
            float inward = Tunnel.EaseInOut(age / Arrives) * (1f - Tunnel.EaseInOut(gone / 1.4f));
            foreach (Pot p in pots) p.T.localPosition = Brine.At(p.Angle, Tunnel.ConeRadius(Depth) * Off + Outside * (1f - inward), Depth);
        }

        public override void Tick(float dt, Game game)
        {
            age += dt;
            if (!on()) { gone += dt; surge = 0f; if (gone > 1.4f) { Remove(); return; } }
            Place();
            Vector3 eye = Signals.Eye;
            for (int i = 0; i < pots.Length; i++)
            {
                Pot p = pots[i];
                p.Glow = Mathf.Lerp(p.Glow, p.Lit && on() ? 1f + 1.6f * surge : 0f, 1f - Mathf.Exp(-dt * 5f));
                float beat = p.Glow * (0.82f + 0.36f * Mathf.PerlinNoise(age * 11f, i * 5.3f));
                p.Flame.enabled = p.Halo.enabled = beat > 0.02f;
                // The flame blows in along the bracket's own line, its face turned to you.
                Vector3 to = p.T.TransformDirection(Vector3.left), from = p.T.position - eye;
                p.Flame.transform.rotation = Quaternion.LookRotation(to, Vector3.Cross(Vector3.Cross(from, to), to));
                p.Flame.transform.localScale = new Vector3(1.5f, 1f, 1.5f + 1.1f * surge) * Mathf.Clamp(beat, 0.01f, 1.4f);
                Signals.Tint(p.Flame, Color.Lerp(color, Color.white, 0.35f) * (1.7f * beat));
                p.Halo.transform.rotation = Quaternion.identity;
                p.Halo.transform.localScale = Vector3.one * (2.6f + 1.4f * surge);
                Signals.Tint(p.Halo, color * (0.75f * beat));
                p.Smoke -= dt;
                if (p.Out && p.Smoke < 0f) { p.Smoke = 0.22f; Effects.I.Burst(p.T.position, new Color(0.13f, 0.12f, 0.12f), 0.7f, 2, false); }
            }
        }

        public override bool ShotHits(float angle, float prevZ, float z, Vector3 a, Vector3 b, int damage, Game game)
        {
            if (prevZ > Depth || z < Depth || surge > 0f) return false;
            foreach (Pot p in pots)
            {
                if (!p.Lit || Mathf.Abs(Tunnel.Delta(p.Angle, angle)) > 0.2f) continue;
                p.Hp -= damage;
                p.Glow = 1.8f;
                Effects.I.Sparks(p.T.position, color, 2);
                if (p.Hp > 0) { AudioHub.I.Play(Sfx.Hit, 0.3f, 1.3f); return true; }
                p.Lit = false; p.Out = true;
                Vfx.I.Fireball(p.T.position, 0.9f, color);
                AudioHub.I.Play(Sfx.Boom, 0.7f, 1.2f);
                game.AddScore(250, p.T.position);
                return true;
            }
            return false;
        }

        /// <summary>For the pilot: with four lit and none dark, go and stand under one and shoot; once they surge, stand where one is out.</summary>
        public override float LaneAt(float angle)
        {
            int lit = 0;
            float best = float.NaN, near = float.MaxValue, out1 = float.NaN;
            foreach (Pot p in pots)
            {
                if (p.Out) out1 = p.Angle;
                if (!p.Lit) continue;
                lit++;
                float d = Mathf.Abs(Tunnel.Delta(angle, p.Angle));
                if (d < near) { near = d; best = p.Angle; }
            }
            if (!float.IsNaN(out1)) return surge > 0f ? out1 : float.NaN;
            return lit >= 4 && surge <= 0f ? best : float.NaN;
        }

        void OnDestroy() => Brine.Release(gameObject);
    }
}
