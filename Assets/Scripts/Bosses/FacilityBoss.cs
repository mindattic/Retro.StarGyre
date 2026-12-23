using System.Collections;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Sector 14 boss (RSG-T73): the WARDEN, the facility's security intelligence, held in a containment frame at the
    /// end of the hall. Its eye - a red lens in an armoured iris - sits behind four turret pods on robot arms that
    /// swing round the ring. Phase 1: the pods snipe and fire volleys while a red alarm strobes. Phase 2 (pods gone):
    /// the iris opens and the eye fights back with sweeping beams, spirals and tight ring volleys, and its frame
    /// turns faster. Its death is a chain of blasts through the frame.
    /// </summary>
    public sealed class FacilityBoss : Boss
    {
        public override string Title => "THE WARDEN";
        public override string Subtitle => "Destroy its turret pods, then the eye behind the iris";
        protected override float Toughness => 1.9f;
        public override float Z => 18f;

        static readonly Color Frame = new Color(0.55f, 0.6f, 0.68f);
        static readonly Color FrameDark = new Color(0.28f, 0.31f, 0.37f);
        static readonly Color Orange = new Color(1f, 0.5f, 0.1f);
        static readonly Color Eye = new Color(1f, 0.12f, 0.1f);
        static readonly Color Holo = new Color(0.35f, 0.85f, 1f);

        Transform frame, iris, eye;
        Transform[] blades, arms, lights;
        float open;

        protected override void Build()
        {
            float R = Tunnel.ConeRadius(Z);

            // The containment frame: an octagon of heavy girders with hazard-striped clamps and warning lights.
            frame = NewNode("Frame");
            for (int i = 0; i < 8; i++)
            {
                float a = (i + 0.5f) * Tunnel.TwoPi / 8f;
                Vector3 at = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * R * 0.9f;
                MeshKit.Child(frame, "Girder" + i, MeshKit.Box(new Vector3(R * 0.72f, 0.7f, 1.4f)), Look.Lit(Frame, 0.02f), at, new Vector3(0f, 0f, a * Mathf.Rad2Deg + 90f));
            }
            lights = new Transform[8];
            for (int i = 0; i < 8; i++)
            {
                float a = i * Tunnel.TwoPi / 8f;
                Vector3 at = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * R * 0.93f;
                MeshKit.Child(frame, "Clamp" + i, MeshKit.Box(new Vector3(1.1f, 1.1f, 1.8f)), Look.Lit(Orange, 0.12f), at, new Vector3(0f, 0f, a * Mathf.Rad2Deg));
                lights[i] = MeshKit.Child(frame, "Light" + i, MeshKit.Box(new Vector3(0.4f, 0.4f, 0.3f)), Look.Glow(Eye, 3f), at + new Vector3(0f, 0f, -1f), Vector3.zero).transform;
            }
            // Holo read-outs round the inside of the frame.
            for (int i = 0; i < 4; i++)
            {
                float a = (i + 0.5f) * Tunnel.TwoPi / 4f;
                MeshKit.Child(frame, "Readout" + i, MeshKit.Box(new Vector3(2.2f, 1.2f, 0.05f)), Look.Glow(Holo, 1.2f),
                    new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * R * 0.66f + new Vector3(0f, 0f, 0.4f), new Vector3(0f, 0f, a * Mathf.Rad2Deg + 90f));
            }

            // The eye, and the iris of armoured blades that hides it until the pods are gone.
            eye = NewNode("Eye");
            eye.localPosition = new Vector3(0f, 0f, 0.4f);
            MeshKit.Child(eye, "Socket", MeshKit.Prism(16, R * 0.34f, 1.2f), Look.Lit(FrameDark), new Vector3(0f, 0f, 0.5f), Vector3.zero);
            MeshKit.Child(eye, "Lens", MeshKit.Ico(R * 0.24f, 1), Look.Glow(Eye, 2.8f), Vector3.zero, Vector3.zero);
            MeshKit.Child(eye, "Pupil", MeshKit.Prism(12, R * 0.08f, 0.2f), Look.Glow(new Color(1f, 0.85f, 0.6f), 3.5f), new Vector3(0f, 0f, -R * 0.22f), Vector3.zero);
            Core = new Part { Name = "Eye", T = eye, Hp = 160, Max = 160, Color = Eye, Size = 2.2f };

            iris = NewNode("Iris");
            iris.localPosition = new Vector3(0f, 0f, -0.6f);
            blades = new Transform[6];
            for (int i = 0; i < 6; i++)
            {
                var pivot = new GameObject("BladePivot" + i).transform;
                pivot.SetParent(iris, false);
                pivot.localRotation = Quaternion.Euler(0f, 0f, i * 60f);
                MeshKit.Child(pivot, "Blade", MeshKit.Pyramid(3, R * 0.2f, R * 0.36f), Look.Lit(i % 2 == 0 ? Frame : FrameDark, 0.02f),
                    new Vector3(0f, R * 0.2f, 0f), new Vector3(0f, 0f, 180f));
                blades[i] = pivot;
            }

            // Four turret pods on robot arms: the targetable parts of phase 1.
            arms = new Transform[4];
            for (int i = 0; i < 4; i++)
            {
                Transform pod = NewNode("Pod" + i);
                MeshKit.Child(pod, "Body", MeshKit.Box(new Vector3(1.3f, 1.1f, 1.3f)), Look.Lit(Frame, 0.03f), Vector3.zero, Vector3.zero);
                MeshKit.Child(pod, "Stripe", MeshKit.Box(new Vector3(1.32f, 0.22f, 1.32f)), Look.Lit(Orange, 0.15f), new Vector3(0f, 0.25f, 0f), Vector3.zero);
                MeshKit.Child(pod, "BarrelA", MeshKit.Box(new Vector3(0.2f, 0.2f, 1f)), Look.Lit(FrameDark), new Vector3(-0.28f, -0.1f, -0.8f), Vector3.zero);
                MeshKit.Child(pod, "BarrelB", MeshKit.Box(new Vector3(0.2f, 0.2f, 1f)), Look.Lit(FrameDark), new Vector3(0.28f, -0.1f, -0.8f), Vector3.zero);
                MeshKit.Child(pod, "Lens", MeshKit.Prism(8, 0.22f, 0.1f), Look.Glow(Eye, 3.2f), new Vector3(0f, 0.15f, -0.68f), Vector3.zero);
                AddPart("Pod" + i, pod, i * Tunnel.TwoPi / 4f + Mathf.PI / 4f, 0.4f, 36, Orange, 1.3f, 0.82f).ZOffset = -1.6f;

                // The arm reaching from the frame's centre out to the pod, drawn in Animate.
                arms[i] = MeshKit.Make("Arm" + i, MeshKit.Box(new Vector3(0.4f, 1f, 0.4f)), Look.Lit(Orange, 0.1f), transform).transform;
            }
            SpinSpeed = 0.45f;
        }

        protected override void Animate(float dt)
        {
            frame.localRotation = Quaternion.Euler(0f, 0f, -Spin * Mathf.Rad2Deg * 0.25f);
            open = Mathf.MoveTowards(open, CoreOpen ? 1f : 0f, dt * 1.2f);
            iris.localRotation = Quaternion.Euler(0f, 0f, FightTime * 20f + open * 90f);
            float R = Tunnel.ConeRadius(Z);
            for (int i = 0; i < blades.Length; i++)
            {
                // Each blade slides outward along its own radius as the iris opens.
                blades[i].localPosition = blades[i].localRotation * new Vector3(0f, open * R * 0.4f, 0f);
                blades[i].localScale = Vector3.one * (1f - open * 0.4f);
            }
            // The eye looks for you: the lens leans toward the ship's angle.
            float look = G.Player.Alive ? G.Player.Angle : 0f;
            Vector3 lean = new Vector3(Mathf.Cos(look), Mathf.Sin(look), 0f) * 0.6f;
            float reach = 0.4f + open * 0.6f;
            eye.localPosition = new Vector3(lean.x * reach, lean.y * reach, 0.4f);
            eye.localScale = Vector3.one * (1f + Mathf.Sin(FightTime * (CoreOpen ? 8f : 2.5f)) * 0.05f);

            // Alarm strobe on the frame's lights.
            bool strobe = Mathf.Repeat(FightTime * (CoreOpen ? 4f : 1.5f), 1f) < 0.5f;
            for (int i = 0; i < lights.Length; i++)
                lights[i].localScale = Vector3.one * ((strobe ^ (i % 2 == 0)) ? 1f : 0.35f);

            for (int i = 0; i < arms.Length; i++)
            {
                Part p = Parts[i];
                bool show = p.Alive;
                if (arms[i].gameObject.activeSelf != show) arms[i].gameObject.SetActive(show);
                if (!show) continue;
                Vector3 from = CentrePos + new Vector3(0f, 0f, -0.6f);
                Vector3 to = PartPos(p);
                Vector3 d = to - from;
                arms[i].position = from + d * 0.5f;
                arms[i].rotation = Quaternion.FromToRotation(Vector3.up, d.normalized);
                arms[i].localScale = new Vector3(1f, d.magnitude, 1f);
            }
        }

        protected override void OnPartDestroyed(Part p)
        {
            SpinSpeed *= 1.18f;
            if (!AnyPartAlive)
            {
                CoreOpen = true;
                AudioHub.I.Play(Sfx.Warning, 0.8f, 0.8f);
                Juice.I.Shake(0.6f);
                Juice.I.Flash(Eye, 0.35f);
            }
        }

        protected override IEnumerator Fight()
        {
            yield return Wait(0.6f);
            while (true)
            {
                if (!CoreOpen)
                {
                    // The pods take turns sniping, then the frame fires a volley with a gap.
                    for (int k = 0; k < 2; k++)
                    {
                        Part pod = RandomLivePart();
                        if (pod != null) yield return AimedBurst(() => PartPos(pod), 3, 0.16f, 18f, () => !pod.Alive);
                        yield return Wait(0.45f);
                    }
                    yield return RingVolley(12, 70f, 13f);
                    yield return Wait(0.8f);
                    yield return SpiralStream(10, 0.55f, 0.1f, 14f, () => { Part q = RandomLivePart(); return q != null ? PartPos(q) : CentrePos; });
                    yield return Wait(0.9f);
                }
                else
                {
                    float start = PlayerReady ? G.Player.Angle + Mathf.PI * 0.8f : 0f;
                    float dir = Random.value < 0.5f ? 1f : -1f;
                    yield return SweepBeam(start, 1.1f * dir, 1.0f, 3.2f, 0.15f);
                    yield return Wait(0.4f);
                    yield return AimedBurst(() => CentrePos, 6, 0.11f, 21f);
                    yield return Wait(0.5f);
                    yield return RingVolley(16, 55f, 14f);
                    yield return Wait(0.5f);
                    yield return SpiralStream(22, 0.3f, 0.06f, 15f);
                    yield return Wait(0.8f);
                }
            }
        }
    }
}
