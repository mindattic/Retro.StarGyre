using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    // The bosses of the first half of act 4, THE DREAMING, built on the kit (RSG-T130, RSG-T169).

    static class Around
    {
        public static Vector3 At(float angle, float radius, float z = 0f) => new Vector3(Mathf.Cos(angle) * radius, Mathf.Sin(angle) * radius, z);

        /// <summary>A soft light behind a dark body, so that its outline reads against a dark place.</summary>
        public static Transform Backlight(Transform on, Color color, float strength, float size)
            => MeshKit.Child(on, "Backlight", Look.HaloCard, Look.Halo(color, strength), new Vector3(0f, 0f, 3.5f), Vector3.zero, size).transform;

        /// <summary>It is additive, so nothing hides it far off: it opens out as the body arrives. The card's full size is kept in its z.</summary>
        public static void Fade(Transform light, float beyond)
        {
            float full = light.localScale.z, k = Mathf.Clamp01(1f - beyond / 28f);
            light.localScale = new Vector3(full * k, full * k, full);
        }
    }

    /// <summary>
    /// Stage 31: a vast winged thing, its membranes torn and smouldering, a caged organ burning in each wingtip, and a blank
    /// plate of bone where a face should be. It beats dust over the ring that settles only where you fly, and a flame runs
    /// along it after you. Then it folds its wings low to watch, and the organs hang bare. Both out, the ember in its body
    /// shows each time it watches.
    /// </summary>
    public sealed class Emberwing : KitBoss
    {
        static readonly Color Membrane = new Color(0.4f, 0.15f, 0.2f), Bone = new Color(0.62f, 0.52f, 0.5f), Hide = new Color(0.26f, 0.2f, 0.24f), Organ = new Color(1f, 0.5f, 0.08f), Edge = new Color(1f, 0.32f, 0.05f), Dust = new Color(1f, 0.62f, 0.5f), Ash = new Color(0.42f, 0.36f, 0.38f);
        const float Span = 1.38f;           // a wing, in body radii
        readonly Transform[] fore = new Transform[2], hind = new Transform[2], horns = new Transform[2];
        readonly Part[] organs = new Part[2];
        readonly List<Transform> flames = new List<Transform>();
        Transform trunk, backlight;
        Timed bare;
        float fold, folded, beat = 1f, small = 1f, burning;

        protected override Surface Made => Surface.Hide;
        protected override float Uptime => 0.24f;
        protected override float Grade => 0.3f;
        protected override float BodyDepth => 1.8f;

        protected override void Build()
        {
            if (!Haze.On) Haze.Over(G, Haze.Rose, 18f, 128f, 0.8f);
            Body.Radius = R * 0.4f;
            backlight = Around.Backlight(Hull, new Color(0.95f, 0.36f, 0.25f), 0.3f, R * 3.2f);
            for (int i = 0; i < 2; i++)
            {
                hind[i] = Wing("Hindwing", 7 + i, R * 1.22f, R * 0.95f, 0.5f);
                fore[i] = Wing("Forewing", 3 + i, R * Span, R * 1f, 0f);
                organs[i] = WeakPoint("Organ", 0f, 0.42f, 32, Organ, 1.2f, -1.1f);
                Lamp(organs[i].T, MeshKit.Ico(0.72f, 2), Vector3.zero);
                var cage = new Sculpt();
                for (int k = 0; k < 5; k++)          // five talons closed round it
                {
                    float a = k * Tunnel.TwoPi / 5f + 0.4f;
                    cage.Tube(new[] { Around.At(a, 0.5f, 0.85f), Around.At(a, 1.02f, 0.45f), Around.At(a + 0.16f, 1.08f, -0.25f), Around.At(a + 0.34f, 0.8f, -0.8f), Around.At(a + 0.5f, 0.42f, -1.02f) }, new[] { 0.2f, 0.19f, 0.15f, 0.09f, 0f }, 5);
                }
                Forms.Put(organs[i].T, "Cage", cage, Look.Lit(Bone, 0.05f));
            }
            BuildTrunk();
            Heart("Ember", 46, new Color(1f, 0.3f, 0.05f), R * 0.17f, -2.1f);
            Guard(bare = new Timed(1f), organs[0], organs[1], Core);
        }

        void BuildTrunk()
        {
            trunk = new GameObject("Trunk").transform;
            trunk.SetParent(Hull, false);
            trunk.localScale = new Vector3(0.76f, 0.8f, 1f);
            Sculpt body = new Sculpt(), plates = new Sculpt(), mane = new Sculpt(), seams = new Sculpt();
            body.Tube(new[] { new Vector3(0f, R * 0.34f, -0.5f), new Vector3(0f, R * 0.2f, -0.5f), new Vector3(0f, 0f, -0.4f), new Vector3(0f, -R * 0.22f, -0.2f), new Vector3(0f, -R * 0.5f, 0f), new Vector3(0.2f, -R * 0.78f, 0.3f), new Vector3(0.5f, -R * 0.98f, 0.5f) },
                new[] { R * 0.09f, R * 0.19f, R * 0.2f, R * 0.15f, R * 0.115f, R * 0.06f, 0f }, 9);
            for (int k = 0; k < 6; k++)              // overlapping plates down the belly, and the heat between them
            {
                float y = R * (0.06f - 0.125f * k), w = R * (0.165f - 0.019f * k), z = -0.5f - R * (0.17f - 0.02f * k) + 0.09f * k;
                plates.Lump(new Vector3(0f, y, z + 0.25f), new Vector3(w, R * 0.06f, 0.42f), Quaternion.Euler(-14f, 0f, 0f), 0.05f, 8, 4);
                seams.Box(new Vector3(0f, y - R * 0.062f, z + 0.12f), new Vector3(w * 1.25f, 0.07f, 0.12f));
            }
            for (int k = 0; k < 78; k++)             // a mane of quills, laid back and down
            {
                int row = k / 26;
                float a = (k % 26 + 0.5f * (row % 2)) * Tunnel.TwoPi / 26f, h = Forms.Hash(k, 3), r = R * (0.1f + 0.035f * row);
                Vector3 root = new Vector3(Mathf.Cos(a) * r, R * (0.32f - 0.055f * row) + Mathf.Sin(a) * r * 0.6f, -0.75f + 0.25f * row), dir = new Vector3(Mathf.Cos(a), Mathf.Sin(a) * 0.7f - 0.35f, 0.25f).normalized;
                mane.Tube(new[] { root, root + dir * R * 0.09f, root + (dir + Vector3.down * 0.35f) * R * (0.15f + 0.08f * h) }, new[] { 0.12f, 0.09f, 0f }, 4);
            }
            for (int s = -1; s <= 1; s += 2)
                for (int k = 0; k < 3; k++)          // hooked legs, held in under it
                {
                    float y = R * (0.1f - 0.13f * k);
                    body.Tube(new[] { new Vector3(s * R * 0.12f, y, -0.9f), new Vector3(s * R * (0.34f - 0.03f * k), y - R * 0.02f, -1.7f), new Vector3(s * R * (0.3f - 0.03f * k), y - R * 0.2f, -2.1f), new Vector3(s * R * 0.2f, y - R * 0.27f, -1.9f) }, new[] { 0.24f, 0.17f, 0.12f, 0f }, 5);
                }
            Forms.Put(trunk, "Body", body, Skins.Of(Surface.Hide, Hide * 1.15f, 2.2f));
            Forms.Put(trunk, "Plates", plates, Skins.Of(Surface.Hide, Hide * 1.9f, 1.6f));
            Forms.Put(trunk, "Heat", seams, Look.Glow(Edge, 1.3f));
            Forms.Put(trunk, "Mane", mane, Look.Lit(new Color(0.36f, 0.27f, 0.3f), 0.05f));
            // The blank plate: a long wedge of bone, split down the middle.
            var mask = new Sculpt();
            Vector3 crown = new Vector3(0f, R * 0.55f, -0.9f), chin = new Vector3(0f, R * 0.2f, -1.5f), ridge = new Vector3(0f, R * 0.4f, -2.1f);
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 g = Vector3.right * s * 0.05f, brow = new Vector3(s * R * 0.13f, R * 0.47f, -1.0f), jaw = new Vector3(s * R * 0.085f, R * 0.3f, -1.1f), o = new Vector3(s, 0f, -1f);
                mask.Face(crown + g, brow, ridge + g, ridge + g, o + Vector3.up).Face(brow, jaw, ridge + g, ridge + g, o).Face(jaw, chin + g, ridge + g, ridge + g, o + Vector3.down);
            }
            Forms.Put(trunk, "Mask", mask, Look.Lit(Bone * 1.15f, 0.05f));
            Slab(trunk, new Vector3(0.12f, R * 0.3f, 0.3f), new Vector3(0f, R * 0.38f, -1.2f), new Color(0.05f, 0.02f, 0.03f));
            for (int i = 0; i < 2; i++)
            {
                horns[i] = new GameObject("Horn").transform;
                horns[i].SetParent(trunk, false);
                horns[i].localPosition = new Vector3((i * 2 - 1) * R * 0.07f, R * 0.5f, -0.9f);
                var horn = new Sculpt();
                float s = i * 2 - 1;
                Vector3 On(float u) => new Vector3(s * R * (0.3f * Mathf.Sin(u * 2.2f)), R * 0.42f * u, 0.5f * u);
                var p = new Vector3[7]; var r = new float[7];
                for (int k = 0; k < 7; k++) { p[k] = On(k / 6f); r[k] = 0.17f * (1f - k / 6f); }
                horn.Tube(p, r, 5);
                for (int k = 1; k < 9; k++) horn.Tube(new[] { On(k / 9f), On(k / 9f) + new Vector3(s * 0.75f, 0.32f, 0.1f) * (1.1f - k / 10f) }, new[] { 0.06f, 0f }, 3);
                Forms.Put(horns[i], "Horn", horn, Look.Lit(Bone * 0.8f, 0.05f));
            }
        }

        /// <summary>A wing along +x: an arm to the wrist, five long fingers from there, and torn membrane between them, alight along its edge.</summary>
        Transform Wing(string name, int seed, float length, float wide, float z)
        {
            Transform t = new GameObject(name).transform;
            t.SetParent(Hull, false);
            t.localPosition = new Vector3(0f, 0f, 0.5f + z);
            Vector3 wrist = new Vector3(length * 0.42f, wide * 0.36f, -0.45f), elbow = new Vector3(length * 0.2f, wide * 0.08f, -0.2f);
            Vector3[] tips = { new Vector3(length, 0f, 0f), new Vector3(length * 0.93f, -wide * 0.52f, 0.1f), new Vector3(length * 0.74f, -wide * 0.95f, 0.2f), new Vector3(length * 0.47f, -wide * 1.12f, 0.2f), new Vector3(length * 0.2f, -wide * 0.88f, 0.1f), new Vector3(0f, -wide * 0.3f, 0f) };
            Sculpt web = new Sculpt(), bones = new Sculpt(), burn = new Sculpt(), veins = new Sculpt();
            float[] rows = { 0.04f, 0.36f, 0.62f, 0.83f, 1f };
            const int n = 7;
            for (int f = 0; f + 1 < tips.Length; f++)
            {
                Vector3 On(int i, int row)
                {
                    float u = i / (float)n, bay = Mathf.Sin(u * Mathf.PI);
                    Vector3 rim = Vector3.Lerp(tips[f], tips[f + 1], u);
                    float cut = 0.26f * bay + (i > 0 && i < n ? 0.16f * Forms.Hash(seed * 17 + f * 5, i) : 0f);        // scalloped between the fingers, and ragged
                    return Vector3.Lerp(wrist, rim, rows[row] * (1f - cut * rows[row])) + Vector3.forward * (0.75f * bay * rows[row]);
                }
                bool Torn(int i, int row) => row >= 1 && row < 4 && i > 0 && i < n - 1 && Forms.Hash(seed * 29 + f * 11 + row, i * 3) < (row == 1 ? 0.1f : row == 2 ? 0.17f : 0.24f);
                for (int i = 0; i < n; i++)
                    for (int row = 0; row < 4; row++)
                    {
                        if (Torn(i, row))
                        {
                            burn.Beam(On(i, row), On(i + 1, row), 0.06f).Beam(On(i, row), On(i, row + 1), 0.05f).Beam(On(i + 1, row), On(i + 1, row + 1), 0.05f);
                            continue;
                        }
                        web.Sheet(On(i, row), On(i + 1, row), On(i + 1, row + 1), On(i, row + 1));
                        if (row == 3) burn.Beam(On(i, 4), On(i + 1, 4), 0.1f);
                    }
                for (int i = 2; i < n; i += 3) for (int row = 0; row < 3; row++) if (!Torn(i, row) && !Torn(i - 1, row)) veins.Beam(On(i, row) + Vector3.back * 0.05f, On(i, row + 1) + Vector3.back * 0.05f, 0.05f);
                if (f == tips.Length - 2) break;
                Vector3 mid = Vector3.Lerp(wrist, tips[f], 0.5f) + new Vector3(0.1f, 0.35f, -0.3f);
                bones.Tube(new[] { wrist, mid, tips[f] }, new[] { R * 0.034f, R * 0.022f, 0.03f }, 6);
                bones.Lump(mid, Vector3.one * R * 0.032f, Quaternion.identity, 0.1f, 6, 4);
            }
            bones.Tube(new[] { Vector3.zero, elbow, wrist }, new[] { R * 0.075f, R * 0.05f, R * 0.045f }, 7);
            bones.Lump(wrist, Vector3.one * R * 0.06f, Quaternion.identity, 0.1f, 7, 4);
            bones.Tube(new[] { wrist, wrist + new Vector3(0.1f, wide * 0.16f, -0.3f), wrist + new Vector3(0.55f, wide * 0.27f, -0.4f) }, new[] { 0.2f, 0.13f, 0f }, 5);       // the thumb claw
            Forms.Put(t, "Web", web, Look.Lit(z > 0f ? Membrane * 0.72f : Membrane, 0.12f));          // the first child: OnHalved finds it here
            Forms.Put(t, "Bones", bones, Look.Lit(z > 0f ? Bone * 0.65f : Bone * 0.85f, 0.04f));
            Forms.Put(t, "Burning Edge", burn, Look.Glow(Edge, 1.5f));
            Forms.Put(t, "Veins", veins, Look.Glow(new Color(0.8f, 0.16f, 0.08f), 0.7f));
            return t;
        }

        protected override IEnumerator Round()
        {
            for (int pass = 0; pass < (Halved ? 2 : 1); pass++)
            {
                folded = 0f; beat = 3.4f;       // wings wide, and the dust comes off them
                EmberTrail trail = EmberTrail.Lay(G, Halved ? 4.6f : 4.2f, Dust);
                yield return Wait(1.9f);
                beat = 1f; folded = 1f;
                yield return Wait(0.5f);
                bare.Show(Halved ? 3.9f : 4.3f);
                yield return Until(trail);
            }
            folded = 0f;
            yield return Wait(0.4f);
            if (Halved)
            {
                // It goes for whatever is burning: straight down your own side of the ring.
                beat = 5f; folded = 1f; Body.Radius = R * 0.55f;      // gathered to a point
                yield return Charge(G.Player.Angle, 1f, 1.1f, 1f);
                beat = 1f; folded = 0f; Body.Radius = R * 0.4f;
            }
            else yield return AimedBurst(() => PartPos(organs[Random.Range(0, 2)]), 4, 0.24f, 14f);
            yield return Wait(0.5f);
        }

        protected override void OnPartDestroyed(Part p) { if (!organs[0].Alive && !organs[1].Alive) CoreOpen = bare.Open(Core); }
        protected override void OnHalved() => Ignite(new Color(0.75f, 0.22f, 0.12f), 0.3f);
        void Ignite(Color c, float glow) { foreach (Transform w in fore) w.GetChild(0).GetComponent<MeshRenderer>().sharedMaterial = Look.Lit(c, glow); }

        protected override void Pose(float dt)
        {
            CoreOpen = State == St.Fight && !organs[0].Alive && !organs[1].Alive && bare.Open(Core);
            fold = Mathf.MoveTowards(fold, folded, dt * 2.4f);
            float e = Tunnel.EaseInOut(fold), flap = Mathf.Sin(FightTime * 2.6f * beat) * (1f - 0.8f * e);
            for (int i = 0; i < 2; i++)
            {
                // Wide and high; or folded down in front of it, over what it has set burning.
                float a = Mathf.Lerp(0.6f + 0.1f * flap, -0.62f, e), reach = Mathf.Lerp(1.24f - 0.14f * Mathf.Abs(flap), 0.74f, e);
                float angle = i == 0 ? a : Mathf.PI - a, back = i == 0 ? a - 0.95f : Mathf.PI - a + 0.95f;
                organs[i].Angle = angle; organs[i].RadiusScale = reach;
                fore[i].localRotation = Quaternion.Euler(0f, 0f, angle * Mathf.Rad2Deg);
                fore[i].localScale = new Vector3(reach * 1.03f / Span, i == 0 ? 1f : -1f, 1f);
                hind[i].localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(back, i == 0 ? -1.25f : Mathf.PI + 1.25f, e) * Mathf.Rad2Deg);
                hind[i].localScale = new Vector3(0.8f + 0.12f * flap - 0.15f * e, i == 0 ? 1f : -1f, 1f);
                horns[i].localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(FightTime * 1.7f + i) * 4f);
            }
            Around.Fade(backlight, CurrentZ - Z);
            trunk.localPosition = new Vector3(0f, 0.25f * flap, 0f);
            Core.T.localPosition = new Vector3(0f, 0.25f * flap - R * 0.06f, -2.1f);
            Core.T.gameObject.SetActive(State == St.Fight && !organs[0].Alive && !organs[1].Alive);      // the ember is deep in the body until then
            transform.localScale = Vector3.one * small;
            for (int k = 0; k < flames.Count; k++)
            {
                float lick = 0.7f + 0.6f * Mathf.PerlinNoise(FightTime * 5f, k * 1.7f);
                flames[k].localScale = new Vector3(1f, lick, 1f) * burning;
            }
        }

        /// <summary>Its own fire takes it: the wings close over the body, the flame goes up through them, and what is left is ash.</summary>
        protected override IEnumerator Die()
        {
            folded = 0.35f; beat = 0.5f;
            foreach (Part p in organs) p.T.gameObject.SetActive(false);
            Material red = Look.Glow(new Color(1f, 0.2f, 0.03f), 1.5f), gold = Look.Glow(new Color(1f, 0.6f, 0.16f), 2f);
            for (int k = 0; k < 26; k++)
            {
                Transform f = new GameObject("Flame").transform;
                f.SetParent(Hull, false);
                float side = Forms.Hash(k, 5) * 2f - 1f;
                f.localPosition = new Vector3(side * R * 0.62f, R * (0.3f - 0.75f * Forms.Hash(k, 6) * (1f - 0.4f * Mathf.Abs(side))), -1.6f - Forms.Hash(k, 7));
                f.localRotation = Quaternion.Euler(0f, 0f, -side * 16f);
                f.localScale = Vector3.zero;
                float h = R * (0.22f + 0.24f * Forms.Hash(k, 8));
                MeshKit.Child(f, "Tongue", MeshKit.Pyramid(5, 0.55f, 1f), red, Vector3.zero, Vector3.zero).transform.localScale = new Vector3(1f, h, 1f);
                MeshKit.Child(f, "Heart", MeshKit.Pyramid(5, 0.3f, 1f), gold, new Vector3(0f, 0f, -0.35f), Vector3.zero).transform.localScale = new Vector3(1f, h * 0.55f, 1f);
                flames.Add(f);
            }
            AudioHub.I.Play(Sfx.BigBoom, 0.5f, 0.45f);
            bool alight = false;
            for (float t = 0f; t < 3.6f; t += Time.deltaTime)
            {
                float u = t / 3.6f;
                FightTime += Time.deltaTime;                    // it goes on moving, slower
                folded = Mathf.Clamp01(0.35f + t * 0.5f);
                burning = Tunnel.EaseInOut(t / 1.1f) * (1f - 0.35f * u);
                small = 1f - 0.72f * Mathf.Pow(u, 2.2f);
                BodyAngle = -Mathf.PI * 0.5f; BodyOut = 0.16f * u * u;
                if (!alight && t > 0.8f) { alight = true; Ignite(new Color(1f, 0.32f, 0.1f), 0.9f); foreach (Transform w in hind) w.GetChild(0).GetComponent<MeshRenderer>().sharedMaterial = Look.Lit(new Color(0.8f, 0.2f, 0.08f), 0.6f); AudioHub.I.Play(Sfx.WallPass, 0.8f, 0.35f); }
                if (Random.value < 0.5f) Effects.I.Sparkle(CentrePos + (Vector3)(Random.insideUnitCircle * R * small * 0.8f), Random.value < 0.5f ? Organ : Ash, 2, 1.3f);
                yield return null;
            }
            AudioHub.I.Play(Sfx.Boom, 0.7f, 0.35f);
            Vector3 at = CentrePos;
            foreach (Transform f in flames) f.gameObject.SetActive(false);
            Vfx.I.Fireball(at, 1.8f, Edge);
            Breakup.I.Wreck(Hull, at, Vector3.down * 2f, 0.7f, 1.9f, 0f, 60, 0.35f);          // charred, and falling to bits
            HideAll();
            Juice.I.Flash(new Color(1f, 0.5f, 0.25f), 0.25f);
            Effects.I.Debris(at, Ash, 18, 1.1f);
            for (float t = 0f; t < 1.8f; t += 0.06f)            // ash, coming down slowly
            {
                for (int i = 0; i < 3; i++) Effects.I.Sparkle(at + new Vector3(Random.Range(-4f, 4f), Random.Range(-2f, 3f) - t * 2.4f, Random.Range(-6f, 0f)), i == 0 && t < 0.9f ? Organ : Ash, 3, 1.4f);
                yield return Wait(0.06f);
            }
        }
    }

    /// <summary>
    /// The Emberwing's dust: it settles wherever you fly, and a moment later it catches, in the order you flew it. Keep
    /// moving, slowly, and never back over your own path. It is fire: a roll goes over it.
    /// </summary>
    public sealed class EmberTrail : Standing
    {
        const int Cells = 90;
        const float Fuse = 1.45f, Burn = 1.5f, Cell = Tunnel.TwoPi / Cells;
        readonly float[] lit = new float[Cells];         // when it catches; 0 for clean
        readonly Transform[] dust = new Transform[Cells], fire = new Transform[Cells];
        float dusting, way, last;
        int lastCell = -1;

        public static EmberTrail Lay(Game g, float dusting, Color color)
        {
            EmberTrail p = New<EmberTrail>(g.HazardRoot, "Ember Trail", 0.7f, dusting + Fuse + Burn - 0.7f, false);
            p.dusting = dusting;
            p.way = Random.value < 0.5f ? -1f : 1f;
            Material mote = Look.Glow(color, 0.9f), outer = Look.Glow(new Color(1f, 0.16f, 0.02f), 1.5f), hot = Look.Glow(new Color(1f, 0.42f, 0.06f), 2f), heart = Look.Glow(new Color(1f, 0.78f, 0.36f), 2.2f), glow = Look.Halo(new Color(1f, 0.3f, 0.06f), 0.42f);
            for (int i = 0; i < Cells; i++)
            {
                float a = (i + 0.5f) * Cell;
                p.dust[i] = new GameObject("Dust").transform;
                p.dust[i].SetParent(p.transform, false);
                p.fire[i] = new GameObject("Fire").transform;
                p.fire[i].SetParent(p.transform, false);
                foreach (Transform t in new[] { p.dust[i], p.fire[i] }) { t.localPosition = Tunnel.Ring(a); t.localRotation = Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg - 90f); t.gameObject.SetActive(false); }
                for (int k = 0; k < 6; k++)          // fine grit, thrown wide of the line and never in a row
                {
                    float h = Forms.Hash(i, k);
                    MeshKit.Child(p.dust[i], "Mote", MeshKit.Octa(0.1f, 0.05f, 0.05f), mote, new Vector3((k - 2.5f) * 0.11f, (Forms.Hash(k, i) - 0.5f) * 1.5f, (h - 0.5f) * 0.6f), new Vector3(0f, 0f, h * 180f), 0.45f + 0.75f * h);
                }
                for (int k = 0; k < 2; k++)          // two tongues a place, each its own height and lean
                {
                    float h = Forms.Hash(i * 2 + k, 9), lean = (Forms.Hash(i, 20 + k) - 0.5f) * 44f, x = (k - 0.5f) * 0.3f + (h - 0.5f) * 0.16f;
                    MeshKit.Child(p.fire[i], "Flame", MeshKit.Pyramid(4, 0.3f, 1f), outer, new Vector3(x, -0.55f, 0.1f * k), new Vector3(0f, 0f, lean)).transform.localScale = new Vector3(1f, 1.3f + 1.2f * h, 1f);
                    MeshKit.Child(p.fire[i], "Inner", MeshKit.Pyramid(4, 0.2f, 1f), hot, new Vector3(x, -0.5f, -0.22f), new Vector3(0f, 0f, lean * 0.8f)).transform.localScale = new Vector3(1f, 0.75f + 0.75f * h, 1f);
                }
                MeshKit.Child(p.fire[i], "Heart", MeshKit.Pyramid(4, 0.17f, 0.6f), heart, new Vector3(0f, -0.5f, -0.4f), Vector3.zero);
                if (i % 3 == 0) MeshKit.Child(p.fire[i], "Glow", Look.HaloCard, glow, new Vector3(0f, 0.1f, 0.3f), Vector3.zero, 3.4f);
            }
            g.AddHazard(p);
            return p;
        }

        static int CellOf(float a) => Mathf.FloorToInt(Mathf.Repeat(a, Tunnel.TwoPi) / Cell) % Cells;

        bool BurnsAt(int c, float at) => lit[c] > 0f && at >= lit[c] && at < lit[c] + Burn;

        protected override bool Covers(Vector2 p, float hull, float at)
        {
            if (p.magnitude < 0.75f) return false;
            float a = Mathf.Atan2(p.y, p.x);
            return BurnsAt(CellOf(a), at) || BurnsAt(CellOf(a - 0.05f), at) || BurnsAt(CellOf(a + 0.05f), at);
        }

        // Every place you wait will burn, so the answer is a lane: slowly round, one way, ahead of the flame.
        public override bool Threatens(float angle, float within) => base.Threatens(angle, Mathf.Min(within, 0.4f));
        public override float LaneAt(float angle) => Age < dusting + Fuse ? angle + 0.14f * way : float.NaN;

        void Dust(float from, float to)
        {
            int n = Mathf.CeilToInt(Mathf.Abs(Tunnel.Delta(from, to)) / (Cell * 0.5f)) + 1;
            for (int i = 0; i <= n; i++)
            {
                int c = CellOf(from + Tunnel.Delta(from, to) * i / n);
                if (lit[c] > 0f && Age < lit[c] + Burn) continue;
                lit[c] = Age + Fuse;
            }
        }

        protected override void Draw(float dt)
        {
            PlayerShip ship = Game.I.Player;
            if (Age > 0.25f && Age < dusting)
            {
                if (ship.Alive && !ship.Rolling) { Dust(lastCell < 0 ? ship.Angle : last, ship.Angle); last = ship.Angle; lastCell = 0; }
                else lastCell = -1;                 // in a roll it is off the ring, and nothing settles
                if (Random.value < 0.5f) Effects.I.Sparkle(Tunnel.Ring(Random.value * Tunnel.TwoPi) + Vector3.forward * Random.Range(0f, 9f), new Color(1f, 0.62f, 0.5f), 1, 0.8f);
            }
            for (int i = 0; i < Cells; i++)
            {
                bool dusted = lit[i] > 0f && Age < lit[i], burning = BurnsAt(i, Age);
                if (dust[i].gameObject.activeSelf != dusted) dust[i].gameObject.SetActive(dusted);
                if (fire[i].gameObject.activeSelf != burning)
                {
                    fire[i].gameObject.SetActive(burning);
                    if (burning && i % 4 == 0) { AudioHub.I.Play(Sfx.WallPass, 0.35f, 1.7f); Effects.I.Sparks(fire[i].position, new Color(1f, 0.7f, 0.3f), 2); }
                }
                if (dusted) dust[i].localScale = Vector3.one * (0.8f + 0.5f * Mathf.Abs(Mathf.Sin(Age * 6f + i * 1.7f)));
                if (burning)
                {
                    float t = Age - lit[i], h = Mathf.Clamp01(t / 0.12f) * Mathf.Clamp01((Burn - t) / 0.3f);
                    fire[i].localScale = new Vector3(1f, h * (0.75f + 0.45f * Mathf.PerlinNoise(Age * 7f, i * 0.7f)), 1f);
                }
            }
        }
    }

    /// <summary>
    /// Stage 32: a titan of round boulders curled on its side, plated along the back, two shut eyes glowing at the seams. When
    /// it turns over the whole tunnel turns with it, and the boulders lying loose in the bottom come rolling round the ring to
    /// wherever the bottom is now. Each turn leaves the back of its neck open.
    /// </summary>
    public sealed class Sleeper : KitBoss
    {
        static readonly Color Rock = new Color(0.86f, 0.78f, 0.74f), Dark = new Color(0.44f, 0.38f, 0.44f), Moss = new Color(0.58f, 0.68f, 0.54f), Eye = new Color(0.4f, 1f, 0.78f), Sore = new Color(1f, 0.3f, 0.1f);
        static Vector2 V(float x, float y) => new Vector2(x, y);
        const float Neck = 2.2f, TurnTime = 1.5f;
        readonly Transform[] eyes = new Transform[2], collar = new Transform[2];
        Transform body, arm, knee, backlight;
        Part nape;
        Timed gap;
        float down = -Mathf.PI * 0.5f, breath, open, stir, wide = 0.24f, lying;
        float rolled;           // degrees the tunnel stands at

        protected override Surface Made => Surface.Rock;
        protected override float MadeTile => 4f;
        protected override float Uptime => 0.3f;
        protected override float Grade => 0.3f;

        protected override void Build()
        {
            Body.Radius = R * 0.62f;
            backlight = Around.Backlight(Hull, new Color(0.3f, 0.75f, 0.7f), 0.3f, R * 3f);
            body = new GameObject("Curl").transform;
            body.SetParent(Hull, false);
            // Curled up: back along the top left, head tucked in at the right, knees drawn up under it.
            Sculpt mass = new Sculpt(), armour = new Sculpt(), cracks = new Sculpt();
            mass.Lump(new Vector3(-R * 0.1f, 0f, 0.6f), new Vector3(R * 0.56f, R * 0.5f, R * 0.32f), Quaternion.identity, 0.06f, 11, 7);
            mass.Lump(new Vector3(-R * 0.38f, R * 0.2f, 0f), new Vector3(R * 0.3f, R * 0.34f, R * 0.28f), Quaternion.Euler(0f, 0f, 30f), 0.06f, 9, 6);       // shoulder
            mass.Lump(new Vector3(-R * 0.22f, -R * 0.36f, 0f), new Vector3(R * 0.36f, R * 0.28f, R * 0.28f), Quaternion.Euler(0f, 0f, 14f), 0.06f, 9, 6);     // haunch
            for (int k = 0; k < 7; k++)
            {
                // Slabs down its back, each lapped over the next, and light in the joints.
                float a = 2.95f - k * 0.36f, big = 1f - 0.07f * Mathf.Abs(k - 3);
                Quaternion q = Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg - 90f);
                Vector3 at = Around.At(a, R * 0.62f, -0.3f);
                var rings = new List<Vector3[]>();
                foreach (var (y, w, d) in new[] { (-0.16f, 0.13f, 1.5f), (0f, 0.165f, 1.9f), (0.13f, 0.12f, 1.2f), (0.24f, 0.035f, 0.35f) })
                    rings.Add(new[] { at + q * new Vector3(-R * w * big, R * y * big, -d * 0.5f), at + q * new Vector3(0f, R * y * big, -d), at + q * new Vector3(R * w * big, R * y * big, -d * 0.6f), at + q * new Vector3(R * w * big, R * y * big, d * 0.6f), at + q * new Vector3(-R * w * big, R * y * big, d * 0.6f) });
                Forms.Loft(armour, rings);
                if (k < 6) cracks.Beam(Around.At(a - 0.18f, R * 0.44f, -1.5f), Around.At(a - 0.18f, R * 0.72f, -1.2f), 0.13f);
            }
            // Old fractures over the flank, lit from inside.
            Vector3 Flank(float x, float y) { float u = (x + 0.1f) / 0.56f, v = y / 0.5f; return new Vector3(R * x, R * y, 0.6f - R * 0.33f * Mathf.Sqrt(Mathf.Max(0.02f, 1f - u * u - v * v)) - 0.12f); }
            foreach (Vector2[] run in new[] { new[] { V(-0.12f, 0.36f), V(-0.06f, 0.24f), V(-0.12f, 0.12f), V(-0.02f, 0f), V(-0.08f, -0.12f) }, new[] { V(-0.12f, 0.12f), V(-0.22f, 0.06f), V(-0.27f, -0.05f) }, new[] { V(-0.02f, 0f), V(0.08f, -0.08f), V(0.12f, -0.2f), V(0.22f, -0.27f) } })
                for (int i = 0; i + 1 < run.Length; i++) cracks.Beam(Flank(run[i].x, run[i].y), Flank(run[i + 1].x, run[i + 1].y), 0.15f - 0.025f * i);
            Forms.Put(body, "Mass", mass, Skins.Of(Surface.Rock, Dark * 0.36f, 4f, 0.03f));
            Forms.Put(body, "Back", armour, Skins.Of(Surface.Rock, Rock * 0.36f, 4f, 0.03f));
            Forms.Put(body, "Cracks", cracks, Look.Glow(Eye, 1.1f));

            // The head: one block of cut stone, all brow, with two narrow seams of light far back under it.
            Transform head = new GameObject("Head").transform;
            head.SetParent(body, false);
            head.localPosition = new Vector3(R * 0.34f, R * 0.08f, -2.4f);
            head.localRotation = Quaternion.Euler(0f, 0f, -18f);
            Sculpt skull = new Sculpt(), brow = new Sculpt(), pit = new Sculpt(), scars = new Sculpt();
            Vector3[] Ring(float y, float w, float front, float back) => new[] { new Vector3(0f, y, -front) * R, new Vector3(w * 0.55f, y, -front * 0.86f) * R, new Vector3(w, y, -front * 0.25f) * R, new Vector3(w * 0.8f, y, back) * R, new Vector3(-w * 0.8f, y, back) * R, new Vector3(-w, y, -front * 0.25f) * R, new Vector3(-w * 0.55f, y, -front * 0.86f) * R };
            Forms.Loft(skull, new[] { Ring(-0.44f, 0.13f, 0.2f, 0.06f), Ring(-0.3f, 0.23f, 0.29f, 0.16f), Ring(-0.12f, 0.27f, 0.27f, 0.22f), Ring(0.02f, 0.33f, 0.24f, 0.26f), Ring(0.16f, 0.36f, 0.33f, 0.26f), Ring(0.33f, 0.29f, 0.27f, 0.22f), Ring(0.45f, 0.13f, 0.12f, 0.12f) });
            for (int s = -1; s <= 1; s += 2)
            {
                // The brow comes down to a point between the eyes; the cheek rises to meet its outer end.
                brow.Tube(new[] { new Vector3(0f, -R * 0.03f, -R * 0.37f), new Vector3(s * R * 0.17f, R * 0.1f, -R * 0.36f), new Vector3(s * R * 0.36f, R * 0.22f, -R * 0.16f), new Vector3(s * R * 0.47f, R * 0.36f, R * 0.02f) }, new[] { R * 0.05f, R * 0.085f, R * 0.075f, 0f }, 5);
                brow.Tube(new[] { new Vector3(s * R * 0.35f, R * 0.02f, -R * 0.1f), new Vector3(s * R * 0.22f, -R * 0.13f, -R * 0.28f), new Vector3(s * R * 0.11f, -R * 0.36f, -R * 0.28f) }, new[] { R * 0.05f, R * 0.07f, 0f }, 5);
                pit.Lump(new Vector3(s * R * 0.17f, -R * 0.015f, -R * 0.22f), new Vector3(R * 0.15f, R * 0.075f, R * 0.075f), Quaternion.Euler(0f, 0f, s * 20f), 0f, 8, 5);
                scars.Beam(new Vector3(s * R * 0.2f, -R * 0.09f, -R * 0.33f), new Vector3(s * R * 0.16f, -R * 0.27f, -R * 0.335f), 0.09f);
            }
            Forms.Put(head, "Skull", skull, Skins.Of(Surface.Rock, Rock * 0.82f * 0.36f, 4f, 0.03f));
            Forms.Put(head, "Brow", brow, Skins.Of(Surface.Rock, Rock * 0.36f, 4f, 0.03f));
            Forms.Put(head, "Sockets", pit, Look.Lit(new Color(0.05f, 0.04f, 0.07f)));
            Forms.Put(head, "Scars", scars, Look.Glow(Eye, 0.7f));
            for (int s = 0; s < 2; s++)
            {
                eyes[s] = new GameObject("Eye").transform;
                eyes[s].SetParent(head, false);
                eyes[s].localPosition = new Vector3((s * 2 - 1) * R * 0.165f, -R * 0.015f, -R * 0.31f);
                eyes[s].localRotation = Quaternion.Euler(0f, 0f, (s * 2 - 1) * 24f);
                MeshKit.Child(eyes[s], "Glow", MeshKit.Octa(R * 0.105f, R * 0.06f, 0.2f), Look.Glow(Eye, 2.2f), Vector3.zero, Vector3.zero);
            }
            var moss = new Sculpt();
            for (int k = 0; k < 9; k++)       // pale growth in the joints of its back
            {
                float h = Forms.Hash(k, 2);
                moss.Lump(Around.At(2.9f - k * 0.26f, R * (0.5f + 0.1f * h), -1.5f), new Vector3(R * (0.05f + 0.04f * h), R * 0.03f, 0.3f), Quaternion.Euler(0f, 0f, k * 40f), 0.2f, 7, 4);
            }
            Forms.Put(body, "Moss", moss, Look.Lit(Moss, 0.04f));
            arm = new GameObject("Arm").transform;
            arm.SetParent(body, false);
            arm.localPosition = new Vector3(-R * 0.36f, -R * 0.02f, -1.9f);
            Sculpt limb = new Sculpt(), hand = new Sculpt(), leg = new Sculpt();
            limb.Tube(new[] { new Vector3(-R * 0.02f, R * 0.12f, 0.6f), new Vector3(0f, -R * 0.1f, -0.2f), new Vector3(R * 0.12f, -R * 0.34f, -0.5f), new Vector3(R * 0.36f, -R * 0.46f, -0.7f), new Vector3(R * 0.54f, -R * 0.46f, -0.7f) }, new[] { R * 0.15f, R * 0.15f, R * 0.14f, R * 0.13f, R * 0.1f }, 7);
            for (int k = 0; k < 4; k++)       // a great blunt hand, closed on the rock
            {
                Vector3 p = new Vector3(R * (0.58f + 0.015f * k), -R * (0.36f + 0.075f * k), -0.8f);
                hand.Tube(new[] { p, p + new Vector3(R * 0.13f, R * 0.01f, -0.6f), p + new Vector3(R * 0.2f, -R * 0.03f, -0.1f) }, new[] { R * 0.046f, R * 0.044f, R * 0.026f }, 5);
            }
            Forms.Put(arm, "Limb", limb, Skins.Of(Surface.Rock, Rock * 0.9f * 0.36f, 4f, 0.03f));
            Forms.Put(arm, "Hand", hand, Skins.Of(Surface.Rock, Rock * 0.36f, 4f, 0.03f));
            knee = new GameObject("Knees").transform;
            knee.SetParent(body, false);
            leg.Tube(new[] { new Vector3(-R * 0.34f, -R * 0.4f, -0.8f), new Vector3(0f, -R * 0.62f, -1f), new Vector3(R * 0.28f, -R * 0.6f, -1f), new Vector3(R * 0.36f, -R * 0.42f, -0.4f) }, new[] { R * 0.17f, R * 0.17f, R * 0.16f, R * 0.1f }, 7);
            Forms.Put(knee, "Leg", leg, Skins.Of(Surface.Rock, Dark * 0.36f, 4f, 0.03f));

            // The gap at the back of its neck: two stones that part on something sore. (+Y is inward here.)
            nape = WeakPoint("Nape", Neck, 0.5f, 62, Sore, 0.86f, -0.9f);
            Lamp(nape.T, MeshKit.Octa(R * 0.2f, R * 0.13f, 0.5f), Vector3.zero);
            for (int s = 0; s < 2; s++) collar[s] = Ball(nape.T, R * 0.2f, Vector3.zero, (s == 0 ? Rock : Dark) * 0.34f, 0f, 0.12f, s + 2);
            Heart("Core", 44, Sore, R * 0.17f, -3.4f);
            Core.T.localPosition = new Vector3(-R * 0.3f, R * 0.2f, -3.2f);
            Guard(gap = new Timed(1f), nape, Core);
        }

        protected override IEnumerator Round()
        {
            Scree loose = Scree.Fall(G, down, Halved ? 6 : 5, 1.5f);
            yield return Wait(2.1f);
            int turns = Halved ? 2 : 1;
            for (int i = 0; i < turns; i++)
            {
                // Which way it stirs is which way it will go. Halved, the second time it goes right over.
                float turn = (Random.value < 0.5f ? 1f : -1f) * (i == 1 ? Mathf.PI : Mathf.PI * 0.5f);
                AudioHub.I.Play(Sfx.Warning, 0.6f, 0.45f);
                loose.Tip(turn, 1.15f, TurnTime);
                yield return TurnOver(turn, 1.15f);
                gap.Show(Halved ? 3.1f : 4.6f);
                yield return Wait(0.5f);
                for (int k = 0; k < (Halved ? 1 : 2); k++) { Hurl(G.Player.Angle, Dark, 0.9f, 10f); yield return Wait(Halved ? 1.2f : 1.7f); }
            }
            loose.Clear();
            yield return Wait(0.9f);
        }

        IEnumerator TurnOver(float turn, float warn)
        {
            for (float t = 0f; t < warn; t += Time.deltaTime) { stir = Mathf.Sin(t * 9f) * 2f + turn * 5f * Tunnel.EaseInOut(t / warn); wide = 0.24f + 0.14f * t; yield return null; }
            float from = rolled, spin = Spin;
            AudioHub.I.Play(Sfx.BigBoom, 0.6f, 0.4f);
            for (float t = 0f; t < 1f;)
            {
                t += Time.deltaTime / TurnTime;
                float e = Tunnel.EaseInOut(t);
                rolled = from + turn * Mathf.Rad2Deg * e;
                Spin = Tunnel.Wrap(spin - turn * 0.8f * e);           // over it goes, further than the world does
                stir = turn * 5f * (1f - e);
                Tilt();
                Juice.I.Shake(0.05f);
                yield return null;
            }
            wide = 0.24f;
            down = Tunnel.Wrap(down + turn);
            Juice.I.Shake(0.5f);
            AudioHub.I.Play(Sfx.Boom, 0.8f, 0.4f);
        }

        void Tilt() { if (Railscape.I != null) Railscape.I.SpinDeg = rolled; }

        protected override void OnPartDestroyed(Part p) { AudioHub.I.Play(Sfx.Boom, 0.7f, 0.5f); foreach (Transform c in collar) c.gameObject.SetActive(false); }
        protected override void OnHalved() { foreach (Transform e in eyes) e.GetChild(0).GetComponent<MeshRenderer>().sharedMaterial = Look.Glow(new Color(1f, 0.75f, 0.2f), 2.2f); }

        protected override void Pose(float dt)
        {
            breath += dt * (State == St.Dying ? 0.8f : 1.5f);
            float swell = Mathf.Sin(breath);
            CoreOpen = State == St.Fight && !nape.Alive && gap.Open(Core);
            Core.T.gameObject.SetActive(State == St.Fight && !nape.Alive);
            open = Mathf.MoveTowards(open, State == St.Fight && gap.Open(nape) ? 1f : 0f, dt * 4f);
            for (int s = 0; s < 2; s++) collar[s].localPosition = new Vector3((s * 2 - 1) * R * (0.06f + 0.2f * open), 0f, Mathf.Lerp(-0.7f, 0f, open));
            Around.Fade(backlight, CurrentZ - Z);
            body.localScale = new Vector3(1f + 0.018f * swell, 1f + 0.03f * swell, 1f + 0.05f * swell);
            body.localRotation = Quaternion.Euler(0f, 0f, stir + lying);
            arm.localRotation = Quaternion.Euler(0f, 0f, 4f * swell + stir * 1.4f);
            knee.localRotation = Quaternion.Euler(0f, 0f, -3f * swell - stir);
            foreach (Transform e in eyes) e.localScale = new Vector3(1.15f, Mathf.Max(0.1f, wide), 1f);
        }

        /// <summary>Its eyes open, look at nothing, and go dark; the tunnel turns back the right way up, and the stones settle over it.</summary>
        protected override IEnumerator Die()
        {
            foreach (Transform e in eyes) e.GetChild(0).GetComponent<MeshRenderer>().sharedMaterial = Look.Glow(Eye, 2.8f);
            float from = rolled, home = Mathf.Round(rolled / 360f) * 360f;
            for (float t = 0f; t < 1.1f; t += Time.deltaTime) { wide = Mathf.Lerp(0.24f, 1.5f, Tunnel.EaseOut(t / 0.5f)); yield return null; }
            yield return Wait(0.5f);
            Material cold = Look.Lit(new Color(0.1f, 0.12f, 0.13f)), dim = Look.Glow(Eye, 0.5f);
            for (int i = 0; i < 5; i++) { foreach (Transform e in eyes) e.GetChild(0).GetComponent<MeshRenderer>().sharedMaterial = i % 2 == 0 ? dim : cold; yield return Wait(0.1f); }
            foreach (Transform e in eyes) e.GetChild(0).GetComponent<MeshRenderer>().sharedMaterial = cold;
            for (float t = 0f; t < 1f; t += Time.deltaTime / 2.2f)
            {
                float e = Tunnel.EaseInOut(t);
                rolled = Mathf.Lerp(from, home, e);
                Tilt();
                wide = Mathf.Lerp(1.5f, 0.04f, e * 1.3f);
                lying = 24f * e;
                BodyAngle = -Mathf.PI * 0.5f; BodyOut = 0.35f * e;
                yield return null;
            }
            rolled = home; Level();
            // Settling: dust, and it is only a heap of stones again.
            for (int i = 0; i < 9; i++)
            {
                Effects.I.Debris(CentrePos + new Vector3(Random.Range(-0.8f, 0.8f) * R, -R * 0.6f, -2f), Rock, 4, 1.2f);
                AudioHub.I.Play(Sfx.Hit, 0.5f, Random.Range(0.25f, 0.4f));
                Juice.I.Shake(0.12f);
                if (i == 4) foreach (Transform e in eyes) e.gameObject.SetActive(false);
                yield return Wait(0.16f);
            }
            backlight.gameObject.SetActive(false);
            AudioHub.I.Play(Sfx.BigBoom, 0.7f, 0.3f);
            Breakup.I.Wreck(Hull, CentrePos, new Vector3(0f, -2.5f, 3f), 0.55f, 2.4f, 0f, 110, 0f);          // cold stone: it comes apart and drifts off among the rest
            HideAll();
            yield return Wait(1.6f);
        }

        /// <summary>The camera back to its own count of turns, with nothing to unwind.</summary>
        void Level()
        {
            if (Railscape.I == null) return;
            float whole = Mathf.Round(Railscape.I.SpinDeg / 360f) * 360f;
            if (Juice.I != null) Juice.I.ShiftRoll(whole);
            Railscape.I.SpinDeg = 0f;
            rolled = 0f;
        }

        void OnDestroy() { if (rolled != 0f) Level(); }
    }

    /// <summary>
    /// The Sleeper's boulders: a heap lying in the bottom of the ring. When the tunnel tips they shiver towards the side
    /// they will go, then roll round to the new bottom; tipped right over, they go both ways at once, and only the place
    /// they came from is clear. Solid.
    /// </summary>
    public sealed class Scree : Standing
    {
        const float Size = 0.17f, Space = 0.33f;
        readonly List<Transform> rocks = new List<Transform>();
        readonly List<Transform> hot = new List<Transform>();
        float bottom, turn, tipAt = float.MaxValue, stir, roll;
        bool rumbled;

        public static Scree Fall(Game g, float bottom, int count, float warn)
        {
            Scree s = New<Scree>(g.HazardRoot, "Scree", warn, 40f, true);
            s.bottom = bottom;
            for (int i = 0; i < count; i++)
            {
                Transform t = new GameObject("Boulder").transform;
                t.SetParent(s.transform, false);
                MeshKit.Child(t, "Rock", MeshKit.Ico(Size, 1, 0.16f, i % 6), Look.Lit(i % 2 == 0 ? new Color(0.66f, 0.58f, 0.7f) : new Color(0.5f, 0.44f, 0.58f), 0.15f), Vector3.zero, Vector3.zero);
                for (int k = 0; k < 3; k++) MeshKit.Child(t, "Moss", MeshKit.Ico(Size * 0.34f, 1, 0.3f, k), Look.Lit(new Color(0.58f, 0.68f, 0.54f), 0.04f), Around.At(k * 2.1f, Size * 0.86f, -0.05f), Vector3.zero);
                s.rocks.Add(t);
                Transform rim = new GameObject("Rim").transform;          // heat round its edge, broken where the rock is broken
                rim.SetParent(s.transform, false);
                for (int k = 0; k < 4; k++) MeshKit.Child(rim, "Heat", MeshKit.Arc(Size * 1.0f, Size * 1.1f, k * 1.571f + i, 0.9f + 0.4f * Forms.Hash(i, k), 7, 0.04f), Look.Glow(new Color(1f, 0.26f, 0.06f), 2.2f), Vector3.zero, Vector3.zero);
                s.hot.Add(rim);
            }
            s.Draw(0f);
            g.AddHazard(s);
            return s;
        }

        /// <summary>The tunnel will turn by this much: a stir for so long, then they roll for so long.</summary>
        public void Tip(float by, float stirFor, float rollFor)
        {
            bottom = Tunnel.Wrap(bottom + (tipAt < float.MaxValue ? turn : 0f));
            turn = by; stir = stirFor; roll = rollFor; tipAt = Age; rumbled = false;
        }

        public void Clear() => Hold = Mathf.Min(Hold, Age - WarnTime);

        float AngleOf(int i, float at)
        {
            float off = (i - (rocks.Count - 1) * 0.5f) * Space, t = at - tipAt;
            if (tipAt == float.MaxValue || t <= 0f) return bottom + off;
            bool over = Mathf.Abs(turn) > 2f;
            float way = over ? (off >= 0f ? 1f : -1f) : Mathf.Sign(turn);
            if (t < stir) return bottom + off + way * 0.05f * (0.5f - 0.5f * Mathf.Cos(t * 16f)) * Mathf.Clamp01(t * 2f);
            // The nearest to the new bottom go first; they run a little past it and back.
            float late = 0.12f * (over ? (rocks.Count - 1) * 0.5f - Mathf.Abs(off / Space) : way > 0f ? rocks.Count - 1 - i : i) * 0.5f;
            float u = Mathf.Clamp01((t - stir - late) / (roll * (over ? 1.25f : 1f)));
            float gone = Tunnel.EaseInOut(u) + 0.05f * Mathf.Sin(u * Mathf.PI * 2f) * u;
            // Right over, each half ends the other way about, so that they meet in a heap and not on top of each other.
            float sweep = over ? way * (Mathf.PI - Mathf.Abs(off) * 2f) : Mathf.Abs(turn) * way;
            return bottom + off + sweep * gone;
        }

        protected override bool Covers(Vector2 p, float hull, float at)
        {
            for (int i = 0; i < rocks.Count; i++)
            {
                float a = AngleOf(i, at);
                if (Vector2.Distance(p, new Vector2(Mathf.Cos(a), Mathf.Sin(a))) < Size + hull) return true;
            }
            return false;
        }

        protected override void Draw(float dt)
        {
            float k = Warned01, z = Left01 > 0f ? -14f * Left01 * Left01 : 110f * (1f - k * k);
            transform.localPosition = new Vector3(0f, 0f, z);
            transform.localScale = Vector3.one * Tunnel.ConeRadius(Mathf.Max(0f, z));
            bool going = tipAt < float.MaxValue && Age > tipAt + stir;
            if (going && !rumbled) { rumbled = true; AudioHub.I.Play(Sfx.BigBoom, 0.5f, 0.6f); }
            for (int i = 0; i < rocks.Count; i++)
            {
                float a = AngleOf(i, Age);
                rocks[i].localPosition = hot[i].localPosition = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
                rocks[i].localRotation = Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg * (1f - 1f / Size));
                if (going && Age < tipAt + stir + roll && Random.value < 0.2f) Effects.I.Sparks(rocks[i].position * 1.12f, new Color(1f, 0.75f, 0.5f), 1);
            }
        }
    }

    /// <summary>
    /// Stage 34: some hundreds of metal flakes that hold a shape for a while. As a raptor it strikes where you are; as a dart it
    /// flies through your side of the ring; as a folded blade it lies right across the tunnel and turns. Between shapes it is
    /// only loose metal, wheeling, with a caged red node at its middle, off to one side.
    /// </summary>
    public sealed class Shoal : KitBoss
    {
        const int Count = 300, Talon = 45;          // the last of them are the leg that strikes
        enum Shape { Loose, Raptor, Dart, Blade }
        sealed class Leaf { public Transform T; public MeshRenderer Body, Trim; public Vector3 From; public Quaternion Lay; public float Late, Phase, Orbit, Reach; public bool Hard; public Vector3 Out; }

        readonly List<Leaf> leaves = new List<Leaf>();
        readonly Vector3[] spots = new Vector3[Count];         // the shape, about the body's middle, in world units
        readonly float[] slant = new float[Count], girth = new float[Count];
        Shape shape = Shape.Loose;
        Timed node;
        float folded = 1f, stab, stabAt, face, foldTime = 0.9f;
        BladeSweep blade;
        bool flying;

        protected override float Uptime => 0.235f;
        protected override float Grade => 0.3f;
        protected override float BodyDepth => 1.6f;

        protected override void Build()
        {
            if (!Haze.On) Haze.Over(G, Haze.Ink, 24f, 150f, 0.85f);
            Body.Radius = R * 0.34f;
            Transform flock = NewNode("Flock");
            for (int i = 0; i < Count; i++)
            {
                var (t, body, trim) = Flake.Make(flock);
                leaves.Add(new Leaf { T = t, Body = body, Trim = trim, Late = Random.Range(0f, 0.4f), Phase = Random.value * 20f, Orbit = Random.Range(0.6f, 1.5f), Reach = Mathf.Lerp(0.3f, 1.05f, Mathf.Sqrt(Random.value)), Lay = Random.rotation });
            }
            Heart("Node", 100, Flake.Node, R * 0.21f, -2.4f);
            // The cage it is carried in: bent bars closing on the node from behind.
            var cage = new Sculpt();
            for (int k = 0; k < 6; k++)
            {
                float a = k * Tunnel.TwoPi / 6f, twist = 0.35f;
                cage.Tube(new[] { Around.At(a - twist, R * 0.1f, 1.7f), Around.At(a, R * 0.3f, 0.9f), Around.At(a + twist, R * 0.34f, -0.4f), Around.At(a + twist * 2f, R * 0.24f, -1.4f) }, new[] { 0.16f, 0.17f, 0.12f, 0f }, 5);
            }
            Forms.Put(Core.T, "Cage", cage, Look.Lit(new Color(0.42f, 0.46f, 0.58f), 0.05f));
            Guard(node = new Timed(1f), Core);
        }

        // ---- the shapes

        /// <summary>Spread this many flakes, from the first given, along these lines, each with its share, in the order given.</summary>
        void Along(int first, int count, params (Vector2 a, Vector2 b, float wide, float share, float tip)[] lines)
        {
            float all = 0f;
            foreach (var l in lines) all += l.share;
            int n = 0;
            for (int k = 0; k < lines.Length; k++)
            {
                var l = lines[k];
                int here = k == lines.Length - 1 ? count - n : Mathf.RoundToInt(count * l.share / all);
                Vector2 d = l.b - l.a, side = new Vector2(-d.y, d.x).normalized;
                for (int i = 0; i < here && n < count; i++, n++)
                {
                    float u = (i + 0.5f) / here, thin = Mathf.Lerp(1f, l.tip, u);
                    spots[first + n] = (Vector3)((l.a + d * u + side * (i % 3 - 1) * l.wide * thin) * R) + Vector3.back * (0.3f * (i % 3));
                    girth[first + n] = thin;
                    slant[first + n] = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
                }
            }
        }

        static Vector2 V(float x, float y) => new Vector2(x, y);

        void Take(Shape next)
        {
            shape = next; folded = 0f;
            foreach (Leaf l in leaves) l.From = l.T.localPosition;
            if (next == Shape.Raptor)
            {
                // Seen head on, stooping: wings up and spread, tail fanned, hooked beak, and the leg that strikes.
                var lines = new List<(Vector2 a, Vector2 b, float wide, float share, float tip)>
                {
                    (V(0f, 0.3f), V(0f, -0.38f), 0.095f, 24f, 0.6f), (V(0f, 0.3f), V(0.05f, 0.5f), 0.05f, 9f, 0.9f), (V(0.05f, 0.52f), V(0.25f, 0.36f), 0.03f, 7f, 0.35f)
                };
                for (int s = -1; s <= 1; s += 2)
                {
                    lines.Add((V(0.08f * s, 0.14f), V(0.42f * s, 0.6f), 0.065f, 15f, 0.8f));
                    lines.Add((V(0.42f * s, 0.6f), V(1.02f * s, 0.74f), 0.05f, 14f, 0.45f));
                    for (int k = 0; k < 8; k++)          // the flight feathers, each swept farther out than the last
                    {
                        float u = k / 7f, a = Mathf.Lerp(-1.75f, -0.15f, u), len = 0.34f + 0.26f * Mathf.Sin(u * 2.4f);
                        Vector2 root = u < 0.4f ? Vector2.Lerp(V(0.16f, 0.24f), V(0.42f, 0.56f), u / 0.4f) : Vector2.Lerp(V(0.42f, 0.56f), V(0.94f, 0.7f), (u - 0.4f) / 0.6f), to = root + V(Mathf.Cos(a), Mathf.Sin(a)) * len;
                        lines.Add((V(root.x * s, root.y), V(to.x * s, to.y), 0.026f, 9f, 0.3f));
                    }
                }
                for (int k = -2; k <= 2; k++) lines.Add((V(0f, -0.34f), V(0.15f * k, -0.86f + 0.035f * k * k), 0.026f, 7f, 0.4f));
                Along(0, Count - Talon, lines.ToArray());
                Along(Count - Talon, Talon, (V(0.1f, -0.12f), V(0.34f, -0.34f), 0.035f, 12f, 0.9f), (V(0.34f, -0.34f), V(0.28f, -0.56f), 0.022f, 12f, 0.8f), (V(0.28f, -0.56f), V(0.42f, -0.78f), 0.055f, 16f, 0.5f));
            }
            else if (next == Shape.Dart)
                Along(0, Count, (V(0f, 0.75f), V(-0.72f, -0.6f), 0.05f, 24f, 0.8f), (V(0f, 0.75f), V(0.72f, -0.6f), 0.05f, 24f, 0.8f), (V(0f, 0.75f), V(0f, -0.72f), 0.03f, 22f, 0.8f),
                    (V(-0.72f, -0.6f), V(-0.06f, -0.34f), 0.05f, 14f, 0.8f), (V(0.72f, -0.6f), V(0.06f, -0.34f), 0.05f, 14f, 0.8f), (V(-0.34f, 0f), V(0f, -0.2f), 0.1f, 12f, 0.8f), (V(0.34f, 0f), V(0f, -0.2f), 0.1f, 12f, 0.8f));
            AudioHub.I.Play(Sfx.WallPass, 0.7f, next == Shape.Loose ? 0.8f : 1.4f);
        }

        // ---- the fight

        protected override IEnumerator Round()
        {
            // Raptor: it draws up its leg, and the talons come down where you are.
            yield return Fold(Shape.Raptor);
            for (int i = 0; i < (Halved ? 4 : 3); i++)
            {
                float at = G.Player.Angle, warn = Halved ? 0.85f : 1f;
                stabAt = at;
                TalonStrike.Aim(G, at, warn, 0.35f);
                for (float t = 0f; t < warn; t += Time.deltaTime) { stab = -0.25f * Tunnel.EaseInOut(t / warn * 1.4f) + (t > warn - 0.12f ? 1.25f * (t - warn + 0.12f) / 0.12f : 0f); yield return null; }
                stab = 1f;
                Juice.I.Shake(0.3f);
                yield return Wait(0.35f);
                for (float t = 0f; t < 0.3f; t += Time.deltaTime) { stab = 1f - t / 0.3f; yield return null; }
                stab = 0f;
            }
            yield return Unfold();

            // Dart: nose to you, and through.
            yield return Fold(Shape.Dart);
            for (int i = 0; i < (Halved ? 2 : 1); i++)
            {
                flying = true;
                face = G.Player.Angle;
                yield return Charge(face, 1f, 1.1f, 0.95f);
                flying = false;
            }
            yield return Unfold();

            // Blade: one edge from wall to wall, turning; halved, it turns back on itself.
            shape = Shape.Blade; folded = 0f;
            foreach (Leaf l in leaves) l.From = l.T.localPosition;
            AudioHub.I.Play(Sfx.WallPass, 0.7f, 1.8f);
            blade = BladeSweep.Open(G, G.Player.Angle + Mathf.PI * 0.5f, (Random.value < 0.5f ? -1f : 1f) * (Halved ? 1.55f : 1.2f), 1.4f, Halved ? 5.4f : 4f, Halved);
            foldTime = 1.3f;
            yield return Until(blade);
            blade = null; foldTime = 0.9f;
            yield return Unfold();
        }

        IEnumerator Fold(Shape next)
        {
            StartCoroutine(Home(0.8f));
            Take(next);
            yield return Wait(1.1f);
        }

        /// <summary>It comes undone, and what was in the middle of it is out in the open, over on one side.</summary>
        IEnumerator Unfold()
        {
            Take(Shape.Loose);
            float side = G.Player.Angle + Random.Range(1f, 2.4f) * (Random.value < 0.5f ? -1f : 1f);
            yield return Glide(0.7f, side, 0.6f, Z);
            node.Show(Halved ? 2.7f : 3.1f);
            for (int i = 0; i < 3; i++) { yield return AimedBurst(() => CentrePos, Halved ? 2 : 1, 0.16f, 13f); yield return Wait(Halved ? 0.65f : 0.85f); }
            yield return Wait(0.4f);
        }

        protected override void OnHalved() { foreach (Leaf l in leaves) l.Trim.sharedMaterial = Look.Glow(Flake.Hot, 1.8f); }

        /// <summary>As the dart it is as wide as its wings, lying across the way it is pointing.</summary>
        protected internal override bool Touches(Vector2 at, float hull)
        {
            Vector2 d = at - (Vector2)BodyPos, up = new Vector2(Mathf.Cos(face), Mathf.Sin(face)), across = new Vector2(-up.y, up.x);
            float x = Mathf.Abs(Vector2.Dot(d, across)), y = Vector2.Dot(d, up);
            return y < 0.75f * R + hull && y > -0.65f * R - hull && x < 0.3f + hull + Mathf.Clamp01((0.75f * R - y) / (1.35f * R)) * 0.72f * R;
        }

        protected override void Pose(float dt)
        {
            CoreOpen = State == St.Fight && node.Open(Core);
            Core.T.gameObject.SetActive(State != St.Dying && (shape == Shape.Loose || !Core.Alive));
            if (State == St.Dying) return;
            Core.T.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(FightTime * 2f) * 12f);
            folded = Mathf.Min(1.5f, folded + dt / foldTime);
            Quaternion turn = shape == Shape.Dart ? Quaternion.Euler(0f, 0f, (flying ? face : G.Player.Angle) * Mathf.Rad2Deg - 90f)
                            : Quaternion.Euler(0f, 0f, Mathf.Sin(FightTime * 1.3f) * 2f);
            bool mirror = shape == Shape.Raptor && Mathf.Cos(stab != 0f ? stabAt : G.Player.Angle) < 0f;      // it looks your way
            Vector3 eye = transform.InverseTransformPoint(Tunnel.Ring(stabAt));
            for (int i = 0; i < Count; i++)
            {
                Leaf l = leaves[i];
                float e = Tunnel.EaseInOut((folded - l.Late) / 0.6f), size = 0.95f;
                Vector3 to; Quaternion lie;
                bool hard = false;
                if (shape == Shape.Loose)
                {
                    float a = l.Phase + FightTime * l.Orbit, r = R * l.Reach * (1f + 0.12f * Mathf.Sin(FightTime * 3f + l.Phase));
                    to = new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r * 0.85f, 1.2f * Mathf.Sin(a * 2f) + 0.8f);
                    lie = Quaternion.Euler(FightTime * 90f + l.Phase * 30f, FightTime * 130f, l.Phase * 60f);
                    size = 0.8f;
                }
                else if (shape == Shape.Blade)
                {
                    bool has = !ReferenceEquals(blade, null);       // its last frame still counts
                    // Laid edge to edge right across the ring itself, not back where the boss was.
                    float u = ((i / 2) + 0.5f) / (Count / 2) * 2f - 1f;
                    float a = has ? blade.Angle : 0f, out_ = has ? blade.Out : 0f;
                    Vector3 along = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f), across = new Vector3(-along.y, along.x, 0f);
                    to = transform.InverseTransformPoint(along * (u * Tunnel.RingRadius * 1.36f) + across * ((i & 1) * 2 - 1) * 0.42f + Vector3.forward * (Mathf.Lerp(0.2f, -20f, out_) + (i & 1) * 0.3f));
                    lie = Quaternion.Euler(((i & 1) * 2 - 1) * 24f, 0f, a * Mathf.Rad2Deg);
                    size = 1.02f;
                    hard = has && blade.Hard;
                }
                else
                {
                    Vector3 s = spots[i];
                    float deg = slant[i];
                    if (shape == Shape.Raptor)
                    {
                        int n = i - (Count - Talon);
                        if (n >= 0)
                        {
                            float leg = n / (Talon - 1f);         // from the hip to the points of the claws
                            if (stab < 0f) s = Vector3.Lerp(s, new Vector3(0.2f, -0.05f, 0f) * R + s * 0.25f, -stab * 2.4f * leg);
                            if (mirror) s.x = -s.x;
                            if (stab > 0f)
                            {
                                // One line out to the ring, and there three claws, no wider than what kills.
                                Vector3 hip = new Vector3(mirror ? -0.1f : 0.1f, -0.14f, 0f) * R, d = (eye - hip).normalized, across = new Vector3(-d.y, d.x, 0f);
                                float claw = Mathf.Clamp01((leg - 0.55f) / 0.45f), fan = (n % 3 - 1) * (claw > 0f ? 0.35f + 0.6f * Mathf.Sin(claw * 2.6f) : 0.22f);
                                s = Vector3.Lerp(s, Vector3.Lerp(hip, eye * 1.12f, leg) + across * fan, stab); hard = true;
                                deg = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg * (mirror ? -1f : 1f) + (mirror ? 180f : 0f);
                            }
                        }
                        else if (mirror) s.x = -s.x;
                        if (mirror) deg = 180f - deg;
                        s += Vector3.up * 0.15f * Mathf.Sin(FightTime * 2f);
                    }
                    else { hard = flying; s.z += Mathf.Abs(s.x) * 0.3f; }
                    to = turn * s;
                    size = 0.95f * girth[i];
                    lie = turn * Quaternion.Euler(shape == Shape.Dart ? 0f : 12f * Mathf.Sin(FightTime * 6f + i), 0f, deg);
                }
                l.T.localPosition = Vector3.Lerp(folded < 1f ? l.From : l.T.localPosition, to, folded < 1f ? e : 1f - Mathf.Exp(-dt * (stab > 0f || flying || shape == Shape.Blade ? 60f : 14f)));
                l.T.localRotation = Quaternion.Slerp(l.T.localRotation, lie, 1f - Mathf.Exp(-dt * 12f));
                l.T.localScale = Vector3.one * size;
                if (hard == l.Hard) continue;
                l.Hard = hard;
                Flake.Harden(l.Body, l.Trim, hard);
                if (!hard && Halved) l.Trim.sharedMaterial = Look.Glow(Flake.Hot, 1.8f);
            }
        }

        /// <summary>The node breaks. Every flake goes cold where it hangs; then they scatter, all at once, back into the dust.</summary>
        protected override IEnumerator Die()
        {
            Vfx.I.Fireball(CentrePos, 2.6f, Flake.Node);
            Effects.I.Debris(CentrePos, Flake.Node, 16, 1.4f);
            AudioHub.I.Play(Sfx.Hit, 1f, 0.6f);
            foreach (Leaf l in leaves)
            {
                Flake.GoCold(l.Body, l.Trim);
                Vector2 d = Random.insideUnitCircle.normalized;
                l.Out = new Vector3(d.x, d.y, Random.Range(-0.9f, 0.5f)).normalized;
            }
            for (float t = 0f; t < 1.1f; t += Time.deltaTime)
            {
                foreach (Leaf l in leaves) { l.T.localPosition += l.Out * (0.5f * Time.deltaTime); l.T.localRotation = Quaternion.Slerp(l.T.localRotation, Quaternion.LookRotation(Vector3.forward, l.Out), Time.deltaTime * 5f); }
                yield return null;
            }
            AudioHub.I.Play(Sfx.Boom, 0.7f, 0.5f);
            Juice.I.Flash(new Color(1f, 0.35f, 0.3f), 0.2f);
            for (float t = 0f; t < 2f; t += Time.deltaTime)
            {
                foreach (Leaf l in leaves)
                {
                    l.T.localPosition += l.Out * ((4f + 46f * t * t) * Time.deltaTime);
                    if (Random.value < 0.05f) Effects.I.Sparkle(l.T.position, Flake.Steel * 0.6f, 1, 0.7f);
                }
                yield return null;
            }
            HideAll();          // they are all gone past
        }
    }

    /// <summary>The raptor's talons on the ring: solid in one narrow slice, from the moment it lands until it is drawn back.</summary>
    public sealed class TalonStrike : Standing
    {
        const float Half = 0.13f;
        float angle;
        MeshRenderer mark;
        public static TalonStrike Aim(Game g, float angle, float warn, float hold)
        {
            TalonStrike b = New<TalonStrike>(g.HazardRoot, "Talons", warn, hold, true);
            b.angle = angle;
            b.mark = Mark(b.transform, angle, Half);
            g.AddHazard(b);
            return b;
        }
        protected override bool Covers(Vector2 p, float hull, float at)
        {
            Vector2 d = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            return Vector2.Dot(p, d) > 0.35f && Mathf.Abs(p.x * d.y - p.y * d.x) < Half + hull;
        }
        protected override void Draw(float dt) => mark.enabled = Age < WarnTime && Blink;
        protected override void OnStrike() { AudioHub.I.Play(Sfx.Hit, 1f, 0.5f); Effects.I.Sparks(Tunnel.Ring(angle), Flake.Hot, 10); }
    }

    /// <summary>The folded blade: solid right across the tunnel, turning; it may stop and turn back. No roll goes through it. The flakes are the boss's.</summary>
    public sealed class BladeSweep : Standing
    {
        const float Half = 0.09f, Pause = 0.55f;
        float first, rate;
        bool back;
        Transform edges;
        MeshRenderer[] marks;
        public float Angle => AngleAt(Age);
        public float Out => Left01;
        public bool Hard => Live;

        public static BladeSweep Open(Game g, float first, float rate, float warn, float hold, bool back)
        {
            BladeSweep p = New<BladeSweep>(g.HazardRoot, "Blade", warn, hold, true);
            p.first = first; p.rate = rate; p.back = back;
            p.edges = new GameObject("Edges").transform;
            p.edges.SetParent(p.transform, false);
            for (int s = -1; s <= 1; s += 2) MeshKit.Child(p.edges, "Edge", MeshKit.Box(new Vector3(Tunnel.RingRadius * 2.72f, 0.14f, 0.3f)), Look.Glow(Flake.Hot, 2.6f), new Vector3(0f, Half * Tunnel.RingRadius * s, -0.3f), Vector3.zero);
            p.marks = new[] { Mark(p.transform, first, 0.14f), Mark(p.transform, first + Mathf.PI, 0.14f) };
            p.Draw(0f);
            g.AddHazard(p);
            return p;
        }

        float AngleAt(float at)
        {
            float t = Mathf.Clamp(at - WarnTime, 0f, Hold);
            if (!back) return first + rate * (t - 0.3f * (1f - Mathf.Exp(-t / 0.3f)));
            float half = (Hold - Pause) * 0.5f;
            return first + rate * (Mathf.Min(t, half) - Mathf.Max(0f, t - half - Pause));
        }

        protected override bool Covers(Vector2 p, float hull, float at)
        {
            float a = AngleAt(at);
            return Mathf.Abs(p.y * Mathf.Cos(a) - p.x * Mathf.Sin(a)) < Half + hull;
        }

        protected override void Draw(float dt)
        {
            foreach (MeshRenderer m in marks) m.enabled = Age < WarnTime && Blink;
            edges.gameObject.SetActive(Live);
            edges.localRotation = Quaternion.Euler(0f, 0f, Angle * Mathf.Rad2Deg);
        }

        // It sweeps every place: the answer is to go round with it, half way between its two ends.
        public override bool Threatens(float angle, float within) => base.Threatens(angle, Mathf.Min(within, 0.35f));
        public override float LaneAt(float angle)
        {
            if (Age >= LiveTo) return float.NaN;
            float a = AngleAt(Mathf.Max(Age, WarnTime) + 0.12f) + Mathf.PI * 0.5f;
            return Mathf.Abs(Tunnel.Delta(a, angle)) < Mathf.PI * 0.5f ? a : a + Mathf.PI;
        }

        protected override void OnStrike() { AudioHub.I.Play(Sfx.Boom, 0.6f, 1.3f); Juice.I.Shake(0.3f); }
    }

    /// <summary>
    /// Stage 35: the fungal hive: a drooping hood on a stalk of wound cords, vents along the top, long gills beneath. It lets
    /// down its pods all round the ring in a curtain, with one bare patch in it that wanders; keep inside it. From in there,
    /// and only there, the slow light in the stalk can be hit.
    /// </summary>
    public sealed class SporeHive : KitBoss
    {
        static readonly Color Flesh = new Color(0.8f, 0.64f, 0.62f), Pale = new Color(0.84f, 0.78f, 0.7f), Gill = new Color(0.8f, 0.72f, 0.68f), Glow = new Color(0.12f, 1f, 0.3f);

        /// <summary>The light is felt only from inside the bare patch.</summary>
        sealed class InPatch : Lock
        {
            public SporeCurtain Curtain; public bool Awake;
            bool Down => Curtain != null && !Curtain.Dead && Curtain.IsDown && Awake;
            public override bool Open(Part p) => Down;
            public override bool Accepts(Part p, float angle, KitBoss boss) => Down && Mathf.Abs(Tunnel.Delta(Curtain.Patch, angle)) < SporeCurtain.PatchHalf;
            public override float StandAt(Part p, KitBoss boss, ref bool roll) => Down ? Curtain.Patch : float.NaN;
        }

        sealed class Tendril { public Transform T, Cord; public Transform[] Pods; public float Long, Down = 1f; }
        readonly List<Tendril> threads = new List<Tendril>();
        Transform crown, stalk, lids, backlight;
        InPatch light;
        float breath, let, slump;

        protected override Surface Made => Surface.Hide;
        protected override float Uptime => 0.36f;
        protected override float Grade => 0.35f;

        protected override void Build()
        {
            Body.Radius = R * 0.72f;
            backlight = Around.Backlight(Hull, new Color(0.25f, 0.8f, 0.42f), 0.34f, R * 3.2f);
            stalk = new GameObject("Stalk").transform;
            stalk.SetParent(Hull, false);
            // The stalk: cords of flesh wound together, spreading into roots at the foot.
            Sculpt cords = new Sculpt(), dark = new Sculpt(), roots = new Sculpt();
            for (int k = 0; k < 9; k++)
            {
                var p = new Vector3[8]; var r = new float[8];
                for (int i = 0; i < 8; i++)
                {
                    float u = i / 7f, a = k * Tunnel.TwoPi / 9f + u * 1.5f, flare = Mathf.Pow(1f - u, 2.4f), wide = R * (0.17f + 0.24f * flare + 0.02f * Mathf.Sin(u * 9f + k));
                    p[i] = new Vector3(Mathf.Cos(a) * wide, R * (-1f + 1.32f * u), 0.6f + Mathf.Sin(a) * wide * 0.8f);
                    r[i] = R * (0.085f + 0.055f * flare);
                }
                (k % 3 == 0 ? dark : cords).Tube(p, r, 7);
                float b = k * Tunnel.TwoPi / 9f + 0.3f, reach = R * (0.55f + 0.3f * Forms.Hash(k, 4));
                roots.Tube(new[] { new Vector3(Mathf.Cos(b) * R * 0.3f, -R * 0.84f, 0.6f + Mathf.Sin(b) * R * 0.2f), new Vector3(Mathf.Cos(b) * reach * 0.8f, -R * 0.96f, 0.4f + Mathf.Sin(b) * R * 0.35f), new Vector3(Mathf.Cos(b) * reach * 1.25f, -R * (1.02f + 0.1f * Forms.Hash(k, 5)), 0.2f + Mathf.Sin(b) * R * 0.45f) }, new[] { R * 0.1f, R * 0.06f, 0f }, 6);
            }
            Forms.Put(stalk, "Cords", cords, Skins.Of(Surface.Hide, Pale * 0.38f, 3f, 0.05f));
            Forms.Put(stalk, "Dark Cords", dark, Skins.Of(Surface.Hide, Pale * 0.26f, 3f, 0.05f));
            Forms.Put(stalk, "Roots", roots, Skins.Of(Surface.Hide, Pale * 0.30f, 3f, 0.05f));
            for (int k = 0; k < 6; k++)            // shelves of growth up its sides
            {
                int s = k % 2 * 2 - 1;
                float size = R * (0.2f - 0.018f * k), y = -R * (0.8f - 0.13f * k);
                Transform shelf = new GameObject("Shelf").transform;
                shelf.SetParent(stalk, false);
                shelf.localPosition = new Vector3(s * R * (0.4f - 0.035f * k), y, 0f);
                shelf.localRotation = Quaternion.Euler(58f, 0f, s * -14f);
                MeshKit.Child(shelf, "Flesh", Forms.Hood(k + 3, 6, 0.5f), Skins.Of(Surface.Hide, Flesh * 0.36f, 2.4f, 0.05f), Vector3.zero, Vector3.zero, size);
                MeshKit.Child(shelf, "Veins", Forms.Veins(k + 3, 6, 0.5f), Look.Glow(Glow, 0.7f), Vector3.zero, Vector3.zero, size);
            }

            crown = new GameObject("Crown").transform;
            crown.SetParent(Hull, false);
            crown.localPosition = new Vector3(0f, R * 0.34f, 0f);
            // The great hood, tipped toward you, with lesser ones drooping from under it on either side.
            Transform Cap(string name, int seed, int lobes, Vector3 at, Vector3 turn, Vector3 size, Color flesh)
            {
                Transform c = new GameObject(name).transform;
                c.SetParent(crown, false);
                c.localPosition = at; c.localRotation = Quaternion.Euler(turn); c.localScale = size;
                MeshKit.Child(c, "Flesh", Forms.Hood(seed, lobes, 0.6f, 0.22f), Skins.Of(Surface.Hide, flesh * 0.4f, 4f, 0.07f), Vector3.zero, Vector3.zero);
                MeshKit.Child(c, "Veins", Forms.Veins(seed, lobes, 0.6f), Look.Glow(Glow, 0.8f), Vector3.zero, Vector3.zero);
                return c;
            }
            Cap("Hood", 2, 9, new Vector3(0f, R * 0.02f, 0.6f), new Vector3(66f, 0f, 0f), new Vector3(R * 1.04f, R * 0.74f, R * 0.86f), Flesh);
            Cap("Growth", 11, 7, new Vector3(-R * 0.42f, R * 0.42f, 1.5f), new Vector3(52f, 0f, 24f), new Vector3(R * 0.56f, R * 0.46f, R * 0.6f), Flesh * 0.8f);
            Cap("Growth", 13, 6, new Vector3(R * 0.5f, R * 0.34f, 1.7f), new Vector3(56f, 0f, -30f), new Vector3(R * 0.46f, R * 0.4f, R * 0.56f), Flesh * 0.72f);
            Cap("Droop", 5, 7, new Vector3(-R * 0.7f, -R * 0.1f, 0.3f), new Vector3(60f, 0f, 34f), new Vector3(R * 0.4f, R * 0.36f, R * 0.4f), Flesh * 0.84f);
            Cap("Droop", 8, 7, new Vector3(R * 0.74f, -R * 0.04f, 0.4f), new Vector3(62f, 0f, -26f), new Vector3(R * 0.36f, R * 0.34f, R * 0.44f), Flesh * 0.84f);
            Sculpt vents = new Sculpt(), throats = new Sculpt();
            for (int k = 0; k < 8; k++)            // spore vents, no two alike, leaning every way
            {
                float u = (k - 3.5f) / 3.5f, h = R * (0.24f + 0.34f * Forms.Hash(k, 11)), w = R * (0.045f + 0.03f * Forms.Hash(k, 12));
                Vector3 foot = new Vector3(u * R * 0.72f, R * (0.42f - 0.26f * u * u), -0.2f + 0.9f * (k % 2)), top = foot + new Vector3(u * R * 0.3f + R * 0.12f * (Forms.Hash(k, 13) - 0.5f), h, -0.35f);
                vents.Tube(new[] { foot, Vector3.Lerp(foot, top, 0.5f) + new Vector3(0.12f, 0f, 0f), top }, new[] { w * 2f, w, w * 0.8f }, 7);
                throats.Lump(top + Vector3.up * 0.03f, new Vector3(w * 0.62f, w * 0.45f, w * 0.62f), Quaternion.identity, 0f, 7, 4);
            }
            Forms.Put(crown, "Vents", vents, Skins.Of(Surface.Hide, Flesh * 0.29f, 2f, 0.05f));
            Forms.Put(crown, "Throats", throats, Look.Glow(Glow, 1.2f));
            Sculpt gills = new Sculpt(), under = new Sculpt();
            for (int k = 0; k < 41; k++)           // the gills: long pale blades, ragged at the foot
            {
                float u = (k - 20) / 20f, top = -R * (0.02f + 0.1f * u * u), len = R * (0.34f - 0.16f * u * u) * (0.75f + 0.5f * Forms.Hash(k, 14)), x = u * R * 0.88f;
                (k % 2 == 0 ? gills : under).Sheet(new Vector3(x - 0.06f, top, -1.5f - 0.7f * (1f - u * u)), new Vector3(x + 0.06f, top, 0.6f), new Vector3(x + 0.06f, top - len * 0.6f, 0.4f), new Vector3(x - 0.02f, top - len, -1.1f - 0.6f * (1f - u * u)));
                (k % 2 == 0 ? gills : under).Box(new Vector3(x, top - len * 0.4f, -1.4f - 0.6f * (1f - u * u)), new Vector3(0.09f, len * 0.8f, 0.09f));
            }
            Forms.Put(crown, "Gills", gills, Look.Lit(Gill, 0.05f));
            Forms.Put(crown, "Back Gills", under, Look.Lit(Gill * 0.62f, 0.05f));
            for (int k = 0; k < 15; k++)           // and the pods that hang among them
            {
                float u = (k - 7) / 7f;
                var t = new Tendril { T = new GameObject("Tendril").transform, Long = 1.7f + 1f * Forms.Hash(k, 15), Pods = new Transform[3] };
                t.T.SetParent(crown, false);
                t.T.localPosition = new Vector3(u * R * 0.84f, -R * (0.2f + 0.07f * u * u), -1.3f - 0.4f * (k % 2));
                Sculpt cord = new Sculpt();
                cord.Tube(new[] { Vector3.up * 0.2f, new Vector3(0.06f, -0.5f, 0f), Vector3.down }, new[] { 0.07f, 0.05f, 0.025f }, 4);
                t.Cord = Forms.Put(t.T, "Cord", cord, Look.Lit(Gill * 0.6f, 0.04f));
                for (int b = 0; b < 3; b++)
                {
                    float w = 0.13f + 0.07f * b + 0.05f * Forms.Hash(k, b);
                    t.Pods[b] = new GameObject("Pod").transform;
                    t.Pods[b].SetParent(t.T, false);
                    Sculpt husk = new Sculpt(), split = new Sculpt();
                    husk.Lump(Vector3.zero, new Vector3(w, w * 1.5f, w), Quaternion.Euler(0f, 0f, 14f * (b % 2 * 2 - 1)), 0.14f, 7, 5);
                    split.Lump(new Vector3(0f, -w * 0.25f, -w * 0.72f), new Vector3(w * 0.2f, w * 0.95f, w * 0.35f), Quaternion.Euler(0f, 0f, 14f * (b % 2 * 2 - 1)), 0f, 6, 4);
                    Forms.Put(t.Pods[b], "Husk", husk, Look.Lit(Pale, 0.05f));
                    if (b > 0) Forms.Put(t.Pods[b], "Split", split, Look.Glow(Glow, 1f));
                }
                threads.Add(t);
            }

            Heart("Light", 100, Glow, R * 0.17f, -R * 0.42f);
            // It sits in a wound in the stalk: a dark hollow ringed with hooked spines, and two folds of flesh that shut over it from the sides.
            Sculpt hollow = new Sculpt(), spines = new Sculpt();
            hollow.Lump(new Vector3(0f, 0f, 0.75f), new Vector3(R * 0.23f, R * 0.33f, 0.8f), Quaternion.identity, 0f, 12, 6);
            for (int k = 0; k < 14; k++)
            {
                float a = (k + 0.5f) * Tunnel.TwoPi / 14f, h = 0.8f + 0.5f * Forms.Hash(k, 16);
                Vector3 d = new Vector3(Mathf.Cos(a) * 0.23f, Mathf.Sin(a) * 0.33f, 0f) * R;
                spines.Tube(new[] { d * 1.05f + Vector3.forward * 1.1f, d * (1.1f + 0.22f * h) + Vector3.back * 0.2f, d * (0.98f + 0.3f * h) + Vector3.back * (0.7f + 0.5f * h) }, new[] { R * 0.05f, R * 0.032f, 0f }, 5);
            }
            Forms.Put(Core.T, "Hollow", hollow, Look.Lit(new Color(0.05f, 0.04f, 0.05f)));
            Forms.Put(Core.T, "Spines", spines, Look.Lit(Pale * 1.1f, 0.05f));
            lids = new GameObject("Lids").transform;
            lids.SetParent(Core.T, false);
            lids.localRotation = Quaternion.Euler(0f, 0f, 90f);
            for (int s = -1; s <= 1; s += 2)
            {
                Transform lid = new GameObject("Lid").transform;
                lid.SetParent(lids, false);
                lid.localPosition = new Vector3(0f, s * R * 0.2f, 0f);
                var fold = new Sculpt();
                fold.Lump(new Vector3(0f, 0f, 0.1f), new Vector3(R * 0.3f, R * 0.1f, R * 0.17f), Quaternion.identity, 0.05f, 10, 7);
                Forms.Put(lid, "Fold", fold, Skins.Of(Surface.Hide, Flesh * 0.28f, 2f, 0.05f));
            }
            Guard(light = new InPatch(), Core);
        }

        protected override IEnumerator Round()
        {
            // The light stays shut through the first: nothing to hit, only the patch to keep to.
            yield return Curtain(false, Halved ? 2.6f : 2.2f);
            yield return Puffs();
            for (int i = 0; i < 2; i++)
            {
                yield return Curtain(true, Halved ? 6f : 5.4f);
                if (i == 0) yield return Puffs();
            }
            yield return Wait(0.5f);
        }

        IEnumerator Curtain(bool awake, float hold)
        {
            Warn();
            let = 1f;
            // The patch comes down a little way off from you, never on the far side.
            float from = G.Player.Angle + (Random.value < 0.5f ? -1f : 1f) * Random.Range(0.7f, 1.4f);
            light.Curtain = SporeCurtain.LetDown(G, from, (Random.value < 0.5f ? -1f : 1f) * (Halved ? 1.25f : 0.85f), 1.7f, hold, Halved);
            light.Awake = awake;
            yield return Until(light.Curtain);
            let = 0f;
            light.Awake = false;
        }

        IEnumerator Puffs()
        {
            // A cough of spores: pods that take hold round the ring and go off in order.
            float a = G.Player.Angle, way = Random.value < 0.5f ? -1f : 1f;
            var at = new float[Halved ? 5 : 3];
            for (int i = 0; i < at.Length; i++) at[i] = a + way * i * 0.62f;
            Effects.I.Sparkle(CentrePos + Vector3.up * R * 0.5f, Glow, 16, 2f);
            yield return Until(PlantCharges(0.3f, Glow, 1.3f, 0.42f, at));
        }

        protected override void OnLit(Part p, bool lit) { if (lit) AudioHub.I.Play(Sfx.Ping, 0.5f, 0.5f); }
        protected override void OnHalved() { slump = 1f; AudioHub.I.Play(Sfx.WallPass, 0.8f, 0.4f); Effects.I.Sparkle(CentrePos + Vector3.up * R * 0.5f, Glow, 30, 3f); }

        protected override void Pose(float dt)
        {
            CoreOpen = State == St.Fight && light.Open(Core);
            if (State == St.Dying) return;
            breath += dt * 1.3f;
            float s = Mathf.Sin(breath), down = 0f;
            Around.Fade(backlight, CurrentZ - Z);
            foreach (Tendril t in threads)          // the cord pays out, and the pods ride down it
            {
                t.Down = Mathf.MoveTowards(t.Down, 1f + 1.5f * let, dt * 2f);
                float len = t.Long * t.Down;
                t.Cord.localScale = new Vector3(1f, len, 1f);
                for (int b = 0; b < t.Pods.Length; b++) t.Pods[b].localPosition = new Vector3(0.09f * (b % 2 * 2 - 1), -len * (0.38f + 0.3f * b), 0f);
                t.T.localRotation = Quaternion.Euler(0f, 0f, 5f * Mathf.Sin(breath * 1.7f + down));
                down += 0.8f;
            }
            crown.localScale = new Vector3(1f + 0.02f * s, 1f - 0.035f * s, 1f);
            crown.localRotation = Quaternion.Euler(0f, 0f, 2.5f * Mathf.Sin(breath * 0.6f) - 9f * slump);       // halved, it has slipped over one side
            stalk.localScale = new Vector3(1f - 0.02f * s, 1f + 0.015f * s, 1f);
            // A slow blink while it is awake; shut when it isn't.
            float open = CoreOpen ? Mathf.Clamp01(Mathf.Abs(Mathf.Sin(breath * 0.8f)) * 5f) : 0f;
            lids.GetChild(0).localPosition = new Vector3(0f, -R * Mathf.Lerp(0.07f, 0.25f, open), -0.3f);
            lids.GetChild(1).localPosition = new Vector3(0f, R * Mathf.Lerp(0.07f, 0.25f, open), -0.3f);
        }

        /// <summary>The hood tears off the stalk, slides, and collapses. Pale shoots are coming up through the stump before the spores settle.</summary>
        protected override IEnumerator Die()
        {
            lids.GetChild(0).localPosition = new Vector3(0f, -R * 0.07f, -0.3f); lids.GetChild(1).localPosition = new Vector3(0f, R * 0.07f, -0.3f);
            AudioHub.I.Play(Sfx.WallPass, 0.9f, 0.3f);
            backlight.gameObject.SetActive(false);
            Vector3 from = crown.localPosition;
            float tilt = crown.localEulerAngles.z > 180f ? crown.localEulerAngles.z - 360f : crown.localEulerAngles.z;
            for (float t = 0f; t < 2.6f; t += Time.deltaTime)
            {
                float e = t / 2.6f, slide = e * e;
                crown.localRotation = Quaternion.Euler(0f, 0f, tilt - 78f * slide);
                crown.localPosition = from + new Vector3(R * 1.05f * Mathf.Sqrt(e) * e, -R * 1.9f * slide * e, -2f * e);
                foreach (Tendril b in threads) b.T.localRotation = Quaternion.Euler(0f, 0f, 60f * slide);
                if (Random.value < 0.2f) Effects.I.Sparkle(crown.position + Random.insideUnitSphere * R * 0.6f, Glow, 2, 1.6f);
                yield return null;
            }
            AudioHub.I.Play(Sfx.BigBoom, 0.7f, 0.4f);
            Juice.I.Shake(0.7f);
            for (int i = 0; i < 6; i++) Effects.I.Sparkle(crown.position + Random.insideUnitSphere * R * 0.5f, Glow, 14, 2.2f);
            Breakup.I.Wreck(crown, crown.position, Vector3.down * 3f, 0.9f, 2f, 0f, 90, 0f);          // it bursts wetly: no fire in it
            crown.gameObject.SetActive(false);
            Core.T.gameObject.SetActive(false);
            var shoots = new Transform[7];
            for (int k = 0; k < shoots.Length; k++)
            {
                Transform s = shoots[k] = new GameObject("Shoot").transform;
                s.SetParent(stalk, false);
                float a = k * 2.4f, r = R * 0.075f * Mathf.Sqrt(k), h = R * (0.22f + 0.2f * Forms.Hash(k, 17)), bend = R * 0.08f * Mathf.Cos(a);
                s.localPosition = new Vector3(Mathf.Cos(a) * r, R * 0.28f, 0.3f + Mathf.Sin(a) * r - 0.8f);
                var stem = new Sculpt();
                stem.Tube(new[] { Vector3.down * 0.4f, new Vector3(bend * 0.3f, h * 0.5f, 0f), new Vector3(bend, h, 0f) }, new[] { 0.17f, 0.11f, 0.08f }, 6);
                Forms.Put(s, "Stem", stem, Look.Lit(Pale * 1.1f, 0.12f));
                Transform bud = new GameObject("Bud").transform;
                bud.SetParent(s, false);
                bud.localPosition = new Vector3(bend, h, 0f);
                bud.localRotation = Quaternion.Euler(70f, 0f, 0f);
                float size = R * (0.055f + 0.03f * Forms.Hash(k, 18));
                MeshKit.Child(bud, "Flesh", Forms.Hood(k, 6, 0.9f), Look.Lit(Pale * 1.1f, 0.12f), Vector3.zero, Vector3.zero, size);
                MeshKit.Child(bud, "Veins", Forms.Veins(k, 6, 0.9f), Look.Glow(Glow, 1f), Vector3.zero, Vector3.zero, size);
                s.localScale = Vector3.zero;
            }
            for (float t = 0f; t < 2f; t += Time.deltaTime)
            {
                for (int k = 0; k < shoots.Length; k++)
                {
                    float e = Tunnel.EaseInOut((t - 0.13f * k) / 1.2f);
                    shoots[k].localScale = new Vector3(0.45f + 0.55f * e, e, 0.45f + 0.55f * e) * Mathf.Clamp01(e * 8f);
                }
                yield return null;
            }
            Effects.I.Sparkle(shoots[0].position + Vector3.up * 2f, Glow, 14, 1.6f);
            // The lane carries you on past it.
            for (float t = 0f; t < 1.3f; t += Time.deltaTime) { CurrentZ -= 40f * t * Time.deltaTime; BodyAngle = -Mathf.PI * 0.5f; BodyOut = 1.3f * t * t; yield return null; }
            HideAll();          // it is behind you
        }
    }

    /// <summary>
    /// The hive's curtain: cords of pods hung across the ring at every angle but for one bare patch, which walks. They swing in
    /// from the wall as they come down, so the patch is there to be seen and flown to first. Solid.
    /// </summary>
    public sealed class SporeCurtain : Standing
    {
        public const float PatchHalf = 0.46f;
        const int Threads = 60, Pods = 6;
        const float Inner = 0.72f, Outer = 1.34f;
        readonly Transform[] threads = new Transform[Threads];
        readonly float[] down = new float[Threads];
        readonly Transform[] posts = new Transform[2];
        float first, rate;
        bool turns;

        public bool IsDown => Live;
        /// <summary>The middle of the bare patch.</summary>
        public float Patch => PatchAt(Age);

        public static SporeCurtain LetDown(Game g, float patch, float rate, float warn, float hold, bool turns)
        {
            SporeCurtain c = New<SporeCurtain>(g.HazardRoot, "Spore Curtain", warn, hold, true);
            c.first = patch; c.rate = rate; c.turns = turns;
            Material husk = Look.Lit(new Color(0.8f, 0.71f, 0.64f), 0.1f), cord = Look.Lit(new Color(0.56f, 0.45f, 0.46f), 0.06f), hot = Look.Glow(new Color(1f, 0.24f, 0.06f), 1.9f);
            float len = (Outer - Inner) * Tunnel.RingRadius;
            for (int i = 0; i < Threads; i++)
            {
                Transform t = c.threads[i] = new GameObject("Cord").transform;
                t.SetParent(c.transform, false);
                Sculpt line = new Sculpt(), pods = new Sculpt(), ripe = new Sculpt();
                float sway = 0.12f * (Forms.Hash(i, 1) - 0.5f);
                Vector3 On(float u) => new Vector3(-len * u, sway * Mathf.Sin(u * 5f) * 2f, 0f);
                line.Tube(new[] { On(-0.1f), On(0.3f), On(0.65f), On(0.98f) }, new[] { 0.11f, 0.08f, 0.055f, 0.03f }, 5);
                for (int b = 0; b < Pods; b++)          // swelling toward the tip, the last one split and burning
                {
                    float u = (b + 0.65f + 0.3f * Forms.Hash(i, b)) / Pods, w = 0.13f + 0.022f * b + 0.05f * Forms.Hash(b, i);
                    bool tip = b == Pods - 1;
                    Vector3 at = On(tip ? 1f - 0.24f / len : u) + Vector3.up * (tip ? 0f : 0.1f * (b % 2 * 2 - 1));
                    pods.Lump(at, new Vector3(w * 1.55f, w, w), Quaternion.Euler(0f, 0f, tip ? 0f : 24f * (b % 2 * 2 - 1)), 0.12f, 6, 4);
                    if (tip) ripe.Lump(at + new Vector3(0f, 0f, -w * 0.75f), new Vector3(w * (0.7f + 0.6f * Forms.Hash(i, 40)), w * 0.24f, w * 0.4f), Quaternion.identity, 0.1f, 6, 4);
                    else if ((b * 3 + i) % 4 == 0) ripe.Box(at + Vector3.back * w * 0.9f, new Vector3(w * 1.7f, w * 0.35f, w * 0.4f), Quaternion.Euler(0f, 0f, 24f * (b % 2 * 2 - 1)));
                }
                Forms.Put(t, "Cord", line, cord); Forms.Put(t, "Pods", pods, husk); Forms.Put(t, "Ripe", ripe, hot);
            }
            // The edges of the patch, in the hive's own green: this is the way in.
            for (int s = 0; s < 2; s++)
            {
                c.posts[s] = new GameObject("Edge").transform;
                c.posts[s].SetParent(c.transform, false);
                var vein = new Sculpt();
                var p = new Vector3[9]; var r = new float[9];
                for (int b = 0; b < 9; b++) { float u = b / 8f; p[b] = new Vector3((Inner + (Outer - Inner) * u) * Tunnel.RingRadius, 0.12f * Mathf.Sin(u * 14f), -0.3f); r[b] = 0.03f + 0.09f * u; }
                r[0] = 0f;
                vein.Tube(p, r, 5);
                for (int b = 1; b < 8; b += 2) vein.Lump(p[b], new Vector3(0.24f, 0.15f, 0.15f), Quaternion.identity, 0.1f, 6, 4);
                Forms.Put(c.posts[s], "Vein", vein, Look.Glow(new Color(0.12f, 1f, 0.3f), 1.7f));
            }
            c.Draw(0f);
            g.AddHazard(c);
            return c;
        }

        float PatchAt(float at)
        {
            float t = Mathf.Clamp(at - WarnTime - 0.5f, 0f, Hold);
            if (!turns) return first + rate * t;
            float leg = (Hold - 0.5f) * 0.5f;      // halved, it turns half way and walks back
            return first + rate * (t < leg ? t : leg - (t - leg) * 0.85f);
        }

        protected override bool Covers(Vector2 p, float hull, float at)
        {
            float r = p.magnitude;
            return r > Inner - hull && Mathf.Abs(Tunnel.Delta(PatchAt(at), Mathf.Atan2(p.y, p.x))) > PatchHalf - Mathf.Atan(hull / Mathf.Max(0.1f, r));
        }

        public override bool Threatens(float angle, float within) => base.Threatens(angle, Mathf.Min(within, 0.5f));
        public override float LaneAt(float angle) => Age >= LiveTo ? float.NaN : Age < WarnTime - 1.5f ? float.NaN : Tunnel.Delta(angle, PatchAt(Age + 0.12f)) + angle;

        protected override void Draw(float dt)
        {
            float patch = Patch, fall = Tunnel.EaseInOut((Warned01 - 0.15f) / 0.85f) * (1f - Left01);
            for (int i = 0; i < Threads; i++)
            {
                float a = i * Tunnel.TwoPi / Threads, d = Mathf.Abs(Tunnel.Delta(patch, a));
                // By the patch they lift out of its way and drop again behind it.
                float want = d > PatchHalf + 0.05f ? fall : 0f;
                down[i] = Mathf.MoveTowards(down[i], want, dt * (Age < WarnTime ? 1.1f : 7f));
                float k = down[i];
                threads[i].gameObject.SetActive(k > 0.02f);
                threads[i].localPosition = Tunnel.Ring(a) * (Outer + 0.5f * (1f - k)) + Vector3.back * 0.1f;
                threads[i].localRotation = Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg + 2.5f * Mathf.Sin(Age * 4f + i * 1.3f));
                threads[i].localScale = new Vector3(Mathf.Max(0.05f, k), 1f, 1f);
            }
            for (int s = 0; s < 2; s++)
            {
                posts[s].localRotation = Quaternion.Euler(0f, 0f, (patch + (s * 2 - 1) * PatchHalf) * Mathf.Rad2Deg);
                posts[s].localScale = Vector3.one * Mathf.Max(0.01f, Mathf.Clamp01(Age / 0.4f) * (1f - Left01));
            }
        }

        protected override void OnStrike() { AudioHub.I.Play(Sfx.Hit, 0.8f, 0.6f); Juice.I.Shake(0.2f); }
    }
}
