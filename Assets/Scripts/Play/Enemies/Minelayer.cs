using System.Collections;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// The Minelayer (RSG-T249): a heavy freighter hull with a turning rack of mines under a pair of bay doors. It runs right across
    /// in front of the ring, dropping a mine every so often. They drift in, put out their spikes, hang on the ring for a while and then
    /// let go: pick a gap, or shoot one out of the way as it comes.
    /// </summary>
    public sealed class Minelayer : AttackStyle
    {
        const int Drops = 5;
        const float Swathe = 3.3f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() => Foes.Add<Minelayer>("Minelayer", new Foe { Hp = 5, Points = 450, Radius = 1.25f, HoldZ = 15f, Near = 9f, Big = true, Color = new Color(1f, 0.7f, 0.25f) });

        Transform rack, doorL, doorR, lamp;
        float open, turned;

        protected override void Build(Transform root)
        {
            FoeArt.Ship(root, "ForceBadger", 2, Livery.Grey, 3.6f);
            for (int s = -1; s <= 1; s += 2) FoeArt.Jet(root, new Vector3(s * 0.5f, 0.1f, -1.8f), 0.36f, 1.2f, new Color(1f, 0.65f, 0.25f));
            for (int s = -1; s <= 1; s += 2) Kitbash.Of("Storage_ConnectorBar").Tall(1.5f).Paint(Livery.Grey, FoeArt.Steel, 0f).Put(root, new Vector3(s * 0.75f, -0.75f, -0.2f));
            Kitbash.Of("Storage_Cap").Fill(1.9f, 0.45f, 2.3f).Paint(Livery.Grey, new Color(0.5f, 0.42f, 0.25f), 0f).Put(root, new Vector3(0f, -0.5f, -0.2f));

            Transform r = FoeArt.Joint(root, "Rack", new Vector3(0f, -1.25f, -0.1f));
            Kitbash.Of("Cylinderical_Connector").Fill(0.4f, 0.4f, 2f).Paint(Livery.Grey, FoeArt.Steel, 0f).Put(r);
            for (int i = 0; i < 5; i++)
            {
                float a = i * Tunnel.TwoPi / 5f;
                MeshKit.Child(r, "Mine", MineBody, MineSkin, new Vector3(Mathf.Cos(a) * 0.5f, Mathf.Sin(a) * 0.5f, 0.35f), Vector3.zero, 0.62f);
                MeshKit.Child(r, "Mine", MineBody, MineSkin, new Vector3(Mathf.Cos(a) * 0.5f, Mathf.Sin(a) * 0.5f, -0.45f), Vector3.zero, 0.62f);
            }
            FoeArt.Weld(r);
            var doors = new Transform[2];
            for (int s = 0; s < 2; s++)
            {
                Transform d = doors[s] = FoeArt.Joint(root, s == 0 ? "DoorL" : "DoorR", new Vector3(s == 0 ? -0.95f : 0.95f, -0.6f, -0.1f));
                float way = s == 0 ? 1f : -1f;
                Leaf("minelayer door" + s, 0f, 0.9f, Skins.Of(Surface.Plate, new Color(0.13f, 0.125f, 0.12f), 3f));
                Leaf("minelayer lip" + s, 0.9f, 1f, Skins.Of(Surface.Hazard, new Color(0.34f, 0.28f, 0.13f), 0.7f));
                void Leaf(string key, float from, float to, Material skin)
                {
                    Mesh m = Foundry.Sheet(key, 5, 1, (u, v) =>
                    {
                        float k = Mathf.Lerp(from, to, u);
                        return new Vector3(way * 0.95f * Mathf.Sin(k * 1.5f), -0.625f * Mathf.Sin(k * 1.5f) - 0.75f * k, Mathf.Lerp(-1.05f, 1.05f, v));
                    }, (u, v) => 0.06f);
                    MeshKit.Child(d, "Leaf", m, skin, Vector3.zero, Vector3.zero);
                }
            }
            Transform l = FoeArt.Lamp(root, "Lamp", new Vector3(0f, -0.35f, 1.35f), new Color(1f, 0.55f, 0.1f), 0.3f);
            FoeArt.Weld(root, r, doors[0], doors[1], l);
            FoeArt.Weld(doors[0]);
            FoeArt.Weld(doors[1]);
        }

        internal static Mesh MineBody => Foundry.Lathe("mine body", 9, new Vector2(-0.42f, 0f), new Vector2(-0.4f, 0.2f), new Vector2(-0.14f, 0.44f), new Vector2(-0.06f, 0.38f),
            new Vector2(0.06f, 0.38f), new Vector2(0.14f, 0.44f), new Vector2(0.4f, 0.2f), new Vector2(0.42f, 0f));
        internal static Material MineSkin => Skins.Of(Surface.Plate, new Color(0.3f, 0.27f, 0.24f), 0.7f);

        protected override void Rig() { rack = Find("Rack"); doorL = Find("DoorL"); doorR = Find("DoorR"); lamp = Find("Lamp"); }

        protected override IEnumerator Attack()
        {
            yield return Over(1.6f / Haste, k => { A += 0.25f * Dt; open = Mathf.MoveTowards(open, 0f, Dt * 1.6f); Throttle = 0.5f; });
            yield return Turn();
            AudioHub.I.Play(Sfx.Warning, 0.25f, 0.8f);
            float way = Tunnel.Delta(A, Ship.Angle) >= 0f ? 1f : -1f;
            yield return Over(0.7f, k => { open = Tunnel.EaseOut(k); A -= way * 0.35f * Dt; Throttle = 0.5f + 1.2f * k; });
            float from = A;
            int dropped = 0;
            yield return Over(3.2f / Haste, k =>
            {
                A = from + way * Swathe * k;
                if (dropped >= Drops || k < (dropped + 0.6f) / Drops) return;
                dropped++;
                turned += 72f;
                Mine.Drop(G, rack.position, A, 9f * Haste);
                AudioHub.I.Play(Sfx.Hit, 0.35f, 0.6f);
            });
        }

        protected override void Pose()
        {
            rack.localRotation = Quaternion.Slerp(rack.localRotation, Quaternion.Euler(0f, 0f, turned), 1f - Mathf.Exp(-Dt * 9f));
            doorL.localRotation = Quaternion.Euler(0f, 0f, -105f * open);
            doorR.localRotation = Quaternion.Euler(0f, 0f, 105f * open);
            lamp.localScale = Vector3.one * (open > 0.05f && Mathf.Repeat(Life * 5f, 1f) < 0.5f ? 1f : 0.25f);
        }
    }

    /// <summary>A mine: a dud until its spikes are out, then it goes off against a ship or a shot.</summary>
    public sealed class Mine : Hazard
    {
        const float ArmAfter = 0.9f, Hang = 2.4f, Body = 0.5f;
        static readonly Color Lit = new Color(1f, 0.22f, 0.08f);

        Transform model, spikes, lamp;
        float angle, z, from, speed, life, hung;
        Vector3 start;

        public static void Drop(Game g, Vector3 at, float angle, float speed)
        {
            var m = new GameObject("Mine").AddComponent<Mine>();
            m.transform.SetParent(g.HazardRoot, false);
            m.transform.position = m.start = at;
            m.angle = angle; m.z = m.from = at.z; m.speed = speed;
            m.model = Foes.Copy("mine", m.transform, Build);
            m.model.rotation = Random.rotation;
            m.spikes = m.model.Find("Spikes");
            m.lamp = m.model.Find("Lamp");
            g.AddHazard(m);
        }

        static void Build(Transform root)
        {
            MeshKit.Child(root, "Body", Minelayer.MineBody, Minelayer.MineSkin, Vector3.zero, Vector3.zero, 1.1f);
            Transform s = FoeArt.Joint(root, "Spikes", Vector3.zero);
            for (int i = 0; i < 8; i++)
            {
                float a = i * Tunnel.TwoPi / 8f;
                Vector3 way = new Vector3(Mathf.Cos(a), Mathf.Sin(a), i % 2 == 0 ? 0.65f : -0.65f).normalized;
                Transform p = MeshKit.Child(s, "Spike", MeshKit.Pyramid(4, 0.07f, 0.42f), Skins.Of(Surface.Plate, FoeArt.Steel, 0.5f), way * 0.38f, Vector3.zero).transform;
                p.localRotation = Quaternion.FromToRotation(Vector3.up, way);
            }
            FoeArt.Weld(s);
            FoeArt.Lamp(root, "Lamp", Vector3.zero, Lit, 0.75f).GetChild(0).localScale = new Vector3(0.98f, 0.98f, 0.12f);     // a red seam round its waist
        }

        bool Armed => life > ArmAfter;

        public override void Tick(float dt, Game game)
        {
            life += dt;
            if (z > 0f) z = Mathf.Max(0f, z - speed * dt * Mathf.Clamp(0.35f + z / 7f, 0.35f, 1f));
            else if ((hung += dt) > Hang) { z -= 16f * dt * (hung - Hang + 0.2f); if (z < -9f) { Remove(); return; } }
            transform.position = Vector3.Lerp(start, Tunnel.Point(angle, z), Tunnel.EaseOut(life / 0.6f));
            model.Rotate(35f * dt, 50f * dt, 0f, Space.World);
            spikes.localScale = Vector3.one * Mathf.Lerp(0.5f, 1.25f, Tunnel.EaseOut((life - ArmAfter + 0.25f) / 0.25f));
            float blink = Armed ? 1f : Mathf.Repeat(life * 7f, 1f) < 0.4f ? 0.9f : 0f;
            lamp.localScale = Vector3.one * blink;
            PlayerShip ship = game.Player;
            if (Armed && ship.Alive && !ship.Shielded && Vector3.Distance(transform.position, ship.Position) < Body + HullHalf * 0.8f) { game.PlayerMeets(transform.position); Blow(); }
        }

        void Blow()
        {
            if (Dead) return;
            Vfx.I.Fireball(transform.position, 0.9f, Lit);
            Breakup.I.Wreck(model, transform.position, Vector3.zero, 1f, 0.8f, 0.2f, 5);
            AudioHub.I.Play(Sfx.Boom, 0.45f, 1.3f);
            Remove();
        }

        public override bool Thrown => true;
        public override bool Threatens(float a, float within) => z > -1.5f && z < speed * within && Mathf.Abs(Tunnel.Delta(a, angle)) < 0.17f;

        public override bool ShotHits(float a, float prevZ, float zz, Vector3 p, Vector3 q, int damage, Game game)
        {
            if (Tunnel.SegmentDistance(p, q, transform.position) > Body + 0.2f) return false;
            game.AddScore(50, transform.position);
            Blow();
            return true;
        }
    }
}
