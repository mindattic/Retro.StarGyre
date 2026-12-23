using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace StarGyre
{
    // The bosses of stages 36, 37, 39 and 40, the second half of act 4 (RSG-T131), built on the kit.

    /// <summary>
    /// Stage 36: a steel tuning fork as tall as a tower. It hums, and the whole ring shakes but for four still places; with
    /// each note they shift, and the bead in the crook of the fork flares. Halved, its notes slide while they sound.
    /// </summary>
    public sealed class Tuner : KitBoss
    {
        static readonly Color Steel = new Color(0.8f, 0.86f, 0.98f), Dark = new Color(0.46f, 0.42f, 0.6f), Ice = new Color(0.3f, 0.85f, 1f), Bead = new Color(1f, 0.1f, 0.06f), Gold = new Color(1f, 0.68f, 0.12f);
        const int Segments = 12;
        readonly Transform[] prongs = new Transform[2];
        readonly List<Transform> dust = new List<Transform>();
        readonly List<MeshRenderer> veins = new List<MeshRenderer>();
        Timed bead;
        Transform halo;
        float ring, turn, turnTo;       // how hard the prongs are shaking; which way the fork leans

        protected override float Uptime => 0.46f;

        protected override void Build()
        {
            Body.Radius = R * 0.6f;
            for (int i = 0; i < 6; i++) Slab(Hull, new Vector3(1.5f - 0.12f * (i % 2), R * 0.2f, 1.5f), new Vector3(0f, -R * (0.62f + 0.18f * i), 0f), i % 2 == 0 ? Steel : Dark);
            Ball(Hull, R * 0.17f, new Vector3(0f, -R * 1.7f, 0f), Steel);
            Band(Hull, R * 0.34f, R * 0.56f, 1.7f, Steel, 0f, 0f, Mathf.PI, Mathf.PI);        // the crook
            Band(Hull, R * 0.3f, R * 0.34f, 1.9f, Ice, 0.9f, 0f, Mathf.PI, Mathf.PI);
            for (int s = 0; s < 2; s++)
            {
                prongs[s] = new GameObject("Prong").transform;
                prongs[s].SetParent(Hull, false);
                prongs[s].localPosition = new Vector3(R * 0.45f * (s == 0 ? -1f : 1f), 0f, 0f);
                for (int i = 0; i < Segments; i++)
                {
                    float y = R * (0.06f + 0.125f * i);
                    dust.Add(Slab(prongs[s], new Vector3(R * 0.22f, R * 0.122f, 1.7f - 0.05f * i), new Vector3(0f, y, 0f), i % 4 == 3 ? Dark : Steel));
                    Transform v = Slab(prongs[s], new Vector3(0.14f, R * 0.09f, 0.1f), new Vector3(0f, y, -0.9f), Ice, 0f, 1.1f);
                    veins.Add(v.GetComponent<MeshRenderer>());
                    dust.Add(v);
                }
            }
            Heart("Bead", 100, Bead, R * 0.17f, -1.5f);
            halo = MeshKit.Child(Hull, "Flare", Look.HaloCard, Look.Halo(Bead, 1.1f), new Vector3(0f, 0f, -1.1f), Vector3.zero, 1f).transform;     // on the hull: a hit would flash it with the bead
            Guard(bead = new Timed(1.4f), Core);
        }

        protected override IEnumerator Round()
        {
            int notes = Halved ? 5 : 4;
            float way = Random.value < 0.5f ? 1f : -1f;
            for (int i = 0; i < notes; i++)
            {
                // Each note puts the worst of the shaking where you are; the nearest still place is an eighth of a turn off.
                float still = G.Player.Angle + Mathf.PI * 0.25f, warn = Halved ? 1f : 1.2f, hold = Halved ? 1.25f : 0.9f;
                turnTo = way * (i % 2 == 0 ? 0.34f : -0.34f);
                bead.Show(1.35f);
                AudioHub.I.Play(Sfx.Ping, 0.9f, 0.5f + 0.13f * ((i * 3) % 5));
                yield return Until(Put(Hum.Create(G.HazardRoot, still, warn, hold, Halved ? way * 0.7f : 0f, Ice)), warn + hold + 0.12f, warn);
                way = -way;
            }
            turnTo = 0f;
            // Struck: the clang goes out as a crown with two ways through, and splinters after it.
            Warn();
            ring = 1f;
            Wave(Ice, 0.8f, 0.8f, 0.5f, G.Player.Angle + 0.9f, G.Player.Angle + 0.9f + Mathf.PI);
            bead.Show(2.2f);
            yield return Wait(1.3f);
            yield return AimedBurst(() => CentrePos + new Vector3(0f, R * 0.9f, -1f), Halved ? 5 : 3, 0.16f, 15f);
            yield return Wait(0.9f);
        }

        Hazard Put(Hazard h) { G.AddHazard(h); return h; }

        /// <summary>Wait out a note, the prongs shaking from the moment it sounds.</summary>
        IEnumerator Until(Hazard note, float seconds, float warn)
        {
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                ring = Mathf.MoveTowards(ring, t < warn ? 0.25f : 1f, Time.deltaTime * 6f);
                yield return null;
            }
        }

        protected override void OnLit(Part p, bool open) { if (open) AudioHub.I.Play(Sfx.PowerUp, 0.4f, 1.5f); }
        protected override void OnHalved() { foreach (MeshRenderer v in veins) if (v != null) v.sharedMaterial = Look.Glow(Bead, 1.5f); }

        protected override IEnumerator HalfTime()
        {
            Warn();
            for (float t = 0f; t < 1.1f; t += Time.deltaTime) { ring = 1.6f; Juice.I.Shake(0.03f); yield return null; }
        }

        protected override void Pose(float dt)
        {
            if (State != St.Dying)
            {
                CoreOpen = bead.Open(Core);
                ring = Mathf.MoveTowards(ring, 0.12f, dt * 0.9f);
                turn = Mathf.Lerp(turn, turnTo, 1f - Mathf.Exp(-dt * 6f));
                Spin = turn;
            }
            for (int s = 0; s < 2; s++) prongs[s].localRotation = Quaternion.Euler(0f, 0f, (s == 0 ? 1f : -1f) * 5f * ring * Mathf.Sin(Time.time * 55f));
            float size = R * (CoreOpen ? 1.5f + 0.25f * Mathf.Sin(Time.time * 20f) : 0.4f);
            halo.localScale = Vector3.Lerp(halo.localScale, Vector3.one * size, 1f - Mathf.Exp(-dt * 12f));
        }

        /// <summary>It finds its note: stands upright, turns gold, holds it, and shakes itself to dust from the tips down.</summary>
        protected override IEnumerator Die()
        {
            float lean = Spin;
            MeshRenderer lamp = Core.T.GetComponentInChildren<MeshRenderer>();
            for (int i = 0; i < 5; i++) { AudioHub.I.Play(Sfx.Ping, 0.8f, 0.7f + 0.1f * ((i * 2) % 5)); ring = 0.5f; yield return Wait(0.2f); }
            foreach (MeshRenderer v in veins) v.sharedMaterial = Look.Glow(Gold, 1.7f);
            lamp.sharedMaterial = Look.Glow(Gold, 2.4f);
            halo.GetComponent<MeshRenderer>().sharedMaterial = Look.Halo(Gold, 1.2f);
            AudioHub.I.Play(Sfx.ExtraLife, 0.9f, 0.6f);
            for (float t = 0f; t < 1.3f; t += Time.deltaTime)
            {
                Spin = Mathf.Lerp(lean, 0f, Tunnel.EaseInOut(t));
                ring = 0.4f + t * 0.8f;
                yield return null;
            }
            for (int i = Segments - 1; i >= 0; i--)
            {
                for (int s = 0; s < 2; s++)
                {
                    int k = (s * Segments + i) * 2;
                    Effects.I.Sparkle(dust[k].position, i % 2 == 0 ? Gold : Color.white, 9, 1.3f);
                    dust[k].gameObject.SetActive(false);
                    dust[k + 1].gameObject.SetActive(false);
                }
                AudioHub.I.Play(Sfx.Flick, 0.5f, 1.8f - 0.06f * i);
                yield return Wait(0.1f);
            }
            foreach (MeshRenderer r in Hull.GetComponentsInChildren<MeshRenderer>())
            {
                Effects.I.Sparkle(r.transform.position, Gold, 6, 1.2f);
                r.enabled = false;
            }
            yield return Wait(0.5f);
            Effects.I.Sparkle(CentrePos, Gold, 40, 2f);
            Core.T.gameObject.SetActive(false);
            halo.gameObject.SetActive(false);
            AudioHub.I.Play(Sfx.Ping, 1f, 0.7f);
            yield return Wait(0.6f);
        }
    }

    /// <summary>
    /// The Tuner's note on the ring: a standing wave. It shakes hardest half way between its four still places and not at all
    /// in them; what shakes is solid. With a slide, the still places move while it sounds.
    /// </summary>
    public sealed class Hum : Standing
    {
        const int Bars = 88;
        const float Calm = 0.6f, Quarter = Mathf.PI * 0.5f;     // still enough to fly in below this
        readonly Transform[] bars = new Transform[Bars];
        readonly MeshRenderer[] skins = new MeshRenderer[Bars];
        float at, slide;
        bool loud;
        Color color;

        public static Hum Create(Transform parent, float still, float warn, float hold, float slide, Color color)
        {
            Hum h = New<Hum>(parent, "Hum", warn, hold, true);
            h.at = still; h.slide = slide; h.color = color;
            for (int i = 0; i < Bars; i++)
            {
                h.bars[i] = MeshKit.Child(h.transform, "Tremor", MeshKit.Octa(1f, 0.13f, 0.3f), Look.Glow(color, 1.3f), Vector3.zero, new Vector3(0f, 0f, i * 360f / Bars)).transform;
                h.skins[i] = h.bars[i].GetComponent<MeshRenderer>();
            }
            h.Draw(0f);
            return h;
        }

        float Still(float t) => at + slide * Mathf.Max(0f, t - WarnTime);
        float Shake(float angle, float t) => Mathf.Abs(Mathf.Sin(2f * (angle - Still(t))));

        protected override bool Covers(Vector2 p, float hull, float t)
        {
            float a = Mathf.Atan2(p.y, p.x);
            return p.magnitude > 0.72f && (Shake(a - hull * 0.5f, t) > Calm || Shake(a + hull * 0.5f, t) > Calm);
        }

        public override float LaneAt(float angle) => Age >= LiveTo ? float.NaN : Still(Age + 0.1f) + Mathf.Round(Tunnel.Delta(Still(Age + 0.1f), angle) / Quarter) * Quarter;

        protected override void Draw(float dt)
        {
            if (Live && !loud) { loud = true; foreach (MeshRenderer m in skins) m.sharedMaterial = Look.Glow(new Color(1f, 0.16f, 0.1f), 2.4f); }
            float grown = Live ? 1f : Age < WarnTime ? 0.18f + 0.3f * Warned01 : 1f - Left01;
            for (int i = 0; i < Bars; i++)
            {
                float a = i * Tunnel.TwoPi / Bars, k = Mathf.Clamp01((Shake(a, Age) - Calm + 0.12f) / (1.12f - Calm));
                bool on = k > 0.02f && grown > 0.02f;
                skins[i].enabled = on;
                if (!on) continue;
                float jump = Mathf.Sin(Age * 70f + (i % 2) * Mathf.PI) * k * grown;
                bars[i].localPosition = Tunnel.Ring(a) * (1f + 0.07f * jump);
                bars[i].localScale = new Vector3(0.25f + 2.1f * k * grown, 0.7f + 0.5f * grown, 1f);
            }
        }

        protected override void OnStrike() { AudioHub.I.Play(Sfx.BigBoom, 0.45f, 0.5f); Juice.I.Shake(0.4f); }
    }

    /// <summary>
    /// Stage 37: a silver spider round a bobbin of blue light, hung on one thread. It ties a web across the tunnel, knot by
    /// knot, stitching at you with its needles; shoot a knot and that corner comes loose. Then it draws what is left tight,
    /// through the ring, and hangs from its thread to rest.
    /// </summary>
    public sealed class Lacemaker : KitBoss
    {
        static readonly Color Silver = new Color(0.88f, 0.94f, 1f), Dark = new Color(0.4f, 0.47f, 0.6f), Blue = new Color(0.12f, 0.55f, 1f), Gold = new Color(1f, 0.6f, 0.1f);
        const float Down = -Mathf.PI * 0.5f;
        readonly Transform[] thighs = new Transform[8], shins = new Transform[8];
        Transform spider, thread, spool;
        MeshRenderer threadR;
        Timed resting;
        float busy, sway;
        LaceWeb web;

        protected override float Uptime => 0.24f;
        protected override bool HullTurns => false;

        protected override void Build()
        {
            Body.Radius = R * 0.48f;
            spider = new GameObject("Spider").transform;
            spider.SetParent(Hull, false);
            spider.localScale = Vector3.one * 1.22f;
            for (int s = -1; s <= 1; s += 2)
            {
                Slab(spider, new Vector3(R * 0.62f, 0.4f, 2.2f), new Vector3(0f, R * 0.4f * s, 0f), Silver);
                Slab(spider, new Vector3(R * 0.4f, 0.3f, 1.6f), new Vector3(0f, R * 0.46f * s, 0f), Dark);
            }
            spool = new GameObject("Winding").transform;
            spool.SetParent(spider, false);
            for (int i = 0; i < 9; i++)
            {
                float y = (i - 4) * R * 0.085f, w = R * (0.46f - 0.012f * (i - 4) * (i - 4));
                Slab(spool, new Vector3(w, R * 0.075f, 1.5f), new Vector3(0f, y, 0f), i % 2 == 0 ? Blue : new Color(0.3f, 0.75f, 1f), i % 2 == 0 ? 3f : -3f, i % 2 == 0 ? 0.9f : 1.4f);
            }
            // The head, eyes and all, below the bobbin.
            MeshKit.Child(spider, "Head", MeshKit.Octa(R * 0.2f, R * 0.17f, 0.9f), Look.Lit(Silver, 0.05f), new Vector3(0f, -R * 0.58f, -0.5f), Vector3.zero);
            for (int i = 0; i < 6; i++) Ball(spider, 0.13f, new Vector3((i % 3 - 1) * 0.42f, -R * 0.55f - (i / 3) * 0.32f, -1.25f), new Color(0.6f, 0.95f, 1f), 1.8f);
            for (int i = 0; i < 8; i++)
            {
                thighs[i] = new GameObject("Leg").transform;
                thighs[i].SetParent(spider, false);
                float side = i < 4 ? 1f : -1f;
                thighs[i].localPosition = new Vector3(side * R * 0.2f, R * (0.27f - 0.18f * (i % 4)), 0.2f);
                Slab(thighs[i], new Vector3(R * 0.62f, 0.42f, 0.42f), new Vector3(R * 0.31f, 0f, 0f), Silver);
                shins[i] = new GameObject("Shin").transform;
                shins[i].SetParent(thighs[i], false);
                shins[i].localPosition = new Vector3(R * 0.62f, 0f, 0f);
                Ball(shins[i], 0.27f, Vector3.zero, Dark);
                MeshKit.Child(shins[i], "Needle", MeshKit.Pyramid(4, 0.33f, R * 1.05f), Look.Lit(new Color(0.9f, 0.95f, 1f), 0.25f), Vector3.zero, new Vector3(0f, 0f, -90f));
            }
            threadR = MeshKit.Child(Hull, "Thread", MeshKit.Box(new Vector3(0.1f, 1f, 0.1f)), Look.Glow(Blue, 1.2f), Vector3.zero, Vector3.zero).GetComponent<MeshRenderer>();
            thread = threadR.transform;
            Heart("Bobbin", 100, Gold, R * 0.17f, -1.7f);
            Guard(resting = new Timed(3.6f), Core);
        }

        protected override IEnumerator Round()
        {
            int knots = Halved ? 7 : 6, skip = Halved ? 3 : 2;
            float every = Halved ? 0.5f : 0.62f, first = G.Player.Angle;
            web = LaceWeb.Create(G.HazardRoot, knots, first, Halved ? 0.3f : 0f, every, 1.5f, Blue);
            G.AddHazard(web);
            // From corner to corner, tying each one off; every other knot it stitches at you as well.
            int k = 0;
            for (int i = 0; i < knots; i++)
            {
                busy = 1f;
                StartCoroutine(Glide(every * 0.9f, first + k * Tunnel.TwoPi / knots, 0.4f, Z));
                if (i % 2 == 0) G.AddHazard(Stitch.Create(G.HazardRoot, G.Player.Angle, 1f, 0.4f));
                yield return Wait(every);
                k = (k + skip) % knots;
                if (knots == 6 && i == 2) k = 1;        // two triangles: the second starts a corner on
            }
            yield return Glide(0.7f, Down, 0.02f, Z);
            yield return Until(web);
            web = null;
            // Tied off. It lets itself down on the thread and hangs there.
            yield return Glide(0.6f, Down, 0.55f, Z - 1f);
            resting.Show(3.9f);
            float from = FightTime;
            for (float t = 0f; t < 3.9f; t += Time.deltaTime)
            {
                float swung = 0.75f * Mathf.Sin((FightTime - from) * (Halved ? 2.1f : 1.6f)) * Mathf.Clamp01(t * 2f) * Mathf.Clamp01((3.9f - t) * 2f);
                BodyAngle = Down + swung;
                if (Mathf.FloorToInt(t / 1.15f) != Mathf.FloorToInt((t - Time.deltaTime) / 1.15f) && t > 0.5f)
                    StartCoroutine(AimedBurst(() => CentrePos + Vector3.back, Halved ? 4 : 3, 0.13f, 14f));
                yield return null;
            }
            yield return Home(0.6f);
        }

        protected override void OnLit(Part p, bool open)
        {
            threadR.sharedMaterial = Look.Glow(open ? Gold : Blue, open ? 2.4f : 1.2f);
            if (open) AudioHub.I.Play(Sfx.PowerUp, 0.5f, 0.8f);
        }

        protected override void OnHalved()
        {
            foreach (MeshRenderer r in spool.GetComponentsInChildren<MeshRenderer>()) r.sharedMaterial = Look.Glow(new Color(0.6f, 0.08f, 0.85f), 1f);
        }

        protected override void Pose(float dt)
        {
            if (State == St.Dying) { sway += dt * 2f; PoseLegs(); return; }
            CoreOpen = resting.Open(Core);
            busy = Mathf.MoveTowards(busy, 0f, dt * 1.2f);
            sway += dt * (1.2f + 9f * busy);
            spool.localScale = new Vector3(1f + 0.03f * Mathf.Sin(FightTime * 9f), 1f, 1f);
            spider.localRotation = Quaternion.Euler(0f, 0f, (CoreOpen ? 12f : 5f) * Mathf.Sin(sway * 0.6f));
            PoseLegs();
            Hang(CentrePos + new Vector3(0f, R * 0.45f, 0f), 16f);
        }

        void Hang(Vector3 from, float top)
        {
            // The thread runs up to a place above the middle of the tunnel, so it leans as the spider swings.
            Vector3 to = new Vector3(0f, top, from.z), way = to - from;
            thread.position = (from + to) * 0.5f;
            thread.rotation = Quaternion.LookRotation(Vector3.forward, way);
            thread.localScale = new Vector3(1f, way.magnitude, 1f);
        }

        void PoseLegs()
        {
            for (int i = 0; i < 8; i++)
            {
                float side = i < 4 ? 1f : -1f, fan = 58f - 38f * (i % 4), lift = 11f * Mathf.Sin(sway + i * 1.7f);
                thighs[i].localRotation = Quaternion.Euler(0f, side > 0f ? 0f : 180f, fan + 22f + lift);
                shins[i].localRotation = Quaternion.Euler(0f, 0f, -72f - 0.8f * lift + 6f * (i % 4));
            }
        }

        /// <summary>It drops the length of its thread, is caught, hangs a moment; the thread parts, and the whole web comes down after it.</summary>
        protected override IEnumerator Die()
        {
            Vector3 start = CentrePos;
            float top = 16f, y = 0f;
            for (float t = 0f; t < 1.7f; t += Time.deltaTime)
            {
                y = t < 0.45f ? 5f * t * t / 0.2f : 5f + 1.3f * Mathf.Exp(-(t - 0.45f) * 3f) * Mathf.Sin((t - 0.45f) * 14f);
                Put(start, y);
                Hang(CentrePos + new Vector3(0f, R * 0.45f, 0f), top);
                yield return null;
            }
            AudioHub.I.Play(Sfx.Flick, 1f, 1.7f);
            Effects.I.Sparkle(CentrePos + Vector3.up * R * 0.5f, Color.white, 16);
            // A bride's train: strands from side to side, long and slow, narrowing to where it fell.
            var train = new List<Transform>();
            for (int i = 0; i < 26; i++)
            {
                float u = (i - 12.5f) / 12.5f;
                Transform s = NewNode("Train");
                MeshKit.Child(s, "Silk", MeshKit.Pyramid(4, 0.07f, 20f), Look.Glow(new Color(0.6f, 0.85f, 1f), 0.9f), Vector3.zero, new Vector3(0f, 0f, 180f));
                for (int k = 0; k < 7; k++) MeshKit.Child(s, "Bead", MeshKit.Octa(0.13f, 0.2f, 0.13f), Look.Glow(i % 3 == 0 ? Blue : Color.white, 1.5f), new Vector3(0f, -k * 2.4f - (i % 4) * 0.6f, 0f), Vector3.zero);
                train.Add(s);
                s.position = new Vector3(u * 15f, 34f, start.z + 1f);
            }
            float fell = 0f;
            for (float t = 0f; t < 3.6f; t += Time.deltaTime)
            {
                fell += (4f + 20f * t) * Time.deltaTime;
                Put(start, y + fell);
                thread.position += Vector3.down * (14f * t * Time.deltaTime);
                for (int i = 0; i < train.Count; i++)
                {
                    float u = (i - 12.5f) / 12.5f, lag = 0.25f * Mathf.Abs(u), drop = Mathf.Max(0f, t - lag);
                    train[i].position = new Vector3(u * 15f * (1f - 0.13f * drop) + 0.5f * Mathf.Sin(t * 2.4f + i), 34f - 8f * drop - 2.6f * drop * drop, start.z + 1f);
                    train[i].rotation = Quaternion.Euler(0f, 0f, u * 14f + 4f * Mathf.Sin(t * 2f + i * 0.5f));
                }
                if (Random.value < 0.35f) Effects.I.Sparkle(new Vector3(Random.Range(-9f, 9f), Random.Range(-6f, 9f), start.z), new Color(0.6f, 0.9f, 1f), 2);
                yield return null;
            }
            AudioHub.I.Play(Sfx.BigBoom, 0.5f, 0.5f);
        }

        void Put(Vector3 start, float down)
        {
            Vector3 at = start + Vector3.down * down;
            BodyAngle = Tunnel.AngleOf(at);
            BodyOut = new Vector2(at.x, at.y).magnitude / Tunnel.ConeRadius(CurrentZ);
        }
    }

    /// <summary>One stitch: a needle as long as the ship's half of the tunnel, held back outside the ring while its thread
    /// quivers, then put straight through.</summary>
    public sealed class Stitch : Standing
    {
        const float Half = 0.13f;
        float angle;
        Transform needle;
        MeshRenderer mark;

        public static Stitch Create(Transform parent, float angle, float warn, float hold)
        {
            Stitch s = New<Stitch>(parent, "Stitch", warn, hold, true);
            s.angle = Tunnel.Wrap(angle);
            s.needle = new GameObject("Needle").transform;
            s.needle.SetParent(s.transform, false);
            s.needle.localRotation = Quaternion.Euler(0f, 0f, angle * Mathf.Rad2Deg);
            Color steel = new Color(0.9f, 0.95f, 1f), hot = new Color(1f, 0.14f, 0.14f);
            // Its point is at the node, its eye away outside; the thread runs off through the eye.
            MeshKit.Child(s.needle, "Shaft", MeshKit.Pyramid(6, 0.95f, 13f), Look.Lit(steel, 0.35f), new Vector3(13f, 0f, 0f), new Vector3(0f, 0f, 90f));
            MeshKit.Child(s.needle, "Eye", MeshKit.Arc(0.6f, 1.15f, 0f, Tunnel.TwoPi, 12, 0.7f), Look.Lit(steel, 0.35f), new Vector3(13.8f, 0f, 0f), Vector3.zero);
            MeshKit.Child(s.needle, "Thread", MeshKit.Box(new Vector3(26f, 0.14f, 0.14f)), Look.Glow(new Color(0.12f, 0.55f, 1f), 1.6f), new Vector3(27f, 0f, 0f), Vector3.zero);
            for (int e = -1; e <= 1; e += 2) MeshKit.Child(s.needle, "Edge", MeshKit.Box(new Vector3(11f, 0.1f, 0.2f)), Look.Glow(hot, 2.4f), new Vector3(7.4f, e * 0.52f, -0.35f), new Vector3(0f, 0f, e * 4.2f));
            s.mark = Mark(s.transform, angle, Half);
            s.Draw(0f);
            return s;
        }

        protected override bool Covers(Vector2 p, float hull, float at)
            => p.magnitude > 0.45f && (p - new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * Mathf.Max(0.45f, p.magnitude)).magnitude < Half + hull;

        protected override void Draw(float dt)
        {
            // Point: just outside the ring while it waits, drawn back a little, then through to near the middle.
            float r = Age < WarnTime ? Mathf.Lerp(16f, 9.6f, Tunnel.EaseOut(Warned01 * 1.6f)) + 1.1f * Mathf.Clamp01((Warned01 - 0.75f) * 4f)
                : Live ? Mathf.Lerp(10f, 3.6f, (Age - WarnTime) / 0.05f) : Mathf.Lerp(3.6f, 20f, Left01);
            needle.localPosition = Tunnel.Ring(angle) / Tunnel.RingRadius * r + new Vector3(0f, 0f, -0.3f);
            mark.enabled = Age < WarnTime && Blink;
        }

        protected override void OnStrike() { AudioHub.I.Play(Sfx.Hit, 0.9f, 1.5f); Juice.I.Shake(0.15f); }
    }

    /// <summary>
    /// The Lacemaker's web. Its knots are tied one after another, ahead of the ring; opposite an uncut knot the ship is caught
    /// up and flies slow. When it is done it reddens and is drawn tight, back through the ring: an uncut knot, and every
    /// strand between two of them, kills. Shoot a knot and it is gone.
    /// </summary>
    public sealed class LaceWeb : Hazard
    {
        const float Ahead = 6.5f, Pull = 30f, Share = 0.45f;
        sealed class Knot { public float Angle, Born; public int Hp = 12; public Transform T; public MeshRenderer R; public bool Up => Hp > 0; }
        sealed class Strand { public Knot A, B; public Transform T; public MeshRenderer R; }

        readonly List<Knot> knots = new List<Knot>();
        readonly List<Strand> strands = new List<Strand>();
        float age, done, half, turn, z = Ahead, was;
        bool known, tight, snapped;
        Color color;

        public static LaceWeb Create(Transform parent, int count, float first, float turn, float every, float wait, Color color)
        {
            var go = new GameObject("Lace Web");
            go.transform.SetParent(parent, false);
            var w = go.AddComponent<LaceWeb>();
            w.turn = turn; w.color = color; w.done = count * every + wait; w.half = count > 6 ? 0.23f : 0.27f;
            int skip = count > 6 ? 3 : 2, k = 0;
            for (int i = 0; i < count; i++)
            {
                var n = new Knot { Angle = first + k * Tunnel.TwoPi / count, Born = i * every + 0.2f };
                n.T = new GameObject("Knot").transform;
                n.T.SetParent(go.transform, false);
                n.R = MeshKit.Child(n.T, "Bow", MeshKit.Octa(0.8f, 0.5f, 0.5f), Look.Glow(Color.white, 1.7f), Vector3.zero, Vector3.zero).GetComponent<MeshRenderer>();
                for (int s = -1; s <= 1; s += 2)
                    MeshKit.Child(n.T, "Loop", MeshKit.Arc(0.45f, 0.62f, 0f, Tunnel.TwoPi, 8, 0.16f), Look.Glow(color, 1.8f), new Vector3(0f, s * 0.75f, 0f), Vector3.zero);
                w.knots.Add(n);
                k = (k + skip) % count;
                if (count == 6 && i == 2) k = 1;
            }
            // The figure itself, and a frame round it from each knot to its neighbours' strands.
            for (int i = 0; i < count; i++)
                w.strands.Add(w.Tie(w.knots[i], count == 6 ? w.knots[i / 3 * 3 + (i + 1) % 3] : w.knots[(i + 1) % count]));
            w.Draw();
            return w;
        }

        Strand Tie(Knot a, Knot b)
        {
            var s = new Strand { A = a, B = b };
            s.R = MeshKit.Child(transform, "Strand", MeshKit.Box(new Vector3(1f, 0.11f, 0.11f)), Look.Glow(color, 1.7f), Vector3.zero, Vector3.zero).GetComponent<MeshRenderer>();
            s.T = s.R.transform;
            return s;
        }

        void Draw()
        {
            float r = Tunnel.ConeRadius(Mathf.Max(0f, z));
            foreach (Knot n in knots)
            {
                float k = Mathf.Clamp01((age - n.Born) / 0.25f);
                n.T.localPosition = Tunnel.Ring(n.Angle) / Tunnel.RingRadius * r + new Vector3(0f, 0f, z);
                n.T.localRotation = Quaternion.Euler(0f, 0f, n.Angle * Mathf.Rad2Deg);
                n.T.localScale = Vector3.one * (n.Up ? k * (tight ? 1.15f : 1f) : 0f);
            }
            foreach (Strand s in strands)
            {
                // Paid out from one knot to the next as the spider goes; from a cut knot it hangs loose and is gone.
                float from = Mathf.Max(s.A.Born, s.B.Born) - 0.35f, k = s.A.Up && s.B.Up ? Mathf.Clamp01((age - from) / 0.35f) : 0f;
                s.T.localScale = new Vector3(0f, 1f, 1f);
                if (k <= 0f) continue;
                Vector3 a = (s.A.Born < s.B.Born ? s.A : s.B).T.localPosition, b = (s.A.Born < s.B.Born ? s.B : s.A).T.localPosition, to = Vector3.Lerp(a, b, k);
                s.T.localPosition = (a + to) * 0.5f;
                s.T.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(b.y - a.y, b.x - a.x) * Mathf.Rad2Deg);
                s.T.localScale = new Vector3((to - a).magnitude, tight ? 1.7f + 0.5f * Mathf.Sin(age * 40f) : 1f, 1f);
            }
        }

        public override void Tick(float dt, Game game)
        {
            age += dt;
            foreach (Knot n in knots) n.Angle += (tight ? 0f : turn) * dt;
            if (!tight && age > done - 1.1f)
            {
                tight = true;       // a second's notice, and it stops turning
                foreach (Strand s in strands) s.R.sharedMaterial = Look.Glow(new Color(1f, 0.12f, 0.12f), 2.4f);
                foreach (Knot n in knots) n.R.sharedMaterial = Look.Glow(new Color(1f, 0.12f, 0.12f), 2.2f);
                AudioHub.I.Play(Sfx.Warning, 0.6f, 1.1f);
            }
            if (age > done)
            {
                if (!snapped) { snapped = true; AudioHub.I.Play(Sfx.BigBoom, 0.5f, 1.8f); Juice.I.Shake(0.3f); }
                z -= Pull * dt;
                if (Cross(game, z, 0.7f) == Pass.Cleared) game.AddScore(400, game.Player.Position);
            }
            else Catch(dt, game.Player);
            Draw();
            if (z < -14f) Remove();
        }

        void Catch(float dt, PlayerShip ship)
        {
            if (!ship.Alive || ship.Rolling || dt <= 0f) { known = false; return; }
            bool caught = false;
            foreach (Knot n in knots) caught |= n.Up && age > n.Born + 0.25f && Mathf.Abs(Tunnel.Delta(n.Angle, ship.Angle)) < half;
            if (caught && known)
            {
                ship.Drift(Mathf.Clamp(Tunnel.Delta(was, ship.Angle) / dt * (Share - 1f), -6f, 6f), dt);
                if (Random.value < 0.25f) Effects.I.Sparkle(ship.Position, color, 1);
            }
            was = ship.Angle;
            known = true;
        }

        protected override bool Touches(Vector2 p, float hull)
        {
            foreach (Knot n in knots) if (n.Up && p.magnitude > 0.75f && Mathf.Abs(Tunnel.Delta(n.Angle, Mathf.Atan2(p.y, p.x))) < half + hull * 0.5f) return true;
            if (p.magnitude > 0.8f) return false;
            foreach (Strand s in strands)       // rolling through it
            {
                if (!s.A.Up || !s.B.Up) continue;
                Vector2 a = new Vector2(Mathf.Cos(s.A.Angle), Mathf.Sin(s.A.Angle)), b = new Vector2(Mathf.Cos(s.B.Angle), Mathf.Sin(s.B.Angle)), d = b - a;
                if ((p - a - d * Mathf.Clamp01(Vector2.Dot(p - a, d) / d.sqrMagnitude)).magnitude < hull) return true;
            }
            return false;
        }

        public override bool Threatens(float angle, float within)
        {
            float lands = done + (Ahead - 0.7f) / Pull - age;
            return lands < within && lands > -0.2f && Touches(new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)), HullHalf / Tunnel.RingRadius + 0.02f);
        }

        public override bool ShotHits(float angle, float prevZ, float zz, Vector3 a, Vector3 b, int damage, Game game)
        {
            if (prevZ > z || zz < z || age > done) return false;
            foreach (Knot n in knots)
            {
                if (!n.Up || age < n.Born || Mathf.Abs(Tunnel.Delta(n.Angle, angle)) > 0.17f) continue;
                n.Hp -= damage;
                Effects.I.Sparks(n.T.position, Color.white, 2);
                AudioHub.I.Play(Sfx.Hit, 0.35f, 1.5f);
                if (n.Up) return true;
                Effects.I.Sparkle(n.T.position, color, 18);
                AudioHub.I.Play(Sfx.Flick, 0.9f, 1.4f);
                game.AddScore(200, n.T.position);
                return true;
            }
            return false;
        }

        void OnDestroy() => MeshKit.ReleaseOwned(gameObject);
    }

    /// <summary>
    /// Stage 39: a wooden wheel with a crank, twelve brass pipes round it like petals and a bellows beneath. It plays a scale
    /// round the ring, low notes on the left, each a solid column of air; at the top the crank sticks and the bellows gapes.
    /// Once that has burst it plays with both hands, and the hub is what is open while it is stuck.
    /// </summary>
    public sealed class HurdyGurdy : KitBoss
    {
        static readonly Color Wood = new Color(0.8f, 0.45f, 0.24f), DarkWood = new Color(0.36f, 0.19f, 0.13f), Brass = new Color(0.95f, 0.68f, 0.26f), Air = new Color(1f, 0.55f, 0.82f), Seam = new Color(0.1f, 0.95f, 0.45f);
        const float Beneath = -Mathf.PI * 0.5f, Step = Tunnel.TwoPi / 12f;
        readonly Transform[] pipes = new Transform[12], folds = new Transform[5];
        readonly MeshRenderer[] mouths = new MeshRenderer[12];
        readonly float[] blown = new float[12];
        Transform wheel, crank;
        Part bellows;
        Timed stuck;
        float turning = 70f, breath, at;
        int rounds;

        protected override float Uptime => 0.27f;
        protected override bool HullTurns => false;

        static float PipeAngle(int i) => Mathf.PI - i * Step;

        protected override void Build()
        {
            Body.Radius = R * 0.72f;
            wheel = NewNode("Wheel");
            Band(wheel, R * 0.5f, R * 0.64f, 1.5f, Wood);
            Band(wheel, R * 0.64f, R * 0.67f, 1.7f, Brass);
            Spokes(wheel, 8, R * 0.12f, R * 0.52f, 0.55f, Wood, -0.1f);
            Studs(wheel, 16, R * 0.57f, 0.24f, Brass, -0.85f, 1.1f);
            Drum(wheel, 12, R * 0.26f, 1.3f, DarkWood, -0.3f);
            for (int i = 0; i < 12; i++)
            {
                // The lower the note, the longer the pipe; each one flares to a lit mouth.
                float len = R * (0.62f - 0.022f * i), a = PipeAngle(i);
                Transform p = pipes[i] = NewNode("Pipe");
                p.localRotation = Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg);
                Transform tube = MeshKit.Child(p, "Tube", MeshKit.Prism(10, 0.5f, 1f), Look.Lit(Brass, 0.06f), new Vector3(R * 0.68f + len * 0.5f, 0f, 0.5f), new Vector3(0f, 90f, 0f)).transform;
                tube.localScale = new Vector3(1f, 1f, len);
                MeshKit.Child(p, "Flare", MeshKit.Pyramid(10, 0.95f, 1.5f), Look.Lit(Brass, 0.06f), new Vector3(R * 0.68f + len + 0.5f, 0f, 0.5f), new Vector3(0f, 0f, 90f));
                Slab(p, new Vector3(0.18f, 1.1f, 1.1f), new Vector3(R * 0.68f + len * 0.3f, 0f, 0.5f), DarkWood);
                mouths[i] = MeshKit.Child(p, "Mouth", MeshKit.Prism(10, 0.62f, 0.12f), Look.Glow(Air, 0.7f), new Vector3(R * 0.68f + len + 0.56f, 0f, 0.1f), new Vector3(0f, 60f, 0f)).GetComponent<MeshRenderer>();
            }
            crank = NewNode("Crank");
            Slab(crank, new Vector3(R * 0.84f, 0.6f, 0.4f), new Vector3(R * 0.42f, 0f, -1.7f), new Color(1f, 0.82f, 0.45f));
            Drum(crank, 8, 0.55f, 0.6f, Brass, -1.6f);
            MeshKit.Child(crank, "Handle", MeshKit.Prism(8, 0.62f, 1.5f), Look.Lit(new Color(0.95f, 0.2f, 0.2f), 0.3f), new Vector3(R * 0.84f, 0f, -2.3f), Vector3.zero);

            // A weak point's own +Y points at the middle, so the bellows hang toward -Y.
            bellows = WeakPoint("Bellows", Beneath, 0.6f, 48, Seam, 0.78f, -1.6f);
            for (int i = 0; i < folds.Length; i++)
                folds[i] = Slab(bellows.T, new Vector3(R * (0.78f - 0.05f * (i % 2)), R * 0.09f, 1.7f), Vector3.zero, i % 2 == 0 ? new Color(0.72f, 0.2f, 0.24f) : DarkWood);
            Lamp(bellows.T, MeshKit.Box(new Vector3(R * 0.6f, R * 0.09f, 0.4f)), new Vector3(0f, 0f, -1f));

            Heart("Hub", 60, Seam, R * 0.17f, -2.1f);
            Guard(stuck = new Timed(4f), bellows, Core);
        }

        protected override IEnumerator Round()
        {
            bool both = Halved && rounds++ % 2 == 0;
            Warn();
            if (both)
            {
                // Two hands from the left, over and under, meeting on the right: wait there, and roll back to where they began.
                for (int i = 0; i < 6; i++) { Blow(i); Blow(11 - i); yield return Wait(0.46f); }
            }
            else
            {
                float beat = Halved ? 0.3f : 0.36f;
                for (int i = 0; i < 12; i++) { Blow(i); yield return Wait(beat); }
            }
            yield return Wait(0.5f);
            // Stuck: the wheel shudders, and the seam (or the hub, once that has gone) lies open.
            turning = 0f;
            AudioHub.I.Play(Sfx.Hit, 1f, 0.4f);
            Juice.I.Shake(0.25f);
            stuck.Show(3.7f);
            yield return Wait(1f);
            for (int i = 0; i < (Halved ? 3 : 2); i++)
            {
                int p = Mathf.RoundToInt(Mathf.Repeat(Mathf.PI - G.Player.Angle, Tunnel.TwoPi) / Step) % 12;
                yield return AimedBurst(() => CentrePos + new Vector3(Mathf.Cos(PipeAngle(p)), Mathf.Sin(PipeAngle(p)), 0f) * R, 3, 0.15f, 15f);
                blown[p] = 1f;
                yield return Wait(0.6f);
            }
            yield return Wait(0.3f);
            // It frees itself with a request: three notes at once, one of them yours.
            turning = Halved ? 120f : 80f;
            int yours = Mathf.RoundToInt(Mathf.Repeat(Mathf.PI - G.Player.Angle, Tunnel.TwoPi) / Step);
            for (int i = 0; i < 3; i++) Blow((yours + i * 4) % 12);
            yield return Wait(1.7f);
        }

        void Blow(int i)
        {
            Column(PipeAngle(i), 0.23f, Air, 1.05f, 0.55f, true);
            StartCoroutine(Sound(i));
        }

        IEnumerator Sound(int i)
        {
            yield return Wait(1.05f);
            blown[i] = 1f;
            AudioHub.I.Play(Sfx.Ping, 0.9f, 0.5f * Mathf.Pow(2f, i / 12f * 1.5f));
        }

        protected override void OnPartDestroyed(Part p) { AudioHub.I.Play(Sfx.WallPass, 1f, 0.4f); turning = 160f; }
        protected override void OnLit(Part p, bool open) { if (open) AudioHub.I.Play(Sfx.WallPass, 0.8f, 0.6f); }
        protected override void OnHalved() { foreach (Transform p in pipes) p.GetComponentInChildren<MeshRenderer>().sharedMaterial = Look.Lit(new Color(1f, 0.4f, 0.22f), 0.25f); }

        protected override void Pose(float dt)
        {
            bool dying = State == St.Dying, open = stuck.Open(Core) && !dying;
            if (!dying) CoreOpen = !bellows.Alive && open;
            at -= turning * dt;
            float shudder = open ? 2.5f * Mathf.Sin(FightTime * 60f) : 0f;
            wheel.localRotation = Quaternion.Euler(0f, 0f, at + shudder);
            crank.localRotation = Quaternion.Euler(0f, 0f, at * 1.5f + shudder * 1.6f);
            breath = Mathf.Lerp(breath, open ? 1.5f : 0.75f + 0.25f * Mathf.Sin(at * 0.07f), 1f - Mathf.Exp(-dt * 8f));
            for (int i = 0; i < folds.Length; i++) if (folds[i] != null) folds[i].localPosition = new Vector3(0f, (i - 2f) * R * 0.1f * breath + (i > 1 ? 1f : -1f) * (open ? 0.35f : 0f), 0f);
            for (int i = 0; i < 12; i++)
            {
                blown[i] = Mathf.MoveTowards(blown[i], 0f, dt * 2f);
                Look.Fade(mouths[i], Air * (0.55f + 1.9f * blown[i]), Color.black, 0.999f);
                if (!dying) pipes[i].localPosition = pipes[i].localRotation * new Vector3(-0.8f * blown[i], 0f, 0f);
            }
        }

        /// <summary>It runs down in the middle of the tune, slower and lower, a pipe dropping off at each note, and stops short. The last
        /// three notes come from you.</summary>
        protected override IEnumerator Die()
        {
            turning = 90f;
            int[] tune = Act04B.Tune;
            int dropped = 0;
            for (int i = 0, n = 0; i < tune.Length - 3; i++)
            {
                if (tune[i] < 0) continue;
                float tired = n++ / 14f;
                turning = Mathf.Lerp(90f, 5f, tired);
                AudioHub.I.Play(Sfx.Ping, 1f, Act04B.NotePitch(tune[i]) * Mathf.Lerp(1f, 0.72f, tired));
                if (n > 2 && dropped < 12) StartCoroutine(Drop(dropped++ * 5 % 12));
                yield return Wait(Mathf.Lerp(0.16f, 0.5f, tired * tired));
            }
            turning = 0f;
            yield return Wait(0.9f);
            for (int i = tune.Length - 3; i < tune.Length; i++)
            {
                AudioHub.I.Play(Sfx.Ping, 1f, Act04B.NotePitch(tune[i]) * 1.5f);
                if (G.Player.Alive) Effects.I.Sparkle(G.Player.Position, Air, 14, 1.3f);
                yield return Wait(i == tune.Length - 1 ? 0.5f : 0.42f);
            }
            while (dropped < 12) StartCoroutine(Drop(dropped++ * 5 % 12));
            AudioHub.I.Play(Sfx.WallPass, 1f, 0.35f);
            // The wheel leans, and goes over backward.
            for (float t = 0f; t < 1.5f; t += Time.deltaTime)
            {
                transform.rotation = Quaternion.Euler(-62f * t * t, 0f, 6f * t);
                BodyAngle = Beneath; BodyOut = 1.1f * t * t;
                yield return null;
            }
            AudioHub.I.Play(Sfx.BigBoom, 0.8f, 0.5f);
            Effects.I.Burst(CentrePos, Wood, 3f, 24);
            Juice.I.Shake(0.6f);
        }

        IEnumerator Drop(int i)
        {
            blown[i] = 1f;
            Vector3 v = pipes[i].right * 3f + new Vector3(0f, 2f, -3f);
            for (float t = 0f; t < 2.6f; t += Time.deltaTime)
            {
                v += Vector3.down * 16f * Time.deltaTime;
                pipes[i].position += v * Time.deltaTime;
                pipes[i].Rotate(0f, 0f, (i % 2 == 0 ? 60f : -60f) * Time.deltaTime);
                yield return null;
            }
            pipes[i].gameObject.SetActive(false);
        }
    }

    /// <summary>
    /// Stage 40: a great soft bell of fog with one window and long threads trailing. It tells you which way to go. While its
    /// window is gold it means it, and gold glass breaks; when the window flickers blue it is lying, so go the other way.
    /// </summary>
    public sealed class Lullaby : KitBoss
    {
        static readonly Color Fog = new Color(0.7f, 0.64f, 0.92f), Pale = new Color(0.86f, 0.8f, 1f), Gold = new Color(1f, 0.66f, 0.12f), Blue = new Color(0.08f, 0.3f, 1f);
        const int Threads = 9, Links = 6;
        const float Left = Mathf.PI, Right = 0f, Up = Mathf.PI * 0.5f, Down = -Mathf.PI * 0.5f;
        readonly Transform[] threads = new Transform[Threads * Links], hands = new Transform[3];
        readonly List<MeshRenderer> cloud = new List<MeshRenderer>();
        Transform bell, lie, soft;
        Timed window;
        bool lying, telling;
        float said, point;
        int told;

        protected override float Uptime => 0.24f;
        protected override bool HullTurns => false;

        protected override void Build()
        {
            Body.Radius = R * 0.7f;
            bell = NewNode("Bell");
            // One bell inside another, the outer dim, each a soft-shouldered outline.
            for (int k = 0; k < 3; k++)
            {
                float s = R * (0.98f - 0.17f * k);
                Transform b = MeshKit.Child(bell, "Fog", MeshKit.Extrude("bell", Outline(s), 2.6f - 0.5f * k, 1.2f), Look.Lit(Color.Lerp(Fog, Pale, k * 0.5f) * (0.62f + 0.16f * k), 0.32f), new Vector3(0f, 0f, 1f - k * 0.75f), Vector3.zero).transform;
                cloud.Add(b.GetComponent<MeshRenderer>());
            }
            soft = MeshKit.Child(bell, "Glow", Look.HaloCard, Look.Halo(Fog, 0.4f), new Vector3(0f, 0f, 2.6f), Vector3.zero, R * 3.6f).transform;
            Ball(bell, R * 0.1f, new Vector3(0f, R * 0.86f, 0f), Pale, 0.8f);
            for (int i = 0; i < 9; i++) Ball(bell, R * 0.075f, new Vector3((i - 4) * R * 0.215f, -R * (0.6f - 0.012f * (i - 4) * (i - 4)), -0.6f), Pale, 0.9f);
            for (int i = 0; i < Threads; i++)
                for (int k = 0; k < Links; k++)
                    threads[i * Links + k] = k < Links - 1 ? Slab(bell, new Vector3(0.13f - 0.018f * k, R * 0.24f, 0.13f), Vector3.zero, Pale, 0f, 0.8f - 0.1f * k)
                        : MeshKit.Child(bell, "End", MeshKit.Pyramid(4, 0.07f, R * 0.4f), Look.Glow(Pale, 0.6f), Vector3.zero, Vector3.zero).transform;
            // The window: a round-topped pane, its bars, and the blue that crosses it when it lies.
            Heart("Window", 100, Gold, R * 0.24f, -1.9f);
            Core.T.localScale = new Vector3(1f, 1.3f, 0.45f);
            Transform frame = NewNode("Frame");
            frame.SetParent(bell, false);
            Color wood = new Color(0.24f, 0.2f, 0.36f);
            Band(frame, R * 0.27f, R * 0.34f, 0.7f, wood, 0f, -1.9f).localScale = new Vector3(1f, 1.3f, 1f);
            Slab(frame, new Vector3(0.14f, R * 0.66f, 0.2f), new Vector3(0f, 0f, -2.8f), wood);
            Slab(frame, new Vector3(R * 0.54f, 0.14f, 0.2f), new Vector3(0f, 0f, -2.8f), wood);
            Slab(frame, new Vector3(R * 0.8f, 0.3f, 1f), new Vector3(0f, -R * 0.42f, -2f), Pale);
            lie = MeshKit.Child(frame, "Lie", MeshKit.Prism(12, R * 0.27f, 0.12f), Look.Glow(Blue, 2.4f), new Vector3(0f, 0f, -2.65f), Vector3.zero).transform;
            lie.localScale = new Vector3(1f, 1.3f, 1f);
            // Three soft arrowheads that lean out the way it says.
            for (int i = 0; i < 3; i++)
            {
                hands[i] = NewNode("Beckon");
                for (int s = -1; s <= 1; s += 2) Slab(hands[i], new Vector3(1.5f, 0.32f, 0.2f), new Vector3(-0.45f, 0.45f * s, 0f), Pale, -45f * s, 1.6f);
            }
            Guard(window = new Timed(3f), Core);
        }

        static List<Vector2> Outline(float s)
        {
            float[] x = { 0.98f, 1f, 0.8f, 0.72f, 0.66f, 0.56f, 0.4f, 0.2f }, y = { -0.62f, -0.5f, -0.28f, 0f, 0.3f, 0.55f, 0.74f, 0.84f };
            var p = new List<Vector2>();
            for (int i = 0; i < x.Length; i++) p.Add(new Vector2(x[i], y[i]) * s);
            for (int i = x.Length - 1; i >= 0; i--) p.Add(new Vector2(-x[i], y[i]) * s);
            return p;
        }

        protected override IEnumerator Round()
        {
            // One lie and one truth, in either order; halved, a second lie. The first thing it ever says is true.
            int count = Halved ? 3 : 2, truth = told == 0 ? 0 : Random.Range(0, count);
            for (int i = 0; i < count; i++) yield return Tell(i != truth);
            // Between times its threads let go of a few lights, that come and look for you.
            int n = Halved ? 3 : 2;
            for (int i = 0; i < n; i++) { Seek(Down + (i - (n - 1) * 0.5f) * 0.7f, Pale, 10f, 1.7f, 3); yield return Wait(0.5f); }
            yield return AimedBurst(() => CentrePos + new Vector3(0f, -R * 0.6f, -1f), Halved ? 4 : 3, 0.2f, 14f);
            yield return Wait(1.1f);
        }

        IEnumerator Tell(bool lieToo)
        {
            // A lie is more often to stay where you are, a truth to go; not so often that you can stop listening.
            float[] ways = Halved ? new[] { Left, Right, Up, Down } : new[] { Left, Right };
            float best = float.MinValue;
            foreach (float w in ways)
            {
                float near = Mathf.Cos(Tunnel.Delta(w, G.Player.Angle)) * (lieToo ? 1f : -1f) + Random.Range(0f, 1.7f);
                if (near > best) { best = near; said = w; }
            }
            bool twisted = Halved && told % 3 == 1;     // "Not left, dear": listen to all of it
            told++;
            lying = lieToo; telling = true;
            G.ShowBanner("", Words(said, twisted), 1.9f);
            AudioHub.I.Play(Sfx.Ping, 0.7f, lieToo ? 0.74f : 0.9f);
            const float warn = 2.05f, hold = 0.55f;
            if (!lieToo) window.Show(warn + hold + (Halved ? 1.1f : 1.6f)); else window.Hide();
            float deadly = lieToo ? said : said + Mathf.PI;
            var b = Bank.Create(G.HazardRoot, deadly, Z - 1f, warn, hold, lieToo ? Blue : Fog);
            G.AddHazard(b);
            // Halved, the ring itself leans the way it wants you.
            if (Halved) Lean(said, 1.3f, warn, Pale);
            yield return Wait(warn + hold);
            telling = false;
            yield return Wait(lieToo ? 0.7f : Halved ? 1.1f : 1.6f);
            lying = false;
        }

        static string Words(float way, bool twisted)
        {
            if (way == Left) return twisted ? "Not right, dear. Left." : "Go left, dear. It's quite safe on the left.";
            if (way == Right) return twisted ? "Not left, dear. Right." : "Go right, dear. It's quite safe on the right.";
            if (way == Up) return twisted ? "Not down there, dear. Up." : "Come up, dear. Up here, by me.";
            return twisted ? "Not up, dear. Down." : "Stay down, dear. Down, where it's warm.";
        }

        protected override void OnLit(Part p, bool open) { if (open) AudioHub.I.Play(Sfx.PowerUp, 0.35f, 0.7f); }
        protected override void OnHalved() { soft.GetComponent<MeshRenderer>().sharedMaterial = Look.Halo(new Color(0.9f, 0.45f, 0.8f), 0.5f); }

        protected override void Pose(float dt)
        {
            float t = Time.time;
            bool dying = State == St.Dying;
            if (!dying) CoreOpen = window.Open(Core);
            lie.gameObject.SetActive(lying && !dying && Mathf.Sin(t * 23f) + 0.6f * Mathf.Sin(t * 37f) > -0.5f);
            if (!dying) bell.localRotation = Quaternion.Euler(0f, 0f, 5f * Mathf.Sin(t * 0.9f));
            bell.localScale = new Vector3(1f + 0.02f * Mathf.Sin(t * 1.7f), 1f - 0.02f * Mathf.Sin(t * 1.7f), 1f);
            for (int i = 0; i < Threads; i++)
            {
                Vector3 at = new Vector3((i - 4) * R * 0.2f, -R * 0.6f, 0.2f);
                for (int k = 0; k < Links; k++)
                {
                    float a = (3f + 5f * k) * Mathf.Sin(t * 1.3f - k * 0.55f + i * 0.7f) * Mathf.Deg2Rad + (telling ? 0.1f * k * Mathf.Cos(said) : 0f);
                    Vector3 d = new Vector3(Mathf.Sin(a), -Mathf.Cos(a), 0f) * R * 0.23f;
                    Transform l = threads[i * Links + k];
                    l.localPosition = k == Links - 1 ? at : at + d * 0.5f;
                    l.localRotation = Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg + (k == Links - 1 ? 180f : 0f));
                    at += d;
                }
            }
            point = Mathf.MoveTowards(point, telling && !dying ? 1f : 0f, dt * 5f);
            for (int i = 0; i < 3; i++)
            {
                float reach = R * (0.72f + 0.24f * i + 0.1f * Mathf.Sin(t * 7f - i));
                hands[i].localPosition = new Vector3(Mathf.Cos(said) * reach, Mathf.Sin(said) * reach, -3f);
                hands[i].localRotation = Quaternion.Euler(0f, 0f, said * Mathf.Rad2Deg);
                hands[i].localScale = Vector3.one * point;
            }
        }

        /// <summary>No bang. The window goes dark, it says goodnight and means it, and the fog lifts off, a layer at a time.</summary>
        protected override IEnumerator Die()
        {
            telling = false;
            MeshRenderer pane = Core.T.GetComponentInChildren<MeshRenderer>();
            for (float t = 0f; t < 1.4f; t += Time.deltaTime)
            {
                Look.Fade(pane, Gold * (2.2f * (1f - t / 1.4f)) + new Color(0.03f, 0.03f, 0.06f), Color.black, 0.999f);
                yield return null;
            }
            G.ShowBanner("", "Goodnight, dear.", 2.6f);
            AudioHub.I.Play(Sfx.Ping, 0.8f, 0.6f);
            yield return Wait(0.9f);
            var all = new List<Transform>();
            foreach (MeshRenderer r in bell.GetComponentsInChildren<MeshRenderer>()) if (!cloud.Contains(r)) all.Add(r.transform);
            var size = new List<Vector3>();
            foreach (Transform a in all) size.Add(a.localScale);
            for (float t = 0f; t < 3f; t += Time.deltaTime)
            {
                float e = t / 3f;
                for (int i = 0; i < all.Count; i++) all[i].localScale = size[i] * Mathf.Clamp01(1.4f - 1.9f * e);
                for (int k = 0; k < cloud.Count; k++)
                {
                    float gone = Mathf.Clamp01(e * 2.2f - 0.5f * k);
                    cloud[k].transform.localPosition += Vector3.up * (dtUp * gone * Time.deltaTime);
                    cloud[k].transform.localScale = new Vector3(1f - gone, 1f - gone * 0.8f, 1f - gone);
                }
                Core.T.localScale = new Vector3(1f, 1.3f, 0.45f) * Mathf.Clamp01(1.3f - 1.5f * e);
                if (Random.value < 0.6f) Effects.I.Sparkle(CentrePos + new Vector3(Random.Range(-1f, 1f) * R * 0.8f, Random.Range(-0.6f, 0.8f) * R, -1f), Random.value < 0.3f ? Gold : Fog, 2, 1.4f);
                yield return null;
            }
            AudioHub.I.Play(Sfx.Ping, 0.6f, 0.45f);
        }
        const float dtUp = 5f;
    }

    /// <summary>
    /// What comes down on the wrong half of the ring when the Lullaby has spoken: a bank of fog gone hard, rolling out of the
    /// bell. It isn't seen until its last half second, because by then you have been told.
    /// </summary>
    public sealed class Bank : Standing
    {
        const float Half = 1.62f, Seen = 0.75f;
        float angle, fromZ;
        Transform model;

        public static Bank Create(Transform parent, float angle, float fromZ, float warn, float hold, Color color)
        {
            Bank b = New<Bank>(parent, "Fog Bank", warn, hold, true);
            b.angle = Tunnel.Wrap(angle); b.fromZ = fromZ;
            b.model = new GameObject("Model").transform;
            b.model.SetParent(b.transform, false);
            b.model.localRotation = Quaternion.Euler(0f, 0f, angle * Mathf.Rad2Deg);
            const int n = 9;
            for (int i = 0; i < n; i++)
            {
                float a = ((i + 0.5f) / n * 2f - 1f) * (Half - 0.1f);
                var d = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
                Transform puff = MeshKit.Child(b.model, "Bank", MeshKit.Ico(0.27f, 1, 0.12f, i % 5), Look.Lit(Color.Lerp(color, Color.white, 0.25f), 0.3f), d * (0.98f + 0.06f * (i % 2)), new Vector3(0f, 0f, a * Mathf.Rad2Deg)).transform;
                puff.localScale = new Vector3(1.5f, 0.95f, 0.9f);
                MeshKit.Child(b.model, "Edge", MeshKit.Octa(0.36f, 0.03f, 0.04f), Look.Glow(new Color(1f, 0.14f, 0.12f), 2.4f), d + new Vector3(0f, 0f, -0.28f), new Vector3(0f, 0f, a * Mathf.Rad2Deg));
            }
            for (int s = -1; s <= 1; s += 2)
                MeshKit.Child(b.model, "End", MeshKit.Box(new Vector3(0.75f, 0.035f, 0.07f)), Look.Glow(new Color(1f, 0.14f, 0.12f), 2.6f), new Vector3(Mathf.Cos(Half), s * Mathf.Sin(Half), -0.1f), new Vector3(0f, 0f, s * Half * Mathf.Rad2Deg));
            b.Draw(0f);
            return b;
        }

        protected override bool Covers(Vector2 p, float hull, float at) => p.magnitude > 0.6f && Mathf.Abs(Tunnel.Delta(angle, Mathf.Atan2(p.y, p.x))) < Half + hull;

        protected override void Draw(float dt)
        {
            float k = Mathf.Clamp01((Age - WarnTime + Seen) / Seen);
            model.gameObject.SetActive(k > 0f);
            float z = Left01 > 0f ? -14f * Left01 * Left01 : fromZ * (1f - k * k);
            model.localPosition = new Vector3(0f, 0f, z);
            model.localScale = Vector3.one * Tunnel.ConeRadius(Mathf.Max(0f, z)) * Mathf.Clamp01(k * 3f);
        }

        protected override void OnStrike() { AudioHub.I.Play(Sfx.BigBoom, 0.5f, 0.6f); Juice.I.Shake(0.3f); }
    }
}
