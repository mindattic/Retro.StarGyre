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
        sealed class PShot { public Transform T; public float Angle, Z; public int Damage; }
        sealed class EShot { public Transform T; public Vector3 Pos, Vel; public float Size; }

        readonly List<PShot> player = new List<PShot>();
        readonly List<EShot> enemy = new List<EShot>();
        readonly Stack<PShot> pPool = new Stack<PShot>();
        readonly Stack<EShot> ePool = new Stack<EShot>();
        Mesh pMesh, eMesh;
        Material pMat, eMat, eCoreMat;

        public int PlayerShotCount => player.Count;

        void Awake()
        {
            pMesh = MeshKit.Box(new Vector3(0.09f, 0.09f, 1.3f));
            eMesh = MeshKit.Octa(0.3f, 0.3f, 0.3f);
            pMat = Look.Glow(Look.PlayerShot, 3.2f);
            eMat = Look.Glow(Look.EnemyShot, 2.6f);
            eCoreMat = Look.Glow(Color.white, 2.4f);
        }

        public void FirePlayer(float angle, int damage)
        {
            if (player.Count > 60) return;
            PShot s = pPool.Count > 0 ? pPool.Pop() : new PShot { T = MeshKit.Make("Shot", pMesh, pMat, transform).transform };
            s.T.gameObject.SetActive(true);
            s.Angle = angle;
            s.Z = 0.6f;
            s.Damage = damage;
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
            foreach (PShot s in player) { s.T.gameObject.SetActive(false); pPool.Push(s); }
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
                if (spent)
                {
                    s.T.gameObject.SetActive(false);
                    pPool.Push(s);
                    player[i] = player[player.Count - 1];
                    player.RemoveAt(player.Count - 1);
                    continue;
                }
                Orient(s);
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
                    // PlayerHit clears every enemy shot, this list included, so stop walking it.
                    if (!ship.Invulnerable) { game.PlayerHit(); return; }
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
