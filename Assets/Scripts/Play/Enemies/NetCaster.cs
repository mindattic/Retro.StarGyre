using System.Collections;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// The Net Caster (RSG-T250): a trapper with a drum of cable and two throwing arms. It flings a weight to either side and a live net
    /// opens between them, coming down the course over a third of the ring. The arc it will cover is marked. Leave it, or roll through the
    /// net as it arrives; once it is past the ring it draws shut on what it caught.
    /// </summary>
    public sealed class NetCaster : LairStyle
    {
        const float Half = 1.05f, Inner = 0.62f, Outer = 1.32f;      // Half: radians to either side; how far in and out it reaches, in ring radii
        const int Strands = 13;
        static readonly Color Wire = new Color(0.45f, 1f, 0.75f);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() => Foes.Add<NetCaster>("NetCaster", new Foe { Hp = 4, Points = 500, Radius = 1.2f, HoldZ = 17f, Near = 10f, Big = true, Color = Wire });

        Transform armL, armR, weightL, weightR, drum;
        LiveLine net, rope;
        RingMark arc;
        float swing, spun, flung, mark, half, depth;
        bool thrown;

        protected override void Build(Transform root)
        {
            FoeArt.Ship(root, "ProtonLegacy", 5, Livery.Grey, 3.3f);
            for (int s = -1; s <= 1; s += 2) FoeArt.Jet(root, new Vector3(s * 0.4f, 0f, -1.6f), 0.3f, 1.1f, Wire);
            Transform d = FoeArt.Joint(root, "Drum", new Vector3(0f, -0.65f, -0.3f));
            Kitbash.Of("Cylinderical_CoreMain").Fill(1f, 1f, 1.9f).Paint(Livery.Grey, new Color(0.38f, 0.5f, 0.44f), 0f).Put(d);
            Kitbash.Of("Cylinderical_CoreWide").Fit(1.3f).Paint(Livery.Grey, FoeArt.Steel, 0f).Put(d, new Vector3(0f, 0f, 0.55f));
            Kitbash.Of("Cylinderical_CoreWide").Fit(1.3f).Paint(Livery.Grey, FoeArt.Steel, 0f).Put(d, new Vector3(0f, 0f, -0.55f));
            FoeArt.Weld(d);
            var keep = new Transform[5];
            keep[4] = d;
            for (int s = 0; s < 2; s++)
            {
                bool left = s == 0;
                Transform a = keep[s] = FoeArt.Joint(root, left ? "ArmL" : "ArmR", new Vector3(left ? -0.6f : 0.6f, -0.1f, 0.2f));
                Kitbash.Of("Bridge_TurretRotator").Fit(0.6f).Paint(Livery.Grey, FoeArt.Steel, 0f).Put(a);
                Kitbash.Of("VoidWhale_Parts_Arm").Deep(2.1f).Pivot(0f, 0f, -1f).Mirror(left).Paint(Livery.Grey, new Color(0.45f, 0.58f, 0.5f), 0f).Put(a);
                Transform w = keep[2 + s] = FoeArt.Joint(root, left ? "WeightL" : "WeightR", Vector3.zero);
                Kitbash.Of("ForceBadger_Sensor").Fit(1.05f).Paint(Livery.Grey, new Color(0.4f, 0.55f, 0.48f), 0f).Put(w);
                for (int i = 0; i < 3; i++) Kitbash.Of("NightAye_Spike").Fit(0.8f).Pivot(0f, 0f, -1f).Paint(Livery.Grey, FoeArt.Steel, 0f).Put(w, default, new Vector3(0f, i * 120f, 0f));
                MeshKit.Child(w, "Light", MeshKit.Octa(0.16f, 0.16f, 0.16f), Look.Glow(Wire, 2.6f), new Vector3(0f, 0.36f, 0f), Vector3.zero);
                FoeArt.Weld(a);
                FoeArt.Weld(w);
            }
            FoeArt.Weld(root, keep);
        }

        protected override void Rig() { armL = Find("ArmL"); armR = Find("ArmR"); weightL = Find("WeightL"); weightR = Find("WeightR"); drum = Find("Drum"); }

        protected override IEnumerator Attack()
        {
            float round = Random.value < 0.5f ? 0.3f : -0.3f;
            yield return Over(2.1f / Haste, k => { A += round * Dt; swing = Mathf.MoveTowards(swing, 0f, Dt * 2f); });
            yield return Turn(1.4f);
            mark = Ship.Angle;
            Ask(ref net, Wire, Strands * 2);
            Ask(ref rope, Wire, Strands);
            Ask(ref arc);
            net.Width = 0.1f; rope.Width = 0.14f;
            net.Crackle = rope.Crackle = 0.1f;
            AudioHub.I.Play(Sfx.Warning, 0.35f, 1.05f);
            yield return Over(0.9f / Haste, k => { swing = -Tunnel.EaseInOut(k); Track(mark, 0.8f); arc.Show(mark - Half, mark + Half, 0.5f * k); });       // arms drawn back
            AudioHub.I.Play(Sfx.Roll, 0.6f, 1.1f);
            thrown = true;
            float from = depth = Z - 1f;
            yield return Over(1.35f / Haste, k =>
            {
                swing = Mathf.Lerp(-1f, 1f, Tunnel.EaseOut(k * 5f));
                half = Half * Tunnel.EaseOut(k * 1.9f);
                depth = Mathf.Lerp(from, 0f, k);
                flung = Mathf.Clamp01(k * 3f);
                arc.Show(mark - Half, mark + Half, 0.5f + 0.5f * k);
                Weave();
                // Dim while it opens, live from there on.
                if (k < 0.3f) { net.Warn(0.6f); rope.Warn(0.6f); } else { net.Fire(); rope.Fire(); }
            });
            Off(arc);
            AudioHub.I.Play(Sfx.Hit, 0.5f, 0.6f);
            yield return Over(0.22f, k => { depth = -1.6f * k; Weave(); });
            yield return Over(0.45f, k => { half = Mathf.Lerp(Half, 0.12f, Tunnel.EaseInOut(k)); depth = -1.6f - 6f * k; net.Warn(0.6f); rope.Warn(0.6f); Weave(); });     // past you: spent
            Off(net); Off(rope);
            thrown = false;
            flung = 0f;
        }

        /// <summary>One wire to and fro across the band, and a rope along the middle of it.</summary>
        void Weave()
        {
            for (int i = 0; i < Strands; i++)
            {
                float a = mark + Mathf.Lerp(-half, half, i / (Strands - 1f)), belly = 1.2f * Mathf.Cos((a - mark) / Half * 1.4f) * Mathf.Clamp01(depth * 0.5f);
                Vector3 way = Tunnel.Point(a, Mathf.Max(0f, depth));
                way.z = 0f;
                bool up = i % 2 == 0;
                net.At[i * 2] = way * (up ? Inner : Outer) + Vector3.forward * depth;
                net.At[i * 2 + 1] = way * (up ? Outer : Inner) + Vector3.forward * depth;
                rope.At[i] = way + Vector3.forward * (depth + belly);      // trailing, and flat by the ring
            }
        }

        protected override void Pose()
        {
            spun += Dt * (30f + (thrown ? 900f : 0f));
            drum.localRotation = Quaternion.Euler(0f, 0f, spun);
            float back = 22f + (swing < 0f ? -swing * 120f : -swing * 8f), lift = swing < 0f ? 14f * swing : 0f;
            armL.localRotation = Quaternion.Euler(lift, -back, 0f);
            armR.localRotation = Quaternion.Euler(lift, back, 0f);
            Swing(weightL, armL, 1f);
            Swing(weightR, armR, -1f);
        }

        /// <summary>In the hand until it is thrown, then at the end of the net.</summary>
        void Swing(Transform weight, Transform arm, float side)
        {
            Vector3 hand = arm.position + arm.forward * 2.2f;
            weight.position = thrown ? Vector3.Lerp(hand, Tunnel.Point(mark + side * half, depth), Tunnel.EaseOut(flung)) : hand;
            weight.Rotate(0f, (thrown ? 420f : 40f) * Dt, 0f, Space.Self);
        }
    }
}
