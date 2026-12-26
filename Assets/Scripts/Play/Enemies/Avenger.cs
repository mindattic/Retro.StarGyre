using System.Collections;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// The Avenger (RSG-T312): a dark cruiser with a crown of six empty cells. Each of the others you destroy lights one. With three lit, or
    /// when nobody else is left, the crown opens and they all go at you, one stripe and one shot to a cell, fanned round where you were and
    /// fired in turn from one end to the other. Kill it first; or count, and be past the end of the fan.
    /// </summary>
    public sealed class Avenger : RoverStyle
    {
        const int Cells = 6;
        const float Fan = 0.46f;
        static readonly Color Ember = new Color(1f, 0.35f, 0.3f);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() => Foes.Add<Avenger>("Avenger", new Foe { Hp = 7, Points = 1000, Radius = 1.35f, HoldZ = 20f, Near = 12f, Big = true, Color = Ember });

        readonly Transform[] cell = new Transform[Cells], heat = new Transform[Cells];
        readonly RingMark[] marks = new RingMark[Cells];
        Transform crown;
        int lit, killed = -1;
        float open, turn, flare;

        protected override void Build(Transform root)
        {
            FoeArt.Ship(root, "CraizanStar", 7, Livery.Red, 4.3f);
            for (int s = -1; s <= 1; s += 2) FoeArt.Jet(root, new Vector3(s * 0.55f, 0f, -2.1f), 0.42f, 1.4f, Ember);
            Transform c = FoeArt.Joint(root, "Crown", new Vector3(0f, 0.1f, -0.5f));
            Kitbash.Of("Cylinderical_CoreWide").Wide(1.9f).Paint(Livery.Grey, FoeArt.Steel, 0f).Put(c);
            var keep = new Transform[Cells];
            for (int i = 0; i < Cells; i++)
            {
                float a = i * 60f;
                Transform t = keep[i] = FoeArt.Joint(c, "Cell" + i, Quaternion.Euler(0f, 0f, a) * new Vector3(0f, 0.95f, 0f), new Vector3(0f, 0f, a));
                Kitbash.Of("Storage_Hinge").Fit(0.36f).Paint(Livery.Grey, FoeArt.Steel, 0f).Put(t);
                Kitbash.Of("Cylinderical_Cell").Fill(0.42f, 0.42f, 1.5f).Pivot(0f, 0f, -0.6f).Paint(Livery.Red, new Color(0.6f, 0.5f, 0.48f), 0f).Put(t);
                Kitbash.Of("CraizanStar_Wing2").Fill(0.12f, 0.6f, 1.6f).Pivot(0f, -1f, -0.4f).Paint(Livery.Grey, FoeArt.Steel, 0f).Put(t, new Vector3(0f, 0.15f, 0f));
                Transform h = FoeArt.Lamp(t, "Heat" + i, new Vector3(0f, 0f, 1.25f), Ember, 0.55f);
                FoeArt.Weld(t, h);
            }
            FoeArt.Weld(c, keep);
            FoeArt.Weld(root, c);
        }

        protected override void Rig() { crown = Find("Crown"); for (int i = 0; i < Cells; i++) { cell[i] = Find("Cell" + i); heat[i] = Find("Heat" + i); } Tilt = 8f; Agility = 3f; }

        protected override IEnumerator Attack()
        {
            float round = Random.value < 0.5f ? 0.2f : -0.2f;
            yield return Over(1.2f / Haste, k => { A += round * Dt; Z = Mathf.MoveTowards(Z, E.SlotZ + 1.5f * Mathf.Sin(Life * 0.8f), Dt * 3f); });
            if (lit < 3 && !(Others() == 0)) yield break;
            int n = Mathf.Max(2, lit);
            yield return Turn(1.3f);
            for (int i = 0; i < n; i++) Ask(ref marks[i]);
            AudioHub.I.Play(Sfx.Warning, 0.4f, 0.5f);
            float at = Ship.Angle, way = Random.value < 0.5f ? 1f : -1f;
            lit = n;
            yield return Over(1.25f / Haste, k =>
            {
                open = Tunnel.EaseOut(k);
                Track(at, 0.4f);
                for (int i = 0; i < n; i++) Mark(i, Lane(i, n, at, way), Mathf.Clamp01(k * 1.3f - 0.06f * i));
            });
            for (int i = 0; i < n; i++)
            {
                Shoot(heat[i].position, Lane(i, n, at, way), Ember, 1.1f, 1.15f);
                AudioHub.I.Play(Sfx.Boom, 0.3f, 1.5f + 0.1f * i);
                lit = n - i - 1;
                flare = 1f;
                yield return Wait(0.16f);
                if (i > 1) Off(marks[i - 2]);
            }
            lit = 0;
            foreach (RingMark m in marks) Off(m);
            yield return Over(0.8f, k => open = 1f - Tunnel.EaseInOut(k));
        }

        static float Lane(int i, int n, float at, float way) => at + way * Fan * (i - (n - 1) * 0.5f);
        void Mark(int i, float a, float k) => marks[i].Show(a - 0.1f, a + 0.1f, k);

        int Others()
        {
            int n = 0;
            var all = G.EnemiesView;
            for (int i = 0; i < all.Count; i++) if (all[i] != null && !all[i].Dead && all[i] != E && !(all[i].Style is Avenger)) n++;
            return n;
        }

        protected override void Pose()
        {
            // Only what you destroy counts, not what leaves.
            int now = Enemy.Destroyed;
            if (killed < 0) killed = now;
            if (now > killed && lit < Cells && open <= 0f)
            {
                lit = Mathf.Min(Cells, lit + now - killed);
                flare = 1f;
                AudioHub.I.Play(Sfx.Ping, 0.25f, 0.5f + 0.1f * lit);
            }
            killed = now;
            flare = Mathf.MoveTowards(flare, 0f, Dt * 2.5f);
            turn += Dt * Mathf.Lerp(10f + 9f * lit, 0f, open);
            crown.localRotation = Quaternion.Euler(0f, 0f, turn);
            for (int i = 0; i < Cells; i++)
            {
                cell[i].localRotation = Quaternion.Euler(0f, 0f, i * 60f) * Quaternion.Euler(-6f - 46f * open, 0f, 0f);
                bool on = i < lit;
                heat[i].localScale = Vector3.one * (on ? 0.75f + 0.25f * Mathf.Sin(Life * 6f + i) + (i == lit - 1 ? 0.8f * flare : 0f) : 0.08f);
            }
        }
    }
}
