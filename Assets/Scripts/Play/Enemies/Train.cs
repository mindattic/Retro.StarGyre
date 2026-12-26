using System.Collections;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// The Train (RSG-T312): an armoured engine and six gun cars on couplings, snaking round the course in one long line. Every few seconds a
    /// lamp runs down it from front to back and each car fires as the lamp passes, straight down where it is, so the shots come round the
    /// ring one after another. Shoot out a car and the rest behind it are cut loose: they turn the other way under a leader of their own.
    /// </summary>
    public sealed class Train : GroupStyle
    {
        const int Cars = 7;
        const float Link = 2.15f, Step = 0.17f, Tell = 0.65f;
        static readonly Color Lampy = new Color(1f, 0.5f, 0.22f);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() => Foes.Add<Train>("Train", new Foe { Count = Cars, Hp = 2, Points = 150, Radius = 0.95f, HoldZ = 16f, Near = 9f, Color = Lampy });

        Transform engine, car, turret, lamp;
        float pace, called = -99f, next = 3f, tell, kick, wave;
        bool loose, fired = true;

        protected override void Build(Transform root)
        {
            // The engine and a car are both here; each keeps the one it is.
            Transform e = FoeArt.Joint(root, "Engine", Vector3.zero);
            FoeArt.Ship(e, "GalacticLeopard", 6, Livery.Grey, 2.9f);
            Mesh ram = Foundry.Hull("train ram", new Foundry.Rib(-0.5f, 1f, 0.75f, 0.2f), new Foundry.Rib(0f, 1.1f, 0.6f, 0.2f, -0.08f), new Foundry.Rib(0.7f, 0.25f, 0.16f, 0.05f, -0.25f));
            MeshKit.Child(e, "Ram", ram, Skins.Of(Surface.Plate, new Color(0.3f, 0.28f, 0.27f), 0.9f), new Vector3(0f, -0.1f, 1.2f), Vector3.zero);
            FoeArt.Weld(e);
            Transform c = FoeArt.Joint(root, "Car", Vector3.zero);
            Kitbash.Of("GalacticLeopard_Parts_Cargo").Fill(1.05f, 0.85f, 1.65f).Paint(Livery.Grey, new Color(0.55f, 0.47f, 0.4f), 0.5f).Put(c);
            for (int s = -1; s <= 1; s += 2) Kitbash.Of("CraizanStar_Armor2").Fill(0.3f, 0.95f, 1.5f).Mirror(s < 0).Paint(Livery.Red, new Color(0.75f, 0.62f, 0.55f), 0f).Put(c, new Vector3(s * 0.6f, 0f, 0f));
            Kitbash.Of("Cylinderical_Connector").Fill(0.3f, 0.3f, 0.7f).Paint(Livery.Grey, FoeArt.Steel, 0f).Put(c, new Vector3(0f, 0f, 1.05f));
            FoeArt.Weld(c);
            Transform t = FoeArt.Joint(root, "Turret", new Vector3(0f, 0.5f, 0f));
            Kitbash.Of("GalacticLeopard_Parts_Turret").Fit(0.75f).Paint(Livery.Grey, FoeArt.Steel, 0f).Put(t);
            Kitbash.Of("StriderOx_Weapon").Fit(1f).Pivot(0f, 0f, -0.7f).Paint(Livery.Grey, FoeArt.Steel, 0f).Put(t, new Vector3(0f, 0.1f, 0.1f));
            Transform l = FoeArt.Lamp(t, "Lamp", new Vector3(0f, 0.42f, -0.1f), Lampy, 0.5f);
            FoeArt.Weld(t, l);
        }

        protected override void Rig() { engine = Find("Engine"); car = Find("Car"); turret = Find("Turret"); lamp = Find("Lamp"); Agility = 9f; Lean = 8f; }

        protected override void Placed()
        {
            engine.gameObject.SetActive(Index == 0);
            car.gameObject.SetActive(Index != 0);
            if (Index == 0) E.Promote(5, 500, 1.15f);
        }

        /// <summary>The one in front, while the coupling holds; null for one that leads.</summary>
        Train Front => !loose && Index > 0 && Index < Mates.Length && Here(Mates[Index - 1]) ? (Train)Mates[Index - 1] : null;
        Train Lead { get { foreach (AttackStyle m in Mates) if (Here(m)) return (Train)m; return this; } }

        protected override IEnumerator Attack()
        {
            while (true)
            {
                Train front = Front;
                if (front == null) { if (Index > 0) loose = true; Drive(); }
                else Follow(front);
                Guns();
                yield return null;
            }
        }

        /// <summary>Round the course on a long weave; a piece cut loose goes the other way from the one it was cut from.</summary>
        void Drive()
        {
            float way = Index % 2 == 0 ? 1f : -1f, z = E.SlotZ + 1f + 5.5f * Mathf.Sin(Life * 0.75f + Index * 0.9f);
            pace = Mathf.MoveTowards(pace, way * (0.62f + 0.05f * Index), Dt * 1.1f);
            A += pace * Dt;
            Z = Mathf.MoveTowards(Z, Mathf.Max(8f, z), Dt * 4.5f);
            S = Mathf.MoveTowards(S, 1f, Dt * 0.6f);
            Head(RoverStyle.Along(A, Mathf.Sign(pace)) + new Vector3(0f, 0f, 0.35f * Mathf.Sin(Life * 0.75f + Index * 0.9f + 1.6f)));
        }

        void Follow(Train front)
        {
            Vector3 ahead = front.E.Pos, me = Tunnel.Point(A, Z, S), back = me - ahead;
            Vector3 to = ahead + (back.sqrMagnitude > 0.01f ? back.normalized : Vector3.forward) * Link;
            me = Vector3.MoveTowards(me, to, 15f * Dt);
            pace = front.pace;
            float was = A;
            A = Tunnel.AngleOf(me);
            Z = Mathf.Max(7.5f, me.z);
            S = Mathf.MoveTowards(new Vector2(me.x, me.y).magnitude / Mathf.Max(0.1f, Tunnel.ConeRadius(Z)), 1f, Dt * 0.5f);
            if (Mathf.Abs(Tunnel.Delta(was, A)) > 1f) S = 1f;        // it cut across the very middle
            Head(ahead - me);
        }

        void Head(Vector3 way) { if (way.sqrMagnitude > 0.01f) Heading = way.normalized; }

        void Guns()
        {
            Train lead = Lead;
            if (lead == this && Life > next && Ship.Alive && !Ship.Shielded && !RingClaim.Held)
            {
                next = Life + 4.2f / Haste;
                called = Time.time;
                AudioHub.I.Play(Sfx.Ping, 0.35f, 0.55f);
            }
            float mine = lead.called + Step * Index, since = Time.time - mine;
            tell = since > 0f && since < Tell ? since / Tell : 0f;
            if (since < 0f) fired = false;
            if (fired || since < Tell || since > Tell + 0.5f) return;
            fired = true;
            kick = 1f;
            if (!Ship.Alive || Z < 7.5f) return;
            G.Shots.FireEnemy(lamp.position, Tunnel.AngleOf(E.Pos), ShotSpeed * 0.9f);
            Effects.I.Muzzle(lamp.position, Lampy, 0.6f);
        }

        protected override void Joints()
        {
            kick = Mathf.MoveTowards(kick, 0f, Dt * 5f);
            // The gun looks at the ring whichever way the car is going.
            Vector3 to = Tunnel.Ring(Tunnel.AngleOf(E.Pos)) - turret.position;
            if (to.sqrMagnitude > 0.1f) turret.rotation = Quaternion.Slerp(turret.rotation, Quaternion.LookRotation(to, turret.parent.up), 1f - Mathf.Exp(-9f * Dt));
            turret.localPosition = new Vector3(0f, 0.5f - 0.12f * kick, 0f);
            lamp.localScale = Vector3.one * (tell > 0f ? 0.4f + 0.9f * tell : 0.15f + 0.8f * kick);
            // Cars rock on their couplings, each a little after the one in front.
            wave = Mathf.Sin(Life * 2.6f - Index * 0.7f) * 5f;
            car.localRotation = Quaternion.Euler(0f, 0f, wave);
        }
    }
}
