using System.Collections;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// The Tractor (RSG-T312): a salvage tug with three jaws round a field coil. The jaws open, a stripe on the ring shows where it means
    /// to bring you, and it pulls: the ring slides under you towards a burning line. It is a third as strong as your engines, so turn away
    /// and keep turning, or shoot it: it can't move while it pulls.
    /// </summary>
    public sealed class Tractor : RoverStyle
    {
        const float Hold = 2.4f, Reach = 1.7f, Rate = 1.6f;
        static readonly Color Field = new Color(0.55f, 1f, 0.65f), Burn = new Color(1f, 0.3f, 0.15f);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() => Foes.Add<Tractor>("Tractor", new Foe { Hp = 6, Points = 600, Radius = 1.25f, HoldZ = 17f, Near = 10f, Big = true, Color = Field });

        readonly Transform[] jaw = new Transform[3], tip = new Transform[3];
        Transform coil;
        LiveLine line, left, right;
        RingMark mark;
        float open, pull, spin;

        protected override void Build(Transform root)
        {
            FoeArt.Ship(root, "SpaceSphinx", 4, Livery.Blue, 3.6f);
            for (int s = -1; s <= 1; s += 2) FoeArt.Jet(root, new Vector3(s * 0.55f, 0f, -1.75f), 0.4f, 1.1f, Field);
            Kitbash.Of("Bridge_TurretHexagonal").Fit(1.4f).Paint(Livery.Grey, FoeArt.Steel, 0f).Put(root, new Vector3(0f, 0f, 1.1f));
            Transform c = FoeArt.Joint(root, "Coil", new Vector3(0f, 0f, 1.45f));
            Kitbash.Of("Cylinderical_Fan").Wide(1.1f).Paint(Livery.Grey, new Color(0.45f, 0.7f, 0.5f), 0.8f).Put(c);
            FoeArt.Weld(c);
            var keep = new Transform[4];
            keep[3] = c;
            for (int i = 0; i < 3; i++)
            {
                float a = i * 120f;
                Transform j = keep[i] = FoeArt.Joint(root, "Jaw" + i, Quaternion.Euler(0f, 0f, a) * new Vector3(0f, 0.65f, 0f) + new Vector3(0f, 0f, 1.05f), new Vector3(0f, 0f, a));
                Kitbash.Of("Storage_Hinge").Fit(0.5f).Paint(Livery.Grey, FoeArt.Steel, 0f).Put(j);
                Kitbash.Of("StriderOx_Arm").Fit(1.4f).Pivot(0f, 0f, -1f).Paint(Livery.Grey, new Color(0.5f, 0.56f, 0.42f), 0f).Put(j);
                Transform t = FoeArt.Joint(j, "Tip" + i, new Vector3(0f, 0f, 1.35f));
                Kitbash.Of("Cylinderical_Joint").Fit(0.36f).Paint(Livery.Grey, FoeArt.Gunmetal * 2f, 0f).Put(t);
                Kitbash.Of("NightAye_Spike").Fit(1.2f).Pivot(0f, 0f, -1f).Paint(Livery.Grey, new Color(0.7f, 0.72f, 0.7f), 0f).Put(t);
                FoeArt.Weld(t);
                FoeArt.Weld(j, t);
            }
            FoeArt.Weld(root, keep);
        }

        protected override void Rig()
        {
            coil = Find("Coil");
            for (int i = 0; i < 3; i++) { jaw[i] = Find("Jaw" + i); tip[i] = Find("Tip" + i); }
            Agility = 4f;
        }

        protected override IEnumerator Attack()
        {
            float round = Random.value < 0.5f ? 0.3f : -0.3f;
            yield return Over(2f / Haste, k => { A += round * Dt; Z = Mathf.MoveTowards(Z, E.SlotZ, Dt * 4f); Throttle = 0.8f; });
            yield return Room();
            yield return Turn(1.4f);
            if (!Clear) { yield return Plain(coil, Field); yield break; }
            RingClaim.Take(1f / Haste + Hold);
            Ask(ref line, Burn); Ask(ref left, Field); Ask(ref right, Field); Ask(ref mark);
            line.Width = 0.3f;
            AudioHub.I.Play(Sfx.Warning, 0.3f, 0.75f);
            // Never where you already are: it has to bring you there.
            float to = Ship.Angle + (Random.value < 0.5f ? 0.8f : -0.8f), from = A;
            yield return Over(1f / Haste, k => { A = from + Tunnel.Delta(from, to) * Tunnel.EaseInOut(k); open = Tunnel.EaseOut(k); Show(k); line.Warn(k); });
            AudioHub.I.Play(Sfx.WallPass, 0.6f, 0.5f);
            yield return Over(Hold, k =>
            {
                pull = Mathf.Clamp01(k * 5f) * Mathf.Clamp01((1f - k) * 8f);
                Show(1f);
                line.Fire();
                float off = Tunnel.Delta(Ship.Angle, A);
                if (Ship.Alive && !Ship.Shielded && Ship.Controllable && Mathf.Abs(off) < Reach) Ship.Drift(Mathf.Sign(off) * Rate * pull, Dt);
            });
            Off(line); Off(left); Off(right); Off(mark);
            yield return Over(0.5f, k => { open = 1f - Tunnel.EaseInOut(k); pull = 0f; });
        }

        void Show(float k)
        {
            Vector3 from = coil.position;
            line.Lay(from, Beyond(Tunnel.Point(A, Z), A, 6f));
            mark.Show(A - 0.15f, A + 0.15f, k);
            // The edges of the field close in on the line, over and over.
            float wave = Reach * (1f - 0.75f * Mathf.Repeat(Life * 0.9f, 1f));
            left.Lay(from, Tunnel.Ring(A - wave) * 1.2f); right.Lay(from, Tunnel.Ring(A + wave) * 1.2f);
            left.Warn(0.35f * k); right.Warn(0.35f * k);
        }

        protected override void Pose()
        {
            spin += Dt * (40f + 700f * pull);
            coil.localRotation = Quaternion.Euler(0f, 0f, spin);
            float strain = 3f * pull * Mathf.Sin(Life * 38f);
            for (int i = 0; i < 3; i++)
            {
                jaw[i].localRotation = Quaternion.Euler(0f, 0f, i * 120f) * Quaternion.Euler(8f - 52f * open + strain, 0f, 0f);
                tip[i].localRotation = Quaternion.Euler(28f + 18f * open, 0f, 0f);
            }
        }
    }
}
