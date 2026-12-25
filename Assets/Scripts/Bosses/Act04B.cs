using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace StarGyre
{
    // The bosses of stages 36, 37, 39 and 40, the second half of act 4 (RSG-T131, RSG-T170), built on the kit.

    /// <summary>Shapes and surfaces the bosses and stages of this half act share.</summary>
    static class Smith
    {
        public static Transform Node(Transform on, string name, Vector3 at = default)
        {
            Transform t = new GameObject(name).transform;
            t.SetParent(on, false);
            t.localPosition = at;
            return t;
        }

        public static Material Plate(Color c, float tile = 2.6f, Color? light = null) => Skins.Of(Surface.Plate, c, tile, 0.05f, light);
        public static Material Hide(Color c, float tile = 2.2f) => Skins.Of(Surface.Hide, c, tile, 0.06f);

        /// <summary>A six-sided length of armour from a to b, ridged toward the camera; w is half its width and d half its depth at each end.</summary>
        public static Sculpt Wedge(this Sculpt s, Vector3 a, Vector3 b, float wa, float wb, float da, float db)
        {
            Vector3 side = Vector3.Cross((b - a).normalized, Vector3.forward).normalized;
            Vector3[] Ring(Vector3 c, float w, float d) => new[]
            {
                c + side * w, c + side * w * 0.45f + Vector3.back * d, c - side * w * 0.45f + Vector3.back * d,
                c - side * w, c - side * w * 0.45f + Vector3.forward * d * 0.7f, c + side * w * 0.45f + Vector3.forward * d * 0.7f
            };
            return Forms.Loft(s, new[] { Ring(a, wa, da), Ring(b, wb, db) });
        }

        /// <summary>A curved point: from root, leaning over toward bend, to nothing.</summary>
        public static Sculpt Thorn(this Sculpt s, Vector3 root, Vector3 along, Vector3 bend, float thick)
            => s.Tube(new[] { root, root + along * 0.45f + bend * 0.12f, root + along * 0.8f + bend * 0.5f, root + along + bend }, new[] { thick, thick * 0.78f, thick * 0.42f, 0f }, 5);

        /// <summary>A skin you can see into: it adds its light, most of it along its outline. The mesh is a surface of turning
        /// about y, rings of (radius, height), squashed along z.</summary>
        public static Mesh Membrane(Vector2[] line, int sides, float squash, int lobes, float lobe)
        {
            var v = new List<Vector3>(); var c = new List<Color>(); var u = new List<Vector2>(); var t = new List<int>();
            for (int i = 0; i < line.Length; i++)
                for (int k = 0; k <= sides; k++)
                {
                    float a = k * Tunnel.TwoPi / sides, down = (float)i / (line.Length - 1), r = line[i].x * (1f + lobe * down * Mathf.Sin(a * lobes));
                    v.Add(new Vector3(Mathf.Cos(a) * r, line[i].y, Mathf.Sin(a) * r * squash));
                    Vector2 on = line[Mathf.Min(i + 1, line.Length - 1)] - line[Mathf.Max(i - 1, 0)];
                    var n = new Vector3(-on.y * Mathf.Cos(a), on.x, -on.y * Mathf.Sin(a) / squash).normalized;
                    float rim = Mathf.Pow(1f - Mathf.Abs(n.z), 1.7f), fold = 0.75f + 0.25f * Mathf.Sin(a * lobes);
                    c.Add(Color.white * ((0.26f + 0.74f * rim) * fold));
                    u.Add(new Vector2(0.5f, 0.5f));
                }
            for (int i = 0; i + 1 < line.Length; i++)
                for (int k = 0; k < sides; k++)
                {
                    int p = i * (sides + 1) + k, q = p + sides + 1;
                    t.AddRange(new[] { p, p + 1, q, q, p + 1, q + 1 });
                }
            var m = new Mesh { name = "membrane" };
            m.SetVertices(v); m.SetColors(c); m.SetUVs(0, u); m.SetTriangles(t, 0);
            m.RecalculateNormals(); m.RecalculateBounds();
            return m;
        }
    }

    /// <summary>On something dressed with meshes made for it alone: they go when it does.</summary>
    sealed class OwnMeshes : MonoBehaviour { void OnDestroy() => MeshKit.ReleaseOwned(gameObject); }

    /// <summary>
    /// Stage 36: an alien weapon as tall as a tower, two barbed prongs on an armoured yoke with a red core clawed into the
    /// fork. It sounds, and the whole ring shakes but for four still places; with each note they shift, and the core flares.
    /// Halved, its notes slide while they sound.
    /// </summary>
    public sealed class Resonator : KitBoss
    {
        static readonly Color Steel = new Color(0.34f, 0.37f, 0.48f), Dark = new Color(0.17f, 0.15f, 0.24f), Ice = new Color(0.3f, 0.85f, 1f), Red = new Color(1f, 0.1f, 0.06f), White = new Color(1f, 0.72f, 0.55f);
        const int Segments = 12;
        readonly Transform[] prongs = new Transform[2], arcs = new Transform[9];
        readonly Transform[,] plates = new Transform[2, Segments];
        readonly List<MeshRenderer> veins = new List<MeshRenderer>();
        Timed core;
        Transform halo, backlight;
        float ring, turn, turnTo;       // how hard the prongs are shaking; which way the fork leans

        protected override float Uptime => 0.46f;

        /// <summary>The middle of a prong, from its root to its tip: bowed out, then hooked in.</summary>
        static Vector3 Along(int s, float u, float r) => new Vector3((s * 2 - 1) * r * (0.15f * Mathf.Sin(u * 2.7f) - 0.2f * u * u * u * u), r * (0.02f + 1.52f * u), -0.35f * Mathf.Sin(u * 3f));

        protected override void Build()
        {
            Body.Radius = R * 0.6f;
            backlight = Around.Backlight(Hull, new Color(0.3f, 0.55f, 1f), 0.6f, R * 3.8f);
            Material steel = Smith.Plate(Steel, 2.4f, Ice * 0.5f), dark = Smith.Plate(Dark, 2f);
            BuildYoke(steel, dark);
            for (int s = 0; s < 2; s++)
            {
                float outward = s * 2 - 1;
                prongs[s] = Smith.Node(Hull, "Prong", new Vector3(R * 0.45f * outward, 0f, 0f));
                for (int i = 0; i < Segments; i++)
                {
                    // Plates lapped like scales, each flaring at its upper edge, a barb off the outside of every other one.
                    Transform seg = plates[s, i] = Smith.Node(prongs[s], "Segment");
                    float u = i / (float)Segments, v = (i + 1.25f) / Segments, w = R * (0.215f - 0.15f * u), d = 1.6f - 0.95f * u;
                    Vector3 a = Along(s, u, R), b = Along(s, Mathf.Min(1f, v), R);
                    var plate = new Sculpt();
                    if (i < Segments - 1) plate.Wedge(a, b, w * 0.82f, w * 1.14f, d * 0.85f, d);
                    else plate.Tube(new[] { a, Vector3.Lerp(a, b, 0.6f), b + new Vector3(-outward * R * 0.1f, R * 0.16f, -0.2f) }, new[] { w * 1.1f, w * 0.7f, 0f }, 6);
                    Forms.Put(seg, "Plate", plate, i % 2 == 0 ? dark : steel);
                    if (i % 2 == 1 && i < Segments - 1)
                        Forms.Put(seg, "Barb", new Sculpt().Thorn(b + new Vector3(outward * w * 0.7f, 0f, 0f), new Vector3(outward * R * (0.32f - 0.12f * u), R * 0.05f, 0f), new Vector3(0f, R * 0.24f, 0f), 0.58f - 0.24f * u), dark);
                    // The conductor down its inner face.
                    var vein = new Sculpt();
                    Vector3 inner = new Vector3(-outward * w * 0.5f, 0f, -d * 0.9f);
                    vein.Beam(Vector3.Lerp(a, b, 0.12f) + inner, Vector3.Lerp(a, b, 0.72f) + inner * 0.96f, 0.17f - 0.07f * u);
                    veins.Add(Forms.Put(seg, "Conductor", vein, Look.Glow(Ice, 1.2f)).GetComponent<MeshRenderer>());
                }
            }
            for (int i = 0; i < arcs.Length; i++) arcs[i] = MeshKit.Child(Hull, "Arc", MeshKit.Octa(0.12f, 0.5f, 0.12f), Look.Glow(Ice, 2.2f), Vector3.zero, Vector3.zero).transform;
            Heart("Core", 100, Red, R * 0.17f, -1.5f);
            halo = MeshKit.Child(Hull, "Flare", Look.HaloCard, Look.Halo(Red, 1.1f), new Vector3(0f, 0f, -1.1f), Vector3.zero, 1f).transform;     // on the hull: a hit would flash it with the core
            Guard(core = new Timed(1.4f), Core);
        }

        void BuildYoke(Material steel, Material dark)
        {
            Sculpt plate = new Sculpt(), under = new Sculpt(), lit = new Sculpt();
            const int n = 8;
            for (int k = 0; k < n; k++)              // the crook, in lapped plates
            {
                float a = Mathf.PI * (1f + k / (float)n), b = Mathf.PI * (1f + (k + 1.2f) / n), thick = 0.19f + 0.07f * Mathf.Sin((k + 0.5f) / n * Mathf.PI);
                (k % 2 == 0 ? plate : under).Wedge(Around.At(a, R * 0.5f), Around.At(b, R * 0.5f), R * thick, R * thick * 1.1f, 1.7f, 1.75f);
                lit.Beam(Around.At(a + 0.05f, R * 0.36f, -1.6f), Around.At(b - 0.12f, R * 0.36f, -1.6f), 0.16f);
            }
            for (int s = -1; s <= 1; s += 2)
            {
                // Vanes swept down off the yoke, and the claws that hold the core.
                under.Thorn(new Vector3(s * R * 0.5f, -R * 0.2f, 0.2f), new Vector3(s * R * 0.62f, -R * 0.1f, 0f), new Vector3(s * R * 0.12f, -R * 0.6f, 0f), 1.05f);
                under.Thorn(new Vector3(s * R * 0.34f, -R * 0.44f, 0.3f), new Vector3(s * R * 0.4f, -R * 0.24f, 0f), new Vector3(0f, -R * 0.55f, 0f), 0.85f);
                plate.Thorn(Around.At(-Mathf.PI * 0.5f + s * 0.85f, R * 0.38f, -1f), Around.At(-Mathf.PI * 0.5f + s * 0.85f, -R * 0.16f, -0.8f), new Vector3(s * R * 0.03f, R * 0.12f, 0f), 0.36f);
                plate.Thorn(new Vector3(s * R * 0.4f, R * 0.08f, -0.9f), new Vector3(-s * R * 0.16f, R * 0.06f, -0.6f), new Vector3(-s * R * 0.04f, -R * 0.02f, -0.3f), 0.3f);
            }
            for (int k = 0; k < 7; k++)              // the stem: a spine, to a point
            {
                float y = -R * (0.56f + 0.17f * k), w = R * (0.2f - 0.021f * k);
                (k % 2 == 0 ? plate : under).Wedge(new Vector3(0f, y, 0f), new Vector3(0f, y - R * 0.2f, 0f), w * 1.2f, w * 0.7f, 1f - 0.08f * k, 0.8f - 0.08f * k);
                for (int s = -1; s <= 1; s += 2) under.Thorn(new Vector3(s * w * 0.8f, y - R * 0.03f, 0f), new Vector3(s * R * (0.15f - 0.013f * k), -R * 0.02f, 0f), new Vector3(0f, -R * 0.1f, 0f), 0.24f - 0.02f * k);
                lit.Box(new Vector3(0f, y - R * 0.09f, -0.93f + 0.08f * k), new Vector3(0.13f, R * 0.08f, 0.1f));
            }
            plate.Tube(new[] { new Vector3(0f, -R * 1.72f, 0f), new Vector3(0f, -R * 2.05f, 0f) }, new[] { R * 0.045f, 0f }, 6);
            Forms.Put(Hull, "Yoke", plate, steel);
            Forms.Put(Hull, "Frame", under, dark);
            veins.Add(Forms.Put(Hull, "Conductor", lit, Look.Glow(Ice, 1.2f)).GetComponent<MeshRenderer>());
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
                core.Show(1.35f);
                AudioHub.I.Play(Sfx.Warning, 0.55f, 0.4f + 0.06f * i);
                yield return Until(Put(Hum.Create(G.HazardRoot, still, warn, hold, Halved ? way * 0.7f : 0f, Ice)), warn + hold + 0.12f, warn);
                way = -way;
            }
            turnTo = 0f;
            // The discharge goes out as a crown with two ways through, and splinters after it.
            Warn();
            ring = 1f;
            Wave(Ice, 0.8f, 0.8f, 0.5f, G.Player.Angle + 0.9f, G.Player.Angle + 0.9f + Mathf.PI);
            core.Show(2.2f);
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

        protected override void OnLit(Part p, bool open) { if (open) AudioHub.I.Play(Sfx.PowerUp, 0.4f, 0.6f); }
        protected override void OnHalved() => Heat(Red, 1.5f);
        void Heat(Color c, float glow)
        {
            foreach (MeshRenderer v in veins) if (v != null) v.sharedMaterial = Look.Glow(c, glow);
            foreach (Transform a in arcs) a.GetComponent<MeshRenderer>().sharedMaterial = Look.Glow(c, 2.2f);
        }

        protected override IEnumerator HalfTime()
        {
            Warn();
            for (float t = 0f; t < 1.1f; t += Time.deltaTime) { ring = 1.6f; Juice.I.Shake(0.03f); yield return null; }
        }

        protected override void Pose(float dt)
        {
            if (State != St.Dying)
            {
                CoreOpen = core.Open(Core);
                ring = Mathf.MoveTowards(ring, 0.12f, dt * 0.9f);
                turn = Mathf.Lerp(turn, turnTo, 1f - Mathf.Exp(-dt * 6f));
                Spin = turn;
            }
            Around.Fade(backlight, CurrentZ - Z);
            for (int s = 0; s < 2; s++) prongs[s].localRotation = Quaternion.Euler(0f, 0f, (s == 0 ? 1f : -1f) * 5f * ring * Mathf.Sin(Time.time * 55f));
            float size = R * (CoreOpen ? 1.5f + 0.25f * Mathf.Sin(Time.time * 20f) : 0.4f);
            halo.localScale = Vector3.Lerp(halo.localScale, Vector3.one * size, 1f - Mathf.Exp(-dt * 12f));
            Discharge();
        }

        /// <summary>While it sounds, current jumps between the prongs, running up the gap.</summary>
        void Discharge()
        {
            bool on = State != St.Intro && ring > 0.45f && Mathf.PerlinNoise(Time.time * 17f, 2f) > 0.34f;
            float u = 0.2f + 0.72f * Mathf.Repeat(Time.time * 1.3f, 1f);
            Vector3 from = Along(0, u, R) + Vector3.left * R * 0.42f + Vector3.back, to = Along(1, u, R) + Vector3.right * R * 0.42f + Vector3.back, was = from;
            for (int i = 0; i < arcs.Length; i++)
            {
                if (arcs[i].gameObject.activeSelf != on) arcs[i].gameObject.SetActive(on);
                if (!on) continue;
                Vector3 next = Vector3.Lerp(from, to, (i + 1f) / arcs.Length);
                if (i < arcs.Length - 1) next += new Vector3(0f, Random.Range(-0.8f, 0.8f), Random.Range(-0.4f, 0.4f));
                arcs[i].localPosition = (was + next) * 0.5f;
                arcs[i].localRotation = Quaternion.FromToRotation(Vector3.up, next - was);
                arcs[i].localScale = new Vector3(1f, (next - was).magnitude * 1.1f, 1f);
                was = next;
            }
        }

        /// <summary>It climbs to a note it cannot survive: stands upright, burns white, and shakes itself to pieces from the tips down.</summary>
        protected override IEnumerator Die()
        {
            float lean = Spin;
            MeshRenderer lamp = Core.T.GetComponentInChildren<MeshRenderer>();
            Heat(White, 1.9f);
            lamp.sharedMaterial = Look.Glow(White, 2.4f);
            for (float t = 0f, next = 0f; t < 2f; t += Time.deltaTime)
            {
                Spin = Mathf.Lerp(lean, 0f, Tunnel.EaseInOut(t));
                ring = 0.4f + t * 0.7f;
                Juice.I.Shake(0.02f + 0.03f * t);
                if (t >= next)
                {
                    next += 0.22f;
                    AudioHub.I.Play(Sfx.Warning, 0.6f, 0.5f + 0.5f * t);
                    Vfx.I.Fireball(plates[Random.Range(0, 2), Random.Range(0, Segments)].GetChild(0).GetComponent<MeshRenderer>().bounds.center, 0.7f, Red);
                }
                yield return null;
            }
            for (int i = Segments - 1; i >= 0; i--)
            {
                for (int s = 0; s < 2; s++)
                {
                    Vector3 at = plates[s, i].GetChild(0).GetComponent<MeshRenderer>().bounds.center;
                    if (i % 2 == s) Vfx.I.Fireball(at, 1.1f + 0.05f * (Segments - i), i % 3 == 0 ? Red : White);
                    Breakup.I.Wreck(plates[s, i], at + new Vector3(s == 0 ? 0.6f : -0.6f, -0.5f, 0f), new Vector3(0f, 2f, 0f), 1f, 1.9f, 0.35f, 7, 0.8f);
                }
                AudioHub.I.Play(i % 3 == 0 ? Sfx.BigBoom : Sfx.Boom, 0.6f, 1.25f - 0.05f * i);
                Juice.I.Shake(0.2f);
                yield return Wait(0.11f);
            }
            yield return Wait(0.25f);
            halo.gameObject.SetActive(false);
            backlight.gameObject.SetActive(false);
            Blast(6.5f);
        }
    }

    /// <summary>
    /// The Resonator's note on the ring: a standing wave. It shakes hardest half way between its four still places and not at
    /// all in them; what shakes is solid. With a slide, the still places move while it sounds.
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
    /// Stage 37: a slender silver predator with eight needle legs, its body wound with blue light, hung on one thread. It ties
    /// a web across the tunnel, knot by knot, stabbing at you with a leg as it goes; shoot a knot and that corner comes loose.
    /// Then it draws what is left tight, through the ring, and hangs from its thread to rest.
    /// </summary>
    public sealed class Weaver : KitBoss
    {
        static readonly Color Silver = new Color(0.42f, 0.46f, 0.52f), Dark = new Color(0.13f, 0.15f, 0.21f), Blue = new Color(0.12f, 0.55f, 1f), Gold = new Color(1f, 0.6f, 0.1f), Eyes = new Color(1f, 0.16f, 0.12f);
        const float Down = -Mathf.PI * 0.5f;
        readonly Transform[] thighs = new Transform[8], shins = new Transform[8];
        readonly List<MeshRenderer> windings = new List<MeshRenderer>();
        Transform creature, thread, backlight, jaws;
        MeshRenderer threadR;
        Timed resting;
        float busy, sway;
        KillWeb web;

        protected override Surface Made => Surface.Hide;
        protected override float Uptime => 0.24f;
        protected override bool HullTurns => false;

        protected override void Build()
        {
            Body.Radius = R * 0.48f;
            backlight = Around.Backlight(Hull, new Color(0.15f, 0.5f, 0.9f), 0.45f, R * 3.6f);
            creature = Smith.Node(Hull, "Creature");
            creature.localScale = Vector3.one * 1.22f;
            BuildTrunk();
            BuildLegs();
            threadR = MeshKit.Child(Hull, "Thread", MeshKit.Box(new Vector3(0.1f, 1f, 0.1f)), Look.Glow(Blue, 1.2f), Vector3.zero, Vector3.zero).GetComponent<MeshRenderer>();
            thread = threadR.transform;
            Heart("Gland", 100, Gold, R * 0.16f, -1.7f);
            Guard(resting = new Timed(3.6f), Core);
        }

        void BuildTrunk()
        {
            Sculpt flesh = new Sculpt(), plate = new Sculpt(), eyes = new Sculpt();
            // A long abdomen drawn out to the spinneret, a pinched waist, a hunched thorax, the head slung low.
            flesh.Tube(new[] { new Vector3(0f, R * 0.78f, 0.3f), new Vector3(0f, R * 0.6f, 0.2f), new Vector3(0f, R * 0.4f, 0f), new Vector3(0f, R * 0.16f, 0f), new Vector3(0f, -R * 0.06f, 0f), new Vector3(0f, -R * 0.16f, 0f), new Vector3(0f, -R * 0.3f, -0.1f), new Vector3(0f, -R * 0.44f, -0.4f), new Vector3(0f, -R * 0.58f, -0.8f) },
                new[] { R * 0.02f, R * 0.09f, R * 0.165f, R * 0.19f, R * 0.12f, R * 0.075f, R * 0.15f, R * 0.11f, R * 0.05f }, 10);
            for (int k = 0; k < 6; k++)              // armour down both flanks, lapped, with its edges standing out
            {
                float y = R * (0.6f - 0.125f * k), w = R * (0.1f + 0.1f * Mathf.Sin(Mathf.Clamp01((k + 0.6f) / 5f) * 2.6f));
                for (int s = -1; s <= 1; s += 2)
                {
                    plate.Wedge(new Vector3(s * w * 0.45f, y + R * 0.05f, -w * 0.62f), new Vector3(s * w * 1.12f, y - R * 0.07f, -w * 0.12f), R * 0.05f, R * 0.035f, 0.34f, 0.22f);
                    plate.Thorn(new Vector3(s * w * 1.02f, y - R * 0.05f, -0.1f), new Vector3(s * R * 0.09f, -R * 0.03f, 0f), new Vector3(0f, R * 0.07f, 0f), 0.16f);
                }
                // Between them, the light it is wound with.
                var wind = new Sculpt();
                var p = new Vector3[7]; var r = new float[7];
                for (int i = 0; i < 7; i++) { float a = (i - 3) * 0.42f; p[i] = new Vector3(Mathf.Sin(a) * w * 1.02f, y - R * 0.02f + i * R * 0.012f, -Mathf.Cos(a) * w * 1.04f); r[i] = 0.1f * Mathf.Sin((i + 0.6f) / 7.2f * Mathf.PI); }
                r[6] = 0f;
                wind.Tube(p, r, 4);
                windings.Add(Forms.Put(creature, "Winding", wind, Look.Glow(k % 2 == 0 ? Blue : new Color(0.3f, 0.75f, 1f), 1.5f)).GetComponent<MeshRenderer>());
            }
            plate.Lump(new Vector3(0f, -R * 0.28f, -R * 0.09f), new Vector3(R * 0.14f, R * 0.13f, R * 0.1f), Quaternion.identity, 0.05f, 8, 5);         // the carapace
            plate.Wedge(new Vector3(0f, -R * 0.38f, -R * 0.12f), new Vector3(0f, -R * 0.62f, -R * 0.17f), R * 0.12f, R * 0.055f, 0.6f, 0.4f);            // the skull
            for (int i = 0; i < 8; i++)
            {
                float s = i % 2 * 2 - 1, row = i / 2;
                eyes.Lump(new Vector3(s * R * (0.03f + 0.014f * row), -R * (0.56f - 0.05f * row), -R * 0.17f - 0.42f + 0.03f * row), Vector3.one * (0.17f - 0.025f * row), Quaternion.identity, 0f, 6, 4);
            }
            jaws = Smith.Node(creature, "Jaws", new Vector3(0f, -R * 0.58f, -R * 0.16f));
            jaws.localScale = Vector3.one * 1.45f;
            for (int s = -1; s <= 1; s += 2)
            {
                Transform j = Smith.Node(jaws, "Fang", new Vector3(s * R * 0.045f, 0f, 0f));
                Forms.Put(j, "Fang", new Sculpt().Tube(new[] { Vector3.zero, new Vector3(s * R * 0.075f, -R * 0.07f, -0.25f), new Vector3(s * R * 0.06f, -R * 0.17f, -0.4f), new Vector3(-s * R * 0.01f, -R * 0.26f, -0.4f) }, new[] { 0.3f, 0.26f, 0.15f, 0f }, 6), Smith.Hide(Silver * 1.2f));
            }
            Forms.Put(creature, "Flesh", flesh, Smith.Hide(Dark * 1.3f));
            Forms.Put(creature, "Armour", plate, Smith.Plate(Silver, 1.8f));
            Forms.Put(creature, "Eyes", eyes, Look.Glow(Eyes, 1.9f));
        }

        void BuildLegs()
        {
            // One leg, made once: a barbed thigh along x, a knee, and a needle that runs out to nothing.
            Sculpt thigh = new Sculpt(), guard = new Sculpt(), needle = new Sculpt(), edge = new Sculpt();
            float t = R * 0.62f, n = R * 1.08f;
            thigh.Tube(new[] { Vector3.zero, new Vector3(t * 0.2f, 0.1f, 0f), new Vector3(t * 0.6f, 0.12f, 0f), new Vector3(t, 0f, 0f) }, new[] { 0.2f, 0.3f, 0.22f, 0.15f }, 7);
            guard.Wedge(new Vector3(t * 0.12f, 0.28f, -0.1f), new Vector3(t * 0.82f, 0.24f, -0.1f), 0.2f, 0.12f, 0.3f, 0.2f);
            for (int k = 0; k < 3; k++) guard.Thorn(new Vector3(t * (0.25f + 0.24f * k), 0.35f, 0f), new Vector3(0.3f, 0.45f, 0f), new Vector3(0.28f, 0.05f, 0f), 0.11f);
            needle.Lump(Vector3.zero, new Vector3(0.36f, 0.32f, 0.36f), Quaternion.identity, 0.08f, 7, 5);
            needle.Tube(new[] { Vector3.zero, new Vector3(n * 0.12f, 0.1f, 0f), new Vector3(n * 0.42f, 0.14f, 0f), new Vector3(n * 0.75f, 0.06f, 0f), new Vector3(n, -0.12f, 0f) }, new[] { 0.2f, 0.27f, 0.17f, 0.085f, 0f }, 6);
            for (int k = 0; k < 4; k++) needle.Thorn(new Vector3(n * (0.2f + 0.13f * k), 0.22f - 0.03f * k, 0f), new Vector3(0.34f, 0.3f, 0f), new Vector3(0.22f, 0f, 0f), 0.08f);
            edge.Tube(new[] { new Vector3(n * 0.14f, -0.12f, -0.2f), new Vector3(n * 0.42f, -0.03f, -0.15f), new Vector3(n * 0.72f, 0f, -0.06f) }, new[] { 0.03f, 0.045f, 0f }, 4);
            Mesh thighM = thigh.Done("thigh"), guardM = guard.Done("greave"), needleM = needle.Done("needle"), edgeM = edge.Done("leg light");
            Material dark = Smith.Hide(Dark * 1.5f), silver = Smith.Plate(Silver * 1.15f, 1.6f);
            for (int i = 0; i < 8; i++)
            {
                float side = i < 4 ? 1f : -1f;
                thighs[i] = Smith.Node(creature, "Leg", new Vector3(side * R * 0.1f, R * (0.0f - 0.1f * (i % 4)), 0.05f));
                MeshKit.Child(thighs[i], "Thigh", thighM, dark, Vector3.zero, Vector3.zero);
                MeshKit.Child(thighs[i], "Greave", guardM, silver, Vector3.zero, Vector3.zero);
                shins[i] = Smith.Node(thighs[i], "Shin", new Vector3(t, 0f, 0f));
                MeshKit.Child(shins[i], "Needle", needleM, silver, Vector3.zero, Vector3.zero);
                windings.Add(MeshKit.Child(shins[i], "Light", edgeM, Look.Glow(Blue, 1.5f), Vector3.zero, Vector3.zero).GetComponent<MeshRenderer>());
            }
        }

        protected override IEnumerator Round()
        {
            int knots = Halved ? 7 : 6, skip = Halved ? 3 : 2;
            float every = Halved ? 0.5f : 0.62f, first = G.Player.Angle;
            web = KillWeb.Create(G.HazardRoot, knots, first, Halved ? 0.3f : 0f, every, 1.5f, Blue);
            G.AddHazard(web);
            // From corner to corner, tying each one off; every other knot it stabs at you as well.
            int k = 0;
            for (int i = 0; i < knots; i++)
            {
                busy = 1f;
                StartCoroutine(Glide(every * 0.9f, first + k * Tunnel.TwoPi / knots, 0.4f, Z));
                if (i % 2 == 0) G.AddHazard(NeedleStab.Create(G.HazardRoot, G.Player.Angle, 1f, 0.4f));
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
            if (open) AudioHub.I.Play(Sfx.PowerUp, 0.5f, 0.6f);
        }

        protected override void OnHalved() { foreach (MeshRenderer r in windings) if (r != null) r.sharedMaterial = Look.Glow(new Color(0.75f, 0.12f, 1f), 1.6f); }

        protected override void Pose(float dt)
        {
            Around.Fade(backlight, CurrentZ - Z);
            if (State == St.Dying) { sway += dt * 7f; PoseLegs(); return; }
            CoreOpen = resting.Open(Core);
            busy = Mathf.MoveTowards(busy, 0f, dt * 1.2f);
            sway += dt * (1.2f + 9f * busy);
            creature.localRotation = Quaternion.Euler(0f, 0f, (CoreOpen ? 12f : 5f) * Mathf.Sin(sway * 0.6f));
            PoseLegs();
            Hang(CentrePos + new Vector3(0f, R * 0.85f, 0f), 16f);
        }

        void Hang(Vector3 from, float top)
        {
            // The thread runs up to a place above the middle of the tunnel, so it leans as the body swings.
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
            for (int s = 0; s < 2; s++) jaws.GetChild(s).localRotation = Quaternion.Euler(0f, 0f, (s * 2 - 1) * (8f + 9f * Mathf.Sin(sway * 1.3f)));
        }

        /// <summary>It drops the length of its thread and is caught, its legs blown off one by one; the thread parts, it falls and
        /// bursts, and the whole web comes down after it.</summary>
        protected override IEnumerator Die()
        {
            Vector3 start = CentrePos;
            float top = 16f, y = 0f;
            int lost = 0;
            for (float t = 0f; t < 1.9f; t += Time.deltaTime)
            {
                y = t < 0.45f ? 5f * t * t / 0.2f : 5f + 1.3f * Mathf.Exp(-(t - 0.45f) * 3f) * Mathf.Sin((t - 0.45f) * 14f);
                Put(start, y);
                Hang(CentrePos + new Vector3(0f, R * 0.85f, 0f), top);
                if (lost < 5 && t > 0.35f + 0.28f * lost)
                {
                    Transform leg = thighs[lost * 3 % 8];
                    Vector3 at = shins[lost * 3 % 8].position;
                    Vfx.I.Fireball(at, 1.2f, Blue);
                    Vfx.I.Fireball(leg.position, 0.8f, Gold);
                    Breakup.I.Wreck(leg, CentrePos, Vector3.down * 2f, 1.1f, 1.7f, 0.5f, 10, 0.7f);
                    AudioHub.I.Play(Sfx.Boom, 0.7f, 0.7f + 0.1f * lost);
                    Juice.I.Shake(0.25f);
                    lost++;
                }
                yield return null;
            }
            AudioHub.I.Play(Sfx.Flick, 1f, 0.7f);
            Effects.I.Sparks(CentrePos + Vector3.up * R * 0.8f, Color.white, 14);
            thread.gameObject.SetActive(false);
            float fell = 0f;
            for (float t = 0f; t < 0.62f; t += Time.deltaTime)
            {
                fell += (4f + 20f * t) * Time.deltaTime;
                Put(start, y + fell);
                creature.localRotation = Quaternion.Euler(0f, 0f, 70f * t);
                yield return null;
            }
            Vector3 burst = CentrePos;
            for (int i = 0; i < 5; i++) Vfx.I.Fireball(burst + (Vector3)(Random.insideUnitCircle * R * 0.6f), i == 0 ? 3.6f : 1.8f, i % 2 == 0 ? Gold : Blue);
            Effects.I.Burst(burst, Blue, 3.6f, 22, false);
            backlight.gameObject.SetActive(false);
            Core.T.gameObject.SetActive(false);
            Breakup.I.Wreck(Hull, burst, Vector3.zero, 1.7f, 2.1f, 0.5f, 90, 0.8f);
            AudioHub.I.Play(Sfx.BigBoom, 1f, 0.7f);
            Juice.I.Shake(0.9f);
            Juice.I.Flash(new Color(0.5f, 0.75f, 1f), 0.4f);
            Juice.I.HitStop(0.1f);
            yield return Fall(start.z + 1f);
        }

        /// <summary>The web it hung there comes down: torn strands from side to side, each running out to a point.</summary>
        IEnumerator Fall(float z)
        {
            var torn = new List<Transform>();
            for (int i = 0; i < 30; i++)
            {
                Transform s = NewNode("Torn Strand");
                float h = 11f + 10f * Forms.Hash(i, 4), side = Forms.Hash(i, 5) - 0.5f;
                var rope = new Sculpt();
                rope.Tube(new[] { Vector3.zero, new Vector3(side, -h * 0.35f, 0f), new Vector3(side * 0.4f, -h * 0.7f, 0f), new Vector3(side * 1.6f, -h, 0f) }, new[] { 0f, 0.055f, 0.045f, 0f }, 4);
                for (int k = 1; k < 4; k++) rope.Tube(new[] { new Vector3(side * 0.8f, -h * 0.2f * k, 0f), new Vector3(side + (k % 2 * 2 - 1) * 1.5f, -h * 0.2f * k - 1.1f, 0f) }, new[] { 0.035f, 0f }, 3);
                Forms.Put(s, "Silk", rope, Look.Glow(i % 3 == 0 ? Blue : new Color(0.55f, 0.7f, 0.85f), 0.9f));
                s.position = new Vector3(0f, 60f, z);
                torn.Add(s);
            }
            for (float t = 0f; t < 3f; t += Time.deltaTime)
            {
                for (int i = 0; i < torn.Count; i++)
                {
                    float u = (i - 14.5f) / 14.5f, drop = Mathf.Max(0f, t - 0.35f * Forms.Hash(i, 9));
                    torn[i].position = new Vector3(u * 16f * (1f - 0.12f * drop) + 0.5f * Mathf.Sin(t * 2.4f + i), 32f - 9f * drop - 4.5f * drop * drop, z + 2f * Forms.Hash(i, 2));
                    torn[i].rotation = Quaternion.Euler(0f, 0f, u * 14f + 5f * Mathf.Sin(t * 2f + i * 0.5f));
                }
                yield return null;
            }
            foreach (Transform s in torn) s.gameObject.SetActive(false);        // all of it is below the screen by now
        }

        void Put(Vector3 start, float down)
        {
            Vector3 at = start + Vector3.down * down;
            BodyAngle = Tunnel.AngleOf(at);
            BodyOut = new Vector2(at.x, at.y).magnitude / Tunnel.ConeRadius(CurrentZ);
        }
    }

    /// <summary>One stab: a needle leg as long as the ship's half of the tunnel, held back outside the ring while it takes aim,
    /// then put straight through.</summary>
    public sealed class NeedleStab : Standing
    {
        const float Half = 0.13f;
        float angle;
        Transform needle;
        MeshRenderer mark;

        public static NeedleStab Create(Transform parent, float angle, float warn, float hold)
        {
            NeedleStab s = New<NeedleStab>(parent, "Needle Stab", warn, hold, true);
            s.angle = Tunnel.Wrap(angle);
            s.needle = Smith.Node(s.transform, "Needle");
            s.needle.localRotation = Quaternion.Euler(0f, 0f, angle * Mathf.Rad2Deg);
            // Its point is at the node, its knee away outside, and the limb it is driven by runs off beyond.
            Sculpt shaft = new Sculpt(), limb = new Sculpt(), hot = new Sculpt();
            shaft.Tube(new[] { Vector3.zero, new Vector3(3.5f, 0f, 0f), new Vector3(8f, 0f, 0f), new Vector3(11.5f, 0f, 0f), new Vector3(13.4f, 0f, 0f) }, new[] { 0f, 0.36f, 0.72f, 0.95f, 0.7f }, 7);
            for (int k = 0; k < 4; k++) for (int e = -1; e <= 1; e += 2) shaft.Thorn(new Vector3(6.2f + 1.7f * k, e * (0.45f + 0.09f * k), 0f), new Vector3(1.1f, e * 0.55f, 0f), new Vector3(0.7f, 0f, 0f), 0.2f);
            limb.Lump(new Vector3(13.7f, 0f, 0f), new Vector3(1.3f, 1.2f, 1.2f), Quaternion.identity, 0.08f, 8, 5);
            limb.Tube(new[] { new Vector3(13.7f, 0f, 0f), new Vector3(18f, 0.6f, 1f), new Vector3(27f, 1.2f, 3f), new Vector3(40f, 0f, 6f) }, new[] { 0.7f, 1.1f, 0.9f, 0.6f }, 7);
            for (int e = -1; e <= 1; e += 2) hot.Tube(new[] { new Vector3(0.6f, e * 0.08f, -0.2f), new Vector3(7f, e * 0.62f, -0.4f), new Vector3(12.6f, e * 0.92f, -0.45f) }, new[] { 0.03f, 0.08f, 0f }, 4);
            Forms.Put(s.needle, "Shaft", shaft, Smith.Plate(new Color(0.46f, 0.5f, 0.57f), 2.2f));
            Forms.Put(s.needle, "Limb", limb, Smith.Hide(new Color(0.2f, 0.23f, 0.32f)));
            Forms.Put(s.needle, "Edge", hot, Look.Glow(new Color(1f, 0.14f, 0.14f), 2.4f));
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
    /// The Weaver's web. Its knots are tied one after another, ahead of the ring; opposite an uncut knot the ship is caught
    /// up and flies slow. When it is done it reddens and is drawn tight, back through the ring: an uncut knot, and every
    /// strand between two of them, kills. Shoot a knot and it is gone.
    /// </summary>
    public sealed class KillWeb : Hazard
    {
        const float Ahead = 6.5f, Pull = 30f, Share = 0.45f;
        sealed class Knot { public float Angle, Born; public int Hp = 12; public Transform T; public MeshRenderer R; public bool Up => Hp > 0; }
        sealed class Strand { public Knot A, B; public Transform T; public MeshRenderer R; }

        readonly List<Knot> knots = new List<Knot>();
        readonly List<Strand> strands = new List<Strand>();
        float age, done, half, turn, z = Ahead, was;
        bool known, tight, snapped;
        Color color;

        public static KillWeb Create(Transform parent, int count, float first, float turn, float every, float wait, Color color)
        {
            var go = new GameObject("Kill Web");
            go.transform.SetParent(parent, false);
            var w = go.AddComponent<KillWeb>();
            w.turn = turn; w.color = color; w.done = count * every + wait; w.half = count > 6 ? 0.23f : 0.27f;
            int skip = count > 6 ? 3 : 2, k = 0;
            Mesh grapnel = Grapnel();
            for (int i = 0; i < count; i++)
            {
                var n = new Knot { Angle = first + k * Tunnel.TwoPi / count, Born = i * every + 0.2f };
                n.T = Smith.Node(go.transform, "Knot");
                n.R = MeshKit.Child(n.T, "Knot", MeshKit.Ico(0.36f, 1), Look.Glow(color, 1.7f), new Vector3(0f, 0f, -0.25f), Vector3.zero).GetComponent<MeshRenderer>();
                MeshKit.Child(n.T, "Grapnel", grapnel, Smith.Plate(new Color(0.16f, 0.18f, 0.24f), 1.4f), Vector3.zero, Vector3.zero);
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

        /// <summary>What a knot is hung on: a clamp: a heavy collar on four jointed legs, each ending in a spike.</summary>
        static Mesh Grapnel()
        {
            var s = new Sculpt();
            for (int k = 0; k < 6; k++) s.Beam(Around.At(k * Mathf.PI / 3f, 0.52f), Around.At((k + 1) * Mathf.PI / 3f, 0.52f), 0.28f);
            for (int k = 0; k < 4; k++)
            {
                float a = (k + 0.5f) * Mathf.PI * 0.5f;
                Vector3 knee = Around.At(a, 0.98f, -0.3f);
                s.Beam(Around.At(a, 0.5f), knee, 0.2f);
                s.Tube(new[] { knee, Around.At(a, 1.2f, 0.05f), Around.At(a, 1.35f, 0.6f) }, new[] { 0.15f, 0.11f, 0f }, 5);
            }
            return s.Done("grapnel");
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
                Vfx.I.Fireball(n.T.position, 0.8f, color);
                AudioHub.I.Play(Sfx.Flick, 0.9f, 1.4f);
                game.AddScore(200, n.T.position);
                return true;
            }
            return false;
        }

        void OnDestroy() => MeshKit.ReleaseOwned(gameObject);
    }

    /// <summary>
    /// Stage 39: an alien siege engine driven by the wind: a toothed wheel, a turbine at its hub, twelve open barrels round
    /// the rim and a straining pressure chamber beneath. It fires in sequence round the ring, low to high, each barrel a solid
    /// column of air; at the top the wheel sticks and the chamber gapes. Once that has burst it fires from both sides at
    /// once, and the hub is what is open while it is stuck.
    /// </summary>
    public sealed class Howler : KitBoss
    {
        static readonly Color Iron = new Color(0.3f, 0.28f, 0.36f), DarkIron = new Color(0.14f, 0.12f, 0.17f), Bronze = new Color(0.3f, 0.2f, 0.17f), Air = new Color(0.74f, 0.7f, 0.9f), Seam = new Color(1f, 0.55f, 0.08f);
        const float Beneath = -Mathf.PI * 0.5f, Step = Tunnel.TwoPi / 12f;
        readonly Transform[] barrels = new Transform[12], shells = new Transform[5];
        readonly MeshRenderer[] mouths = new MeshRenderer[12], jackets = new MeshRenderer[12];
        readonly float[] blown = new float[12];
        readonly bool[] gone = new bool[12];
        Transform wheel, turbine, backlight;
        Part chamber;
        Timed stuck;
        float turning = 70f, breath, at;
        int rounds;

        protected override float Uptime => 0.27f;
        protected override bool HullTurns => false;

        static float BarrelAngle(int i) => Mathf.PI - i * Step;

        protected override void Build()
        {
            Body.Radius = R * 0.72f;
            backlight = Around.Backlight(Hull, new Color(0.9f, 0.4f, 0.6f), 0.26f, R * 3.6f);
            BuildWheel();
            BuildBarrels();
            // Mains from the chamber up to the hub, standing still behind the wheel.
            var mains = new Sculpt();
            for (int s = -1; s <= 1; s += 2)
            {
                mains.Tube(new[] { new Vector3(s * R * 0.16f, -R * 0.74f, 0.9f), new Vector3(s * R * 0.3f, -R * 0.46f, 1.1f), new Vector3(s * R * 0.2f, -R * 0.12f, 1f), new Vector3(0f, 0f, 0.8f) }, new[] { 0.42f, 0.4f, 0.36f, 0.3f }, 7);
                mains.Tube(new[] { new Vector3(s * R * 0.3f, -R * 0.8f, 0.8f), new Vector3(s * R * 0.62f, -R * 0.56f, 1.2f), new Vector3(s * R * 0.7f, -R * 0.1f, 1.1f), new Vector3(s * R * 0.5f, R * 0.2f, 1f) }, new[] { 0.3f, 0.3f, 0.26f, 0.2f }, 6);
            }
            Forms.Put(Hull, "Mains", mains, Smith.Plate(DarkIron * 1.2f, 1.8f));
            BuildChamber();
            Heart("Hub", 60, Seam, R * 0.16f, -2.1f);
            Guard(stuck = new Timed(4f), chamber, Core);
        }

        void BuildWheel()
        {
            wheel = NewNode("Wheel");
            Sculpt rim = new Sculpt(), truss = new Sculpt(), teeth = new Sculpt();
            const int n = 24;
            for (int k = 0; k < n; k++)
            {
                float a = k * Tunnel.TwoPi / n, b = (k + 1.06f) * Tunnel.TwoPi / n;
                rim.Wedge(Around.At(a, R * 0.58f), Around.At(b, R * 0.58f), R * (k % 2 == 0 ? 0.085f : 0.065f), R * (k % 2 == 0 ? 0.085f : 0.065f), 0.95f, 0.95f);
                if (k % 2 == 0) teeth.Thorn(Around.At(a + 0.12f, R * 0.6f, 0.7f), Around.At(a + 0.12f, R * 0.46f, 0.4f), Around.At(a + 0.12f - Mathf.PI * 0.5f, R * 0.24f), 0.62f);       // raked back, like a saw's
            }
            for (int k = 0; k < 6; k++)              // paired girders, braced
            {
                float a = k * Mathf.PI / 3f, c = 0.13f;
                truss.Beam(Around.At(a - c, R * 0.2f, 0.3f), Around.At(a - c * 0.5f, R * 0.54f, 0.2f), 0.34f).Beam(Around.At(a + c, R * 0.2f, 0.3f), Around.At(a + c * 0.5f, R * 0.54f, 0.2f), 0.34f);
                truss.Beam(Around.At(a - c * 0.8f, R * 0.3f, 0.1f), Around.At(a + c * 0.6f, R * 0.42f, 0.1f), 0.2f).Beam(Around.At(a + c * 0.6f, R * 0.42f, 0.1f), Around.At(a - c * 0.4f, R * 0.52f, 0.1f), 0.2f);
            }
            Forms.Put(wheel, "Rim", rim, Smith.Plate(Iron, 2.2f));
            Forms.Put(wheel, "Girders", truss, Smith.Plate(DarkIron * 1.5f, 1.6f));
            Forms.Put(wheel, "Teeth", teeth, Smith.Plate(Bronze, 1.6f));
            // The turbine the wind drives: seven swept blades round an armoured boss.
            turbine = NewNode("Turbine");
            Sculpt blades = new Sculpt(), boss = new Sculpt();
            for (int k = 0; k < 7; k++)
            {
                float a = k * Tunnel.TwoPi / 7f;
                Vector3 On(float u, float lead) => Around.At(a + 0.75f * u * u + lead, R * (0.17f + 0.32f * u), -1.35f + (lead > 0f ? 0.45f : -0.25f) * (1f - 0.5f * u));
                for (int i = 0; i < 4; i++)
                {
                    float u = i / 4f, v = (i + 1) / 4f, wu = 0.3f * (1f - 0.55f * u), wv = i == 3 ? 0.02f : 0.3f * (1f - 0.55f * v);
                    blades.Sheet(On(u, -wu * 0.5f), On(v, -wv * 0.5f), On(v, wv), On(u, wu));
                    blades.Beam(On(u, -wu * 0.5f), On(v, -wv * 0.5f), 0.16f * (1f - 0.6f * u));
                }
            }
            for (int k = 0; k < 9; k++) boss.Wedge(Around.At(k * Tunnel.TwoPi / 9f, R * 0.19f, -1f), Around.At((k + 1.1f) * Tunnel.TwoPi / 9f, R * 0.19f, -1f), R * 0.05f, R * 0.04f, 0.75f, 0.7f);
            Forms.Put(turbine, "Blades", blades, Smith.Plate(new Color(0.46f, 0.44f, 0.54f), 1.5f));
            Forms.Put(turbine, "Collar", boss, Smith.Plate(Bronze * 0.9f, 1.4f));
        }

        void BuildBarrels()
        {
            for (int i = 0; i < 12; i++)
            {
                // The lower its note, the longer the barrel; each leans out at you, hooped and clawed, its bore open.
                float len = R * (0.74f - 0.034f * i);
                Transform b = barrels[i] = NewNode("Barrel");
                b.localRotation = Quaternion.Euler(0f, 0f, BarrelAngle(i) * Mathf.Rad2Deg);
                Transform gun = Smith.Node(b, "Gun", new Vector3(R * 0.6f, 0f, 0.3f));
                gun.localRotation = Quaternion.Euler(0f, 36f, 0f);
                Sculpt tube = new Sculpt(), hoops = new Sculpt(), claws = new Sculpt();
                tube.Tube(new[] { new Vector3(-0.7f, 0f, 0f), new Vector3(0.2f, 0f, 0f), new Vector3(1.1f, 0f, 0f), new Vector3(len * 0.6f, 0f, 0f), new Vector3(len - 0.9f, 0f, 0f), new Vector3(len - 0.5f, 0f, 0f), new Vector3(len, 0f, 0f) }, new[] { 0.7f, 1.02f, 0.92f, 0.7f, 0.62f, 0.94f, 1f }, 10);
                for (int k = 0; k < 4; k++) { float x = Mathf.Lerp(0.5f, len - 1.2f, k / 3f), r = Mathf.Lerp(1.12f, 0.78f, k / 3f); hoops.Tube(new[] { new Vector3(x - 0.16f, 0f, 0f), new Vector3(x - 0.08f, 0f, 0f), new Vector3(x + 0.08f, 0f, 0f), new Vector3(x + 0.16f, 0f, 0f) }, new[] { r * 0.86f, r, r, r * 0.86f }, 10); }
                for (int s = -1; s <= 1; s += 2) hoops.Beam(new Vector3(0.4f, s * 0.86f, -0.5f), new Vector3(len - 0.8f, s * 0.6f, -0.42f), 0.2f);        // recoil rods
                for (int k = 0; k < 5; k++)          // the claws round its mouth
                {
                    float a = k * Tunnel.TwoPi / 5f + 0.3f;
                    var o = new Vector3(0f, Mathf.Cos(a), Mathf.Sin(a));
                    claws.Thorn(new Vector3(len - 0.35f, 0f, 0f) + o * 0.95f, new Vector3(0.75f, 0f, 0f) + o * 0.4f, new Vector3(0.5f, 0f, 0f) - o * 0.35f, 0.22f);
                }
                jackets[i] = Forms.Put(gun, "Barrel", tube, Smith.Plate(i % 2 == 0 ? Iron * 0.85f : DarkIron * 1.4f, 1.7f)).GetComponent<MeshRenderer>();
                Forms.Put(gun, "Hoops", hoops, Smith.Plate(Bronze, 1.4f));
                Forms.Put(gun, "Claws", claws, Smith.Plate(new Color(0.4f, 0.38f, 0.46f), 1.2f));
                MeshKit.Child(gun, "Bore", MeshKit.Prism(14, 0.82f, 0.06f), Look.Lit(new Color(0.015f, 0.01f, 0.02f)), new Vector3(len + 0.02f, 0f, 0f), new Vector3(0f, 90f, 0f));
                mouths[i] = MeshKit.Child(gun, "Mouth", MeshKit.Prism(14, 0.4f, 0.06f), Look.Glow(Air, 0.7f), new Vector3(len + 0.05f, 0f, 0f), new Vector3(0f, 90f, 0f)).GetComponent<MeshRenderer>();
            }
        }

        void BuildChamber()
        {
            // A weak point's own +Y points at the middle, so the chamber hangs toward -Y. Ribbed shells over the seam; they
            // part when it strains.
            chamber = WeakPoint("Pressure Chamber", Beneath, 0.6f, 48, Seam, 0.78f, -1.6f);
            var tank = new Sculpt();
            tank.Lump(new Vector3(0f, 0f, 0.7f), new Vector3(R * 0.42f, R * 0.25f, 1.1f), Quaternion.identity, 0.03f, 12, 7);
            for (int s = -1; s <= 1; s += 2) { tank.Tube(new[] { new Vector3(s * R * 0.36f, 0f, 0.5f), new Vector3(s * R * 0.5f, 0f, 0.4f) }, new[] { R * 0.1f, R * 0.075f }, 8); tank.Thorn(new Vector3(s * R * 0.2f, -R * 0.2f, 0.4f), new Vector3(s * R * 0.12f, -R * 0.16f, 0f), new Vector3(-s * R * 0.04f, -R * 0.1f, 0f), 0.4f); }
            Forms.Put(chamber.T, "Tank", tank, Smith.Plate(DarkIron * 1.3f, 1.6f));
            for (int i = 0; i < shells.Length; i++)
            {
                float half = R * (0.36f - 0.035f * Mathf.Abs(i - 2)), thick = R * 0.05f;
                var rib = new Sculpt();
                for (int k = 0; k < 6; k++)          // bowed round the front of the tank
                {
                    Vector3 On(int j) { float x = j / 3f - 1f; return new Vector3(x * half, 0f, -0.75f * (1f - x * x)); }
                    rib.Wedge(On(k), On(k + 1), thick, thick, 0.42f, 0.42f);
                }
                shells[i] = Forms.Put(chamber.T, "Shell", rib, Smith.Plate(i % 2 == 0 ? Bronze * 1.1f : Iron, 1.4f));
            }
            Lamp(chamber.T, MeshKit.Ico(R * 0.17f, 2), new Vector3(0f, 0f, -0.35f)).localScale = new Vector3(1.75f, 0.9f, 0.5f);
        }

        protected override IEnumerator Round()
        {
            bool both = Halved && rounds++ % 2 == 0;
            Warn();
            if (both)
            {
                // Both sides from the left, over and under, meeting on the right: wait there, and roll back to where they began.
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
                yield return AimedBurst(() => CentrePos + new Vector3(Mathf.Cos(BarrelAngle(p)), Mathf.Sin(BarrelAngle(p)), 0f) * R, 3, 0.15f, 15f);
                blown[p] = 1f;
                yield return Wait(0.6f);
            }
            yield return Wait(0.3f);
            // It breaks free with three barrels at once, one of them yours.
            turning = Halved ? 120f : 80f;
            int yours = Mathf.RoundToInt(Mathf.Repeat(Mathf.PI - G.Player.Angle, Tunnel.TwoPi) / Step);
            for (int i = 0; i < 3; i++) Blow((yours + i * 4) % 12);
            yield return Wait(1.7f);
        }

        void Blow(int i)
        {
            AirBlast.Dress(Column(BarrelAngle(i), 0.23f, Air, 1.05f, 0.55f, true), Air);
            StartCoroutine(Sound(i));
        }

        IEnumerator Sound(int i)
        {
            yield return Wait(1.05f);
            blown[i] = 1f;
            AudioHub.I.Play(Sfx.Boom, 0.7f, 0.45f * Mathf.Pow(2f, i / 12f * 1.5f));
        }

        protected override void OnPartDestroyed(Part p) { AudioHub.I.Play(Sfx.WallPass, 1f, 0.4f); turning = 160f; }
        protected override void OnLit(Part p, bool open) { if (open) AudioHub.I.Play(Sfx.WallPass, 0.8f, 0.6f); }
        protected override void OnHalved() { foreach (MeshRenderer j in jackets) j.sharedMaterial = Skins.Of(Surface.Plate, new Color(0.34f, 0.09f, 0.07f), 1.7f, 0.9f); }

        protected override void Pose(float dt)
        {
            bool dying = State == St.Dying, open = stuck.Open(Core) && !dying;
            Around.Fade(backlight, CurrentZ - Z);
            if (!dying) CoreOpen = !chamber.Alive && open;
            at -= turning * dt;
            float shudder = open ? 2.5f * Mathf.Sin(FightTime * 60f) : 0f;
            wheel.localRotation = Quaternion.Euler(0f, 0f, at + shudder);
            turbine.localRotation = Quaternion.Euler(0f, 0f, at * 2.2f + shudder * 1.6f);
            breath = Mathf.Lerp(breath, open ? 1.6f : 0.95f + 0.12f * Mathf.Sin(at * 0.07f), 1f - Mathf.Exp(-dt * 8f));
            for (int i = 0; i < shells.Length; i++) if (shells[i] != null) shells[i].localPosition = new Vector3(0f, (i - 2f) * R * 0.09f * breath + (i > 1 ? 1f : -1f) * (open ? 0.5f : 0f), 0f);
            for (int i = 0; i < 12; i++)
            {
                blown[i] = Mathf.MoveTowards(blown[i], 0f, dt * 2f);
                if (State != St.Intro) Look.Fade(mouths[i], Air * (0.55f + 1.9f * blown[i]), Color.black, 0.999f);
                if (!dying) barrels[i].localPosition = barrels[i].localRotation * new Vector3(-0.8f * blown[i], 0f, 0f);
            }
        }

        /// <summary>The pressure goes out of it in one long falling note: barrel after barrel bursts away, the wheel grinds to a
        /// stop, goes over backward and blows apart.</summary>
        protected override IEnumerator Die()
        {
            turning = 110f;
            for (int k = 0; k < 12; k++)
            {
                float spent = k / 11f;
                turning = Mathf.Lerp(110f, 8f, spent);
                AudioHub.I.Play(Sfx.WallPass, 0.9f, Mathf.Lerp(1f, 0.3f, spent));
                AudioHub.I.Play(Sfx.Boom, 0.7f, Mathf.Lerp(1.1f, 0.5f, spent));
                StartCoroutine(Shed(k * 5 % 12));
                if (k % 3 == 0) Vfx.I.Fireball(CentrePos + new Vector3(0f, -R * 0.75f, -1f), 1.2f, Seam);
                Juice.I.Shake(0.2f);
                yield return Wait(Mathf.Lerp(0.26f, 0.12f, spent));
            }
            turning = 0f;
            AudioHub.I.Play(Sfx.WallPass, 1f, 0.22f);
            backlight.gameObject.SetActive(false);
            for (float t = 0f; t < 1.1f; t += Time.deltaTime)
            {
                transform.rotation = Quaternion.Euler(-62f * t * t, 0f, 6f * t);
                BodyAngle = Beneath; BodyOut = 0.9f * t * t;
                yield return null;
            }
            Blast(6f);
        }

        /// <summary>A barrel torn off its mounting, tumbling away and going up.</summary>
        IEnumerator Shed(int i)
        {
            if (gone[i]) yield break;
            gone[i] = true;
            blown[i] = 1f;
            Vector3 root = barrels[i].position + barrels[i].right * R * 0.7f;
            Vfx.I.Fireball(root, 1.3f, i % 2 == 0 ? Seam : Air);
            Vector3 v = barrels[i].right * 7f + new Vector3(0f, 1f, -2f);
            float life = 0.55f + 0.25f * Forms.Hash(i, 3);
            for (float t = 0f; t < life; t += Time.deltaTime)
            {
                v += Vector3.down * 8f * Time.deltaTime;
                barrels[i].position += v * Time.deltaTime;
                barrels[i].Rotate(0f, 0f, (i % 2 == 0 ? 40f : -40f) * Time.deltaTime);
                yield return null;
            }
            Vector3 at = jackets[i].bounds.center;
            Vfx.I.Fireball(at, 0.9f, Seam);
            Breakup.I.Wreck(barrels[i], at, v * 0.5f, 1f, 1.5f, 0.4f, 8);
        }
    }

    /// <summary>The look of a barrel's blast: torn air, twisting as it comes, with broken rock carried in it. The kit's column
    /// still does the work, and still shows its own thin thread of light for the warning.</summary>
    sealed class AirBlast : MonoBehaviour
    {
        static Mesh gust;
        Transform tube, outer, inner;
        MeshRenderer thread;
        readonly Transform[] chips = new Transform[14];

        public static void Dress(Downpour column, Color color)
        {
            var b = column.gameObject.AddComponent<AirBlast>();
            foreach (MeshRenderer r in column.GetComponentsInChildren<MeshRenderer>())
            {
                if (r.name == "Tube") { b.tube = r.transform; b.thread = r; }
                if (r.name == "Surge") r.enabled = false;
            }
            if (gust == null) gust = Gust();
            b.outer = MeshKit.Child(b.tube, "Gust", gust, Look.Halo(color, 1.5f), Vector3.zero, Vector3.zero).transform;
            b.inner = MeshKit.Child(b.tube, "Gust", gust, Look.Halo(Color.white, 1.3f), Vector3.zero, Vector3.zero).transform;
            for (int i = 0; i < b.chips.Length; i++)
                b.chips[i] = MeshKit.Child(b.tube, "Chip", MeshKit.Octa(0.09f, 0.14f, 0.07f), Skins.Of(Surface.Rock, new Color(0.3f, 0.26f, 0.36f), 1f, 0.1f), Vector3.zero, Vector3.zero).transform;
            b.LateUpdate();
        }

        void LateUpdate()
        {
            bool blowing = tube.localScale.x > 0.25f;
            thread.enabled = false;      // the rock it carries is what is solid in it
            outer.gameObject.SetActive(blowing);
            inner.gameObject.SetActive(blowing);
            outer.localRotation = Quaternion.Euler(0f, 0f, Time.time * 420f);
            inner.localRotation = Quaternion.Euler(0f, 0f, Time.time * 700f + 90f);
            inner.localScale = new Vector3(0.6f, 0.6f, 1f);
            float along = tube.lossyScale.z, wide = Mathf.Max(0.01f, tube.lossyScale.x);
            for (int i = 0; i < chips.Length; i++)
            {
                chips[i].gameObject.SetActive(blowing);
                float k = Mathf.Repeat(Time.time * (1.5f + Forms.Hash(i, 3)) + Forms.Hash(i, 1), 1f), a = i * 2.4f + Time.time * 9f, r = Mathf.Lerp(0.2f, 0.72f, k) * (0.4f + 0.6f * Forms.Hash(i, 2));
                chips[i].localPosition = new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, k);
                chips[i].localScale = new Vector3(1f / wide, 1f / wide, 1f / Mathf.Max(0.01f, along)) * (1f + 1.1f * Forms.Hash(i, 4));
            }
        }

        /// <summary>The kit's column shape, open-ended and drawn only as streaks winding down it, gone to nothing at both ends.</summary>
        static Mesh Gust()
        {
            const int N = 48, L = 14;
            var v = new List<Vector3>(); var c = new List<Color>(); var u = new List<Vector2>(); var t = new List<int>();
            for (int j = 0; j <= L; j++)
                for (int i = 0; i <= N; i++)
                {
                    float k = j / (float)L, a = i * Tunnel.TwoPi / N, turn = a + k * 3.5f, r = Mathf.Lerp(0.25f, 1f, k) * (1f + 0.05f * Mathf.Sin(a * 5f + k * 9f));
                    v.Add(new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, k));
                    float streak = Mathf.Pow(0.5f + 0.5f * Mathf.Sin(turn * 7f), 2f) * 0.6f + Mathf.Pow(0.5f + 0.5f * Mathf.Sin(turn * 11f + 1f), 3f) * 0.5f;
                    c.Add(Color.white * ((0.22f + streak) * Mathf.Clamp01(k * 8f) * Mathf.Clamp01((1f - k) * 3.5f)));
                    u.Add(new Vector2(0.5f, 0.5f));
                }
            for (int j = 0; j < L; j++)
                for (int i = 0; i < N; i++) { int p = j * (N + 1) + i, q = p + N + 1; t.AddRange(new[] { p, p + 1, q, q, p + 1, q + 1 }); }
            var m = new Mesh { name = "gust" };
            m.SetVertices(v); m.SetColors(c); m.SetUVs(0, u); m.SetTriangles(t, 0); m.RecalculateNormals(); m.RecalculateBounds();
            return m;
        }
    }

    /// <summary>
    /// Stage 40: a vast creature like a bell of glowing mist, ribbed and clawed inside, with one great eye and long trailing
    /// threads. It tells you which way to go in Holt's voice. While its eye is gold it means it, and the gold can be broken;
    /// when the eye flickers blue it is lying, so go the other way.
    /// </summary>
    public sealed class Mimic : KitBoss
    {
        static readonly Color Mist = new Color(0.5f, 0.42f, 0.95f), Pale = new Color(0.75f, 0.68f, 1f), Flesh = new Color(0.2f, 0.15f, 0.29f), Bone = new Color(0.44f, 0.38f, 0.5f), Gold = new Color(1f, 0.66f, 0.12f), Blue = new Color(0.08f, 0.3f, 1f);
        const int Threads = 9, Links = 6;
        const float Left = Mathf.PI, Right = 0f, Up = Mathf.PI * 0.5f, Down = -Mathf.PI * 0.5f;
        readonly Transform[] threads = new Transform[Threads * Links], hands = new Transform[3], lids = new Transform[2];
        readonly List<Transform> ribs = new List<Transform>();
        readonly List<MeshRenderer> skins = new List<MeshRenderer>();
        Transform bell, lie, pupil, backlight;
        Timed eye;
        bool lying, telling;
        float said, point, wide = 0.4f, dark = 1f, heave = 1f;
        int told;

        protected override Surface Made => Surface.Hide;
        protected override float Uptime => 0.24f;
        protected override bool HullTurns => false;

        protected override void Build()
        {
            Body.Radius = R * 0.7f;
            bell = NewNode("Bell");
            backlight = Around.Backlight(bell, Mist, 0.55f, R * 3.8f);
            // Skins of mist one inside another: crown, shoulder, waist and a flaring skirt.
            for (int k = 0; k < 3; k++)
            {
                float s = R * (1f - 0.15f * k);
                var line = new[] { V(0.02f, 0.93f), V(0.3f, 0.88f), V(0.53f, 0.74f), V(0.67f, 0.54f), V(0.74f, 0.3f), V(0.77f, 0.04f), V(0.82f, -0.2f), V(0.93f, -0.42f), V(1.02f, -0.6f), V(0.95f, -0.72f), V(0.84f, -0.66f) };
                for (int i = 0; i < line.Length; i++) line[i] *= s;
                skins.Add(MeshKit.Child(bell, "Mist", Smith.Membrane(line, 44, 0.5f, 11 - 2 * k, 0.05f), Look.Halo(Color.Lerp(Mist, Pale, k * 0.4f), 1.5f - 0.3f * k), new Vector3(0f, 0f, 0.3f), Vector3.zero).GetComponent<MeshRenderer>());
            }
            BuildInside();
            BuildEye();
            var bead = Look.Glow(Pale, 1.1f);
            Material strand = Smith.Hide(Flesh * 1.7f, 1.4f);
            for (int k = 0; k < Links; k++)
            {
                float ra = 0.3f * (1f - k / (float)Links) + 0.03f, rb = k == Links - 1 ? 0f : 0.3f * (1f - (k + 1f) / Links) + 0.03f, half = R * (k == Links - 1 ? 0.2f : 0.125f);
                var s = new Sculpt();
                s.Tube(new[] { new Vector3(0f, half, 0f), new Vector3(0f, 0f, 0f), new Vector3(0f, -half, 0f) }, new[] { ra, (ra + rb) * 0.42f, rb }, 6);       // waisted at each joint
                for (int e = -1; e <= 1; e += 2) s.Thorn(new Vector3(e * ra * 0.6f, half * 0.6f, 0f), new Vector3(e * (0.5f - 0.06f * k), -0.12f, 0f), new Vector3(-e * 0.05f, -0.3f, 0f), 0.1f - 0.01f * k);
                Mesh link = s.Done("thread");
                for (int i = 0; i < Threads; i++)
                {
                    Transform t = threads[i * Links + k] = Smith.Node(bell, "Thread");
                    MeshKit.Child(t, "Link", link, strand, Vector3.zero, Vector3.zero);
                    MeshKit.Child(t, "Light", MeshKit.Octa(0.1f, 0.24f, 0.1f), bead, new Vector3(0f, half * 0.5f, -ra * 0.85f), Vector3.zero);
                }
            }
            // Three barbs that lean out the way it says.
            var barb = new Sculpt();
            for (int s = -1; s <= 1; s += 2) barb.Tube(new[] { new Vector3(0.6f, 0f, 0f), new Vector3(-0.1f, 0.42f * s, 0f), new Vector3(-1f, 1.05f * s, 0f) }, new[] { 0.03f, 0.2f, 0f }, 4);
            Mesh barbM = barb.Done("beckon");
            for (int i = 0; i < 3; i++) { hands[i] = NewNode("Beckon"); MeshKit.Child(hands[i], "Barb", barbM, Look.Glow(Pale, 1.8f), Vector3.zero, Vector3.zero); }
            Guard(eye = new Timed(3f), Core);
        }

        static Vector2 V(float x, float y) => new Vector2(x, y);

        void BuildInside()
        {
            // Eight ribs from the crown, out along the skin and down past the skirt to hooks; the mass they hold behind the eye.
            Material bone = Smith.Hide(Bone, 1.8f), flesh = Smith.Hide(Flesh, 2.4f);
            for (int k = 0; k < 8; k++)
            {
                float x = (k - 3.5f) / 3.5f, out1 = Mathf.Sin(x * 1.35f) / Mathf.Sin(1.35f), z = -R * 0.4f * Mathf.Cos(x * 1.45f);
                if (k == 3 || k == 4) z = R * 0.3f;          // the middle two go down its back, clear of the eye
                var rib = new Sculpt();
                rib.Tube(new[] { new Vector3(out1 * R * 0.1f, R * 0.88f, z * 0.3f), new Vector3(out1 * R * 0.42f, R * 0.72f, z * 0.7f), new Vector3(out1 * R * 0.68f, R * 0.3f, z * 0.95f), new Vector3(out1 * R * 0.76f, -R * 0.16f, z), new Vector3(out1 * R * 0.95f, -R * 0.55f, z * 1.1f), new Vector3(out1 * R * 1.0f, -R * 0.82f, z * 1.05f), new Vector3(out1 * R * 0.86f, -R * 1.04f, z * 0.9f) },
                    new[] { 0.1f, 0.2f, 0.24f, 0.24f, 0.3f, 0.2f, 0f }, 6);
                for (int i = 0; i < 3; i++) rib.Thorn(new Vector3(out1 * R * (0.72f + 0.03f * i), R * (0.2f - 0.22f * i), z), new Vector3(Mathf.Sign(x) * R * 0.09f, -R * 0.03f, -0.2f), new Vector3(0f, -R * 0.07f, 0f), 0.14f);
                ribs.Add(Forms.Put(bell, "Rib", rib, bone));
            }
            var mass = new Sculpt();
            mass.Lump(new Vector3(0f, R * 0.06f, 0.4f), new Vector3(R * 0.42f, R * 0.44f, R * 0.22f), Quaternion.identity, 0.09f, 12, 8);
            for (int k = 0; k < 9; k++) { float a = 0.5f + k * 0.62f; mass.Lump(new Vector3(Mathf.Cos(a) * R * 0.32f, R * 0.08f + Mathf.Sin(a) * R * 0.33f, -0.1f), new Vector3(R * 0.13f, R * 0.12f, R * 0.12f), Quaternion.identity, 0.12f, 7, 5); }
            for (int k = 0; k < 5; k++) mass.Tube(new[] { new Vector3((k - 2) * R * 0.12f, -R * 0.3f, 0f), new Vector3((k - 2) * R * 0.16f, -R * 0.52f, -0.2f), new Vector3((k - 2) * R * 0.13f, -R * 0.78f, 0f) }, new[] { 0.42f, 0.26f, 0f }, 6);
            ribs.Add(Forms.Put(bell, "Mass", mass, flesh));
        }

        void BuildEye()
        {
            Heart("Eye", 100, Gold, R * 0.24f, -2.1f);
            Core.T.localScale = new Vector3(1.2f, 1f, 0.5f);
            Transform socket = Smith.Node(bell, "Socket");
            Sculpt rim = new Sculpt(), teeth = new Sculpt();
            const int n = 14;
            for (int k = 0; k < n; k++)
            {
                Vector3 On(float a, float r, float z) => new Vector3(Mathf.Cos(a) * R * r * 1.2f, Mathf.Sin(a) * R * r, z);
                float a0 = k * Tunnel.TwoPi / n, a1 = (k + 1.1f) * Tunnel.TwoPi / n;
                rim.Wedge(On(a0, 0.31f, -1.8f), On(a1, 0.31f, -1.8f), R * 0.06f, R * 0.055f, 0.7f, 0.62f);
                teeth.Thorn(On(a0, 0.29f, -2.5f), On(a0 + 0.12f, 0.33f, -2.7f) - On(a0, 0.29f, -2.5f) + Around.At(a0, R * 0.1f), Around.At(a0 + 1.3f, R * 0.06f, -0.2f), 0.2f);        // lashes of bone, raked round
            }
            Forms.Put(socket, "Rim", rim, Smith.Hide(Flesh * 1.5f, 1.6f));
            Forms.Put(socket, "Lashes", teeth, Smith.Hide(Bone * 1.15f, 1.4f));
            for (int s = 0; s < 2; s++)
            {
                var lid = new Sculpt();
                lid.Lump(Vector3.zero, new Vector3(R * 0.36f, R * 0.17f, 0.95f), Quaternion.identity, 0.03f, 12, 6);
                lids[s] = Forms.Put(socket, "Lid", lid, Smith.Hide(Flesh * 1.25f, 1.6f));
            }
            pupil = MeshKit.Child(socket, "Pupil", MeshKit.Octa(R * 0.035f, R * 0.19f, 0.2f), Look.Lit(new Color(0.01f, 0.01f, 0.02f)), new Vector3(0f, 0f, -3.05f), Vector3.zero).transform;
            // The iris: dark strands in toward the pupil, over gold and blue alike.
            var iris = new Sculpt();
            for (int k = 0; k < 26; k++)
            {
                float a = k * Tunnel.TwoPi / 26f, r = 0.09f + 0.05f * Forms.Hash(k, 6);
                iris.Tube(new[] { new Vector3(Mathf.Cos(a) * R * 0.27f, Mathf.Sin(a) * R * 0.225f, -2.92f), new Vector3(Mathf.Cos(a + 0.05f) * R * r * 1.2f, Mathf.Sin(a + 0.05f) * R * r, -3.06f) }, new[] { 0.085f, 0f }, 4);
            }
            iris.Tube(new[] { new Vector3(0f, R * 0.2f, -3f), new Vector3(0f, 0f, -3f), new Vector3(0f, -R * 0.2f, -3f) }, new[] { 0f, 0.42f, 0f }, 8, 0.2f);
            Forms.Put(socket, "Iris", iris, Look.Lit(new Color(0.1f, 0.05f, 0.03f)));
            lie = MeshKit.Child(socket, "Lie", MeshKit.Prism(18, R * 0.245f, 0.12f), Look.Glow(Blue, 2.4f), new Vector3(0f, 0f, -2.95f), Vector3.zero).transform;
            lie.localScale = new Vector3(1.2f, 1f, 1f);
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
            bool twisted = Halved && told % 3 == 1;     // "Not left": listen to all of it
            told++;
            lying = lieToo; telling = true;
            G.ShowBanner("", Words(said, twisted), 1.9f);
            AudioHub.I.Play(Sfx.Ping, 0.7f, lieToo ? 0.5f : 0.62f);
            const float warn = 2.05f, hold = 0.55f;
            if (!lieToo) eye.Show(warn + hold + (Halved ? 1.1f : 1.6f)); else eye.Hide();
            float deadly = lieToo ? said : said + Mathf.PI;
            var b = MistWall.Create(G.HazardRoot, deadly, Z - 1f, warn, hold, lieToo ? new Color(0.13f, 0.2f, 0.52f) : new Color(0.27f, 0.23f, 0.42f));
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
            if (way == Left) return twisted ? "Not right, Ines. Left." : "Break left, Ines. The left side is safe.";
            if (way == Right) return twisted ? "Not left, Ines. Right." : "Break right, Ines. The right side is safe.";
            if (way == Up) return twisted ? "Not low, Ines. Climb." : "Climb, Ines. It is clear above you.";
            return twisted ? "Not up, Ines. Stay low." : "Stay low, Ines. It is clear below you.";
        }

        protected override void OnLit(Part p, bool open) { if (open) AudioHub.I.Play(Sfx.PowerUp, 0.35f, 0.5f); }
        protected override void OnHalved() { for (int k = 0; k < skins.Count; k++) skins[k].sharedMaterial = Look.Halo(new Color(0.95f, 0.25f, 0.5f), 1.4f - 0.28f * k); }

        protected override void Pose(float dt)
        {
            float t = Time.time;
            bool dying = State == St.Dying;
            if (!dying) CoreOpen = eye.Open(Core);
            Around.Fade(backlight, CurrentZ - Z);
            // The mist adds its light, so nothing hides it far off: it comes up as the body arrives.
            float here = Mathf.Clamp01(1f - (CurrentZ - Z) / 30f) * dark;
            foreach (MeshRenderer m in skins) Look.Fade(m, m.sharedMaterial.GetColor("_BaseColor"), Color.black, Mathf.Min(0.999f, here * (0.85f + 0.15f * Mathf.Sin(t * 2.1f))));
            lie.gameObject.SetActive(lying && !dying && Mathf.Sin(t * 23f) + 0.6f * Mathf.Sin(t * 37f) > -0.5f);
            wide = Mathf.MoveTowards(wide, dying ? 1.2f : CoreOpen || lying ? 1f : 0.35f, dt * 5f);
            for (int s = 0; s < 2; s++) lids[s].localPosition = new Vector3(0f, (s * 2 - 1) * R * (0.12f + 0.2f * wide), -2.35f);
            float look = Mathf.Cos(G.Player.Angle), high = Mathf.Sin(G.Player.Angle);
            pupil.localPosition = new Vector3(look * R * 0.07f, high * R * 0.04f, -3.12f);
            if (!dying) bell.localRotation = Quaternion.Euler(0f, 0f, 5f * Mathf.Sin(t * 0.9f));
            bell.localScale = new Vector3(1f + 0.035f * heave * Mathf.Sin(t * 1.7f * heave), 1f - 0.035f * heave * Mathf.Sin(t * 1.7f * heave), 1f);
            for (int i = 0; i < Threads; i++)
            {
                Vector3 at = new Vector3((i - 4) * R * 0.2f, -R * 0.6f, 0.2f);
                for (int k = 0; k < Links; k++)
                {
                    float a = (3f + 5f * k) * Mathf.Sin(t * 1.3f * heave - k * 0.55f + i * 0.7f) * Mathf.Deg2Rad + (telling ? 0.1f * k * Mathf.Cos(said) : 0f);
                    Vector3 d = new Vector3(Mathf.Sin(a), -Mathf.Cos(a), 0f) * R * 0.23f;
                    Transform l = threads[i * Links + k];
                    l.localPosition = at + d * (k == Links - 1 ? 0.8f : 0.5f);
                    l.localRotation = Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg);
                    at += d;
                }
            }
            point = Mathf.MoveTowards(point, telling && !dying ? 1f : 0f, dt * 5f);
            for (int i = 0; i < 3; i++)
            {
                float reach = R * (0.78f + 0.24f * i + 0.1f * Mathf.Sin(t * 7f - i));
                hands[i].localPosition = new Vector3(Mathf.Cos(said) * reach, Mathf.Sin(said) * reach, -3.4f);
                hands[i].localRotation = Quaternion.Euler(0f, 0f, said * Mathf.Rad2Deg);
                hands[i].localScale = Vector3.one * point;
            }
        }

        static readonly string[] Learned = { "\"Kestrel.\"", "\"Captain Varga.\"", "\"Holt.\"", "\"Ines...\"" };

        /// <summary>The eye goes dark. The voice runs through the names it has learned, slower each time, while the threads and the
        /// ribs burst one after another; it stops, and the rest goes.</summary>
        protected override IEnumerator Die()
        {
            telling = false;
            heave = 2.6f;
            MeshRenderer pane = Core.T.GetComponentInChildren<MeshRenderer>();
            float[] pause = { 0.55f, 0.75f, 0.95f, 1.2f };
            int burst = 0;
            for (int n = 0; n < Learned.Length; n++)
            {
                G.ShowBanner("", Learned[n], pause[n] + 0.1f);
                AudioHub.I.Play(Sfx.Ping, 0.8f, 0.6f - 0.09f * n);
                float next = 0.1f;
                for (float t = 0f; t < pause[n]; t += Time.deltaTime)
                {
                    float gone = (n + t / pause[n]) / Learned.Length;
                    Look.Fade(pane, Gold * (2.2f * Mathf.Clamp01(1f - gone * 1.3f)) + new Color(0.03f, 0.03f, 0.06f), Color.black, 0.999f);
                    dark = 1f - 0.45f * gone;
                    if (t > next && burst < 9)
                    {
                        next += 0.36f;
                        // A thread tears away from its root down, or a rib goes.
                        int i = burst * 4 % Threads;
                        for (int k = 0; k < Links; k++) Breakup.I.Wreck(threads[i * Links + k], CentrePos, Vector3.down * 2f, 0.8f, 1.6f, 0.25f, 3, 0.5f);
                        Vfx.I.Fireball(threads[i * Links].position, 1.4f, burst % 2 == 0 ? Mist : Gold);
                        if (burst % 2 == 1 && burst / 2 < 4)
                        {
                            Transform rib = ribs[burst / 2 % 2 == 0 ? burst / 2 : 7 - burst / 2];
                            Vector3 at = rib.GetComponent<MeshRenderer>().bounds.center;
                            Vfx.I.Fireball(at, 1.6f, Mist);
                            Breakup.I.Wreck(rib, CentrePos, Vector3.zero, 1f, 1.8f, 0.5f, 8, 0.6f);
                        }
                        AudioHub.I.Play(Sfx.Boom, 0.6f, 0.9f - 0.05f * burst);
                        Juice.I.Shake(0.2f);
                        burst++;
                    }
                    yield return null;
                }
            }
            heave = 0.4f;
            for (float t = 0f; t < 0.7f; t += Time.deltaTime) { dark = 0.55f * (1f - t / 0.7f); yield return null; }       // silence
            backlight.gameObject.SetActive(false);
            Blast(6.5f);
            Vfx.I.Fireball(CentrePos + new Vector3(-R * 0.4f, R * 0.3f, 0f), 3f, Mist);
            Vfx.I.Fireball(CentrePos + new Vector3(R * 0.45f, -R * 0.2f, 0f), 2.6f, Mist);
        }
    }

    /// <summary>
    /// What comes down on the wrong half of the ring when the Mimic has spoken: its mist gone hard, a crescent of jagged
    /// crystal rolling out of the bell. It isn't seen until its last half second, because by then you have been told.
    /// </summary>
    public sealed class MistWall : Standing
    {
        const float Half = 1.62f, Seen = 0.75f;
        float angle, fromZ;
        Transform model;

        public static MistWall Create(Transform parent, float angle, float fromZ, float warn, float hold, Color color)
        {
            MistWall b = New<MistWall>(parent, "Mist Wall", warn, hold, true);
            b.angle = Tunnel.Wrap(angle); b.fromZ = fromZ;
            b.model = Smith.Node(b.transform, "Model");
            b.model.localRotation = Quaternion.Euler(0f, 0f, angle * Mathf.Rad2Deg);
            Sculpt mass = new Sculpt(), shards = new Sculpt(), hot = new Sculpt();
            const int n = 15;
            for (int i = 0; i < n; i++)
            {
                float a = ((i + 0.5f) / n * 2f - 1f) * (Half - 0.17f), h = Forms.Hash(i, 3), g = Forms.Hash(i, 8);
                mass.Lump(Around.At(a, 1.0f + 0.05f * (h - 0.5f), 0.02f), new Vector3(0.24f, 0.15f, 0.17f), Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg), 0.2f, 6, 4);
                for (int k = 0; k < 3; k++)          // blades of it, in toward the middle, out, and at you
                {
                    float at = a + (k - 1) * 0.06f, reach = k == 0 ? -0.36f - 0.06f * h : k == 1 ? 0.42f + 0.2f * g : 0.2f;
                    Vector3 root = Around.At(at, 1f, -0.05f), tip = Around.At(at + 0.08f * (g - 0.5f), 1f + reach, k == 2 ? -0.42f : -0.12f);
                    shards.Tube(new[] { root, Vector3.Lerp(root, tip, 0.4f), tip }, new[] { 0.075f, 0.062f, 0f }, 5);
                    if (k < 2) hot.Tube(new[] { Vector3.Lerp(root, tip, 0.15f) + Vector3.back * 0.075f, Vector3.Lerp(root, tip, 0.5f) + Vector3.back * 0.06f, tip + Vector3.back * 0.01f }, new[] { 0.012f, 0.014f, 0f }, 4);
                }
            }
            for (int s = -1; s <= 1; s += 2)         // where it ends
            {
                Vector3 In(float r) => new Vector3(Mathf.Cos(Half) * r, s * Mathf.Sin(Half) * r, -0.12f);
                hot.Tube(new[] { In(0.58f), In(1f), In(1.42f) }, new[] { 0f, 0.028f, 0f }, 4);
            }
            Forms.Put(b.model, "Mist", mass, Skins.Grown(Surface.Ice, color, 0.5f, 0.12f, color * 0.6f));
            Forms.Put(b.model, "Shards", shards, Skins.Grown(Surface.Ice, Color.Lerp(color, Color.white, 0.15f), 0.4f, 0.2f, color));
            Forms.Put(b.model, "Edge", hot, Look.Glow(new Color(1f, 0.14f, 0.12f), 2.2f));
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
