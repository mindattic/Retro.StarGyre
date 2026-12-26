using UnityEngine;

namespace StarGyre
{
    /// <summary>Where a wave comes in from (RSG-T179). Auto takes the next in turn, so no two waves running arrive alike.</summary>
    public enum EntryFrom { Auto, Deep, Sides, Behind }

    /// <summary>
    /// The ways in (RSG-T179). Every player shot ends at the vanishing point, so anything that starts there is hit
    /// whichever way the ship faces. So nothing does: waves sweep in from the sides, come past the ship from behind, or
    /// drop out of a jump far ahead but wide of the middle, and rocks curve in from out there too. They join the cone of
    /// fire only once they are close enough for the ship's angle to matter.
    /// </summary>
    public static class Entries
    {
        const float SideReach = 56f;        // off the edge of the screen, whatever the bank
        const float BackZ = Tunnel.CameraZ - 6f, BackReach = 15f;     // behind the camera, and well clear of the ring on the way past

        /// <summary>How far from the middle there is clear space ahead; small where the way has walls.</summary>
        public static float Room { get; private set; } = 34f;
        public static bool Walled => Room < 20f;

        static int turn;

        public static void SetPlace(Theme t)
        {
            if (t.Stage == 63 || t.Stage == 64 || t.Stage == 86) { Room = t.Stage == 86 ? 24f : 12f; return; }     // moored ships and machinery stand close to these lanes (RSG-T279)
            Biome biome = Biomes.Of(t);
            if (biome != null) { Room = biome.Room; return; }
            switch (t.Scenery)
            {
                case Scenery.None: case Scenery.Battle: case Scenery.Nebula: case Scenery.Asteroids: case Scenery.Graveyard: case Scenery.RingPlane:
                case Scenery.BlackHole: case Scenery.Ocean: case Scenery.Rig: case Scenery.Dunes: case Scenery.Storm: case Scenery.Prisms:
                    Room = 34f; break;
                default: Room = 12f; break;
            }
        }

        /// <summary>The way in for one stream of a wave. Walls leave no room at the sides, so there they come from behind.</summary>
        public static EntryFrom Pick(EntryFrom asked, int stream, int wave)
        {
            EntryFrom from = asked;
            if (from == EntryFrom.Auto)
            {
                // The streams of one wave come from different sides and depths, never all of them past you from behind (RSG-T312).
                bool even = stream % 2 == 0;
                switch (wave % 4)
                {
                    case 0: from = even ? EntryFrom.Sides : EntryFrom.Deep; break;
                    case 1: from = even ? EntryFrom.Deep : EntryFrom.Behind; break;
                    case 2: from = stream % 3 == 2 ? EntryFrom.Sides : EntryFrom.Deep; break;
                    default: from = stream % 3 == 0 ? EntryFrom.Sides : stream % 3 == 1 ? EntryFrom.Behind : EntryFrom.Deep; break;
                }
            }
            return from == EntryFrom.Sides && Walled ? EntryFrom.Behind : from;
        }

        public static int NextWave() => turn++;

        /// <summary>The angle a stream starts from: the sides are left and right, the rest are wherever the wave says.</summary>
        public static float Angle(EntryFrom from, float a, int stream)
            => from == EntryFrom.Sides ? (stream % 2 == 0 ? 0f : Mathf.PI) + Mathf.Sin(a * 3f + stream) * 0.45f : a;

        /// <summary>The start of a path in, the point it leans towards, and the depth its spiral starts from.</summary>
        public static void Path(EntryFrom from, float a, out Vector3 start, out Vector3 lean, out float spiralZ)
        {
            switch (from)
            {
                case EntryFrom.Sides:
                    start = At(a, SideReach, 26f); lean = At(a + 0.3f, 24f, 40f); spiralZ = 34f; break;
                case EntryFrom.Behind:
                    start = At(a, BackReach, BackZ); lean = At(a, Walled ? 12f : 16f, 48f); spiralZ = 36f; break;
                default:
                    start = At(a, Room, 86f); lean = At(a + 0.5f, Room * 0.85f, 52f); spiralZ = 58f; break;
            }
        }

        /// <summary>Along the way in: k 0 at the start, 1 when it has joined its spiral at 'to'.</summary>
        public static Vector3 Along(Vector3 start, Vector3 lean, Vector3 to, float k)
        {
            float n = 1f - k;
            return Vector3.Lerp(n * n * start + 2f * k * n * lean + k * k * to, to, Tunnel.EaseInOut(k));
        }

        /// <summary>Where something riding in along an angle is: wide of the line of fire far off, on it once it is near.</summary>
        public static Vector3 Drift(float angle, float z)
        {
            Vector3 p = Tunnel.Point(angle, z);
            float wide = Room * Tunnel.EaseInOut((z - 26f) / 80f);
            return wide <= 0f ? p : p + At(angle + 0.9f * Mathf.Sin(angle * 2f + 1f), wide, 0f);
        }

        static Vector3 At(float a, float r, float z) => new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, z);
    }
}
