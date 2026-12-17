using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// The things living in the sea eel's gut (RSG-T59): germs (blobs with a fringe of cilia, flying like drones),
    /// bugs (many-legged mites that weave like weavers) and leeches (segmented parasite worms with a sucker mouth
    /// that shoot like gunners).
    /// </summary>
    public sealed partial class Enemy
    {
        partial void BuildGut(ref bool done)
        {
            switch (Kind)
            {
                case EnemyKind.Germ:
                {
                    color = new Color(0.55f, 1f, 0.35f);
                    MeshKit.Child(model, "Body", MeshKit.Ico(0.5f, 1, 0.22f, 3), Look.Lit(color, 0.5f), Vector3.zero, Vector3.zero);
                    MeshKit.Child(model, "Nucleus", MeshKit.Ico(0.2f, 0, 0.1f, 1), Look.Glow(new Color(1f, 0.85f, 0.3f), 2.6f), new Vector3(0.08f, 0.05f, -0.32f), Vector3.zero);
                    Mesh cilium = MeshKit.Pyramid(3, 0.05f, 0.32f);
                    Material ciliumMat = Look.Lit(new Color(0.7f, 1f, 0.55f), 0.3f);
                    for (int i = 0; i < 10; i++)
                    {
                        float a = i * 36f;
                        Vector3 dir = Quaternion.Euler(0f, 0f, a) * Vector3.up;
                        GameObject c = MeshKit.Child(model, "Cilium", cilium, ciliumMat, dir * 0.45f, new Vector3(0f, 0f, a));
                        c.transform.localScale = Vector3.one;
                    }
                    Hp = 1; Radius = 0.6f; Points = 100; role = EnemyKind.Drone;
                    done = true;
                    break;
                }
                case EnemyKind.Bug:
                {
                    color = new Color(0.95f, 0.65f, 0.25f);
                    MeshKit.Child(model, "Body", MeshKit.Octa(0.42f, 0.32f, 0.3f), Look.Lit(color, 0.4f), Vector3.zero, Vector3.zero);
                    MeshKit.Child(model, "Head", MeshKit.Octa(0.2f, 0.18f, 0.18f), Look.Lit(color * 0.8f, 0.3f), new Vector3(0f, 0.42f, -0.05f), Vector3.zero);
                    MeshKit.Child(model, "Eye", MeshKit.Octa(0.08f, 0.08f, 0.06f), Look.Glow(Look.Danger, 3f), new Vector3(0f, 0.48f, -0.2f), Vector3.zero);
                    // Six jointed legs, three a side, splayed out and bent down at the knee.
                    Mesh seg = MeshKit.Box(new Vector3(0.06f, 0.38f, 0.06f));
                    Material legMat = Look.Lit(new Color(0.55f, 0.35f, 0.15f), 0.2f);
                    for (int side = -1; side <= 1; side += 2)
                    {
                        for (int k = 0; k < 3; k++)
                        {
                            float y = 0.2f - k * 0.2f;
                            float splay = side * (65f + (k - 1) * 22f);
                            Transform upper = MeshKit.Child(model, "Leg", seg, legMat, new Vector3(side * 0.3f, y, 0f), new Vector3(0f, 0f, -splay)).transform;
                            upper.localPosition += upper.up * 0.18f;
                            Vector3 knee = upper.localPosition + upper.up * 0.19f;
                            Transform lower = MeshKit.Child(model, "Shin", seg, legMat, knee, new Vector3(35f, 0f, -splay - side * 40f)).transform;
                            lower.localPosition += lower.up * 0.18f;
                        }
                    }
                    Hp = 2; Radius = 0.62f; Points = 150; role = EnemyKind.Weaver;
                    done = true;
                    break;
                }
                case EnemyKind.Leech:
                {
                    color = new Color(0.6f, 0.25f, 0.55f);
                    // A worm of tapering segments behind a ringed sucker of teeth.
                    for (int i = 0; i < 5; i++)
                    {
                        float r = 0.34f - i * 0.05f;
                        Color c = i % 2 == 0 ? color : color * 0.75f;
                        MeshKit.Child(model, "Segment", MeshKit.Ico(r, 0, 0.12f, i), Look.Lit(c, 0.35f), new Vector3(0f, 0.15f - i * 0.26f, i * 0.06f), Vector3.zero);
                    }
                    MeshKit.Child(model, "Sucker", MeshKit.Prism(8, 0.3f, 0.14f), Look.Lit(new Color(0.85f, 0.4f, 0.5f), 0.35f), new Vector3(0f, 0.42f, -0.05f), new Vector3(90f, 0f, 0f));
                    MeshKit.Child(model, "Maw", MeshKit.Star(8, 0.2f, 0.09f, 0.08f), Look.Glow(Look.EnemyShot, 2.8f), new Vector3(0f, 0.5f, -0.06f), new Vector3(90f, 0f, 0f));
                    Hp = 3; Radius = 0.62f; Points = 250; role = EnemyKind.Gunner;
                    done = true;
                    break;
                }
            }
        }
    }
}
