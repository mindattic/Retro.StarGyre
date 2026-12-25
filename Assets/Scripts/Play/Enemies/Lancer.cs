using System.Collections;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// The Lancer (RSG-T249): a fighter carrying a gun longer than itself, folded back along its belly. It swings the gun out, follows
    /// you with a thin line, stops following, and a moment later burns straight down that line. Leave the line to live; under it is
    /// also the only place you can shoot the Lancer from.
    /// </summary>
    public sealed class Lancer : AttackStyle
    {
        const float Aim = 0.95f, Locked = 0.5f, Burn = 0.45f;
        static readonly Color Beam = new Color(1f, 0.16f, 0.1f);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() => Foes.Add<Lancer>("Lancer", new Foe { Hp = 3, Points = 350, Radius = 1.05f, HoldZ = 17f, Near = 9f, Color = new Color(1f, 0.4f, 0.25f) });

        Transform gun, barrel, finL, finR, charge;
        LiveLine line;
        float unfold, kick, heat;

        protected override void Build(Transform root)
        {
            FoeArt.Ship(root, "CosmicShark", 1, Livery.Red, 3.3f);
            FoeArt.Jet(root, new Vector3(-0.35f, 0f, -1.6f), 0.26f, 1.1f, new Color(1f, 0.5f, 0.2f));
            FoeArt.Jet(root, new Vector3(0.35f, 0f, -1.6f), 0.26f, 1.1f, new Color(1f, 0.5f, 0.2f));
            Kitbash.Of("Bridge_TurretRotator").Fit(0.75f).Paint(Livery.Grey, FoeArt.Steel, 0f).Put(root, new Vector3(0f, -0.5f, 0.1f));

            Transform g = FoeArt.Joint(root, "Gun", new Vector3(0f, -0.75f, 0.1f));
            Kitbash.Of("SpaceSphinx_Cannon").Fit(1.1f).Paint(Livery.Red, Color.white, 0f).Put(g, new Vector3(0f, 0f, 0.2f));
            Transform b = FoeArt.Joint(g, "Barrel", new Vector3(0f, 0f, 0.6f));
            Kitbash.Of("CraizanStar_TurretBarrel").Fit(2.5f).Pivot(0f, 0f, -1f).Paint(Livery.Grey, FoeArt.Steel, 0f).Put(b);
            Mesh collar = Foundry.Lathe("lancer collar", 10, new Vector2(-0.09f, 0.16f), new Vector2(-0.09f, 0.27f), new Vector2(0.09f, 0.27f), new Vector2(0.09f, 0.16f));
            for (int i = 0; i < 3; i++) MeshKit.Child(b, "Collar", collar, Skins.Of(Surface.Plate, FoeArt.Gunmetal, 0.6f), new Vector3(0f, 0f, 0.55f + i * 0.55f), Vector3.zero, 1f - i * 0.12f);
            Transform c = FoeArt.Lamp(b, "Charge", new Vector3(0f, 0f, 2.55f), Beam, 0.55f);
            FoeArt.Weld(b, c);
            FoeArt.Weld(g, b);

            var parts = new Transform[2];
            for (int s = 0; s < 2; s++)
            {
                Transform f = parts[s] = FoeArt.Joint(root, s == 0 ? "FinL" : "FinR", new Vector3(s == 0 ? -0.45f : 0.45f, -0.2f, -0.5f));
                Kitbash.Of("StarSparrow_Wing").Fit(1.7f).Pivot(0f, -1f, 0f).Mirror(s == 0).Paint(Livery.Red, Color.white, 0f).Put(f);
                FoeArt.Weld(f);
            }
            FoeArt.Weld(root, g, parts[0], parts[1]);
        }

        protected override void Rig()
        {
            gun = Find("Gun"); barrel = Find("Barrel"); finL = Find("FinL"); finR = Find("FinR"); charge = Find("Charge");
        }

        protected override IEnumerator Attack()
        {
            yield return Over(1.3f / Haste, k => { unfold = 1f - k; Track(Ship.Angle + 0.5f * Mathf.Sin(Life), 0.55f); Throttle = 0.7f; });
            yield return Turn();
            line = line ?? Line(Beam);
            line.Width = 0.42f;
            AudioHub.I.Play(Sfx.Warning, 0.25f, 1.5f);
            yield return Over(Aim / Haste, k =>
            {
                unfold = Tunnel.EaseOut(k * 1.6f);
                Track(Ship.Angle, 1.5f);
                heat = 0.35f * k;
                line.Lay(Muzzle, Beyond(Muzzle, A));
                line.Warn(0.5f * k);
            });
            AudioHub.I.Play(Sfx.Ping, 0.5f, 1.6f);
            yield return Over(Locked, k => { heat = 0.35f + 0.65f * k; line.Lay(Muzzle, Beyond(Muzzle, A)); line.Warn(0.7f + 0.3f * k); });
            AudioHub.I.Play(Sfx.Boom, 0.45f, 1.9f);
            Juice.I.Shake(0.1f);
            kick = 1f;
            line.Fire();
            yield return Over(Burn, k => { heat = 1f - k; line.Width = 0.42f * (1f - 0.5f * k * k); line.Lay(Muzzle, Beyond(Muzzle, A)); });
            line.Off();
            yield return Over(0.7f, k => unfold = 1f - Tunnel.EaseInOut(k));
        }

        // The gun hangs under the hull, so the line starts there and comes to the ring on the ship's own angle.
        Vector3 Muzzle => charge.position;

        protected override void Pose()
        {
            kick = Mathf.MoveTowards(kick, 0f, Dt * 2.2f);
            gun.localRotation = Quaternion.Euler(Mathf.Lerp(168f, -Tilt, unfold), 0f, 0f);
            barrel.localPosition = new Vector3(0f, 0f, 0.6f - 0.55f * kick);
            float spread = Mathf.Lerp(155f, 65f, unfold) + kick * 14f;
            finL.localRotation = Quaternion.Euler(0f, 0f, spread);
            finR.localRotation = Quaternion.Euler(0f, 0f, -spread);
            charge.localScale = Vector3.one * (0.12f + heat * (0.85f + 0.3f * Mathf.Sin(Life * 40f)));
        }

        protected override void Ended() => line = null;
    }
}
