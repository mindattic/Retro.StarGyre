using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>What ties a kit boss to its <see cref="Skeleton"/> (RSG-T196): it is ticked after Pose, told how hurt it is, jolted
    /// when shot, and carries weak points and solid lumps on its limbs, so what is hit is always where it is seen.</summary>
    public abstract partial class KitBoss
    {
        Skeleton bones;
        float healthWas = 1f, joltIn;
        readonly Dictionary<Part, Transform> riders = new Dictionary<Part, Transform>();

        /// <summary>Its joints. Make them in Build, aim them in Pose.</summary>
        protected Skeleton Bones => bones ??= new Skeleton(transform);

        /// <summary>From now on this weak point is wherever that node is, and turns with it: an eye in a head, a lamp on a hand.</summary>
        protected void Ride(Part p, Transform on) => riders[p] = on;

        /// <summary>From now on this lump is wherever that node is: shots stop at the limb where it is seen. The node carries its own look.</summary>
        protected void Ride(Piece c, Transform on) => c.Rides = on;

        /// <summary>It was hurt, by this share of its whole health. The skeleton has already jolted.</summary>
        protected virtual void OnHurt(float share) { }

        void TickBones(float dt)
        {
            float health = Health01;
            joltIn -= dt;
            if (health < healthWas)
            {
                float share = healthWas - health;
                healthWas = health;
                if (bones != null && joltIn <= 0f) { joltIn = 0.09f; bones.Jolt(Mathf.Clamp(share * 14f, 0.14f, 1.2f)); }
                OnHurt(share);
            }
            if (bones == null) return;
            bones.Harm = 1f - health;
            bones.Tick(dt);
            foreach (KeyValuePair<Part, Transform> r in riders) if (r.Key.T != null && r.Value != null) r.Key.T.SetPositionAndRotation(r.Value.position, r.Value.rotation);
        }

        /// <summary>The boss viewer holds the attack back to look at the body.</summary>
        internal static bool Held;
    }
}
