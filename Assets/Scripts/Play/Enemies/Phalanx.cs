using System.Collections;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// The Phalanx (RSG-T251): seven armoured carriers spaced as eight, right round the course, each with a great plate hinged in front of
    /// it. At rest the plates lie flat and they can be shot. Then their edges turn red, they stand up into a wall that stops every shot,
    /// and the wall comes down the course turning as it comes. The way through is the empty place, which travels round with it and is
    /// the part of the ring that isn't marked; every carrier shot beforehand leaves another.
    /// </summary>
    public sealed class Phalanx : GroupStyle
    {
        const int Places = 8;
        const float Home = 17f, Past = -9f, Reach = 0.32f, Front = 1.8f;      // half of what a plate covers, radians; how far ahead of the hull it stands
        static readonly Color Calm = new Color(1f, 0.7f, 0.25f), Angry = new Color(1f, 0.1f, 0.05f);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() => Foes.Add<Phalanx>("Phalanx", new Foe { Count = Places - 1, Hp = 3, Points = 250, Radius = 1.1f, HoldZ = Home, Near = 10f, Color = new Color(0.7f, 0.8f, 0.95f) });

        Transform plate;
        MeshRenderer rim;
        RingBand mark;
        float up, alarm, rang, place, wall, rate = 0.2f;      // wall and rate are the whole wall's, and kept by the first of them, dead or not
        int slot;

        Phalanx Whole => (Phalanx)Mates[0];

        protected override void Build(Transform root)
        {
            FoeArt.Ship(root, "StriderOx", 1, Livery.Grey, 3f);
            for (int s = -1; s <= 1; s += 2) FoeArt.Jet(root, new Vector3(s * 0.4f, 0f, -1.5f), 0.34f, 1.1f, new Color(0.5f, 0.8f, 1f));
            for (int s = -1; s <= 1; s += 2)
                Kitbash.Of("StriderOx_Arm").Deep(1.8f).Pivot(0f, 0f, -1f).Mirror(s < 0).Paint(Livery.Grey, FoeArt.Steel, 0f).Put(root, new Vector3(s * 0.6f, -0.5f, 0.1f), new Vector3(16f, s * 6f, 0f));
            Transform p = FoeArt.Joint(root, "Plate", new Vector3(0f, -1.05f, Front));
            const float wide = 5f, tall = 2.1f;
            // Curved like the ring, standing up from the hinge along its outer edge.
            Vector3 Face(float u, float v) { float x = (u - 0.5f) * wide; return new Vector3(x, x * x / 15f + tall * v, 0f); }
            void Slab(string key, float u0, float u1, float inset, float ahead, float thick, Color metal, float tile)
            {
                Mesh m = Foundry.Sheet(key, 5, 3, (u, v) => Face(Mathf.Lerp(u0, u1, u), Mathf.Lerp(inset, 1f - inset, v)) + new Vector3(0f, 0f, ahead), (u, v) => thick);
                MeshKit.Child(p, "Slab", m, Skins.Of(Surface.Plate, metal, tile), Vector3.zero, Vector3.zero);
            }
            Slab("phalanx frame", 0f, 1f, 0.04f, 0f, 0.06f, new Color(0.03f, 0.035f, 0.04f), 3f);
            for (int i = 0; i < 4; i++)
            {
                float from = i / 4f + 0.01f, to = (i + 1) / 4f - 0.01f;
                Slab("phalanx slab" + i, from, to, 0f, 0.06f, 0.09f, new Color(0.2f, 0.21f, 0.23f), 4f);
                Slab("phalanx face" + i, from + 0.02f, to - 0.02f, 0.1f, 0.14f, 0.06f, new Color(0.09f, 0.1f, 0.12f), 6f);
            }
            for (int s = -1; s <= 1; s += 2) Kitbash.Of("Cylinderical_Joint").Fit(0.6f).Paint(Livery.Grey, FoeArt.Steel, 0f).Put(p, new Vector3(s * 0.7f, 0.05f, -0.1f));
            Transform r = FoeArt.Joint(p, "Rim", Vector3.zero);
            foreach (float edge in new[] { -0.015f, 1.015f })
                MeshKit.Child(r, "Edge", Foundry.Rod("phalanx edge" + edge, 5, 0.035f, 0.035f, Face(0.02f, edge), Face(0.26f, edge), Face(0.5f, edge), Face(0.74f, edge), Face(0.98f, edge)), Look.Glow(Calm, 1.8f), new Vector3(0f, 0f, 0.1f), Vector3.zero);
            FoeArt.Weld(r);
            FoeArt.Weld(p, r);
            FoeArt.Weld(root, p);
        }

        protected override void Rig()
        {
            plate = Find("Plate");
            rim = Find("Rim").GetComponentInChildren<MeshRenderer>();
            Tilt = 0f; Lean = 0f; Agility = 14f;       // a wall stands square
        }

        protected override void Placed()
        {
            slot = Index;
            place = slot;
            if (Index == 0) wall = A;
            PhalanxPlate.Hang(G, E, this);
        }

        protected override IEnumerator Attack()
        {
            yield return Over(1.7f / Haste, k => { alarm = 0f; up = Mathf.MoveTowards(up, 0f, Dt * 2f); Throttle = 0.6f; });
            if (Head) Shift();
            yield return Wait(0.9f);
            yield return Cue(1.6f);
            if (Head) AudioHub.I.Play(Sfx.Warning, 0.4f, 0.75f);
            Whole.rate = Way * 0.3f;
            if (mark == null) mark = RingBand.Of(G, E);
            // One after another round the ring, like shutters.
            float late = 0.45f * Mathf.Repeat(slot, Places) / Places;
            yield return Over(1.5f / Haste, k =>
            {
                alarm = k;
                up = Tunnel.EaseInOut((k - late) / 0.45f);
                Marked(0.7f * k);
            });
            up = 1f;
            Busy = true;
            if (Head) AudioHub.I.Play(Sfx.WallPass, 0.4f, 0.7f);
            yield return Over(2.5f / Haste, k =>
            {
                Z = Mathf.Lerp(Home, Past, k * k * 0.5f + k * 0.5f);
                Throttle = 1.6f;
                if (Z > -1f) Marked(1f); else mark.Off();
            });
            mark.Off();
            yield return Over(0.45f, k => { S = Mathf.Lerp(1f, 2.6f, k); Z = Past - 4f * k; alarm = 1f - k; });
            Whole.rate = 0.2f;
            yield return Over(1.9f, k =>
            {
                Z = Mathf.Lerp(Past - 4f, Home, Tunnel.EaseOut(k));
                S = Mathf.Lerp(2.6f, 1f, Tunnel.EaseInOut((k - 0.45f) / 0.55f));
                up = 1f - k;
            });
            Busy = false;
        }

        void Marked(float k) => mark.Show(A - Reach, A + Reach, k);

        /// <summary>One next to an empty place slides over into it, so that the gap is somewhere else each time.</summary>
        void Shift()
        {
            int Spot(int s) => (s % Places + Places) % Places;
            bool Taken(int s) { foreach (AttackStyle m in Mates) if (Here(m) && Spot(((Phalanx)m).slot) == s) return true; return false; }
            int way = Random.value < 0.5f ? 1 : -1, first = Random.Range(0, Mates.Length);
            for (int i = 0; i < Mates.Length; i++)
            {
                var m = (Phalanx)Mates[(first + i) % Mates.Length];
                if (!Here(m) || Taken(Spot(m.slot + way))) continue;
                m.slot += way;
                return;
            }
        }

        /// <summary>Standing, and in the course rather than on its way back round the outside.</summary>
        internal bool Shut => up > 0.6f && S < 1.2f;
        internal float Depth => E.Pos.z - Front;
        internal bool Facing(float angle, float spare) => Mathf.Abs(Tunnel.Delta(A, angle)) < Reach + spare;

        public override bool Covers(float angle, float prevZ, float z, out float at)
        {
            at = Depth;
            return Shut && E.State == Enemy.Phase.Hold && prevZ <= at && z >= at && Facing(angle, 0.03f);
        }

        public override void Stopped(float angle)
        {
            if (Life - rang < 0.09f) return;
            rang = Life;
            AudioHub.I.Play(Sfx.Hit, 0.35f, 0.5f);
            Effects.I.Sparks(Tunnel.Point(angle, Depth - 0.2f), new Color(1f, 0.8f, 0.5f), 4);
        }

        protected override void Joints()
        {
            if (Head) Whole.wall += Whole.rate * Dt;
            place = Mathf.MoveTowards(place, slot, Dt * 1.3f);
            A = Whole.wall + place * Tunnel.TwoPi / Places;
            plate.localRotation = Quaternion.Euler(Mathf.Lerp(82f, 0f, up), 0f, 0f);
            Look.Fade(rim, Color.Lerp(Calm, Angry, alarm) * (0.9f + 2.7f * alarm), Color.black, 0.999f);
        }

        protected override void Ended() => mark = null;
    }

    /// <summary>The metal of one plate, once it is standing: it can't be rolled through.</summary>
    public sealed class PhalanxPlate : Hazard
    {
        Enemy owner;
        Phalanx style;

        public static void Hang(Game g, Enemy owner, Phalanx style)
        {
            var p = new GameObject("Phalanx plate").AddComponent<PhalanxPlate>();
            p.transform.SetParent(g.HazardRoot, false);
            p.owner = owner;
            p.style = style;
            g.AddHazard(p);
        }

        bool Up => owner != null && !owner.Dead && owner.State == Enemy.Phase.Hold && style.Shut;

        public override void Tick(float dt, Game game)
        {
            if (owner == null || owner.Dead || owner.State == Enemy.Phase.Leave) { Remove(); return; }
            if (!Up) return;
            PlayerShip ship = game.Player;
            Vector3 p = ship.Position;
            if (!ship.Alive || ship.Shielded || Mathf.Abs(style.Depth - p.z) > 0.7f || new Vector2(p.x, p.y).magnitude < Tunnel.RingRadius * 0.72f) return;
            if (!ship.Ramming && style.Facing(Tunnel.AngleOf(p), HullHalf / Tunnel.RingRadius)) game.PlayerCrash();
        }

        public override bool Thrown => true;
        public override bool Threatens(float angle, float within) => Up && style.Depth > -1f && style.Depth < 12f * within && style.Facing(angle, 1.27f / Tunnel.RingRadius);
        public override bool ShotHits(float angle, float prevZ, float z, Vector3 a, Vector3 b, int damage, Game game) => false;     // the carrier's Covers does that
    }
}
