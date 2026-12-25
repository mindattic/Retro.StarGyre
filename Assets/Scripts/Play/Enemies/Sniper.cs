using System.Collections;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// The Sniper (RSG-T250): a thin hull behind a rifle twice its length, sitting far down the course where the haze nearly hides it. A
    /// glint off its scope, a hair-thin line that follows you and then stops, and one round so fast it is only a streak. Move off the line
    /// when it stops. It is a long shot, but it can be hit from the ring, and one hit is enough.
    /// </summary>
    public sealed class Sniper : LairStyle, ILurk
    {
        const float Post = 58f, Spot = 0.17f;       // how far off it sits; radians its mark takes to each side
        static readonly Color Sight = new Color(1f, 0.22f, 0.3f);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() => Foes.Add<Sniper>("Sniper", new Foe { Hp = 1, Points = 600, Radius = 1.3f, HoldZ = Post, Near = 40f, Color = new Color(1f, 0.45f, 0.5f) });

        Transform rifle, bolt, vaneL, vaneR, scope;
        LiveLine line;
        RingMark spot;
        float ready, kick, glint;

        protected override void Build(Transform root)
        {
            FoeArt.Ship(root, "LightFox", 2, Livery.Grey, 4.2f);
            FoeArt.Jet(root, new Vector3(0f, 0f, -2.1f), 0.35f, 1f, new Color(1f, 0.5f, 0.45f));
            Transform r = FoeArt.Joint(root, "Rifle", new Vector3(0f, -0.7f, 0.2f));
            Kitbash.Of("Bridge_TurretRotator").Fit(0.75f).Paint(Livery.Grey, FoeArt.Steel, 0f).Put(r, new Vector3(0f, 0.15f, 0f));
            Kitbash.Of("GalacticLeopard_Parts_Gun").Fit(3.4f).Pivot(0f, 0f, -0.7f).Paint(Livery.Grey, FoeArt.Steel, 0f).Put(r);
            Transform b = FoeArt.Joint(r, "Bolt", new Vector3(0f, 0f, 2.4f));
            Kitbash.Of("CosmicShark_Weapon").Fill(0.26f, 0.26f, 3.6f).Pivot(0f, 0f, -1f).Paint(Livery.Grey, new Color(0.6f, 0.62f, 0.66f), 0f).Put(b);
            Kitbash.Of("StarSparrow_Thruster").Fit(0.5f).Paint(Livery.Grey, FoeArt.Steel, 0f).Put(b, new Vector3(0f, 0f, 3.5f));
            FoeArt.Weld(b);
            Kitbash.Of("CraizanStar_Detector").Fit(1.1f).Paint(Livery.Grey, FoeArt.Steel, 0f).Put(r, new Vector3(0f, 0.55f, 0.6f));
            Transform g = FoeArt.Joint(r, "Scope", new Vector3(0f, 0.55f, 1.25f));
            MeshKit.Child(g, "Star", MeshKit.Star(4, 1f, 0.045f, 0.02f), Look.Glow(new Color(1f, 0.9f, 0.85f), 5f), Vector3.zero, Vector3.zero);
            FoeArt.Weld(r, b, g);
            var vanes = new Transform[2];
            for (int s = 0; s < 2; s++)
            {
                bool left = s == 0;
                Transform v = vanes[s] = FoeArt.Joint(root, left ? "VaneL" : "VaneR", new Vector3(left ? -0.45f : 0.45f, -0.1f, -0.7f));
                Kitbash.Of("MeteorMantis_Body").Fill(0.3f, 0.5f, 1.5f).Pivot(0f, 0f, -1f).Mirror(left).Paint(Livery.Grey, FoeArt.Steel, 0f).Put(v);
                Kitbash.Of("Bridge_SolarRectangle").Fill(1.1f, 0.08f, 2.6f).Pivot(0f, 0f, -1f).Paint(Livery.Grey, new Color(0.4f, 0.32f, 0.36f), 0f).Put(v, new Vector3(0f, 0f, 1.3f));
                FoeArt.Weld(v);
            }
            FoeArt.Weld(root, r, vanes[0], vanes[1]);
        }

        protected override void Rig()
        {
            rifle = Find("Rifle"); bolt = Find("Bolt"); vaneL = Find("VaneL"); vaneR = Find("VaneR"); scope = Find("Scope");
            Tilt = 3f; Agility = 4f;
        }

        protected override IEnumerator Attack()
        {
            if (Fresh()) A = Ship.Angle + Random.Range(1f, 2.4f) * (Index % 2 == 0 ? 1f : -1f);
            // A new post after every shot.
            float a0 = A, to = Tunnel.Delta(a0, Ship.Angle + Random.Range(-1.3f, 1.3f));
            yield return Over(1.7f / Haste, k => { A = a0 + to * Tunnel.EaseInOut(k); Z = Mathf.MoveTowards(Z, Post, Dt * 25f); Throttle = 1.2f * (1f - k); ready = Mathf.MoveTowards(ready, 0f, Dt * 2f); });
            yield return Turn();
            for (int i = 0; i < 2; i++)
            {
                glint = 1f;
                AudioHub.I.Play(Sfx.Ping, 0.3f, 1.9f);
                yield return Over(0.28f, k => ready = 0.5f * (i + k));
            }
            Ask(ref line, Sight);
            Ask(ref spot);
            float aim = Ship.Angle;
            yield return Over(1.05f / Haste, k =>
            {
                aim += Mathf.Clamp(Tunnel.Delta(aim, Ship.Angle), -2.4f * Dt, 2.4f * Dt);
                Track(aim, 0.12f);
                Draw(aim, 0.6f * k);
            });
            AudioHub.I.Play(Sfx.Select, 0.4f, 1.8f);
            glint = 0.7f;
            yield return Over(0.5f, k => { Draw(aim, 0.7f + 0.3f * k); spot.Show(aim - Spot, aim + Spot, 0.4f + 0.6f * k); });
            Off(line);
            kick = 1f;
            AudioHub.I.Play(Sfx.Boom, 0.55f, 2.2f);
            Effects.I.Muzzle(Muzzle, Sight, 3f);
            SniperRound.Fire(G, Muzzle, Beyond(Muzzle, aim, 20f));
            yield return Wait(0.3f);
            Off(spot);
            yield return Wait(0.6f);
        }

        Vector3 Muzzle => bolt.position + bolt.forward * 3.6f;
        void Draw(float aim, float k) { line.Lay(Muzzle, Beyond(Muzzle, aim, 6f)); line.Warn(k); }

        protected override void Pose()
        {
            kick = Mathf.MoveTowards(kick, 0f, Dt * 1.6f);
            glint = Mathf.MoveTowards(glint, 0f, Dt * 3.5f);
            rifle.localRotation = Quaternion.Euler(Mathf.Lerp(24f, 0f, ready) - Tilt - 7f * kick, 0f, 0f);
            bolt.localPosition = new Vector3(0f, 0f, Mathf.Lerp(0.9f, 2.4f, ready) - 0.9f * kick);
            float spread = Mathf.Lerp(150f, 98f, ready);
            vaneL.localRotation = Quaternion.Euler(0f, -spread, 12f * kick);
            vaneR.localRotation = Quaternion.Euler(0f, spread, -12f * kick);
            scope.rotation = Quaternion.Euler(0f, 0f, 45f * glint);
            scope.localScale = Vector3.one * (glint * 4.5f);        // it has to carry the length of the course
        }
    }

    /// <summary>The Sniper's round. It covers metres in a frame, so it is judged along all it has passed and not where it is.</summary>
    public sealed class SniperRound : Hazard
    {
        const float Speed = 230f, Half = 0.3f, HalfShip = 0.9f;

        Vector3 from, way;
        float far, gone;

        internal static void Fire(Game g, Vector3 from, Vector3 to)
        {
            var r = new GameObject("Sniper round").AddComponent<SniperRound>();
            r.transform.SetParent(g.HazardRoot, false);
            r.from = from;
            r.far = Vector3.Distance(from, to);
            r.way = (to - from) / r.far;
            r.transform.SetPositionAndRotation(from, Quaternion.LookRotation(r.way));
            Lair.Bolt(r.transform, Vector3.zero, 1f).localScale = new Vector3(1.5f, 1.5f, 6f);       // the shot everyone fires, drawn out into a streak
            g.AddHazard(r);
        }

        public override void Tick(float dt, Game game)
        {
            Vector3 was = transform.position;
            gone += Speed * dt;
            Vector3 now = transform.position = from + way * Mathf.Min(gone, far);
            if (game.Player.Alive && Tunnel.SegmentDistance(was, now, game.Player.Position) < Half + 0.35f) game.PlayerHit();
            if (gone >= far && !Dead) Remove();
        }

        public override bool Thrown => true;
        public override bool Threatens(float angle, float within) => Tunnel.SegmentDistance(transform.position, from + way * far, Tunnel.Ring(angle)) < Half + HalfShip;
        public override bool ShotHits(float angle, float prevZ, float z, Vector3 a, Vector3 b, int damage, Game game) => false;
    }
}
