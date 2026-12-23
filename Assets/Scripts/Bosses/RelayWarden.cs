using System.Collections;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Level 1 boss (RSG-T19): a relay station with four turret pods on its rim around an armoured core.
    /// Phase 1: the pods fire aimed bursts and the hull throws ring volleys with one safe gap; the station turns,
    /// and reverses now and then. Phase 2 (all pods gone): the armour opens, the core is exposed and attacks faster.
    /// </summary>
    public sealed class RelayWarden : Boss
    {
        public override string Title => "RELAY WARDEN";
        public override string Subtitle => "Break the four pods, then the core";
        protected override float Toughness => 1.8f;

        Transform hull, cover, coreT;
        Transform[] plates;
        float open;

        protected override void Build()
        {
            float R = Tunnel.ConeRadius(Z);
            Color metal = new Color(0.36f, 0.4f, 0.48f);
            Color trim = new Color(0.3f, 0.9f, 1f);

            hull = NewNode("Hull");
            MeshKit.Child(hull, "Disc", MeshKit.Prism(8, R * 0.82f, 2.4f, Mathf.PI / 8f), Look.Lit(metal, 0.03f), Vector3.zero, Vector3.zero);
            MeshKit.Child(hull, "Rim", MeshKit.Arc(R * 0.8f, R * 0.88f, 0f, Tunnel.TwoPi, 32, 2.8f), Look.Glow(trim, 1.4f), Vector3.zero, Vector3.zero);
            for (int i = 0; i < 8; i++)
            {
                float a = i * Tunnel.TwoPi / 8f + Mathf.PI / 8f;
                MeshKit.Child(hull, "Spoke" + i, MeshKit.Box(new Vector3(0.35f, R * 0.5f, 0.3f)), Look.Lit(new Color(0.25f, 0.28f, 0.34f)),
                    new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0) * R * 0.5f + new Vector3(0, 0, -1.35f), new Vector3(0, 0, a * Mathf.Rad2Deg - 90f));
            }

            coreT = NewNode("Core");
            coreT.localPosition = new Vector3(0, 0, -0.6f);
            MeshKit.Child(coreT, "Orb", MeshKit.Ico(R * 0.34f, 1), Look.Glow(new Color(0.35f, 1f, 0.95f), 2.2f), Vector3.zero, Vector3.zero);
            MeshKit.Child(coreT, "Halo", MeshKit.Circle(R * 0.42f, 40), Look.Glow(Color.white, 2f), new Vector3(0, 0, -0.5f), Vector3.zero);
            Core = new Part { Name = "Core", T = coreT, Hp = 110, Max = 110, Color = new Color(0.35f, 1f, 0.95f), Size = 2f };

            cover = NewNode("Armour");
            cover.localPosition = new Vector3(0, 0, -1.7f);
            plates = new Transform[4];
            for (int i = 0; i < 4; i++)
            {
                Transform p = new GameObject("Plate" + i).transform;
                p.SetParent(cover, false);
                p.localRotation = Quaternion.Euler(0, 0, i * 90f + 45f);
                MeshKit.Child(p, "Slab", MeshKit.Arc(0f, R * 0.5f, -Mathf.PI / 4f + 0.03f, Mathf.PI / 2f - 0.06f, 5, 0.5f), Look.Lit(new Color(0.5f, 0.52f, 0.6f), 0.02f), Vector3.zero, Vector3.zero);
                MeshKit.Child(p, "Light", MeshKit.Box(new Vector3(0.25f, 0.25f, 0.2f)), Look.Glow(Look.Danger, 2.5f), new Vector3(R * 0.32f, 0, -0.3f), Vector3.zero);
                plates[i] = p;
            }

            for (int i = 0; i < 4; i++)
            {
                Transform pod = NewNode("Pod" + i);
                MeshKit.Child(pod, "Body", MeshKit.Prism(6, 0.85f, 1.6f), Look.Lit(new Color(0.85f, 0.5f, 0.25f), 0.35f), Vector3.zero, Vector3.zero);
                MeshKit.Child(pod, "Gun", MeshKit.Box(new Vector3(0.3f, 1.1f, 0.3f)), Look.Lit(new Color(0.3f, 0.3f, 0.35f)), new Vector3(0, 0.9f, -0.4f), Vector3.zero);
                MeshKit.Child(pod, "Eye", MeshKit.Octa(0.35f, 0.35f, 0.25f), Look.Glow(new Color(1f, 0.55f, 0.2f), 3f), new Vector3(0, 0, -0.9f), Vector3.zero);
                AddPart("Pod" + i, pod, i * Mathf.PI * 0.5f, 0.36f, 30, new Color(1f, 0.55f, 0.2f), 1.2f, 1.0f).ZOffset = -1.2f;
            }
            SpinSpeed = 0.38f;
        }

        protected override void Animate(float dt)
        {
            hull.localRotation = Quaternion.Euler(0, 0, Spin * Mathf.Rad2Deg);
            cover.localRotation = Quaternion.Euler(0, 0, Spin * Mathf.Rad2Deg);
            open = Mathf.MoveTowards(open, CoreOpen ? 1f : 0f, dt * 1.6f);
            float R = Tunnel.ConeRadius(Z);
            for (int i = 0; i < plates.Length; i++)
            {
                float a = (i * 90f + 45f) * Mathf.Deg2Rad;
                plates[i].localPosition = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0) * R * 0.45f * Tunnel.EaseInOut(open);
            }
            coreT.localRotation = Quaternion.Euler(FightTime * 40f, FightTime * 55f, 0);
        }

        protected override void OnPartDestroyed(Part p)
        {
            SpinSpeed = Mathf.Sign(SpinSpeed) * (Mathf.Abs(SpinSpeed) + 0.08f);
            if (!AnyPartAlive)
            {
                CoreOpen = true;
                AudioHub.I.Play(Sfx.Warning, 0.6f, 1.3f);
                Juice.I.Shake(0.5f);
            }
        }

        protected override IEnumerator Fight()
        {
            yield return Wait(0.6f);
            while (true)
            {
                if (!CoreOpen)
                {
                    Part shooter = RandomLivePart();
                    if (shooter != null) yield return AimedBurst(() => PartPos(shooter), 3, 0.2f, 17f, () => !shooter.Alive);
                    yield return Wait(0.7f);
                    yield return RingVolley(10, 70f, 12f);
                    yield return Wait(1.1f);
                    if (Random.value < 0.4f) SpinSpeed = -SpinSpeed;
                    shooter = RandomLivePart();
                    if (shooter != null) yield return AimedBurst(() => PartPos(shooter), 4, 0.16f, 19f, () => !shooter.Alive);
                    yield return Wait(1.0f);
                }
                else
                {
                    yield return RingVolley(14, 60f, 14f);
                    yield return Wait(0.8f);
                    yield return SpiralStream(18, 0.36f, 0.075f, 15f);
                    yield return Wait(0.6f);
                    yield return AimedBurst(() => CentrePos, 5, 0.14f, 21f);
                    yield return Wait(0.9f);
                    SpinSpeed = -SpinSpeed;
                }
            }
        }
    }
}
