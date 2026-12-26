using System.Collections;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// The Seeder (RSG-T312): a low bomber with a long belly rack that throws seven charges round two thirds of the ring, clamped just outside
    /// it, each marked and each with its own fuse. They go off one after another in the order they were laid. Start in the clear stretch, or
    /// follow the blasts round: where one has gone off is safe. Shoot the Seeder and what hasn't gone off never will.
    /// </summary>
    public sealed class Seeder : RoverStyle
    {
        const int Count = 7;
        const float Apart = 0.6f, First = 1.9f, Then = 0.34f;
        static readonly Color Fuse = new Color(1f, 0.6f, 0.2f);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() => Foes.Add<Seeder>("Seeder", new Foe { Hp = 6, Points = 650, Radius = 1.3f, HoldZ = 14f, Near = 9f, Big = true, Color = Fuse });

        readonly TimedCharge[] charges = new TimedCharge[Count];
        Transform rack, flapL, flapR;
        float open, fed;

        protected override void Build(Transform root)
        {
            FoeArt.Ship(root, "ForceBadger", 6, Livery.Red, 3.9f);
            for (int s = -1; s <= 1; s += 2) FoeArt.Jet(root, new Vector3(s * 0.6f, 0f, -1.95f), 0.4f, 1.3f, Fuse);
            Transform r = FoeArt.Joint(root, "Rack", new Vector3(0f, -0.75f, 0f));
            Kitbash.Of("HyperFalcon_Tracks").Fill(0.9f, 0.3f, 3f).Paint(Livery.Grey, FoeArt.Steel, 0f).Put(r);
            for (int i = 0; i < 5; i++) TimedCharge.Shape(r, new Vector3(0f, -0.3f, 1.1f - 0.55f * i), 0.62f);
            FoeArt.Weld(r);
            var flaps = new Transform[2];
            // Side walls of the bay, with a door hinged along the foot of each.
            for (int s = -1; s <= 1; s += 2) Kitbash.Of("SpaceExcalibur_Armor_01").Fill(0.16f, 1.05f, 3.1f).Mirror(s < 0).Paint(Livery.Red, new Color(0.7f, 0.65f, 0.6f), 0f).Put(root, new Vector3(s * 0.68f, -0.85f, 0f));
            for (int s = 0; s < 2; s++)
            {
                bool left = s == 0;
                Transform f = flaps[s] = FoeArt.Joint(root, left ? "FlapL" : "FlapR", new Vector3(left ? -0.62f : 0.62f, -1.35f, 0f));
                Kitbash.Of("SpaceExcalibur_Armor_02").Fill(0.62f, 0.2f, 3f).Pivot(left ? -1f : 1f, 0f, 0f).Mirror(left).Paint(Livery.Red, new Color(0.8f, 0.75f, 0.7f), 0f).Put(f);
                Kitbash.Of("Storage_Hinge").Fit(0.3f).Paint(Livery.Grey, FoeArt.Steel, 0f).Put(f);
                FoeArt.Weld(f);
            }
            FoeArt.Weld(root, r, flaps[0], flaps[1]);
        }

        protected override void Rig() { rack = Find("Rack"); flapL = Find("FlapL"); flapR = Find("FlapR"); Agility = 5f; }

        protected override IEnumerator Attack()
        {
            yield return Over(2.4f / Haste, k => { A += 0.3f * Dt; Z = MoveHome(); });
            yield return Room();
            yield return Turn(1.6f);
            if (!Clear) { yield return Plain(rack, Fuse, 3); yield break; }
            RingClaim.Take(0.6f + Count * 0.17f + First + Count * Then);
            AudioHub.I.Play(Sfx.Warning, 0.35f, 0.7f);
            float way = Random.value < 0.5f ? 1f : -1f, start = Ship.Angle + way * 0.35f, from = A;
            yield return Over(0.6f, k => { open = Tunnel.EaseOut(k); A = from + Tunnel.Delta(from, start) * Tunnel.EaseInOut(k); });
            for (int i = 0; i < Count; i++)
            {
                float at = start + way * Apart * i;
                if (charges[i] == null || charges[i].Dead) charges[i] = TimedCharge.Create(G, E, Fuse);
                charges[i].Throw(rack.position, at, First + (Then - 0.17f) * i);     // the throw itself takes up the rest of the step
                fed += 1f;
                AudioHub.I.Play(Sfx.Hit, 0.3f, 0.8f + 0.05f * i);
                yield return Over(0.17f, k => { A = at + way * Apart * k; Throttle = 1.8f; });
            }
            yield return Over(0.6f, k => { open = 1f - k; Throttle = 0.6f; });
            // It waits for the last of them.
            yield return Over(First + Count * Then - 0.8f, k => { A += way * 0.25f * Dt; Z = MoveHome(); });
        }

        float MoveHome() => Mathf.MoveTowards(Z, E.SlotZ + 1.2f * Mathf.Sin(Life * 1.1f), Dt * 4f);

        protected override void Pose()
        {
            float slide = Mathf.Repeat(fed, 1f);
            fed = Mathf.MoveTowards(fed, Mathf.Floor(fed), Dt * 6f);
            rack.localPosition = new Vector3(0f, -0.75f - 0.4f * open, 0.55f * slide);
            flapL.localRotation = Quaternion.Euler(0f, 0f, -108f * open);
            flapR.localRotation = Quaternion.Euler(0f, 0f, 108f * open);
        }

        protected override void Ended()
        {
            foreach (TimedCharge c in charges) if (c != null && !c.Dead) c.Fizzle();
            base.Ended();
        }
    }

    /// <summary>One of the Seeder's charges, used again each time: thrown, clamped, counting, gone.</summary>
    public sealed class TimedCharge : Hazard
    {
        const float Flight = 0.55f, Arc = 0.26f, Off = 1.3f;       // Off: how far out it clamps, in ring radii, well clear of a ship

        Enemy owner;
        RingMark mark;
        Transform model, lamp;
        Color color;
        Vector3 from;
        float angle, fuse, life;
        bool live;

        internal static TimedCharge Create(Game g, Enemy owner, Color color)
        {
            var c = new GameObject("Timed charge").AddComponent<TimedCharge>();
            c.transform.SetParent(g.HazardRoot, false);
            c.owner = owner; c.color = color;
            c.model = Foes.Copy("timed charge", c.transform, t => { Shape(t, Vector3.zero, 1f); FoeArt.Weld(t, FoeArt.Lamp(t, "Lamp", new Vector3(0f, 0.42f, 0f), color, 0.42f)); });
            c.lamp = c.model.Find("Lamp");
            c.model.gameObject.SetActive(false);
            c.mark = RingMark.Create(g, owner);
            g.AddHazard(c);
            return c;
        }

        /// <summary>A waisted drum in three claws, top towards the ring.</summary>
        internal static void Shape(Transform on, Vector3 at, float size)
        {
            Transform t = FoeArt.Joint(on, "Charge", at);
            t.localScale = Vector3.one * size;
            Mesh drum = Foundry.Lathe("seeder charge", 12, new Vector2(-0.4f, 0f), new Vector2(-0.4f, 0.24f), new Vector2(-0.3f, 0.32f), new Vector2(-0.08f, 0.32f), new Vector2(-0.04f, 0.23f), new Vector2(0.04f, 0.23f), new Vector2(0.08f, 0.32f), new Vector2(0.3f, 0.32f), new Vector2(0.4f, 0.24f), new Vector2(0.4f, 0f));
            MeshKit.Child(t, "Drum", drum, Skins.Of(Surface.Plate, new Color(0.36f, 0.3f, 0.22f), 0.6f), Vector3.zero, new Vector3(-90f, 0f, 0f));
            Mesh claw = Foundry.Rod("seeder claw", 4, 0.06f, 0.015f, new Vector3(0f, 0.3f, 0.28f), new Vector3(0f, 0.05f, 0.5f), new Vector3(0f, -0.35f, 0.42f), new Vector3(0f, -0.6f, 0.2f));
            for (int i = 0; i < 3; i++) MeshKit.Child(t, "Claw", claw, Skins.Of(Surface.Plate, FoeArt.Steel, 0.4f), Vector3.zero, new Vector3(0f, i * 120f, 0f));
        }

        internal void Throw(Vector3 from, float angle, float fuse)
        {
            this.from = from; this.angle = Tunnel.Wrap(angle); this.fuse = Flight + fuse;
            life = 0f;
            live = true;
            model.gameObject.SetActive(true);
        }

        internal void Fizzle()
        {
            if (live) { Effects.I.Debris(transform.position, color, 2, 0.6f); Effects.I.Sparks(transform.position, color, 3); }
            if (mark != null && !mark.Dead) mark.Remove();
            Remove();
        }

        public override void Tick(float dt, Game game)
        {
            if (owner == null || owner.Dead) { Fizzle(); return; }
            if (!live) return;
            life += dt;
            float k = Mathf.Clamp01(life / Flight), soon = Mathf.Clamp01(life / fuse);
            Vector3 seat = Tunnel.Ring(angle) * Off;
            transform.SetPositionAndRotation(Vector3.Lerp(from, seat, Tunnel.EaseOut(k)) + Vector3.back * (Mathf.Sin(k * Mathf.PI) * 1.5f), Tunnel.FaceCentre(angle) * Quaternion.Euler(0f, 0f, (1f - k) * 540f));
            if (!mark.Dead) mark.Show(angle - Arc, angle + Arc, soon * soon);
            // Quicker and quicker.
            lamp.localScale = Vector3.one * (Mathf.Repeat(life * Mathf.Lerp(2f, 9f, soon * soon), 1f) < 0.5f ? 1.1f : 0.15f);
            if (life >= fuse) Blow(game);
        }

        void Blow(Game game)
        {
            live = false;
            model.gameObject.SetActive(false);
            if (!mark.Dead) mark.Off();
            Vfx.I.Fireball(Tunnel.Ring(angle) * 1.05f, 1.5f, color);
            AudioHub.I.Play(Sfx.Boom, 0.45f, 1.15f);
            Juice.I.Shake(0.06f);
            if (game.Player.Alive && Mathf.Abs(Tunnel.Delta(angle, game.Player.Angle)) < Arc + 0.05f) game.PlayerHit();
        }

        public override bool Thrown => true;
        public override bool Threatens(float a, float within) => live && fuse - life < within && Mathf.Abs(Tunnel.Delta(a, angle)) < Arc + 0.14f;
        public override bool ShotHits(float a, float prevZ, float z, Vector3 p, Vector3 q, int damage, Game game) => false;
    }
}
