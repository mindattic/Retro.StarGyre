using UnityEngine;

namespace StarGyre
{
    /// <summary>Short names for what the act 8 bosses are put together from (RSG-T139): nodes, owned parts, turned and lofted metal.</summary>
    static class Machining
    {
        public static Vector3 P(float x, float y, float z) => new Vector3(x, y, z);

        /// <summary>A place round the middle by the player's angle, on a machine built bow along +z and turned to face you: its x runs the other way.</summary>
        public static Vector3 On(float a, float r, float z) => new Vector3(-Mathf.Cos(a) * r, Mathf.Sin(a) * r, z);
        /// <summary>Turned so that its +y points out from the middle there.</summary>
        public static Vector3 Outward(float a) => new Vector3(0f, 0f, 90f - a * Mathf.Rad2Deg);

        public static Transform Node(Transform on, string name, Vector3 at = default, Vector3 degrees = default)
        {
            Transform t = Smith.Node(on, name, at);
            t.localRotation = Quaternion.Euler(degrees);
            return t;
        }

        public static Kitbash.Job Of(string name, Material m) => Kitbash.Of(name).Coat(m);
        /// <summary>Bare works in the pack's own paint, darkened.</summary>
        public static Kitbash.Job Works(string name, float shade = 0.34f) => Kitbash.Of(name).Paint(Livery.Grey, new Color(shade * 1.3f, shade * 1.35f, shade * 1.5f), 0f);
        public static Transform Bit(Transform on, string name, Mesh mesh, Material m, Vector3 at = default, Vector3 degrees = default) => MeshKit.Child(on, name, mesh, m, at, degrees).transform;
        public static Foundry.Rib Rib(float z, float w, float h, float cut, float y = 0f) => new Foundry.Rib(z, w, h, cut, y);

        /// <summary>Turned about z: pairs of how far along and how far out.</summary>
        public static Mesh Turned(string key, int sides, params float[] zr)
        {
            var line = new Vector2[zr.Length / 2];
            for (int i = 0; i < line.Length; i++) line[i] = new Vector2(zr[i * 2], zr[i * 2 + 1]);
            return Foundry.Lathe("machined " + key, sides, line);
        }

        /// <summary>A hydraulic ram from one place to another; Bones.Push(barrel, rod) keeps it in line.</summary>
        public static void Ram(Skeleton bones, Transform on, Vector3 at, Transform to, Vector3 there, float length, float thick, Material sleeve, Material rod)
        {
            Transform a = Node(on, "Ram", at), b = Node(to, "Rod", there);
            string key = length + " " + thick;
            Bit(a, "Sleeve", Turned("ram " + key, 9, -thick, 0f, -thick, thick, length * 0.62f, thick, length * 0.66f, thick * 1.25f, length * 0.74f, thick * 1.25f, length * 0.74f, 0f), sleeve);
            Bit(b, "Rod", Turned("rod " + key, 8, -thick, 0f, -thick, thick * 1.1f, thick, thick * 1.1f, thick, thick * 0.55f, length * 0.9f, thick * 0.55f, length * 0.9f, 0f), rod);
            bones.Push(a, b);
        }
    }
}
