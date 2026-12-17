using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// The one coordinate system everything shares (RSG-T7). The player's ring sits at Z = 0 with radius
    /// <see cref="RingRadius"/>; the vanishing point is (0, 0, <see cref="FarZ"/>). A point "on the cone" at
    /// angle a and depth z lies on the straight line from the ring at angle a to the vanishing point, which is
    /// exactly where a player shot fired from angle a travels - so anything placed on the cone at the ship's
    /// angle is in its line of fire, at any depth.
    /// </summary>
    public static class Tunnel
    {
        public const float RingRadius = 8f;
        public const float FarZ = 100f;
        public const float CameraZ = -16f;
        public const float TwoPi = Mathf.PI * 2f;

        /// <summary>Radius of the cone of fire at depth z (RingRadius at 0, 0 at the vanishing point).</summary>
        public static float ConeRadius(float z) => RingRadius * Mathf.Clamp01(1f - z / FarZ);

        /// <summary>A point at angle a (radians) and depth z, on the cone scaled by radiusScale.</summary>
        public static Vector3 Point(float angle, float z, float radiusScale = 1f)
        {
            float r = ConeRadius(z) * radiusScale;
            return new Vector3(Mathf.Cos(angle) * r, Mathf.Sin(angle) * r, z);
        }

        /// <summary>A point on the ring plane (z = 0) at angle a.</summary>
        public static Vector3 Ring(float angle) => new Vector3(Mathf.Cos(angle) * RingRadius, Mathf.Sin(angle) * RingRadius, 0f);

        /// <summary>Wraps to (-pi, pi].</summary>
        public static float Wrap(float a)
        {
            a = Mathf.Repeat(a + Mathf.PI, TwoPi) - Mathf.PI;
            return a;
        }

        /// <summary>Signed shortest turn from a to b, in (-pi, pi].</summary>
        public static float Delta(float a, float b) => Wrap(b - a);

        public static float AngleOf(Vector3 p) => Mathf.Atan2(p.y, p.x);

        /// <summary>Rotation that makes a model built nose-up (+Y) point at the tunnel centre from angle a.</summary>
        public static Quaternion FaceCentre(float angle) => Quaternion.Euler(0f, 0f, angle * Mathf.Rad2Deg + 90f);

        public static float EaseInOut(float t) { t = Mathf.Clamp01(t); return t * t * (3f - 2f * t); }
        public static float EaseOut(float t) { t = Mathf.Clamp01(t); return 1f - (1f - t) * (1f - t); }

        /// <summary>Closest distance from point p to the segment a-b.</summary>
        public static float SegmentDistance(Vector3 a, Vector3 b, Vector3 p)
        {
            Vector3 ab = b - a;
            float len2 = ab.sqrMagnitude;
            float t = len2 < 1e-6f ? 0f : Mathf.Clamp01(Vector3.Dot(p - a, ab) / len2);
            return Vector3.Distance(a + ab * t, p);
        }
    }
}
