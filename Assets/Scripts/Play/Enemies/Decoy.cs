using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// The Decoy (RSG-T251): a raider that throws out three empty hulls of itself and changes places among them. All four line up and
    /// mark their lanes. The one with its engines burning is the real one, and shoots down its lane; the dark ones are dead weight and
    /// fall down theirs. Stand between two lanes. Kill the real one and the hulls tumble away.
    /// </summary>
    public sealed class Decoy : AttackStyle
    {
        internal const float Apart = 0.64f, Stand = 13f, Swap = 1.1f, Warned = 1f;
        const int Shells = 3;
        static readonly Color Burn = new Color(0.45f, 0.8f, 1f);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() => Foes.Add<Decoy>("Decoy", new Foe { Hp = 4, Points = 700, Radius = 1.05f, HoldZ = 17f, Near = 9f, Color = Burn });

        Transform doorL, doorR;
        LiveLine line;
        RingBand mark;
        readonly List<Enemy> shells = new List<Enemy>();
        float open, wake;

        protected override void Build(Transform root)
        {
            Transform[] doors = Shape(root);
            // Only this one has these: three long flames and the light of them on its stern.
            FoeArt.Jet(root, new Vector3(0f, 0.05f, -1.6f), 0.6f, 2.6f, Burn);
            for (int s = -1; s <= 1; s += 2) FoeArt.Jet(root, new Vector3(s * 0.5f, 0f, -1.45f), 0.38f, 1.8f, Burn);
            FoeArt.Lamp(root, "Burner", new Vector3(0f, 0.05f, -1.55f), Burn, 0.75f);
            FoeArt.Weld(root, doors);
        }

        /// <summary>The hull, the same for the real one and the empty ones, with the two doors it throws them from.</summary>
        internal static Transform[] Shape(Transform root)
        {
            FoeArt.Ship(root, "LightFox", 1, Livery.Grey, 3.3f);
            var doors = new Transform[2];
            for (int s = 0; s < 2; s++)
            {
                Transform d = doors[s] = FoeArt.Joint(root, s == 0 ? "DoorL" : "DoorR", new Vector3(s == 0 ? -0.55f : 0.55f, 0.15f, -0.1f));
                Kitbash.Of("CraizanStar_Armor2").Fit(1.5f).Pivot(0f, -1f, 0f).Mirror(s == 0).Paint(Livery.Grey, new Color(0.55f, 0.57f, 0.62f), 0f).Put(d);
                FoeArt.Weld(d);
            }
            return doors;
        }

        protected override void Rig() { doorL = Find("DoorL"); doorR = Find("DoorR"); }

        protected override IEnumerator Attack()
        {
            yield return Over(1.6f / Haste, k => { Track(Ship.Angle + 0.5f * Mathf.Sin(Life), 0.5f); Z = Mathf.MoveTowards(Z, 17f, Dt * 4f); Throttle = 0.9f; });
            shells.RemoveAll(e => e == null || e.Dead);
            if (shells.Count > 0) yield break;
            yield return Turn(1.8f);
            AudioHub.I.Play(Sfx.Warning, 0.3f, 1.2f);
            yield return Over(0.45f, k => open = Tunnel.EaseOut(k));
            // Four lanes about where you are, and it takes any one of them.
            float first = Ship.Angle - 1.5f * Apart + Random.Range(-0.3f, 0.3f);
            int mine = Random.Range(0, Shells + 1);
            for (int i = 0; i <= Shells; i++)
            {
                if (i == mine) continue;
                Enemy e = Foes.Launch("DecoyShell", E.Pos, E);
                ((DecoyShell)e.Style).Send(first + i * Apart);
                shells.Add(e);
            }
            AudioHub.I.Play(Sfx.Roll, 0.4f, 0.8f);
            float a0 = A, z0 = Z, lane = first + mine * Apart;
            yield return Over(Swap / Haste, k =>
            {
                A = a0 + Tunnel.Delta(a0, lane) * Tunnel.EaseInOut(k);
                Z = Mathf.Lerp(z0, Stand, Tunnel.EaseInOut(k));
                S = 1f + 0.18f * Mathf.Sin(k * Mathf.PI);
                open = 1f - k;
                Throttle = 1.8f;
            });
            if (line == null) { line = Line(DecoyShell.Lane); mark = RingBand.Of(G, E); }
            yield return Over(Warned / Haste, k => { Throttle = 1.5f; line.Lay(E.Pos, Beyond(E.Pos, lane, 3f)); line.Warn(k); mark.Show(lane - 0.12f, lane + 0.12f, k); });
            for (int i = 0; i < 6 && Ship.Alive; i++)
            {
                Vector3 nose = Tunnel.Point(A, Z - 1.6f);
                G.Shots.FireEnemy(nose, lane, ShotSpeed * 1.25f);
                Effects.I.Muzzle(nose, Burn, 0.8f);
                yield return Wait(0.13f);
            }
            line.Off();
            yield return Wait(0.6f);
            mark.Off();
        }

        protected override void Pose()
        {
            doorL.localRotation = Quaternion.Euler(0f, 0f, 78f + 70f * open);
            doorR.localRotation = Quaternion.Euler(0f, 0f, -78f - 70f * open);
            if (E.State != Enemy.Phase.Hold) return;
            wake -= Dt;
            if (wake > 0f) return;
            wake = 0.05f;
            Vfx.I.Wake(E.Pos + Vector3.forward * 1.9f, Burn * 0.7f, 1.3f);
        }

        protected override void Ended() { line = null; mark = null; }
    }

    /// <summary>An empty hull a Decoy threw out: no engines, one lane to fall down.</summary>
    public sealed class DecoyShell : AttackStyle
    {
        internal static readonly Color Lane = new Color(1f, 0.75f, 0.35f);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() => Foes.Add<DecoyShell>("DecoyShell", new Foe { Hp = 1, Points = 50, Radius = 1f, HoldZ = Decoy.Stand, Color = new Color(0.6f, 0.62f, 0.68f) });

        Transform doorL, doorR;
        LiveLine line;
        RingBand mark;
        float lane, tumble, tumbled;

        internal void Send(float angle) => lane = angle;

        protected override void Build(Transform root) => FoeArt.Weld(root, Decoy.Shape(root));

        protected override void Rig() { doorL = Find("DoorL"); doorR = Find("DoorR"); Busy = true; }

        bool Adrift => Mother == null || Mother.Dead || Mother.State == Enemy.Phase.Leave;

        protected override IEnumerator Attack()
        {
            float a0 = A, z0 = Z;
            for (float t = 0f; t < Decoy.Swap / Haste && !Adrift; t += Dt)
            {
                float k = Tunnel.EaseInOut(t * Haste / Decoy.Swap);
                A = a0 + Tunnel.Delta(a0, lane) * k;
                Z = Mathf.Lerp(z0, Decoy.Stand, k);
                S = 1f - 0.18f * Mathf.Sin(k * Mathf.PI);
                yield return null;
            }
            line = Line(Lane);
            mark = RingBand.Of(G, E);
            for (float t = 0f; t < (Decoy.Warned + 0.35f) / Haste && !Adrift; t += Dt)
            {
                Marked(Mathf.Min(1f, t * Haste / Decoy.Warned));
                yield return null;
            }
            z0 = Z;
            for (float t = 0f; t < 1.2f / Haste && !Adrift; t += Dt)
            {
                float k = t * Haste / 1.2f;
                Z = Mathf.Lerp(z0, -11f, k * k * 0.8f + k * 0.2f);
                Marked(1f);
                yield return null;
            }
            line.Off();
            mark.Off();
            if (Z > -8f)
            {
                // Nobody is steering it any more: up and out of the way, end over end.
                float way = Random.value < 0.5f ? 1f : -1f;
                yield return Over(1.3f, k => { tumble = 0.2f + k; A += way * 0.4f * Dt; S += (0.8f + 1.5f * k) * Dt; Z += 12f * Dt; });
                Effects.I.Burst(E.Pos, Lane, 0.6f, 5, false);
            }
            E.Despawn();
        }

        void Marked(float k)
        {
            if (Z < -1f) { line.Off(); mark.Off(); return; }
            line.Lay(E.Pos, Beyond(Tunnel.Point(A, Mathf.Max(1f, Z)), A, 3f));
            line.Warn(k);
            mark.Show(A - 0.13f, A + 0.13f, k);
        }

        protected override void Pose()
        {
            doorL.localRotation = Quaternion.Euler(0f, 0f, 78f + 60f * tumble);
            doorR.localRotation = Quaternion.Euler(0f, 0f, -78f - 60f * tumble);
            if (tumble <= 0f) return;
            tumbled += Dt * 190f * tumble;
            Heading = Quaternion.Euler(tumbled, tumbled * 0.6f, 0f) * Vector3.back;
        }

        protected override void Ended() { line = null; mark = null; }
    }
}
