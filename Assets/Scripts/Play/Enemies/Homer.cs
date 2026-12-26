using System.Collections;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// The Homer (RSG-T249): a missile boat that stays well back. Two boxes of tubes lift on their arms, the hatches light, and slow
    /// missiles come after you round the ring. Shoot them down, or wait until one is close and has stopped turning and slip aside.
    /// </summary>
    public sealed class Homer : AttackStyle
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() => Foes.Add<Homer>("Homer", new Foe { Hp = 3, Points = 350, Radius = 1.1f, HoldZ = 20f, Near = 11f, Color = new Color(0.75f, 0.9f, 0.4f) });

        Transform podL, podR, lampL, lampR;
        float raise, kickL, kickR;
        bool armed;

        protected override void Build(Transform root)
        {
            FoeArt.Ship(root, "HyperFalcon", 1, Livery.Grey, 3.4f);
            for (int s = -1; s <= 1; s += 2) FoeArt.Jet(root, new Vector3(s * 0.35f, 0f, -1.65f), 0.3f, 1f, new Color(0.7f, 0.95f, 0.5f));
            var pods = new Transform[2];
            for (int s = 0; s < 2; s++)
            {
                bool left = s == 0;
                float way = left ? -1f : 1f;
                Kitbash.Of("Bridge_TurretsArm").Fit(1.1f).Paint(Livery.Grey, FoeArt.Steel, 0f).Put(root, new Vector3(way * 0.75f, 0.05f, -0.35f), new Vector3(0f, way * 90f, 0f));
                Transform p = pods[s] = FoeArt.Joint(root, left ? "PodL" : "PodR", new Vector3(way * 1.3f, 0.1f, -0.3f));
                Kitbash.Of("Bridge_TurretRockets").Fill(0.95f, 0.95f, 1.35f).Paint(Livery.Grey, new Color(0.75f, 0.85f, 0.6f), 0f).Put(p, new Vector3(0f, 0.3f, 0.25f));
                Kitbash.Of("Cylinderical_Joint").Fit(0.55f).Paint(Livery.Grey, FoeArt.Steel, 0f).Put(p);
                for (int i = 0; i < 4; i++)
                    Kitbash.Of("NightAye_Missile").Fit(1.1f).Paint(Livery.Red, Color.white, 0f).Put(p, new Vector3((i % 2 - 0.5f) * 0.44f, 0.3f + (i / 2 - 0.5f) * 0.44f, 0.55f));
                Transform l = FoeArt.Lamp(p, left ? "LampL" : "LampR", new Vector3(0f, 0.86f, 0.75f), new Color(1f, 0.3f, 0.1f), 0.28f);
                FoeArt.Weld(p, l);
            }
            FoeArt.Weld(root, pods);
        }

        protected override void Rig() { podL = Find("PodL"); podR = Find("PodR"); lampL = Find("LampL"); lampR = Find("LampR"); }

        protected override IEnumerator Attack()
        {
            float round = UnityEngine.Random.value < 0.5f ? 0.3f : -0.3f;
            yield return Over(2.2f / Haste, k => A += round * Dt);
            yield return Turn();
            armed = true;
            for (int i = 0; i < 2; i++) AudioHub.I.Play(Sfx.Ping, 0.3f, 1.1f + 0.2f * i);
            yield return Over(0.7f, k => { raise = Tunnel.EaseOut(k); A += round * 0.4f * Dt; });
            for (int i = 0; i < 2; i++)
            {
                if (!Ship.Alive) break;
                bool left = i == 0;
                Transform pod = left ? podL : podR;
                Vector3 at = pod.position + pod.forward * 1.1f + pod.up * 0.3f;
                Missile.Launch(G, at, pod.forward + pod.up * 0.5f, 9.5f * Haste);
                if (left) kickL = 1f; else kickR = 1f;
                AudioHub.I.Play(Sfx.Roll, 0.4f, 1.7f);
                Effects.I.Muzzle(at, new Color(1f, 0.7f, 0.4f), 1.2f);
                yield return Wait(0.7f / Haste);
            }
            armed = false;
            yield return Over(0.8f, k => raise = 1f - Tunnel.EaseInOut(k));
        }

        protected override void Pose()
        {
            kickL = Mathf.MoveTowards(kickL, 0f, Dt * 3f);
            kickR = Mathf.MoveTowards(kickR, 0f, Dt * 3f);
            podL.localRotation = Quaternion.Euler(-38f * raise + 14f * kickL, -16f * raise, 0f);
            podR.localRotation = Quaternion.Euler(-38f * raise + 14f * kickR, 16f * raise, 0f);
            float lamp = armed && Mathf.Repeat(Life * 8f, 1f) < 0.55f ? 1.2f : 0.2f;
            lampL.localScale = lampR.localScale = Vector3.one * lamp;
        }
    }

    /// <summary>A slow missile that follows the ship round the ring until it is close. One shot stops it.</summary>
    public sealed class Missile : Hazard
    {
        const float Turning = 1.05f, Blind = 4.5f, Body = 0.35f;      // radians a second; the depth it stops turning at
        static readonly Color Flame = new Color(1f, 0.6f, 0.25f);

        Transform model, jet;
        float angle, speed, life, wake;
        Vector3 flung, was;

        public static void Launch(Game g, Vector3 at, Vector3 way, float speed)
        {
            var m = new GameObject("Missile").AddComponent<Missile>();
            m.transform.SetParent(g.HazardRoot, false);
            m.transform.position = m.was = at;
            m.angle = Tunnel.AngleOf(at);
            m.speed = speed;
            m.flung = at - Tunnel.Point(m.angle, at.z);
            m.model = Foes.Copy("missile", m.transform, Build);
            m.model.rotation = Quaternion.LookRotation(way);
            m.jet = m.model.Find(FoeArt.JetName);
            g.AddHazard(m);
        }

        static void Build(Transform root)
        {
            Kitbash.Of("SpaceExcalibur_Missile").Fit(1.5f).Paint(Livery.Red, Color.white, 0f).Put(root);
            for (int i = 0; i < 4; i++)
                Kitbash.Of("NightAye_WingMini").Fit(0.5f).Pivot(0f, -1f, 0f).Paint(Livery.Grey, FoeArt.Steel, 0f).Put(root, new Vector3(0f, 0f, -0.5f), new Vector3(0f, 0f, 45f + i * 90f));
            FoeArt.Jet(root, new Vector3(0f, 0f, -0.75f), 0.24f, 1.1f, Flame);
            FoeArt.Weld(root);
        }

        public override void Tick(float dt, Game game)
        {
            life += dt;
            float z = transform.position.z - speed * dt * Mathf.Clamp(life * 1.6f, 0.15f, 1f);
            PlayerShip ship = game.Player;
            if (z > Blind && ship.Alive) angle += Mathf.Clamp(Tunnel.Delta(angle, ship.Angle), -Turning * dt, Turning * dt);
            flung *= Mathf.Exp(-dt * 2.2f);
            // Thrown up out of its tube first, then onto the ring's cone.
            Vector3 at = Tunnel.Point(angle, z) + flung;
            transform.position = at;
            Vector3 way = at - was;
            // Into rock or a column, it goes up there (RSG-T185); not while it is still leaving its tube.
            if (life > 0.4f && StarGyre.Solid.Stops(was + Vector3.back * (Fixture.WorldPace * dt), at, transform, out Vector3 struck, out Vector3 face, out Transform on))
            {
                StarGyre.Solid.Struck(struck, face, on, Flame, 1.8f);
                Blow();
                return;
            }
            was = at;
            if (way.sqrMagnitude > 1e-6f) model.rotation = Quaternion.Slerp(model.rotation, Quaternion.LookRotation(way), 1f - Mathf.Exp(-dt * 8f));
            jet.localScale = new Vector3(1f, 1f, Random.Range(0.8f, 1.3f));
            wake -= dt;
            if (wake <= 0f) { wake = 0.04f; Vfx.I.Wake(at - model.forward * 0.9f, Flame * 0.7f, 0.6f); }
            if (ship.Alive && !ship.Shielded && Vector3.Distance(at, ship.Position) < Body + HullHalf) { game.PlayerMeets(at); Blow(); return; }
            if (z < -9f) Remove();
        }

        void Blow()
        {
            if (Dead) return;
            Vfx.I.Fireball(transform.position, 0.8f, Flame);
            Breakup.I.Wreck(model, transform.position, Vector3.back * 4f, 1f, 0.7f, 0.2f, 4);
            AudioHub.I.Play(Sfx.Boom, 0.4f, 1.5f);
            Remove();
        }

        public override bool Thrown => true;
        public override bool Threatens(float a, float within) => transform.position.z > -1.5f && transform.position.z < speed * Mathf.Min(within, 1.2f) && Mathf.Abs(Tunnel.Delta(a, angle)) < 0.2f;

        public override bool ShotHits(float a, float prevZ, float zz, Vector3 p, Vector3 q, int damage, Game game)
        {
            if (Tunnel.SegmentDistance(p, q, transform.position) > 0.65f) return false;
            game.AddScore(75, transform.position);
            Blow();
            return true;
        }
    }
}
