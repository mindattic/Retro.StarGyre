using System.Collections;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// The Flankers (RSG-T249): two light interceptors, each with a scythe on a jointed arm either side of the nose. They take station
    /// left and right of you, drop to the ring and run in along it from both sides at once, stopping short of each other. Two arcs on
    /// the ring show what they will cover: sit still in the gap between them, or be right round the other side.
    /// </summary>
    public sealed class Flanker : PairStyle
    {
        const float Far = 1.95f, Gap = 0.44f, Reach = 0.16f;      // radians from the mark: where they start and stop, and half a ship's width

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() => Foes.Add<Flanker>("Flanker", new Foe { Count = 2, Hp = 2, Points = 300, Radius = 0.95f, HoldZ = 11f, Color = new Color(0.4f, 0.65f, 1f) });

        Transform armL, armR, bladeL, bladeR;
        LiveLine arc;
        float open, slash;

        protected override void Build(Transform root)
        {
            FoeArt.Ship(root, "NightAye", 1, Livery.Blue, 2.7f);
            FoeArt.Jet(root, new Vector3(0f, 0f, -1.35f), 0.4f, 1.5f, new Color(0.35f, 0.7f, 1f));
            var arms = new Transform[2];
            for (int s = 0; s < 2; s++)
            {
                bool left = s == 0;
                Transform a = arms[s] = FoeArt.Joint(root, left ? "ArmL" : "ArmR", new Vector3(left ? -0.35f : 0.35f, -0.12f, 0.1f));
                Kitbash.Of("Bridge_TurretNeck").Fit(0.42f).Paint(Livery.Grey, FoeArt.Steel, 0f).Put(a);
                Kitbash.Of("MeteorMantis_Arm").Fit(1.25f).Pivot(0f, 0f, -1f).Mirror(left).Paint(Livery.Blue, Color.white, 0f).Put(a);
                Transform b = FoeArt.Joint(a, left ? "BladeL" : "BladeR", new Vector3(0f, 0f, 1.15f));
                Kitbash.Of(left ? "ProtonLegacy_Wing_Mirrored" : "ProtonLegacy_Wing").Fit(1.7f).Pivot(left ? 1f : -1f, 0f, -0.6f).Paint(Livery.Grey, new Color(0.75f, 0.8f, 0.9f), 0f).Put(b);
                FoeArt.Weld(b);
                FoeArt.Weld(a, b);
            }
            FoeArt.Weld(root, arms);
        }

        protected override void Rig() { armL = Find("ArmL"); armR = Find("ArmR"); bladeL = Find("BladeL"); bladeR = Find("BladeR"); }

        protected override IEnumerator Attack()
        {
            yield return Over(1.5f / Haste, k => { Track(Ship.Angle + Side * 1.55f, 1.1f); open = Mathf.MoveTowards(open, 0.15f, Dt * 1.5f); Throttle = 0.6f; });
            yield return Cue();
            arc = arc ?? Line(new Color(0.35f, 0.7f, 1f), 18);
            arc.Lay(Mark + Side * (Gap - Reach), Mark + Side * (Far + Reach), 0f);
            if (Index == 0 || Mate == null) AudioHub.I.Play(Sfx.Warning, 0.3f, 1.25f);
            Busy = true;
            float a0 = A, a1 = a0 + Tunnel.Delta(a0, Mark + Side * Far), z0 = Z;
            Vector3 Along(float a) => new Vector3(-Mathf.Sin(a), Mathf.Cos(a), 0f) * -Side;
            yield return Over(1.05f / Haste, k =>
            {
                float e = Tunnel.EaseInOut(k);
                A = Mathf.Lerp(a0, a1, e);
                Z = Mathf.Lerp(z0, 0f, e);
                S = 1f + 0.55f * Mathf.Sin(Mathf.Clamp01(k) * Mathf.PI);        // round the outside, never over the ring before it is due
                open = Mathf.Lerp(0.15f, 1f, k);
                Throttle = 0.6f + 1.4f * k;
                Heading = Vector3.Slerp(Vector3.back, Along(A), k * 1.4f);
                arc.Warn(k);
            });
            AudioHub.I.Play(Sfx.Roll, 0.5f, 1.4f);
            yield return Over(0.8f, k =>
            {
                A = Mark + Side * Mathf.Lerp(Far, Gap, Tunnel.EaseInOut(k));
                Heading = Along(A);
                slash = Mathf.Clamp01((k - 0.55f) / 0.3f);
                arc.Lay(Mark + Side * (Gap - Reach), A, 0f);
                arc.Warn(1f);
            });
            arc.Off();
            // Out over the top, away from the gap it stopped short of.
            float a2 = A;
            yield return Over(0.95f, k =>
            {
                float e = Tunnel.EaseInOut(k);
                A = a2 + Side * 1.1f * e;
                Z = z0 * e;
                S = 1f + 0.8f * Mathf.Sin(Mathf.Pow(k, 0.75f) * Mathf.PI);
                slash = Mathf.Max(0f, 1f - k * 3f);
                Heading = Vector3.Slerp(new Vector3(Mathf.Cos(A), Mathf.Sin(A), 0.6f), Vector3.back, k * k);
                Throttle = 2f - k;
            });
            Heading = Vector3.zero;
            S = 1f;
            Busy = false;
        }

        protected override void Pose()
        {
            float twitch = Mathf.Sin(Life * 3.1f + Index) * 4f;
            float arm = Mathf.Lerp(150f, 38f, open) - slash * 30f + twitch, blade = Mathf.Lerp(-120f, 30f, open) - slash * 75f;
            armL.localRotation = Quaternion.Euler(0f, -arm, 0f);
            armR.localRotation = Quaternion.Euler(0f, arm, 0f);
            bladeL.localRotation = Quaternion.Euler(0f, -blade, 0f);
            bladeR.localRotation = Quaternion.Euler(0f, blade, 0f);
        }

        protected override void Ended() => arc = null;
    }
}
