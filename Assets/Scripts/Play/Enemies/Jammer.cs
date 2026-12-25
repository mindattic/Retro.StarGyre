using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// The Jammer (RSG-T251): an electronic warfare ship far down the course. While it lives the others are lost in static, a patch of
    /// broken lines where each one is with only a glimpse of it now and then; they come clear when they are close or diving. To attack it
    /// has to stop: its aerials open, the static drops everywhere for a moment, and two beams come down either side of where you were.
    /// Stand still between them. Kill it and everything shows.
    /// </summary>
    public sealed class Jammer : AttackStyle
    {
        const float Aside = 0.52f, Near = 8f;
        static readonly Color Noise = new Color(0.72f, 0.5f, 1f);

        sealed class Lost { public Enemy E; public MeshRenderer[] Parts; public Transform Fuzz; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() => Foes.Add<Jammer>("Jammer", new Foe { Hp = 5, Points = 900, Radius = 1.25f, HoldZ = 23f, Near = 14f, Big = true, Color = Noise });

        Transform dish, aerialL, aerialR, lamp;
        LiveLine one, two;
        RingBand oneMark, twoMark;
        readonly List<Lost> lost = new List<Lost>();
        float open, flicker, spin;
        bool bare, over;

        protected override void Build(Transform root)
        {
            FoeArt.Ship(root, "GalaxyRaptor", 2, Livery.Blue, 4f);
            for (int s = -1; s <= 1; s += 2) FoeArt.Jet(root, new Vector3(s * 0.45f, 0f, -1.95f), 0.36f, 1.1f, Noise);
            Kitbash.Of("Bridge_AntennaBase").Fit(1f).Paint(Livery.Grey, FoeArt.Steel, 0f).Put(root, new Vector3(0f, 0.55f, -0.5f));
            Transform d = FoeArt.Joint(root, "Dish", new Vector3(0f, 1f, -0.5f));
            Kitbash.Of("Bridge_Dish").Fit(2f).Paint(Livery.Grey, new Color(0.6f, 0.58f, 0.7f), 0f).Put(d, new Vector3(0f, 0.3f, 0f));
            FoeArt.Weld(d);
            var aerials = new Transform[2];
            for (int s = 0; s < 2; s++)
            {
                Transform a = aerials[s] = FoeArt.Joint(root, s == 0 ? "AerialL" : "AerialR", new Vector3(s == 0 ? -0.8f : 0.8f, 0.05f, 0.2f));
                Kitbash.Of("Cylinderical_Joint").Fit(0.5f).Paint(Livery.Grey, FoeArt.Steel, 0f).Put(a);
                Kitbash.Of("NightAye_Spike").Fit(2.7f).Pivot(0f, 0f, -1f).Mirror(s == 0).Paint(Livery.Blue, Color.white, 0f).Put(a);
                for (int i = 0; i < 3; i++)
                    MeshKit.Child(a, "Vane", MeshKit.Box(new Vector3(0.9f - 0.2f * i, 0.05f, 0.07f)), Skins.Of(Surface.Plate, FoeArt.Steel, 0.5f), new Vector3(0f, 0f, 1f + 0.5f * i), Vector3.zero);
                FoeArt.Weld(a);
            }
            Transform l = FoeArt.Lamp(root, "Lamp", new Vector3(0f, 0.1f, 1.9f), Noise, 0.6f);
            FoeArt.Weld(root, d, aerials[0], aerials[1], l);
        }

        protected override void Rig() { dish = Find("Dish"); aerialL = Find("AerialL"); aerialR = Find("AerialR"); lamp = Find("Lamp"); Tilt = 14f; Agility = 3f; }

        protected override IEnumerator Attack()
        {
            float round = Random.value < 0.5f ? 0.16f : -0.16f;
            yield return Over(3.4f / Haste, k => A += round * Dt);
            yield return Turn(1.2f);
            AudioHub.I.Play(Sfx.Warning, 0.3f, 1.35f);
            if (one == null)
            {
                one = Line(Noise, 9); two = Line(Noise, 9);
                one.Width = two.Width = 0.32f;
                one.Crackle = two.Crackle = 0.16f;
                oneMark = RingBand.Of(G, E); twoMark = RingBand.Of(G, E);
            }
            bare = true;
            float mark = Ship.Angle;
            yield return Over(1.1f / Haste, k =>
            {
                open = Tunnel.EaseOut(k * 1.5f);
                Aim(mark, k);
                one.Warn(k); two.Warn(k);
            });
            AudioHub.I.Play(Sfx.PlayerDie, 0.16f, 1.7f);
            yield return Over(0.65f, k => { Aim(mark, 1f); one.Fire(); two.Fire(); });
            one.Off(); two.Off(); oneMark.Off(); twoMark.Off();
            yield return Over(0.7f, k => open = 1f - Tunnel.EaseInOut(k));
            bare = false;
        }

        void Aim(float mark, float k)
        {
            one.Lay(aerialL.TransformPoint(0f, 0f, 2.6f), Beyond(E.Pos, mark - Aside, 6f));
            two.Lay(aerialR.TransformPoint(0f, 0f, 2.6f), Beyond(E.Pos, mark + Aside, 6f));
            oneMark.Show(mark - Aside - 0.09f, mark - Aside + 0.09f, k);
            twoMark.Show(mark + Aside - 0.09f, mark + Aside + 0.09f, k);
        }

        protected override void Pose()
        {
            spin += Dt * Mathf.Lerp(150f, 20f, open);
            dish.localRotation = Quaternion.Euler(0f, spin, 0f) * Quaternion.Euler(28f, 0f, 0f);
            aerialL.localRotation = Quaternion.Euler(0f, -8f - 34f * open, 0f);
            aerialR.localRotation = Quaternion.Euler(0f, 8f + 34f * open, 0f);
            lamp.localScale = Vector3.one * (bare ? 0.4f + open * Random.Range(0.6f, 1.1f) : Mathf.Repeat(Life * 3f, 1f) < 0.3f ? 0.8f : 0.25f);
            if (over) return;
            flicker -= Dt;
            if (flicker > 0f) return;
            flicker = 0.05f;
            Smother();
        }

        void Smother()
        {
            foreach (Enemy e in G.EnemiesView)
                if (e != null && !e.Dead && e != E && e.Kind != EnemyKind.Gold && !(e.Style is Jammer) && e.transform.Find("Static") == null)
                {
                    Transform f = Foes.Copy("static", e.transform, Fuzz);
                    f.name = "Static";
                    f.gameObject.SetActive(false);
                    lost.Add(new Lost { E = e, Parts = e.Drawn, Fuzz = f });
                }
            for (int i = lost.Count - 1; i >= 0; i--)
            {
                Lost l = lost[i];
                if (l.E == null || l.E.Dead) { lost.RemoveAt(i); continue; }
                bool hide = !bare && l.E.State != Enemy.Phase.Dive && l.E.State != Enemy.Phase.Leave && l.E.Pos.z > Near;
                l.Fuzz.gameObject.SetActive(hide);
                Show(l, !hide || Random.value < 0.1f);
                if (!hide) continue;
                float size = Mathf.Clamp(l.E.Radius, 0.6f, 2f) * 1.5f;
                l.Fuzz.localRotation = Quaternion.Euler(0f, 0f, Random.Range(-7f, 7f) + (Random.value < 0.5f ? 180f : 0f));
                l.Fuzz.localScale = new Vector3(size * Random.Range(0.85f, 1.25f), size * Random.Range(0.8f, 1.1f), size);
                l.Fuzz.localPosition = new Vector3(Random.Range(-0.15f, 0.15f), Random.Range(-0.1f, 0.1f), -0.4f) * size;
            }
        }

        static void Show(Lost l, bool on) { foreach (MeshRenderer r in l.Parts) if (r != null) r.enabled = on; }

        /// <summary>A patch of torn scan lines, longest in the middle.</summary>
        static void Fuzz(Transform root)
        {
            Material pale = Look.Glow(new Color(0.75f, 0.72f, 0.85f), 0.9f), tint = Look.Glow(Noise, 0.8f), dark = Look.Glow(new Color(0.03f, 0.03f, 0.05f), 1f);
            var dice = new System.Random(251);
            float Any(float a, float b) => Mathf.Lerp(a, b, (float)dice.NextDouble());
            for (int i = 0; i < 30; i++)
            {
                float y = Any(-0.8f, 0.8f), wide = Mathf.Sqrt(1f - y * y);
                GameObject d = MeshKit.Child(root, "Dash", MeshKit.Box(Vector3.one), i % 3 == 0 ? dark : i % 3 == 1 ? pale : tint, new Vector3(Any(-0.7f, 0.7f) * wide, y, Any(-0.3f, 0.1f)), Vector3.zero);
                d.transform.localScale = new Vector3(Any(0.12f, 0.6f) * wide, Any(0.03f, 0.075f), 0.03f);
            }
            FoeArt.Weld(root);
        }

        protected override void Ended()
        {
            over = true;
            one = two = null;
            oneMark = twoMark = null;
            foreach (Lost l in lost)
            {
                if (l.E == null || l.E.Dead) continue;
                Show(l, true);
                l.Fuzz.name = "Gone";      // so that another jammer sees it as free at once
                Object.Destroy(l.Fuzz.gameObject);
                Effects.I.Sparks(l.E.Pos, Noise, 3);
            }
            lost.Clear();
        }
    }
}
