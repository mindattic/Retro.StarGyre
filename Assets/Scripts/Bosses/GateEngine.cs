using System.Collections;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Level 3 boss (RSG-T21): the engine that drives the Furnace Gate. Three shield generators turn on its ring
    /// and keep a shield around the reactor core. Phase 1: ring volleys and generator bursts. Phase 2 (generators
    /// gone): the shield drops and the core fights back with a telegraphed sweeping beam, spiral streams and
    /// tighter volleys. Its death is a long chain of explosions.
    /// </summary>
    public sealed class GateEngine : Boss
    {
        public override string Title => "GATE ENGINE";
        public override string Subtitle => "Destroy the shield generators, then the reactor";
        protected override float Toughness => 1.7f;
        public override float Z => 18f;

        Transform frame, inner, reactor;
        Transform[] shieldRings;
        float shield = 1f;
        readonly Color hot = new Color(1f, 0.55f, 0.15f);

        protected override void Build()
        {
            float R = Tunnel.ConeRadius(Z);
            frame = NewNode("Frame");
            MeshKit.Child(frame, "Outer", MeshKit.Arc(R * 0.72f, R * 0.95f, 0f, Tunnel.TwoPi, 36, 2.2f), Look.Lit(new Color(0.3f, 0.27f, 0.26f), 0.02f), Vector3.zero, Vector3.zero);
            for (int i = 0; i < 12; i++)
            {
                float a = i * Tunnel.TwoPi / 12f;
                MeshKit.Child(frame, "Vent" + i, MeshKit.Box(new Vector3(0.5f, 0.9f, 0.3f)), Look.Glow(hot, 1.6f),
                    new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0) * R * 0.835f + new Vector3(0, 0, -1.2f), new Vector3(0, 0, a * Mathf.Rad2Deg));
            }
            inner = NewNode("Inner");
            MeshKit.Child(inner, "Hub", MeshKit.Prism(6, R * 0.5f, 1.6f), Look.Lit(new Color(0.35f, 0.32f, 0.3f), 0.03f), new Vector3(0, 0, 0.6f), Vector3.zero);
            for (int i = 0; i < 3; i++)
            {
                float a = i * Tunnel.TwoPi / 3f;
                MeshKit.Child(inner, "Strut" + i, MeshKit.Box(new Vector3(0.6f, R * 0.4f, 0.6f)), Look.Lit(new Color(0.45f, 0.4f, 0.36f)),
                    new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0) * R * 0.55f, new Vector3(0, 0, a * Mathf.Rad2Deg - 90f));
            }

            reactor = NewNode("Reactor");
            reactor.localPosition = new Vector3(0, 0, -0.4f);
            MeshKit.Child(reactor, "Core", MeshKit.Ico(R * 0.3f, 1), Look.Glow(new Color(1f, 0.85f, 0.45f), 2.6f), Vector3.zero, Vector3.zero);
            Core = new Part { Name = "Reactor", T = reactor, Hp = 150, Max = 150, Color = new Color(1f, 0.8f, 0.4f), Size = 2.2f };

            shieldRings = new Transform[3];
            for (int i = 0; i < 3; i++)
            {
                shieldRings[i] = MeshKit.Make("Shield" + i, MeshKit.Circle(R * 0.42f, 48), Look.Glow(new Color(0.4f, 0.8f, 1f), 2.2f), transform).transform;
                shieldRings[i].localPosition = new Vector3(0, 0, -0.6f);
            }

            for (int i = 0; i < 3; i++)
            {
                Transform gen = NewNode("Generator" + i);
                MeshKit.Child(gen, "Body", MeshKit.Octa(1.0f, 1.25f, 0.8f), Look.Lit(new Color(0.3f, 0.45f, 0.6f), 0.05f), Vector3.zero, Vector3.zero);
                MeshKit.Child(gen, "Coil", MeshKit.Prism(8, 0.55f, 1.8f), Look.Glow(new Color(0.4f, 0.8f, 1f), 2.4f), Vector3.zero, Vector3.zero);
                AddPart("Generator" + i, gen, i * Tunnel.TwoPi / 3f + Mathf.PI / 2f, 0.42f, 34, new Color(0.4f, 0.8f, 1f), 1.3f, 1.0f).ZOffset = -1.4f;
            }
            SpinSpeed = 0.5f;
        }

        protected override void Animate(float dt)
        {
            frame.localRotation = Quaternion.Euler(0, 0, -Spin * Mathf.Rad2Deg * 0.5f);
            inner.localRotation = Quaternion.Euler(0, 0, Spin * Mathf.Rad2Deg);
            shield = Mathf.MoveTowards(shield, CoreOpen ? 0f : 1f, dt * 1.5f);
            for (int i = 0; i < shieldRings.Length; i++)
            {
                shieldRings[i].gameObject.SetActive(shield > 0.02f);
                shieldRings[i].localRotation = Quaternion.Euler(FightTime * (40f + i * 25f), FightTime * (60f - i * 20f), i * 60f);
                shieldRings[i].localScale = Vector3.one * (0.6f + 0.4f * shield);
            }
            float pulse = 1f + Mathf.Sin(FightTime * (CoreOpen ? 9f : 3f)) * 0.06f;
            reactor.localScale = Vector3.one * pulse;
        }

        protected override void OnPartDestroyed(Part p)
        {
            SpinSpeed *= 1.15f;
            if (!AnyPartAlive)
            {
                CoreOpen = true;
                AudioHub.I.Play(Sfx.Warning, 0.7f, 0.9f);
                Juice.I.Shake(0.6f);
                Juice.I.Flash(new Color(0.4f, 0.8f, 1f), 0.35f);
            }
        }

        protected override IEnumerator Fight()
        {
            yield return Wait(0.5f);
            while (true)
            {
                if (!CoreOpen)
                {
                    yield return RingVolley(12, 65f, 13f);
                    yield return Wait(0.9f);
                    Part g = RandomLivePart();
                    if (g != null) yield return AimedBurst(() => PartPos(g), 4, 0.17f, 18f, () => !g.Alive);
                    yield return Wait(0.6f);
                    yield return SpiralStream(12, 0.5f, 0.09f, 14f);
                    yield return Wait(1.0f);
                }
                else
                {
                    float start = PlayerReady ? G.Player.Angle + Mathf.PI * 0.75f : 0f;
                    float dir = Random.value < 0.5f ? 1f : -1f;
                    yield return SweepBeam(start, 1.05f * dir, 1.0f, 3.4f, 0.15f);
                    yield return Wait(0.5f);
                    yield return SpiralStream(24, 0.27f, 0.06f, 15f);
                    yield return Wait(0.5f);
                    yield return RingVolley(16, 55f, 14f);
                    yield return Wait(0.8f);
                    yield return AimedBurst(() => CentrePos, 6, 0.12f, 21f);
                    yield return Wait(0.8f);
                }
            }
        }
    }
}
