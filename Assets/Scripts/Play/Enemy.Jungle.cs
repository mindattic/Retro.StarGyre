using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// The jungle planet's attackers (RSG-T72). A Wasp is an armoured hornet - a striped abdomen with a stinger, a
    /// plated thorax, four wings and glowing compound eyes - that jinks like a Weaver and takes three hits. A Spore is
    /// a swollen seed pod with glowing blisters and a crown of tendrils: slow and tough, it fires like a Gunner, and
    /// when it dies it bursts into a ring of spore shots (<see cref="SporeBurst"/>; Enemy.Die calls it).
    /// </summary>
    public sealed partial class Enemy
    {
        static readonly Color WaspAmber = new Color(1f, 0.68f, 0.08f);
        static readonly Color WaspBlack = new Color(0.08f, 0.07f, 0.05f);
        static readonly Color WaspWing = new Color(0.75f, 0.9f, 0.85f);
        static readonly Color WaspEye = new Color(1f, 0.25f, 0.1f);
        static readonly Color SporeHusk = new Color(0.55f, 0.2f, 0.55f);
        static readonly Color SporeGlow = new Color(0.75f, 1f, 0.3f);
        static readonly Color SporeTendril = new Color(0.3f, 0.45f, 0.15f);

        const int SporeShots = 7;

        partial void BuildJungle(ref bool done)
        {
            switch (Kind)
            {
                case EnemyKind.Wasp:
                {
                    color = WaspAmber;
                    // The abdomen hangs behind and below, banded amber and black, ending in a stinger.
                    MeshKit.Child(model, "Abdomen", MeshKit.Octa(0.28f, 0.42f, 0.28f), Look.Lit(color, 0.35f), new Vector3(0f, -0.28f, 0.12f), new Vector3(-25f, 0f, 0f));
                    MeshKit.Child(model, "Band", MeshKit.Prism(6, 0.25f, 0.09f), Look.Lit(WaspBlack), new Vector3(0f, -0.22f, 0.1f), new Vector3(65f, 0f, 0f));
                    MeshKit.Child(model, "Band", MeshKit.Prism(6, 0.2f, 0.08f), Look.Lit(WaspBlack), new Vector3(0f, -0.42f, 0.18f), new Vector3(65f, 0f, 0f));
                    MeshKit.Child(model, "Stinger", MeshKit.Pyramid(4, 0.07f, 0.3f), Look.Glow(WaspEye, 1.8f), new Vector3(0f, -0.66f, 0.26f), new Vector3(155f, 0f, 0f));
                    // Armoured thorax and head with two big compound eyes and mandibles.
                    MeshKit.Child(model, "Thorax", MeshKit.Ico(0.24f, 0, 0.05f, 1), Look.Lit(WaspBlack, 0.1f), new Vector3(0f, 0.06f, 0f), Vector3.zero);
                    MeshKit.Child(model, "Plate", MeshKit.Prism(5, 0.2f, 0.08f), Look.Lit(color, 0.3f), new Vector3(0f, 0.12f, -0.2f), Vector3.zero);
                    MeshKit.Child(model, "Head", MeshKit.Octa(0.2f, 0.16f, 0.16f), Look.Lit(color, 0.3f), new Vector3(0f, 0.32f, -0.1f), Vector3.zero);
                    for (int side = -1; side <= 1; side += 2)
                    {
                        MeshKit.Child(model, "Eye", MeshKit.Octa(0.09f, 0.12f, 0.06f), Look.Glow(WaspEye, 3f), new Vector3(side * 0.13f, 0.34f, -0.2f), Vector3.zero);
                        MeshKit.Child(model, "Mandible", MeshKit.Pyramid(3, 0.04f, 0.14f), Look.Lit(WaspBlack), new Vector3(side * 0.06f, 0.2f, -0.22f), new Vector3(0f, 0f, 180f + side * 25f));
                        // Two pairs of wings, swept back.
                        MeshKit.Child(model, "Wing", MeshKit.Box(new Vector3(0.62f, 0.2f, 0.02f)), Look.Lit(WaspWing, 0.5f), new Vector3(side * 0.4f, 0.2f, 0.05f), new Vector3(0f, 0f, side * 20f));
                        MeshKit.Child(model, "Wing", MeshKit.Box(new Vector3(0.45f, 0.15f, 0.02f)), Look.Lit(WaspWing, 0.5f), new Vector3(side * 0.34f, 0.02f, 0.08f), new Vector3(0f, 0f, -side * 15f));
                    }
                    Hp = 3; Radius = 0.62f; Points = 250; role = EnemyKind.Weaver;
                    done = true;
                    break;
                }
                case EnemyKind.Spore:
                {
                    color = SporeHusk;
                    MeshKit.Child(model, "Pod", MeshKit.Ico(0.5f, 1, 0.12f, 3), Look.Lit(color, 0.25f), Vector3.zero, Vector3.zero);
                    // Glowing blisters across the husk, the spores ready to burst out.
                    Vector3[] blisters =
                    {
                        new Vector3(0.28f, 0.2f, -0.35f), new Vector3(-0.3f, 0.05f, -0.33f), new Vector3(0.05f, -0.3f, -0.36f),
                        new Vector3(-0.1f, 0.34f, -0.3f), new Vector3(0.38f, -0.18f, -0.18f)
                    };
                    for (int b = 0; b < blisters.Length; b++)
                        MeshKit.Child(model, "Blister", MeshKit.Ico(b % 2 == 0 ? 0.11f : 0.08f, 0), Look.Glow(SporeGlow, 2.6f), blisters[b], Vector3.zero);
                    // A crown of tendrils on top and a stalk stub below.
                    for (int k = 0; k < 5; k++)
                    {
                        float a = k * 72f;
                        Vector3 dir = Quaternion.Euler(0f, a, 0f) * new Vector3(0.18f, 0f, 0f);
                        MeshKit.Child(model, "Tendril", MeshKit.Pyramid(3, 0.06f, 0.5f), Look.Lit(SporeTendril, 0.2f), new Vector3(dir.x, 0.42f, dir.z), new Vector3(dir.z * 120f, 0f, -dir.x * 120f));
                    }
                    MeshKit.Child(model, "Stalk", MeshKit.Prism(5, 0.1f, 0.3f), Look.Lit(SporeTendril), new Vector3(0f, -0.55f, 0f), new Vector3(90f, 0f, 0f));
                    Hp = 6; Radius = 0.75f; Points = 450; role = EnemyKind.Gunner;
                    done = true;
                    break;
                }
            }
        }

        /// <summary>
        /// A Spore's death: a ring of spore shots thrown out evenly round the orbit from where it burst, so the player
        /// slips between them. Call from Die (before the object is destroyed) when Kind is Spore.
        /// </summary>
        void SporeBurst(Game game)
        {
            if (Kind != EnemyKind.Spore || game == null || game.Player == null || !game.Player.Alive) return;
            float from = Random.value * Tunnel.TwoPi;
            for (int i = 0; i < SporeShots; i++)
                game.Shots.FireEnemy(transform.position, from + i * Tunnel.TwoPi / SporeShots, 11f, 0.9f);
            Effects.I.Burst(transform.position, SporeGlow, 1.2f, 18, false);
        }
    }
}
