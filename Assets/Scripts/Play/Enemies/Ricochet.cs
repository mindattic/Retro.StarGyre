using System.Collections;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// The Ricochet (RSG-T312): a gun platform with a recoiling breech. It marks five places evenly round the ring, the first of them yours,
    /// and puts one hot slug through all five: down to the first, then straight across to the next but one, and so on, a star drawn in the
    /// ring. The marks blink in the order it will come. Stand between two of them and don't roll through the middle.
    /// </summary>
    public sealed class Ricochet : RoverStyle
    {
        const int Points = 5;
        const float Mark = 0.17f;
        static readonly Color Slag = new Color(1f, 0.62f, 0.2f);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() => Foes.Add<Ricochet>("Ricochet", new Foe { Hp = 5, Points = 600, Radius = 1.2f, HoldZ = 18f, Near = 11f, Big = true, Color = Slag });

        readonly RingMark[] marks = new RingMark[Points];
        readonly Transform[] leg = new Transform[4];
        Transform breech, barrel, plug;
        HotSlug slug;
        float load, kick;

        protected override void Build(Transform root)
        {
            FoeArt.Ship(root, "StarSparrow", 8, Livery.Grey, 2.9f);
            FoeArt.Jet(root, new Vector3(0f, 0f, -1.45f), 0.45f, 1f, Slag);
            Transform b = FoeArt.Joint(root, "Breech", new Vector3(0f, -0.6f, 0f));
            Kitbash.Of("Cylinderical_CoreMain").Fill(0.95f, 0.95f, 1.3f).Paint(Livery.Grey, new Color(0.5f, 0.46f, 0.42f), 0f).Put(b);
            Transform r = FoeArt.Joint(b, "Barrel", new Vector3(0f, 0f, 0.5f));
            Mesh tube = Foundry.Lathe("ricochet barrel", 12, new Vector2(0f, 0.32f), new Vector2(0.3f, 0.36f), new Vector2(0.42f, 0.27f), new Vector2(1.5f, 0.24f), new Vector2(1.55f, 0.36f), new Vector2(2f, 0.4f), new Vector2(2f, 0.22f), new Vector2(1.2f, 0.18f));
            MeshKit.Child(r, "Tube", tube, Skins.Of(Surface.Plate, new Color(0.3f, 0.3f, 0.33f), 0.7f), Vector3.zero, Vector3.zero);
            for (int i = 0; i < 3; i++) Kitbash.Of("SpaceSphinx_PipeSec").Fill(0.12f, 0.12f, 1.2f).Paint(Livery.Grey, FoeArt.Steel, 0f).Put(r, Quaternion.Euler(0f, 0f, i * 120f) * new Vector3(0f, 0.34f, 0.85f));
            FoeArt.Weld(r);
            Transform p = FoeArt.Lamp(b, "Plug", new Vector3(0f, 0.55f, -0.1f), Slag, 0.5f);
            FoeArt.Weld(b, r, p);
            var keep = new Transform[5];
            keep[4] = b;
            for (int i = 0; i < 4; i++)
            {
                // Four thruster legs that brace it against the shot.
                Transform l = keep[i] = FoeArt.Joint(root, "Leg" + i, new Vector3(i % 2 == 0 ? -0.55f : 0.55f, 0.05f, i < 2 ? 0.45f : -0.6f));
                Kitbash.Of("Bridge_TurretNeck").Fit(0.4f).Paint(Livery.Grey, FoeArt.Steel, 0f).Put(l);
                Kitbash.Of("VoidWhale_Parts_Arm").Fit(1.4f).Pivot(0f, 0f, -1f).Mirror(i % 2 == 0).Paint(Livery.Grey, new Color(0.55f, 0.5f, 0.44f), 0f).Put(l);
                Kitbash.Of("StarSparrow_Thruster").Fit(0.55f).Paint(Livery.Grey, FoeArt.Steel, 0f).Put(l, new Vector3(0f, 0f, 1.4f), new Vector3(0f, 180f, 0f));
                FoeArt.Weld(l);
            }
            FoeArt.Weld(root, keep);
        }

        protected override void Rig() { breech = Find("Breech"); barrel = Find("Barrel"); plug = Find("Plug"); for (int i = 0; i < 4; i++) leg[i] = Find("Leg" + i); Agility = 5f; Lean = 8f; }

        protected override IEnumerator Attack()
        {
            float round = Random.value < 0.5f ? 0.35f : -0.35f;
            yield return Over(2.1f / Haste, k => { A += round * Dt; Z = Mathf.MoveTowards(Z, E.SlotZ + 1.3f * Mathf.Sin(Life * 0.9f), Dt * 3f); });
            yield return Room();
            yield return Turn(1.4f);
            if (!Clear) { yield return Plain(barrel, Slag); yield break; }
            float warned = 1.35f / Haste;
            RingClaim.Take(warned + HotSlug.Down + Points * HotSlug.Chord);
            float first = Ship.Angle, way = Random.value < 0.5f ? 1f : -1f;
            for (int i = 0; i < Points; i++) Ask(ref marks[i]);
            AudioHub.I.Play(Sfx.Warning, 0.35f, 0.9f);
            int told = -1;
            yield return Over(warned, k =>
            {
                Track(first, 0.8f);
                load = k;
                for (int i = 0; i < Points; i++) Show(i, first, way, Mathf.Clamp01(k * 1.6f - 0.12f * i) * 0.8f);
                int now = (int)(k * Points);
                if (now == told || now >= Points) return;
                told = now;
                AudioHub.I.Play(Sfx.Ping, 0.18f, 1f + 0.12f * now);
            });
            kick = 1f; load = 0f;
            AudioHub.I.Play(Sfx.Boom, 0.55f, 0.75f);
            Effects.I.Muzzle(Mouth, Slag, 2f);
            if (slug == null || slug.Dead) slug = HotSlug.Create(G, E);
            slug.Fire(Mouth, first, way);
            while (slug != null && !slug.Dead && slug.Next < Points)
            {
                for (int i = 0; i < Points; i++) if (i < slug.Next) Off(marks[i]); else Show(i, first, way, i == slug.Next ? 1f : 0.6f);
                yield return null;
            }
            foreach (RingMark m in marks) Off(m);
            yield return Wait(0.7f);
        }

        Vector3 Mouth => barrel.position + barrel.forward * 2f;
        void Show(int i, float first, float way, float k) { float a = HotSlug.At(first, way, i); marks[i].Show(a - Mark, a + Mark, k); }

        protected override void Pose()
        {
            kick = Mathf.MoveTowards(kick, 0f, Dt * 1.8f);
            float shove = kick * kick;
            barrel.localPosition = new Vector3(0f, 0f, 0.5f - 0.6f * shove);
            breech.localRotation = Quaternion.Euler(-9f * shove, 0f, 0f);
            plug.localScale = Vector3.one * (0.12f + load * (0.9f + 0.2f * Mathf.Sin(Life * 30f)));
            for (int i = 0; i < 4; i++)
            {
                float side = i % 2 == 0 ? -1f : 1f, brace = Mathf.Lerp(22f, 0f, load) + 14f * shove;
                leg[i].localRotation = Quaternion.Euler(i < 2 ? 12f : -10f, side * ((i < 2 ? 62f : 122f) - brace * (i < 2 ? 1f : -1f)), 0f);
            }
        }

        protected override void Ended() { if (slug != null && !slug.Dead) slug.Remove(); base.Ended(); }
    }

    /// <summary>The Ricochet's slug. On the ring it is only where the five marks are; between them it is in the way of a roll.</summary>
    public sealed class HotSlug : Hazard
    {
        internal const float Down = 0.5f, Chord = 0.44f;
        const int Points = 5;

        Vector3 from;
        float first, way, t;
        bool live;

        /// <summary>The mark it goes for now; Points when it is spent.</summary>
        internal int Next { get; private set; } = Points;
        /// <summary>The i-th place it strikes: every other corner of a five-cornered figure.</summary>
        internal static float At(float first, float way, int i) => first + way * i * Tunnel.TwoPi * 2f / Points;

        internal static HotSlug Create(Game g, Enemy owner)
        {
            var s = new GameObject("Hot slug").AddComponent<HotSlug>();
            s.transform.SetParent(g.HazardRoot, false);
            Lair.Bolt(s.transform, Vector3.zero, 2f);
            s.gameObject.SetActive(false);
            g.AddHazard(s);
            return s;
        }

        internal void Fire(Vector3 from, float first, float way)
        {
            this.from = from; this.first = first; this.way = way;
            t = 0f; Next = 0; live = true;
            transform.position = from;
            gameObject.SetActive(true);
        }

        public override void Tick(float dt, Game game)
        {
            if (!live) return;
            t += dt;
            float leg = Next == 0 ? Down : Chord;
            Vector3 to = Tunnel.Ring(At(first, way, Next)), was = transform.position, now = Vector3.Lerp(from, to, t / leg);
            transform.position = now;
            if (to != from) transform.rotation = Quaternion.LookRotation(to - from);
            if (game.Player.Alive && Tunnel.SegmentDistance(was, now, game.Player.Position) < 0.85f) game.PlayerHit();
            if (t < leg) return;
            t = 0f;
            from = to;
            Next++;
            Effects.I.Sparks(to * 1.04f, new Color(1f, 0.7f, 0.3f), 8);
            AudioHub.I.Play(Sfx.Hit, 0.5f, 0.6f + 0.12f * Next);
            if (Next < Points) return;
            live = false;
            Effects.I.Burst(to, new Color(1f, 0.6f, 0.25f), 0.9f, 8, false);
            gameObject.SetActive(false);
        }

        public override bool Thrown => true;
        public override bool Threatens(float a, float within)
        {
            if (!live) return false;
            for (int i = Next; i < Points; i++) if (Mathf.Abs(Tunnel.Delta(a, At(first, way, i))) < 0.24f) return true;
            return false;
        }
        public override bool ShotHits(float a, float prevZ, float z, Vector3 p, Vector3 q, int damage, Game game) => false;
    }
}
