using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// A solid thing that is part of the place (RSG-T184). It stands in the scenery: true to size from the haze on, on the
    /// rail's path and moving with it, so whatever it grows out of moves with it too. Only what something visible threw or
    /// drives flies by itself, as shots do.
    /// </summary>
    public abstract class Fixture : Hazard
    {
        /// <summary>How far off it is, and how fast it comes.</summary>
        protected float Depth, Rush;
        protected bool Riding { get; private set; }

        internal static float WorldPace => Railscape.I != null ? Railscape.I.Pace : 30f;

        /// <summary>Set it in the scenery, to arrive when a thing flying by itself at this speed would.</summary>
        protected void Join(float speed)
        {
            Riding = true;
            Rush = WorldPace;
            Depth = Rush * FlightOf(speed);
            Settle();
        }

        /// <summary>It flies by itself, along the cone of fire, from this depth.</summary>
        protected void Launch(float speed, float from)
        {
            Riding = false;
            Rush = speed;
            Depth = from;
            Settle();
        }

        protected void Fly(float dt)
        {
            if (Riding && Railscape.I != null) { Railscape.I.Hold(); Rush = Mathf.Max(6f, Railscape.I.Speed); }
            Depth -= Rush * dt;
            Settle();
        }

        /// <summary>Its size: the ring's own when it stands in the scenery.</summary>
        protected float Size => RadiusAt(Depth);
        protected override float RadiusAt(float z) => Riding ? Tunnel.RingRadius : base.RadiusAt(z);

        /// <summary>Where the rail is at this depth, measured from where it is at the ring: nothing there, all of it 14 further on.</summary>
        protected Vector3 Aside(float z)
        {
            if (!Riding || Railscape.I == null || z <= 0f) return Vector3.zero;
            return (Railscape.I.Bend(z) - Railscape.I.Bend(0f)) * Mathf.SmoothStep(0f, 1f, z / 14f);
        }

        /// <summary>Square to the rail at this depth, and square to the ring by the time it is there.</summary>
        protected Quaternion Facing(float z)
        {
            if (!Riding || Railscape.I == null || z <= 6f) return Quaternion.identity;
            Vector3 way = Railscape.I.Bend(z + 4f) - Railscape.I.Bend(z);
            way.z = 4f;
            return Quaternion.Slerp(Quaternion.identity, Quaternion.LookRotation(way), Mathf.Clamp01((z - 6f) / 30f));
        }

        protected virtual void Settle()
        {
            transform.localPosition = new Vector3(0f, 0f, Depth) + Aside(Depth);
            transform.localRotation = Facing(Depth);
            transform.localScale = Vector3.one * Size;
        }

        protected override Vector2 AcrossFrom(Vector3 at, float z)
        {
            Vector3 o = Aside(z);
            return new Vector2(at.x - o.x, at.y - o.y) / RadiusAt(z);
        }

        /// <summary>Does this stretch of a shot's flight meet something solid at depth z? Judged where the shot really is.</summary>
        protected bool Meets(float z, float prevZ, float zz, Vector3 a, Vector3 b, out Vector3 where)
        {
            where = b;
            if (!(prevZ <= z && zz >= z)) return false;
            where = Vector3.Lerp(a, b, zz > prevZ ? (z - prevZ) / (zz - prevZ) : 1f);
            return Touches(AcrossFrom(where, z), 0.01f);
        }

        /// <summary>Gone by: behind the camera when it is true to size, so nothing of it winks out in view.</summary>
        protected bool Past => Depth < (Riding ? Tunnel.CameraZ - 3f : -12f);
    }
}
