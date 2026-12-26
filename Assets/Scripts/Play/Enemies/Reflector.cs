using System.Collections;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// The Reflector (RSG-T312): six polished leaves shut like an iris in front of a small ship. Shut, every shot that lands on it comes back
    /// down the lane it was fired from, so fire and move, or don't fire. It has to open to cool: the leaves fold back along the hull, and
    /// for two seconds the works behind them are bare. It drifts to stay in your sights, and covers whatever is behind it.
    /// </summary>
    public sealed class Reflector : RoverStyle
    {
        const int Leaves = 6;
        const float Half = 0.3f, Out = 1.7f;
        static readonly Color Cool = new Color(0.6f, 0.95f, 1f), Hot = new Color(1f, 0.45f, 0.2f);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() => Foes.Add<Reflector>("Reflector", new Foe { Hp = 6, Points = 650, Radius = 1.05f, HoldZ = 15f, Near = 9f, Big = true, Color = Cool });

        readonly Transform[] leaf = new Transform[Leaves];
        Transform iris, core;
        float open, rang = -9f, sent = -9f, turn;

        protected override void Build(Transform root)
        {
            FoeArt.Ship(root, "NightAye", 3, Livery.Grey, 3f);
            FoeArt.Jet(root, new Vector3(0f, 0f, -1.5f), 0.45f, 1.1f, Cool);
            Transform hub = FoeArt.Joint(root, "Iris", new Vector3(0f, 0f, Out - 0.35f));
            Kitbash.Of("Cylinderical_CoreShort").Fit(1f).Paint(Livery.Grey, FoeArt.Steel, 0f).Put(hub, new Vector3(0f, 0f, -0.35f));
            var keep = new Transform[Leaves + 1];
            Material mirror = Skins.Of(Surface.Plate, new Color(0.42f, 0.47f, 0.52f), 3.4f, 0.12f), back = Skins.Of(Surface.Plate, FoeArt.Gunmetal, 1.4f);
            // Each leaf laps the next, narrow at the hinge and broad at the rim, dished towards the middle.
            Mesh face = Foundry.Sheet("reflector leaf", 4, 4, (u, v) => new Vector3((u - 0.5f) * Mathf.Lerp(0.5f, 1.35f, Mathf.Sin(v * 2.2f)), v * 1.5f, 0.42f * v * v + 0.1f * (u - 0.5f)), (u, v) => 0.05f);
            Mesh spar = Foundry.Rod("reflector spar", 5, 0.07f, 0.03f, new Vector3(0f, 0f, -0.05f), new Vector3(0f, 0.7f, 0.02f), new Vector3(0f, 1.45f, 0.33f));
            for (int i = 0; i < Leaves; i++)
            {
                float a = i * 360f / Leaves;
                Transform l = keep[i] = FoeArt.Joint(hub, "Leaf" + i, Quaternion.Euler(0f, 0f, a) * new Vector3(0f, 0.3f, 0f), new Vector3(0f, 0f, a));
                MeshKit.Child(l, "Face", face, mirror, Vector3.zero, Vector3.zero);
                MeshKit.Child(l, "Spar", spar, back, Vector3.zero, Vector3.zero);
                Kitbash.Of("Storage_Hinge").Fit(0.34f).Paint(Livery.Grey, FoeArt.Steel, 0f).Put(l);
                FoeArt.Weld(l);
            }
            Transform c = keep[Leaves] = FoeArt.Lamp(hub, "Core", new Vector3(0f, 0f, 0.1f), Hot, 0.7f);
            FoeArt.Weld(hub, keep);
            FoeArt.Weld(root, hub);
        }

        protected override void Rig()
        {
            iris = Find("Iris"); core = Find("Core");
            for (int i = 0; i < Leaves; i++) leaf[i] = Find("Leaf" + i);
            Tilt = 0f; Lean = 0f; Agility = 12f;        // the leaves have to stand where they are said to
        }

        protected override IEnumerator Attack()
        {
            yield return Over(3.6f / Haste, k => { Track(Ship.Angle, 0.55f); Z = Mathf.MoveTowards(Z, E.SlotZ + 1.5f * Mathf.Sin(Life), Dt * 3f); });
            yield return Turn();
            AudioHub.I.Play(Sfx.Ping, 0.35f, 0.75f);
            yield return Over(0.45f, k => { open = Tunnel.EaseInOut(k); Track(Ship.Angle, 0.3f); });
            // Three slow ones thrown wide of where you are: the way to it is up the middle.
            float at = Ship.Angle;
            for (int i = 0; i < 2; i++)
            {
                Shoot(core.position, at + 0.55f, Hot, 0.75f);
                Shoot(core.position, at - 0.55f, Hot, 0.75f);
                yield return Wait(0.5f);
            }
            yield return Wait(0.9f / Haste);
            AudioHub.I.Play(Sfx.Hit, 0.35f, 0.7f);
            yield return Over(0.35f, k => open = 1f - Tunnel.EaseInOut(k));
        }

        public override bool Covers(float angle, float prevZ, float z, out float at)
        {
            at = E.Pos.z - Out;
            return open < 0.4f && E.State != Enemy.Phase.Leave && prevZ <= at && z >= at && Mathf.Abs(Tunnel.Delta(Tunnel.AngleOf(E.Pos), angle)) < Half;
        }

        public override void Stopped(float angle)
        {
            Vector3 at = Tunnel.Point(angle, E.Pos.z - Out - 0.3f);
            if (Life - rang > 0.1f)
            {
                rang = Life;
                AudioHub.I.Play(Sfx.Ping, 0.25f, 1.7f);
                Effects.I.Sparks(at, Cool, 3);
            }
            if (Life - sent < 0.38f || !Ship.Alive) return;
            sent = Life;
            G.Shots.FireEnemy(at, angle, 14f, 0.9f);
        }

        protected override void Pose()
        {
            turn += Dt * (16f + 60f * open);
            iris.localRotation = Quaternion.Euler(0f, 0f, turn);
            float shock = Mathf.Max(0f, 1f - (Life - rang) * 8f) * 6f;
            for (int i = 0; i < Leaves; i++) leaf[i].localRotation = Quaternion.Euler(0f, 0f, i * 360f / Leaves) * Quaternion.Euler(-shock - 112f * open, 0f, 0f);
            core.localScale = Vector3.one * (0.1f + open * (0.9f + 0.15f * Mathf.Sin(Life * 22f)));
        }
    }
}
