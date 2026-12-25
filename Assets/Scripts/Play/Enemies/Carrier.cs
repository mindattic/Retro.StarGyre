using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// The Carrier (RSG-T249): a slow capital ship far down the course, with a cradle on a long arm either side. An arm swings out, its
    /// lamp comes on, and a small unmanned Skiff drops off it and comes for you; another follows for as long as the Carrier lasts.
    /// </summary>
    public sealed class Carrier : AttackStyle
    {
        const int Most = 3;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() => Foes.Add<Carrier>("Carrier", new Foe { Hp = 12, Points = 1200, Radius = 2f, HoldZ = 25f, Near = 18f, Big = true, Color = new Color(1f, 0.45f, 0.35f) });

        Transform armL, armR, riderL, riderR, lampL, lampR;
        readonly List<Enemy> skiffs = new List<Enemy>();
        float swingL, swingR, loadL = 1f, loadR = 1f;
        bool left;

        protected override void Build(Transform root)
        {
            FoeArt.Ship(root, "GalacticLeopard", 1, Livery.Red, 7f);
            for (int s = -1; s <= 1; s += 2) FoeArt.Jet(root, new Vector3(s * 0.9f, 0f, -3.4f), 0.7f, 2f, new Color(1f, 0.5f, 0.25f));
            var arms = new Transform[2];
            for (int s = 0; s < 2; s++)
            {
                bool l = s == 0;
                float way = l ? -1f : 1f;
                Transform a = arms[s] = FoeArt.Joint(root, l ? "ArmL" : "ArmR", new Vector3(way * 1.2f, 0f, -0.6f));
                Kitbash.Of("Bridge_TurretNeck").Fit(0.9f).Paint(Livery.Grey, FoeArt.Steel, 0f).Put(a);
                Kitbash.Of("Storage_Arm").Fit(3.2f).Pivot(0f, 0f, -1f).Paint(Livery.Red, Color.white, 0f).Put(a);
                Kitbash.Of("Storage_Clamp").Fit(1.5f).Paint(Livery.Grey, FoeArt.Steel, 0f).Put(a, new Vector3(0f, -0.3f, 2.7f), new Vector3(0f, 0f, 180f));
                Transform r = FoeArt.Joint(a, l ? "RiderL" : "RiderR", new Vector3(0f, -0.8f, 2.9f));
                Skiff.Shape(r);
                Transform lamp = FoeArt.Lamp(a, l ? "LampL" : "LampR", new Vector3(0f, 0.35f, 3.1f), new Color(1f, 0.35f, 0.1f), 0.45f);
                FoeArt.Weld(a, r, lamp);
            }
            FoeArt.Weld(root, arms);
        }

        protected override void Rig()
        {
            armL = Find("ArmL"); armR = Find("ArmR"); riderL = Find("RiderL"); riderR = Find("RiderR"); lampL = Find("LampL"); lampR = Find("LampR");
            Tilt = 12f; Agility = 2.5f; Lean = 5f;
        }

        protected override IEnumerator Attack()
        {
            yield return Over(1.3f / Haste, k => { A += 0.12f * Dt; Throttle = 0.6f; });
            skiffs.RemoveAll(e => e == null || e.Dead);
            if (skiffs.Count >= Most) yield break;
            yield return Turn(0.6f);
            left = !left;
            AudioHub.I.Play(Sfx.Ping, 0.35f, 0.7f);
            yield return Over(0.75f, k => { if (left) swingL = Tunnel.EaseInOut(k); else swingR = Tunnel.EaseInOut(k); });
            Transform rider = left ? riderL : riderR;
            skiffs.Add(Foes.Launch("Skiff", rider.position, E));
            if (left) loadL = 0f; else loadR = 0f;
            AudioHub.I.Play(Sfx.Roll, 0.35f, 1.2f);
            yield return Wait(0.3f);
            yield return Over(0.8f, k => { if (left) swingL = 1f - Tunnel.EaseInOut(k); else swingR = 1f - Tunnel.EaseInOut(k); });
            if (left) loadL = 1f; else loadR = 1f;      // the next one up from inside while the arm is home
        }

        protected override void Pose()
        {
            armL.localRotation = Quaternion.Euler(0f, -8f - 58f * swingL, 0f);
            armR.localRotation = Quaternion.Euler(0f, 8f + 58f * swingR, 0f);
            riderL.localScale = Vector3.one * Mathf.MoveTowards(riderL.localScale.x, loadL, loadL == 0f ? 1f : Dt * 3f);
            riderR.localScale = Vector3.one * Mathf.MoveTowards(riderR.localScale.x, loadR, loadR == 0f ? 1f : Dt * 3f);
            lampL.localScale = Vector3.one * Blink(swingL);
            lampR.localScale = Vector3.one * Blink(swingR);
        }

        float Blink(float swung) => swung > 0.02f && Mathf.Repeat(Life * 6f, 1f) < 0.55f ? 1f : 0.2f;
    }

    /// <summary>What a Carrier launches: it comes out wide, stops short to line itself up, then dives down that line and is gone.</summary>
    public sealed class Skiff : AttackStyle
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() => Foes.Add<Skiff>("Skiff", new Foe { Hp = 1, Points = 100, Radius = 0.7f, HoldZ = 13f, Color = new Color(1f, 0.5f, 0.3f) });

        Transform wingL, wingR;
        LiveLine line;
        float fold = 1f;

        protected override void Build(Transform root) => Shape(root);

        internal static void Shape(Transform root)
        {
            Kitbash.Of("MeteorMantis_Cockpit").Fit(1.5f).Paint(Livery.Red, Color.white, 0f).Put(root);
            Kitbash.Of("MeteorMantis_Engine").Fit(0.9f).Paint(Livery.Grey, FoeArt.Steel, 0f).Put(root, new Vector3(0f, 0.05f, -0.75f));
            Kitbash.Of("MeteorMantis_Weapon").Fit(0.9f).Paint(Livery.Grey, FoeArt.Steel, 0f).Put(root, new Vector3(0f, -0.3f, 0.35f));
            FoeArt.Jet(root, new Vector3(0f, 0.05f, -1.2f), 0.28f, 1f, new Color(1f, 0.5f, 0.2f));
            var wings = new Transform[2];
            for (int s = 0; s < 2; s++)
            {
                Transform w = wings[s] = FoeArt.Joint(root, s == 0 ? "WingL" : "WingR", new Vector3(s == 0 ? -0.2f : 0.2f, 0f, -0.35f));
                Kitbash.Of("MeteorMantis_Wing").Fit(1.15f).Pivot(0f, -1f, 0f).Mirror(s == 0).Paint(Livery.Red, Color.white, 0f).Put(w);
            }
            FoeArt.Weld(root, wings);
        }

        protected override void Rig() { wingL = Find("WingL"); wingR = Find("WingR"); Busy = true; }

        protected override IEnumerator Attack()
        {
            float a0 = A, z0 = Z, s0 = S, wide = UnityEngine.Random.Range(-0.9f, 0.9f);
            yield return Over(1.2f / Haste, k =>
            {
                float e = Tunnel.EaseInOut(k);
                A = a0 + Tunnel.Delta(a0, Ship.Angle + wide) * e;
                Z = Mathf.Lerp(z0, 13f, e);
                S = Mathf.Lerp(s0, 1f, e) + 0.25f * Mathf.Sin(k * Mathf.PI);
                fold = 1f - e;
                Throttle = 1.4f;
            });
            line = Line(new Color(1f, 0.4f, 0.15f));
            yield return Over(0.75f / Haste, k =>
            {
                if (k < 0.5f) Track(Ship.Angle, 1.6f);
                Throttle = 0.3f + 1.6f * k * k;
                line.Lay(E.Pos, Beyond(Tunnel.Point(A, Z), A, 3f));
                line.Warn(k);
            });
            line.Off();
            yield return Over(1.05f / Haste, k => { Z = Mathf.Lerp(13f, -11f, k * k * 0.8f + k * 0.2f); fold = 0.5f * k; Throttle = 2f; });
            E.Despawn();
        }

        protected override void Pose()
        {
            float up = Mathf.Lerp(88f, 25f, fold) + Mathf.Sin(Life * 14f) * 3f;
            wingL.localRotation = Quaternion.Euler(0f, 0f, up);
            wingR.localRotation = Quaternion.Euler(0f, 0f, -up);
        }
    }
}
