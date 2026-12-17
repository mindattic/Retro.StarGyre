using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace StarGyre.EditorTools
{
    /// <summary>
    /// Exports the game's own low-poly ships as OBJ + MTL with a generated "tech panel" skin, for comparing enemy looks
    /// in MindAttic.MeshViewer (RSG-T46). Each ship is built exactly as the game builds it (Enemy.Create /
    /// PlayerShip.Create), its parts merged into one mesh, and given box-projected UVs so a panel texture wraps it.
    /// Also writes a unit quad (tilted to the game camera's angle) for sprite-on-quad tests.
    ///   Unity -batchmode -nographics -projectPath . -executeMethod StarGyre.EditorTools.LineupExport.Export [-lineupOut DIR]
    /// Default output: R:\Assets\StarGyre\Lineup.
    /// </summary>
    public static class LineupExport
    {
        static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        public static void Export()
        {
            string outDir = @"R:\Assets\StarGyre\Lineup";
            string[] args = System.Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++) if (args[i] == "-lineupOut") outDir = args[i + 1];
            string lowDir = Path.Combine(outDir, "lowpoly-skinned");
            string quadDir = Path.Combine(outDir, "sprite-quad");
            Directory.CreateDirectory(lowDir);
            Directory.CreateDirectory(quadDir);

            var ships = new List<(string name, GameObject go, Color tint)>();
            foreach (EnemyKind k in new[] { EnemyKind.Drone, EnemyKind.Weaver, EnemyKind.Gunner, EnemyKind.Bruiser, EnemyKind.Bat, EnemyKind.Satellite })
            {
                Enemy e = Enemy.Create(k, null);
                ships.Add((k.ToString().ToLowerInvariant(), e.gameObject, TintOf(e.gameObject)));
            }
            PlayerShip p = PlayerShip.Create(null);
            p.gameObject.SetActive(true);
            ships.Add(("player", p.gameObject, new Color(0.82f, 0.86f, 0.95f)));

            int seed = 11;
            foreach (var (name, go, tint) in ships)
            {
                string tex = $"{name}-skin-00.png";
                File.WriteAllBytes(Path.Combine(lowDir, tex), PanelTexture(1024, tint, seed++).EncodeToPNG());
                WriteObj(Path.Combine(lowDir, $"{name}-00"), go, tex);
                Object.DestroyImmediate(go);
            }

            WriteQuad(Path.Combine(quadDir, "tilted-quad-00"), 35f);
            WriteQuad(Path.Combine(quadDir, "flat-quad-00"), 0f);
            File.WriteAllText(Path.Combine(outDir, "README.txt"),
                "StarGyre lineup (RSG-T46), exported by Assets/Editor/LineupExport.cs.\r\n" +
                "lowpoly-skinned/: the game's own low-poly ships (merged parts, box-projected UVs) with a generated tech-panel skin each.\r\n" +
                "sprite-quad/: a unit quad, flat and tilted 35 degrees toward the camera like the game's view, for a sprite texture.\r\n" +
                "All of it is original and generated; safe to share.\r\n");
            Debug.Log($"[StarGyre] lineup exported to {outDir}");
            if (Application.isBatchMode) EditorApplication.Exit(0);
        }

        static Color TintOf(GameObject go)
        {
            // The largest lit part's base colour stands for the ship.
            float best = -1f; Color c = Color.gray;
            foreach (MeshRenderer r in go.GetComponentsInChildren<MeshRenderer>(true))
            {
                MeshFilter f = r.GetComponent<MeshFilter>();
                if (f == null || f.sharedMesh == null || f.sharedMesh.GetTopology(0) != MeshTopology.Triangles) continue;
                float size = f.sharedMesh.bounds.size.sqrMagnitude;
                if (size > best && r.sharedMaterial != null && r.sharedMaterial.HasProperty("_BaseColor"))
                {
                    best = size;
                    c = r.sharedMaterial.GetColor("_BaseColor");
                }
            }
            c.a = 1f;
            return c;
        }

        /// <summary>Every triangle part under go, in go's space, as one OBJ with box-projected UVs.</summary>
        static void WriteObj(string pathNoExt, GameObject go, string texture)
        {
            string name = Path.GetFileName(pathNoExt);
            var sb = new StringBuilder();
            sb.AppendLine($"# StarGyre low-poly ship '{name}' (RSG-T46)");
            sb.AppendLine($"mtllib {name}.mtl");
            sb.AppendLine($"o {name}");
            sb.AppendLine("usemtl skin");
            Matrix4x4 toRoot = go.transform.worldToLocalMatrix;
            int vBase = 1;
            foreach (MeshFilter f in go.GetComponentsInChildren<MeshFilter>(true))
            {
                Mesh m = f.sharedMesh;
                if (m == null || m.GetTopology(0) != MeshTopology.Triangles) continue;
                Matrix4x4 mat = toRoot * f.transform.localToWorldMatrix;
                Vector3[] v = m.vertices;
                int[] t = m.triangles;
                for (int i = 0; i < t.Length; i += 3)
                {
                    Vector3 a = mat.MultiplyPoint3x4(v[t[i]]), b = mat.MultiplyPoint3x4(v[t[i + 1]]), c = mat.MultiplyPoint3x4(v[t[i + 2]]);
                    Vector3 n = Vector3.Cross(b - a, c - a).normalized;
                    foreach (Vector3 q in new[] { a, b, c })
                    {
                        // OBJ is right-handed: mirror X so the model isn't flipped in other tools.
                        sb.Append("v ").Append(F(-q.x)).Append(' ').Append(F(q.y)).Append(' ').Append(F(q.z)).AppendLine();
                        Vector2 uv = BoxUv(q, n);
                        sb.Append("vt ").Append(F(uv.x)).Append(' ').Append(F(uv.y)).AppendLine();
                    }
                    sb.Append("vn ").Append(F(-n.x)).Append(' ').Append(F(n.y)).Append(' ').Append(F(n.z)).AppendLine();
                    int vn = vBase / 3 + 1;
                    // Mirroring X flips the winding, so list the corners reversed.
                    sb.AppendLine($"f {vBase + 2}/{vBase + 2}/{vn} {vBase + 1}/{vBase + 1}/{vn} {vBase}/{vBase}/{vn}");
                    vBase += 3;
                }
            }
            File.WriteAllText(pathNoExt + ".obj", sb.ToString());
            File.WriteAllText(pathNoExt + ".mtl", $"newmtl skin\nKd 1 1 1\nKa 0 0 0\nKs 0.2 0.2 0.2\nNs 40\nmap_Kd {texture}\n");
        }

        static Vector2 BoxUv(Vector3 p, Vector3 n)
        {
            const float scale = 0.9f;   // texture repeats about every 1.1 units
            Vector3 an = new Vector3(Mathf.Abs(n.x), Mathf.Abs(n.y), Mathf.Abs(n.z));
            if (an.x >= an.y && an.x >= an.z) return new Vector2(p.z, p.y) * scale;
            if (an.y >= an.z) return new Vector2(p.x, p.z) * scale;
            return new Vector2(p.x, p.y) * scale;
        }

        static void WriteQuad(string pathNoExt, float tiltDeg)
        {
            string name = Path.GetFileName(pathNoExt);
            Quaternion q = Quaternion.AngleAxis(tiltDeg, Vector3.right);
            Vector3[] c = { new Vector3(-1, -1, 0), new Vector3(1, -1, 0), new Vector3(1, 1, 0), new Vector3(-1, 1, 0) };
            Vector3 n = q * Vector3.back;
            var sb = new StringBuilder();
            sb.AppendLine($"# unit quad tilted {tiltDeg} degrees (RSG-T46): put a sprite on it");
            sb.AppendLine($"mtllib {name}.mtl\no {name}\nusemtl sprite");
            foreach (Vector3 v in c) { Vector3 r = q * v; sb.AppendLine($"v {F(-r.x)} {F(r.y)} {F(r.z)}"); }
            sb.AppendLine("vt 0 0\nvt 1 0\nvt 1 1\nvt 0 1");
            sb.AppendLine($"vn {F(-n.x)} {F(n.y)} {F(n.z)}");
            sb.AppendLine("f 3/3/1 2/2/1 1/1/1\nf 4/4/1 3/3/1 1/1/1");
            File.WriteAllText(pathNoExt + ".obj", sb.ToString());
            File.WriteAllText(pathNoExt + ".mtl", "newmtl sprite\nKd 1 1 1\nmap_Kd sprite.png\nmap_d sprite.png\n");
        }

        /// <summary>An original sci-fi hull texture: tinted plates, panel seams, rivets, greebles and a few light strips.</summary>
        static Texture2D PanelTexture(int size, Color tint, int seed)
        {
            var rng = new System.Random(seed);
            var px = new Color[size * size];
            Color baseC = Color.Lerp(tint, new Color(0.55f, 0.57f, 0.62f), 0.35f);
            for (int i = 0; i < px.Length; i++) px[i] = baseC;

            void Rect(int x0, int y0, int w, int h, System.Func<Color, Color> f)
            {
                for (int y = Mathf.Max(0, y0); y < Mathf.Min(size, y0 + h); y++)
                    for (int x = Mathf.Max(0, x0); x < Mathf.Min(size, x0 + w); x++)
                        px[y * size + x] = f(px[y * size + x]);
            }

            // Plates: recursive splits, each with its own shade, seams between.
            void Split(int x, int y, int w, int h, int depth)
            {
                if (depth == 0 || (w < 140 && h < 140) || (depth < 3 && rng.NextDouble() < 0.25))
                {
                    float shade = 0.82f + (float)rng.NextDouble() * 0.3f;
                    Rect(x, y, w, h, c => c * shade);
                    // Seam (dark) and bevel highlight.
                    Rect(x, y, w, 3, c => c * 0.35f);
                    Rect(x, y, 3, h, c => c * 0.35f);
                    Rect(x + 3, y + 3, w - 3, 2, c => Color.Lerp(c, Color.white, 0.25f));
                    // Rivets along the edges of bigger plates.
                    if (w > 120 && h > 60)
                        for (int r = x + 14; r < x + w - 10; r += 28) { Rect(r, y + 9, 4, 4, c => c * 0.55f); Rect(r, y + h - 12, 4, 4, c => c * 0.55f); }
                    // Greebles.
                    int g = rng.Next(0, 4);
                    for (int i = 0; i < g; i++)
                    {
                        int gw = rng.Next(16, Mathf.Max(18, w / 3)), gh = rng.Next(8, Mathf.Max(10, h / 4));
                        int gx = x + rng.Next(8, Mathf.Max(9, w - gw - 8)), gy = y + rng.Next(8, Mathf.Max(9, h - gh - 8));
                        float s2 = rng.NextDouble() < 0.5 ? 0.62f : 1.18f;
                        Rect(gx, gy, gw, gh, c => c * s2);
                        Rect(gx, gy + gh - 2, gw, 2, c => c * 0.5f);
                    }
                    // Now and then a light strip in the ship's colour.
                    if (rng.NextDouble() < 0.18 && w > 90)
                    {
                        Color glow = Color.Lerp(tint, Color.white, 0.45f) * 1.25f;
                        Rect(x + 12, y + h / 2 - 3, w - 24, 6, c => glow);
                    }
                    return;
                }
                bool vertical = w > h ? rng.NextDouble() < 0.75 : rng.NextDouble() < 0.25;
                if (vertical) { int cut = w / 2 + rng.Next(-w / 5, w / 5 + 1); Split(x, y, cut, h, depth - 1); Split(x + cut, y, w - cut, h, depth - 1); }
                else { int cut = h / 2 + rng.Next(-h / 5, h / 5 + 1); Split(x, y, w, cut, depth - 1); Split(x, y + cut, w, h - cut, depth - 1); }
            }
            Split(0, 0, size, size, 6);

            // Fine grime noise.
            for (int i = 0; i < px.Length; i++)
            {
                float nse = 0.94f + (float)rng.NextDouble() * 0.08f;
                Color c = px[i] * nse; c.a = 1f; px[i] = c;
            }
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.SetPixels(px);
            tex.Apply();
            return tex;
        }

        static string F(float v) => v.ToString("0.#####", Inv);
    }
}
