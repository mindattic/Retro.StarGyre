using System.Collections;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// The Ambusher (RSG-T250): a hunter folded up inside slabs of whatever drifts here, rock, ice or dead ship. It tumbles down the course
    /// like the rest of the litter, but something in the seams catches the light. Close to, it throws the slabs open on their arms, marks
    /// a stretch of the ring and pounces on it, claws wide. Shoot it while it still thinks it is hidden, or be out of its reach.
    /// </summary>
    public sealed class Ambusher : LairStyle, ILurk
    {
        const float Far = 74f, Close = 16f, Grasp = 0.32f;     // Grasp: radians its claws cover to each side
        static readonly Color Glint = new Color(0.75f, 1f, 0.55f);
        static readonly Vector3 Lens = new Vector3(0.38f, 0.75f, 1.35f);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() => Foes.Add<Ambusher>("Ambusher", new Foe { Hp = 3, Points = 450, Radius = 1.25f, HoldZ = 16f, Near = 11f, Color = new Color(0.75f, 0.95f, 0.5f) });

        readonly Transform[] slabs = new Transform[5];
        Transform heart, clawL, clawR, tipL, tipR, glint;
        RingMark arc;
        float open, snap, tumble = 1f, seen, roll;

        protected override void Build(Transform root)
        {
            Transform h = FoeArt.Joint(root, "Heart", Vector3.zero);
            Kitbash.Of("AstroEagle_Cockpit").Fit(1.7f).Paint(Livery.Grey, new Color(0.5f, 0.55f, 0.45f), 0f).Put(h, new Vector3(0f, 0f, 0.35f));
            Kitbash.Of("GalaxyRaptor_Engine").Fit(1.3f).Paint(Livery.Grey, FoeArt.Steel, 0f).Put(h, new Vector3(0f, 0f, -0.75f));
            FoeArt.Jet(h, new Vector3(0f, 0f, -1.3f), 0.42f, 1.5f, new Color(0.8f, 1f, 0.5f));
            var arms = new Transform[2];
            for (int s = 0; s < 2; s++)
            {
                bool left = s == 0;
                Transform a = arms[s] = FoeArt.Joint(h, left ? "ClawL" : "ClawR", new Vector3(left ? -0.4f : 0.4f, -0.1f, 0.1f));
                Kitbash.Of("Bridge_TurretNeck").Fit(0.45f).Paint(Livery.Grey, FoeArt.Steel, 0f).Put(a);
                Kitbash.Of("ProtonLegacy_Arm").Fit(1.5f).Pivot(0f, 0f, -1f).Mirror(left).Paint(Livery.Grey, new Color(0.45f, 0.5f, 0.4f), 0f).Put(a);
                Transform t = FoeArt.Joint(a, left ? "TipL" : "TipR", new Vector3(0f, 0f, 1.4f));
                for (int i = 0; i < 3; i++)
                    Kitbash.Of("CraizanStar_Wing2").Fill(0.16f, 0.5f, 1.5f - 0.2f * Mathf.Abs(i - 1)).Pivot(0f, 0f, 1f).Paint(Livery.Grey, new Color(0.72f, 0.74f, 0.7f), 0f).Put(t, new Vector3(0f, (i - 1) * 0.22f, 0f), new Vector3((i - 1) * 20f, 180f, left ? 90f : -90f));
                FoeArt.Weld(t);
                FoeArt.Weld(a, t);
            }
            FoeArt.Weld(h, arms);
            Transform g = FoeArt.Joint(root, "Glint", Lens);
            MeshKit.Child(g, "Star", MeshKit.Star(4, 0.9f, 0.05f, 0.02f), Look.Glow(Glint, 4f), Vector3.zero, Vector3.zero);
            var keep = new Transform[slabs.Length + 2];
            keep[slabs.Length] = h; keep[slabs.Length + 1] = g;
            for (int i = 0; i < slabs.Length; i++)
            {
                // Broken lumps that close on each other round the hunter, each on a strut behind it.
                Transform s = keep[i] = FoeArt.Joint(root, "Slab" + i, new Vector3(0f, 0f, -0.55f));
                Transform hinge = FoeArt.Joint(s, "Hinge", Vector3.zero, new Vector3(0f, 0f, i * 72f + 20f));
                Transform lump = MeshKit.Child(hinge, "Shell", MeshKit.Ico(1f, 1, 0.34f, 40 + i), Skins.Of(Surface.Rock, FoeArt.Steel, 2f), new Vector3(0f, 0.78f, 0.55f), new Vector3(i * 31f, i * 57f, i * 13f)).transform;
                lump.localScale = new Vector3(1.05f, 0.62f + 0.12f * (i % 2), 1.45f - 0.13f * i);
                Kitbash.Of("SpaceSphinx_PipeSec").Fill(0.14f, 0.2f, 1.1f).Pivot(0f, 0f, -1f).Paint(Livery.Grey, FoeArt.Steel, 0f).Put(hinge, new Vector3(0f, 0.25f, 0f), new Vector3(-22f, 0f, 0f));
            }
            FoeArt.Weld(root, keep);
        }

        protected override void Rig()
        {
            heart = Find("Heart"); clawL = Find("ClawL"); clawR = Find("ClawR"); tipL = Find("TipL"); tipR = Find("TipR"); glint = Find("Glint");
            Material skin = Lair.Skin;
            for (int i = 0; i < slabs.Length; i++)
            {
                slabs[i] = Find("Slab" + i);
                foreach (MeshRenderer r in slabs[i].GetComponentsInChildren<MeshRenderer>()) if (r.name == "Shell") r.sharedMaterial = skin;
            }
        }

        protected override IEnumerator Attack()
        {
            // Drifting in: wide of the line of fire at first, then on it, with a flash off its lens now and then.
            if (!Fresh()) yield return Away();
            Busy = true;
            Throttle = 0f;
            tumble = 1f;
            open = 0f;
            float turn = Random.Range(-0.25f, 0.25f), next = 0.5f;
            A = Ship.Angle + Random.Range(-0.8f, 0.8f);
            yield return Over((3.4f + 0.5f * Index) / Haste, k =>
            {
                Z = Mathf.Lerp(Far, Close, k);
                S = Mathf.Lerp(2.1f, 1f, Tunnel.EaseInOut(k * 1.7f));
                A += turn * Dt;
                next -= Dt;
                if (next > 0f) return;
                next = Mathf.Lerp(1.1f, 0.38f, k);
                seen = 1f;
                if (k > 0.35f) AudioHub.I.Play(Sfx.Ping, 0.18f, 2f);
            });
            Busy = false;
            yield return Turn();
            Ask(ref arc);
            AudioHub.I.Play(Sfx.Warning, 0.35f, 1.35f);
            seen = 1f;
            yield return Over(1.05f / Haste, k =>
            {
                open = Tunnel.EaseOut(k * 1.9f);
                tumble = 1f - Mathf.Clamp01(k * 2.5f);
                if (k < 0.5f) Track(Ship.Angle, 1.7f);
                Z = Close + 1.6f * Tunnel.EaseInOut(k);
                Throttle = 2f * k * k;
                arc.Show(A - Grasp, A + Grasp, k);
            });
            Busy = true;
            AudioHub.I.Play(Sfx.Roll, 0.55f, 0.9f);
            float from = Z;
            yield return Over(0.62f, k =>
            {
                Z = Mathf.Lerp(from, -9f, k * k * 0.55f + k * 0.45f);
                snap = Mathf.Clamp01(1f - Mathf.Abs(Z) / 5f);
                Throttle = 2.4f;
                if (Mathf.Abs(Z) < 1.3f && Ship.Alive && !Ship.Shielded && Vector2.Distance(E.Pos, Ship.Position) < Grasp * Tunnel.RingRadius) { if (G.PlayerMeets(E.Pos)) E.Hit(99, G); }
                if (Z < 0f) Off(arc);
            });
            Off(arc);
            snap = 0f;
        }

        /// <summary>Round the outside, past the ship and away down the course, folding up as it goes.</summary>
        IEnumerator Away()
        {
            Busy = true;
            float z0 = Z, s0 = S;
            if (z0 < 0f) yield return Over(0.4f, k => { S = Mathf.Lerp(s0, 2.6f, k); Z = z0 - 4f * k; });
            float z1 = Z, s1 = S;
            yield return Over(1.7f, k =>
            {
                Z = Mathf.Lerp(z1, Far, k);
                S = Mathf.Lerp(s1, 2.4f, k * 3f);
                Heading = Vector3.forward;
                Throttle = 1.8f;
                open = 1f - Tunnel.EaseInOut((k - 0.5f) * 2f);
                tumble = 1f - open;
            });
            Heading = Vector3.zero;
        }

        protected override void Pose()
        {
            seen = Mathf.MoveTowards(seen, 0f, Dt * 3.2f);
            roll += Dt * 34f * tumble;
            Quaternion spin = Quaternion.Slerp(Quaternion.identity, Quaternion.Euler(roll * 0.7f, roll * 0.45f, roll), tumble);
            for (int i = 0; i < slabs.Length; i++)
            {
                Vector3 axis = Quaternion.Euler(0f, 0f, i * 72f + 20f) * Vector3.right;
                slabs[i].localRotation = spin * Quaternion.AngleAxis(-open * (96f + 6f * Mathf.Sin(Life * 4f + i)), axis);
                slabs[i].localPosition = spin * new Vector3(0f, 0f, -0.55f - 0.35f * open);
            }
            heart.localRotation = spin;
            heart.localScale = Vector3.one * Mathf.Lerp(0.55f, 1f, open);
            glint.position = E.Pos + Vector3.back * 1.7f + glint.parent.rotation * new Vector3(Lens.x, Lens.y, 0f);        // always on the side you see
            glint.rotation = Quaternion.Euler(0f, 0f, Life * 50f);
            glint.localScale = Vector3.one * (seen * 1.8f * (1f + E.Pos.z / 40f));
            float reach = Mathf.Lerp(172f, 62f, open) - 40f * snap, grip = Mathf.Lerp(150f, -8f, open) - 62f * snap;
            clawL.localRotation = Quaternion.Euler(0f, -reach, 0f);
            clawR.localRotation = Quaternion.Euler(0f, reach, 0f);
            tipL.localRotation = Quaternion.Euler(0f, -grip, 0f);
            tipR.localRotation = Quaternion.Euler(0f, grip, 0f);
        }
    }
}
