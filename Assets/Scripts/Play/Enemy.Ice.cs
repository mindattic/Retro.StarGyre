using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// The ice planet's attackers (RSG-T70). A Frost is a darting crystal moth: a cyan ice core with four thin
    /// frosted vanes and a cold blue glow, quick and fragile (flies like a Weaver). A Glacier is a slow armoured
    /// lump of blue ice with frozen shards bristling from it and a glowing heart that spits icicles (a Bruiser).
    /// </summary>
    public sealed partial class Enemy
    {
        static readonly Color IceCore = new Color(0.6f, 0.92f, 1f);
        static readonly Color IceVane = new Color(0.8f, 0.92f, 1f);
        static readonly Color IceBlue = new Color(0.36f, 0.55f, 0.82f);
        static readonly Color IceHeart = new Color(0.4f, 0.85f, 1f);

        partial void BuildIce(ref bool done)
        {
            switch (Kind)
            {
                case EnemyKind.Frost:
                {
                    color = IceCore;
                    MeshKit.Child(model, "Core", MeshKit.Octa(0.18f, 0.42f, 0.18f), Look.Glow(IceCore, 1.8f), Vector3.zero, Vector3.zero);
                    for (int i = 0; i < 4; i++)
                    {
                        float a = 45f + i * 90f;
                        Vector3 dir = Quaternion.Euler(0f, 0f, a) * Vector3.right;
                        MeshKit.Child(model, "Vane", MeshKit.Pyramid(3, 0.16f, 0.55f), Look.Lit(IceVane, 0.45f), dir * 0.28f, new Vector3(0f, 0f, a - 90f));
                    }
                    MeshKit.Child(model, "Eye", MeshKit.Octa(0.08f, 0.08f, 0.06f), Look.Glow(Color.white, 3f), new Vector3(0f, 0.1f, -0.18f), Vector3.zero);
                    Hp = 1; Radius = 0.55f; Points = 150; role = EnemyKind.Weaver;
                    done = true;
                    break;
                }
                case EnemyKind.Glacier:
                {
                    color = IceBlue;
                    MeshKit.Child(model, "Body", MeshKit.Ico(0.5f, 0, 0.14f, 7), Look.Lit(IceBlue, 0.15f), Vector3.zero, Vector3.zero);
                    // Shards bristle out of it like a frozen urchin.
                    for (int i = 0; i < 6; i++)
                    {
                        float a = i * 60f + 15f;
                        Vector3 dir = Quaternion.Euler(0f, 0f, a) * Vector3.right;
                        MeshKit.Child(model, "Shard", MeshKit.Pyramid(4, 0.12f, 0.45f + 0.1f * (i % 2)), Look.Lit(IceVane, 0.3f), dir * 0.45f, new Vector3(0f, 0f, a - 90f));
                    }
                    MeshKit.Child(model, "Heart", MeshKit.Ico(0.2f, 0), Look.Glow(IceHeart, 2.6f), new Vector3(0f, -0.1f, -0.38f), Vector3.zero);
                    Hp = 5; Radius = 0.8f; Points = 350; role = EnemyKind.Bruiser;
                    done = true;
                    break;
                }
            }
        }
    }
}
