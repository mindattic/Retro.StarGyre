using System.Collections;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// The Charger (RSG-T249): a hull that is mostly engine, with a ram for a nose and two armoured jaws over it. It backs away into the
    /// distance, opens its jaws, lights its engines and comes straight down one lane. Once it goes it can't turn: be out of the lane.
    /// </summary>
    public sealed class Charger : AttackStyle
    {
        const float Lane = 0.19f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() => Foes.Add<Charger>("Charger", new Foe { Hp = 5, Points = 450, Radius = 1.2f, HoldZ = 19f, Near = 10f, Big = true, Color = new Color(1f, 0.5f, 0.15f) });

        Transform jawL, jawR, prow;
        LiveLine line, lip;
        float open, shudder;

        protected override void Build(Transform root)
        {
            FoeArt.Ship(root, "StriderOx", 3, Livery.Red, 3.2f);
            for (int i = 0; i < 4; i++)
            {
                var at = new Vector3(i % 2 == 0 ? -0.62f : 0.62f, i < 2 ? -0.35f : 0.4f, -1.2f);
                Kitbash.Of("Cylinderical_Thruster").Fit(0.95f).Paint(Livery.Grey, FoeArt.Steel, 0f).Put(root, at);
                FoeArt.Jet(root, at + new Vector3(0f, 0f, -0.45f), 0.55f, 1.7f, new Color(1f, 0.55f, 0.15f));
            }
            Transform p = FoeArt.Joint(root, "Prow", new Vector3(0f, -0.05f, 1.1f));
            Mesh ram = Foundry.Hull("charger ram", new Foundry.Rib(-0.7f, 1.1f, 0.9f, 0.2f), new Foundry.Rib(-0.1f, 1.25f, 0.95f, 0.25f), new Foundry.Rib(0.45f, 0.8f, 0.55f, 0.2f), new Foundry.Rib(1.15f, 0.12f, 0.12f, 0.04f));
            MeshKit.Child(p, "Ram", ram, Skins.Of(Surface.Plate, new Color(0.34f, 0.35f, 0.38f), 0.9f), Vector3.zero, Vector3.zero);
            for (int i = 0; i < 4; i++)
            {
                float a = (i + 0.5f) * 90f;
                Vector3 way = Quaternion.Euler(0f, 0f, a) * Vector3.right;
                Transform k = Kitbash.Of("NightAye_Spike").Fit(1.5f).Pivot(0f, 0f, -1f).Paint(Livery.Grey, new Color(0.7f, 0.7f, 0.75f), 0f).Put(p, way * 0.42f + new Vector3(0f, 0f, -0.1f));
                k.localRotation = Quaternion.LookRotation(Vector3.forward + way * 0.35f);
            }
            FoeArt.Weld(p);
            var jaws = new Transform[2];
            for (int s = 0; s < 2; s++)
            {
                bool left = s == 0;
                Transform j = jaws[s] = FoeArt.Joint(root, left ? "JawL" : "JawR", new Vector3(left ? -0.75f : 0.75f, 0f, 0.35f));
                float way = left ? -1f : 1f;
                Mesh plate = Foundry.Sheet("charger jaw" + s, 5, 4, (u, v) => new Vector3(way * (0.28f * Mathf.Sin(u * Mathf.PI) - 0.62f * u * u), Mathf.Lerp(-0.7f, 0.7f, v) * (1f - 0.55f * u), u * 1.95f), (u, v) => 0.1f);
                MeshKit.Child(j, "Plate", plate, Skins.Of(Surface.Plate, new Color(0.45f, 0.13f, 0.08f), 1f), Vector3.zero, Vector3.zero);
                Kitbash.Of("Bridge_TurretRotator").Fit(0.6f).Paint(Livery.Grey, FoeArt.Steel, 0f).Put(j);
                FoeArt.Weld(j);
            }
            FoeArt.Weld(root, p, jaws[0], jaws[1]);
        }

        protected override void Rig() { jawL = Find("JawL"); jawR = Find("JawR"); prow = Find("Prow"); }

        protected override IEnumerator Attack()
        {
            yield return Over(1.4f / Haste, k => { Track(Ship.Angle, 0.6f); Throttle = 0.6f; });
            yield return Turn(1.2f);
            float z0 = Z;
            Color hot = new Color(1f, 0.45f, 0.1f);
            line = line ?? Line(hot);
            lip = lip ?? Line(hot, 8);
            AudioHub.I.Play(Sfx.Warning, 0.35f, 0.65f);
            yield return Over(0.8f / Haste, k =>        // back off
            {
                Track(Ship.Angle, 1.3f);
                Z = Mathf.Lerp(z0, z0 + 13f, Tunnel.EaseInOut(k));
                open = Tunnel.EaseOut(k);
                Throttle = 0.15f;
                Show(0.45f * k);
            });
            AudioHub.I.Play(Sfx.Roll, 0.6f, 0.6f);
            yield return Over(0.7f, k => { shudder = k; Throttle = 0.4f + 2.2f * k * k; Show(0.7f + 0.3f * k); });      // flare, its lane settled
            shudder = 0f;
            float far = Z;
            Busy = true;
            AudioHub.I.Play(Sfx.Boom, 0.5f, 0.7f);
            yield return Over(0.8f, k =>
            {
                Z = Mathf.LerpUnclamped(far, -10f, k * k * 0.75f + k * 0.25f);
                open = 1f - Mathf.Clamp01(k * 2.2f);
                Throttle = 2.6f;
                if (Z > 1f) Show(1f);
                Juice.I.Shake(0.02f);
            });
            line.Off();
            lip.Off();
            // Behind the camera, out wide, and home round the outside.
            float a = A;
            yield return Over(0.45f, k => { S = Mathf.Lerp(1f, 2.6f, k); Z = -10f - 5f * k; });
            yield return Over(1.5f, k =>
            {
                Z = Mathf.Lerp(-15f, z0, Tunnel.EaseOut(k));
                S = Mathf.Lerp(2.6f, 1f, Tunnel.EaseInOut((k - 0.45f) / 0.55f));
                A = a + 0.7f * k;
                Heading = Vector3.Slerp(Vector3.forward, Vector3.back, (k - 0.7f) / 0.3f);
                Throttle = 1.6f - k;
            });
            Heading = Vector3.zero;
            Busy = false;
        }

        void Show(float k)
        {
            Vector3 nose = prow.position;
            line.Lay(nose, Beyond(Tunnel.Point(A, Z), A));
            line.Warn(k);
            lip.Lay(A - Lane, A + Lane, 0f);
            lip.Warn(k);
        }

        protected override void Pose()
        {
            float bite = open * 62f + shudder * 5f * Mathf.Sin(Life * 55f);
            jawL.localRotation = Quaternion.Euler(0f, -bite, 0f);
            jawR.localRotation = Quaternion.Euler(0f, bite, 0f);
            prow.localPosition = new Vector3(0f, -0.05f, 1.1f - 0.35f * shudder + 0.3f * (1f - open));
        }

        protected override void Ended() => line = lip = null;
    }
}
