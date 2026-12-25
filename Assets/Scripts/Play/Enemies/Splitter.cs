using System.Collections;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// The Splitter (RSG-T250): three hunters locked together round one core, looking like a single heavy ship. Left alone it draws
    /// three lanes on you, throws its clamps and sends one down each. Shot to pieces first, the three still come, but wide apart and one
    /// after another. There is room between the lanes, and outside them.
    /// </summary>
    public sealed class Splitter : LairStyle
    {
        const float Lane = 0.85f;       // radians between the three
        static readonly Color Core = new Color(0.75f, 0.45f, 1f);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() => Foes.Add<Splitter>("Splitter", new Foe { Hp = 4, Points = 300, Radius = 1.4f, HoldZ = 16f, Near = 10f, Big = true, Color = Core });

        readonly Transform[] clamps = new Transform[3], riders = new Transform[3];
        readonly LiveLine[] lanes = new LiveLine[3];
        readonly RingMark[] spots = new RingMark[3];
        Transform core, hub;
        float strain, turn, open;
        bool split;

        protected override void Build(Transform root)
        {
            Transform h = FoeArt.Joint(root, "Hub", Vector3.zero);
            Kitbash.Of("Cylinderical_Connector").Fill(0.8f, 0.8f, 2.2f).Paint(Livery.Grey, FoeArt.Steel, 0f).Put(h, new Vector3(0f, 0f, -0.2f));
            Kitbash.Of("StarSparrow_Thruster").Fit(1.1f).Paint(Livery.Grey, FoeArt.Steel, 0f).Put(h, new Vector3(0f, 0f, -1.3f));
            FoeArt.Jet(h, new Vector3(0f, 0f, -1.6f), 0.5f, 1.4f, Core);
            Transform c = FoeArt.Lamp(h, "Core", new Vector3(0f, 0f, 1f), Core, 0.8f);
            var keep = new Transform[7];
            keep[6] = c;
            for (int i = 0; i < 3; i++)
            {
                Quaternion q = Quaternion.Euler(0f, 0f, i * 120f);
                Transform k = keep[i] = FoeArt.Joint(h, "Clamp" + i, q * new Vector3(0f, 0.35f, -0.7f));
                Transform t = FoeArt.Joint(k, "Turn", Vector3.zero, new Vector3(0f, 0f, i * 120f));
                Kitbash.Of("StriderOx_Arm").Fill(0.4f, 0.5f, 1.9f).Pivot(0f, 0f, -1f).Paint(Livery.Grey, new Color(0.45f, 0.42f, 0.5f), 0f).Put(t, new Vector3(0f, 0.12f, 0f), new Vector3(-12f, 0f, 0f));
                Transform r = keep[3 + i] = FoeArt.Joint(h, "Rider" + i, q * new Vector3(0f, 0.95f, 0.1f), new Vector3(0f, 0f, i * 120f));
                Splinter.Shape(r);
                FoeArt.Weld(k);
            }
            FoeArt.Weld(h, keep);
            FoeArt.Weld(root, h);
        }

        protected override void Rig()
        {
            for (int i = 0; i < 3; i++) { clamps[i] = Find("Clamp" + i); riders[i] = Find("Rider" + i); }
            core = Find("Core"); hub = Find("Hub");
        }

        protected override IEnumerator Attack()
        {
            float round = Random.value < 0.5f ? 0.35f : -0.35f;
            yield return Over(2.8f / Haste, k => { A += round * Dt; Track(Ship.Angle, 0.3f); });
            yield return Turn(1.4f);
            AudioHub.I.Play(Sfx.Warning, 0.35f, 0.75f);
            float mark = Ship.Angle;
            for (int i = 0; i < 3; i++) { Ask(ref lanes[i], Core); Ask(ref spots[i]); }
            yield return Over(1.2f / Haste, k =>
            {
                strain = k;
                open = Tunnel.EaseOut((k - 0.4f) / 0.6f);
                Track(mark, 1.2f);
                for (int i = 0; i < 3; i++)
                {
                    float lane = mark + (i - 1) * Lane;
                    lanes[i].Lay(riders[i].position, Beyond(Tunnel.Point(lane, Z), lane, 3f));
                    lanes[i].Warn(k);
                    spots[i].Show(lane - Splinter.Spot, lane + Splinter.Spot, 0.5f * k);
                }
            });
            split = true;
            for (int i = 0; i < 3; i++) Loose(i, mark + (i - 1) * Lane, 0.35f);
            Vfx.I.Fireball(E.Pos, 1.1f, Core);
            Effects.I.Shock(E.Pos, Core, 2.5f);
            AudioHub.I.Play(Sfx.Boom, 0.5f, 1.2f);
            E.Despawn();
        }

        void Loose(int i, float lane, float wait) => ((Splinter)Foes.Launch("Splinter", riders[i].position, E).Style).Send(lane, wait);

        protected override void Pose()
        {
            turn += Dt * (28f + 260f * strain * strain);
            hub.localRotation = Quaternion.Euler(0f, 0f, turn);
            for (int i = 0; i < 3; i++)
            {
                Quaternion q = Quaternion.Euler(0f, 0f, i * 120f);
                clamps[i].localRotation = Quaternion.AngleAxis(-70f * open - 4f * strain * Mathf.Sin(Life * 50f + i), q * Vector3.right);
                riders[i].localPosition = q * new Vector3(0f, 0.95f + 0.5f * open, 0.1f + 0.2f * open);
            }
            core.localScale = Vector3.one * (0.6f + 0.15f * Mathf.Sin(Life * 6f) + strain);
        }

        protected override void Ended()
        {
            base.Ended();
            // Broken by a shot: they come anyway, but not together and not at once.
            if (split || E.Hp > 0) return;
            split = true;
            float mark = Ship.Angle;
            for (int i = 0; i < 3; i++) Loose(i, mark + (i - 1) * Lane * 1.35f, 0.9f + 0.45f * i);
        }
    }

    /// <summary>One of the Splitter's three: out to its lane, a moment to line up, then straight down it and gone.</summary>
    public sealed class Splinter : LairStyle
    {
        internal const float Spot = 0.16f;      // radians its mark takes to each side

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() => Foes.Add<Splinter>("Splinter", new Foe { Hp = 1, Points = 150, Radius = 0.75f, HoldZ = 16f, Color = new Color(0.75f, 0.5f, 1f) });

        Transform finL, finR;
        LiveLine line;
        RingMark spot;
        float lane, wait = 0.8f, spread;
        bool sent;

        internal void Send(float lane, float wait) { this.lane = lane; this.wait = wait; sent = true; }

        protected override void Build(Transform root) => Shape(root);

        internal static void Shape(Transform root)
        {
            Kitbash.Of("GalaxyRaptor_Cockpit").Fit(1.3f).Paint(Livery.Blue, new Color(0.85f, 0.7f, 1f), 0f).Put(root, new Vector3(0f, 0f, 0.45f));
            Kitbash.Of("GalaxyRaptor_MainBody4").Fit(1.2f).Paint(Livery.Grey, FoeArt.Steel, 0f).Put(root, new Vector3(0f, -0.05f, -0.4f));
            Kitbash.Of("GalaxyRaptor_Gun").Fit(0.9f).Paint(Livery.Grey, FoeArt.Steel, 0f).Put(root, new Vector3(0f, -0.3f, 0.5f));
            FoeArt.Jet(root, new Vector3(0f, 0f, -1f), 0.26f, 1.2f, new Color(0.7f, 0.5f, 1f));
            var fins = new Transform[2];
            for (int s = 0; s < 2; s++)
            {
                Transform f = fins[s] = FoeArt.Joint(root, s == 0 ? "FinL" : "FinR", new Vector3(s == 0 ? -0.25f : 0.25f, 0f, -0.35f));
                Kitbash.Of("ProtonLegacy_Fin").Fit(1.3f).Pivot(0f, -1f, 0f).Mirror(s == 0).Paint(Livery.Blue, new Color(0.85f, 0.7f, 1f), 0f).Put(f);
                FoeArt.Weld(f);
            }
            FoeArt.Weld(root, fins);
        }

        protected override void Rig() { finL = Find("FinL"); finR = Find("FinR"); Busy = true; }

        protected override IEnumerator Attack()
        {
            if (!sent) lane = Ship.Angle;
            Ask(ref spot);
            float a0 = A, z0 = Z, s0 = S;
            yield return Over(0.55f / Haste, k =>
            {
                float e = Tunnel.EaseOut(k);
                A = a0 + Tunnel.Delta(a0, lane) * e;
                Z = Mathf.Lerp(z0, 17f, e);
                S = Mathf.Lerp(s0, 1f, e) + 0.3f * Mathf.Sin(k * Mathf.PI);
                spread = e;
                Throttle = 1.6f;
                spot.Show(lane - Spot, lane + Spot, 0.4f);
            });
            Ask(ref line, new Color(0.75f, 0.45f, 1f));
            yield return Over(wait + 0.35f, k =>
            {
                Throttle = 0.3f + 1.7f * k * k;
                line.Lay(E.Pos, Beyond(E.Pos, A, 3f));
                line.Warn(0.4f + 0.6f * k);
                spot.Show(lane - Spot, lane + Spot, 0.4f + 0.6f * k);
            });
            Off(line);
            yield return Over(0.95f / Haste, k => { Z = Mathf.Lerp(17f, -11f, k * k * 0.7f + k * 0.3f); spread = 1f - 0.6f * k; Throttle = 2.2f; if (Z < -1f) Off(spot); });
            E.Despawn();
        }

        protected override void Pose()
        {
            float up = Mathf.Lerp(12f, 74f, spread) + 3f * Mathf.Sin(Life * 12f);
            finL.localRotation = Quaternion.Euler(0f, 0f, up);
            finR.localRotation = Quaternion.Euler(0f, 0f, -up);
        }
    }
}
