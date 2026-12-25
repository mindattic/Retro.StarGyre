using System.Collections;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// The Strafer (RSG-T250): a gunship that comes from behind. The arc it will rake is drawn on the ring, from the end it starts at, and
    /// it roars past outside you with its two gun arms turned back, stitching shots along that arc. Get out of the arc, or in behind the
    /// first shots. Then it settles ahead for a breath, guns cooling, and that is your turn.
    /// </summary>
    public sealed class Strafer : LairStyle, ILurk
    {
        const float Half = 1f, Back = -24f;      // radians it rakes to either side of you; how far behind it waits
        const int Rounds = 13;
        static readonly Color Tracer = new Color(1f, 0.45f, 0.2f);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() => Foes.Add<Strafer>("Strafer", new Foe { Hp = 5, Points = 500, Radius = 1.25f, HoldZ = 14f, Near = 9f, Big = true, Color = new Color(1f, 0.55f, 0.3f) });

        Transform armL, armR, barrelL, barrelR;
        RingMark arc;
        float turned, spin, spun, target;

        protected override void Build(Transform root)
        {
            FoeArt.Ship(root, "AstroEagle", 2, Livery.Red, 3.9f);
            for (int s = -1; s <= 1; s += 2) FoeArt.Jet(root, new Vector3(s * 0.5f, 0f, -1.9f), 0.45f, 1.8f, new Color(1f, 0.55f, 0.2f));
            var arms = new Transform[2];
            for (int s = 0; s < 2; s++)
            {
                bool left = s == 0;
                Transform a = arms[s] = FoeArt.Joint(root, left ? "ArmL" : "ArmR", new Vector3(left ? -0.95f : 0.95f, 0.15f, 0f));
                Kitbash.Of("Bridge_TurretBase").Fit(0.8f).Paint(Livery.Grey, FoeArt.Steel, 0f).Put(a);
                Kitbash.Of("GalacticLeopard_Parts_Turret").Fit(1.2f).Mirror(left).Paint(Livery.Red, Color.white, 0f).Put(a, new Vector3(0f, 0.3f, 0f));
                Transform b = FoeArt.Joint(a, left ? "BarrelL" : "BarrelR", new Vector3(0f, 0.35f, 0.5f));
                for (int i = 0; i < 3; i++)
                {
                    float r = i * Tunnel.TwoPi / 3f;
                    Kitbash.Of("GalaxyRaptor_Barrel").Fill(0.13f, 0.13f, 1.7f).Pivot(0f, 0f, -1f).Paint(Livery.Grey, new Color(0.5f, 0.52f, 0.56f), 0f).Put(b, new Vector3(Mathf.Cos(r), Mathf.Sin(r), 0f) * 0.13f);
                }
                MeshKit.Child(b, "Clamp", Foundry.Lathe("strafer clamp", 10, new Vector2(-0.07f, 0.05f), new Vector2(-0.07f, 0.24f), new Vector2(0.07f, 0.24f), new Vector2(0.07f, 0.05f)), Skins.Of(Surface.Plate, FoeArt.Gunmetal, 0.6f), new Vector3(0f, 0f, 1.3f), Vector3.zero);
                FoeArt.Weld(b);
                FoeArt.Weld(a, b);
            }
            FoeArt.Weld(root, arms);
        }

        protected override void Rig() { armL = Find("ArmL"); armR = Find("ArmR"); barrelL = Find("BarrelL"); barrelR = Find("BarrelR"); Lean = 20f; }

        protected override IEnumerator Attack()
        {
            if (!Fresh()) yield return Round();
            Busy = true;
            Z = Back;
            S = 2.4f;
            yield return Turn(1.2f);
            float way = Random.value < 0.5f ? 1f : -1f, mark = Ship.Angle, from = mark - way * Half, to = mark + way * Half;
            Ask(ref arc);
            AudioHub.I.Play(Sfx.Roll, 0.7f, 0.5f);
            AudioHub.I.Play(Sfx.Warning, 0.3f, 0.85f);
            A = from;
            Heading = Vector3.forward;
            // The arc first, drawn from the end it starts at, with the engines swelling behind you.
            yield return Over(1f / Haste, k =>
            {
                arc.Show(from, Mathf.Lerp(from, to, k * 1.5f), 0.6f * k);
                Z = Mathf.Lerp(Back, -15f, k * k);
                Throttle = 2f;
                spin = k;
                Juice.I.Shake(0.02f * k);
            });
            yield return Over(0.45f, k => { Z = Mathf.Lerp(-15f, 5f, k); S = Mathf.Lerp(2.4f, 1.75f, k); turned = Tunnel.EaseOut(k); target = from; arc.Show(from, to, 1f); Juice.I.Shake(0.03f); });
            int fired = 0;
            yield return Over(1.15f / Haste, k =>
            {
                Z = Mathf.Lerp(5f, 15f, k);
                S = Mathf.Lerp(1.75f, 1.35f, k);
                A = Mathf.Lerp(from, to, k * 0.8f);
                target = Mathf.Lerp(from, to, k);
                arc.Show(target, to, 0.6f);
                while (fired < Rounds && k >= fired / (Rounds - 1f))
                {
                    Transform b = fired % 2 == 0 ? barrelL : barrelR;
                    Vector3 muzzle = b.position + b.forward * 1.8f;
                    G.Shots.FireEnemy(muzzle, Mathf.Lerp(from, to, fired / (Rounds - 1f)), 30f, 0.8f);
                    Effects.I.Muzzle(muzzle, Tracer, 0.8f);
                    AudioHub.I.Play(Sfx.Shot, 0.3f, 0.55f);
                    fired++;
                }
            });
            Off(arc);
            // Ahead of you now, on the line of fire.
            float z0 = Z, s0 = S;
            yield return Over(0.6f, k =>
            {
                Z = Mathf.Lerp(z0, 14f, k);
                S = Mathf.Lerp(s0, 1f, Tunnel.EaseInOut(k));
                turned = 1f - k;
                spin = 1f - k;
                Throttle = 1.4f - k;
                if (k > 0.3f) Heading = Vector3.zero;      // round to face you
            });
            Busy = false;
            yield return Over(2.2f / Haste, k => { Track(Ship.Angle, 0.45f); Throttle = 0.5f; });
        }

        /// <summary>Out wide and back behind the camera for another run.</summary>
        IEnumerator Round()
        {
            Busy = true;
            float z0 = Z, a0 = A, s0 = S;
            yield return Over(0.55f, k => { S = Mathf.Lerp(s0, 2.5f, Tunnel.EaseInOut(k)); Z = z0 + 3f * k; Throttle = 1.6f; });
            yield return Over(1.3f, k => { Z = Mathf.Lerp(z0 + 3f, Back, k); S = 2.5f; A = a0 + 0.5f * k; Heading = Vector3.back; });
        }

        protected override void Pose()
        {
            spun += Dt * 1500f * spin;
            Aim(armL);
            Aim(armR);
            barrelL.localRotation = Quaternion.Euler(0f, 0f, spun);
            barrelR.localRotation = Quaternion.Euler(0f, 0f, -spun);
        }

        /// <summary>Turned right round, the guns point back past the tail at the ring.</summary>
        void Aim(Transform arm)
        {
            Quaternion rest = arm.parent.rotation;
            arm.rotation = turned > 0.01f ? Quaternion.Slerp(rest, Quaternion.LookRotation(Tunnel.Ring(target) - arm.position, arm.parent.up), Tunnel.EaseInOut(turned)) : rest;
        }
    }
}
