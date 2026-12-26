using System.Collections;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// The Rim Runners (RSG-T312): two heavy trikes that drop on to the ring across from each other and ride it, one lap, nose to tail with
    /// half the ring between them. Stripes run ahead of each. You are in one gap or the other: go round with it at their pace, or roll to
    /// the other one. They are slower than you. Shoot one before it lands and the gap is all the ring.
    /// </summary>
    public sealed class RimRunner : GroupStyle
    {
        const float Pace = 1.5f, Lap = 4.3f, Ahead = 0.75f, Tail = 0.2f;
        static readonly Color Hot = new Color(1f, 0.42f, 0.12f);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() => Foes.Add<RimRunner>("RimRunner", new Foe { Count = 2, Hp = 4, Points = 450, Radius = 1.1f, HoldZ = 16f, Near = 9f, Color = Hot });

        Transform wheelF, wheelL, wheelR, fork;
        RingBand band;
        float spin, grip, heave;

        protected override void Build(Transform root)
        {
            FoeArt.Ship(root, "StriderOx", 7, Livery.Red, 2.7f);
            for (int s = -1; s <= 1; s += 2) FoeArt.Jet(root, new Vector3(s * 0.35f, 0.2f, -1.35f), 0.32f, 1.3f, Hot);
            Transform f = FoeArt.Joint(root, "Fork", new Vector3(0f, -0.1f, 0.9f));
            for (int s = -1; s <= 1; s += 2) Kitbash.Of("GalacticLeopard_Parts_Fork").Fit(1.1f).Pivot(0f, 0f, -1f).Mirror(s < 0).Paint(Livery.Grey, FoeArt.Steel, 0f).Put(f, new Vector3(s * 0.24f, 0f, 0f));
            Transform a = Wheel(f, "WheelF", new Vector3(0f, -0.1f, 1f), 0.62f);
            FoeArt.Weld(f, a);
            Transform b = Wheel(root, "WheelL", new Vector3(-0.8f, -0.25f, -0.55f), 0.75f), c = Wheel(root, "WheelR", new Vector3(0.8f, -0.25f, -0.55f), 0.75f);
            Kitbash.Of("Cylinderical_Connector").Fill(1.6f, 0.26f, 0.26f).Paint(Livery.Grey, FoeArt.Steel, 0f).Put(root, new Vector3(0f, -0.25f, -0.55f));
            FoeArt.Weld(root, f, b, c);
        }

        /// <summary>A lugged drum wheel, its axle across the hull.</summary>
        static Transform Wheel(Transform on, string name, Vector3 at, float r)
        {
            Transform w = FoeArt.Joint(on, name, at);
            Mesh tyre = Foundry.Lathe("rim wheel", 18, new Vector2(-0.26f, 0.45f), new Vector2(-0.34f, 0.7f), new Vector2(-0.24f, 0.97f), new Vector2(0f, 1f), new Vector2(0.24f, 0.97f), new Vector2(0.34f, 0.7f), new Vector2(0.26f, 0.45f), new Vector2(0.1f, 0.3f), new Vector2(-0.1f, 0.3f), new Vector2(-0.26f, 0.45f));
            MeshKit.Child(w, "Tyre", tyre, Skins.Of(Surface.Plate, new Color(0.09f, 0.09f, 0.1f), 0.6f), Vector3.zero, new Vector3(0f, 90f, 0f), r);
            Material lug = Skins.Of(Surface.Plate, new Color(0.3f, 0.29f, 0.28f), 0.4f);
            for (int i = 0; i < 10; i++)
            {
                Quaternion q = Quaternion.Euler(i * 36f, 0f, 0f);
                MeshKit.Child(w, "Lug", MeshKit.Box(new Vector3(0.36f, 0.1f, 0.13f)), lug, q * new Vector3(0f, r, 0f), new Vector3(i * 36f, i % 2 == 0 ? 14f : -14f, 0f), r / 0.75f);
            }
            for (int i = 0; i < 5; i++) MeshKit.Child(w, "Spoke", MeshKit.Box(new Vector3(0.12f, r * 1.25f, 0.1f)), lug, Vector3.zero, new Vector3(i * 36f, 0f, 0f));
            FoeArt.Weld(w);
            return w;
        }

        protected override void Rig() { wheelF = Find("WheelF"); wheelL = Find("WheelL"); wheelR = Find("WheelR"); fork = Find("Fork"); Agility = 8f; }

        float Place => Index * Mathf.PI;

        protected override IEnumerator Attack()
        {
            float z0 = E.SlotZ;
            yield return Over(2.2f / Haste, k => { A += (Index == 0 ? 0.5f : -0.5f) * Dt; Z = Mathf.MoveTowards(Z, z0 + 2f * Mathf.Sin(Life * 1.2f + Place), Dt * 5f); Throttle = 0.8f; });
            // Not while the place itself is putting something across the ring.
            for (float t = 0f; t < 6f && RingClaim.Crowded(G); t += Dt + 0.3f) yield return Wait(0.3f);
            yield return Cue(1.6f);
            if (RingClaim.Crowded(G))
            {
                if (Ship.Alive) G.Shots.FireEnemy(E.Pos, Ship.Angle, ShotSpeed);
                yield return Wait(0.8f);
                yield break;
            }
            RingClaim.Take(1.9f + Lap);
            if (Index == 0 || Head) AudioHub.I.Play(Sfx.Warning, 0.4f, 0.6f);
            if (band == null || band.Dead) band = RingBand.Of(G, E);
            // They come down a quarter of the ring to either side of where you are.
            float a0 = A, first = Mark + Mathf.PI * 0.5f + Place;
            yield return Over(1.1f, k =>
            {
                A = a0 + Tunnel.Delta(a0, first) * Tunnel.EaseInOut(k);
                Z = Mathf.Lerp(z0, 11f, k);
                Stripes(first, k * 0.9f);
                Throttle = 1.5f;
            });
            Busy = true;
            A = first;
            yield return Over(0.75f, k =>
            {
                Z = Mathf.Lerp(11f, 0f, k * k * 0.5f + k * 0.5f);
                grip = k;
                Heading = Vector3.Slerp(Vector3.back, RoverStyle.Along(A, Way), Tunnel.EaseInOut(k));
                Stripes(A, 1f);
            });
            heave = 1f;
            Juice.I.Shake(0.12f);
            AudioHub.I.Play(Sfx.Boom, 0.4f, 0.8f);
            float dust = 0f;
            yield return Over(Lap, k =>
            {
                A += Way * Pace * Mathf.Clamp01(k * 8f) * Dt;
                Z = 0f;
                Heading = RoverStyle.Along(A, Way);
                Throttle = 2.2f;
                Stripes(A, 1f);
                if ((dust -= Dt) > 0f) return;
                dust = 0.07f;
                Effects.I.Sparks(Tunnel.Ring(A - Way * 0.12f) * 1.08f, Hot, 1);
            });
            band.Off();
            yield return Over(1.3f, k =>
            {
                Z = Mathf.Lerp(0f, z0, Tunnel.EaseInOut(k));
                A += Way * Pace * (1f - k) * Dt;
                grip = 1f - k;
                Heading = Vector3.Slerp(RoverStyle.Along(A, Way), Vector3.forward, k * 2f);
            });
            Heading = Vector3.zero;
            Busy = false;
        }

        void Stripes(float at, float k) => band.Show(at - Way * Tail, at + Way * Ahead, k);

        protected override void Joints()
        {
            spin += Dt * Mathf.Lerp(60f, Pace * Tunnel.RingRadius / 0.7f * Mathf.Rad2Deg, grip);
            heave = Mathf.MoveTowards(heave, 0f, Dt * 2.4f);
            wheelF.localRotation = Quaternion.Euler(spin * 1.2f, 0f, 0f);
            wheelL.localRotation = wheelR.localRotation = Quaternion.Euler(spin, 0f, 0f);
            // The fork folds up in flight, comes down for the ring, and gives as it lands.
            fork.localRotation = Quaternion.Euler(Mathf.Lerp(-32f, 4f, grip) - 16f * heave * Mathf.Sin(heave * 9f), 0f, 0f);
        }
    }
}
