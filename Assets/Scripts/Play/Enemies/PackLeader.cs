using System.Collections;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// The Pack Leader (RSG-T251): a heavy fighter and four hunters behind it in a wedge. Its mast comes up and it lays a designator on you,
    /// a hair of red light and a bracket on the ring, which follows you slowly; the hunters dive one after another at where the bracket
    /// is then, each down its own line. Kill the leader and the light goes out: the rest break off and run.
    /// </summary>
    public sealed class PackLeader : GroupStyle
    {
        const float Home = 20f, Past = -11f;
        static readonly Color Red = new Color(1f, 0.2f, 0.12f), Amber = new Color(1f, 0.55f, 0.15f);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() => Foes.Add<PackLeader>("PackLeader", new Foe { Count = 5, Hp = 2, Points = 200, Radius = 0.9f, HoldZ = Home, Near = 9f, Color = new Color(1f, 0.4f, 0.25f) });

        Transform mast, eye, finL, finR;
        LiveLine light, lane;
        RingBand bracket;
        float raise, flare, glow, sentAt;
        bool sent, away, running;

        bool Chief => Index == 0;
        PackLeader First => (PackLeader)Mates[0];
        bool Led => Here(Mates[0]);

        protected override void Build(Transform root)
        {
            Transform lead = FoeArt.Joint(root, "Lead", Vector3.zero), pack = FoeArt.Joint(root, "Pack", Vector3.zero);
            FoeArt.Ship(lead, "AstroEagle", 1, Livery.Red, 4f);
            for (int s = -1; s <= 1; s += 2) FoeArt.Jet(lead, new Vector3(s * 0.5f, 0f, -1.95f), 0.42f, 1.5f, Amber);
            Transform m = FoeArt.Joint(lead, "Mast", new Vector3(0f, 0.35f, -0.3f));
            Kitbash.Of("Bridge_TurretRotator").Fit(0.7f).Paint(Livery.Grey, FoeArt.Steel, 0f).Put(m);
            Kitbash.Of("ProtonLegacy_Arm").Fit(1.7f).Pivot(0f, 0f, -1f).Paint(Livery.Red, Color.white, 0f).Put(m);
            Kitbash.Of("Bridge_TurretHexagonal").Fit(0.8f).Paint(Livery.Grey, FoeArt.Gunmetal, 0f).Put(m, new Vector3(0f, 0f, 1.6f));
            Transform e = FoeArt.Lamp(m, "Eye", new Vector3(0f, 0f, 1.95f), Red, 0.5f);
            FoeArt.Weld(m, e);
            FoeArt.Weld(lead, m);

            FoeArt.Ship(pack, "StarSparrow", 3, Livery.Red, 2.5f);
            FoeArt.Jet(pack, new Vector3(0f, 0f, -1.2f), 0.4f, 1.4f, Amber);
            var fins = new Transform[2];
            for (int s = 0; s < 2; s++)
            {
                Transform f = fins[s] = FoeArt.Joint(pack, s == 0 ? "FinL" : "FinR", new Vector3(s == 0 ? -0.45f : 0.45f, 0.1f, -0.55f));
                Kitbash.Of("StarSparrow_Fin").Fit(0.95f).Pivot(0f, -1f, 0f).Mirror(s == 0).Paint(Livery.Red, Color.white, 0f).Put(f);
            }
            FoeArt.Weld(pack, fins);
        }

        protected override void Rig() { mast = Find("Mast"); eye = Find("Eye"); finL = Find("FinL"); finR = Find("FinR"); }

        protected override void Placed()
        {
            Find(Chief ? "Pack" : "Lead").gameObject.SetActive(false);
            if (Chief) E.Promote(6, 900, 1.3f);
        }

        protected override IEnumerator Attack() => Chief ? Lead() : Hunt();

        // ---------------------------------------------------------------- the leader

        IEnumerator Lead()
        {
            // All of them back in the wedge first, though not for ever.
            for (float t = 0f; t < 1.6f / Haste || (Out() && t < 5f); t += Dt) { Track(Ship.Angle, 0.45f); yield return null; }
            if (Living < 2) { yield return Alone(); yield break; }
            yield return Turn(1.3f);
            AudioHub.I.Play(Sfx.Warning, 0.35f, 1.1f);
            if (light == null) { light = Line(Red); bracket = RingBand.Of(G, E); }
            Mark = Ship.Angle;
            yield return Over(1f / Haste, k => { raise = Tunnel.EaseOut(k * 1.6f); glow = k; Follow(1.6f); Point(0.6f * k); });
            for (int i = 1; i < Mates.Length; i++)
            {
                if (!Here(Mates[i])) continue;
                ((PackLeader)Mates[i]).Send(Mark);
                yield return Over(0.75f / Haste, k => { Follow(0.6f); Point(0.62f); });
            }
            yield return Over(0.5f, k => Point(0.6f - 0.4f * k));
            light.Off();
            bracket.Off();
            yield return Over(0.6f, k => { raise = 1f - Tunnel.EaseInOut(k); glow = 1f - k; });
        }

        bool Out() { for (int i = 1; i < Mates.Length; i++) if (Here(Mates[i]) && ((PackLeader)Mates[i]).away) return true; return false; }

        void Follow(float rate) { if (Ship.Alive) Mark += Mathf.Clamp(Tunnel.Delta(Mark, Ship.Angle), -rate * Dt, rate * Dt); }

        void Point(float k)
        {
            light.Lay(eye.position, Tunnel.Ring(Mark));
            light.Warn(k);
            bracket.Show(Mark - 0.17f, Mark + 0.17f, k);
        }

        IEnumerator Alone()
        {
            yield return Turn();
            yield return Over(0.6f, k => { raise = k; glow = k; Track(Ship.Angle, 0.8f); });
            for (int i = 0; i < 3 && Ship.Alive; i++)
            {
                G.Shots.FireEnemy(eye.position, Ship.Angle, ShotSpeed);
                Effects.I.Muzzle(eye.position, Amber, 0.8f);
                yield return Wait(0.3f);
            }
            yield return Over(0.5f, k => { raise = 1f - k; glow = 1f - k; });
        }

        // ---------------------------------------------------------------- a hunter

        void Send(float mark) { Mark = mark; sent = true; away = true; sentAt = Life; }

        IEnumerator Hunt()
        {
            while (!sent)
            {
                if (!Led) { yield return Run(); yield break; }
                yield return null;
            }
            sent = false;
            Busy = true;
            if (lane == null) lane = Line(Amber);
            float a0 = A, z0 = Z, aim = Mark;
            yield return Over(0.7f / Haste, k =>
            {
                A = a0 + Tunnel.Delta(a0, aim) * Tunnel.EaseInOut(k * 1.6f);
                Z = Mathf.Lerp(z0, 15f, Tunnel.EaseInOut(k));
                flare = k;
                Throttle = 0.3f + 1.5f * k * k;
                lane.Lay(E.Pos, Beyond(Tunnel.Point(A, Z), aim, 3f));
                lane.Warn(k);
            });
            z0 = Z;
            AudioHub.I.Play(Sfx.Roll, 0.3f, 1.3f);
            yield return Over(1f / Haste, k =>
            {
                Z = Mathf.Lerp(z0, Past, k * k * 0.7f + k * 0.3f);
                Throttle = 2f;
                if (Z > -1f) { lane.Lay(E.Pos, Beyond(Tunnel.Point(A, Mathf.Max(1f, Z)), aim, 3f)); lane.Warn(1f); } else lane.Off();
            });
            lane.Off();
            float side = Index % 2 == 0 ? 1f : -1f;
            yield return Over(0.35f, k => { S = Mathf.Lerp(1f, 2.5f, k); Z = Past - 3f * k; flare = 1f - k; });
            yield return Over(1.5f, k =>
            {
                Z = Mathf.Lerp(Past - 3f, Home + 3f, Tunnel.EaseOut(k));
                S = Mathf.Lerp(2.5f, 1f, Tunnel.EaseInOut((k - 0.4f) / 0.6f));
                A += side * 0.35f * Dt;
                Heading = Vector3.Slerp(Vector3.forward, Vector3.back, (k - 0.7f) / 0.3f);
                Throttle = 1.3f;
            });
            Heading = Vector3.zero;
            Busy = false;
            away = false;
        }

        /// <summary>Nobody to follow: each breaks a different way, engines wide open, and is gone.</summary>
        IEnumerator Run()
        {
            running = true;
            Effects.I.Sparks(E.Pos, Amber, 6);
            float way = (Index % 2 == 0 ? 1f : -1f) * Random.Range(1.1f, 1.9f), s0 = S;
            yield return Over(Random.Range(1.1f, 1.7f), k =>
            {
                A += way * Dt * (0.4f + k);
                Z += Dt * 7f * k;
                S = Mathf.Lerp(s0, 1.5f, k * k);
                Throttle = 2f;
                flare = Mathf.PingPong(k * 6f, 1f);
            });
            E.Leave();
        }

        protected override void Joints()
        {
            if (Chief)
            {
                Throttle = 0.7f;
                mast.localRotation = Quaternion.Euler(Mathf.Lerp(8f, -52f, raise), 0f, 0f);
                eye.localScale = Vector3.one * (0.2f + glow * Random.Range(0.8f, 1.3f));
                return;
            }
            if (!away && !running && Led)
            {
                // The wedge: two each side, further back the further out.
                float row = (Index + 1) / 2, side = Index % 2 == 0 ? 1f : -1f, ease = 1f - Mathf.Exp(-Dt * 3f);
                A += Tunnel.Delta(A, First.A + side * 0.34f * row + 0.03f * Mathf.Sin(Life * 1.7f + Index)) * ease;
                Z += (First.Z + 1.7f * row - Z) * ease;
                S += (1f - S) * ease;
                Throttle = 0.7f;
            }
            if (sent && Life - sentAt > 3f) { sent = false; away = false; }      // told to go while it was still on its way in
            finL.localRotation = Quaternion.Euler(0f, 0f, 25f + 50f * flare);
            finR.localRotation = Quaternion.Euler(0f, 0f, -25f - 50f * flare);
        }

        protected override void Ended() { light = lane = null; bracket = null; }
    }
}
