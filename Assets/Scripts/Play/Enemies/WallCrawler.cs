using System.Collections;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// The Wall Crawler (RSG-T250): a six-legged walking gun that runs along the canyon wall and holds itself out over the course. It goes
    /// round to the wall facing you, braces, and shows a thread across the ring and the arc it means to cut. Then it burns, and drags the
    /// beam along that arc as it walks. Get out of the arc, or roll over the beam as it reaches you.
    /// </summary>
    public sealed class WallCrawler : LairStyle, ILurk
    {
        const float Upper = 3.1f, Lower = 4.4f, Half = 0.75f, Cut = 1.5f;       // Half: radians either side of you it cuts; Cut: seconds it takes
        static readonly Color Beam = new Color(1f, 0.32f, 0.08f);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() => Foes.Add<WallCrawler>("WallCrawler", new Foe { Hp = 5, Points = 500, Radius = 1.2f, HoldZ = 14f, Near = 10f, Big = true, Color = new Color(1f, 0.5f, 0.2f) });

        Transform gun, barrel, eye, tail;
        Legs legs;
        LiveLine line;
        RingMark arc;
        float gait, brace, heat, kick, aim;
        Vector3 target;

        protected override void Build(Transform root)
        {
            Kitbash.Of("SpaceSphinx_MainBody_part1").Fill(1.7f, 1.2f, 3f).Paint(Livery.Grey, new Color(0.62f, 0.55f, 0.5f), 0f).Put(root);
            Kitbash.Of("CraizanStar_Armor1").Fill(2.2f, 0.6f, 2.5f).Paint(Livery.Red, Color.white, 0f).Put(root, new Vector3(0f, 0.55f, -0.3f));
            Kitbash.Of("ForceBadger_Cockpit").Fit(1.5f).Paint(Livery.Red, Color.white, 0f).Put(root, new Vector3(0f, -0.1f, 1.7f));
            for (int s = -1; s <= 1; s += 2) Kitbash.Of("HyperFalcon_Tracks").Fit(1f).Paint(Livery.Grey, FoeArt.Steel, 0f).Put(root, new Vector3(s * 0.75f, -0.2f, -1.2f));
            Transform e = FoeArt.Lamp(root, "Eye", new Vector3(0f, 0.05f, 2.4f), Beam, 0.28f);

            Transform g = FoeArt.Joint(root, "Gun", new Vector3(0f, 0.95f, 0.2f));
            Kitbash.Of("CraizanStar_TurretBase").Fit(0.95f).Paint(Livery.Grey, FoeArt.Steel, 0f).Put(g, new Vector3(0f, -0.1f, 0f));
            Transform b = FoeArt.Joint(g, "Barrel", new Vector3(0f, 0.25f, 0f));
            Kitbash.Of("LightFox_Weapon").Fit(2.7f).Pivot(0f, 0f, -0.6f).Paint(Livery.Grey, new Color(0.6f, 0.62f, 0.66f), 0f).Put(b);
            Kitbash.Of("SpaceExcalibur_Ammunition").Fit(0.7f).Paint(Livery.Red, Color.white, 0f).Put(b, new Vector3(0f, 0f, -0.45f));
            FoeArt.Weld(b);
            FoeArt.Weld(g, b);

            Transform t = FoeArt.Joint(root, "Tail", new Vector3(0f, 0.1f, -1.5f));
            Kitbash.Of("ForceBadger_Tail").Fit(1.9f).Pivot(0f, 0f, 1f).Paint(Livery.Red, Color.white, 0f).Put(t);
            FoeArt.Weld(t);

            var keep = new System.Collections.Generic.List<Transform>(Legs.Build(root, Upper, Lower, 0.8f, 1.1f, 0f, -1.1f)) { g, t, e };
            FoeArt.Weld(root, keep.ToArray());
        }

        protected override void Rig()
        {
            gun = Find("Gun"); barrel = Find("Barrel"); eye = Find("Eye"); tail = Find("Tail");
            legs = new Legs(Find, 6, Upper, Lower, 0.5f, 1.5f);
            Tilt = 6f; Agility = 5f; Lean = 8f;
        }

        protected override IEnumerator Attack()
        {
            if (Fresh())
            {
                float z = Z;
                yield return Over(1.9f, k => { Z = Mathf.Lerp(64f, z, Tunnel.EaseOut(k)); A += 0.35f * Dt; });      // along the wall, out of the haze
            }
            yield return Over(1.9f / Haste, k => Track(Ship.Angle + Mathf.PI, 1.1f));       // round to the wall across from you
            yield return Turn(1.1f);
            float way = Tunnel.Delta(A, Ship.Angle) >= 0f ? 1f : -1f, mark = Ship.Angle, from = mark - way * Half, to = mark + way * Half;
            Ask(ref line, Beam);
            Ask(ref arc);
            line.Width = 0.26f;
            AudioHub.I.Play(Sfx.Warning, 0.3f, 0.95f);
            yield return Over(1.15f / Haste, k =>
            {
                brace = Tunnel.EaseOut(k * 2f);
                heat = k;
                Point(from);
                line.Warn(k);
                arc.Show(from, Mathf.Lerp(from, to, k * 1.8f), k);        // drawn the way it will go
            });
            AudioHub.I.Play(Sfx.Boom, 0.45f, 1.6f);
            kick = 1f;
            line.Fire();
            yield return Over(Cut / Haste, k =>
            {
                brace = 0.45f;
                A -= way * 0.3f * Dt;
                float now = Mathf.Lerp(from, to, k);
                Point(now);
                arc.Show(now, to, 0.6f);
                Juice.I.Shake(0.015f);
            });
            Off(line); Off(arc);
            yield return Over(0.6f, k => { heat = 1f - k; brace = 0.45f * (1f - k); });
        }

        void Point(float angle)
        {
            aim = 1f;
            target = Tunnel.Ring(angle);
            Vector3 muzzle = barrel.position + barrel.forward * 2.1f;
            line.Lay(muzzle, target + (target - muzzle).normalized * 5f);
        }

        protected override void Pose()
        {
            kick = Mathf.MoveTowards(kick, 0f, Dt * 1.5f);
            aim = Mathf.MoveTowards(aim, 0f, Dt * 0.7f);
            gait += Dt * Mathf.Lerp(2.3f, 0.5f, brace);
            legs.Pose(Tunnel.AngleOf(E.Pos), E.Pos.z, gait);
            Quaternion rest = gun.parent.rotation, look = aim > 0f ? Quaternion.LookRotation(target - gun.position, gun.parent.up) : rest;
            gun.rotation = Quaternion.Slerp(rest, look, Tunnel.EaseInOut(aim * 2f));
            barrel.localPosition = new Vector3(0f, 0.25f, -0.35f * kick);
            eye.localScale = Vector3.one * (0.5f + 0.9f * heat);
            tail.localRotation = Quaternion.Euler(-14f - 6f * Mathf.Sin(Life * 5f), 12f * Mathf.Sin(Life * 3.3f), 0f);
        }
    }
}
