using System.Collections;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Level 2 boss (RSG-T20): a great tunnel creature. Its segmented body trails back into the dark; its head
    /// is ringed by six fangs and shut behind a two-piece jaw. The jaw opens after it spits a spiral stream,
    /// exposing the glowing maw (the core) for a few seconds; it also lunges and looses bat swarms. Breaking
    /// all the fangs props the jaw open longer.
    /// </summary>
    public sealed class HollowMaw : Boss
    {
        public override string Title => "HOLLOW MAW";
        public override string Subtitle => "Shoot down its throat when the jaw opens";
        protected override float Toughness => 1.8f;
        public override float Z => 19f;

        Transform head, jawTop, jawBottom, maw;
        Transform[] body;
        float open, lunge, lungeTarget;
        Color flesh = new Color(0.42f, 0.5f, 0.32f);
        Color glow = new Color(1f, 0.35f, 0.2f);

        protected override void Build()
        {
            float R = Tunnel.ConeRadius(Z);
            body = new Transform[11];
            for (int i = 0; i < body.Length; i++)
            {
                Transform seg = NewNode("Segment" + i);
                float r = R * Mathf.Lerp(0.8f, 0.35f, i / (float)body.Length);
                MeshKit.Child(seg, "Ring", MeshKit.Prism(7, r, 2.6f, i * 0.4f), Look.Lit(Color.Lerp(flesh, new Color(0.2f, 0.25f, 0.18f), i / 11f), 0.03f), Vector3.zero, Vector3.zero);
                MeshKit.Child(seg, "Glow", MeshKit.Arc(r * 0.9f, r * 1.02f, 0f, Tunnel.TwoPi, 14, 2.8f), Look.Glow(new Color(0.5f, 1f, 0.4f), 0.9f), Vector3.zero, Vector3.zero);
                body[i] = seg;
            }

            head = NewNode("Head");
            MeshKit.Child(head, "Skull", MeshKit.Prism(9, R * 0.86f, 2.2f), Look.Lit(flesh, 0.03f), new Vector3(0, 0, 0.4f), Vector3.zero);

            maw = NewNode("Maw");
            maw.localPosition = new Vector3(0, 0, -0.2f);
            MeshKit.Child(maw, "Throat", MeshKit.Ico(R * 0.42f, 1), Look.Glow(glow, 2.4f), Vector3.zero, Vector3.zero);
            MeshKit.Child(maw, "Ring", MeshKit.Circle(R * 0.5f, 36), Look.Glow(new Color(1f, 0.8f, 0.3f), 2f), new Vector3(0, 0, -0.6f), Vector3.zero);
            Core = new Part { Name = "Maw", T = maw, Hp = 120, Max = 120, Color = glow, Size = 2f };

            jawTop = NewNode("Jaw Top");
            jawBottom = NewNode("Jaw Bottom");
            MeshKit.Child(jawTop, "Plate", MeshKit.Arc(0f, R * 0.62f, 0f, Mathf.PI, 9, 0.9f), Look.Lit(new Color(0.62f, 0.6f, 0.48f), 0.02f), Vector3.zero, Vector3.zero);
            MeshKit.Child(jawBottom, "Plate", MeshKit.Arc(0f, R * 0.62f, Mathf.PI, Mathf.PI, 9, 0.9f), Look.Lit(new Color(0.62f, 0.6f, 0.48f), 0.02f), Vector3.zero, Vector3.zero);
            for (int i = 0; i < 5; i++)
            {
                float a = Mathf.PI * (i + 0.5f) / 5f;
                MeshKit.Child(jawTop, "Tooth" + i, MeshKit.Pyramid(4, 0.32f, 0.9f), Look.Lit(new Color(0.92f, 0.9f, 0.82f)), new Vector3(Mathf.Cos(a) * R * 0.55f, 0.05f, -0.6f) + Vector3.zero, new Vector3(0, 0, 180f));
                MeshKit.Child(jawBottom, "Tooth" + i, MeshKit.Pyramid(4, 0.32f, 0.9f), Look.Lit(new Color(0.92f, 0.9f, 0.82f)), new Vector3(Mathf.Cos(a) * R * 0.55f, -0.05f, -0.6f), Vector3.zero);
            }

            for (int i = 0; i < 6; i++)
            {
                Transform fang = NewNode("Fang" + i);
                MeshKit.Child(fang, "Horn", MeshKit.Pyramid(5, 0.6f, 2.0f), Look.Lit(new Color(0.85f, 0.82f, 0.7f), 0.02f), Vector3.zero, new Vector3(0, 0, 180f));
                MeshKit.Child(fang, "Eye", MeshKit.Octa(0.3f, 0.3f, 0.2f), Look.Glow(new Color(0.6f, 1f, 0.3f), 3f), new Vector3(0, 0.4f, -0.5f), Vector3.zero);
                AddPart("Fang" + i, fang, i * Tunnel.TwoPi / 6f + Mathf.PI / 6f, 0.3f, 16, new Color(0.6f, 1f, 0.3f), 1f, 1.0f).ZOffset = -0.6f;
            }
            SpinSpeed = 0.18f;
        }

        protected override void Animate(float dt)
        {
            float R = Tunnel.ConeRadius(Z);
            lunge = Mathf.MoveTowards(lunge, lungeTarget, dt * 20f);
            float zHead = -lunge;
            head.localPosition = new Vector3(0, 0, zHead);
            maw.localPosition = new Vector3(0, 0, zHead - 0.2f);
            open = Mathf.MoveTowards(open, CoreOpen ? 1f : 0f, dt * 3f);
            float o = Tunnel.EaseInOut(open);
            jawTop.localPosition = new Vector3(0, R * 0.55f * o, zHead - 1.1f);
            jawBottom.localPosition = new Vector3(0, -R * 0.55f * o, zHead - 1.1f);
            jawTop.localRotation = Quaternion.Euler(-35f * o, 0, 0);
            jawBottom.localRotation = Quaternion.Euler(35f * o, 0, 0);
            head.localRotation = Quaternion.Euler(0, 0, Spin * Mathf.Rad2Deg);
            for (int i = 0; i < body.Length; i++)
            {
                float k = i + 1;
                float sway = Mathf.Sin(FightTime * 1.6f - k * 0.55f) * k * 0.45f;
                float sway2 = Mathf.Cos(FightTime * 1.1f - k * 0.4f) * k * 0.3f;
                body[i].localPosition = new Vector3(sway, sway2, k * 3.4f + zHead * Mathf.Max(0f, 1f - k * 0.2f));
                body[i].localRotation = Quaternion.Euler(0, 0, FightTime * 12f + i * 9f);
            }
            maw.localRotation = Quaternion.Euler(FightTime * 70f, FightTime * 30f, 0);
        }

        protected override void OnPartDestroyed(Part p)
        {
            Juice.I.Shake(0.3f);
            if (!AnyPartAlive) SpinSpeed = 0.35f;
        }

        IEnumerator Lunge()
        {
            lungeTarget = 9f;
            AudioHub.I.Play(Sfx.Roll, 0.8f, 0.5f);
            yield return Wait(0.35f);
            int bats = AnyPartAlive ? 5 : 8;
            for (int i = 0; i < bats; i++)
            {
                float a = (PlayerReady ? G.Player.Angle : 0f) + Random.Range(-1.2f, 1.2f);
                G.SpawnBat(Tunnel.Point(a, CurrentZ - 9f, 0.4f), a);
                yield return Wait(0.12f);
            }
            yield return Wait(0.4f);
            lungeTarget = 0f;
            yield return Wait(0.5f);
        }

        protected override IEnumerator Fight()
        {
            yield return Wait(0.5f);
            while (true)
            {
                yield return SpiralStream(AnyPartAlive ? 16 : 22, 0.4f, 0.08f, 14f, () => CentrePos + new Vector3(0, 0, -lunge));
                CoreOpen = true;
                AudioHub.I.Play(Sfx.Warning, 0.35f, 0.7f);
                yield return Wait(AnyPartAlive ? 2.6f : 4f);
                yield return RingVolley(AnyPartAlive ? 9 : 12, 70f, 12f);
                yield return Wait(0.7f);
                CoreOpen = false;
                yield return Wait(0.6f);
                yield return Lunge();
                Part fang = RandomLivePart();
                if (fang != null) yield return AimedBurst(() => PartPos(fang), 3, 0.2f, 17f, () => !fang.Alive);
                yield return Wait(0.9f);
            }
        }
    }
}
