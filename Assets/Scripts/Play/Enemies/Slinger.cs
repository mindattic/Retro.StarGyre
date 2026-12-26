using System.Collections;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// The Slinger (RSG-T312): a one-armed ship that throws a cutting disc. The arm winds back, the stretch the disc will run is striped, and it
    /// goes: down to one end of the stretch, along the ring to the other, and back to the hand. It starts beside you and comes your way, so
    /// slip back past where it lands, or keep ahead of it to the end. While the disc is out the ship has nothing.
    /// </summary>
    public sealed class Slinger : RoverStyle
    {
        const float Run = 1.55f;       // radians it cuts
        static readonly Color Edge = new Color(1f, 0.55f, 0.25f);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() => Foes.Add<Slinger>("Slinger", new Foe { Hp = 4, Points = 500, Radius = 1.15f, HoldZ = 13f, Near = 8f, Color = Edge });

        Transform shoulder, elbow, held;
        RingMark mark;
        SawDisc disc;
        float wind, throwing, spin;

        protected override void Build(Transform root)
        {
            FoeArt.Ship(root, "AstroEagle", 5, Livery.Grey, 3.2f);
            FoeArt.Jet(root, new Vector3(0f, 0f, -1.6f), 0.45f, 1.3f, Edge);
            Transform s = FoeArt.Joint(root, "Shoulder", new Vector3(0.7f, 0.15f, 0.1f));
            Kitbash.Of("Bridge_TurretRotator").Fit(0.75f).Paint(Livery.Grey, FoeArt.Steel, 0f).Put(s);
            Kitbash.Of("ProtonLegacy_Arm").Fit(1.5f).Pivot(0f, 0f, -1f).Paint(Livery.Grey, new Color(0.62f, 0.5f, 0.42f), 0f).Put(s);
            Transform e = FoeArt.Joint(s, "Elbow", new Vector3(0f, 0f, 1.4f));
            Kitbash.Of("Cylinderical_Joint").Fit(0.5f).Paint(Livery.Grey, FoeArt.Steel, 0f).Put(e);
            Kitbash.Of("Bridge_TurretsArm").Fit(1.3f).Pivot(0f, 0f, -1f).Paint(Livery.Grey, FoeArt.Steel, 0f).Put(e);
            Transform h = FoeArt.Joint(e, "Held", new Vector3(0f, 0f, 1.6f));
            SawDisc.Shape(h);
            FoeArt.Weld(h);
            FoeArt.Weld(e, h);
            FoeArt.Weld(s, e);
            // The weight that balances the arm.
            Kitbash.Of("Storage_Tank").Fit(1.5f).Paint(Livery.Grey, new Color(0.45f, 0.4f, 0.36f), 0f).Put(root, new Vector3(-0.85f, 0.05f, -0.1f));
            FoeArt.Weld(root, s);
        }

        protected override void Rig() { shoulder = Find("Shoulder"); elbow = Find("Elbow"); held = Find("Held"); Agility = 6f; }

        protected override IEnumerator Attack()
        {
            yield return Over(1.9f / Haste, k => { Track(Ship.Angle + 0.5f * Mathf.Sin(Life), 0.7f); Z = Mathf.MoveTowards(Z, E.SlotZ + 1.2f * Mathf.Sin(Life * 1.3f), Dt * 4f); });
            yield return Room();
            yield return Turn(1.2f);
            if (!Clear) { yield return Plain(elbow, Edge); yield break; }
            RingClaim.Take(3.2f);
            float way = Random.value < 0.5f ? 1f : -1f, from = Ship.Angle - way * 0.42f, to = from + way * Run;
            Ask(ref mark);
            AudioHub.I.Play(Sfx.Warning, 0.3f, 1.05f);
            yield return Over(1f / Haste, k => { wind = Tunnel.EaseOut(k); mark.Show(from - way * 0.1f, to + way * 0.1f, k); });
            if (disc == null || disc.Dead) disc = SawDisc.Create(G, E);
            throwing = 1f;
            wind = 0f;
            held.gameObject.SetActive(false);
            AudioHub.I.Play(Sfx.Roll, 0.5f, 1.5f);
            disc.Send(held.position, from, to);
            while (disc != null && !disc.Dead && !disc.Home(held.position))
            {
                if (disc.Left(out float a)) mark.Show(a - way * 0.12f, to + way * 0.1f, 1f); else Off(mark);
                Track(to, 0.5f);
                yield return null;
            }
            Off(mark);
            held.gameObject.SetActive(true);
            throwing = 0.5f;
            AudioHub.I.Play(Sfx.Hit, 0.4f, 1.2f);
            yield return Wait(0.5f);
        }

        protected override void Pose()
        {
            spin += Dt * (300f + 900f * wind);
            throwing = Mathf.MoveTowards(throwing, 0f, Dt * 1.8f);
            float lash = Mathf.Sin(throwing * Mathf.PI) * 70f;
            shoulder.localRotation = Quaternion.Euler(0f, 40f + 95f * wind - lash, 0f);
            elbow.localRotation = Quaternion.Euler(0f, -70f + 105f * wind + lash * 0.8f, 0f);
            held.localRotation = Quaternion.Euler(0f, spin, 0f);
        }

        protected override void Ended() { if (disc != null && !disc.Dead) disc.Loose(); base.Ended(); }
    }

    /// <summary>The Slinger's disc.</summary>
    public sealed class SawDisc : Hazard
    {
        const float Out = 0.55f, Cut = 1.25f, Back = 0.8f;

        Transform model;
        Vector3 hand, was;
        float a0, a1, t;
        bool out_, loose;

        internal static SawDisc Create(Game g, Enemy owner)
        {
            var d = new GameObject("Saw disc").AddComponent<SawDisc>();
            d.transform.SetParent(g.HazardRoot, false);
            d.model = Foes.Copy("saw disc", d.transform, r => { Shape(r); FoeArt.Weld(r); });
            d.model.gameObject.SetActive(false);
            g.AddHazard(d);
            return d;
        }

        /// <summary>A toothed plate with a boss either side, flat across y.</summary>
        internal static void Shape(Transform on)
        {
            Mesh plate = Foundry.Lathe("saw plate", 24, new Vector2(-0.12f, 0f), new Vector2(-0.12f, 0.28f), new Vector2(-0.05f, 0.34f), new Vector2(-0.035f, 0.78f), new Vector2(0.035f, 0.78f), new Vector2(0.05f, 0.34f), new Vector2(0.12f, 0.28f), new Vector2(0.12f, 0f));
            MeshKit.Child(on, "Plate", plate, Skins.Of(Surface.Plate, new Color(0.4f, 0.4f, 0.43f), 0.8f), Vector3.zero, new Vector3(-90f, 0f, 0f));
            Mesh tooth = MeshKit.Extrude("saw tooth", new[] { new Vector2(-0.13f, 0f), new Vector2(0.13f, 0f), new Vector2(0.2f, 0.24f) }, 0.05f);
            Material steel = Skins.Of(Surface.Plate, new Color(0.6f, 0.58f, 0.55f), 0.4f);
            for (int i = 0; i < 12; i++)
            {
                Quaternion q = Quaternion.Euler(0f, i * 30f, 0f);
                Transform s = MeshKit.Child(on, "Tooth", tooth, steel, q * new Vector3(0f, 0f, 0.74f), Vector3.zero).transform;
                s.localRotation = q * Quaternion.Euler(90f, 0f, 0f);
            }
        }

        internal void Send(Vector3 from, float a0, float a1)
        {
            hand = was = from; this.a0 = a0; this.a1 = a1;
            t = 0f; out_ = true;
            model.gameObject.SetActive(true);
        }

        /// <summary>Where on its stretch it is now, while it has any of it still to run.</summary>
        internal bool Left(out float a) { float k = Mathf.Clamp01((t - Out) / Cut); a = Mathf.Lerp(a0, a1, k); return out_ && k < 1f; }

        internal bool Home(Vector3 hand)
        {
            this.hand = hand;
            if (t < Out + Cut + Back) return false;
            out_ = false;
            model.gameObject.SetActive(false);
            return true;
        }

        /// <summary>Its ship is gone: it runs on off the course.</summary>
        internal void Loose() { if (out_) loose = true; else Remove(); }

        public override void Tick(float dt, Game game)
        {
            if (!out_) return;
            t += dt;
            Vector3 p;
            if (t < Out) { float k = t / Out; p = Vector3.Lerp(hand, Tunnel.Ring(a0), k * k * 0.4f + k * 0.6f); }
            else if (t < Out + Cut)
            {
                p = Tunnel.Ring(Mathf.Lerp(a0, a1, (t - Out) / Cut));
                if (Random.value < 0.4f) Effects.I.Sparks(p * 1.06f, new Color(1f, 0.6f, 0.3f), 1);
            }
            else if (loose) { p = transform.position + new Vector3(was.x, was.y, 0f).normalized * (26f * dt); if (t > Out + Cut + 1.6f) { Remove(); return; } }
            else p = Vector3.Lerp(Tunnel.Ring(a1), hand, Tunnel.EaseInOut((t - Out - Cut) / Back));
            was = p;
            // Flat to the ring's edge as it runs, so that you see the face of it.
            transform.position = p;
            transform.rotation = Tunnel.FaceCentre(Tunnel.AngleOf(p)) * Quaternion.Euler(62f, 0f, 0f);
            model.localRotation = Quaternion.Euler(0f, t * 1100f, 0f);
            PlayerShip ship = game.Player;
            if (ship.Alive && !ship.Shielded && Vector3.Distance(p, ship.Position) < 1.25f && !ship.Ramming) game.PlayerCrash();
        }

        public override bool Thrown => true;
        public override bool Threatens(float a, float within)
        {
            if (!out_ || t >= Out + Cut) return false;
            float k = Mathf.Clamp01((t - Out) / Cut), from = Mathf.Lerp(a0, a1, k), mid = (from + a1) * 0.5f;
            return Mathf.Abs(Tunnel.Delta(mid, a)) < Mathf.Abs(a1 - from) * 0.5f + 0.2f;
        }
        public override bool ShotHits(float a, float prevZ, float z, Vector3 p, Vector3 q, int damage, Game game) => false;
    }
}
