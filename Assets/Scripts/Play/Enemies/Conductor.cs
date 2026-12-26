using System.Collections;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// The Conductor (RSG-T312): a fire control ship behind the formation. Its two long masts go up, a stripe lights on the ring below each
    /// of up to eight of the others, and on the beat they all fire at once, straight down, twice. Stand between the stripes. The better the
    /// others are spread the more there are; kill the Conductor and nobody fires together again.
    /// </summary>
    public sealed class Conductor : RoverStyle
    {
        const int Most = 8;
        const float Gap = 0.5f;      // radians: two guns closer than this don't both fire, so there is always room between
        static readonly Color Baton = new Color(1f, 0.85f, 0.4f);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() => Foes.Add<Conductor>("Conductor", new Foe { Hp = 6, Points = 900, Radius = 1.3f, HoldZ = 22f, Near = 13f, Big = true, Color = Baton });

        readonly Enemy[] guns = new Enemy[Most];
        readonly RingMark[] marks = new RingMark[Most];
        Transform mastL, mastR, armL, armR, lampL, lampR;
        float raise, beat;
        int found;

        protected override void Build(Transform root)
        {
            FoeArt.Ship(root, "GalaxyRaptor", 7, Livery.Red, 4.2f);
            for (int s = -1; s <= 1; s += 2) FoeArt.Jet(root, new Vector3(s * 0.5f, 0f, -2.1f), 0.4f, 1.2f, Baton);
            Kitbash.Of("CraizanStar_Bridge").Fit(1.2f).Paint(Livery.Red, new Color(0.9f, 0.85f, 0.7f), 0.8f).Put(root, new Vector3(0f, 0.75f, -0.4f));
            var masts = new Transform[2];
            for (int s = 0; s < 2; s++)
            {
                bool left = s == 0;
                Transform m = masts[s] = FoeArt.Joint(root, left ? "MastL" : "MastR", new Vector3(left ? -0.7f : 0.7f, 0.4f, -0.3f));
                Kitbash.Of("Bridge_TurretRotator").Fit(0.6f).Paint(Livery.Grey, FoeArt.Steel, 0f).Put(m);
                Kitbash.Of("Bridge_Antenna").Fill(0.42f, 0.42f, 2f).Pivot(0f, 0f, -1f).Paint(Livery.Grey, new Color(0.65f, 0.6f, 0.45f), 0f).Put(m);
                Transform a = FoeArt.Joint(m, left ? "ArmL" : "ArmR", new Vector3(0f, 0f, 1.95f));
                Kitbash.Of("Cylinderical_Joint").Fit(0.4f).Paint(Livery.Grey, FoeArt.Steel, 0f).Put(a);
                Kitbash.Of("Bridge_SolarRectangle").Fill(0.62f, 0.07f, 1.7f).Pivot(0f, 0f, -1f).Paint(Livery.Red, new Color(1f, 0.85f, 0.55f), 0.8f).Put(a, new Vector3(0f, 0f, 0.15f));
                Transform l = FoeArt.Lamp(a, left ? "LampL" : "LampR", new Vector3(0f, 0f, 1.95f), Baton, 0.55f);
                FoeArt.Weld(a, l);
                FoeArt.Weld(m, a);
            }
            FoeArt.Weld(root, masts);
        }

        protected override void Rig()
        {
            mastL = Find("MastL"); mastR = Find("MastR"); armL = Find("ArmL"); armR = Find("ArmR"); lampL = Find("LampL"); lampR = Find("LampR");
            Tilt = 12f; Agility = 3f;
        }

        protected override IEnumerator Attack()
        {
            float round = Random.value < 0.5f ? 0.22f : -0.22f;
            yield return Over(2.6f / Haste, k => A += round * Dt);
            yield return Turn(1.5f);
            Muster();
            if (found == 0) { yield return Alone(); yield break; }
            AudioHub.I.Play(Sfx.Warning, 0.3f, 1.15f);
            yield return Over(1.2f / Haste, k => { raise = Tunnel.EaseOut(k * 1.4f); Mark(k); });
            Volley();
            yield return Over(0.7f, k => { raise = 0.55f + 0.45f * Tunnel.EaseInOut(k); Mark(0.4f + 0.6f * k); });
            Volley();
            foreach (RingMark m in marks) Off(m);
            yield return Over(0.7f, k => raise = 1f - Tunnel.EaseInOut(k));
        }

        /// <summary>Choose who plays: those in place, wide enough apart, sprites and small ships only.</summary>
        void Muster()
        {
            found = 0;
            var all = G.EnemiesView;
            for (int i = 0; i < all.Count && found < Most; i++)
            {
                Enemy e = all[i];
                if (!Fit(e)) continue;
                bool wide = true;
                for (int j = 0; j < found && wide; j++) wide = Mathf.Abs(Tunnel.Delta(Tunnel.AngleOf(e.Pos), Tunnel.AngleOf(guns[j].Pos))) >= Gap;
                if (wide) guns[found++] = e;
            }
            for (int i = 0; i < found; i++) Ask(ref marks[i]);
        }

        static bool Fit(Enemy e) => e != null && !e.Dead && e.Style == null && e.Kind != EnemyKind.Gold && e.State == Enemy.Phase.Hold && e.Pos.z > 7f;

        void Mark(float k)
        {
            for (int i = 0; i < found; i++)
            {
                if (!Fit(guns[i])) { Off(marks[i]); continue; }
                float a = Tunnel.AngleOf(guns[i].Pos);
                marks[i].Show(a - 0.1f, a + 0.1f, k);
            }
        }

        void Volley()
        {
            beat = 1f;
            AudioHub.I.Play(Sfx.Select, 0.45f, 0.6f);
            for (int i = 0; i < found; i++) if (Fit(guns[i])) Shoot(guns[i].Pos, Tunnel.AngleOf(guns[i].Pos), Baton);
        }

        IEnumerator Alone()
        {
            yield return Over(0.8f, k => { raise = Tunnel.EaseOut(k); Track(Ship.Angle, 0.6f); });
            float at = Ship.Angle;
            for (int i = 0; i < 3; i++)
            {
                beat = 1f;
                Shoot(lampL.position, at + 0.5f - 0.5f * i, Baton);
                yield return Wait(0.32f);
            }
            yield return Over(0.6f, k => raise = 1f - k);
        }

        protected override void Pose()
        {
            beat = Mathf.MoveTowards(beat, 0f, Dt * 3.5f);
            // Masts lie back along the hull at rest; up, the arms swing out and chop down on the beat.
            float up = Mathf.Lerp(172f, 108f, raise);
            mastL.localRotation = Quaternion.Euler(-up, -26f * raise, 0f);
            mastR.localRotation = Quaternion.Euler(-up, 26f * raise, 0f);
            float chop = 60f * raise - 75f * beat;
            armL.localRotation = Quaternion.Euler(0f, -chop, 0f);
            armR.localRotation = Quaternion.Euler(0f, chop, 0f);
            lampL.localScale = lampR.localScale = Vector3.one * (0.2f + 0.5f * raise + 0.8f * beat);
        }
    }
}
