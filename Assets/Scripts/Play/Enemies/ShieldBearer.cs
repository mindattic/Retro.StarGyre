using System.Collections;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// The Shield Bearer (RSG-T249): a gunship that keeps station in front of the others, holding two curved plates on jointed arms.
    /// Shut, they stop every shot over a wide arc. Their edge lights turn from amber to red, they swing apart, and it fires past them:
    /// first a bracket with room in the middle, then one down the middle. Open is when to hit it, or go round and shoot its neighbours.
    /// </summary>
    public sealed class ShieldBearer : AttackStyle
    {
        const float Half = 0.4f, Out = 2f;      // radians each side, and how far in front of it the plates are
        const int Volleys = 2;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() => Foes.Add<ShieldBearer>("ShieldBearer", new Foe { Hp = 6, Points = 550, Radius = 1.15f, HoldZ = 7.8f, Near = 7.5f, Big = true, Color = new Color(0.55f, 0.75f, 1f) });

        Transform leafL, leafR;
        MeshRenderer[] rims;
        float open, alarm, rang;

        protected override void Build(Transform root)
        {
            FoeArt.Ship(root, "SpaceExcalibur", 2, Livery.Blue, 3.1f);
            for (int s = -1; s <= 1; s += 2)
            {
                FoeArt.Jet(root, new Vector3(s * 0.45f, 0f, -1.55f), 0.3f, 1f, new Color(0.4f, 0.75f, 1f));
                Kitbash.Of("Bridge_TurretGattling").Fit(1.5f).Paint(Livery.Grey, FoeArt.Steel, 0f).Put(root, new Vector3(s * 0.5f, -0.35f, 0.5f));
            }
            var leaves = new Transform[2];
            for (int s = 0; s < 2; s++)
            {
                bool left = s == 0;
                float way = left ? -1f : 1f, wide = 7.6f * Half;
                Transform l = leaves[s] = FoeArt.Joint(root, left ? "LeafL" : "LeafR", new Vector3(way * 0.35f, -0.1f, 0f));
                // Curved like the ring, so that it covers the same angle all along.
                Vector3 Face(float u, float v) => new Vector3(way * (u * wide - 0.35f), 0.1f + u * u * wide * wide / 15f + Mathf.Lerp(-1.15f, 1.15f, v) * (1f - 0.3f * u * u), Out - 0.35f * u * u);
                // Three great slabs on a dark frame that shows in the seams, each with a worn, paler edge round its face.
                Slab(l, "bearer frame" + s, 0f, 1f, 0.03f, 0f, 0.05f, new Color(0.03f, 0.035f, 0.04f), 3f);
                for (int i = 0; i < 3; i++)
                {
                    float from = i / 3f + 0.012f, to = (i + 1) / 3f - 0.012f;
                    Slab(l, "bearer slab" + s + i, from, to, 0f, 0.05f, 0.08f, new Color(0.17f, 0.18f, 0.2f), 4f);
                    Slab(l, "bearer face" + s + i, from + 0.022f, to - 0.022f, 0.05f, 0.13f, 0.05f, new Color(0.065f, 0.075f, 0.095f), 6f);
                }
                void Slab(Transform on, string key, float u0, float u1, float inset, float ahead, float thick, Color metal, float tile)
                {
                    Mesh m = Foundry.Sheet(key, 5, 4, (u, v) => Face(Mathf.Lerp(u0, u1, u), Mathf.Lerp(inset, 1f - inset, v)) + new Vector3(0f, 0f, ahead), (u, v) => thick);
                    MeshKit.Child(on, "Slab", m, Skins.Of(Surface.Plate, metal, tile), Vector3.zero, Vector3.zero);
                }
                Vector3 hold = Face(0.55f, 0.5f);
                Transform arm = Kitbash.Of("StriderOx_Arm").Deep(new Vector3(hold.x, hold.y, hold.z).magnitude).Pivot(0f, 0f, -1f).Mirror(left).Paint(Livery.Grey, FoeArt.Steel, 0f).Put(l);
                arm.localRotation = Quaternion.LookRotation(hold);
                Kitbash.Of("Cylinderical_Joint").Fit(0.6f).Paint(Livery.Grey, FoeArt.Steel, 0f).Put(l);
                Transform rim = FoeArt.Joint(l, left ? "RimL" : "RimR", Vector3.zero);
                foreach (float edge in new[] { -0.012f, 1.012f })
                    MeshKit.Child(rim, "Edge", Foundry.Rod("bearer edge" + s + edge, 5, 0.024f, 0.024f, Face(0.05f, edge), Face(0.35f, edge), Face(0.7f, edge), Face(0.97f, edge)), Look.Glow(new Color(1f, 0.7f, 0.25f), 1.8f), new Vector3(0f, 0f, 0.1f), Vector3.zero);
                FoeArt.Weld(rim);
                FoeArt.Weld(l, rim);
            }
            FoeArt.Weld(root, leaves);
        }

        protected override void Rig()
        {
            leafL = Find("LeafL"); leafR = Find("LeafR"); rims = new[] { Find("RimL").GetComponentInChildren<MeshRenderer>(), Find("RimR").GetComponentInChildren<MeshRenderer>() };
            Tilt = 0f; Lean = 0f; Agility = 14f;     // the plates have to stand where they are said to
        }

        protected override IEnumerator Attack()
        {
            float round = UnityEngine.Random.value < 0.5f ? 0.2f : -0.2f;
            // In front of whoever works from the back, if anyone does (RSG-T312).
            yield return Over(2.6f / Haste, k => { float ward = Escort.Ward(G, E); if (float.IsNaN(ward)) A += round * Dt; else Track(ward, 0.6f); });
            yield return Turn();
            AudioHub.I.Play(Sfx.Warning, 0.25f, 1.1f);
            yield return Over(0.65f, k => alarm = k);
            yield return Over(0.35f, k => open = Tunnel.EaseInOut(k));
            for (int v = 0; v < Volleys; v++)
            {
                float aim = Ship.Angle;
                foreach (float wide in new[] { -0.74f, -0.38f, 0.38f, 0.74f }) Fire(aim + wide, 0.8f);      // slow enough to see the way through
                yield return Wait(0.5f / Haste);
                Fire(Ship.Angle, 1f);
                yield return Wait(0.5f / Haste);
            }
            yield return Wait(0.5f);
            yield return Over(0.45f, k => { open = 1f - Tunnel.EaseInOut(k); alarm = 1f - k; });
        }

        void Fire(float angle, float pace)
        {
            if (!Ship.Alive) return;
            Vector3 from = Tunnel.Point(A, Z - 1.4f);
            G.Shots.FireEnemy(from, angle, ShotSpeed * pace);
            Effects.I.Muzzle(from, new Color(1f, 0.5f, 0.6f), 0.7f);
        }

        public override bool Covers(float angle, float prevZ, float z, out float at)
        {
            at = E.Pos.z - Out;
            return open < 0.4f && E.State != Enemy.Phase.Leave && prevZ <= at && z >= at && Mathf.Abs(Tunnel.Delta(Tunnel.AngleOf(E.Pos), angle)) < Half;
        }

        public override void Stopped(float angle)
        {
            if (Life - rang < 0.09f) return;
            rang = Life;
            AudioHub.I.Play(Sfx.Hit, 0.4f, 0.55f);
            Effects.I.Sparks(Tunnel.Point(angle, E.Pos.z - Out - 0.2f), new Color(1f, 0.8f, 0.5f), 4);
        }

        protected override void Pose()
        {
            float shock = Mathf.Max(0f, 1f - (Life - rang) * 9f) * (rang > 0f ? 5f : 0f), shake = alarm * (1f - open) * 2.5f * Mathf.Sin(Life * 45f);
            leafL.localRotation = Quaternion.Euler(0f, -82f * open - shake, shock);
            leafR.localRotation = Quaternion.Euler(0f, 82f * open + shake, -shock);
            Color c = Color.Lerp(new Color(1f, 0.7f, 0.25f), new Color(1f, 0.08f, 0.05f), alarm) * (0.9f + 2.7f * alarm);
            foreach (MeshRenderer r in rims) Look.Fade(r, c, Color.black, 0.999f);
        }
    }
}
