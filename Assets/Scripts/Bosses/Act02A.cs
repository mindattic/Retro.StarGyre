using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace StarGyre
{
    // The bosses of stages 12 to 15, the first half of act 2 (RSG-T126), built on the kit.

    /// <summary>Meshes made once and shared by name (<see cref="Act01A.Weld"/>) must outlive the hazard that borrowed them.</summary>
    static class Borrowed
    {
        /// <summary>Let go of them before what is left under root is destroyed with it.</summary>
        public static void Return(GameObject root)
        {
            foreach (MeshFilter f in root.GetComponentsInChildren<MeshFilter>(true)) if (f.sharedMesh != null && f.sharedMesh.name == f.name) f.sharedMesh = null;
        }
    }

    /// <summary>Something let go of by a boss, that leaves by itself.</summary>
    public sealed class Drifter : MonoBehaviour
    {
        Vector3 vel, push, spin;
        float left;
        public static void Loose(Transform t, Transform on, Vector3 vel, Vector3 push, Vector3 spin, float life)
        {
            t.SetParent(on, true);
            var d = t.gameObject.AddComponent<Drifter>();
            d.vel = vel; d.push = push; d.spin = spin; d.left = life;
        }
        void Update()
        {
            float dt = Time.deltaTime;
            vel += push * dt;
            transform.position += vel * dt;
            transform.Rotate(spin * dt, Space.World);
            if ((left -= dt) <= 0f || transform.position.z < Tunnel.CameraZ - 4f) Destroy(gameObject);
        }
        void OnDestroy() => MeshKit.ReleaseOwned(gameObject);
    }

    /// <summary>
    /// Stage 12, THE BRISTLE: a Concord minelayer that is one armoured wheel, a mine on the end of every spine, a hub with one
    /// slit of light. It drops on to the rim of the ring, sets mines either side of you and comes round at you: roll across as
    /// it passes, and it doubles back. After the third lap it stops to draw its spines in, and the hub caps open.
    /// </summary>
    public sealed class Bristle : KitBoss
    {
        static readonly Color Iron = new Color(0.25f, 0.24f, 0.31f), Plate = new Color(0.17f, 0.17f, 0.23f), Dark = new Color(0.09f, 0.08f, 0.11f), Spine_ = new Color(0.42f, 0.4f, 0.48f), Slit = new Color(1f, 0.5f, 0.1f), Hub = new Color(0.1f, 0.95f, 0.45f), Tip = new Color(1f, 0.2f, 0.1f);
        const float Wheel = 4.9f, Groove = 0.93f, AtRing = 0.6f;
        const float Fence = 1f;             // half the room it leaves you, radians

        sealed class Spine { public Transform T; public Vector3 At; public MeshRenderer Tip; public float Drawn = 1f; public bool Gone; }
        readonly List<Spine> spines = new List<Spine>();
        readonly Transform[] caps = new Transform[2];
        Transform hub, slit, wounds;
        Timed open;
        RimWheel rim;
        float bristle = 1f, bristleTo = 1f, slid, rumble, smoke;

        protected override float Uptime => 0.19f;

        protected override void Build()
        {
            Body.Radius = Wheel;
            // The wheel: a rim of overlapping armour blocks round a dark web, with the mine rails between them.
            Forge.Weld(Hull, "Rim", Iron, 0f, s =>
            {
                for (int i = 0; i < 24; i++)
                {
                    float a = i * Tunnel.TwoPi / 24f;
                    s.Box(Forge.Polar(a, Wheel - 0.45f, 0f), new Vector3(1.15f, 1.12f, 2.5f + 0.4f * (i % 2)), Forge.Turn(a * Mathf.Rad2Deg));
                    s.Box(Forge.Polar(a, Wheel - 0.05f, -0.9f), new Vector3(0.8f, 0.7f, 0.7f), Forge.Turn(a * Mathf.Rad2Deg) * Quaternion.Euler(0f, -32f, 0f));
                }
            });
            Forge.Weld(Hull, "Web", Dark, 0f, s =>
            {
                s.Rod(new Vector3(0f, 0f, -0.5f), new Vector3(0f, 0f, 0.9f), Wheel - 0.7f, 28);
                for (int i = 0; i < 12; i++) { float a = (i + 0.5f) * Tunnel.TwoPi / 12f; s.Rod(Forge.Polar(a, 1.6f, -1f), Forge.Polar(a, Wheel - 0.7f, -0.8f), 0.13f, 6); }
            });
            Forge.Weld(Hull, "Spokes", Plate, 0f, s =>
            {
                for (int i = 0; i < 6; i++)
                {
                    float a = i * Tunnel.TwoPi / 6f;
                    Quaternion q = Forge.Turn(a * Mathf.Rad2Deg);
                    s.Box(Forge.Polar(a, 3f, -0.85f), new Vector3(2.7f, 1.15f, 0.8f), q).Box(Forge.Polar(a, 3.3f, -1.3f), new Vector3(1.7f, 0.6f, 0.35f), q);
                    for (int e = -1; e <= 1; e += 2) s.Box(q * new Vector3(3.9f, e * 0.75f, -0.9f), new Vector3(0.7f, 0.9f, 0.7f), q * Forge.Turn(e * 28f));
                }
            });
            Forge.Weld(Hull, "Rail Lamps", Slit, 1.3f, s => { for (int i = 0; i < 12; i++) { float a = (i + 0.5f) * Tunnel.TwoPi / 12f; s.Box(Forge.Polar(a, 3.4f, -1.12f), new Vector3(0.7f, 0.07f, 0.06f), Forge.Turn(a * Mathf.Rad2Deg)); } });
            wounds = Forge.Weld(Hull, "Wounds", Look.Danger, 1.8f, s => { for (int i = 0; i < 11; i++) { float a = i * 2.4f, r = 2.4f + 0.2f * i; s.Box(Forge.Polar(a, r, -1.36f), new Vector3(0.9f, 0.09f, 0.08f), Forge.Turn(i * 61f)).Box(Forge.Polar(a + 0.12f, r + 0.3f, -1.34f), new Vector3(0.5f, 0.07f, 0.08f), Forge.Turn(i * 61f + 50f)); } });
            wounds.gameObject.SetActive(false);
            // Spines out from the tread in two staggered rows, and a crown of them on its face, leaning at you.
            for (int i = 0; i < 24; i++)
            {
                float a = i * Tunnel.TwoPi / 24f;
                bool big = i % 2 == 0;
                Add(Forge.Polar(a, Wheel - 0.1f, big ? -0.6f : 0.7f), Forge.Polar(a, 1f), big ? 3.1f : 2f, big);
            }
            for (int i = 0; i < 12; i++) { float a = (i + 0.5f) * Tunnel.TwoPi / 12f; Add(Forge.Polar(a, Wheel - 0.9f, -1.2f), new Vector3(Mathf.Cos(a) * 0.95f, Mathf.Sin(a) * 0.95f, -1f), 2.1f, i % 2 == 0); }

            hub = NewNode("Hub");
            Forge.Weld(hub, "Hub", Iron, 0f, s =>
            {
                s.Rod(new Vector3(0f, 0f, -1.9f), new Vector3(0f, 0f, 0.2f), 2.25f, 14);
                for (int i = 0; i < 10; i++) { float a = i * Tunnel.TwoPi / 10f; s.Box(Forge.Polar(a, 2.25f, -1.5f), new Vector3(0.55f, 1.05f, 1.1f), Forge.Turn(a * Mathf.Rad2Deg)); }
            });
            Forge.Weld(hub, "Well", Dark, 0f, s => { s.Rod(new Vector3(0f, 0f, -2.05f), new Vector3(0f, 0f, -1.7f), 1.75f, 14); for (int i = 0; i < 8; i++) { float a = i * Tunnel.TwoPi / 8f; s.Rod(Forge.Polar(a, 1.7f, -2.1f), Forge.Polar(a, 1.1f, -2.2f), 0.12f, 5); } });
            for (int s = 0; s < 2; s++)
            {
                float d = s == 0 ? 1f : -1f;
                caps[s] = new GameObject("Cap").transform;
                caps[s].SetParent(hub, false);
                Forge.Weld(caps[s], "Cap Plate", Plate, 0f, c =>
                {
                    for (int k = 0; k < 6; k++)
                    {
                        float a = d * (k + 0.5f) * Mathf.PI / 6f, b = d * k * Mathf.PI / 6f, e = d * (k + 1) * Mathf.PI / 6f;
                        c.Face(Vector3.back * 0.55f, Forge.Polar(b, 2.05f), Forge.Polar(e, 2.05f), Vector3.back * 0.55f, new Vector3(Mathf.Cos(a), Mathf.Sin(a), -2f));
                        c.Box(Forge.Polar(a, 1.95f, 0f), new Vector3(0.4f, 1f, 0.45f), Forge.Turn(a * Mathf.Rad2Deg));
                    }
                    for (int k = -1; k <= 1; k++) c.Box(new Vector3(k * 1.15f, d * (0.62f - 0.12f * Mathf.Abs(k)), -0.42f), new Vector3(0.95f, 0.34f, 0.3f), Quaternion.Euler(d * 16f, k * -14f, 0f));
                });
                Forge.Weld(caps[s], "Cap Edge", Dark, 0f, c => c.Box(new Vector3(0f, d * 0.12f, -0.4f), new Vector3(3.7f, 0.2f, 0.4f)));
            }
            slit = Forge.Weld(caps[0], "Slit", Slit, 1.9f, c => c.Box(new Vector3(0f, 0.34f, -0.62f), new Vector3(1.5f, 0.13f, 0.12f)));
            Heart("Hub", 100, Hub, 1.2f, -1.35f);
            Guard(open = new Timed(4.6f), Core);
            G.AddHazard(rim = RimWheel.Create(G.HazardRoot));
        }

        /// <summary>A spine in its socket, a mine on the end of it or just a point.</summary>
        void Add(Vector3 at, Vector3 way, float length, bool mine)
        {
            Transform t = new GameObject("Spine").transform;
            t.SetParent(Hull, false);
            t.localPosition = at;
            t.localRotation = Quaternion.FromToRotation(Vector3.up, way.normalized);
            MeshRenderer tip;
            if (mine)
            {
                MeshKit.Child(t, "Shaft", MeshKit.Pyramid(6, 0.42f, length * 1.25f), Look.Lit(Spine_, 0.08f), Vector3.zero, Vector3.zero);
                Transform m = new GameObject("Mine").transform;
                m.SetParent(t, false);
                m.localPosition = new Vector3(0f, length, 0f);
                Act02A.MineShape(m, 0.6f, "bristle");
                tip = m.Find("mine-tips-bristle").GetComponent<MeshRenderer>();
            }
            else
            {
                MeshKit.Child(t, "Shaft", MeshKit.Pyramid(4, 0.42f, length), Look.Lit(Spine_, 0.08f), Vector3.zero, Vector3.zero);
                tip = MeshKit.Child(t, "Point", MeshKit.Pyramid(4, 0.13f, length * 0.32f), Look.Glow(Tip, 1.4f), new Vector3(0f, length * 0.72f, 0f), Vector3.zero).GetComponent<MeshRenderer>();
            }
            spines.Add(new Spine { T = t, At = at, Tip = tip });
        }

        float Rate => Halved ? 2.75f : 2.35f;

        protected override IEnumerator Round()
        {
            float way = Random.value < 0.5f ? 1f : -1f;
            Warn();
            rim.On = true;
            yield return Glide(1.1f, Tunnel.Wrap(G.Player.Angle + Mathf.PI), Groove, 0f);
            AudioHub.I.Play(Sfx.BigBoom, 0.6f, 0.6f);
            Juice.I.Shake(0.4f);
            for (int lap = 0; lap < 3; lap++) { yield return Lap(way); way = -way; }
            // Off the rim and back, to draw its spines in.
            rim.Go = 99f; rim.Run = 0f;
            StartCoroutine(Lift());
            yield return Home(0.9f);
            open.Show(Halved ? 4.3f : 4.6f);
            bristleTo = 0f;
            yield return Wait(0.8f);
            yield return AimedBurst(() => CentrePos + new Vector3(0f, 0.9f, -2f), Halved ? 5 : 3, 0.17f, 15f);
            yield return Wait(1.1f);
            yield return AimedBurst(() => CentrePos + new Vector3(0f, 0.9f, -2f), Halved ? 5 : 3, 0.17f, 15.5f);
            yield return Wait(Halved ? 0.7f : 1.2f);
            bristleTo = 1f;
            AudioHub.I.Play(Sfx.Hit, 0.8f, 0.9f);
            yield return Wait(0.5f);
        }

        IEnumerator Lift() { yield return Wait(0.35f); rim.On = false; }

        /// <summary>One lap: roll until it is across from you, set mines either side of you, wind up, and come.</summary>
        IEnumerator Lap(float way)
        {
            for (float t = 0f; t < 1.3f && Mathf.Abs(Tunnel.Delta(BodyAngle, G.Player.Angle)) < 2.5f; t += Time.deltaTime) { rim.Run = 1.4f; Turn(way * Rate * Mathf.Clamp01(t * 4f)); yield return null; }
            float to = G.Player.Angle, run = Mathf.PI + Fence + 0.75f;
            G.AddHazard(MineFence.Create(G.HazardRoot, BodyPos, to, Fence, 1f, 0.25f + (Mathf.PI + Fence) / Rate));
            rim.Way = way * Rate;
            rim.Run = run;
            const float rev = 1.25f;
            for (float t = 0f; t < rev; t += Time.deltaTime)
            {
                rim.Go = rev - t;
                rumble = 1f;
                Spin -= way * 9f * t * Time.deltaTime;
                if (Random.value < 0.5f) Effects.I.Sparks(Tunnel.Point(BodyAngle, 0f, 1.3f), new Color(1f, 0.7f, 0.35f), 2);
                yield return null;
            }
            rim.Go = 0f;
            AudioHub.I.Play(Sfx.WallPass, 1f, 0.5f);
            for (float gone = 0f; gone < run;)
            {
                float step = Rate * Time.deltaTime * Mathf.Clamp01((run - gone) * 3f + 0.25f);
                gone += step;
                rim.Run = run - gone;
                rumble = 0.6f;
                Turn(way * step / Mathf.Max(0.0001f, Time.deltaTime));
                if (Random.value < 0.5f) Effects.I.Sparks(Tunnel.Point(BodyAngle, 0f, 1.25f), new Color(1f, 0.7f, 0.35f), 1);
                yield return null;
            }
            AudioHub.I.Play(Sfx.Hit, 0.7f, 0.4f);
            Juice.I.Shake(0.2f);
        }

        /// <summary>It grips the ring: so far round, so much of a turn about its own middle.</summary>
        void Turn(float rate)
        {
            rim.Way = rate; rim.Go = 0f;
            BodyAngle = Tunnel.Wrap(BodyAngle + rate * Time.deltaTime);
            Spin = Tunnel.Wrap(Spin - rate * Time.deltaTime * Tunnel.RingRadius / (Wheel * AtRing));
        }

        /// <summary>A sixth of its spines are blown out of their sockets, and the web behind them burns.</summary>
        protected override void OnHalved()
        {
            wounds.gameObject.SetActive(true);
            for (int i = 0; i < 5; i++) Break(spines[8 + i]);
            AudioHub.I.Play(Sfx.BigBoom, 0.8f, 0.8f);
            Juice.I.Shake(0.5f);
        }

        void Break(Spine s)
        {
            if (s.Gone) return;
            s.Gone = true;
            Vector3 at = s.T.position + s.T.up * 1.5f;
            Vfx.I.Fireball(at, 1.4f, Tip);
            Breakup.I.Wreck(s.T, CentrePos, Vector3.zero, 1.6f, 1.5f, 0.5f, 6);
        }

        /// <summary>It bristles, and lets one ring of splinters go.</summary>
        protected override IEnumerator HalfTime()
        {
            Warn();
            bristleTo = 1.35f;
            for (float t = 0f; t < 0.9f; t += Time.deltaTime) { rumble = 1.5f; yield return null; }
            Wave(Tip, 0.8f, 0.5f, 0.5f, G.Player.Angle + 1.2f, G.Player.Angle + 1.2f + Mathf.PI);
            yield return Wait(1.6f);
            bristleTo = 1f;
        }

        protected override void Pose(float dt)
        {
            float near = Mathf.Clamp01(CurrentZ / Z), size = Mathf.Lerp(AtRing, 1f, near);
            bristle = Mathf.MoveTowards(bristle, bristleTo, dt * 3f);
            foreach (Spine s in spines)
            {
                if (s.Gone) continue;
                s.T.localPosition = s.At * (0.7f + 0.3f * Mathf.Min(1f, bristle)) + s.T.localRotation * Vector3.up * Mathf.Max(0f, bristle - 1f) * 2f;
                s.T.localScale = new Vector3(1f, 0.35f + 0.65f * bristle, 1f);
                if (State == St.Dying) continue;
                float hot = (0.35f + 0.65f * Mathf.Clamp01(bristle)) * (Halved ? 1f + 0.4f * Mathf.Sin(Time.time * 13f + s.At.x) : 1f);
                Look.Fade(s.Tip, Tip * 2f * hot, Color.black, 0.999f);
            }
            rumble = Mathf.MoveTowards(rumble, 0f, dt * 3f);
            Vector3 shake = Random.insideUnitCircle * 0.09f * rumble;
            Hull.localScale = Vector3.one * size;
            Hull.localPosition = shake;
            hub.localScale = Vector3.one * size;
            hub.localPosition = shake;
            Core.T.localScale = Vector3.one * size;
            Core.T.localPosition = new Vector3(0f, 0f, -1.35f * size) + shake;
            if (Halved && (smoke -= dt) < 0f) { smoke = 0.12f; Vfx.I.Burn(Hull.TransformPoint(Forge.Polar(2.1f + 0.5f * Random.value, 3.9f, -1.2f)), 1.3f * size, Random.value); }
            if (State != St.Dying) CoreOpen = open.Open(Core);
            slid = Mathf.MoveTowards(slid, CoreOpen || State == St.Dying ? 1f : 0f, dt * 4f);
            for (int s = 0; s < 2; s++)
            {
                caps[s].localPosition = new Vector3(0f, (s == 0 ? 1f : -1f) * 1.6f * Tunnel.EaseInOut(slid), -2.35f - 0.4f * Mathf.Sin(slid * Mathf.PI));
                caps[s].localRotation = Quaternion.Euler((s == 0 ? -1f : 1f) * 38f * slid, 0f, 0f);
            }
            // The light behind the slit follows you.
            slit.localPosition = new Vector3(0.6f * G.Player.Position.x / Tunnel.RingRadius, 0f, 0f);
            rim.At = BodyPos; rim.Angle = BodyAngle;
        }

        protected override void OnLit(Part p, bool lit) { AudioHub.I.Play(lit ? Sfx.PowerUp : Sfx.Flick, 0.5f, lit ? 0.7f : 0.5f); }

        /// <summary>A mine goes off in its socket and takes the next with it, and the next. It lurches off its line, turns edge on,
        /// strikes the floor of the trench and breaks up down it.</summary>
        protected override IEnumerator Die()
        {
            rim.On = false;
            bristleTo = 1f;
            float lean = 0f;
            int next = 0;
            for (float t = 0f; t < 1.7f; t += Time.deltaTime)
            {
                if (t > next * 0.17f && next < 9)
                {
                    Spine s = spines[(next * 2 + 14) % 24];
                    Break(s);
                    AudioHub.I.Play(Sfx.Boom, 0.8f, 0.7f + 0.05f * next);
                    Juice.I.Shake(0.3f);
                    next++;
                }
                lean = Mathf.Lerp(0f, 34f, Tunnel.EaseInOut(t / 1.7f)) + Mathf.Sin(t * 11f) * 6f * t;
                transform.rotation = Quaternion.Euler(lean * 0.35f, lean, 0f);
                yield return null;
            }
            float burn = 0f, struck = 0f;
            for (float t = 0f; t < 2.3f; t += Time.deltaTime)
            {
                float e = Tunnel.EaseInOut(t / 0.7f), k = t / 2.3f;
                BodyAngle = -Mathf.PI * 0.5f + 0.5f * Mathf.Sin(t * 2.1f);
                BodyOut = 1.15f * e + 0.12f * Mathf.Abs(Mathf.Sin(t * 5.5f)) * -1f;
                CurrentZ = Z + 34f * k * k;
                Spin = Tunnel.Wrap(Spin - Time.deltaTime * 8f);
                transform.rotation = Quaternion.Euler(lean * 0.35f * (1f - e), Mathf.Lerp(lean, 66f, e), 13f * Mathf.Sin(t * 5.5f));
                if ((burn -= Time.deltaTime) < 0f) { burn = 0.04f; Vfx.I.Burn(CentrePos + (Vector3)Random.insideUnitCircle * Wheel * 0.7f, 2.4f, 0.4f); }
                if ((struck -= Time.deltaTime) < 0f)
                {
                    struck = 0.34f;
                    Vector3 floor = CentrePos + Vector3.down * Wheel;
                    Effects.I.Sparks(floor, new Color(1f, 0.7f, 0.35f), 12);
                    Effects.I.Debris(floor, new Color(0.35f, 0.32f, 0.42f), 6, 1.6f);
                    Vfx.I.Fireball(CentrePos + Random.insideUnitSphere * 3f, 1.6f, Tip);
                    AudioHub.I.Play(Sfx.Hit, 0.9f, Random.Range(0.35f, 0.5f));
                    Juice.I.Shake(0.3f);
                }
                yield return null;
            }
            Blast(6f);
        }
    }

    /// <summary>The Bristle while it is down on the rim: solid wherever it has got to, and it says where it is going.</summary>
    public sealed class RimWheel : Hazard
    {
        public const float Radius = 4.2f;
        public bool On;
        public Vector3 At;
        public float Angle, Way, Go, Run;       // which way and how fast; seconds until it starts; how far it will go

        public static RimWheel Create(Transform parent)
        {
            var go = new GameObject("Rim Wheel");
            go.transform.SetParent(parent, false);
            return go.AddComponent<RimWheel>();
        }

        public override void Tick(float dt, Game game)
        {
            if (game.Boss == null) { Remove(); return; }
            PlayerShip ship = game.Player;
            if (On && ship.Alive && Mathf.Abs(At.z - ship.Position.z) < 2.4f && Vector2.Distance(At, ship.Position) < Radius + HullHalf) game.PlayerCrash();
        }

        public override bool Threatens(float angle, float within)
        {
            if (!On || At.z > 12f) return false;
            float reach = 0.6f, ahead = Mathf.Min(Mathf.Max(0f, within - Go) * Mathf.Abs(Way), Mathf.Max(Run, 0f)), off = Tunnel.Delta(Angle, angle) * Mathf.Sign(Way);
            if (off < -reach) off += Tunnel.TwoPi;
            return off < ahead + reach || off > Tunnel.TwoPi - reach;
        }

        public override bool ShotHits(float angle, float prevZ, float z, Vector3 a, Vector3 b, int damage, Game game) => false;
    }

    /// <summary>
    /// Three mines to each side of the ship, thrown off the Bristle's spines: too many to slip past before it comes round, but a
    /// shot from close by sets one off. They go up by themselves when it has rolled over them.
    /// </summary>
    public sealed class MineFence : Standing
    {
        const float Size = 0.82f, Half = 0.105f;
        sealed class Mine { public Transform T; public float Angle; public int Hp = 6; public MeshRenderer Mark; }
        readonly List<Mine> mines = new List<Mine>();
        Vector3 from;
        float middle;
        bool spent;

        public static MineFence Create(Transform parent, Vector3 from, float to, float room, float warn, float hold)
        {
            MineFence f = New<MineFence>(parent, "Mine Fence", warn, hold, true);
            f.from = from; f.middle = Tunnel.Wrap(to);
            for (int s = -1; s <= 1; s += 2)
                for (int k = 0; k < 3; k++)
                {
                    var m = new Mine { Angle = Tunnel.Wrap(to + s * (room + Half + 0.26f * k)), T = new GameObject("Mine").transform };
                    m.T.SetParent(f.transform, false);
                    Act02A.MineShape(m.T, Size * 0.86f, "fence");
                    m.T.gameObject.AddComponent<Tumble>().Rate = new Vector3(40f + 20f * k, 55f * s, 25f);
                    m.Mark = Mark(f.transform, m.Angle, Half * 0.7f);
                    f.mines.Add(m);
                }
            f.Draw(0f);
            return f;
        }

        /// <summary>Stay where they left you, and roll when it comes.</summary>
        public override float LaneAt(float angle) => !spent && Mathf.Abs(Tunnel.Delta(angle, middle)) < 1f ? middle : float.NaN;

        protected override bool Covers(Vector2 p, float hull, float at)
        {
            foreach (Mine m in mines) if (Vector2.Distance(p, new Vector2(Mathf.Cos(m.Angle), Mathf.Sin(m.Angle))) < Size / Tunnel.RingRadius + hull) return true;
            return false;
        }

        protected override void Draw(float dt)
        {
            float k = Warned01;
            foreach (Mine m in mines)
            {
                Vector3 to = Tunnel.Ring(m.Angle);
                // An arc out and round to its place, never across the middle.
                m.T.position = Vector3.Lerp(from, to, Tunnel.EaseOut(k)) + new Vector3(0f, 0f, 13f * Mathf.Sin(k * Mathf.PI));
                m.T.localScale = Vector3.one * Mathf.Lerp(0.4f, 1f, k);
                m.Mark.enabled = Age < WarnTime && Blink;
            }
            if (spent || Age < LiveTo) return;
            spent = true;
            foreach (Mine m in mines) { Vfx.I.Fireball(m.T.position, 1.1f, new Color(1f, 0.4f, 0.2f)); m.T.gameObject.SetActive(false); }
            if (mines.Count > 0) AudioHub.I.Play(Sfx.BigBoom, 0.5f, 1.1f);
        }

        public override bool ShotHits(float angle, float prevZ, float z, Vector3 a, Vector3 b, int damage, Game game)
        {
            if (!Live || prevZ > 1.5f) return false;
            foreach (Mine m in mines)
            {
                if (Mathf.Abs(Tunnel.Delta(m.Angle, angle)) > Half + 0.2f) continue;
                m.Hp -= damage;
                Vector3 at = Tunnel.Ring(m.Angle);
                Effects.I.Sparks(at, new Color(1f, 0.6f, 0.3f), 2);
                AudioHub.I.Play(Sfx.Hit, 0.4f, 1.3f);
                if (m.Hp > 0) return true;
                Vfx.I.Fireball(at, 1.2f, new Color(1f, 0.4f, 0.2f));
                AudioHub.I.Play(Sfx.Boom, 0.6f, 1.2f);
                m.T.gameObject.SetActive(false);
                mines.Remove(m);
                return true;
            }
            return false;
        }

        protected override void OnDestroy() { Borrowed.Return(gameObject); base.OnDestroy(); }
    }

    /// <summary>
    /// Stage 13, THE SAPPER: a siege machine that tunnels. It hangs under what is left of a bridge by four of its six limbs, a
    /// boring head at one end, demolition charges racked along its belly, one round sensor for a face. It lays a charge on each
    /// third of the ring and fires them in the order it laid them: stand on the last, and step into each blast's place as it
    /// clears. It cannot arm them and keep its face shut at once. From half health it lays six.
    /// </summary>
    public sealed class Sapper : KitBoss
    {
        static readonly Color Paint = new Color(0.47f, 0.34f, 0.24f), Plate = new Color(0.33f, 0.28f, 0.3f), Dark = new Color(0.13f, 0.11f, 0.13f), Bare = new Color(0.36f, 0.34f, 0.38f), Stone = new Color(0.36f, 0.3f, 0.32f), Lens = new Color(0.1f, 1f, 0.42f), Fuse = new Color(1f, 0.3f, 0.07f), Work = new Color(1f, 0.62f, 0.25f);
        const int Ticks = 12;
        readonly Transform[] thighs = new Transform[6], shins = new Transform[6], claws = new Transform[6];
        readonly Vector3[] hips = new Vector3[6], feet = new Vector3[6];
        readonly Transform[] racked = new Transform[6], lids = new Transform[3], spans = new Transform[2];
        readonly Vector3[] hand = new Vector3[2], handTo = new Vector3[2];
        readonly MeshRenderer[] ticks = new MeshRenderer[Ticks];
        Transform hang, face, drill, held, wounds;
        MeshRenderer heldLamp;
        Timed count;
        float covered = 1f, clock, sway, left01 = 1f, bore, smoke;

        protected override float Uptime => 0.55f;

        protected override void Build()
        {
            Body.Radius = R * 0.62f;
            // The bridge it hangs from: two broken ends of deck, torn where the middle was, and the rail it grips.
            Transform bridge = NewNode("Bridge");
            Material concrete = Skins.Of(Surface.Stone, Stone, 4f, 0.08f);
            for (int s = 0; s < 2; s++)
            {
                float d = s == 0 ? -1f : 1f;
                spans[s] = new GameObject("Span").transform;
                spans[s].SetParent(bridge, false);
                spans[s].localPosition = new Vector3(d * R * 2.6f, R * 1.42f, 0.6f);
                var deck = new Sculpt();
                for (int k = 0; k < 6; k++) deck.Box(new Vector3(-d * R * (0.2f + 0.42f * k), 0.6f - 0.1f * (k % 2), 0f), new Vector3(R * 0.44f, 1.5f, 3.6f - 0.3f * (k == 5 ? 2 : 0)), Forge.Turn(d * (k == 5 ? 7f : 0f)));
                for (int k = 0; k < 6; k++) deck.Box(new Vector3(-d * R * (0.1f + 0.42f * k), 1.7f, -1.3f), new Vector3(1.5f, 1.1f, 0.5f), Quaternion.Euler(-16f, 0f, 0f));
                MeshKit.Child(spans[s], "Deck", deck.Done("deck"), concrete, Vector3.zero, Vector3.zero);
                Forge.Weld(spans[s], "Truss", Plate, 0f, c =>
                {
                    c.Truss(new Vector2(-d * 0.2f, -0.9f), new Vector2(-d * R * 2.35f, -0.9f), 0f, 1.2f, 2.6f, 0.24f, 11);
                    for (int k = 0; k < 7; k++) c.Rod(new Vector3(-d * R * 2.3f, 0.1f + 0.2f * k, -1.2f + 0.4f * k), new Vector3(-d * (R * 2.3f + 0.9f + 0.4f * (k % 3)), 0.2f * k - 0.3f * (k % 2), -1.2f + 0.4f * k), 0.09f, 4, 0f);
                });
                Forge.Weld(spans[s], "Lamps", Work, 1.6f, c => { for (int k = 0; k < 5; k++) if (k != 2) c.Box(new Vector3(-d * R * (0.3f + 0.42f * k), 0.2f, -1.9f), new Vector3(0.7f, 0.12f, 0.1f)); });
            }
            hang = NewNode("Walker");
            // The hull lies along the bridge: a riveted pressure body, ribbed, with armour shingled over its back.
            Forge.Weld(hang, "Hull", Plate, 0f, s =>
            {
                s.Tube(new[] { new Vector3(-R * 0.86f, 0f, 0.4f), new Vector3(-R * 0.62f, 0.1f, 0.4f), new Vector3(R * 0.3f, 0.15f, 0.4f), new Vector3(R * 0.72f, 0.3f, 0.6f), new Vector3(R * 0.98f, 0.35f, 0.8f) }, new[] { 1.5f, 2.15f, 2.3f, 1.9f, 1.1f }, 10);
                s.Box(new Vector3(0f, -R * 0.36f, 0.2f), new Vector3(R * 1.2f, 0.5f, 1.9f));       // the charge rail
            });
            Forge.Weld(hang, "Armour", Paint, 0f, s =>
            {
                for (int k = 0; k < 6; k++)
                {
                    float x = -R * 0.68f + k * R * 0.27f;
                    s.Box(new Vector3(x, 2.05f, -0.1f), new Vector3(R * 0.3f, 0.55f, 3.6f), Quaternion.Euler(0f, 0f, -9f)).Box(new Vector3(x, 1.5f, -1.75f), new Vector3(R * 0.29f, 1.7f, 0.45f), Quaternion.Euler(38f, 0f, -5f));
                    if (Mathf.Abs(x) > 2.4f) s.Box(new Vector3(x, -1.35f, -1.75f), new Vector3(R * 0.26f, 1.4f, 0.4f), Quaternion.Euler(-34f, 0f, 4f));
                }
                s.Box(new Vector3(R * 0.98f, 1.5f, 0.6f), new Vector3(1.6f, 2.2f, 2.2f), Forge.Turn(-14f));
            });
            Forge.Weld(hang, "Pipes", Bare, 0f, s =>
            {
                for (int k = 0; k < 3; k++) s.Tube(new[] { new Vector3(R * 0.42f, -0.3f - 0.5f * k, -2f), new Vector3(R * 0.72f, -0.2f - 0.55f * k, -1.9f), new Vector3(R * 1.02f, 0.4f - 0.5f * k, -0.6f), new Vector3(R * 1.1f, 1f - 0.4f * k, 0.8f) }, new[] { 0.16f, 0.16f, 0.16f, 0.16f }, 6);
                for (int k = 0; k < 2; k++) s.Rod(new Vector3(R * (0.9f + 0.14f * k), 2.4f, 0.4f), new Vector3(R * (0.95f + 0.16f * k), 4.4f, 0.8f), 0.32f, 8, 0.4f);
            });
            Forge.Weld(hang, "Vents", Fuse, 1.5f, s => { for (int k = 0; k < 4; k++) s.Box(new Vector3(R * 0.56f + 0.5f * k, 0.55f, -1.72f + 0.12f * k), new Vector3(0.18f, 1f, 0.1f), Forge.Turn(-12f)); });
            wounds = Forge.Weld(hang, "Wounds", Look.Danger, 1.9f, s => { for (int k = 0; k < 10; k++) s.Box(new Vector3(-R * 0.7f + k * R * 0.15f, 1.3f + 0.5f * Mathf.Sin(k * 5f), -2.05f), new Vector3(0.9f, 0.09f, 0.1f), Forge.Turn(k * 67f)); });
            wounds.gameObject.SetActive(false);
            // The boring head: rings of cutters stepping down to a point, turning on the hull's own axis.
            drill = new GameObject("Boring Head").transform;
            drill.SetParent(hang, false);
            drill.localPosition = new Vector3(-R * 0.86f, 0f, 0.4f);
            drill.localRotation = Forge.Turn(90f);       // its +y runs away from the hull
            Forge.Weld(drill, "Cutter Drums", Plate, 0f, s => { for (int k = 0; k < 5; k++) s.Rod(new Vector3(0f, 0.75f * k, 0f), new Vector3(0f, 0.75f * k + 0.62f, 0f), 2.15f - 0.42f * k, 12, 1.95f - 0.42f * k); });
            Forge.Weld(drill, "Cutters", Bare, 0f, s =>
            {
                for (int k = 0; k < 5; k++)
                {
                    int n = 11 - 2 * k;
                    for (int i = 0; i < n; i++)
                    {
                        float a = i * Tunnel.TwoPi / n + k * 0.4f, r = 2.05f - 0.42f * k;
                        Vector3 o = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)), t = new Vector3(-Mathf.Sin(a), 0f, Mathf.Cos(a));
                        Vector3 root = o * r + Vector3.up * (0.75f * k + 0.2f);
                        s.Rod(root, root + o * 0.55f + Vector3.up * 0.75f + t * 0.4f, 0.27f, 4, 0f);
                    }
                }
                s.Rod(new Vector3(0f, 3.5f, 0f), new Vector3(0f, 4.9f, 0f), 0.42f, 6, 0f);
            });
            for (int i = 0; i < 6; i++)
            {
                bool arm = i >= 4;
                float d = i % 2 == 0 ? -1f : 1f;
                hips[i] = arm ? new Vector3(d * R * 0.46f, -R * 0.2f, -1.3f) : new Vector3(d * R * (i < 2 ? 0.3f : 0.62f), R * 0.24f, i < 2 ? 1.6f : -0.7f);
                feet[i] = arm ? Vector3.zero : new Vector3(d * R * (i < 2 ? 0.62f : 1.5f), R * 1.26f, i < 2 ? 1.4f : -1.2f);
                thighs[i] = Forge.Weld(hang, "Thigh", Paint, 0f, s => { s.Box(Vector3.zero, new Vector3(0.95f, 0.8f, 1f)).Box(new Vector3(0f, -0.35f, 0f), new Vector3(1.25f, 0.5f, 0.55f)); });
                shins[i] = Forge.Weld(hang, "Shin", Bare, 0f, s => { s.Rod(new Vector3(0f, 0f, -0.5f), new Vector3(0f, 0f, 0.5f), 0.4f, 7, 0.3f).Rod(new Vector3(0.32f, -0.3f, -0.45f), new Vector3(0.28f, -0.25f, 0.2f), 0.16f, 5); });
                claws[i] = new GameObject("Claw").transform;
                claws[i].SetParent(hang, false);
                Forge.Weld(claws[i], "Claw", Bare, 0f, s =>
                {
                    s.Lump(Vector3.zero, Vector3.one * 0.5f, Quaternion.identity, 0.05f, 7, 5);
                    for (int k = 0; k < 3; k++) { Vector3 o = Quaternion.Euler(0f, k * 120f, 0f) * Vector3.right; s.Tube(new[] { o * 0.3f, o * 0.8f + Vector3.up * 0.4f, o * 0.35f + Vector3.up * 1.05f }, new[] { 0.2f, 0.2f, 0f }, 5); }
                });
                Forge.Weld(hang, "Shoulder", Dark, 0f, s => s.Lump(hips[i], Vector3.one * 0.72f, Quaternion.identity, 0.04f, 9, 6));
            }
            for (int s = 0; s < 2; s++) hand[s] = handTo[s] = Rest(s);
            for (int i = 0; i < 6; i++)
            {
                racked[i] = new GameObject("Racked Charge").transform;
                racked[i].SetParent(hang, false);
                racked[i].localPosition = new Vector3((i - 2.5f) * R * 0.2f, -R * 0.53f, -0.3f);
                Charge(racked[i], 0);
            }
            held = new GameObject("Held").transform;
            held.SetParent(hang, false);
            Charge(held, 0);
            heldLamp = MeshKit.Child(held, "Lamp", MeshKit.Ico(0.36f, 1), Look.Glow(Fuse, 2.4f), new Vector3(0f, 0f, -0.75f), Vector3.zero).GetComponent<MeshRenderer>();
            held.gameObject.SetActive(false);
            // The face: a deep armoured barrel, a lens, and a ring of lights that go out one by one as it counts.
            face = new GameObject("Face").transform;
            face.SetParent(hang, false);
            face.localPosition = new Vector3(0f, 0f, -1.9f);
            Forge.Weld(face, "Barrel", Plate, 0f, s =>
            {
                for (int k = 0; k < 14; k++) { float a = k * Tunnel.TwoPi / 14f; s.Box(Forge.Polar(a, 2.35f, 0f), new Vector3(0.75f, 1.12f, 1.9f), Forge.Turn(a * Mathf.Rad2Deg)); }
                for (int k = 0; k < 7; k++) { float a = k * Tunnel.TwoPi / 7f + 0.2f; s.Box(Forge.Polar(a, 2.85f, 0.2f), new Vector3(0.6f, 0.8f, 1.1f), Forge.Turn(a * Mathf.Rad2Deg)); }
            });
            Forge.Weld(face, "Well", Dark, 0f, s => s.Rod(new Vector3(0f, 0f, 0.4f), new Vector3(0f, 0f, 0.8f), 2.2f, 14));
            Heart("Sensor", 100, Lens, 1.15f, -2.4f);
            Lamp(Core.T, MeshKit.Arc(1.35f, 1.5f, 0f, Tunnel.TwoPi, 24, 0.2f), new Vector3(0f, 0f, 0.2f));
            for (int i = 0; i < Ticks; i++) { float a = Mathf.PI * 0.5f - (i + 0.5f) * Tunnel.TwoPi / Ticks; ticks[i] = Slab(face, new Vector3(0.36f, 0.2f, 0.12f), Forge.Polar(a, 1.85f, -0.35f), Fuse, a * Mathf.Rad2Deg, 2f).GetComponent<MeshRenderer>(); }
            for (int s = 0; s < 3; s++)
            {
                // Three leaves shut over it like the jaws of a chuck.
                lids[s] = new GameObject("Lid").transform;
                lids[s].SetParent(face, false);
                lids[s].localRotation = Forge.Turn(s * 120f + 90f);
                Forge.Weld(lids[s], "Leaf", Paint, 0f, c =>
                {
                    Vector3 tip = new Vector3(-0.02f, 0f, -0.3f), a = Forge.Polar(1.02f, 2.1f, 0.05f), b = Forge.Polar(0.36f, 2.15f, -0.1f), e = Forge.Polar(-0.36f, 2.15f, -0.1f), f = Forge.Polar(-1.02f, 2.1f, 0.05f);
                    Vector3 z = Vector3.forward * 0.3f;
                    c.Face(tip, a, b, tip, Vector3.back).Face(tip, b, e, tip, Vector3.back).Face(tip, e, f, tip, Vector3.back).Face(tip, a, a + z, tip + z, Forge.Polar(2.6f, 1f)).Face(tip, f, f + z, tip + z, Forge.Polar(-2.6f, 1f));
                    c.Box(new Vector3(1.4f, 0f, -0.3f), new Vector3(0.9f, 1.4f, 0.22f)).Box(new Vector3(0.75f, 0f, -0.38f), new Vector3(0.3f, 0.9f, 0.2f));
                });
                Forge.Weld(lids[s], "Leaf Lamp", Fuse, 1.4f, c => c.Box(new Vector3(1.4f, 0f, -0.43f), new Vector3(0.12f, 0.8f, 0.06f)));
            }
            Guard(count = new Timed(5f), Core);
        }

        /// <summary>A demolition charge: a drum in a clamp frame, with as many lit bars as its number.</summary>
        internal static void Charge(Transform on, int number)
        {
            Forge.Weld(on, "Drum", new Color(0.4f, 0.16f, 0.1f), 0f, s => s.Rod(new Vector3(0f, -0.62f, 0f), new Vector3(0f, 0.62f, 0f), 0.5f, 9));
            Forge.Weld(on, "Clamps", Bare, 0f, s =>
            {
                for (int e = -1; e <= 1; e += 2) { s.Box(new Vector3(0f, e * 0.58f, 0f), new Vector3(1.24f, 0.2f, 1.15f)).Box(new Vector3(e * 0.56f, 0f, 0f), new Vector3(0.14f, 1.2f, 0.5f)); s.Rod(new Vector3(e * 0.3f, 0.62f, -0.1f), new Vector3(e * 0.12f, 1.05f, -0.1f), 0.07f, 5); }
            });
            if (number > 0) Forge.Weld(on, "Number", new Color(1f, 0.72f, 0.2f), 2.2f, s => { for (int k = 0; k < number; k++) s.Box(new Vector3((k % 3 - (Mathf.Min(number, 3) - 1) * 0.5f) * 0.3f, number > 3 ? 0.2f - 0.4f * (k / 3) : 0f, -0.55f), new Vector3(0.14f, number > 3 ? 0.3f : 0.62f, 0.08f)); });
        }

        Vector3 Rest(int s) => new Vector3((s == 0 ? -1f : 1f) * R * 0.6f, -R * 0.72f, -2.4f);

        protected override IEnumerator Round()
        {
            int charges = Halved ? 6 : 3;
            float way = Random.value < 0.5f ? 1f : -1f, first = G.Player.Angle, every = Halved ? 0.82f : 0.98f, plant = Halved ? 0.26f : 0.36f, fuse = 1.05f;
            // Bare face first: it cannot arm them and cover itself at once.
            float all = plant * 3f + fuse + every * (charges - 1) + 0.5f;
            count.Show(all);
            left01 = 1f;
            yield return Wait(0.25f);
            var angles = new float[charges];
            for (int i = 0; i < charges; i++) angles[i] = first + way * i * Tunnel.TwoPi / 3f;
            G.AddHazard(Countdown.Create(G.HazardRoot, CentrePos + new Vector3(0f, -R * 0.6f, -1f), angles, plant * 3f + fuse, every, plant, Fuse));
            for (int i = 0; i < 3; i++)
            {
                int s = Mathf.Cos(angles[i]) < 0f ? 0 : 1;
                handTo[s] = new Vector3(Mathf.Cos(angles[i]) * R * 1.15f, Mathf.Sin(angles[i]) * R * 1.15f, -5f);
                racked[i].gameObject.SetActive(false);
                if (Halved) racked[5 - i].gameObject.SetActive(false);
                AudioHub.I.Play(Sfx.Hit, 0.5f, 0.7f + 0.1f * i);
                yield return Wait(plant);
                handTo[s] = Rest(s);
            }
            // Counting: the ring of lights runs down, a share of it to a blast.
            for (int i = 0; i < charges; i++)
            {
                left01 = 1f - (i + 1f) / charges;
                AudioHub.I.Play(Sfx.Ping, 0.6f, 0.9f - 0.05f * i);
                yield return Wait(i == 0 ? fuse : every);
            }
            yield return Wait(0.5f);
            count.Hide();
            // Face shut: it drives its boring head into its own bridge, and throws you the pieces.
            foreach (Transform t in racked) t.gameObject.SetActive(true);
            for (int k = 0; k < (Halved ? 3 : 2); k++)
            {
                sway = 1f; bore = 1f;
                AudioHub.I.Play(Sfx.Boom, 0.6f, 0.6f);
                Juice.I.Shake(0.2f);
                Vector3 bite = CentrePos + new Vector3(-R * 1.3f, R * 1.05f, 0f);
                Effects.I.Debris(bite, Stone, 7, 1.4f);
                Effects.I.Sparks(bite, Work, 8);
                Hurl(G.Player.Angle, Stone, 1.15f, 13f);
                yield return Wait(0.62f);
            }
            yield return Wait(0.7f);
        }

        /// <summary>It has gone through one of the bridge's ends and hangs from what is left.</summary>
        protected override IEnumerator HalfTime()
        {
            Warn();
            AudioHub.I.Play(Sfx.BigBoom, 0.8f, 0.6f);
            for (int i = 0; i < 3; i++) Vfx.I.Fireball(spans[1].position + new Vector3(-R * (1f + 0.4f * i), 0f, -2f), 2.4f, Fuse);
            for (float t = 0f; t < 1.2f; t += Time.deltaTime)
            {
                float e = Tunnel.EaseOut(t / 0.9f);
                spans[1].localRotation = Quaternion.Euler(0f, 0f, 13f * e + 3f * Mathf.Sin(t * 14f) * (1f - e));
                feet[1] = new Vector3(R * 0.62f, R * (1.26f - 0.42f * e), 1.4f);
                feet[3] = new Vector3(R * 1.5f, R * (1.26f - 0.22f * e), -1.2f);
                sway = 1.4f;
                yield return null;
            }
        }

        protected override void OnHalved()
        {
            wounds.gameObject.SetActive(true);
            Effects.I.Debris(CentrePos + new Vector3(0f, 2f, -2f), Paint, 10, 1.5f);
        }

        static void Link(Transform bar, Vector3 a, Vector3 b, float thick)
        {
            Vector3 d = b - a;
            bar.localPosition = (a + b) * 0.5f;
            bar.localRotation = Quaternion.LookRotation(d.sqrMagnitude > 0.001f ? d : Vector3.up, Vector3.back);
            bar.localScale = new Vector3(thick, thick, d.magnitude);
        }

        protected override void Pose(float dt)
        {
            if (State != St.Dying) CoreOpen = count.Open(Core);
            covered = Mathf.MoveTowards(covered, CoreOpen || State == St.Dying ? 0f : 1f, dt * 4f);
            for (int s = 0; s < 3; s++)
            {
                float a = (s * 120f + 90f) * Mathf.Deg2Rad, o = 1f - covered;
                lids[s].localPosition = Forge.Polar(a, 1.75f * Tunnel.EaseInOut(o), -0.85f + 0.5f * o);
                lids[s].localRotation = Forge.Turn(s * 120f + 90f) * Quaternion.Euler(0f, -62f * o, 0f);
            }
            for (int i = 0; i < Ticks; i++) Look.Fade(ticks[i], CoreOpen || State == St.Dying ? (i < Mathf.CeilToInt(left01 * Ticks - 0.01f) ? Fuse * 2.2f : Dark * 0.4f) : Fuse * 0.25f, Color.black, 0.999f);
            clock += dt;
            sway = Mathf.MoveTowards(sway, 0.12f, dt * 0.8f);
            bore = Mathf.MoveTowards(bore, 0f, dt * 0.9f);
            drill.Rotate(0f, (70f + 900f * bore) * dt, 0f, Space.Self);
            Vector3 off = new Vector3(Mathf.Sin(clock * 1.5f) * 0.28f - 0.6f * bore, Mathf.Sin(clock * 11f) * 0.3f * sway + Mathf.Sin(clock * 2.2f) * 0.12f, 0f);
            hang.localPosition = off;
            Core.T.localPosition = off + new Vector3(0f, 0f, -2.4f);
            // The face turns to keep you in it.
            Vector2 you = (Vector2)G.Player.Position / Tunnel.RingRadius;
            face.localRotation = Quaternion.Slerp(face.localRotation, State == St.Dying ? face.localRotation : Quaternion.Euler(you.y * 13f, -you.x * 13f, 0f), 1f - Mathf.Exp(-dt * 5f));
            if (Halved && (smoke -= dt) < 0f) { smoke = 0.13f; Vfx.I.Burn(hang.TransformPoint(new Vector3(R * 0.7f, 1.9f, -1.4f)), 1.6f, Random.value); }
            for (int i = 0; i < 6; i++)
            {
                bool arm = i >= 4;
                float d = i % 2 == 0 ? -1f : 1f;
                Vector3 end;
                if (arm) { hand[i - 4] = Vector3.Lerp(hand[i - 4], handTo[i - 4], 1f - Mathf.Exp(-dt * 13f)); end = hand[i - 4]; }
                else end = feet[i] - off;       // the feet stay where they grip
                Vector3 mid = (hips[i] + end) * 0.5f, knee = arm ? mid + new Vector3(d * R * 0.3f, -R * 0.1f, 0.5f) : mid + new Vector3(d * R * (i < 2 ? 0.5f : 0.42f), -R * 0.1f, -0.5f);
                Link(thighs[i], hips[i], knee, arm ? 0.8f : 1.05f);
                Link(shins[i], knee, end, arm ? 0.85f : 1.05f);
                claws[i].localPosition = end;
                claws[i].localRotation = Quaternion.FromToRotation(Vector3.up, arm ? new Vector3(0f, -0.3f, -1f) : Vector3.up);
            }
        }

        protected override void OnLit(Part p, bool lit) => AudioHub.I.Play(lit ? Sfx.PowerUp : Sfx.Hit, 0.5f, lit ? 0.6f : 0.5f);

        /// <summary>The last charge is still clamped in its own limb. The lights run down once more.</summary>
        protected override IEnumerator Die()
        {
            foreach (Transform t in racked) t.gameObject.SetActive(false);
            left01 = 1f;
            held.gameObject.SetActive(true);
            handTo[1] = new Vector3(R * 0.95f, -R * 0.45f, -4f);
            for (float t = 0f; t < 0.4f; t += Time.deltaTime) { held.localPosition = hand[1] + new Vector3(0f, 0f, -0.8f); yield return null; }
            // It wrenches at the arm to be rid of it.
            float next = 0f;
            for (float t = 0f; t < 1.9f; t += Time.deltaTime)
            {
                float u = t / 1.9f;
                handTo[1] = new Vector3(R * (0.95f + 0.45f * Mathf.Sin(t * 7f) * u), -R * (0.45f - 0.3f * Mathf.Sin(t * 5.3f) * u), -4f - 1.5f * u);
                held.localPosition = hand[1] + new Vector3(0f, 0f, -0.8f);
                sway = 0.6f + u;
                left01 = 1f - Mathf.Clamp01(u * 1.08f);
                heldLamp.enabled = Mathf.Repeat(t * Mathf.Lerp(3f, 13f, u), 1f) < 0.5f;
                if (t >= next) { next = t + Mathf.Lerp(0.34f, 0.07f, u); AudioHub.I.Play(Sfx.Ping, 0.6f, 0.8f + 0.4f * u); }
                if (Random.value < 0.12f) Vfx.I.Fireball(CentrePos + new Vector3(Random.Range(-R, R) * 0.7f, Random.Range(-1.5f, 1.5f), -2f), 0.9f, Fuse);
                yield return null;
            }
            left01 = 0f;
            heldLamp.enabled = true;
            yield return Wait(0.35f);
            Vfx.I.Fireball(held.position, 4.2f, Fuse);
            Breakup.I.Wreck(hang, CentrePos + new Vector3(R * 0.5f, -1f, 0f), Vector3.zero, 2f, 2.2f, 0.5f, 90);
            hang.gameObject.SetActive(false);
            Core.T.gameObject.SetActive(false);
            AudioHub.I.Play(Sfx.BigBoom, 1f, 0.55f);
            Juice.I.Shake(1f);
            Juice.I.Flash(new Color(1f, 0.7f, 0.4f), 0.5f);
            Juice.I.HitStop(0.1f);
            // And what was left of the bridge comes down after it.
            for (float t = 0f; t < 1.6f; t += Time.deltaTime)
            {
                for (int s = 0; s < 2; s++)
                {
                    float d = s == 0 ? 1f : -1f;
                    spans[s].localRotation = Quaternion.Euler(0f, 0f, (s == 1 ? 13f : 0f) - d * 52f * Tunnel.EaseInOut(t / 1.5f));
                    spans[s].localPosition += new Vector3(0f, -16f * t * Time.deltaTime, 0f);
                }
                if (Random.value < 0.2f) Effects.I.Debris(CentrePos + new Vector3(Random.Range(-R, R) * 1.6f, R, 0f), Stone, 3, 1.5f);
                yield return null;
            }
        }
    }

    /// <summary>
    /// The Sapper's count: a charge to each third of the ring, wearing its number in lit bars, laid one after the other and
    /// fired in that order. Each blast fills its whole third, so there is always one place left: where the last one was.
    /// </summary>
    public sealed class Countdown : Standing
    {
        const float Third = Mathf.PI / 3f, Blast = 0.3f, Flight = 0.42f;
        sealed class One { public Transform T, Edges; public MeshRenderer Lamp; public bool Landed, Blown; }
        readonly List<One> all = new List<One>();
        float[] angles;
        float every, plant;
        Vector3 from;

        public static Countdown Create(Transform parent, Vector3 from, float[] angles, float fuse, float every, float plant, Color color)
        {
            Countdown c = New<Countdown>(parent, "Countdown", fuse, (angles.Length - 1) * every + Blast, false);
            c.from = from; c.angles = angles; c.every = every; c.plant = plant;
            for (int i = 0; i < angles.Length; i++)
            {
                var o = new One { T = new GameObject("Charge " + (i + 1)).transform };
                o.T.SetParent(c.transform, false);
                o.T.localRotation = Quaternion.Euler(0f, 0f, c.At(i) * Mathf.Rad2Deg - 90f);
                Sapper.Charge(o.T, i + 1);
                o.Lamp = MeshKit.Child(o.T, "Lamp", MeshKit.Octa(0.26f, 0.26f, 0.24f), Look.Glow(color, 2.6f), new Vector3(0f, -0.95f, -0.2f), Vector3.zero).GetComponent<MeshRenderer>();
                // What it will reach: two trip lines out from near the middle, either side of its third.
                o.Edges = new GameObject("Reach").transform;
                o.Edges.SetParent(c.transform, false);
                for (int s = -1; s <= 1; s += 2)
                {
                    float a = angles[i] + s * (Third - 0.02f);
                    Vector3 d = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * Tunnel.RingRadius;
                    MeshKit.Child(o.Edges, "Line", MeshKit.Pyramid(4, 0.1f, Tunnel.RingRadius * 0.9f), Look.Glow(color, 2.2f), d * 1.32f, new Vector3(0f, 0f, a * Mathf.Rad2Deg + 90f));
                }
                o.Edges.gameObject.SetActive(false);
                c.all.Add(o);
            }
            c.Draw(0f);
            return c;
        }

        // Set a little apart when a third gets a second one.
        float At(int i) => angles[i] + (angles.Length > 3 ? (i < 3 ? -0.17f : 0.17f) : 0f);
        float When(int i) => WarnTime + i * every;
        float Planted(int i) => i < 3 ? i * plant : When(i - 3) + 0.25f;       // a second one goes down as soon as its place is clear

        protected override bool Covers(Vector2 p, float hull, float at)
        {
            if (p.magnitude < 0.5f) return false;
            float a = Mathf.Atan2(p.y, p.x);
            for (int i = 0; i < angles.Length; i++)
                if (at >= When(i) && at < When(i) + Blast && Mathf.Abs(Tunnel.Delta(angles[i], a)) < Third + hull * 0.5f) return true;
            return false;
        }

        protected override void Draw(float dt)
        {
            for (int i = 0; i < all.Count; i++)
            {
                One o = all[i];
                float left = When(i) - Age, down = Age - Planted(i);
                bool there = down > 0f && left > 0f;
                o.T.gameObject.SetActive(there);
                if (there)
                {
                    float k = Mathf.Clamp01(down / Flight);
                    o.T.localPosition = Vector3.Lerp(from, Tunnel.Ring(At(i)) * 1.2f, Tunnel.EaseOut(k));
                    o.T.localScale = Vector3.one * Mathf.Lerp(0.6f, 1.3f, k);
                    if (k >= 1f && !o.Landed) { o.Landed = true; AudioHub.I.Play(Sfx.Hit, 0.6f, 0.7f + 0.1f * (i % 3)); }
                }
                // Quick for the next to go, slow for the ones behind it.
                bool next = left < every, blink = Mathf.Repeat(Age * (left < 0.5f ? 12f : next ? 6f : 1.6f), 1f) < 0.55f;
                o.Lamp.transform.localScale = Vector3.one * (blink ? 1.4f : 0.5f);
                o.Edges.gameObject.SetActive(there && next && blink);
                if (left > 0f || o.Blown) continue;
                o.Blown = true;
                // The whole third goes up, from the wall in to where the reach ends.
                for (int k = 0; k < 7; k++) Vfx.I.Fireball(Tunnel.Ring(angles[i] + Mathf.Lerp(-0.86f, 0.86f, k / 6f)) * (k % 2 == 0 ? 1.02f : 0.78f), k % 2 == 0 ? 1.5f : 1.1f, new Color(1f, 0.5f, 0.2f));
                Effects.I.Debris(Tunnel.Ring(angles[i]), new Color(0.4f, 0.3f, 0.3f), 8, 1.2f);
                AudioHub.I.Play(Sfx.BigBoom, 0.6f, 0.75f + 0.1f * (i % 3));
                Juice.I.Shake(0.35f);
            }
        }
    }

    /// <summary>
    /// Stage 14, THE GAOLER: a warden ship, bow on, with a barred lamp at its prow and seven cell blocks towed on chains. It shuts
    /// a cage round your ship and marches it about the ring; the lamp shows one coupling's colour, and the cage will be walked
    /// past that coupling. Shoot it and the cage falls away, the block goes free, and the bars come off the lamp.
    /// </summary>
    public sealed class Gaoler : KitBoss
    {
        static readonly Color Iron = new Color(0.2f, 0.24f, 0.29f), Plate = new Color(0.13f, 0.16f, 0.2f), Dark = new Color(0.07f, 0.085f, 0.11f), Rust = new Color(0.27f, 0.17f, 0.12f), Link_ = new Color(0.33f, 0.36f, 0.41f), Flame = new Color(1f, 0.58f, 0.12f), Bars = new Color(0.75f, 1f, 0.3f), Cabin = new Color(1f, 0.62f, 0.26f);
        static readonly Color[] Code = { new Color(1f, 0.1f, 0.08f), new Color(1f, 0.46f, 0.02f), new Color(0.95f, 0.88f, 0.05f), new Color(0.1f, 1f, 0.2f), new Color(0.05f, 0.72f, 1f), new Color(0.3f, 0.25f, 1f), new Color(1f, 0.1f, 0.8f) };
        const int Blocks = 7;

        /// <summary>Only the coupling that matches the lamp can be hurt.</summary>
        sealed class Match : Lock { public Part Now; public override bool Open(Part p) => p == Now && p.Alive; }

        sealed class Block { public Transform T, Left, Right, Chain; public MeshRenderer Light; public float Angle; public bool Free; }
        readonly Part[] couplings = new Part[Blocks];
        readonly Block[] blocks = new Block[Blocks];
        readonly Transform[] cage = new Transform[2];
        Match match;
        Timed lamp;
        CellCage cell;
        Transform ship, wounds;
        MeshRenderer sign, beam;
        float slid, turn, strain, smoke;
        int last;

        protected override float Uptime => 0.4f;

        protected override void Build()
        {
            Body.Radius = R * 0.62f;
            for (int i = 0; i < Blocks; i++)
            {
                float a = i * Tunnel.TwoPi / Blocks + 0.2f;
                Part k = couplings[i] = WeakPoint("Coupling " + (i + 1), a, 0.36f, 5, Code[i], 1f, -0.8f, 1.2f);
                // The node's +Y looks at the middle: a clamp with two jaws, a lamp in it, bolted to an arm off the ship.
                Transform on = k.T;
                Forge.Weld(on, "Clamp", Iron, 0f, s =>
                {
                    s.Rod(new Vector3(0f, 0f, 0.1f), new Vector3(0f, 0f, 0.7f), 0.95f, 8);
                    for (int e = -1; e <= 1; e += 2) s.Box(new Vector3(e * 0.82f, -0.25f, -0.1f), new Vector3(0.42f, 1.7f, 0.8f), Forge.Turn(e * 9f)).Box(new Vector3(e * 0.55f, -1.05f, -0.1f), new Vector3(0.7f, 0.4f, 0.7f), Forge.Turn(e * -28f));
                    s.Box(new Vector3(0f, 1.2f, 0.5f), new Vector3(0.8f, 1.6f, 0.6f));
                });
                Lamp(on, MeshKit.Ico(0.62f, 1), new Vector3(0f, -0.05f, -0.15f));
                Forge.Weld(on, "Code Bars", Code[i] * 0.4f, 0f, s => { for (int e = -1; e <= 1; e += 2) s.Box(new Vector3(e * 0.84f, 0.1f, -0.54f), new Vector3(0.22f, 0.8f, 0.06f)); });
                blocks[i] = MakeBlock(i, a);
            }
            // The tow frame behind it all: a hooked claw of armour between each pair of chains.
            Forge.Weld(Hull, "Tow Frame", Plate, 0f, s =>
            {
                for (int i = 0; i < Blocks; i++)
                {
                    float a = (i + 0.5f) * Tunnel.TwoPi / Blocks + 0.2f;
                    Quaternion q = Forge.Turn(a * Mathf.Rad2Deg);
                    s.Box(Forge.Polar(a, R * 0.62f, 2.4f), new Vector3(R * 0.62f, R * 0.4f, 1.6f), q).Box(Forge.Polar(a, R * 0.72f, 1.4f), new Vector3(R * 0.4f, R * 0.2f, 0.8f), q);
                    s.Tube(new[] { Forge.Polar(a, R * 0.8f, 2f), Forge.Polar(a + 0.03f, R * 1.12f, 1.5f), Forge.Polar(a + 0.2f, R * 1.42f, -0.4f) }, new[] { R * 0.17f, R * 0.1f, 0f }, 6);
                }
            });
            Forge.Weld(Hull, "Frame Lights", Bars, 1.2f, s => { for (int i = 0; i < Blocks; i++) { float a = (i + 0.5f) * Tunnel.TwoPi / Blocks + 0.2f; s.Box(Forge.Polar(a, R * 0.72f, 0.95f), new Vector3(R * 0.22f, 0.12f, 0.1f), Forge.Turn(a * Mathf.Rad2Deg)); } });
            ship = NewNode("Warden Ship");
            BuildShip();
            Heart("Lamp", 100, Flame, R * 0.17f, -3.4f);
            for (int s = 0; s < 2; s++)
            {
                float d = s == 0 ? -1f : 1f;
                cage[s] = new GameObject("Bars").transform;
                cage[s].SetParent(ship, false);
                Forge.Weld(cage[s], "Lamp Bars", Link_, 0f, c =>
                {
                    for (int k = 0; k < 3; k++) { float x = d * (0.2f + 0.52f * k); c.Tube(new[] { new Vector3(x, -1.75f, 0.5f), new Vector3(x, -1f, -0.35f + 0.22f * k), new Vector3(x, 1f, -0.35f + 0.22f * k), new Vector3(x, 1.75f, 0.5f) }, new[] { 0.13f, 0.13f, 0.13f, 0.13f }, 6); }
                    for (int k = -1; k <= 1; k += 2) c.Box(new Vector3(d * 0.72f, k * 0.85f, -0.2f), new Vector3(1.45f, 0.2f, 0.3f), Quaternion.Euler(0f, d * -20f, 0f));
                });
            }
            Guard(match = new Match(), couplings);
            Guard(lamp = new Timed(4f), Core);
        }

        /// <summary>The warden ship head on: a blunt armoured prow with the lamp in it, cheeks and rams either side, a bridge
        /// standing tall behind, engine nacelles out on pylons, and a keel hung with winches.</summary>
        void BuildShip()
        {
            Forge.Weld(ship, "Prow", Plate, 0f, s =>
            {
                for (int k = 0; k < 8; k++)
                {
                    // The lamp's housing: eight raked plates round a dark well.
                    float a = (k + 0.5f) * Tunnel.TwoPi / 8f;
                    Vector3 P(float b, float r, float z) => new Vector3(Mathf.Cos(b) * r, Mathf.Sin(b) * r * 0.95f, z);
                    float b0 = k * Tunnel.TwoPi / 8f, b1 = (k + 1) * Tunnel.TwoPi / 8f;
                    s.Face(P(b0, 1.9f, -2.9f), P(b1, 1.9f, -2.9f), P(b1, 3.5f, -1f), P(b0, 3.5f, -1f), new Vector3(Mathf.Cos(a), Mathf.Sin(a), -1f));
                    s.Face(P(b0, 3.5f, -1f), P(b1, 3.5f, -1f), P(b1, 3.9f, 1.6f), P(b0, 3.9f, 1.6f), new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f));
                    s.Box(P(a, 1.95f, -2.7f), new Vector3(0.5f, 1.55f, 0.7f), Forge.Turn(a * Mathf.Rad2Deg));
                }
            });
            Forge.Weld(ship, "Well", Dark, 0f, s => s.Rod(new Vector3(0f, 0f, -2.2f), new Vector3(0f, 0f, -1.6f), 1.95f, 12));
            Forge.Weld(ship, "Armour", Iron, 0f, s =>
            {
                for (int e = -1; e <= 1; e += 2)
                {
                    // Cheek plates lapped back along the bow, and the rams under them.
                    for (int k = 0; k < 3; k++) s.Box(new Vector3(e * (2.9f + 0.55f * k), 0.5f - 0.9f * k, -1.6f + 0.7f * k), new Vector3(0.5f, 2.5f, 2.3f), Quaternion.Euler(0f, e * 34f, e * (12f + 8f * k)));
                    s.Tube(new[] { new Vector3(e * 2.2f, -2.6f, -3.9f), new Vector3(e * 2.4f, -2.4f, -2f), new Vector3(e * 2.6f, -2.2f, 1f) }, new[] { 0f, 0.6f, 0.95f }, 6);
                    s.Box(new Vector3(e * 1.7f, 3.4f, 0f), new Vector3(1.4f, 1.6f, 2.6f), Forge.Turn(e * 24f));
                    // Pylons and nacelles.
                    s.Beam(new Vector3(e * 3f, 0.4f, 1f), new Vector3(e * 5.9f, 1.7f, 1.6f), 0.8f).Beam(new Vector3(e * 3f, -1.4f, 1.2f), new Vector3(e * 5.9f, 1.2f, 1.8f), 0.5f);
                }
                s.Box(new Vector3(0f, -3.6f, 0.4f), new Vector3(2.4f, 1.8f, 2.6f)).Box(new Vector3(0f, -4.7f, 0.8f), new Vector3(1.4f, 1.2f, 2.2f));
            });
            Forge.Weld(ship, "Nacelles", Plate, 0f, s =>
            {
                for (int e = -1; e <= 1; e += 2)
                {
                    s.Tube(new[] { new Vector3(e * 6.2f, 1.8f, -1.4f), new Vector3(e * 6.2f, 1.8f, -0.4f), new Vector3(e * 6.2f, 1.8f, 2.6f) }, new[] { 0.7f, 1.25f, 1.1f }, 9);
                    for (int k = 0; k < 3; k++) s.Box(new Vector3(e * (6.2f + 0.5f * k), 3f - 0.2f * k, 1f), new Vector3(0.18f, 1.8f - 0.4f * k, 1.6f), Forge.Turn(e * -18f));
                }
            });
            Transform tower = new GameObject("Bridge").transform;
            tower.SetParent(ship, false);
            var keep = new Sculpt();
            keep.Box(new Vector3(0f, 4.9f, 1f), new Vector3(3.1f, 3f, 2.2f)).Box(new Vector3(0f, 6.5f, 0.8f), new Vector3(5f, 1.1f, 1.9f));
            MeshKit.Child(tower, "Keep", keep.Done("keep"), Skins.Of(Surface.Windows, Plate * 1.1f, 2.4f, 0.06f, Cabin * 1.3f), Vector3.zero, Vector3.zero);
            Forge.Weld(tower, "Masts", Iron, 0f, s =>
            {
                s.Box(new Vector3(0f, 7.25f, 0.8f), new Vector3(5.4f, 0.3f, 2.3f));
                for (int e = -1; e <= 1; e += 2) s.Rod(new Vector3(e * 1.9f, 7.3f, 1f), new Vector3(e * 2.5f, 10f, 1.2f), 0.13f, 5, 0f).Rod(new Vector3(e * 0.6f, 7.3f, 1f), new Vector3(e * 0.6f, 9f, 1f), 0.1f, 5, 0f);
            });
            sign = Forge.Weld(ship, "Code Lamp", Dark, 1f, s => { s.Box(new Vector3(0f, 2.75f, -1.95f), new Vector3(2.2f, 0.5f, 0.5f), Quaternion.Euler(-40f, 0f, 0f)); for (int e = -1; e <= 1; e += 2) s.Box(new Vector3(e * 1.75f, 6.5f, -0.2f), new Vector3(1f, 0.34f, 0.12f)).Box(new Vector3(e * 3f, -1.9f, -1.9f), new Vector3(0.16f, 1f, 0.16f), Forge.Turn(e * 20f)); }).GetComponent<MeshRenderer>();
            Forge.Weld(ship, "Running Lights", Bars, 1.3f, s => { for (int e = -1; e <= 1; e += 2) for (int k = 0; k < 4; k++) s.Box(new Vector3(e * (3.75f + 0.1f * k), 2f - 1.3f * k, 0.1f), new Vector3(0.12f, 0.6f, 0.12f)); });
            wounds = Forge.Weld(ship, "Wounds", Look.Danger, 1.8f, s => { for (int k = 0; k < 11; k++) { float a = k * 2.4f, r = 2.4f + 0.12f * k; s.Box(new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r * 0.95f, -2.35f + 0.14f * k), new Vector3(0.9f, 0.09f, 0.12f), Forge.Turn(k * 71f)); } });
            wounds.gameObject.SetActive(false);
            beam = MeshKit.Child(ship, "Lamp Glow", Look.HaloCard, Look.Halo(Flame, 0.7f), new Vector3(0f, 0f, -4.2f), Vector3.zero, 7f).GetComponent<MeshRenderer>();
        }

        /// <summary>A cell block on its chain: a riveted box with a barred, lit front of two doors.</summary>
        Block MakeBlock(int i, float a)
        {
            var b = new Block { Angle = a, Chain = new GameObject("Tow Chain").transform, T = new GameObject("Cell Block").transform };
            b.Chain.SetParent(Hull, false);
            b.Chain.localRotation = Forge.Turn(a * Mathf.Rad2Deg);
            Forge.Weld(b.Chain, "Links", Link_, 0f, s => { for (int k = 0; k < 6; k++) { float x = R * 1.02f + k * 0.62f, w = k % 2 == 0 ? 0.42f : 0.14f, h = k % 2 == 0 ? 0.14f : 0.42f; s.Box(new Vector3(x, w * 0.5f, -0.6f), new Vector3(0.78f, 0.13f, h)).Box(new Vector3(x, -w * 0.5f, -0.6f), new Vector3(0.78f, 0.13f, h)); } });
            b.T.SetParent(Hull, false);
            b.T.localPosition = Forge.Polar(a, R * 1.02f + 5.3f, -0.4f);
            b.T.localRotation = Forge.Turn(a * Mathf.Rad2Deg - 90f);
            Forge.Weld(b.T, "Shell", i % 2 == 0 ? Plate : Color.Lerp(Plate, Rust, 0.6f), 0f, s =>
            {
                for (int e = -1; e <= 1; e += 2)
                {
                    s.Box(new Vector3(e * 1.75f, 0f, 0.4f), new Vector3(0.5f, 3.5f, 3f)).Box(new Vector3(0f, e * 1.6f, 0.4f), new Vector3(3.9f, 0.45f, 3f));
                    for (int k = 0; k < 3; k++) s.Box(new Vector3(e * 2.05f, -1.2f + 1.2f * k, 0.2f), new Vector3(0.2f, 0.6f, 2.6f));
                }
                s.Box(new Vector3(0f, 0f, 1.7f), new Vector3(3.5f, 3f, 0.4f)).Box(new Vector3(0f, -1.95f, 0f), new Vector3(1.6f, 0.4f, 1.6f));
            });
            b.Light = Forge.Weld(b.T, "Cell Light", Cabin, 0.9f, s => s.Box(new Vector3(0f, 0f, 0.4f), new Vector3(3.1f, 2.8f, 0.1f))).GetComponent<MeshRenderer>();
            Forge.Weld(b.T, "Decks", Dark, 0f, s => s.Box(new Vector3(0f, 0f, 0.1f), new Vector3(3.2f, 0.16f, 0.7f)).Box(new Vector3(0f, 0f, 0.1f), new Vector3(0.16f, 2.9f, 0.7f)));
            for (int s = 0; s < 2; s++)
            {
                float d = s == 0 ? -1f : 1f;
                Transform leaf = new GameObject("Door").transform;
                leaf.SetParent(b.T, false);
                leaf.localPosition = new Vector3(d * 1.55f, 0f, -0.95f);
                Forge.Weld(leaf, "Bars", Link_, 0f, c => { for (int k = 0; k < 4; k++) c.Box(new Vector3(-d * (0.14f + 0.4f * k), 0f, 0f), new Vector3(0.11f, 2.8f, 0.14f)); for (int k = -1; k <= 1; k++) c.Box(new Vector3(-d * 0.76f, k * 1.25f, 0f), new Vector3(1.5f, 0.16f, 0.18f)); });
                if (s == 0) b.Left = leaf; else b.Right = leaf;
            }
            return b;
        }

        Part NextCoupling()
        {
            // The live one nearest a comfortable march away.
            Part best = null; float bestOff = 99f;
            for (int i = 0; i < Blocks; i++)
            {
                Part k = couplings[(i + last) % Blocks];
                if (!k.Alive) continue;
                float off = Mathf.Abs(Mathf.Abs(Tunnel.Delta(G.Player.Angle, k.WorldAngle(Spin))) - 1.45f);
                if (off < bestOff) { bestOff = off; best = k; }
            }
            return best;
        }

        protected override IEnumerator Round()
        {
            Part key = NextCoupling();
            if (key == null) { yield return Bare(); yield break; }
            // The colour first, and a breath to read it.
            last++;
            match.Now = null;
            sign.sharedMaterial = Look.Glow(key.Color, 2.2f);
            AudioHub.I.Play(Sfx.Warning, 0.5f, 0.7f);
            strain = 1f;
            yield return Wait(0.35f);
            float at = G.Player.Angle, to = Tunnel.Delta(at, key.WorldAngle(Spin)), way = Mathf.Sign(to), rate = Halved ? 1.3f : 0.95f;
            const float shut = 1.15f;
            // The march: to the coupling, a halt there, on past it, back, and a halt again.
            var walk = new List<Vector2> { new Vector2(0f, at), new Vector2(shut + 0.25f, at) };
            void Step(float angle, float halt)
            {
                Vector2 was = walk[walk.Count - 1];
                walk.Add(new Vector2(was.x + Mathf.Abs(angle - was.y) / rate, angle));
                if (halt > 0f) walk.Add(new Vector2(walk[walk.Count - 1].x + halt, angle));
            }
            Step(at + to, 0.9f);
            Step(at + to + way * 1.25f, 0.1f);
            Step(at + to, 1.1f);
            Step(at + to - way * 0.8f, 0f);
            G.AddHazard(cell = CellCage.Create(G.HazardRoot, walk, shut, Halved, Bars));
            yield return Wait(shut);
            match.Now = key;
            float hold = walk[walk.Count - 1].x - shut, spit = 1.6f;
            for (float t = 0f; t < hold && key.Alive; t += Time.deltaTime)
            {
                // Halved, it fires in through the bars now and then.
                if (Halved && (spit -= Time.deltaTime) < 0f) { spit = 2.2f; StartCoroutine(AimedBurst(() => CentrePos + new Vector3(0f, -2.4f, -4f), 2, 0.2f, 13f)); }
                yield return null;
            }
            match.Now = null;
            if (key.Alive) { cell.Open(); yield return Wait(0.8f); yield break; }
            yield return Bare();
        }

        protected override void OnPartDestroyed(Part p)
        {
            if (cell != null && !cell.Dead) cell.Open();
            for (int i = 0; i < Blocks; i++) if (couplings[i] == p) Release(blocks[i]);
            Effects.I.Debris(PartPos(p), Link_, 10, 1.5f);
            AudioHub.I.Play(Sfx.Hit, 1f, 0.5f);
            strain = 1.6f;
        }

        /// <summary>A block goes free: its chain parts, its doors swing back, and it drifts out of the fight with its lights on.</summary>
        void Release(Block b)
        {
            if (b.Free) return;
            b.Free = true;
            Breakup.I.Wreck(b.Chain, b.Chain.position, Vector3.zero, 1f, 1.4f, 0f, 8, 0f);
            b.Left.localRotation = Quaternion.Euler(0f, 105f, 0f); b.Right.localRotation = Quaternion.Euler(0f, -105f, 0f);
            b.Light.sharedMaterial = Look.Glow(new Color(0.5f, 1f, 0.75f), 1.1f);
            Vector3 way = (b.T.position - CentrePos).normalized;
            Drifter.Loose(b.T, transform.parent, way * 3f, way * 5f + new Vector3(0f, 0f, 5f), new Vector3(7f, 11f, 14f), 5f);
            AudioHub.I.Play(Sfx.PowerUp, 0.4f, 0.6f);
        }

        /// <summary>Out of the cage, with the bars off the lamp.</summary>
        IEnumerator Bare()
        {
            sign.sharedMaterial = Look.Glow(Dark, 1f);
            lamp.Show(4.1f);
            yield return Wait(0.9f);
            Hurl(G.Player.Angle, Iron, 1.25f, 12f);
            yield return Wait(0.9f);
            yield return AimedBurst(() => CentrePos + new Vector3(0f, -2.4f, -4f), Halved ? 5 : 3, 0.17f, 15f);
            yield return Wait(0.6f);
            if (Halved) Hurl(G.Player.Angle, Iron, 1.25f, 13f);
            yield return Wait(1.2f);
            turn += Tunnel.TwoPi / Blocks * 0.5f;      // the tow swings round half a place
            yield return Wait(0.4f);
        }

        protected override void OnHalved()
        {
            foreach (Transform c in cage) foreach (MeshRenderer r in c.GetComponentsInChildren<MeshRenderer>()) r.sharedMaterial = Look.Lit(new Color(0.7f, 0.22f, 0.14f), 0.3f);
            wounds.gameObject.SetActive(true);
            Effects.I.Debris(CentrePos + new Vector3(2f, 2f, -2f), Iron, 10, 1.5f);
            AudioHub.I.Play(Sfx.BigBoom, 0.7f, 0.9f);
        }

        protected override void Pose(float dt)
        {
            strain = Mathf.MoveTowards(strain, 0f, dt * 1.2f);
            foreach (Block b in blocks)
            {
                if (b.Free) continue;
                // Each hangs back a little on its chain and swings.
                float sway = 5f * Mathf.Sin(FightTime * 1.3f + b.Angle * 3f) + 4f * strain * Mathf.Sin(FightTime * 27f + b.Angle);
                b.T.localRotation = Forge.Turn(b.Angle * Mathf.Rad2Deg - 90f + sway);
                b.Chain.localRotation = Forge.Turn(b.Angle * Mathf.Rad2Deg + sway * 0.25f);
                b.T.localPosition = Forge.Polar(b.Angle + sway * 0.25f * Mathf.Deg2Rad, R * 1.02f + 5.3f, -0.4f);
            }
            if (State == St.Dying) return;
            CoreOpen = lamp.Open(Core);
            Spin = Mathf.Lerp(Spin, turn, 1f - Mathf.Exp(-dt * 5f));
            slid = Mathf.MoveTowards(slid, CoreOpen ? 1f : 0f, dt * 5f);
            for (int s = 0; s < 2; s++)
            {
                float d = s == 0 ? -1f : 1f;
                cage[s].localPosition = new Vector3(d * 1.75f * slid, 0f, -4.1f);
                cage[s].localRotation = Quaternion.Euler(0f, d * -50f * slid, 0f);
            }
            Vector2 you = (Vector2)G.Player.Position / Tunnel.RingRadius;
            ship.localPosition = new Vector3(0f, 0.16f * Mathf.Sin(FightTime * 1.7f), 0f);
            ship.localRotation = Quaternion.Slerp(ship.localRotation, Quaternion.Euler(you.y * 6f, -you.x * 6f, -you.x * 4f), 1f - Mathf.Exp(-dt * 2f));
            Look.Fade(beam, Flame * (CoreOpen ? 0.9f : 0.22f), Color.black, 0.999f);
            if (Halved && (smoke -= dt) < 0f) { smoke = 0.12f; Vfx.I.Burn(ship.TransformPoint(new Vector3(6.2f, 2.4f, 0.4f)), 1.7f, Random.value); }
        }

        /// <summary>Its chains release. All down the line the cell doors open and lifeboats launch; behind them the lamp goes
        /// out, and the warden ship rolls over, empty, and burns.</summary>
        protected override IEnumerator Die()
        {
            sign.sharedMaterial = Look.Glow(new Color(0.2f, 1f, 0.5f), 2f);
            float next = 0.2f, launch = 0.5f;
            int k = 0, boats = 0;
            for (float t = 0f; t < 3.4f; t += Time.deltaTime)
            {
                if (t > next && k < Blocks)
                {
                    next += 0.24f;
                    Block b = blocks[k];
                    if (!b.Free)
                    {
                        for (int n = 0; n < 2; n++) Lifeboat(b.T.position + new Vector3(n - 0.5f, 0f, -1.5f), (b.T.position - CentrePos).normalized, n);
                        couplings[k].T.gameObject.SetActive(false);
                        Release(b);
                    }
                    k++;
                    AudioHub.I.Play(Sfx.Hit, 0.8f, 0.5f);
                }
                if (t > launch && boats < 10)
                {
                    // From the hulks beyond it too.
                    launch += 0.22f;
                    float a = boats * 2.4f;
                    Lifeboat(CentrePos + new Vector3(Mathf.Cos(a) * 15f, Mathf.Sin(a) * 11f, 16f + 2f * boats), new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f), boats);
                    boats++;
                }
                float e = Tunnel.EaseInOut((t - 0.8f) / 2.4f);
                Look.Fade(beam, Flame * 0.9f * (Mathf.PerlinNoise(t * 15f, 1f) > 0.5f ? 1f - e : 0f), Color.black, 0.999f);
                ship.localRotation = Quaternion.Euler(-14f * e, 0f, 38f * e);
                ship.localPosition = new Vector3(0f, -2.4f * e, 5f * e);
                Core.T.localPosition = ship.localPosition + new Vector3(0f, 0f, -3.4f);
                if (Random.value < 0.09f + 0.12f * e) { Vfx.I.Fireball(CentrePos + new Vector3(Random.Range(-4f, 4f), Random.Range(-4f, 4f), -1f), Random.Range(0.8f, 1.7f), Flame); AudioHub.I.Play(Sfx.Boom, 0.6f, Random.Range(0.6f, 1f)); }
                yield return null;
            }
            foreach (MeshRenderer r in Core.T.GetComponentsInChildren<MeshRenderer>()) r.sharedMaterial = Look.Lit(Dark);
            yield return Wait(0.3f);
            Blast(6f);
        }

        /// <summary>A small boat with its drive lit, away outward and up the lane past you, its wake running out to a point.</summary>
        void Lifeboat(Vector3 at, Vector3 outward, int seed)
        {
            Transform t = new GameObject("Lifeboat").transform;
            t.position = at;
            Vector3 vel = outward * (5f + seed % 3) + new Vector3(0f, 1.5f, -11f - seed % 4);
            t.rotation = Quaternion.LookRotation(vel);
            Forge.Weld(t, "Boat", new Color(0.6f, 0.4f, 0.2f), 0f, s => s.Tube(new[] { new Vector3(0f, 0f, -0.9f), new Vector3(0f, 0f, 0.3f), new Vector3(0f, 0f, 1.1f) }, new[] { 0.42f, 0.5f, 0.1f }, 7, 0.8f).Box(new Vector3(0f, 0.42f, -0.1f), new Vector3(0.5f, 0.24f, 0.8f)));
            Forge.Weld(t, "Boat Lights", new Color(0.4f, 1f, 0.6f), 2f, s => { for (int e = -1; e <= 1; e += 2) s.Box(new Vector3(e * 0.48f, 0f, 0.3f), new Vector3(0.1f, 0.16f, 0.4f)); });
            MeshKit.Child(t, "Wake", MeshKit.Pyramid(5, 0.3f, 4.5f), Look.Glow(new Color(0.35f, 0.75f, 1f), 1.5f), new Vector3(0f, 0f, -0.95f), new Vector3(-90f, 0f, 0f));
            Drifter.Loose(t, transform.parent, vel, outward * 3f, Vector3.zero, 4f);
        }
    }

    /// <summary>
    /// The Gaoler's cage: bars either side of the ship and a grille at its back, so there is no rolling out. It goes where its
    /// march says, in strides when it is told to, and you go with it. Opened, its back falls off and it drops away.
    /// </summary>
    public sealed class CellCage : Standing
    {
        const float Room = 0.43f, Bar = 0.055f, Back = 0.6f;
        List<Vector2> walk;
        float openedAt = -1f;
        bool inStep;
        Transform model, door;
        MeshRenderer markA, markB;

        public static CellCage Create(Transform parent, List<Vector2> walk, float shut, bool inStep, Color color)
        {
            CellCage c = New<CellCage>(parent, "Cell Cage", shut, walk[walk.Count - 1].x - shut + 0.1f, true);
            c.walk = walk; c.inStep = inStep;
            c.model = new GameObject("Cage").transform;
            c.model.SetParent(c.transform, false);
            Material iron = Look.Lit(new Color(0.5f, 0.56f, 0.62f), 0.16f), frame = Skins.Grown(Surface.Plate, new Color(0.3f, 0.34f, 0.4f), 0.4f, 0.12f);
            float half = Room + Bar;
            void Weld(Transform on, string name, Material m, System.Action<Sculpt> cut) { var s = new Sculpt(); cut(s); MeshKit.Child(on, name, s.Done("cage"), m, Vector3.zero, Vector3.zero); }
            for (int e = -1; e <= 1; e += 2)
            {
                Transform side = new GameObject("Side").transform;
                side.SetParent(c.model, false);
                side.localRotation = Quaternion.Euler(0f, 0f, e * half * Mathf.Rad2Deg);
                Weld(side, "Bars", iron, s => { for (int k = 0; k < 5; k++) s.Rod(new Vector3(0.6f, 0f, -0.42f + 0.16f * k), new Vector3(1.34f, 0f, -0.42f + 0.16f * k), 0.026f, 6); });
                Weld(side, "Frame", frame, s => { for (int k = 0; k < 3; k++) s.Box(new Vector3(0.63f + 0.34f * k, 0f, -0.1f), new Vector3(0.075f, 0.1f, 0.8f)); s.Box(new Vector3(0.97f, 0f, 0.27f), new Vector3(0.8f, 0.09f, 0.08f)); });
                MeshKit.Child(side, "Edge", MeshKit.Box(new Vector3(0.76f, 0.02f, 0.02f)), Look.Glow(color, 2f), new Vector3(0.97f, -e * 0.045f, -0.49f), Vector3.zero);
            }
            c.door = new GameObject("Grille").transform;
            c.door.SetParent(c.model, false);
            for (int k = 0; k < 3; k++) MeshKit.Child(c.door, "Hoop", MeshKit.Arc(Back - 0.028f, Back + 0.028f, -half, half * 2f, 8, 0.07f), frame, new Vector3(0f, 0f, -0.42f + 0.32f * k), Vector3.zero);
            Weld(c.door, "Rungs", iron, s => { for (int k = -3; k <= 3; k++) { float a = k * half * 0.31f; s.Rod(Forge.Polar(a, Back, -0.46f), Forge.Polar(a, Back, 0.26f), 0.022f, 6); } });
            Weld(c.door, "Lock", frame, s => s.Box(new Vector3(Back - 0.01f, 0f, -0.49f), new Vector3(0.12f, 0.17f, 0.1f)));
            MeshKit.Child(c.door, "Edge", MeshKit.Arc(Back + 0.02f, Back + 0.04f, -half, half * 2f, 8, 0.03f), Look.Glow(color, 2f), new Vector3(0f, 0f, -0.47f), Vector3.zero);
            float at = walk[0].y;
            c.markA = Mark(c.transform, at - half, 0.09f); c.markB = Mark(c.transform, at + half, 0.09f);
            c.Draw(0f);
            return c;
        }

        /// <summary>The coupling is gone: nothing of it is solid any more.</summary>
        public void Open()
        {
            if (openedAt >= 0f) return;
            openedAt = Age;
            Hold = Mathf.Max(0f, Age - WarnTime) + 0.9f;
            AudioHub.I.Play(Sfx.Hit, 1f, 0.7f);
            AudioHub.I.Play(Sfx.PowerUp, 0.5f, 0.8f);
            Effects.I.Sparks(Tunnel.Ring(AngleAt(Age)) * 0.6f, new Color(1f, 0.8f, 0.4f), 10);
        }

        float AngleAt(float at)
        {
            for (int i = 1; i < walk.Count; i++)
            {
                if (at > walk[i].x) continue;
                float k = Mathf.Clamp01((at - walk[i - 1].x) / Mathf.Max(0.001f, walk[i].x - walk[i - 1].x)), run = Mathf.Abs(walk[i].y - walk[i - 1].y);
                if (inStep && run > 0.05f)
                {
                    // A stride, and a stand.
                    float n = Mathf.Max(1f, Mathf.Round(run / 0.42f)), s = k * n, whole = Mathf.Floor(s);
                    k = (whole + Tunnel.EaseInOut((s - whole) / 0.7f)) / n;
                }
                return Mathf.Lerp(walk[i - 1].y, walk[i].y, k);
            }
            return walk[walk.Count - 1].y;
        }

        protected override bool Covers(Vector2 p, float hull, float at)
        {
            if (openedAt >= 0f) return false;
            float r = p.magnitude, off = Mathf.Abs(Tunnel.Delta(AngleAt(at), Mathf.Atan2(p.y, p.x))), wide = Mathf.Atan(hull / Mathf.Max(0.1f, r));
            if (r > Back - 0.04f - hull && r < 1.36f + hull && Mathf.Abs(off - Room - Bar) < Bar * 0.6f + wide) return true;
            return Mathf.Abs(r - Back) < 0.03f + hull && off < Room + Bar;
        }

        public override float LaneAt(float angle) => (openedAt >= 0f ? Age - openedAt : Age - LiveTo) > 0.3f ? float.NaN : AngleAt(openedAt >= 0f ? openedAt : Age + 0.08f);      // and until its bars are behind you

        protected override void Draw(float dt)
        {
            float k = Warned01, z = Left01 > 0f && openedAt < 0f ? -14f * Left01 * Left01 : 17f * (1f - k * k), gone = openedAt >= 0f ? Age - openedAt : 0f;
            float a = AngleAt(openedAt >= 0f ? openedAt : Age);
            model.localRotation = Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg);
            // Let go, it is left astern: its sides run straight back past the ship, its grille falls in toward the middle.
            model.localPosition = new Vector3(0f, 0f, z - 10f * gone - 60f * gone * gone);
            model.localScale = Vector3.one * Tunnel.ConeRadius(Mathf.Max(0f, z));
            if (gone > 0f) { door.localPosition = new Vector3(-0.9f * gone, 0f, -0.6f * gone); door.localRotation = Quaternion.Euler(0f, 160f * gone, 90f * gone); }
            markA.enabled = markB.enabled = Age < WarnTime && Blink;
        }

        protected override void OnStrike() { AudioHub.I.Play(Sfx.Hit, 1f, 0.4f); Juice.I.Shake(0.4f); }
    }

    /// <summary>
    /// Stage 15, THE BATTERY: a gun fortress built into an asteroid, unmanned, that never ceased fire. Its one colossal barrel lies
    /// broadside to load, breech open to you, while six rammers round the breech strike home one after another; the breech shuts
    /// at the fifth. On the sixth it swings its mouth to you and fires a shell that fills half the tunnel. Halved, there is a
    /// second round behind the first.
    /// </summary>
    public sealed class SiegeBattery : KitBoss
    {
        static readonly Color Steel = new Color(0.25f, 0.24f, 0.3f), Plate = new Color(0.17f, 0.15f, 0.2f), Dark = new Color(0.07f, 0.06f, 0.09f), Rock = new Color(0.19f, 0.145f, 0.22f), Brass = new Color(0.56f, 0.36f, 0.18f), Breech = new Color(1f, 0.16f, 0.06f), Rose = new Color(1f, 0.3f, 0.55f);
        const int Strikes = 6, Staves = 10;
        const float Long = 13.5f;
        readonly Transform[] rams = new Transform[Strikes], heads = new Transform[Strikes], staves = new Transform[Staves], turrets = new Transform[2], halves = new Transform[2];
        readonly MeshRenderer[] lamps = new MeshRenderer[Strikes];
        readonly float[] driven = new float[Strikes];
        Transform gun, block, tube, housing, collar, wounds;
        Timed breech;
        Quaternion lie, aimed;
        float shutAt = 1f, face, faceTo, kick, collarAt, smoke;
        int struck;

        protected override float Uptime => 0.42f;

        protected override void Build()
        {
            Body.Radius = R * 0.7f;
            Material rock = Skins.Of(Surface.Rock, Rock, 7f, 0.1f);
            // The rock in two halves, above the barrel's line and below it, with the works let into them. They are one until the end.
            for (int h = 0; h < 2; h++)
            {
                float d = h == 0 ? -1f : 1f;
                halves[h] = NewNode(h == 0 ? "Lower Rock" : "Upper Rock");
                MeshKit.Child(halves[h], "Asteroid", MeshKit.Ico(R * 1.1f, 2, 0.17f, 4 + h), rock, new Vector3(h == 0 ? 0f : -R * 0.45f, d * R * (h == 0 ? 1.2f : 1.02f), h == 0 ? 2.4f : 5.4f), Vector3.zero).transform.localScale = h == 0 ? new Vector3(1.75f, 0.85f, 1f) : new Vector3(1.2f, 0.62f, 0.8f);
                for (int i = 0; i < 6; i++) MeshKit.Child(halves[h], "Boulder", MeshKit.Ico(1.9f, 1, 0.3f, i), rock, new Vector3((i - 2.5f) * R * 0.62f, d * R * (0.9f + 0.1f * Mathf.Abs(i - 2.5f)), h == 0 ? -1.4f - 0.4f * (i % 2) : 3.4f), new Vector3(i * 31f, i * 47f, i * 60f));
            }
            Forge.Weld(halves[0], "Casemate", Plate, 0f, s =>
            {
                for (int k = 0; k < 3; k++) s.Box(new Vector3(0f, -R * (0.62f + 0.17f * k), -1f - 0.55f * k), new Vector3(R * (2f + 0.34f * k), R * 0.2f, 4.4f), Quaternion.Euler(-14f, 0f, 0f));
                for (int k = -4; k <= 4; k++) s.Box(new Vector3(k * R * 0.29f, -R * 0.78f, -2.7f - 0.1f * Mathf.Abs(k)), new Vector3(0.7f, R * 0.62f, 1f), Quaternion.Euler(-20f, 0f, 0f));
                for (int e = -1; e <= 1; e += 2) s.Box(new Vector3(e * R * 0.62f, -R * 0.3f, 1.2f), new Vector3(2f, R * 0.8f, 2.4f), Forge.Turn(e * 16f)).Box(new Vector3(e * R * 1.3f, -R * 0.52f, 0f), new Vector3(3.4f, 2.4f, 3f), Forge.Turn(e * -14f));
            });
            Forge.Weld(halves[0], "Works Lights", Rose, 1.3f, s => { for (int k = -4; k <= 4; k++) if (k % 3 != 0) s.Box(new Vector3((k + 0.5f) * R * 0.29f, -R * 0.68f, -3.15f), new Vector3(0.7f, 0.12f, 0.1f)).Box(new Vector3((k + 0.5f) * R * 0.29f, -R * 0.86f, -3.75f), new Vector3(0.4f, 0.1f, 0.1f)); });
            Forge.Weld(halves[1], "Mantlet", Plate, 0f, s =>
            {
                for (int k = 0; k < 5; k++) s.Box(new Vector3(-R * 0.95f + k * R * 0.26f, R * (0.6f + 0.05f * (k % 2)), 2.2f), new Vector3(R * 0.24f, R * 0.5f, 2f), Quaternion.Euler(18f, 0f, 8f - 4f * k));
                for (int k = 0; k < 3; k++) s.Rod(new Vector3(-R * (0.5f + 0.24f * k), R * 0.8f, 2.6f), new Vector3(-R * (0.55f + 0.27f * k), R * (1.7f - 0.2f * k), 3f), 0.18f, 5, 0f);
            });
            wounds = Forge.Weld(halves[0], "Wounds", Look.Danger, 1.8f, s => { for (int k = 0; k < 12; k++) s.Box(new Vector3((k - 5.5f) * R * 0.2f, -R * (0.7f + 0.09f * Mathf.Sin(k * 4f)), -3.3f), new Vector3(1.1f, 0.1f, 0.12f), Forge.Turn(k * 67f)); });
            wounds.gameObject.SetActive(false);
            // Two small turrets that see to anything near.
            for (int s = 0; s < 2; s++)
            {
                turrets[s] = new GameObject("Turret").transform;
                turrets[s].SetParent(halves[0], false);
                turrets[s].localPosition = new Vector3((s == 0 ? -1f : 1f) * R * 1.32f, -R * 0.26f, -1f);
                Forge.Weld(turrets[s], "Turret", Steel, 0f, c => { c.Lump(Vector3.zero, new Vector3(1.4f, 1f, 1.4f), Quaternion.identity, 0.03f, 10, 6); for (int e = -1; e <= 1; e += 2) c.Rod(new Vector3(e * 0.45f, 0.15f, -0.6f), new Vector3(e * 0.45f, 0.15f, -3f), 0.2f, 7); });
            }

            // The gun points along its own -z, so facing you is no turn at all. Its barrel is ten staves round a bore.
            gun = NewNode("Gun");
            tube = new GameObject("Tube").transform;
            tube.SetParent(gun, false);
            float bore = R * 0.25f;
            for (int i = 0; i < Staves; i++)
            {
                float a = i * Tunnel.TwoPi / Staves, w = bore * 0.7f;
                staves[i] = new GameObject("Stave").transform;
                staves[i].SetParent(tube, false);
                staves[i].localPosition = Forge.Polar(a, bore, -1.6f);
                staves[i].localRotation = Forge.Turn(a * Mathf.Rad2Deg);
                Forge.Weld(staves[i], "Stave", i % 2 == 0 ? Steel : Steel * 0.8f, 0f, s => s.Box(new Vector3(0.2f, 0f, -Long * 0.25f), new Vector3(0.95f, w, Long * 0.5f)).Box(new Vector3(0f, 0f, -Long * 0.75f), new Vector3(0.6f, w * 0.96f, Long * 0.5f)));
                Forge.Weld(staves[i], "Hoops", Brass * 0.7f, 0f, s => { for (int k = 0; k < 4; k++) s.Box(new Vector3(0.42f - 0.09f * k, 0f, -1f - k * Long * 0.24f), new Vector3(0.75f, w * 1.16f, 0.8f)); s.Box(new Vector3(0.25f, 0f, -Long + 0.6f), new Vector3(1.25f, w * 1.24f, 1.5f)); });
            }
            MeshKit.Child(tube, "Bore", MeshKit.Prism(16, bore * 0.95f, 0.2f), Look.Lit(new Color(0.02f, 0.015f, 0.02f)), new Vector3(0f, 0f, -Long * 0.62f), Vector3.zero);
            Forge.Weld(gun, "Trunnions", Plate, 0f, s =>
            {
                s.Rod(new Vector3(-R * 0.6f, 0f, 0.4f), new Vector3(R * 0.6f, 0f, 0.4f), 1.15f, 10);
                s.Lump(new Vector3(0f, 0f, 0.4f), Vector3.one * R * 0.38f, Quaternion.identity, 0.03f, 12, 8);
                for (int k = 0; k < 6; k++) { float a = k * Tunnel.TwoPi / 6f; s.Rod(Forge.Polar(a, bore * 1.7f, 0.6f), Forge.Polar(a, bore * 1.5f, -4.5f), 0.26f, 6); }
            });

            // The breech: a housing as wide as a house, a block that swings aside, and round it six rammers in their cylinders.
            housing = NewNode("Housing");
            housing.localPosition = new Vector3(0f, 0f, -2.7f);
            Heart("Breech", 100, Breech, R * 0.22f, -2.8f);
            Lamp(Core.T, MeshKit.Arc(R * 0.24f, R * 0.265f, 0f, Tunnel.TwoPi, 24, 0.2f), new Vector3(0f, 0f, 0.1f));
            Forge.Weld(housing, "Breech Ring", Steel, 0f, s =>
            {
                for (int k = 0; k < 16; k++) { float a = k * Tunnel.TwoPi / 16f; s.Box(Forge.Polar(a, R * 0.325f, 0.2f), new Vector3(R * 0.11f, R * 0.14f, 1.5f), Forge.Turn(a * Mathf.Rad2Deg)); if (k % 2 == 0) s.Box(Forge.Polar(a, R * 0.32f, -0.55f), new Vector3(0.4f, 0.4f, 0.3f), Forge.Turn(a * Mathf.Rad2Deg)); }
            });
            Forge.Weld(housing, "Chamber", Dark, 0f, s => s.Rod(new Vector3(0f, 0f, 0.6f), new Vector3(0f, 0f, 1f), R * 0.29f, 14));
            block = new GameObject("Block").transform;
            block.SetParent(housing, false);
            Forge.Weld(block, "Block", Steel, 0f, s =>
            {
                s.Rod(new Vector3(0f, 0f, -0.35f), new Vector3(0f, 0f, 0.35f), R * 0.275f, 12);
                for (int k = 0; k < 4; k++) s.Box(new Vector3(0f, 0f, -0.45f), new Vector3(R * 0.5f, 0.42f, 0.4f), Forge.Turn(k * 45f));
                s.Rod(new Vector3(0f, 0f, -0.9f), new Vector3(0f, 0f, -0.4f), R * 0.09f, 8);
            });
            collar = new GameObject("Collar").transform;
            collar.SetParent(housing, false);
            Forge.Weld(collar, "Collar", Brass, 0f, s => { for (int k = 0; k < 18; k++) { float a = k * Tunnel.TwoPi / 18f; s.Box(Forge.Polar(a, R * 0.42f, 0.5f), new Vector3(0.55f, R * 0.115f, 0.8f), Forge.Turn(a * Mathf.Rad2Deg)); } });
            for (int i = 0; i < Strikes; i++)
            {
                float a = Mathf.PI * 0.5f - i * Tunnel.TwoPi / Strikes;
                rams[i] = new GameObject("Rammer").transform;
                rams[i].SetParent(housing, false);
                rams[i].localRotation = Forge.Turn(a * Mathf.Rad2Deg);
                Forge.Weld(rams[i], "Cylinder", Plate, 0f, s =>
                {
                    s.Rod(new Vector3(R * 0.62f, 0f, 0.5f), new Vector3(R * 1f, 0f, 0.5f), 0.98f, 10);
                    for (int k = 0; k < 3; k++) s.Rod(new Vector3(R * (0.64f + 0.15f * k), 0f, 0.5f), new Vector3(R * (0.67f + 0.15f * k), 0f, 0.5f), 1.16f, 10);
                    for (int e = -1; e <= 1; e += 2) s.Rod(new Vector3(R * 0.45f, e * 0.8f, 0.7f), new Vector3(R * 0.95f, e * 1.1f, 0.7f), 0.14f, 5);
                });
                heads[i] = new GameObject("Head").transform;
                heads[i].SetParent(rams[i], false);
                Forge.Weld(heads[i], "Head", Steel, 0f, s => s.Rod(new Vector3(R * 0.48f, 0f, 0.4f), new Vector3(R * 0.66f, 0f, 0.4f), 0.42f, 7).Box(new Vector3(R * 0.485f, 0f, 0.4f), new Vector3(0.5f, 1.3f, 1f)));
                lamps[i] = MeshKit.Child(rams[i], "Lamp", MeshKit.Box(new Vector3(R * 0.22f, 0.5f, 0.2f)), Look.Lit(Dark), new Vector3(R * 0.82f, 0f, -0.68f), Vector3.zero).GetComponent<MeshRenderer>();
            }
            // Broadside, mouth up and to the right.
            lie = aimed = Quaternion.LookRotation(-new Vector3(0.9f, 0.45f, 0.1f).normalized, Vector3.up);
            gun.localRotation = lie;
            Guard(breech = new Timed(3f), Core);
        }

        float Beat => Halved ? 0.6f : 0.74f;

        protected override IEnumerator Round()
        {
            faceTo = 0f;
            for (int i = 0; i < Strikes; i++) lamps[i].sharedMaterial = Look.Lit(Dark);
            struck = 0;
            yield return Wait(0.35f);
            for (int i = 0; i < Strikes; i++)
            {
                Hit(i);
                // Open from the first strike to the fifth.
                if (i == 0) breech.Show(Beat * 4f + 0.12f);
                if (i == 1 || i == 3) { Transform t = turrets[i / 2]; StartCoroutine(AimedBurst(() => t.position + new Vector3(0f, 0f, -3f), Halved ? 4 : 3, 0.13f, 15f)); }
                if (Halved && i == 2) G.AddHazard(Flak.Salvo(G.HazardRoot, 13f, new[] { G.Player.Angle }, 0.36f).From(20f));
                if (i < Strikes - 1) yield return Wait(Beat);
            }
            yield return Fire(1.4f);
            if (!Halved) { yield return Wait(0.75f); yield break; }
            // A second round behind the first.
            yield return Wait(0.35f);
            AudioHub.I.Play(Sfx.Hit, 1f, 0.45f);
            foreach (MeshRenderer l in lamps) l.sharedMaterial = Look.Glow(Breech, 2.2f);
            yield return Fire(1.4f);
            yield return Wait(0.6f);
        }

        void Hit(int i)
        {
            struck = i + 1;
            driven[i] = 1f;
            collarAt -= 60f;
            lamps[i].sharedMaterial = Look.Glow(i == Strikes - 1 ? Breech : Rose, 2.2f);
            AudioHub.I.Play(Sfx.Hit, 1f, 0.36f + 0.035f * i);
            AudioHub.I.Play(Sfx.Boom, 0.5f, 0.45f);
            Effects.I.Sparks(rams[i].TransformPoint(new Vector3(R * 0.46f, 0f, -0.4f)), new Color(1f, 0.7f, 0.35f), 8);
            Juice.I.Shake(0.16f);
            kick = 0.25f;
        }

        /// <summary>It swings its mouth to where you are, and fires.</summary>
        IEnumerator Fire(float warn)
        {
            float to = G.Player.Angle;
            var mouth = new Vector3(Mathf.Cos(to) * R * 0.75f, Mathf.Sin(to) * R * 0.75f, -Z);
            aimed = Quaternion.LookRotation(-mouth.normalized, Vector3.up);
            faceTo = 1f;
            const float swing = 0.42f;
            G.AddHazard(HalfShell.Create(G.HazardRoot, to, 7f, warn - swing, swing));
            yield return Wait(swing);
            AudioHub.I.Play(Sfx.BigBoom, 1f, 0.42f);
            Vector3 lip = gun.position + mouth.normalized * (Long - 1f);
            Vfx.I.Fireball(lip, 2.4f, new Color(1f, 0.55f, 0.25f));
            Juice.I.Flash(new Color(1f, 0.6f, 0.35f), 0.22f);
            Juice.I.Shake(0.6f);
            kick = 2.4f;
            yield return Wait(warn - swing + 0.25f);
        }

        protected override void OnHalved()
        {
            wounds.gameObject.SetActive(true);
            Effects.I.Debris(CentrePos + new Vector3(0f, -R * 0.7f, -3f), Rock, 12, 1.8f);
            AudioHub.I.Play(Sfx.BigBoom, 0.7f, 0.8f);
        }

        /// <summary>One of its turrets goes, and the works behind it light up from inside.</summary>
        protected override IEnumerator HalfTime()
        {
            for (int i = 0; i < 3; i++)
            {
                Warn();
                kick = 0.5f;
                Vfx.I.Fireball(CentrePos + new Vector3((i - 1) * R * 0.8f, -R * 0.75f, -3.4f), 1.5f, Breech);
                AudioHub.I.Play(Sfx.Boom, 0.7f, 0.7f);
                yield return Wait(0.32f);
            }
        }

        protected override void Pose(float dt)
        {
            collar.localRotation = Quaternion.RotateTowards(collar.localRotation, Forge.Turn(collarAt), dt * 300f);
            for (int i = 0; i < Strikes; i++)
            {
                driven[i] = Mathf.MoveTowards(driven[i], 0f, dt * 2.6f);
                // Drawn back until its turn, then home, with a little spring.
                float back = i < struck ? -0.35f * driven[i] * Mathf.Cos(driven[i] * 9f) : i == struck ? 0.9f : 0.55f;
                Vector3 at = heads[i].localPosition;
                at.x = i < struck && driven[i] > 0.85f ? -0.4f : Mathf.Lerp(at.x, back, 1f - Mathf.Exp(-dt * 14f));
                heads[i].localPosition = at;
            }
            foreach (Transform t in turrets) t.rotation = Quaternion.Slerp(t.rotation, Quaternion.LookRotation(t.position - G.Player.Position, Vector3.up), 1f - Mathf.Exp(-dt * 4f));
            if (Halved && (smoke -= dt) < 0f) { smoke = 0.1f; Vfx.I.Burn(CentrePos + new Vector3(Random.Range(-R, R), -R * 0.72f, -3.3f), 1.5f, Random.value); }
            if (State == St.Dying) return;
            CoreOpen = breech.Open(Core);
            shutAt = Mathf.MoveTowards(shutAt, CoreOpen ? 0f : 1f, dt * 6f);
            face = Mathf.MoveTowards(face, faceTo, dt * (faceTo > face ? 2.6f : 1.6f));
            kick = Mathf.MoveTowards(kick, 0f, dt * 3.4f);
            float e = Tunnel.EaseInOut(face);
            gun.localRotation = Quaternion.Slerp(lie, aimed, e);
            tube.localPosition = new Vector3(0f, 0f, kick);
            // The housing faces you while the gun lies broadside; when the mouth comes round, it goes behind.
            housing.localPosition = new Vector3(0f, 0f, Mathf.Lerp(-2.7f, 2.2f, e));
            Core.T.localPosition = new Vector3(0f, 0f, Mathf.Lerp(-2.8f, 2.2f, e));
            block.localPosition = new Vector3(R * 0.34f * (1f - shutAt), R * 0.5f * (1f - shutAt), -0.75f - 0.6f * (1f - shutAt));
            block.localRotation = Quaternion.Euler(0f, 0f, -140f * (1f - shutAt));
        }

        /// <summary>A round goes off in the open breech. The barrel splits from end to end, and the rock along the line of it.</summary>
        protected override IEnumerator Die()
        {
            block.localPosition = new Vector3(R * 0.34f, R * 0.5f, -1.35f);
            struck = 0;
            for (int i = 0; i < Strikes; i++) { Hit(i); lamps[i].sharedMaterial = Look.Glow(Breech, 2.4f); Core.T.localScale = Vector3.one * (1f + 0.09f * i); yield return Wait(0.2f); }
            yield return Wait(0.25f);
            Vfx.I.Fireball(CentrePos + new Vector3(0f, 0f, -3.4f), 3.6f, Breech);
            Breakup.I.Wreck(housing, CentrePos, new Vector3(0f, 0f, -3f), 2f, 1.8f, 0.5f, 60);
            housing.gameObject.SetActive(false);
            Core.T.gameObject.SetActive(false);
            AudioHub.I.Play(Sfx.BigBoom, 1f, 0.5f);
            Juice.I.Shake(1f);
            Juice.I.Flash(new Color(1f, 0.6f, 0.35f), 0.5f);
            Juice.I.HitStop(0.12f);
            // Upper staves go with the upper rock, lower with the lower.
            Vector3 along = gun.localRotation * Vector3.back, up = Vector3.Cross(Vector3.forward, along).normalized;
            if (up.y < 0f) up = -up;
            foreach (Transform s in staves) s.SetParent(halves[Vector3.Dot(s.position - tube.position, up) > 0f ? 1 : 0], true);
            float fire = 0f;
            for (float t = 0f; t < 2.6f; t += Time.deltaTime)
            {
                float e = Tunnel.EaseInOut(t / 2.4f);
                for (int h = 0; h < 2; h++)
                {
                    float d = h == 0 ? -1f : 1f;
                    halves[h].localPosition = up * d * (R * 0.62f * e + 0.12f * Mathf.Sin(t * 50f) * (1f - e));
                    halves[h].localRotation = Forge.Turn(d * 15f * e);
                }
                if ((fire -= Time.deltaTime) < 0f)
                {
                    // It runs up the seam from the breech to the mouth.
                    fire = 0.05f;
                    Vector3 at = CentrePos + along * Random.Range(-R * 1.1f, Mathf.Lerp(2f, Long, t / 1.1f)) + new Vector3(0f, 0f, -0.5f);
                    if (Random.value < 0.4f) Vfx.I.Fireball(at, Random.Range(0.9f, 2f), Breech); else Vfx.I.Burn(at, 3f, 0.2f);
                    if (Random.value < 0.25f) { AudioHub.I.Play(Sfx.Boom, 0.6f, Random.Range(0.5f, 0.9f)); Juice.I.Shake(0.2f); }
                }
                yield return null;
            }
            Blast(6f);
        }
    }
}
