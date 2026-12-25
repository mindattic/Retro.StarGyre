using System.Collections;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// The Mortar (RSG-T250): a siege gun braced across the way on four long legs, feet in the walls. Its two barrels tip back and lob
    /// three shells high over the middle of the ring; each one's landing place is marked for as long as it is in the air. Be between the
    /// marks when they come down. Destroy the gun and its shells burst short.
    /// </summary>
    public sealed class Mortar : LairStyle, ILurk
    {
        const float Upper = 3.4f, Lower = 4.8f, Apart = 1.05f;       // Apart: radians between marks

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() => Foes.Add<Mortar>("Mortar", new Foe { Hp = 7, Points = 600, Radius = 1.4f, HoldZ = 21f, Near = 14f, Big = true, Color = new Color(1f, 0.7f, 0.3f) });

        Transform cradle, tubeL, tubeR, lamp;
        Legs legs;
        float raise, kickL, kickR, settle, gait;

        protected override void Build(Transform root)
        {
            Kitbash.Of("GalacticLeopard_Main_Hold").Fill(3.2f, 1.2f, 2.2f).Paint(Livery.Grey, new Color(0.6f, 0.52f, 0.4f), 0f).Put(root);
            Kitbash.Of("GalacticLeopard_Parts_Cockpit").Fit(1.3f).Paint(Livery.Red, Color.white, 0f).Put(root, new Vector3(0f, -0.25f, 1.15f));
            Kitbash.Of("Bridge_TurretHexagonal").Fit(1.9f).Paint(Livery.Grey, FoeArt.Steel, 0f).Put(root, new Vector3(0f, 0.6f, 0f));
            Transform l = FoeArt.Lamp(root, "Lamp", new Vector3(0f, 0.25f, 1.6f), new Color(1f, 0.45f, 0.1f), 0.35f);

            Transform c = FoeArt.Joint(root, "Cradle", new Vector3(0f, 0.8f, -0.2f));
            Kitbash.Of("CraizanStar_TurretBase").Fill(2f, 1.2f, 1.2f).Paint(Livery.Grey, FoeArt.Steel, 0f).Put(c);
            var tubes = new Transform[2];
            for (int s = 0; s < 2; s++)
            {
                Transform t = tubes[s] = FoeArt.Joint(c, s == 0 ? "TubeL" : "TubeR", new Vector3(s == 0 ? -0.48f : 0.48f, 0.35f, 0f));
                MeshKit.Child(t, "Tube", Foundry.Lathe("mortar tube", 14, new Vector2(-0.7f, 0.05f), new Vector2(-0.7f, 0.42f), new Vector2(-0.2f, 0.46f), new Vector2(-0.1f, 0.36f), new Vector2(1.35f, 0.33f), new Vector2(1.4f, 0.42f), new Vector2(1.7f, 0.42f), new Vector2(1.7f, 0.27f), new Vector2(0.2f, 0.25f)),
                    Skins.Of(Surface.Plate, new Color(0.2f, 0.2f, 0.21f), 1.6f), Vector3.zero, Vector3.zero);
                Kitbash.Of("SpaceExcalibur_Something").Fill(0.3f, 0.28f, 1.3f).Paint(Livery.Red, Color.white, 0f).Put(t, new Vector3(0f, 0.48f, 0.2f));
                FoeArt.Weld(t);
            }
            FoeArt.Weld(c, tubes);
            var keep = new System.Collections.Generic.List<Transform>(Legs.Build(root, Upper, Lower, 1.3f, 0.7f, -0.7f)) { c, l };
            FoeArt.Weld(root, keep.ToArray());
        }

        protected override void Rig()
        {
            cradle = Find("Cradle"); tubeL = Find("TubeL"); tubeR = Find("TubeR"); lamp = Find("Lamp");
            legs = new Legs(Find, 4, Upper, Lower, 0.62f, 1.4f);
            Tilt = 8f; Agility = 4f; Lean = 5f;
        }

        protected override IEnumerator Attack()
        {
            if (Fresh())
            {
                float z = Z;
                yield return Over(2.2f, k => Z = Mathf.Lerp(72f, z, Tunnel.EaseOut(k)));
            }
            float round = Random.value < 0.5f ? 0.28f : -0.28f;
            yield return Over(1.8f / Haste, k => { A += round * Dt; settle = Mathf.MoveTowards(settle, 0f, Dt * 1.5f); });
            yield return Turn();
            AudioHub.I.Play(Sfx.Warning, 0.3f, 0.6f);
            yield return Over(0.7f, k => { settle = k; raise = Tunnel.EaseInOut(k); });
            float mark = Ship.Angle, way = Random.value < 0.5f ? 1f : -1f;
            for (int i = 0; i < 3; i++)
            {
                // On you, then to one side, then to the other.
                Transform t = i % 2 == 0 ? tubeL : tubeR;
                Vector3 muzzle = t.position + t.forward * 1.8f;
                MortarShell.Lob(G, E, muzzle, mark + (i == 0 ? 0f : i == 1 ? way * Apart : -way * Apart), 1.75f / Haste);
                if (i % 2 == 0) kickL = 1f; else kickR = 1f;
                Effects.I.Muzzle(muzzle, new Color(1f, 0.6f, 0.25f), 2f);
                AudioHub.I.Play(Sfx.Boom, 0.4f, 0.8f);
                Juice.I.Shake(0.06f);
                yield return Wait(0.38f);
            }
            yield return Wait(0.9f);
            yield return Over(0.7f, k => raise = 1f - Tunnel.EaseInOut(k));
        }

        protected override void Pose()
        {
            kickL = Mathf.MoveTowards(kickL, 0f, Dt * 2f);
            kickR = Mathf.MoveTowards(kickR, 0f, Dt * 2f);
            gait += Dt * Mathf.Lerp(1.5f, 0.55f, settle);
            legs.Pose(Tunnel.AngleOf(E.Pos), E.Pos.z, gait);
            cradle.localRotation = Quaternion.Euler(Mathf.Lerp(-8f, -52f, raise), 0f, 0f);
            tubeL.localPosition = new Vector3(-0.48f, 0.35f, -0.7f * kickL);
            tubeR.localPosition = new Vector3(0.48f, 0.35f, -0.7f * kickR);
            lamp.localScale = Vector3.one * (raise > 0.05f && Mathf.Repeat(Life * 5f, 1f) < 0.5f ? 1.3f : 0.3f);
        }
    }

    /// <summary>A mortar shell: over the middle and down on its mark, where it goes off.</summary>
    public sealed class MortarShell : Hazard
    {
        const float Blast = 1.9f, HalfShip = 0.75f;        // Blast: metres from the mark that kill
        static readonly Color Fire = new Color(1f, 0.55f, 0.18f);

        Enemy owner;
        RingMark mark;
        Transform model;
        Vector3 from, over, to, was;
        float angle, life, flight, wake;

        internal static void Lob(Game g, Enemy owner, Vector3 from, float angle, float flight)
        {
            var s = new GameObject("Mortar shell").AddComponent<MortarShell>();
            s.transform.SetParent(g.HazardRoot, false);
            s.transform.position = s.from = s.was = from;
            s.owner = owner;
            s.angle = angle;
            s.flight = flight;
            s.to = Tunnel.Ring(angle);
            // High over the far side of the middle from where it lands.
            s.over = new Vector3(0f, 0f, from.z * 0.55f) - s.to * 0.55f - new Vector3(from.x, from.y, 0f) * 0.35f;
            s.model = Foes.Copy("mortar shell", s.transform, Build);
            s.mark = RingMark.Create(g, owner);
            g.AddHazard(s);
        }

        static void Build(Transform root)
        {
            Kitbash.Of("NightAye_Missile").Fill(0.62f, 0.62f, 1.5f).Paint(Livery.Red, Color.white, 0f).Put(root);
            for (int i = 0; i < 4; i++)
                Kitbash.Of("NightAye_WingTip").Fit(0.6f).Pivot(0f, -1f, 0f).Paint(Livery.Grey, FoeArt.Steel, 0f).Put(root, Quaternion.Euler(0f, 0f, i * 90f) * new Vector3(0f, 0.2f, -0.55f), new Vector3(0f, 0f, i * 90f));
            FoeArt.Weld(root);
            Lair.Bolt(root, new Vector3(0f, 0f, -0.75f), 0.75f);
        }

        public override void Tick(float dt, Game game)
        {
            if (owner == null || owner.Dead) { Burst(0.7f); return; }
            life += dt;
            float k = Mathf.Clamp01(life / flight), n = 1f - k, half = Blast / Tunnel.RingRadius;
            Vector3 at = n * n * from + 2f * n * k * over + k * k * to;
            transform.position = at;
            if ((at - was).sqrMagnitude > 1e-6f) model.rotation = Quaternion.LookRotation(at - was) * Quaternion.Euler(0f, 0f, life * 300f);
            was = at;
            wake -= dt;
            if (wake <= 0f) { wake = 0.04f; Vfx.I.Wake(at, Fire * 0.6f, 0.7f); }
            if (mark != null && !mark.Dead) mark.Show(angle - half, angle + half, k);
            if (k < 1f) return;
            Burst(1.9f);
            if (game.Player.Alive && Vector3.Distance(game.Player.Position, to) < Blast) game.PlayerHit();
        }

        void Burst(float size)
        {
            if (Dead) return;
            Vfx.I.Fireball(transform.position, size, Fire);
            Effects.I.Shock(transform.position, Fire, size * 1.3f);
            AudioHub.I.Play(Sfx.Boom, 0.5f, size > 1f ? 0.75f : 1.5f);
            if (size > 1f) Juice.I.Shake(0.12f);
            if (mark != null && !mark.Dead) mark.Remove();
            Remove();
        }

        public override bool Thrown => true;
        public override bool Threatens(float a, float within) => flight - life < within && Vector3.Distance(Tunnel.Ring(a), to) < Blast + HalfShip;
        public override bool ShotHits(float a, float prevZ, float z, Vector3 p, Vector3 q, int damage, Game game)
        {
            if (Tunnel.SegmentDistance(p, q, transform.position) > 0.7f) return false;
            game.AddScore(75, transform.position);
            Burst(0.8f);
            return true;
        }
    }
}
