using System.Collections;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// The Fuel Barge (RSG-T312): a slow tanker that drifts in among the others with three bottles of fuel on a cradle. Shoot it and the
    /// blast takes everything near it, so wait until it is in good company. Leave it too long and it lights its boosters: a wide stretch
    /// of the ring is striped and it goes in there and blows up on it.
    /// </summary>
    public sealed class FuelBarge : RoverStyle
    {
        const float Blast = 6.5f, Arc = 0.62f;
        static readonly Color Fire = new Color(1f, 0.5f, 0.14f);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() => Foes.Add<FuelBarge>("FuelBarge", new Foe { Hp = 5, Points = 400, Radius = 1.4f, HoldZ = 25f, Near = 14f, Big = true, Color = Fire });

        readonly Transform[] tank = new Transform[3];
        Transform cradle, beacon;
        RingMark mark;
        float drift = 1f, heat, swing;
        bool lit;

        protected override void Build(Transform root)
        {
            FoeArt.Ship(root, "VoidWhale", 5, Livery.Red, 3.2f);
            for (int s = -1; s <= 1; s += 2) FoeArt.Jet(root, new Vector3(s * 0.5f, 0f, -1.6f), 0.5f, 1.5f, Fire);
            Transform c = FoeArt.Joint(root, "Cradle", new Vector3(0f, -0.55f, 0.1f));
            Kitbash.Of("Bridge_Truss").Fill(0.6f, 0.6f, 2.6f).Paint(Livery.Grey, FoeArt.Steel, 0f).Put(c);
            var keep = new Transform[4];
            for (int i = 0; i < 3; i++)
            {
                float a = (i * 120f - 90f) * Mathf.Deg2Rad;
                Transform t = keep[i] = FoeArt.Joint(c, "Tank" + i, new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * 0.75f);
                Kitbash.Of("Storage_Tank").Fill(0.95f, 0.95f, 2.4f).Paint(Livery.Red, new Color(1f, 0.72f, 0.45f), 0.5f).Put(t);
                Mesh hoop = Foundry.Lathe("barge hoop", 14, new Vector2(-0.1f, 0.47f), new Vector2(-0.1f, 0.56f), new Vector2(0.1f, 0.56f), new Vector2(0.1f, 0.47f));
                for (int k = -1; k <= 1; k += 2) MeshKit.Child(t, "Hoop", hoop, Skins.Of(Surface.Hazard, new Color(0.42f, 0.33f, 0.12f), 0.5f), new Vector3(0f, 0f, k * 0.65f), Vector3.zero);
                FoeArt.Weld(t);
            }
            FoeArt.Weld(c, keep[0], keep[1], keep[2]);
            Transform b = FoeArt.Lamp(root, "Beacon", new Vector3(0f, 0.75f, 0.2f), Fire, 0.5f);
            FoeArt.Weld(root, c, b);
        }

        protected override void Rig() { cradle = Find("Cradle"); beacon = Find("Beacon"); for (int i = 0; i < 3; i++) tank[i] = Find("Tank" + i); Agility = 3f; Lean = 10f; }

        protected override IEnumerator Attack()
        {
            // In through the others, slowly, with the way it goes round changing now and then.
            float way = Random.value < 0.5f ? 0.28f : -0.28f, z0 = Z;
            yield return Over(9.5f / Haste, k => { A += way * Mathf.Cos(Life * 0.4f) * Dt; Z = Mathf.Lerp(z0, 11.5f, k); Throttle = 0.5f; drift = 1f - k; });
            yield return Room();
            yield return Turn(1.3f);
            Ask(ref mark);
            RingClaim.Take(2.6f);
            AudioHub.I.Play(Sfx.Warning, 0.45f, 0.55f);
            yield return Over(1.7f, k => { if (k < 0.45f) Track(Ship.Angle, 0.9f); heat = k; Throttle = 0.3f + 1.6f * k * k; mark.Show(A - Arc, A + Arc, k); Z = 11.5f + 1.5f * Tunnel.EaseInOut(k); });
            Busy = true;
            float z1 = Z;
            AudioHub.I.Play(Sfx.Roll, 0.6f, 0.55f);
            yield return Over(0.85f, k => { Z = Mathf.Lerp(z1, 0f, k * k * 0.6f + k * 0.4f); Throttle = 2.6f; mark.Show(A - Arc, A + Arc, 1f); });
            lit = true;
            if (ShipIn(A, Arc)) G.PlayerHit();
            E.Burst();
        }

        /// <summary>Shot down, or gone off by itself, but not when it only leaves.</summary>
        protected override void Ended()
        {
            base.Ended();
            if (!lit && E.Hp > 0) return;
            Vector3 at = E.Pos;
            Vfx.I.Fireball(at, 3.4f, Fire);
            Effects.I.Shock(at, Fire, Blast * 1.4f, 0.4f);
            AudioHub.I.Play(Sfx.BigBoom, 0.5f, 1.2f);
            Juice.I.Shake(0.3f);
            if (lit) return;
            // Hits only mark the dead; the list itself is swept later.
            var all = G.EnemiesView;
            for (int i = 0; i < all.Count; i++)
            {
                Enemy e = all[i];
                if (e != null && !e.Dead && e != E && e.Kind != EnemyKind.Gold && Vector3.Distance(e.Pos, at) < Blast + e.Radius * 0.5f) e.Hit(5, G);
            }
        }

        protected override void Pose()
        {
            swing = Mathf.Lerp(swing, Mathf.Sin(Life * 0.9f) * 6f, 1f - Mathf.Exp(-3f * Dt));
            cradle.localRotation = Quaternion.Euler(0f, 0f, swing + Life * 5f * drift);
            float shake = heat * 0.05f;
            for (int i = 0; i < 3; i++)
            {
                float a = (i * 120f - 90f) * Mathf.Deg2Rad;
                tank[i].localPosition = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * (0.75f + 0.12f * heat) + new Vector3(Mathf.Sin(Life * 47f + i), Mathf.Cos(Life * 53f + i * 2f), 0f) * shake;
            }
            beacon.localScale = Vector3.one * (Mathf.Repeat(Life * Mathf.Lerp(1.2f, 8f, heat), 1f) < 0.4f ? 1.2f : 0.2f);
        }
    }
}
