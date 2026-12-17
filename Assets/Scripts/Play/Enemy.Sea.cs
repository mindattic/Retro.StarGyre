using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// The sea's enemies (RSG-T58), for Tidefall's underwater fight. Built like the core kinds: nose-up (+Y points
    /// at the tunnel centre once flying), the face toward the camera on -Z, sized to read at formation scale.
    ///   Whale  - a small alien whale: long body, flukes and fins, rows of glowing spots. Flies and fires like a
    ///            Bruiser (tough, a spread of three).
    ///   Angler - a dark toothy fish with a glowing lure hanging out in front. Flies and fires like a Gunner.
    /// </summary>
    public sealed partial class Enemy
    {
        partial void BuildSea(ref bool done)
        {
            switch (Kind)
            {
                case EnemyKind.Whale:
                {
                    color = new Color(0.3f, 0.6f, 0.85f);
                    Color belly = new Color(0.75f, 0.85f, 0.9f);
                    Color spots = new Color(0.35f, 1f, 0.9f);
                    GameObject body = MeshKit.Child(model, "Body", MeshKit.Ico(0.5f, 1, 0.08f, 2), Look.Lit(color, 0.35f), Vector3.zero, Vector3.zero);
                    body.transform.localScale = new Vector3(0.72f, 1.3f, 0.62f);
                    GameObject under = MeshKit.Child(model, "Belly", MeshKit.Ico(0.42f, 1, 0.05f, 4), Look.Lit(belly, 0.2f), new Vector3(0f, 0.05f, -0.12f), Vector3.zero);
                    under.transform.localScale = new Vector3(0.55f, 1.05f, 0.4f);
                    // Tail: a narrow stock and a broad flat fluke at the back (-Y).
                    MeshKit.Child(model, "Stock", MeshKit.Octa(0.13f, 0.32f, 0.12f), Look.Lit(color, 0.35f), new Vector3(0f, -0.66f, 0f), Vector3.zero);
                    MeshKit.Child(model, "Fluke", MeshKit.Octa(0.5f, 0.14f, 0.05f), Look.Lit(color * 0.85f, 0.35f), new Vector3(0f, -0.9f, 0f), Vector3.zero);
                    // Side fins swept back.
                    MeshKit.Child(model, "Fin L", MeshKit.Octa(0.3f, 0.1f, 0.05f), Look.Lit(color * 0.85f, 0.35f), new Vector3(-0.42f, -0.05f, 0f), new Vector3(0f, 0f, 28f));
                    MeshKit.Child(model, "Fin R", MeshKit.Octa(0.3f, 0.1f, 0.05f), Look.Lit(color * 0.85f, 0.35f), new Vector3(0.42f, -0.05f, 0f), new Vector3(0f, 0f, -28f));
                    // Glowing spots down both flanks, and two eyes near the nose.
                    Material spot = Look.Glow(spots, 2.6f);
                    for (int i = 0; i < 3; i++)
                    {
                        float y = 0.35f - i * 0.3f;
                        MeshKit.Child(model, "Spot L" + i, MeshKit.Octa(0.065f, 0.065f, 0.05f), spot, new Vector3(-0.26f, y, -0.26f), Vector3.zero);
                        MeshKit.Child(model, "Spot R" + i, MeshKit.Octa(0.065f, 0.065f, 0.05f), spot, new Vector3(0.26f, y, -0.26f), Vector3.zero);
                    }
                    Material eye = Look.Glow(new Color(0.9f, 1f, 0.55f), 3f);
                    MeshKit.Child(model, "Eye L", MeshKit.Octa(0.08f, 0.08f, 0.06f), eye, new Vector3(-0.2f, 0.52f, -0.24f), Vector3.zero);
                    MeshKit.Child(model, "Eye R", MeshKit.Octa(0.08f, 0.08f, 0.06f), eye, new Vector3(0.2f, 0.52f, -0.24f), Vector3.zero);
                    Hp = 4; Radius = 0.8f; Points = 400; role = EnemyKind.Bruiser;
                    done = true;
                    break;
                }
                case EnemyKind.Angler:
                {
                    color = new Color(0.5f, 1f, 0.6f);   // its lure: what the burst shows when it goes
                    Color hide = new Color(0.2f, 0.17f, 0.25f);
                    GameObject body = MeshKit.Child(model, "Body", MeshKit.Ico(0.5f, 1, 0.22f, 3), Look.Lit(hide, 0.12f), Vector3.zero, Vector3.zero);
                    body.transform.localScale = new Vector3(0.85f, 0.75f, 0.6f);
                    // A wide mouth across the front (+Y) with a row of fangs above and below it.
                    MeshKit.Child(model, "Mouth", MeshKit.Box(new Vector3(0.62f, 0.08f, 0.1f)), Look.Glow(new Color(0.7f, 0.12f, 0.15f), 1.4f), new Vector3(0f, 0.22f, -0.3f), Vector3.zero);
                    Material tooth = Look.Lit(new Color(0.95f, 0.93f, 0.85f), 0.2f);
                    for (int i = 0; i < 5; i++)
                    {
                        float x = -0.26f + i * 0.13f;
                        MeshKit.Child(model, "Fang Up" + i, MeshKit.Pyramid(3, 0.045f, 0.16f), tooth, new Vector3(x, 0.3f, -0.32f), new Vector3(0f, 0f, 180f));
                        MeshKit.Child(model, "Fang Dn" + i, MeshKit.Pyramid(3, 0.04f, 0.13f), tooth, new Vector3(x + 0.065f, 0.14f, -0.32f), Vector3.zero);
                    }
                    // The lure: a stalk curling up from its brow, the bulb hanging out in front of the mouth.
                    MeshKit.Child(model, "Stalk", MeshKit.Box(new Vector3(0.035f, 0.42f, 0.035f)), Look.Lit(hide, 0.12f), new Vector3(0f, 0.5f, -0.18f), new Vector3(-25f, 0f, 0f));
                    MeshKit.Child(model, "Lure", MeshKit.Octa(0.13f, 0.13f, 0.13f), Look.Glow(color, 3.6f), new Vector3(0f, 0.74f, -0.3f), Vector3.zero);
                    MeshKit.Child(model, "Eye", MeshKit.Octa(0.07f, 0.07f, 0.05f), Look.Glow(new Color(1f, 0.85f, 0.3f), 3f), new Vector3(0.22f, 0.3f, -0.26f), Vector3.zero);
                    // Ragged dorsal spines and a tail.
                    Material spine = Look.Lit(hide * 1.3f, 0.12f);
                    MeshKit.Child(model, "Spine A", MeshKit.Pyramid(3, 0.06f, 0.3f), spine, new Vector3(-0.38f, 0.05f, 0f), new Vector3(0f, 0f, 70f));
                    MeshKit.Child(model, "Spine B", MeshKit.Pyramid(3, 0.06f, 0.3f), spine, new Vector3(0.38f, 0.05f, 0f), new Vector3(0f, 0f, -70f));
                    MeshKit.Child(model, "Tail", MeshKit.Octa(0.3f, 0.16f, 0.04f), spine, new Vector3(0f, -0.48f, 0f), Vector3.zero);
                    Hp = 2; Radius = 0.62f; Points = 250; role = EnemyKind.Gunner;
                    done = true;
                    break;
                }
            }
        }
    }
}
