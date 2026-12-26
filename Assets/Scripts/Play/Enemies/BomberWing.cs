using System.Collections;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// The Bomber Wing (RSG-T251): three heavy bombers in line that cross the course from one side to the other with their bays open. The
    /// ring is marked where the bombs will fall, all but one stretch; the bombs come down after them one by one and go off on the ring. Get
    /// to the stretch that isn't marked. Each bomber lays every third bomb, so one shot down is a hole all along the curtain.
    /// </summary>
    public sealed class BomberWing : GroupStyle
    {
        const int Bombs = 14;
        const float Home = 14f, Half = 1.7f, Clear = 0.58f, Tail = 0.42f;      // radians: half the curtain, half the gap, from one bomber to the next
        static readonly Color Engine = new Color(0.5f, 0.75f, 1f);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() => Foes.Add<BomberWing>("BomberWing", new Foe { Count = 3, Hp = 4, Points = 400, Radius = 1.25f, HoldZ = Home, Near = 9f, Big = true, Color = Engine });

        Transform bayL, bayR, rack;
        RingBand near, far;
        float open, lead, spin;
        bool flying;

        BomberWing Whole => (BomberWing)Mates[0];

        protected override void Build(Transform root)
        {
            FoeArt.Ship(root, "VoidWhale", 3, Livery.Blue, 4.4f);
            for (int s = -1; s <= 1; s += 2) FoeArt.Jet(root, new Vector3(s * 0.7f, 0.1f, -2.1f), 0.42f, 1.4f, Engine);
            Transform r = FoeArt.Joint(root, "Rack", new Vector3(0f, -0.75f, -0.1f));
            Kitbash.Of("Cylinderical_Connector").Fill(0.36f, 0.36f, 2.2f).Paint(Livery.Grey, FoeArt.Steel, 0f).Put(r);
            for (int i = 0; i < 6; i++)
            {
                float a = i * Tunnel.TwoPi / 3f;
                Transform b = FoeArt.Joint(r, "Load", new Vector3(Mathf.Cos(a) * 0.42f, Mathf.Sin(a) * 0.42f, i < 3 ? 0.55f : -0.55f));
                b.localScale = Vector3.one * 0.6f;
                Bomb.Shape(b);
            }
            FoeArt.Weld(r);
            var bays = new Transform[2];
            for (int s = 0; s < 2; s++)
            {
                bool l = s == 0;
                Transform d = bays[s] = FoeArt.Joint(root, l ? "BayL" : "BayR", new Vector3(l ? -0.8f : 0.8f, -0.45f, -0.1f));
                float way = l ? 1f : -1f;
                Mesh m = Foundry.Sheet("bomber bay" + s, 5, 1, (u, v) => new Vector3(way * 0.8f * Mathf.Sin(u * 1.5f), -0.95f * u, Mathf.Lerp(-1.25f, 1.25f, v)), (u, v) => 0.06f);
                MeshKit.Child(d, "Leaf", m, Skins.Of(Surface.Plate, new Color(0.12f, 0.14f, 0.19f), 3f), Vector3.zero, Vector3.zero);
            }
            FoeArt.Weld(root, r, bays[0], bays[1]);
        }

        protected override void Rig() { bayL = Find("BayL"); bayR = Find("BayR"); rack = Find("Rack"); Lean = 20f; }

        protected override void Placed() { if (Index == 0) lead = A; }

        protected override IEnumerator Attack()
        {
            flying = false;
            yield return Over(2f / Haste, k => { open = Mathf.MoveTowards(open, 0f, Dt * 2f); Throttle = 0.6f; });
            yield return Cue(1.8f);
            flying = true;
            float gap = Mathf.Lerp(-0.85f, 0.85f, Luck);       // from the middle, the way they fly
            float a0 = A, first = -Half - 0.35f - Tail * Index, end = first + 2f * (Half + 0.35f) + Tail * (Mates.Length - 1);
            if (Head) AudioHub.I.Play(Sfx.Warning, 0.4f, 0.85f);
            yield return Over(1.3f / Haste, k =>
            {
                A = a0 + Tunnel.Delta(a0, Mark + Way * first) * Tunnel.EaseInOut(k);
                open = Tunnel.EaseOut(k);
                Throttle = 0.6f + k;
                Marked(gap, k);
            });
            float was = first;
            yield return Over(2.8f / Haste, k =>
            {
                float at = Mathf.Lerp(first, end, k);
                A = Mark + Way * at;
                Throttle = 1.7f;
                Marked(gap, 1f);
                for (int n = Index; n < Bombs; n += Mates.Length)
                {
                    float place = Mathf.Lerp(-Half, Half, n / (Bombs - 1f));
                    if (place <= was || place > at || Mathf.Abs(place - gap) < Clear) continue;
                    Bomb.Drop(G, rack.position, Mark + Way * place, 9.5f * Haste);
                    spin += 60f;
                    AudioHub.I.Play(Sfx.Hit, 0.3f, 0.55f);
                }
                was = at;
            });
            if (Head) Whole.lead = A + Tail * Index;
            flying = false;
            // The last of them are still falling.
            yield return Over(1.7f / Haste, k => { open = 1f - Tunnel.EaseInOut(k); Marked(gap, 1f); });
            if (near != null) { near.Off(); far.Off(); }
        }

        /// <summary>Whoever is the head draws both stretches; if it is shot down the next one goes on with them.</summary>
        void Marked(float gap, float k)
        {
            if (!Head) return;
            if (near == null) { near = RingBand.Of(G, E); far = RingBand.Of(G, E); }
            near.Show(Mark - Way * (Half + 0.12f), Mark + Way * (gap - Clear + 0.12f), k);
            far.Show(Mark + Way * (gap + Clear - 0.12f), Mark + Way * (Half + 0.12f), k);
        }

        protected override void Joints()
        {
            if (Head && !flying) Whole.lead += Mathf.Clamp(Tunnel.Delta(Whole.lead, Ship.Angle + 1f), -0.3f * Dt, 0.3f * Dt);
            if (!flying) A += Tunnel.Delta(A, Whole.lead - Tail * Index) * (1f - Mathf.Exp(-Dt * 2.2f));
            bayL.localRotation = Quaternion.Euler(0f, 0f, -110f * open);
            bayR.localRotation = Quaternion.Euler(0f, 0f, 110f * open);
            rack.localRotation = Quaternion.Slerp(rack.localRotation, Quaternion.Euler(0f, 0f, spin), 1f - Mathf.Exp(-Dt * 9f));
        }

        protected override void Ended() { near = far = null; }
    }

    /// <summary>One of a Bomber Wing's bombs: it falls to its place on the ring and goes off there. A shot sets it off early.</summary>
    public sealed class Bomb : Hazard
    {
        const float Reach = 1.05f, Burn = 0.28f, Body = 0.4f;
        static readonly Color Lit = new Color(1f, 0.35f, 0.12f);

        Transform model, lamp;
        Vector3 from;
        float angle, z, speed, life, burning = -1f;

        public static void Drop(Game g, Vector3 at, float angle, float speed)
        {
            var b = new GameObject("Bomb").AddComponent<Bomb>();
            b.transform.SetParent(g.HazardRoot, false);
            b.transform.position = b.from = at;
            b.angle = angle; b.z = at.z; b.speed = speed;
            b.model = Foes.Copy("bomb", b.transform, Build);
            b.model.rotation = Quaternion.LookRotation(Vector3.back, -Tunnel.Ring(angle));
            b.lamp = b.model.Find("Lamp");
            g.AddHazard(b);
        }

        static void Build(Transform root)
        {
            Shape(root);
            Transform l = FoeArt.Lamp(root, "Lamp", new Vector3(0f, 0f, 0.62f), Lit, 0.34f);
            FoeArt.Weld(root, l);
        }

        internal static void Shape(Transform root)
        {
            Mesh body = Foundry.Lathe("bomb body", 10, new Vector2(-0.7f, 0f), new Vector2(-0.7f, 0.12f), new Vector2(-0.35f, 0.2f), new Vector2(0.05f, 0.33f), new Vector2(0.38f, 0.3f), new Vector2(0.6f, 0.14f), new Vector2(0.66f, 0f));
            MeshKit.Child(root, "Body", body, Skins.Of(Surface.Plate, new Color(0.24f, 0.25f, 0.24f), 0.8f), Vector3.zero, Vector3.zero);
            for (int i = 0; i < 4; i++)
                Kitbash.Of("NightAye_WingMini").Fit(0.5f).Pivot(0f, -1f, 0f).Paint(Livery.Grey, FoeArt.Steel, 0f).Put(root, new Vector3(0f, 0f, -0.55f), new Vector3(0f, 0f, 45f + i * 90f));
        }

        public override void Tick(float dt, Game game)
        {
            life += dt;
            PlayerShip ship = game.Player;
            if (burning >= 0f)
            {
                burning += dt;
                if (ship.Alive && Vector3.Distance(transform.position, ship.Position) < Reach + 0.25f) game.PlayerHit();
                if (burning > Burn) Remove();
                return;
            }
            z -= speed * dt * Mathf.Clamp01(0.3f + life * 1.4f);
            transform.position = Vector3.Lerp(from + Vector3.back * (from.z - z), Tunnel.Point(angle, z), Tunnel.EaseOut(life / 0.5f));
            model.Rotate(0f, 0f, 160f * dt, Space.Self);
            lamp.localScale = Vector3.one * (Mathf.Repeat(life * Mathf.Lerp(12f, 4f, z / 12f), 1f) < 0.5f ? 1.3f : 0.3f);
            if (ship.Alive && !ship.Shielded && Vector3.Distance(transform.position, ship.Position) < Body + HullHalf) { game.PlayerMeets(transform.position); GoOff(); }
            else if (z <= 0f) GoOff();
        }

        void GoOff()
        {
            if (Dead || burning >= 0f) return;
            burning = 0f;
            model.gameObject.SetActive(false);
            Vfx.I.Fireball(transform.position, 1.1f, Lit);
            AudioHub.I.Play(Sfx.Boom, 0.35f, 1.2f);
        }

        public override bool Thrown => true;
        public override bool Threatens(float a, float within) => z < speed * within && Mathf.Abs(Tunnel.Delta(a, angle)) < (Reach + 1.27f) / Tunnel.RingRadius;

        public override bool ShotHits(float a, float prevZ, float zz, Vector3 p, Vector3 q, int damage, Game game)
        {
            if (burning >= 0f || Tunnel.SegmentDistance(p, q, transform.position) > Body + 0.22f) return false;
            game.AddScore(50, transform.position);
            Vfx.I.Fireball(transform.position, 0.9f, Lit);
            Breakup.I.Wreck(model, transform.position, Vector3.back * 3f, 1f, 0.7f, 0.2f, 4);
            AudioHub.I.Play(Sfx.Boom, 0.35f, 1.5f);
            Remove();
            return true;
        }
    }
}
