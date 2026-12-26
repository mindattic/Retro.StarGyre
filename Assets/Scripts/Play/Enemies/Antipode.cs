using System.Collections;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// The Antipode (RSG-T312): a gunship that keeps the whole width of the ring between you. However you turn, it turns; you will never fly
    /// round to it. Roll, and you land in line with it, and for a moment it is still looking for you. From across the way it opens a fork
    /// of shots with room in the middle and then one down the middle.
    /// </summary>
    public sealed class Antipode : RoverStyle
    {
        const float Dazed = 1.1f;
        static readonly Color Amber = new Color(1f, 0.72f, 0.3f);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() => Foes.Add<Antipode>("Antipode", new Foe { Hp = 4, Points = 600, Radius = 1.25f, HoldZ = 11f, Near = 8f, Big = true, Color = Amber });

        Transform boomL, boomR, gunL, gunR, eye;
        float dazed, spread, kick;
        int rolls = -1;

        protected override void Build(Transform root)
        {
            FoeArt.Ship(root, "CosmicShark", 6, Livery.Grey, 3.4f);
            for (int s = -1; s <= 1; s += 2) FoeArt.Jet(root, new Vector3(s * 0.4f, 0f, -1.7f), 0.32f, 1.2f, Amber);
            var booms = new Transform[2];
            for (int s = 0; s < 2; s++)
            {
                bool left = s == 0;
                Transform b = booms[s] = FoeArt.Joint(root, left ? "BoomL" : "BoomR", new Vector3(left ? -0.55f : 0.55f, 0.1f, -0.2f));
                Kitbash.Of("Bridge_TurretRotator").Fit(0.6f).Paint(Livery.Grey, FoeArt.Steel, 0f).Put(b);
                Kitbash.Of("MeteorMantis_Arm").Fit(1.7f).Pivot(0f, 0f, -1f).Mirror(left).Paint(Livery.Grey, new Color(0.62f, 0.54f, 0.4f), 0f).Put(b);
                Transform g = FoeArt.Joint(b, left ? "GunL" : "GunR", new Vector3(0f, 0f, 1.6f));
                Kitbash.Of("CraizanStar_TurretBase").Fit(0.7f).Paint(Livery.Grey, FoeArt.Steel, 0f).Put(g);
                Kitbash.Of("CraizanStar_TurretBarrel").Fit(1.7f).Pivot(0f, 0f, -0.8f).Paint(Livery.Grey, FoeArt.Steel, 0f).Put(g);
                FoeArt.Weld(g);
                FoeArt.Weld(b, g);
            }
            Transform e = FoeArt.Lamp(root, "Eye", new Vector3(0f, 0.35f, 0.9f), Amber, 0.4f);
            FoeArt.Weld(root, booms[0], booms[1], e);
        }

        protected override void Rig() { boomL = Find("BoomL"); boomR = Find("BoomR"); gunL = Find("GunL"); gunR = Find("GunR"); eye = Find("Eye"); Agility = 9f; Lean = 22f; }

        void Keep()
        {
            if (rolls < 0) rolls = Ship.RollCount;
            if (Ship.RollCount != rolls) { rolls = Ship.RollCount; dazed = Dazed; }
            dazed -= Dt;
            // Nearly as quick round the ring as you, so only a roll catches it.
            if (dazed <= 0f) Track(Ship.Angle + Mathf.PI, 4.2f);
            Z = Mathf.MoveTowards(Z, E.SlotZ + 1.4f * Mathf.Sin(Life * 1.1f), Dt * 4f);
            Throttle = dazed > 0f ? 0.2f : 1.1f;
        }

        protected override IEnumerator Attack()
        {
            yield return Over(2.2f / Haste, k => Keep());
            yield return Aim();
            AudioHub.I.Play(Sfx.Warning, 0.25f, 0.95f);
            yield return Over(0.75f, k => { Keep(); spread = Tunnel.EaseOut(k); });
            float at = Ship.Angle;
            Pair(at, 0.4f);
            yield return Over(0.4f / Haste, k => Keep());
            Pair(at, 0.75f);
            yield return Over(0.55f / Haste, k => Keep());
            kick = 1f;
            Shoot(eye.position, Ship.Angle, Amber);
            yield return Over(0.6f, k => { Keep(); spread = 1f - k; });
        }

        /// <summary>Its turn to attack, keeping its distance while it waits.</summary>
        IEnumerator Aim()
        {
            IEnumerator turn = Turn();
            while (turn.MoveNext()) { Keep(); yield return null; }
        }

        void Pair(float at, float wide)
        {
            kick = 1f;
            Shoot(gunL.position, at + wide, Amber, 0.85f);
            Shoot(gunR.position, at - wide, Amber, 0.85f);
        }

        protected override void Pose()
        {
            kick = Mathf.MoveTowards(kick, 0f, Dt * 4f);
            float reach = 34f + 30f * spread;
            boomL.localRotation = Quaternion.Euler(0f, -reach, 0f);
            boomR.localRotation = Quaternion.Euler(0f, reach, 0f);
            gunL.localRotation = Quaternion.Euler(0f, reach - 14f * spread, 0f);
            gunR.localRotation = Quaternion.Euler(0f, -reach + 14f * spread, 0f);
            gunL.localPosition = gunR.localPosition = new Vector3(0f, 0f, 1.6f - 0.25f * kick);
            eye.localScale = Vector3.one * (dazed > 0f ? (Mathf.Repeat(Life * 8f, 1f) < 0.5f ? 1f : 0.1f) : 0.4f + 0.7f * spread);
        }
    }
}
