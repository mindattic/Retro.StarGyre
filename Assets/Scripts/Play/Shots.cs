using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Every projectile (RSG-T11). Player shots ride the cone of fire from the ring to the vanishing point, so a
    /// shot fired at angle a hits whatever sits at angle a at any depth; hits are swept along the shot's path each
    /// frame so fast shots can't skip through a target. Enemy shots fly in straight lines at points on the ring.
    /// </summary>
    public sealed class Shots : MonoBehaviour
    {
        sealed class PShot { public Transform T, Orb, Core, Halo, Trail; public float Angle, Z, Phase, MoteIn, Clear; public int Damage; public bool Plasma, Turn; }
        sealed class EShot { public Transform T; public Vector3 Pos, Vel; public float Size; }

        readonly List<PShot> player = new List<PShot>();
        readonly List<EShot> enemy = new List<EShot>();
        readonly Stack<PShot> pPool = new Stack<PShot>();
        readonly Stack<PShot> plasmaPool = new Stack<PShot>();
        readonly Stack<EShot> ePool = new Stack<EShot>();
        bool turn;
        Mesh pMesh, eMesh, plasmaMesh;
        Material pMat, eMat, eCoreMat, plasmaMat, plasmaCoreMat, plasmaTrailMat, plasmaHaloMat;
        static readonly Color SolidSpark = new Color(1f, 0.72f, 0.35f);
        static readonly Color PlasmaSpark = new Color(0.6f, 0.85f, 1f);

        // Plasma (RSG-T68): a ball wider than a bolt, so it also catches what sits just beside its line.
        const float PlasmaSpread = 0.09f;

        public int PlayerShotCount => player.Count;

        void Awake()
        {
            pMesh = MeshKit.Octa(0.08f, 0.08f, 0.85f);     // a needle: no square ends (RSG-T99)
            eMesh = MeshKit.Octa(0.3f, 0.3f, 0.3f);
            pMat = Look.Glow(Look.PlayerShot, 3.2f);
            eMat = Look.Glow(Look.EnemyShot, 2.6f);
            eCoreMat = Look.Glow(Color.white, 2.4f);
            plasmaMesh = MeshKit.Ico(0.62f, 0);       // big flat facets that flash as it spins, Star Fox style (RSG-T100)
            plasmaHaloMat = Look.Halo(new Color(0.12f, 0.4f, 1f), 1.5f);
            plasmaMat = Look.Glow(new Color(0.1f, 0.38f, 1f), 1.9f);
            plasmaCoreMat = Look.Glow(new Color(0.75f, 0.92f, 1f), 1.8f);
            plasmaTrailMat = Look.Glow(new Color(0.12f, 0.45f, 1f), 1.5f);
        }

        /// <summary>A plasma ball (RSG-T68): the top gun's big blue-white shot, one of a staggered pair (RSG-T96).
        /// Modelled on Star Fox's plasma cannon (RSG-T100): a faceted orb spinning along its flight, a white-hot core
        /// burning through it, a soft halo, and energy crackling off it.</summary>
        public void FirePlasma(float angle, int damage)
        {
            if (player.Count > 60) return;
            PShot s = plasmaPool.Count > 0 ? plasmaPool.Pop() : null;
            if (s == null)
            {
                var go = new GameObject("Plasma");
                go.transform.SetParent(transform, false);
                Transform orb = MeshKit.Child(go.transform, "Orb", plasmaMesh, plasmaMat, Vector3.zero, Vector3.zero).transform;
                Transform halo = MeshKit.Child(go.transform, "Halo", Look.HaloCard, plasmaHaloMat, new Vector3(0f, 0f, -0.75f), Vector3.zero).transform;
                Transform core = MeshKit.Child(go.transform, "Core", MeshKit.Octa(0.34f, 0.34f, 0.34f), plasmaCoreMat, new Vector3(0f, 0f, -0.62f), Vector3.zero).transform;
                // A short comet tail behind the ball (RSG-T78): two stretched glows on a holder that grows in as it leaves the gun.
                Transform trail = new GameObject("Trail").transform;
                trail.SetParent(go.transform, false);
                MeshKit.Child(trail, "Tail A", MeshKit.Octa(0.48f, 0.48f, 1.1f), plasmaTrailMat, new Vector3(0f, 0f, -0.6f), Vector3.zero);
                MeshKit.Child(trail, "Tail B", MeshKit.Octa(0.3f, 0.3f, 2.1f), plasmaTrailMat, new Vector3(0f, 0f, -1.2f), Vector3.zero);
                s = new PShot { T = go.transform, Orb = orb, Core = core, Halo = halo, Trail = trail, Plasma = true };
            }
            s.Phase = Random.Range(0f, 6.28f);
            s.Trail.localScale = new Vector3(1f, 1f, 0.01f);
            s.T.gameObject.SetActive(true);
            s.Angle = angle;
            s.Z = s.Clear = 0.6f;
            s.Damage = damage;
            s.Turn = turn = !turn;
            Orient(s);
            player.Add(s);
        }

        public void FirePlayer(float angle, int damage)
        {
            if (player.Count > 60) return;
            PShot s = pPool.Count > 0 ? pPool.Pop() : new PShot { T = MeshKit.Make("Shot", pMesh, pMat, transform).transform };
            s.T.gameObject.SetActive(true);
            s.Angle = angle;
            s.Z = s.Clear = 0.6f;
            s.Damage = damage;
            s.Turn = turn = !turn;
            Orient(s);
            player.Add(s);
        }

        public void FireEnemy(Vector3 from, float targetAngle, float speed, float size = 1f)
        {
            Vector3 target = Tunnel.Ring(targetAngle) * 1.04f;
            target.z = -1f;
            FireEnemyAt(from, target, speed, size);
        }

        public void FireEnemyAt(Vector3 from, Vector3 target, float speed, float size = 1f)
        {
            EShot s = ePool.Count > 0 ? ePool.Pop() : null;
            if (s == null)
            {
                GameObject go = MeshKit.Make("EnemyShot", eMesh, eMat, transform);
                MeshKit.Child(go.transform, "Core", MeshKit.Octa(0.14f, 0.14f, 0.14f), eCoreMat, Vector3.zero, Vector3.zero);
                s = new EShot { T = go.transform };
            }
            s.T.gameObject.SetActive(true);
            s.Pos = from;
            s.Vel = (target - from).normalized * speed;
            s.Size = size;
            s.T.position = from;
            s.T.localScale = Vector3.one * size;
            enemy.Add(s);
        }

        public void ClearEnemyShots()
        {
            foreach (EShot s in enemy) { s.T.gameObject.SetActive(false); ePool.Push(s); }
            enemy.Clear();
        }

        public void ClearAll()
        {
            ClearEnemyShots();
            foreach (PShot s in player) { s.T.gameObject.SetActive(false); (s.Plasma ? plasmaPool : pPool).Push(s); }
            player.Clear();
        }

        static void Orient(PShot s)
        {
            Vector3 p = Tunnel.Point(s.Angle, s.Z);
            Vector3 ahead = Tunnel.Point(s.Angle, s.Z + 1f);
            s.T.position = p;
            s.T.rotation = Quaternion.LookRotation(ahead - p, Vector3.up);
        }

        public void Tick(float dt, Game game)
        {
            float speed = Tuning.D.shotSpeed;
            for (int i = player.Count - 1; i >= 0; i--)
            {
                PShot s = player[i];
                float prevZ = s.Z;
                s.Z += speed * dt;
                Vector3 a = Tunnel.Point(s.Angle, prevZ), b = Tunnel.Point(s.Angle, s.Z);
                bool spent = s.Z > Tunnel.FarZ - 4f || game.ResolvePlayerShot(s.Angle, prevZ, s.Z, a, b, s.Damage);
                if (!spent && s.Plasma)
                {
                    // The ball's width: try just either side of its line too.
                    float l = s.Angle - PlasmaSpread, r = s.Angle + PlasmaSpread;
                    spent = game.ResolvePlayerShot(l, prevZ, s.Z, Tunnel.Point(l, prevZ), Tunnel.Point(l, s.Z), s.Damage)
                         || game.ResolvePlayerShot(r, prevZ, s.Z, Tunnel.Point(r, prevZ), Tunnel.Point(r, s.Z), s.Damage);
                }
                if (!spent && (s.Turn = !s.Turn))
                {
                    // Rock, columns, hulls: a shot ends where the scenery begins (RSG-T185). Each is tried every other frame,
                    // over all it has covered since, and a little on for what the scenery itself has moved.
                    Vector3 from = Tunnel.Point(s.Angle, s.Clear), to = Tunnel.Point(s.Angle, Mathf.Min(s.Z + 1f, Tunnel.FarZ));
                    s.Clear = s.Z;
                    if (Solid.Hit(from, to, out Vector3 at, out Vector3 face, out Transform on))
                    {
                        Vfx.I.Impact(at, s.Plasma);
                        Effects.I.Sparks(at + face * 0.2f, SolidSpark, s.Plasma ? 6 : 3);
                        Solid.Scorch(at, face, on, s.Plasma ? 2.3f : 1.1f);
                        s.Z = Tunnel.FarZ;      // spent, and its own hit already shown
                        spent = true;
                    }
                }
                if (spent)
                {
                    // Hit sparks at the impact in the shot's colour (RSG-T78): the middle of this frame's sweep is
                    // closer to the target than its far end. A shot that just ran out of tunnel makes none.
                    if (s.Z <= Tunnel.FarZ - 4f) 
                    {
                        Vector3 at = (a + b) * 0.5f;
                        Vfx.I.Impact(at, s.Plasma);
                        if (s.Plasma) Effects.I.Shock(at, PlasmaSpark, 0.28f);
                    }
                    s.T.gameObject.SetActive(false);
                    (s.Plasma ? plasmaPool : pPool).Push(s);
                    player[i] = player[player.Count - 1];
                    player.RemoveAt(player.Count - 1);
                    continue;
                }
                Orient(s);
                if (s.Plasma)
                {
                    s.Orb.localRotation = Quaternion.Euler(s.Phase * 57f + Time.time * 300f, 0f, Time.time * 900f);
                    s.Orb.localScale = new Vector3(1f, 1f, 1.25f) * (1f + Mathf.Sin(s.Z * 0.9f) * 0.12f);
                    s.Halo.localScale = Vector3.one * (3.3f + 0.5f * Mathf.Sin(Time.time * 31f + s.Phase));
                    s.MoteIn -= dt;
                    if (s.MoteIn <= 0f) { s.MoteIn = 0.03f; Vfx.I.PlasmaMote(s.T.position); }
                    // RSG-T78: the white core throbs fast inside the ball, and the tail stretches out behind it.
                    s.Core.localScale = Vector3.one * (1f + 0.4f * Mathf.Sin(Time.time * 42f + s.Phase));
                    s.Trail.localScale = new Vector3(1f, 1f, Mathf.Clamp((s.Z - 0.6f) / 3f, 0.01f, 1f));
                }
            }

            PlayerShip ship = game.Player;
            for (int i = enemy.Count - 1; i >= 0; i--)
            {
                EShot s = enemy[i];
                s.Pos += s.Vel * dt;
                s.T.position = s.Pos;
                s.T.Rotate(0f, 0f, 540f * dt, Space.Self);
                bool gone = s.Pos.z < -4f || s.Pos.magnitude > 60f;
                if (!gone && ship.Alive && Mathf.Abs(s.Pos.z - ship.Position.z) < 1.4f
                    && Vector3.Distance(s.Pos, ship.Position) < 0.55f + 0.25f * s.Size)
                {
                    // A hit that kills clears every enemy shot, this list included, so stop walking it then.
                    if (!ship.Invulnerable) { game.PlayerHit(); if (!ship.Alive) return; gone = true; }      // the shield stopped it
                }
                if (gone)
                {
                    s.T.gameObject.SetActive(false);
                    ePool.Push(s);
                    enemy[i] = enemy[enemy.Count - 1];
                    enemy.RemoveAt(enemy.Count - 1);
                }
            }
        }
    }
}
