using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// The short words the ship bosses of act 10 are written in (RSG-T203): joints, stock parts, turned and ribbed pieces, hydraulic rams.
    /// Bring them in with "using static". Parts and barrels run along +z.
    /// </summary>
    static class Shipwright
    {
        public static Vector3 P(float x, float y, float z) => new Vector3(x, y, z);

        public static Transform Joint(Transform on, string name, Vector3 at, Vector3 degrees = default)
        {
            Transform t = Smith.Node(on, name, at);
            t.localRotation = Quaternion.Euler(degrees);
            return t;
        }

        /// <summary>A stock part in this skin.</summary>
        public static Kitbash.Job Of(string name, Material m) => Kitbash.Of(name).Coat(m);
        /// <summary>A stock part in its own grey paint, this bright, with its lights off.</summary>
        public static Kitbash.Job Works(string name, float shade = 0.3f) => Kitbash.Of(name).Paint(Livery.Grey, new Color(shade, shade, shade * 1.06f), 0f);

        public static Transform Bit(Transform on, string name, Mesh mesh, Material m, Vector3 at = default, Vector3 degrees = default) => MeshKit.Child(on, name, mesh, m, at, degrees).transform;
        public static Foundry.Rib Rib(float z, float w, float h, float cut, float y = 0f) => new Foundry.Rib(z, w, h, cut, y);

        /// <summary>Turned on a lathe: pairs of how far along and how far out.</summary>
        public static Mesh Turned(string key, int sides, params float[] zr)
        {
            var line = new Vector2[zr.Length / 2];
            for (int i = 0; i < line.Length; i++) line[i] = new Vector2(zr[i * 2], zr[i * 2 + 1]);
            return Foundry.Lathe(key, sides, line);
        }

        /// <summary>A knuckle: a turned pin lying along the node's x, this wide and this thick.</summary>
        public static Transform Knuckle(Transform on, float wide, float r, Material m, Vector3 at = default)
            => Bit(on, "Knuckle", Turned($"yard knuckle {wide} {r}", 12, -wide, 0f, -wide, r * 0.62f, -wide * 0.62f, r * 0.66f, -wide * 0.56f, r, wide * 0.56f, r, wide * 0.62f, r * 0.66f, wide, r * 0.62f, wide, 0f), m, at, P(0f, 90f, 0f));

        /// <summary>A hydraulic ram from a place on one body to a place on another. Call it after the joints it spans are made.</summary>
        public static Transform Piston(Skeleton bones, Transform on, Vector3 at, Transform to, Vector3 there, float length, float thick, Material shell, Material steel)
        {
            Transform barrel = Joint(on, "Ram", at), rod = Joint(to, "Rod", there);
            string key = $"{length} {thick}";
            Bit(barrel, "Barrel", Turned("yard ram " + key, 9, -thick, 0f, -thick, thick, length * 0.6f, thick, length * 0.64f, thick * 1.25f, length * 0.7f, thick * 1.25f, length * 0.7f, 0f), shell);
            Bit(rod, "Rod", Turned("yard rod " + key, 8, -thick, 0f, -thick, thick * 1.1f, thick, thick * 1.1f, thick, thick * 0.55f, length * 0.8f, thick * 0.55f, length * 0.8f, 0f), steel);
            bones.Push(barrel, rod);
            return barrel;
        }

        /// <summary>A stock hull shown brighter than its paint, so it can be read against a dark sky.</summary>
        public static void Brighten(Transform hull, Color by, float lights)
        {
            foreach (MeshRenderer r in hull.GetComponentsInChildren<MeshRenderer>()) Look.Fade(r, by, Color.white * lights, 0.999f);
        }
    }
}
