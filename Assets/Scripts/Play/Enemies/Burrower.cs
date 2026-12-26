using System.Collections;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// The Burrower (RSG-T250): a jawed worm that travels inside the wall. Dust and chips run along the surface towards the ring, a mark
    /// shows where they are going, and it bursts out across the ring there, the whole neck of it. Be somewhere else. Then it pulls back
    /// and rears out of the wall further down, open-mouthed, which is when it can be shot.
    /// </summary>
    public sealed class Burrower : LairStyle, ILurk
    {
        const float Deepest = 15f, Lane = 0.24f, Reach = 3.6f;      // how far out the ground can be; half its mark in radians; how near the middle the head comes

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() => Foes.Add<Burrower>("Burrower", new Foe { Hp = 6, Points = 600, Radius = 1.15f, HoldZ = 14f, Near = 10f, Big = true, Color = new Color(0.9f, 0.5f, 0.3f) });

        readonly Transform[] jaws = new Transform[4];
        Transform throat, body;
        BurrowerNeck neck;
        RingMark mark;
        float gape, dust;
        bool risen;
        Vector3 hole;

        protected override void Build(Transform root)
        {
            Material hide = Skins.Of(Surface.Hide, new Color(0.3f, 0.2f, 0.16f), 1.4f), dark = Skins.Of(Surface.Hide, new Color(0.12f, 0.07f, 0.07f), 0.9f);
            MeshKit.Child(root, "Skull", Foundry.Hull("burrower skull", new Foundry.Rib(-1.3f, 1.25f, 1.2f, 0.4f), new Foundry.Rib(-0.6f, 1.65f, 1.45f, 0.5f), new Foundry.Rib(0.2f, 1.5f, 1.3f, 0.45f), new Foundry.Rib(0.55f, 1.15f, 1.05f, 0.38f)), hide, Vector3.zero, Vector3.zero);
            for (int i = 0; i < 3; i++)
                Kitbash.Of("MeteorMantis_Shell").Fill(1.35f - 0.2f * i, 0.32f, 0.85f).Paint(Livery.Grey, new Color(0.5f, 0.4f, 0.34f), 0f).Put(root, new Vector3(0f, 0.68f - 0.04f * i, -0.75f + i * 0.5f), new Vector3(-8f, 0f, 0f));
            for (int s = -1; s <= 1; s += 2)
                for (int i = 0; i < 2; i++) Kitbash.Of("NightAye_Spike").Fit(1.1f - 0.25f * i).Pivot(0f, 0f, -1f).Paint(Livery.Grey, new Color(0.62f, 0.55f, 0.45f), 0f).Put(root, new Vector3(s * 0.7f, 0.25f - 0.5f * i, -0.3f), new Vector3(0f, s * 150f, 0f));
            Transform t = FoeArt.Joint(root, "Throat", new Vector3(0f, 0f, 0.5f));
            MeshKit.Child(t, "Mouth", Foundry.Lathe("burrower mouth", 12, new Vector2(0.06f, 0.52f), new Vector2(-0.5f, 0.3f), new Vector2(-0.9f, 0.05f)), dark, Vector3.zero, Vector3.zero);
            MeshKit.Child(t, "Fire", MeshKit.Octa(0.2f, 0.2f, 0.12f), Look.Glow(new Color(1f, 0.4f, 0.12f), 2.2f), new Vector3(0f, 0f, -0.5f), Vector3.zero);
            var keep = new Transform[5];
            keep[4] = t;
            for (int i = 0; i < 4; i++)
            {
                Transform j = keep[i] = FoeArt.Joint(root, "Jaw" + i, Round(i) * new Vector3(0f, 0.52f, 0.45f));
                Transform turn = FoeArt.Joint(j, "Turn", Vector3.zero, new Vector3(0f, 0f, 45f + i * 90f));
                Kitbash.Of("CraizanStar_Wing3").Fill(0.42f, 0.75f, 2f).Pivot(0f, 0f, 1f).Paint(Livery.Grey, new Color(0.5f, 0.42f, 0.36f), 0f).Put(turn, default, new Vector3(0f, 180f, 0f));
                for (int k = 0; k < 4; k++) MeshKit.Child(turn, "Tooth", MeshKit.Pyramid(4, 0.08f, 0.32f), Look.Lit(new Color(0.75f, 0.68f, 0.55f)), new Vector3(0f, -0.12f, 0.35f + k * 0.38f), new Vector3(180f, 0f, 0f));
                FoeArt.Weld(j);
            }
            FoeArt.Weld(root, keep);
        }

        static Quaternion Round(int jaw) => Quaternion.Euler(0f, 0f, 45f + jaw * 90f);

        protected override void Rig()
        {
            for (int i = 0; i < 4; i++) jaws[i] = Find("Jaw" + i);
            throat = Find("Throat");
            body = throat.parent;
            Tilt = 0f; Agility = 9f; Lean = 0f;
        }

        protected override IEnumerator Attack()
        {
            if (neck == null || neck.Dead) neck = BurrowerNeck.Create(G, E);
            if (!Fresh()) yield return Sink();
            Busy = true;                 // inside the wall there is nowhere to leave from
            Z = 30f;
            Stand(Deepest + 3f);
            yield return Turn(1.3f);
            Ask(ref mark);
            AudioHub.I.Play(Sfx.Roll, 0.4f, 0.4f);
            float at = Ship.Angle, a0 = A;
            yield return Over(1.55f / Haste, k =>
            {
                // It homes on you for the first part, then the mark stands still.
                if (k < 0.45f) at += Mathf.Clamp(Tunnel.Delta(at, Ship.Angle), -1.6f * Dt, 1.6f * Dt);
                A = a0 + Tunnel.Delta(a0, at) * Tunnel.EaseInOut(k * 1.6f);
                Z = Mathf.Lerp(30f, 0.5f, k);
                float ground = Lair.Wall(A, Z, Deepest);
                Stand(ground + 3f);
                dust -= Dt;
                if (dust <= 0f) { dust = 0.05f; Lair.Stir(Lair.At(A + Random.Range(-0.05f, 0.05f), ground - 0.2f, Z), 0.9f + k, k > 0.5f ? 2 : 1); }
                mark.Show(at - Lane, at + Lane, k);
                Juice.I.Shake(0.01f + 0.03f * k);
            });
            float wall = Lair.Wall(at, 0.5f, Deepest);
            A = at;
            Z = 0.5f;
            hole = Lair.At(at, wall + 1f, 1.5f);
            Lair.Stir(hole, 2.6f, 9);
            AudioHub.I.Play(Sfx.Boom, 0.6f, 0.55f);
            Juice.I.Shake(0.3f);
            Heading = new Vector3(-Mathf.Cos(at), -Mathf.Sin(at), -0.4f);
            risen = true;
            yield return Over(0.2f, k => { gape = 1f; Stand(Mathf.Lerp(wall, Reach, Tunnel.EaseOut(k))); });
            Off(mark);
            yield return Over(0.4f, k => { gape = 1f - Tunnel.EaseOut(k * 3f); Stand(Reach + 0.3f * Mathf.Sin(k * 9f)); });
            yield return Over(0.45f, k => { gape = 0f; Stand(Mathf.Lerp(Reach, wall + 3f, k * k)); });
            risen = false;
            Heading = Vector3.zero;

            // Up again further on, where you can get at it.
            Z = 14f;
            A = Ship.Angle + (Random.value < 0.5f ? 0.7f : -0.7f);
            float rim = Lair.Wall(A, Z + 2f, Deepest);
            hole = Lair.At(A, rim + 1f, Z + 3f);
            Stand(rim + 3f);
            yield return Over(0.45f, k => { if (Random.value < Dt * 25f) Lair.Stir(Lair.At(A, rim - 0.2f, Z + 2f), 1.3f, 2); });
            Lair.Stir(Lair.At(A, rim, Z + 2f), 2.2f, 7);
            AudioHub.I.Play(Sfx.Boom, 0.4f, 0.7f);
            risen = true;
            yield return Over(0.45f, k => Stand(Mathf.Lerp(rim + 2f, Tunnel.ConeRadius(Z), Tunnel.EaseOut(k))));
            Busy = false;
            yield return Over(2.1f, k => { gape = 0.55f + 0.45f * Mathf.Sin(k * 14f); S = 1f + 0.05f * Mathf.Sin(Life * 3f); Track(Ship.Angle, 0.35f); });
            yield return Sink();
        }

        IEnumerator Sink()
        {
            Busy = true;
            float r0 = S * Tunnel.ConeRadius(Z);
            yield return Over(0.6f, k => { gape = 0.2f; Stand(Mathf.Lerp(r0, Deepest + 3f, k * k)); });
            Lair.Stir(Lair.At(A, Lair.Wall(A, Z, Deepest), Z), 1.6f, 4);
            risen = false;
        }

        protected override void Pose()
        {
            float bite = Mathf.Lerp(4f, 58f, gape) + 3f * Mathf.Sin(Life * 17f);
            for (int i = 0; i < 4; i++) jaws[i].localRotation = Quaternion.AngleAxis(-bite, Round(i) * Vector3.right);       // each away from the middle of the mouth
            throat.localScale = Vector3.one * (0.8f + 0.3f * gape);
            if (neck != null && !neck.Dead) neck.Reach(E.State == Enemy.Phase.Hold && risen, hole, E.Pos - body.forward * 0.9f, -body.forward);
        }

        protected override void Ended()
        {
            base.Ended();
            if (neck != null && !neck.Dead) neck.Finish(E.Hp <= 0);
            neck = null;
        }
    }

    /// <summary>The Burrower's body, from the hole in the wall to the back of its head. All of it kills.</summary>
    public sealed class BurrowerNeck : Hazard
    {
        const int Links = 9;
        const float Thick = 0.62f, HalfShip = 1.27f;

        readonly Transform[] links = new Transform[Links];
        Enemy owner;
        bool shown = true;
        float life;

        public static BurrowerNeck Create(Game g, Enemy owner)
        {
            var n = new GameObject("Burrower neck").AddComponent<BurrowerNeck>();
            n.transform.SetParent(g.HazardRoot, false);
            n.owner = owner;
            for (int i = 0; i < Links; i++) n.links[i] = Foes.Copy("burrower link", n.transform, Build);
            n.Show(false);
            g.AddHazard(n);
            return n;
        }

        static void Build(Transform root)
        {
            Material hide = Skins.Of(Surface.Hide, new Color(0.26f, 0.17f, 0.14f), 1.4f);
            MeshKit.Child(root, "Ring", Foundry.Lathe("burrower ring", 12, new Vector2(-0.7f, 0.3f), new Vector2(-0.62f, 0.5f), new Vector2(-0.1f, 0.66f), new Vector2(0.3f, 0.6f), new Vector2(0.5f, 0.42f), new Vector2(0.7f, 0.3f)), hide, Vector3.zero, Vector3.zero);
            for (int i = 0; i < 5; i++)
            {
                Transform side = FoeArt.Joint(root, "Side", Vector3.zero, new Vector3(0f, 0f, i * 72f));
                Kitbash.Of("MeteorMantis_Shell").Fill(0.62f, 0.2f, 0.9f).Paint(Livery.Grey, new Color(0.44f, 0.35f, 0.3f), 0f).Put(side, new Vector3(0f, 0.6f, -0.05f), new Vector3(9f, 0f, 0f));
            }
            FoeArt.Weld(root);
        }

        void Show(bool yes)
        {
            if (yes == shown) return;
            shown = yes;
            foreach (Transform l in links) l.gameObject.SetActive(yes);
        }

        /// <summary>Lie in a curve from the hole to here, its end pointing back this way.</summary>
        public void Reach(bool yes, Vector3 from, Vector3 to, Vector3 back)
        {
            Show(yes);
            if (!yes) return;
            float far = Vector3.Distance(from, to);
            Vector3 b = from - new Vector3(from.x, from.y, 0f).normalized * far * 0.35f, c = to + back * far * 0.35f, was = from;
            for (int i = 0; i < Links; i++)
            {
                float k = (i + 1f) / Links, n = 1f - k;
                Vector3 p = n * n * n * from + 3f * n * n * k * b + 3f * n * k * k * c + k * k * k * to;
                p += Vector3.forward * (0.48f * Mathf.Sin(life * 6f - i * 0.8f) * n * k);
                links[i].position = p;
                if ((p - was).sqrMagnitude > 1e-5f) links[i].rotation = Quaternion.LookRotation(p - was) * Quaternion.Euler(0f, 0f, i * 36f);
                float size = Mathf.Lerp(1.25f, 0.95f, k);
                links[i].localScale = new Vector3(size, size, Mathf.Clamp(far / Links / 1.1f, 0.5f, 1.6f));
                was = p;
            }
        }

        public void Finish(bool killed)
        {
            if (killed && shown) foreach (Transform l in links) Effects.I.Debris(l.position, new Color(0.3f, 0.2f, 0.16f), 3, 0.7f);
            Remove();
        }

        public override void Tick(float dt, Game game)
        {
            life += dt;
            if (owner == null || owner.Dead) { Remove(); return; }
            if (!shown || !game.Player.Alive || game.Player.Shielded) return;
            foreach (Transform l in links)
                if (Vector3.Distance(l.position, game.Player.Position) < Thick + HullHalf * 0.8f) { if (game.PlayerMeets(l.position)) owner.Hit(6, game); return; }
        }

        public override bool Thrown => true;
        public override bool Threatens(float angle, float within)
        {
            if (!shown) return false;
            Vector3 at = Tunnel.Ring(angle);
            foreach (Transform l in links) if (Vector3.Distance(l.position, at) < Thick + HalfShip) return true;
            return false;
        }
        public override bool ShotHits(float angle, float prevZ, float z, Vector3 a, Vector3 b, int damage, Game game) => false;
    }
}
