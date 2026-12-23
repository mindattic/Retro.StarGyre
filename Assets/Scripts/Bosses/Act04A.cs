using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    // The bosses of the first half of act 4, SEVEN TIMES EIGHT, built on the kit (RSG-T130).

    static class Around
    {
        public static Vector3 At(float angle, float radius, float z = 0f) => new Vector3(Mathf.Cos(angle) * radius, Mathf.Sin(angle) * radius, z);
    }

    /// <summary>
    /// Stage 31: a great moth, a lamp in each wingtip and nothing where a face should be. It beats powder over the ring that
    /// settles only where you fly, and a flame runs along it after you. Then it folds its wings low to watch, and
    /// its lamps hang bare. Both out, the ember in its fur shows each time it watches.
    /// </summary>
    public sealed class Mothlight : KitBoss
    {
        static readonly Color Wing = new Color(0.95f, 0.6f, 0.78f), Pale = new Color(1f, 0.88f, 0.92f), Fur = new Color(0.82f, 0.66f, 0.66f), LampLight = new Color(1f, 0.62f, 0.12f), Powder = new Color(1f, 0.75f, 0.94f);
        const float Span = 1.38f;           // a wing, in body radii
        readonly Transform[] fore = new Transform[2], hind = new Transform[2], feelers = new Transform[2];
        readonly Part[] lamps = new Part[2];
        Transform fur, flame;
        Timed bare;
        float fold, folded, beat = 1f, small = 1f;

        protected override float Uptime => 0.24f;
        protected override float Grade => 0.3f;
        protected override float BodyDepth => 1.8f;

        protected override void Build()
        {
            if (!Haze.On) Haze.Over(G, Haze.Rose, 18f, 128f, 0.8f);
            Body.Radius = R * 0.4f;
            for (int i = 0; i < 2; i++)
            {
                hind[i] = Torn("Hindwing", 7 + i, R * 1.05f, R * 0.72f, 0.5f);
                fore[i] = Torn("Forewing", 3 + i, R * Span, R * 0.74f, 0f);
                lamps[i] = WeakPoint("Lamp", 0f, 0.42f, 32, LampLight, 1.2f, -1.1f);
                Lamp(lamps[i].T, MeshKit.Ico(0.72f, 2), Vector3.zero);
                Band(lamps[i].T, 0.78f, 0.98f, 0.3f, Pale, 0f, 0f);
                for (int k = 0; k < 4; k++) Slab(lamps[i].T, new Vector3(0.1f, 1.9f, 0.1f), Around.At(k * Mathf.PI / 2f + 0.78f, 0.82f), Fur, k * 90f + 45f).localRotation = Quaternion.Euler(0f, k * 90f, 0f);
            }
            fur = new GameObject("Fur").transform;
            fur.SetParent(Hull, false);
            for (int k = 0; k < 6; k++) Ball(fur, R * (0.21f - 0.024f * Mathf.Abs(k - 1.4f)), new Vector3(0f, R * (0.34f - 0.17f * k), -0.4f), k % 2 == 0 ? Fur : Pale * 0.86f, 0f, 0.24f, k);
            for (int k = 0; k < 26; k++)      // the ruff, and no face in it
                MeshKit.Child(fur, "Hair", MeshKit.Pyramid(3, 0.24f, 1.5f), Look.Lit(k % 3 == 0 ? Pale : Fur, 0.06f), Around.At(k * 0.2417f, R * 0.12f, -1.1f) + new Vector3(0f, R * 0.3f, 0f), new Vector3(0f, 0f, k * 13.85f - 90f));
            Ball(fur, R * 0.13f, new Vector3(0f, R * 0.31f, -1.3f), new Color(0.1f, 0.06f, 0.1f));
            for (int i = 0; i < 2; i++)
            {
                feelers[i] = new GameObject("Feeler").transform;
                feelers[i].SetParent(fur, false);
                feelers[i].localPosition = new Vector3((i * 2 - 1) * 0.5f, R * 0.44f, -0.9f);
                for (int k = 0; k < 6; k++) Slab(feelers[i], new Vector3(0.9f - k * 0.13f, 0.09f, 0.09f), new Vector3((i * 2 - 1) * k * 0.22f, 0.3f + k * 0.46f, 0f), Pale, (i * 2 - 1) * 24f, 0.5f);
                Slab(feelers[i], new Vector3(0.12f, 3.1f, 0.12f), new Vector3((i * 2 - 1) * 0.55f, 1.4f, 0f), Fur, (i * 2 - 1) * -22f);
            }
            Heart("Ember", 46, new Color(1f, 0.3f, 0.05f), R * 0.17f, -2.1f);
            Guard(bare = new Timed(1f), lamps[0], lamps[1], Core);
        }

        /// <summary>A wing along +x, its trailing edge in rags, veined, with an eye-spot in it.</summary>
        Transform Torn(string name, int seed, float length, float wide, float z)
        {
            Transform t = new GameObject(name).transform;
            t.SetParent(Hull, false);
            t.localPosition = new Vector3(0f, 0f, 0.5f + z);
            var k = new MeshKit();
            const int n = 11;
            Vector3 Lead(int i) { float u = i / (float)n; return new Vector3(length * u, wide * 0.42f * Mathf.Sin(u * 2.7f) * (1f - 0.3f * u), -0.25f * Mathf.Sin(u * 3f)); }
            Vector3 Trail(int i) { float u = i / (float)n, rag = i % 2 == 0 ? 0.72f : 1f + 0.12f * ((i * seed) % 3); return new Vector3(length * (u * 0.98f), -wide * Mathf.Sin(Mathf.Clamp01(u * 0.86f + 0.12f) * 3.1f) * rag, 0.3f * (i % 2)); }
            for (int i = 0; i < n; i++)
                for (int s = -1; s <= 1; s += 2) k.Quad(Lead(i) + Vector3.forward * 0.06f * s, Lead(i + 1) + Vector3.forward * 0.06f * s, Trail(i + 1) + Vector3.forward * 0.06f * s, Trail(i) + Vector3.forward * 0.06f * s, Vector3.forward * s);
            MeshKit.Child(t, "Web", k.Build("moth wing"), Look.Lit(z > 0f ? Wing * 0.75f : Wing, 0.26f), Vector3.zero, Vector3.zero);
            for (int i = 1; i < n; i += 2)
            {
                Vector3 a = Lead(i / 2), b = Trail(i), d = b - a;
                Slab(t, new Vector3(d.magnitude, 0.1f, 0.08f), (a + b) * 0.5f + Vector3.back * 0.2f, Pale, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg, 0.6f);
            }
            Band(t, 0.45f, 0.72f, 0.1f, Pale, 0.9f, -0.32f).localPosition += new Vector3(length * 0.56f, -wide * 0.25f, 0f);
            Drum(t, 10, 0.42f, 0.1f, new Color(0.2f, 0.06f, 0.2f), -0.3f).localPosition += new Vector3(length * 0.56f, -wide * 0.25f, 0f);
            return t;
        }

        protected override IEnumerator Round()
        {
            for (int pass = 0; pass < (Halved ? 2 : 1); pass++)
            {
                folded = 0f; beat = 3.4f;       // wings wide, and a shiver of powder
                PowderTrail trail = PowderTrail.Lay(G, Halved ? 4.6f : 4.2f, Powder);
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
                // Drawn to whoever is burning: straight down your own side of the ring.
                beat = 5f; folded = 1f; Body.Radius = R * 0.55f;      // gathered to a point
                yield return Charge(G.Player.Angle, 1f, 1.1f, 1f);
                beat = 1f; folded = 0f; Body.Radius = R * 0.4f;
            }
            else yield return AimedBurst(() => PartPos(lamps[Random.Range(0, 2)]), 4, 0.24f, 14f);
            yield return Wait(0.5f);
        }

        protected override void OnPartDestroyed(Part p) { if (!lamps[0].Alive && !lamps[1].Alive) CoreOpen = bare.Open(Core); }
        protected override void OnHalved() { foreach (Transform w in fore) w.GetChild(0).GetComponent<MeshRenderer>().sharedMaterial = Look.Lit(new Color(1f, 0.42f, 0.34f), 0.4f); }

        protected override void Pose(float dt)
        {
            CoreOpen = State == St.Fight && !lamps[0].Alive && !lamps[1].Alive && bare.Open(Core);
            fold = Mathf.MoveTowards(fold, folded, dt * 2.4f);
            float e = Tunnel.EaseInOut(fold), flap = Mathf.Sin(FightTime * 2.6f * beat) * (1f - 0.8f * e);
            for (int i = 0; i < 2; i++)
            {
                // Wide and high; or folded down in front of it, like something held out to the fire.
                float a = Mathf.Lerp(0.6f + 0.1f * flap, -0.62f, e), reach = Mathf.Lerp(1.24f - 0.14f * Mathf.Abs(flap), 0.74f, e);
                float angle = i == 0 ? a : Mathf.PI - a, back = i == 0 ? a - 0.95f : Mathf.PI - a + 0.95f;
                lamps[i].Angle = angle; lamps[i].RadiusScale = reach;
                fore[i].localRotation = Quaternion.Euler(0f, 0f, angle * Mathf.Rad2Deg);
                fore[i].localScale = new Vector3(reach * 1.03f / Span, i == 0 ? 1f : -1f, 1f);
                hind[i].localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(back, i == 0 ? -1.25f : Mathf.PI + 1.25f, e) * Mathf.Rad2Deg);
                hind[i].localScale = new Vector3(0.8f + 0.12f * flap - 0.15f * e, i == 0 ? 1f : -1f, 1f);
                feelers[i].localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(FightTime * 3.1f + i) * 7f);
            }
            fur.localPosition = new Vector3(0f, 0.25f * flap, 0f);
            Core.T.localPosition = new Vector3(0f, 0.25f * flap - R * 0.06f, -2.1f);
            Core.T.gameObject.SetActive(State == St.Fight && !lamps[0].Alive && !lamps[1].Alive);      // the ember is deep in the fur until then
            transform.localScale = Vector3.one * small;
        }

        /// <summary>It sees its own light ahead of it in the fog, and goes to it, very gently; then there is only powder.</summary>
        protected override IEnumerator Die()
        {
            folded = 0f; beat = 0.7f;
            foreach (Part p in lamps) p.T.gameObject.SetActive(false);
            flame = new GameObject("Its Light").transform;
            flame.SetParent(transform.parent, false);
            MeshKit.Child(flame, "Light", MeshKit.Ico(0.5f, 2), Look.Glow(LampLight, 2.8f), Vector3.zero, Vector3.zero);
            MeshKit.Child(flame, "Halo", Look.HaloCard, Look.Halo(LampLight, 0.9f), new Vector3(0f, 0f, -0.3f), Vector3.zero, 9f);
            float size = 0f;
            for (float t = 0f; t < 3.6f; t += Time.deltaTime)
            {
                float e = Tunnel.EaseInOut(t / 3.4f);
                size = Mathf.MoveTowards(size, 1f, Time.deltaTime);
                Vector3 light = new Vector3(0f, 1.5f, Z + 4f);
                flame.position = light; flame.localScale = Vector3.one * size * (1f + 0.12f * Mathf.Sin(t * 9f));
                FightTime += Time.deltaTime;                    // the wings go on beating, slower
                BodyAngle = Mathf.PI * 0.5f + 2.6f * (1f - e); BodyOut = 0.5f * e * (1f - e) * 2f + 0.12f * e;
                CurrentZ = Mathf.Lerp(Z, light.z, e);
                small = 1f - 0.8f * e;
                if (Random.value < 0.35f) Effects.I.Sparkle(CentrePos + (Vector3)(Random.insideUnitCircle * R * small), Powder, 2, 1.2f);
                yield return null;
            }
            AudioHub.I.Play(Sfx.Coin, 0.6f, 0.5f);
            foreach (Transform c in transform) c.gameObject.SetActive(false);
            Juice.I.Flash(new Color(1f, 0.85f, 0.7f), 0.3f);
            for (float t = 0f; t < 1.8f; t += 0.06f)
            {
                flame.localScale = Vector3.one * Mathf.Max(0f, 1f - t * 1.4f);
                for (int i = 0; i < 3; i++) Effects.I.Sparkle(flame.position + new Vector3(Random.Range(-5f, 5f), Random.Range(-4f, 3f) - t * 2f, Random.Range(-6f, 0f)), i == 0 ? LampLight : Powder, 3, 1.5f);
                yield return Wait(0.06f);
            }
            Destroy(flame.gameObject);
        }

        void OnDestroy() { if (flame != null) Destroy(flame.gameObject); }
    }

    /// <summary>
    /// The Mothlight's powder: it settles wherever you fly, and a moment later it catches, in the order you flew it. Keep
    /// moving, slowly, and never back over your own path. It is fire: a roll goes over it.
    /// </summary>
    public sealed class PowderTrail : Standing
    {
        const int Cells = 90;
        const float Fuse = 1.45f, Burn = 1.5f, Cell = Tunnel.TwoPi / Cells;
        readonly float[] lit = new float[Cells];         // when it catches; 0 for clean
        readonly Transform[] dust = new Transform[Cells], fire = new Transform[Cells];
        float dusting, way, last;
        int lastCell = -1;

        public static PowderTrail Lay(Game g, float dusting, Color color)
        {
            PowderTrail p = New<PowderTrail>(g.HazardRoot, "Powder Trail", 0.7f, dusting + Fuse + Burn - 0.7f, false);
            p.dusting = dusting;
            p.way = Random.value < 0.5f ? -1f : 1f;
            Material mote = Look.Glow(color, 1.5f), hot = Look.Glow(new Color(1f, 0.36f, 0.04f), 2.6f), heart = Look.Glow(new Color(1f, 0.8f, 0.35f), 2.6f);
            for (int i = 0; i < Cells; i++)
            {
                float a = (i + 0.5f) * Cell;
                p.dust[i] = new GameObject("Dust").transform;
                p.dust[i].SetParent(p.transform, false);
                p.fire[i] = new GameObject("Fire").transform;
                p.fire[i].SetParent(p.transform, false);
                foreach (Transform t in new[] { p.dust[i], p.fire[i] }) { t.localPosition = Tunnel.Ring(a); t.localRotation = Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg - 90f); t.gameObject.SetActive(false); }
                for (int k = 0; k < 4; k++) MeshKit.Child(p.dust[i], "Mote", MeshKit.Octa(0.09f, 0.09f, 0.09f), mote, new Vector3((k - 1.5f) * 0.14f, (k * 7 + i * 3) % 5 * 0.22f - 0.44f, 0f), Vector3.zero);
                MeshKit.Child(p.fire[i], "Flame", MeshKit.Pyramid(4, 0.36f, 1.9f), hot, new Vector3(0f, -0.4f, 0f), Vector3.zero);
                MeshKit.Child(p.fire[i], "Heart", MeshKit.Pyramid(4, 0.2f, 1.1f), heart, new Vector3(0f, -0.4f, -0.25f), Vector3.zero);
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
                if (Random.value < 0.5f) Effects.I.Sparkle(Tunnel.Ring(Random.value * Tunnel.TwoPi) + Vector3.forward * Random.Range(0f, 9f), new Color(1f, 0.75f, 0.94f), 1, 0.9f);
            }
            for (int i = 0; i < Cells; i++)
            {
                bool powder = lit[i] > 0f && Age < lit[i], burning = BurnsAt(i, Age);
                if (dust[i].gameObject.activeSelf != powder) dust[i].gameObject.SetActive(powder);
                if (fire[i].gameObject.activeSelf != burning)
                {
                    fire[i].gameObject.SetActive(burning);
                    if (burning && i % 4 == 0) { AudioHub.I.Play(Sfx.WallPass, 0.35f, 1.7f); Effects.I.Sparks(fire[i].position, new Color(1f, 0.7f, 0.3f), 2); }
                }
                if (powder) dust[i].localScale = Vector3.one * (0.8f + 0.5f * Mathf.Abs(Mathf.Sin(Age * 6f + i * 1.7f)));
                if (burning)
                {
                    float t = Age - lit[i], h = Mathf.Clamp01(t / 0.12f) * Mathf.Clamp01((Burn - t) / 0.3f);
                    fire[i].localScale = new Vector3(1f, h * (0.75f + 0.45f * Mathf.PerlinNoise(Age * 7f, i * 0.7f)), 1f);
                }
            }
        }
    }

    /// <summary>
    /// Stage 32: a giant of round boulders asleep on its side. When it turns over the whole tunnel turns with it, and the
    /// boulders lying loose in the bottom come rolling round the ring to wherever the bottom is now. Each turn leaves the
    /// back of its neck open.
    /// </summary>
    public sealed class Sleepwalker : KitBoss
    {
        static readonly Color Rock = new Color(1f, 0.86f, 0.72f), Dark = new Color(0.82f, 0.64f, 0.58f), Moss = new Color(0.2f, 0.85f, 0.5f), Eye = new Color(0.63f, 1f, 0.85f), Sore = new Color(1f, 0.3f, 0.1f);
        const float Neck = 2.2f, TurnTime = 1.5f;
        readonly Transform[] eyes = new Transform[2], collar = new Transform[2];
        Transform body, arm, knee;
        Part nape;
        Timed gap;
        float down = -Mathf.PI * 0.5f, breath, open, stir, wide = 0.24f, lying;
        float rolled;           // degrees the tunnel stands at

        protected override float Uptime => 0.3f;
        protected override float Grade => 0.3f;

        protected override void Build()
        {
            Body.Radius = R * 0.62f;
            body = new GameObject("Curl").transform;
            body.SetParent(Hull, false);
            // Curled up: back along the top left, head tucked in at the right, knees drawn up under it.
            for (int k = 0; k < 7; k++)
            {
                float a = 2.75f - k * 0.42f;
                Ball(body, R * (0.3f - 0.018f * Mathf.Abs(k - 3)), Around.At(a, R * 0.5f, 0.4f), k % 2 == 0 ? Rock : Dark, 0f, 0.13f, k);
            }
            Ball(body, R * 0.44f, new Vector3(-R * 0.08f, -R * 0.02f, 0.5f), Dark, 0f, 0.1f, 3);
            Transform head = new GameObject("Head").transform;
            head.SetParent(body, false);
            head.localPosition = new Vector3(R * 0.42f, R * 0.12f, -2.2f);
            head.localScale = Vector3.one * 1.3f;
            head.localRotation = Quaternion.Euler(0f, 0f, -30f);
            Ball(head, R * 0.33f, Vector3.zero, Rock, 0f, 0.05f, 1);
            Slab(head, new Vector3(R * 0.42f, R * 0.09f, 0.8f), new Vector3(0f, R * 0.13f, -R * 0.25f), Dark, 4f);        // the brow
            Ball(head, R * 0.075f, new Vector3(0f, -R * 0.04f, -R * 0.33f), Rock * 1.1f, 0f, 0.12f, 2);
            Slab(head, new Vector3(R * 0.2f, R * 0.03f, 0.2f), new Vector3(0.1f, -R * 0.17f, -R * 0.28f), new Color(0.14f, 0.1f, 0.18f), -6f);
            for (int s = 0; s < 2; s++)
            {
                eyes[s] = new GameObject("Eye").transform;
                eyes[s].SetParent(head, false);
                eyes[s].localPosition = new Vector3((s * 2 - 1) * R * 0.14f, R * 0.03f, -R * 0.33f);
                MeshKit.Child(eyes[s], "Glow", MeshKit.Octa(R * 0.11f, R * 0.09f, 0.25f), Look.Glow(Eye, 2f), Vector3.zero, Vector3.zero);
            }
            for (int k = 0; k < 9; k++)      // moss for hair, and down its back
                Ball(k < 6 ? head : body, R * 0.12f, k < 6 ? new Vector3((k % 3 - 1) * R * 0.15f, R * (0.27f + 0.06f * (k / 3)), (k / 3 - 0.6f) * 1.2f) : Around.At(1.7f + (k - 6) * 0.38f, R * 0.76f, 0.2f), Moss, 0f, 0.34f, k % 6);
            arm = new GameObject("Arm").transform;
            arm.SetParent(body, false);
            arm.localPosition = new Vector3(-R * 0.3f, -R * 0.12f, -2.2f);
            for (int k = 0; k < 4; k++) Ball(arm, R * (0.16f - 0.012f * k), new Vector3(R * 0.17f * k, -R * 0.09f * k * k * 0.55f, 0f), k == 3 ? Rock * 1.08f : k % 2 == 0 ? Dark : Rock, 0f, 0.12f, k);
            knee = new GameObject("Knees").transform;
            knee.SetParent(body, false);
            for (int k = 0; k < 5; k++) Ball(knee, R * (k == 4 ? 0.13f : 0.2f - 0.02f * k), Around.At(-0.55f - k * 0.5f, R * (k % 2 == 0 ? 0.62f : 0.42f), -1.2f), k % 2 == 0 ? Rock : Dark, 0f, 0.13f, k + 1);

            // The gap at the back of its neck: two stones that part on something sore. (+Y is inward here.)
            nape = WeakPoint("Nape", Neck, 0.5f, 62, Sore, 0.86f, -0.9f);
            Lamp(nape.T, MeshKit.Octa(R * 0.2f, R * 0.13f, 0.5f), Vector3.zero);
            for (int s = 0; s < 2; s++) collar[s] = Ball(nape.T, R * 0.2f, Vector3.zero, s == 0 ? Rock : Dark, 0f, 0.12f, s + 2);
            Heart("Dream", 44, Sore, R * 0.17f, -3.4f);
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
            body.localScale = new Vector3(1f + 0.018f * swell, 1f + 0.03f * swell, 1f + 0.05f * swell);
            body.localRotation = Quaternion.Euler(0f, 0f, stir + lying);
            arm.localRotation = Quaternion.Euler(0f, 0f, 4f * swell + stir * 1.4f);
            knee.localRotation = Quaternion.Euler(0f, 0f, -3f * swell - stir);
            foreach (Transform e in eyes) e.localScale = new Vector3(1.15f, Mathf.Max(0.1f, wide), 1f);
        }

        /// <summary>It opens its eyes, sees the hour, shuts them, turns the tunnel the right way up, and settles for good.</summary>
        protected override IEnumerator Die()
        {
            foreach (Transform e in eyes) e.GetChild(0).GetComponent<MeshRenderer>().sharedMaterial = Look.Glow(Eye, 2.8f);
            float from = rolled, home = Mathf.Round(rolled / 360f) * 360f;
            for (float t = 0f; t < 1.1f; t += Time.deltaTime) { wide = Mathf.Lerp(0.24f, 1.5f, Tunnel.EaseOut(t / 0.5f)); yield return null; }
            for (float t = 0f; t < 1f; t += Time.deltaTime) { stir = -7f * Mathf.Sin(t * 5f) * (1f - t); yield return null; }     // is that the time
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
            for (float t = 0f; t < 1.6f; t += Time.deltaTime) { CurrentZ += 26f * t * Time.deltaTime; BodyOut += 0.7f * t * Time.deltaTime; yield return null; }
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
    /// The Sleepwalker's boulders: a heap lying in the bottom of the ring. When the tunnel tips they shiver towards the side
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
                for (int k = 0; k < 3; k++) MeshKit.Child(t, "Moss", MeshKit.Ico(Size * 0.34f, 1, 0.3f, k), Look.Lit(new Color(0.3f, 0.7f, 0.5f), 0.2f), Around.At(k * 2.1f, Size * 0.86f, -0.05f), Vector3.zero);
                s.rocks.Add(t);
                s.hot.Add(MeshKit.Child(s.transform, "Rim", MeshKit.Arc(Size * 0.98f, Size * 1.12f, 0f, Tunnel.TwoPi, 20, 0.04f), Look.Glow(new Color(1f, 0.28f, 0.08f), 2.2f), Vector3.zero, Vector3.zero).transform);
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
    /// Stage 34: a hundred and more letters that hold a shape for a while. As a heron it stabs where you are; as a dart it
    /// flies through your side of the ring; as a folded blade it lies right across the tunnel and turns like a page. Between
    /// folds it is only paper, blowing about, with a red wax seal at its middle, off to one side.
    /// </summary>
    public sealed class DeadLetterOffice : KitBoss
    {
        const int Count = 132;
        enum Shape { Loose, Heron, Dart, Blade }
        sealed class Leaf { public Transform T; public MeshRenderer Body, Flap; public Vector3 From; public Quaternion Lay; public float Late, Phase, Orbit, Reach; public bool Hard; public Vector3 Out; }

        readonly List<Leaf> leaves = new List<Leaf>();
        readonly Vector3[] spots = new Vector3[Count];         // the shape, about the body's middle, in world units
        readonly float[] slant = new float[Count];
        Shape shape = Shape.Loose;
        Timed seal;
        float folded = 1f, stab, stabAt, face, foldTime = 0.9f;
        PageTurn page;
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
                var (t, body, flap) = Post.Make(flock);
                leaves.Add(new Leaf { T = t, Body = body, Flap = flap, Late = Random.Range(0f, 0.4f), Phase = Random.value * 20f, Orbit = Random.Range(0.6f, 1.5f), Reach = Mathf.Lerp(0.3f, 1.05f, Mathf.Sqrt(Random.value)), Lay = Random.rotation });
            }
            Heart("Seal", 100, Post.Wax, R * 0.21f, -2.4f);
            Transform wax = NewNode("Wax");
            wax.SetParent(Core.T, false);
            Drum(wax, 11, R * 0.3f, 0.5f, new Color(0.72f, 0.06f, 0.08f), 0.5f);
            for (int k = 0; k < 7; k++) Ball(wax, R * 0.075f, Around.At(k * 0.9f, R * 0.29f, 0.4f), new Color(0.72f, 0.06f, 0.08f), 0f, 0.2f, k % 6);
            Guard(seal = new Timed(1f), Core);
        }

        // ---- the shapes

        /// <summary>Spread the letters along these lines, each with its share, in the order given.</summary>
        void Along(params (Vector2 a, Vector2 b, float wide, float share)[] lines)
        {
            float all = 0f;
            foreach (var l in lines) all += l.share;
            int n = 0;
            for (int k = 0; k < lines.Length; k++)
            {
                var l = lines[k];
                int here = k == lines.Length - 1 ? Count - n : Mathf.RoundToInt(Count * l.share / all);
                Vector2 d = l.b - l.a, side = new Vector2(-d.y, d.x).normalized;
                for (int i = 0; i < here && n < Count; i++, n++)
                {
                    float u = (i + 0.5f) / here;
                    spots[n] = (Vector3)((l.a + d * u + side * (i % 3 - 1) * l.wide) * R) + Vector3.back * (0.3f * (i % 3));
                    slant[n] = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
                }
            }
        }

        static Vector2 V(float x, float y) => new Vector2(x, y);

        void Take(Shape next)
        {
            shape = next; folded = 0f;
            foreach (Leaf l in leaves) l.From = l.T.localPosition;
            if (next == Shape.Heron)
                Along((V(0.1f, -0.98f), V(0.02f, -0.3f), 0.02f, 10f), (V(0.02f, -0.3f), V(0.3f, -0.62f), 0.02f, 6f), (V(0.3f, -0.62f), V(0.26f, -0.98f), 0.02f, 5f),       // legs
                    (V(-0.46f, -0.2f), V(0.34f, 0.12f), 0.12f, 34f), (V(-0.4f, -0.12f), V(-0.95f, -0.42f), 0.07f, 14f), (V(-0.1f, 0.1f), V(-0.72f, 0.52f), 0.1f, 22f),      // body, tail, wing
                    (V(0.34f, 0.14f), V(0.14f, 0.5f), 0.035f, 9f), (V(0.14f, 0.5f), V(0.34f, 0.84f), 0.035f, 9f), (V(0.34f, 0.84f), V(0.98f, 0.66f), 0.02f, 13f));          // neck and beak
            else if (next == Shape.Dart)
                Along((V(0f, 0.75f), V(-0.72f, -0.6f), 0.05f, 24f), (V(0f, 0.75f), V(0.72f, -0.6f), 0.05f, 24f), (V(0f, 0.75f), V(0f, -0.72f), 0.03f, 22f),
                    (V(-0.72f, -0.6f), V(-0.06f, -0.34f), 0.05f, 14f), (V(0.72f, -0.6f), V(0.06f, -0.34f), 0.05f, 14f), (V(-0.34f, 0f), V(0f, -0.2f), 0.1f, 12f), (V(0.34f, 0f), V(0f, -0.2f), 0.1f, 12f));
            AudioHub.I.Play(Sfx.WallPass, 0.7f, next == Shape.Loose ? 0.8f : 1.4f);
        }

        // ---- the fight

        protected override IEnumerator Round()
        {
            // Heron: it draws back its neck, and the beak comes down where you are.
            yield return Fold(Shape.Heron);
            for (int i = 0; i < (Halved ? 4 : 3); i++)
            {
                float at = G.Player.Angle, warn = Halved ? 0.85f : 1f;
                stabAt = at;
                BeakStab.Aim(G, at, warn, 0.35f);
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

            // Blade: one fold from wall to wall, turning; halved, it turns back on itself.
            shape = Shape.Blade; folded = 0f;
            foreach (Leaf l in leaves) l.From = l.T.localPosition;
            AudioHub.I.Play(Sfx.WallPass, 0.7f, 1.8f);
            page = PageTurn.Open(G, G.Player.Angle + Mathf.PI * 0.5f, (Random.value < 0.5f ? -1f : 1f) * (Halved ? 1.55f : 1.2f), 1.4f, Halved ? 5.4f : 4f, Halved);
            foldTime = 1.3f;
            yield return Until(page);
            page = null; foldTime = 0.9f;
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
            seal.Show(Halved ? 2.7f : 3.1f);
            for (int i = 0; i < 3; i++) { yield return AimedBurst(() => CentrePos, Halved ? 2 : 1, 0.16f, 13f); yield return Wait(Halved ? 0.65f : 0.85f); }
            yield return Wait(0.4f);
        }

        protected override void OnHalved() { foreach (Leaf l in leaves) l.Flap.sharedMaterial = Look.Glow(Post.Hot, 1.8f); }

        /// <summary>As the dart it is as wide as its wings, lying across the way it is pointing.</summary>
        protected internal override bool Touches(Vector2 at, float hull)
        {
            Vector2 d = at - (Vector2)BodyPos, up = new Vector2(Mathf.Cos(face), Mathf.Sin(face)), across = new Vector2(-up.y, up.x);
            float x = Mathf.Abs(Vector2.Dot(d, across)), y = Vector2.Dot(d, up);
            return y < 0.75f * R + hull && y > -0.65f * R - hull && x < 0.3f + hull + Mathf.Clamp01((0.75f * R - y) / (1.35f * R)) * 0.72f * R;
        }

        protected override void Pose(float dt)
        {
            CoreOpen = State == St.Fight && seal.Open(Core);
            Core.T.gameObject.SetActive(State != St.Dying && (shape == Shape.Loose || !Core.Alive));
            if (State == St.Dying) return;
            Core.T.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(FightTime * 2f) * 12f);
            folded = Mathf.Min(1.5f, folded + dt / foldTime);
            Quaternion turn = shape == Shape.Dart ? Quaternion.Euler(0f, 0f, (flying ? face : G.Player.Angle) * Mathf.Rad2Deg - 90f)
                            : Quaternion.Euler(0f, 0f, Mathf.Sin(FightTime * 1.3f) * 2f);
            bool mirror = shape == Shape.Heron && Mathf.Cos(stab != 0f ? stabAt : G.Player.Angle) < 0f;      // it looks your way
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
                    bool has = !ReferenceEquals(page, null);       // its last frame still counts
                    // Laid edge to edge right across the ring itself, not back where the boss was.
                    float u = ((i / 2) + 0.5f) / (Count / 2) * 2f - 1f;
                    float a = has ? page.Angle : 0f, out_ = has ? page.Out : 0f;
                    Vector3 along = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f), across = new Vector3(-along.y, along.x, 0f);
                    to = transform.InverseTransformPoint(along * (u * Tunnel.RingRadius * 1.36f) + across * ((i & 1) * 2 - 1) * 0.42f + Vector3.forward * (Mathf.Lerp(0.2f, -20f, out_) + (i & 1) * 0.3f));
                    lie = Quaternion.Euler(((i & 1) * 2 - 1) * 24f, 0f, a * Mathf.Rad2Deg);
                    size = 1.02f;
                    hard = has && page.Hard;
                }
                else
                {
                    Vector3 s = spots[i];
                    float deg = slant[i];
                    if (shape == Shape.Heron)
                    {
                        float neck = Mathf.Clamp01((i - (Count - 34)) / 33f);         // from the shoulder to the tip of the beak
                        if (i >= Count - 34)
                        {
                            if (stab < 0f) s = Vector3.Lerp(s, new Vector3(-0.05f, 0.35f, 0f) * R, -stab * 2f * neck);
                            if (mirror) s.x = -s.x;
                            if (stab > 0f) { s = Vector3.Lerp(s, Vector3.Lerp(new Vector3(mirror ? -0.3f : 0.3f, 0.12f, 0f) * R, eye * 1.12f, neck), stab); hard = true; }
                        }
                        else if (mirror) s.x = -s.x;
                        if (mirror) deg = 180f - deg;
                        s += Vector3.up * 0.15f * Mathf.Sin(FightTime * 2f);
                    }
                    else { hard = flying; s.z += Mathf.Abs(s.x) * 0.3f; }
                    to = turn * s;
                    lie = turn * Quaternion.Euler(shape == Shape.Dart ? 0f : 12f * Mathf.Sin(FightTime * 6f + i), 0f, deg);
                }
                l.T.localPosition = Vector3.Lerp(folded < 1f ? l.From : l.T.localPosition, to, folded < 1f ? e : 1f - Mathf.Exp(-dt * (stab > 0f || flying || shape == Shape.Blade ? 60f : 14f)));
                l.T.localRotation = Quaternion.Slerp(l.T.localRotation, lie, 1f - Mathf.Exp(-dt * 12f));
                l.T.localScale = Vector3.one * size;
                if (hard == l.Hard) continue;
                l.Hard = hard;
                Post.Harden(l.Body, l.Flap, hard);
                if (!hard && Halved) l.Flap.sharedMaterial = Look.Glow(Post.Hot, 1.8f);
            }
        }

        /// <summary>The seal breaks. They hang there a moment; then each turns to face its own way, and goes, all at once.</summary>
        protected override IEnumerator Die()
        {
            Effects.I.Debris(CentrePos, Post.Wax, 16, 1.4f);
            AudioHub.I.Play(Sfx.Hit, 1f, 0.6f);
            foreach (Leaf l in leaves)
            {
                Post.Harden(l.Body, l.Flap, false);
                Vector2 d = Random.insideUnitCircle.normalized;
                l.Out = new Vector3(d.x, d.y, Random.Range(-0.9f, 0.5f)).normalized;
            }
            for (float t = 0f; t < 1.1f; t += Time.deltaTime)
            {
                foreach (Leaf l in leaves) { l.T.localPosition += l.Out * (0.5f * Time.deltaTime); l.T.localRotation = Quaternion.Slerp(l.T.localRotation, Quaternion.LookRotation(Vector3.forward, l.Out), Time.deltaTime * 5f); }
                yield return null;
            }
            AudioHub.I.Play(Sfx.ExtraLife, 0.6f, 0.8f);
            Juice.I.Flash(Post.Paper, 0.3f);
            for (float t = 0f; t < 2f; t += Time.deltaTime)
            {
                foreach (Leaf l in leaves)
                {
                    l.T.localPosition += l.Out * ((4f + 46f * t * t) * Time.deltaTime);
                    if (Random.value < 0.05f) Effects.I.Sparkle(l.T.position, Post.Paper, 1, 0.8f);
                }
                yield return null;
            }
        }
    }

    /// <summary>The heron's beak on the ring: solid in one narrow slice, from the moment it lands until it is drawn back.</summary>
    public sealed class BeakStab : Standing
    {
        const float Half = 0.13f;
        float angle;
        MeshRenderer mark;
        public static BeakStab Aim(Game g, float angle, float warn, float hold)
        {
            BeakStab b = New<BeakStab>(g.HazardRoot, "Beak", warn, hold, true);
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
        protected override void OnStrike() { AudioHub.I.Play(Sfx.Hit, 1f, 0.5f); Effects.I.Sparks(Tunnel.Ring(angle), Post.Hot, 10); }
    }

    /// <summary>The folded blade: solid right across the tunnel, turning; it may stop and turn back. No roll goes through it. The letters are the boss's.</summary>
    public sealed class PageTurn : Standing
    {
        const float Half = 0.09f, Pause = 0.55f;
        float first, rate;
        bool back;
        Transform edges;
        MeshRenderer[] marks;
        public float Angle => AngleAt(Age);
        public float Out => Left01;
        public bool Hard => Live;

        public static PageTurn Open(Game g, float first, float rate, float warn, float hold, bool back)
        {
            PageTurn p = New<PageTurn>(g.HazardRoot, "Page", warn, hold, true);
            p.first = first; p.rate = rate; p.back = back;
            p.edges = new GameObject("Edges").transform;
            p.edges.SetParent(p.transform, false);
            for (int s = -1; s <= 1; s += 2) MeshKit.Child(p.edges, "Edge", MeshKit.Box(new Vector3(Tunnel.RingRadius * 2.72f, 0.14f, 0.3f)), Look.Glow(Post.Hot, 2.6f), new Vector3(0f, Half * Tunnel.RingRadius * s, -0.3f), Vector3.zero);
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
    /// Stage 35: a vast old toadstool with a crown for a cap. He lets down his gill-threads all round the ring like a bead
    /// curtain, with one bald patch in it that wanders; keep inside it. From in there, and only there, the slow light in his
    /// stalk can be hit.
    /// </summary>
    public sealed class SoftKing : KitBoss
    {
        static readonly Color Flesh = new Color(0.78f, 0.34f, 0.46f), Pale = new Color(0.92f, 0.86f, 0.76f), Gill = new Color(0.9f, 0.76f, 0.74f), Glow = new Color(0.12f, 1f, 0.3f), Gold = new Color(1f, 0.78f, 0.3f);

        /// <summary>The light is felt only from inside the bald patch.</summary>
        sealed class InPatch : Lock
        {
            public BeadCurtain Curtain; public bool Awake;
            bool Down => Curtain != null && !Curtain.Dead && Curtain.IsDown && Awake;
            public override bool Open(Part p) => Down;
            public override bool Accepts(Part p, float angle, KitBoss boss) => Down && Mathf.Abs(Tunnel.Delta(Curtain.Patch, angle)) < BeadCurtain.PatchHalf;
            public override float StandAt(Part p, KitBoss boss, ref bool roll) => Down ? Curtain.Patch : float.NaN;
        }

        readonly List<Transform> threads = new List<Transform>();
        Transform crown, stalk, lids, sprout;
        InPatch light;
        float breath, let, slump;

        protected override float Uptime => 0.36f;
        protected override float Grade => 0.35f;

        protected override void Build()
        {
            Body.Radius = R * 0.72f;
            stalk = new GameObject("Stalk").transform;
            stalk.SetParent(Hull, false);
            for (int k = 0; k < 7; k++)        // fat at the foot, and creased
                MeshKit.Child(stalk, "Fold", MeshKit.Ico(1f, 2), Look.Lit(k % 2 == 0 ? Pale : Pale * 0.9f, 0.08f), new Vector3(0f, R * (-0.98f + k * 0.19f), 0.6f), Vector3.zero).transform.localScale = new Vector3(R * (0.42f - 0.032f * k), R * 0.17f, R * 0.34f);
            for (int s = -1; s <= 1; s += 2)       // a ring of old skin, like a collar, and two small courtiers
            {
                Transform c = MeshKit.Child(stalk, "Courtier", MeshKit.Ico(1f, 2), Look.Lit(Flesh * 0.9f, 0.1f), new Vector3(s * R * 0.62f, -R * 0.72f, -0.4f), Vector3.zero).transform;
                c.localScale = new Vector3(R * 0.2f, R * 0.13f, R * 0.2f);
                Slab(stalk, new Vector3(R * 0.08f, R * 0.3f, R * 0.08f), new Vector3(s * R * 0.62f, -R * 0.9f, -0.3f), Pale);
            }
            for (int k = 0; k < 14; k++) MeshKit.Child(stalk, "Collar", MeshKit.Pyramid(3, 0.42f, 1.5f), Look.Lit(Gill, 0.1f), new Vector3(Mathf.Cos(k * 0.449f) * R * 0.27f, R * 0.02f, Mathf.Sin(k * 0.449f) * R * 0.27f), new Vector3(0f, -k * 25.7f, 0f)).transform.localRotation *= Quaternion.Euler(0f, 0f, -150f);

            crown = new GameObject("Crown").transform;
            crown.SetParent(Hull, false);
            crown.localPosition = new Vector3(0f, R * 0.34f, 0f);
            MeshKit.Child(crown, "Cap", MeshKit.Ico(1f, 3), Look.Lit(Flesh, 0.12f), new Vector3(0f, R * 0.14f, 0.4f), Vector3.zero).transform.localScale = new Vector3(R * 1.02f, R * 0.44f, R * 0.7f);
            for (int s = -1; s <= 1; s += 2)       // how it droops
                MeshKit.Child(crown, "Droop", MeshKit.Ico(1f, 2), Look.Lit(Flesh * 0.94f, 0.12f), new Vector3(s * R * 0.72f, -R * 0.06f, 0.2f), new Vector3(0f, 0f, s * -28f)).transform.localScale = new Vector3(R * 0.34f, R * 0.26f, R * 0.5f);
            for (int k = 0; k < 7; k++)            // the points of it, soft ones, each with its bead
            {
                float u = (k - 3) / 3f, y = R * (0.52f - 0.24f * u * u);
                MeshKit.Child(crown, "Point", MeshKit.Pyramid(5, R * 0.1f, R * 0.32f), Look.Lit(Gold, 0.25f), new Vector3(u * R * 0.74f, y, -0.3f), new Vector3(0f, 0f, -u * 32f));
                Ball(crown, R * 0.05f, new Vector3(u * R * 0.74f + Mathf.Sin(u * 0.56f) * R * 0.33f, y + Mathf.Cos(u * 0.56f) * R * 0.33f, -0.3f), Glow, 1.3f);
            }
            for (int k = 0; k < 9; k++) Ball(crown, R * (0.05f + 0.03f * (k * 5 % 3)), new Vector3((k - 4) * R * 0.19f, R * (0.2f + 0.1f * (k * 2 % 3) - 0.012f * (k - 4) * (k - 4)), -R * (0.55f - 0.02f * (k - 4) * (k - 4))), Pale, 0f, 0.1f, k % 6).localScale = new Vector3(1f, 0.8f, 0.4f);
            for (int k = 0; k < 25; k++)           // the gills
            {
                float u = (k - 12) / 12f;
                Slab(crown, new Vector3(0.12f, R * (0.3f - 0.13f * u * u), 1.6f), new Vector3(u * R * 0.86f, -R * (0.13f + 0.1f * u * u), -0.7f), k % 2 == 0 ? Gill : Gill * 0.8f);
                Transform t = new GameObject("Thread").transform;
                t.SetParent(crown, false);
                t.localPosition = new Vector3(u * R * 0.84f, -R * (0.24f + 0.07f * u * u), -1.3f - 0.4f * (k % 2));
                for (int b = 0; b < 5; b++) Ball(t, 0.13f, new Vector3(0f, -0.42f * b, 0f), b == 4 ? Glow : Pale, b == 4 ? 1.4f : 0f);
                threads.Add(t);
            }

            Heart("Light", 100, Glow, R * 0.17f, -R * 0.42f);
            lids = new GameObject("Lids").transform;
            lids.SetParent(Core.T, false);
            for (int s = -1; s <= 1; s += 2) MeshKit.Child(lids, "Lid", MeshKit.Ico(1f, 2), Look.Lit(Pale * 0.94f, 0.06f), new Vector3(0f, s * R * 0.2f, 0f), Vector3.zero).transform.localScale = new Vector3(R * 0.23f, R * 0.13f, R * 0.2f);
            Guard(light = new InPatch(), Core);
        }

        protected override IEnumerator Round()
        {
            // The first one down he sleeps through: nothing to hit, only the patch to keep to.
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
            light.Curtain = BeadCurtain.LetDown(G, from, (Random.value < 0.5f ? -1f : 1f) * (Halved ? 1.25f : 0.85f), 1.7f, hold, Halved);
            light.Awake = awake;
            yield return Until(light.Curtain);
            let = 0f;
            light.Awake = false;
        }

        IEnumerator Puffs()
        {
            // A cough of spores: little toadstools that come up round the ring and go off in order.
            float a = G.Player.Angle, way = Random.value < 0.5f ? -1f : 1f;
            var at = new float[Halved ? 5 : 3];
            for (int i = 0; i < at.Length; i++) at[i] = a + way * i * 0.62f;
            Effects.I.Sparkle(CentrePos + Vector3.up * R * 0.5f, Glow, 16, 2f);
            yield return Until(PlantCharges(0.3f, Glow, 1.3f, 0.42f, at));
        }

        protected override void OnLit(Part p, bool lit) { if (lit) AudioHub.I.Play(Sfx.Coin, 0.5f, 0.6f); }
        protected override void OnHalved() { slump = 1f; AudioHub.I.Play(Sfx.WallPass, 0.8f, 0.4f); Effects.I.Sparkle(CentrePos + Vector3.up * R * 0.5f, Glow, 30, 3f); }

        protected override void Pose(float dt)
        {
            CoreOpen = State == St.Fight && light.Open(Core);
            if (State == St.Dying) return;
            breath += dt * 1.3f;
            float s = Mathf.Sin(breath), down = 0f;
            foreach (Transform t in threads)
            {
                float want = 1f + 2.1f * let;
                Vector3 z = t.localScale;
                z.y = Mathf.MoveTowards(z.y, want, dt * 2.6f);
                t.localScale = z;
                t.localRotation = Quaternion.Euler(0f, 0f, 5f * Mathf.Sin(breath * 1.7f + down));
                down += 0.5f;
            }
            crown.localScale = new Vector3(1f + 0.02f * s, 1f - 0.035f * s, 1f);
            crown.localRotation = Quaternion.Euler(0f, 0f, 2.5f * Mathf.Sin(breath * 0.6f) - 9f * slump);       // halved, it has slipped over one side
            stalk.localScale = new Vector3(1f - 0.02f * s, 1f + 0.015f * s, 1f);
            // A slow blink while he is awake; shut when he isn't.
            float open = CoreOpen ? Mathf.Clamp01(Mathf.Abs(Mathf.Sin(breath * 0.8f)) * 5f) : 0f;
            lids.GetChild(0).localPosition = new Vector3(0f, -R * Mathf.Lerp(0.07f, 0.25f, open), -0.3f);
            lids.GetChild(1).localPosition = new Vector3(0f, R * Mathf.Lerp(0.07f, 0.25f, open), -0.3f);
        }

        /// <summary>The crown slides off sideways, slowly, with great dignity. Then something small and green comes up where it was.</summary>
        protected override IEnumerator Die()
        {
            lids.GetChild(0).localPosition = new Vector3(0f, -R * 0.07f, -0.3f); lids.GetChild(1).localPosition = new Vector3(0f, R * 0.07f, -0.3f);
            AudioHub.I.Play(Sfx.WallPass, 0.9f, 0.3f);
            Vector3 from = crown.localPosition;
            float tilt = crown.localEulerAngles.z > 180f ? crown.localEulerAngles.z - 360f : crown.localEulerAngles.z;
            for (float t = 0f; t < 2.6f; t += Time.deltaTime)
            {
                float e = t / 2.6f, slide = e * e;
                crown.localRotation = Quaternion.Euler(0f, 0f, tilt - 78f * slide);
                crown.localPosition = from + new Vector3(R * 1.05f * Mathf.Sqrt(e) * e, -R * 1.9f * slide * e, -2f * e);
                foreach (Transform b in threads) b.localRotation = Quaternion.Euler(0f, 0f, 60f * slide);
                if (Random.value < 0.2f) Effects.I.Sparkle(crown.position + Random.insideUnitSphere * R * 0.6f, Glow, 2, 1.6f);
                yield return null;
            }
            AudioHub.I.Play(Sfx.BigBoom, 0.7f, 0.4f);
            Juice.I.Shake(0.7f);
            for (int i = 0; i < 6; i++) Effects.I.Burst(CentrePos + new Vector3(R * Random.Range(0.4f, 1.2f), -R * 0.9f, -2f), Glow, 1.6f, 10, false);
            crown.gameObject.SetActive(false);
            sprout = new GameObject("Heir").transform;
            sprout.SetParent(stalk, false);
            sprout.localPosition = new Vector3(0f, R * 0.24f, -0.6f);
            Slab(sprout, new Vector3(0.32f, 1.7f, 0.32f), new Vector3(0f, 0.8f, 0f), new Color(0.7f, 1f, 0.6f), 0f, 0.9f);
            MeshKit.Child(sprout, "Cap", MeshKit.Ico(1f, 2), Look.Glow(new Color(0.15f, 0.95f, 0.3f), 1.2f), new Vector3(0f, 1.75f, 0f), Vector3.zero).transform.localScale = new Vector3(1.15f, 0.6f, 1.15f);
            for (float t = 0f; t < 2f; t += Time.deltaTime)
            {
                sprout.localScale = Vector3.one * (Tunnel.EaseOut(t / 1.1f) + 0.12f * Mathf.Sin(t * 11f) * Mathf.Exp(-t * 2f)) * 1.25f;
                sprout.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 4f) * 6f);
                yield return null;
            }
            AudioHub.I.Play(Sfx.Coin, 0.7f, 1.3f);
            Effects.I.Sparkle(sprout.position + Vector3.up * 2f, Glow, 14, 1.6f);
            // The lane carries you on past him.
            for (float t = 0f; t < 1.3f; t += Time.deltaTime) { CurrentZ -= 40f * t * Time.deltaTime; BodyAngle = -Mathf.PI * 0.5f; BodyOut = 1.3f * t * t; yield return null; }
        }
    }

    /// <summary>
    /// The Soft King's bead curtain: threads hung across the ring at every angle but for one bald patch, which walks. They
    /// swing in from the wall as they come down, so the patch is there to be seen and flown to first. Solid.
    /// </summary>
    public sealed class BeadCurtain : Standing
    {
        public const float PatchHalf = 0.46f;
        const int Threads = 60, Beads = 6;
        const float Inner = 0.72f, Outer = 1.34f;
        readonly Transform[] threads = new Transform[Threads];
        readonly float[] down = new float[Threads];
        readonly Transform[] posts = new Transform[2];
        float first, rate;
        bool turns;

        public bool IsDown => Live;
        /// <summary>The middle of the bald patch.</summary>
        public float Patch => PatchAt(Age);

        public static BeadCurtain LetDown(Game g, float patch, float rate, float warn, float hold, bool turns)
        {
            BeadCurtain c = New<BeadCurtain>(g.HazardRoot, "Bead Curtain", warn, hold, true);
            c.first = patch; c.rate = rate; c.turns = turns;
            Material pale = Look.Lit(new Color(0.95f, 0.86f, 0.8f), 0.3f), string_ = Look.Lit(new Color(0.6f, 0.46f, 0.5f), 0.2f), hot = Look.Glow(new Color(1f, 0.26f, 0.1f), 2f);
            for (int i = 0; i < Threads; i++)
            {
                Transform t = c.threads[i] = new GameObject("Thread").transform;
                t.SetParent(c.transform, false);
                float len = (Outer - Inner) * Tunnel.RingRadius;
                MeshKit.Child(t, "String", MeshKit.Box(new Vector3(len, 0.07f, 0.07f)), string_, new Vector3(-len * 0.5f, 0f, 0f), Vector3.zero);
                for (int b = 0; b < Beads; b++) MeshKit.Child(t, "Bead", MeshKit.Ico(b == Beads - 1 ? 0.3f : 0.23f, 1), b == Beads - 1 || (b + i) % 4 == 0 ? hot : pale, new Vector3(-len * (b + 1f) / Beads, 0f, 0f), Vector3.zero);
            }
            // The edges of the patch, in his own green: this is the way in.
            for (int s = 0; s < 2; s++)
            {
                c.posts[s] = new GameObject("Edge").transform;
                c.posts[s].SetParent(c.transform, false);
                for (int b = 0; b < 7; b++) MeshKit.Child(c.posts[s], "Bead", MeshKit.Ico(0.2f, 1), Look.Glow(new Color(0.12f, 1f, 0.3f), 1.7f), new Vector3((Inner + (Outer - Inner) * b / 6f) * Tunnel.RingRadius, 0f, -0.3f), Vector3.zero);
            }
            c.Draw(0f);
            g.AddHazard(c);
            return c;
        }

        float PatchAt(float at)
        {
            float t = Mathf.Clamp(at - WarnTime - 0.5f, 0f, Hold);
            if (!turns) return first + rate * t;
            float leg = (Hold - 0.5f) * 0.5f;      // halved, it thinks again half way and walks back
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
