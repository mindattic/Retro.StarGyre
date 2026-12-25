using UnityEngine;

namespace StarGyre
{
    /// <summary>The enemies registered in Foes (RSG-T249): a model instead of a sprite, moved and fought by their AttackStyle.</summary>
    public sealed partial class Enemy
    {
        /// <summary>How it fights; null for the kinds in EnemyKind.</summary>
        public AttackStyle Style { get; private set; }

        Vector3 strayed;     // how far from the cone of fire it was when it left

        public static Enemy Create(Foe foe, Transform parent)
        {
            var go = new GameObject(foe.Name);
            go.transform.SetParent(parent, false);
            var e = go.AddComponent<Enemy>();
            e.Kind = EnemyKind.Styled;
            e.role = foe.Big ? EnemyKind.Bruiser : EnemyKind.Drone;
            e.color = foe.Color;
            e.Hp = foe.Hp;
            e.Points = foe.Points;
            e.Radius = foe.Radius;
            e.Style = foe.Make();
            e.model = e.Style.Dress(e, foe);
            e.renderers = e.model.GetComponentsInChildren<MeshRenderer>();
            e.baseMats = new Material[e.renderers.Length];
            for (int i = 0; i < e.renderers.Length; i++) e.baseMats[i] = e.renderers[i].sharedMaterial;
            return e;
        }

        /// <summary>Thrown out by another enemy, already at its business.</summary>
        public void Launch(Vector3 at, Enemy mother)
        {
            transform.position = was = at;
            State = Phase.Hold;
            Style.Launched(mother, at);
        }

        /// <summary>There from the start, out of sight, instead of flying in with its wave (ILurk, RSG-T250).</summary>
        internal void Lurk()
        {
            transform.position = was = Vector3.back * 40f;
            State = Phase.Hold;
        }

        void AnimateStyled(float dt)
        {
            model.localScale = Vector3.one;
            if (flash > 0f)
            {
                flash -= dt;
                if (flash <= 0f) ShowFlash(false);
            }
            model.localPosition = Vector3.forward * Mathf.Max(0f, flash) * 3f;
            Style.Carry(dt);
        }
    }
}
