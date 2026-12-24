using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// The enemy sprites (RSG-T90): one atlas of original art drawn by tools/make_sprites.py, four looping frames per
    /// kind in <see cref="EnemyKind"/> order, sixteen 256-pixel cells to a row. A frame is a shared quad with its cell baked
    /// into the UVs, so every enemy draws with the same material and changing frame is only a mesh swap.
    /// </summary>
    public static class SpriteKit
    {
        public const int Frames = 4;
        const int Grid = 16;
        static Mesh[] quads;
        static Material normal, flash;

        static void Ensure()
        {
            if (normal != null) return;
            var atlas = Resources.Load<Texture2D>("Sprites/enemies-00");
            var basis = Resources.Load<Material>("Materials/sprite-unlit-00");
            if (atlas == null || basis == null) Debug.LogError("[StarGyre] enemy sprites missing: atlas " + (atlas != null) + ", material " + (basis != null));
            normal = Tinted(basis, atlas, "sprites", 1.3f);
            flash = Tinted(basis, atlas, "sprites-flash", 7f);
        }

        static Material Tinted(Material basis, Texture2D atlas, string name, float gain)
        {
            var m = new Material(basis) { name = name };
            m.SetTexture("_BaseMap", atlas);
            m.SetColor("_BaseColor", new Color(gain, gain, gain, 1f));
            return m;
        }

        public static Material Normal { get { Ensure(); return normal; } }
        /// <summary>The same art blown out to white-hot, for a hit.</summary>
        public static Material Flash { get { Ensure(); return flash; } }

        /// <summary>A unit quad showing one frame of a kind.</summary>
        public static Mesh Quad(EnemyKind kind, int frame)
        {
            if (quads == null) quads = new Mesh[Grid * Grid];
            int cell = (int)kind * Frames + frame % Frames;
            if (quads[cell] != null) return quads[cell];
            const float s = 1f / Grid, inset = 0.5f / 4096f;
            float u = (cell % Grid) * s, v = 1f - (cell / Grid + 1) * s;
            var m = new Mesh { name = kind + "-" + frame };
            m.vertices = new[] { new Vector3(-0.5f, -0.5f), new Vector3(0.5f, -0.5f), new Vector3(0.5f, 0.5f), new Vector3(-0.5f, 0.5f) };
            m.uv = new[] { new Vector2(u + inset, v + inset), new Vector2(u + s - inset, v + inset), new Vector2(u + s - inset, v + s - inset), new Vector2(u + inset, v + s - inset) };
            m.triangles = new[] { 0, 3, 2, 0, 2, 1 };
            m.RecalculateBounds();
            return quads[cell] = m;
        }
    }
}
