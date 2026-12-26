using System.Collections;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// The Revenant (RSG-T312): an interceptor that flies your own flight a second and a half late. It draws a thread down the lane you were
    /// in then, and lights it: the beam goes wherever you went. Keep going and never double back. It is also how to hit it: hold still a
    /// moment before the thread shows and it comes into your sights.
    /// </summary>
    public sealed class Revenant : RoverStyle
    {
        const float Late = 1.5f, Beat = 0.025f;
        const int Kept = 96;
        static readonly Color Pale = new Color(0.6f, 0.75f, 1f);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() => Foes.Add<Revenant>("Revenant", new Foe { Hp = 4, Points = 500, Radius = 1.1f, HoldZ = 13f, Near = 8f, Color = Pale });

        readonly float[] was = new float[Kept];
        int kept;
        Transform yoke, lens, vaneL, vaneR;
        LiveLine beam;
        float charge, trail;

        protected override void Build(Transform root)
        {
            FoeArt.Ship(root, "LightFox", 5, Livery.Blue, 3.3f);
            FoeArt.Jet(root, new Vector3(0f, 0f, -1.65f), 0.4f, 1.3f, Pale);
            // A horseshoe yoke round the nose that rolls as it listens, the emitter in its mouth.
            Transform y = FoeArt.Joint(root, "Yoke", new Vector3(0f, 0f, 0.9f));
            Kitbash.Of("ProtonLegacy_Ring").Wide(2f).Paint(Livery.Grey, new Color(0.5f, 0.55f, 0.68f), 0.6f).Put(y);
            for (int s = -1; s <= 1; s += 2) Kitbash.Of("CosmicShark_Weapon").Fit(1.3f).Pivot(0f, 0f, -1f).Mirror(s < 0).Paint(Livery.Grey, FoeArt.Steel, 0f).Put(y, new Vector3(s * 0.85f, 0f, 0.1f), new Vector3(0f, -s * 12f, 0f));
            FoeArt.Weld(y);
            Transform l = FoeArt.Lamp(root, "Lens", new Vector3(0f, 0f, 1.75f), Pale, 0.6f);
            var vanes = new Transform[2];
            for (int s = 0; s < 2; s++)
            {
                bool left = s == 0;
                Transform v = vanes[s] = FoeArt.Joint(root, left ? "VaneL" : "VaneR", new Vector3(left ? -0.5f : 0.5f, 0.1f, -0.6f));
                Kitbash.Of("Cylinderical_Joint").Fit(0.4f).Paint(Livery.Grey, FoeArt.Steel, 0f).Put(v);
                Kitbash.Of("CraizanStar_Wing3").Fill(0.16f, 0.7f, 2.3f).Pivot(0f, 0f, 1f).Mirror(left).Paint(Livery.Blue, new Color(0.7f, 0.78f, 0.95f), 0f).Put(v);
                FoeArt.Weld(v);
            }
            FoeArt.Weld(root, y, l, vanes[0], vanes[1]);
        }

        protected override void Rig() { yoke = Find("Yoke"); lens = Find("Lens"); vaneL = Find("VaneL"); vaneR = Find("VaneR"); Agility = 10f; Lean = 26f; }

        /// <summary>Where the ship was then.</summary>
        float Then()
        {
            float at = Mathf.Max(0f, (Life - Late) / Beat);
            int i = Mathf.Clamp((int)at, Mathf.Max(0, kept - Kept), Mathf.Max(0, kept - 1)), n = Mathf.Min(i + 1, Mathf.Max(0, kept - 1));
            float a = was[i % Kept];
            return a + Tunnel.Delta(a, was[n % Kept]) * (at - i > 1f ? 1f : at - i);
        }

        protected override IEnumerator Attack()
        {
            yield return Over(2.4f / Haste, k => { Track(Then(), 4.8f); Z = Mathf.MoveTowards(Z, E.SlotZ + 1.2f * Mathf.Sin(Life * 1.4f), Dt * 5f); Throttle = 0.9f; });
            yield return Turn(1.2f);
            Ask(ref beam, Pale);
            beam.Width = 0.24f;
            AudioHub.I.Play(Sfx.Warning, 0.3f, 1.25f);
            yield return Over(1f / Haste, k => { Track(Then(), 4.8f); charge = k; Lay(); beam.Warn(k); });
            AudioHub.I.Play(Sfx.PlayerDie, 0.16f, 1.5f);
            bool lost = false;
            yield return Over(2.5f, k =>
            {
                Track(Then(), 4.8f);
                Lay();
                lost |= !Ship.Alive || Ship.Shielded;
                // After a roll it has to come round the ring: dark until it is back on your track, so it never sweeps across to it.
                if (!lost && Mathf.Abs(Tunnel.Delta(A, Then())) < 0.3f) beam.Fire(); else beam.Warn(0.2f);
                if (lost) Off(beam);
            });
            Off(beam);
            yield return Over(0.5f, k => { charge = 1f - k; Track(Then(), 4.8f); });
        }

        void Lay() => beam.Lay(lens.position, Beyond(Tunnel.Point(A, Z), A, 6f));

        protected override void Pose()
        {
            while (kept * Beat <= Life) was[kept++ % Kept] = Ship.Angle;
            yoke.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(Life * 0.8f) * 50f * (1f - charge));
            lens.localScale = Vector3.one * (0.2f + charge * (0.9f + 0.2f * Mathf.Sin(Life * 40f)));
            // The vanes come after the hull, as it comes after you.
            trail = Mathf.Lerp(trail, Mathf.Clamp(Tunnel.Delta(A, Then()) * 120f, -40f, 40f), 1f - Mathf.Exp(-5f * Dt));
            vaneL.localRotation = Quaternion.Euler(0f, 24f - 14f * charge + trail, 0f);
            vaneR.localRotation = Quaternion.Euler(0f, -24f + 14f * charge + trail, 0f);
        }
    }
}
