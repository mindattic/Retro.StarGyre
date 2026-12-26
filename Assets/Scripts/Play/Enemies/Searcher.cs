using System.Collections;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// The Searcher (RSG-T312): a watch ship with a great lamp on a gimbal. It lays a patch of stripes on the ring and walks it round, one way
    /// and then the other. The light itself does nothing, and crossing it is fine; stay in it for the better part of a second and it has
    /// you, and five quick shots come where you were seen. In the dark it never fires at all.
    /// </summary>
    public sealed class Searcher : RoverStyle
    {
        const float Half = 0.36f, Enough = 0.7f, Walk = 1.15f;
        static readonly Color Light = new Color(1f, 0.95f, 0.75f), Alarm = new Color(1f, 0.25f, 0.18f);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() => Foes.Add<Searcher>("Searcher", new Foe { Hp = 5, Points = 600, Radius = 1.2f, HoldZ = 19f, Near = 11f, Big = true, Color = Light });

        Transform yoke, lamp, glow, gunL, gunR;
        RingMark pool;
        LiveLine left, right;
        float at, seen, shut = 1f, kick;

        protected override void Build(Transform root)
        {
            FoeArt.Ship(root, "MeteorMantis", 4, Livery.Blue, 3.3f);
            for (int s = -1; s <= 1; s += 2) FoeArt.Jet(root, new Vector3(s * 0.45f, 0f, -1.65f), 0.32f, 1f, new Color(0.6f, 0.8f, 1f));
            Transform y = FoeArt.Joint(root, "Yoke", new Vector3(0f, -0.75f, 0.35f));
            Kitbash.Of("CraizanStar_TurretBase").Fit(1.3f).Paint(Livery.Grey, FoeArt.Steel, 0f).Put(y);
            Transform l = FoeArt.Joint(y, "Lamp", new Vector3(0f, -0.2f, 0.15f));
            Mesh hood = Foundry.Lathe("searcher hood", 16, new Vector2(-0.65f, 0f), new Vector2(-0.65f, 0.3f), new Vector2(-0.45f, 0.5f), new Vector2(0.1f, 0.62f), new Vector2(0.75f, 0.74f), new Vector2(0.75f, 0.66f), new Vector2(0.1f, 0.5f), new Vector2(-0.1f, 0.12f));
            MeshKit.Child(l, "Hood", hood, Skins.Of(Surface.Plate, new Color(0.24f, 0.26f, 0.32f), 0.9f), Vector3.zero, Vector3.zero);
            for (int i = 0; i < 6; i++)
            {
                float a = i * 60f * Mathf.Deg2Rad;
                Kitbash.Of("HyperFalcon_Vents").Fit(0.5f).Paint(Livery.Grey, FoeArt.Steel, 0f).Put(l, new Vector3(Mathf.Cos(a), Mathf.Sin(a), -0.8f) * 0.5f, new Vector3(0f, 0f, i * 60f - 90f));
            }
            Transform g = FoeArt.Lamp(l, "Glow", new Vector3(0f, 0f, 0.35f), Light, 0.8f);
            FoeArt.Weld(l, g);
            FoeArt.Weld(y, l);
            var guns = new Transform[2];
            for (int s = 0; s < 2; s++)
            {
                bool one = s == 0;
                Transform w = guns[s] = FoeArt.Joint(root, one ? "GunL" : "GunR", new Vector3(one ? -1f : 1f, 0.05f, 0.3f));
                Kitbash.Of("Bridge_TurretGattling").Fit(1.5f).Pivot(0f, 0f, -0.6f).Paint(Livery.Grey, FoeArt.Steel, 0f).Put(w);
                FoeArt.Weld(w);
            }
            FoeArt.Weld(root, y, guns[0], guns[1]);
        }

        protected override void Rig() { yoke = Find("Yoke"); lamp = Find("Lamp"); glow = Find("Glow"); gunL = Find("GunL"); gunR = Find("GunR"); Agility = 3.5f; }

        protected override IEnumerator Attack()
        {
            yield return Over(1.2f / Haste, k => { A += 0.2f * Dt; shut = 1f; });
            while (!Ship.Alive || Ship.Shielded) yield return null;
            Ask(ref pool); Ask(ref left, Light); Ask(ref right, Light);
            // Never comes on where you are.
            float way = Random.value < 0.5f ? 1f : -1f, turnIn = 4.5f;
            at = Ship.Angle + way * 1.6f;
            seen = 0f;
            AudioHub.I.Play(Sfx.Select, 0.3f, 0.5f);
            for (float t = 0f; t < 11f && seen < Enough; t += Dt)
            {
                shut = Mathf.MoveTowards(shut, 0f, Dt * 3f);
                if ((turnIn -= Dt) < 0f) { turnIn = Random.Range(2.5f, 5f); way = -way; }
                at += way * Walk * Haste * Dt;
                A += Mathf.Clamp(Tunnel.Delta(A, at), -0.35f, 0.35f) * Dt;
                bool on = shut < 0.4f && ShipIn(at, Half);
                seen = Mathf.Max(0f, seen + (on ? Dt : -Dt * 1.5f));
                if (!Ship.Alive || Ship.Shielded) seen = 0f;
                Draw(0.25f + 0.75f * seen / Enough);
                yield return null;
            }
            if (seen >= Enough)
            {
                float where = Ship.Angle;
                AudioHub.I.Play(Sfx.Warning, 0.4f, 1.5f);
                yield return Over(0.45f, k => { at += Mathf.Clamp(Tunnel.Delta(at, where), -4f * Dt, 4f * Dt); Draw(1f); });
                for (int i = 0; i < 5; i++)
                {
                    kick = 1f;
                    // Where you were seen and a step to each side of it.
                    Shoot((i % 2 == 0 ? gunL : gunR).position, where + (i % 3 - 1) * 0.16f, Alarm);
                    Draw(1f);
                    yield return Wait(0.14f);
                }
            }
            Off(pool); Off(left); Off(right);
            seen = 0f;
            yield return Over(1.3f / Haste, k => shut = Mathf.Max(shut, k));
        }

        void Draw(float k)
        {
            pool.Show(at - Half, at + Half, k);
            Vector3 from = glow.position;
            left.Lay(from, Tunnel.Ring(at - Half)); right.Lay(from, Tunnel.Ring(at + Half));
            left.Warn(0.3f + 0.3f * k); right.Warn(0.3f + 0.3f * k);
        }

        protected override void Pose()
        {
            kick = Mathf.MoveTowards(kick, 0f, Dt * 7f);
            // The yoke turns and the lamp nods until it looks at its patch.
            Vector3 to = shut < 1f ? Tunnel.Ring(at) - lamp.position : lamp.parent.parent.forward;
            Quaternion look = Quaternion.LookRotation(to, yoke.parent.up);
            lamp.rotation = Quaternion.Slerp(lamp.rotation, look, 1f - Mathf.Exp(-8f * Dt));
            Vector3 flat = yoke.parent.InverseTransformDirection(to);
            yoke.localRotation = Quaternion.Slerp(yoke.localRotation, Quaternion.Euler(0f, Mathf.Clamp(Mathf.Atan2(flat.x, flat.z) * Mathf.Rad2Deg, -70f, 70f), 0f), 1f - Mathf.Exp(-5f * Dt));
            glow.localScale = Vector3.one * ((1f - shut) * (1.1f + 0.5f * seen) + 0.08f);
            gunL.localPosition = new Vector3(-1f, 0.05f, 0.3f - 0.2f * kick);
            gunR.localPosition = new Vector3(1f, 0.05f, 0.3f - 0.2f * (1f - kick) * Mathf.Clamp01(kick * 9f));
        }
    }
}
