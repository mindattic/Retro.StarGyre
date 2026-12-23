using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// The inside of the sea eel that swallowed you (RSG-T59): a wet, fleshy gut streaming past the rail. Its wall
    /// is irregular lumps of flesh at uneven radius with long folds running along the flight line, carpets of villi
    /// reaching in, glowing veins that throb, hanging strands of mucus and germ specks drifting in the murk. A slow
    /// peristaltic wave swells and narrows the wall. No hoops anywhere: nothing here is a ring. It is all scenery and
    /// keeps out of the middle of the view. railSpeed may run backwards (the expulsion, RSG-T60): everything wraps
    /// round at whichever end it leaves. While shown it owns the fog and the camera's background.
    /// </summary>
    public sealed class Gut : MonoBehaviour
    {
        const int LumpCount = 120;
        const int FoldCount = 14;
        const int VillusCount = 130;
        const int VeinCount = 18;
        const int StrandCount = 10;
        const int SpeckCount = 220;
        const float NearZ = Tunnel.CameraZ - 4f;
        const float FarZ = 150f;
        const float Span = FarZ - NearZ;

        static readonly Color Flesh = new Color(0.62f, 0.2f, 0.24f);
        static readonly Color FleshDark = new Color(0.42f, 0.1f, 0.14f);
        static readonly Color Fold = new Color(0.75f, 0.3f, 0.32f);
        static readonly Color Villus = new Color(0.85f, 0.42f, 0.42f);
        static readonly Color Vein = new Color(1f, 0.18f, 0.3f);
        static readonly Color Mucus = new Color(0.85f, 0.9f, 0.6f);
        static readonly Color Speck = new Color(0.75f, 1f, 0.55f);
        static readonly Color FogColor = new Color(0.13f, 0.02f, 0.035f);
        static readonly Color Background = new Color(0.05f, 0.005f, 0.012f);

        sealed class Piece
        {
            public Transform T;
            public MeshRenderer R;
            public float Angle, Radius, Z;
            public Vector3 Scale;
            public float Phase;
        }

        Railscape rail;
        Piece[] lumps, folds, villi, veins, strands;
        Vector3[] speckPos, speckVerts;
        float[] speckMul, speckSize, speckPhase;
        Mesh speckMesh;
        float clock;

        public void Init(Railscape rail)
        {
            this.rail = rail;
            lumps = MakePool("Lump", LumpCount);
            folds = MakePool("Fold", FoldCount);
            villi = MakePool("Villus", VillusCount);
            veins = MakePool("Vein", VeinCount);
            strands = MakePool("Strand", StrandCount);
            for (int i = 0; i < LumpCount; i++) DressLump(lumps[i], i, Random.Range(NearZ, FarZ));
            for (int i = 0; i < FoldCount; i++) DressFold(folds[i], i, Random.Range(NearZ, FarZ));
            for (int i = 0; i < VillusCount; i++) DressVillus(villi[i], Random.Range(NearZ, FarZ));
            for (int i = 0; i < VeinCount; i++) DressVein(veins[i], Random.Range(NearZ, FarZ));
            for (int i = 0; i < StrandCount; i++) DressStrand(strands[i], Random.Range(NearZ, FarZ));

            speckPos = new Vector3[SpeckCount];
            speckMul = new float[SpeckCount];
            speckSize = new float[SpeckCount];
            speckPhase = new float[SpeckCount];
            for (int i = 0; i < SpeckCount; i++) SpawnSpeck(i, Random.Range(NearZ, FarZ));
            speckVerts = new Vector3[SpeckCount * 4];
            var idx = new int[SpeckCount * 6];
            for (int i = 0; i < SpeckCount; i++)
            {
                int v = i * 4, t = i * 6;
                idx[t] = v; idx[t + 1] = v + 1; idx[t + 2] = v + 2;
                idx[t + 3] = v; idx[t + 4] = v + 2; idx[t + 5] = v + 3;
            }
            speckMesh = new Mesh { name = "gut specks" };
            speckMesh.MarkDynamic();
            speckMesh.vertices = speckVerts;
            speckMesh.triangles = idx;
            speckMesh.bounds = new Bounds(new Vector3(0, 0, 60), new Vector3(240, 240, 240));
            MeshKit.Make("Specks", speckMesh, Look.Glow(Speck, 0.9f), transform);
            Show(false);
        }

        Piece[] MakePool(string name, int n)
        {
            var pool = new Piece[n];
            for (int i = 0; i < n; i++)
            {
                GameObject go = MeshKit.Make(name, null, Look.Lit(Flesh), transform);
                pool[i] = new Piece { T = go.transform, R = go.GetComponent<MeshRenderer>(), Phase = Random.value * 10f };
            }
            return pool;
        }

        public void Show(bool on)
        {
            gameObject.SetActive(on);
            if (on) clock = 0f;
        }

        // ---------------------------------------------------------------- dressing

        void DressLump(Piece p, int i, float z)
        {
            p.Z = z;
            p.Angle = Random.value * Tunnel.TwoPi;
            float wobble = Mathf.PerlinNoise(p.Angle * 0.9f, z * 0.035f + i * 0.013f);
            p.Radius = 16f + wobble * 5f;
            float c = Random.Range(2.6f, 5f);
            p.Scale = new Vector3(c * Random.Range(0.9f, 1.4f), c * Random.Range(0.45f, 0.75f), c * Random.Range(1f, 1.8f));
            p.T.GetComponent<MeshFilter>().sharedMesh = MeshKit.Ico(1f, 1, 0.3f, i % 6);
            p.R.sharedMaterial = Skins.Of(Surface.Hide, Random.value < 0.5f ? Flesh : FleshDark, 7f, 0.18f, Villus * 0.7f);
            // Flatten against the wall: local +Y points at the axis.
            p.T.localRotation = Quaternion.Euler(0f, 0f, p.Angle * Mathf.Rad2Deg + 90f) * Quaternion.Euler(Random.Range(-10f, 10f), Random.Range(0f, 360f), 0f);
        }

        void DressFold(Piece p, int i, float z)
        {
            // A long ridge running with the flight line, slightly twisted round the gut.
            p.Z = z;
            p.Angle = (i + Random.Range(-0.3f, 0.3f)) * Tunnel.TwoPi / FoldCount;
            p.Radius = 15.5f;
            p.Scale = new Vector3(Random.Range(1.2f, 2.2f), Random.Range(1.4f, 2.4f), Random.Range(18f, 34f));
            p.T.GetComponent<MeshFilter>().sharedMesh = MeshKit.Prism(5, 0.5f, 1f, 0.3f);
            p.R.sharedMaterial = Skins.Of(Surface.Hide, Fold, 5f, 0.22f, Villus * 0.5f);
            p.T.localRotation = Quaternion.Euler(0f, 0f, p.Angle * Mathf.Rad2Deg + 90f) * Quaternion.Euler(0f, Random.Range(-6f, 6f), 0f);
        }

        void DressVillus(Piece p, float z)
        {
            p.Z = z;
            p.Angle = Random.value * Tunnel.TwoPi;
            p.Radius = Random.Range(15.5f, 17.5f);
            // Tips stop short of radius 13 so nothing sits over the play field.
            float h = Mathf.Min(Random.Range(1f, 2.6f), p.Radius - 13f);
            float w = Random.Range(0.25f, 0.45f);
            p.Scale = new Vector3(w, h, w);
            p.T.GetComponent<MeshFilter>().sharedMesh = MeshKit.Pyramid(4, 1f, 1f);
            p.R.sharedMaterial = Look.Lit(Villus, 0.3f);
            p.T.localRotation = Quaternion.Euler(Random.Range(-20f, 20f), 0f, p.Angle * Mathf.Rad2Deg + 90f + Random.Range(-20f, 20f));
        }

        void DressVein(Piece p, float z)
        {
            p.Z = z;
            p.Angle = Random.value * Tunnel.TwoPi;
            p.Radius = Random.Range(15.2f, 16.2f);
            p.Scale = new Vector3(Random.Range(0.12f, 0.22f), 0.12f, Random.Range(8f, 20f));
            p.T.GetComponent<MeshFilter>().sharedMesh = MeshKit.Box(Vector3.one);
            p.R.sharedMaterial = Look.Glow(Vein, 2.2f);
            p.T.localRotation = Quaternion.Euler(0f, 0f, p.Angle * Mathf.Rad2Deg + 90f) * Quaternion.Euler(0f, Random.Range(-12f, 12f), 0f);
        }

        void DressStrand(Piece p, float z)
        {
            // Mucus hanging off the wall, across a little of it - never out over the middle.
            p.Z = z;
            p.Angle = Random.value * Tunnel.TwoPi;
            p.Radius = Random.Range(14.5f, 15.5f);
            p.Scale = new Vector3(0.1f, Random.Range(3f, 6f), 0.1f);
            p.T.GetComponent<MeshFilter>().sharedMesh = MeshKit.Box(Vector3.one);
            p.R.sharedMaterial = Look.Glow(Mucus, 0.9f);
            // Lying along the wall (tangential), drooping a little.
            p.T.localRotation = Quaternion.Euler(0f, 0f, p.Angle * Mathf.Rad2Deg + Random.Range(-25f, 25f));
        }

        void SpawnSpeck(int i, float z)
        {
            float a = Random.value * Tunnel.TwoPi;
            float r = Random.Range(2f, 15f);
            speckPos[i] = new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, z);
            speckMul[i] = Random.Range(0.75f, 1.2f);
            speckSize[i] = Random.Range(0.05f, 0.14f);
            speckPhase[i] = Random.value * 10f;
        }

        // ---------------------------------------------------------------- frame

        /// <summary>Wrap a depth round the gut's span, reporting whether it went past either end.</summary>
        static bool Wrap(ref float z)
        {
            if (z < NearZ) { z += Span; return true; }
            if (z > FarZ) { z -= Span; return true; }
            return false;
        }

        float Squeeze(float z) => 1f + 0.06f * Mathf.Sin(z * 0.09f - clock * 2.4f);   // the peristaltic wave

        Vector3 At(float angle, float radius, float z)
        {
            float r = radius * Squeeze(z);
            return new Vector3(Mathf.Cos(angle) * r, Mathf.Sin(angle) * r, z) + rail.Bend(Mathf.Min(z, 200f));
        }

        public void Tick(float dt, float railSpeed)
        {
            clock += dt;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = FogColor;
            RenderSettings.fogStartDistance = 10f;
            RenderSettings.fogEndDistance = 88f;
            if (Juice.I != null) Juice.I.Cam.backgroundColor = Background;

            float move = railSpeed * dt;

            for (int i = 0; i < lumps.Length; i++)
            {
                Piece p = lumps[i];
                p.Z -= move;
                if (Wrap(ref p.Z)) { float z = p.Z; DressLump(p, i, z); }
                p.T.localPosition = At(p.Angle, p.Radius, p.Z);
                p.T.localScale = p.Scale * (0.94f + 0.06f * Squeeze(p.Z));
            }
            for (int i = 0; i < folds.Length; i++)
            {
                Piece p = folds[i];
                p.Z -= move;
                if (Wrap(ref p.Z)) { float z = p.Z; DressFold(p, i, z); }
                p.T.localPosition = At(p.Angle, p.Radius, p.Z);
                p.T.localScale = p.Scale;
            }
            for (int i = 0; i < villi.Length; i++)
            {
                Piece p = villi[i];
                p.Z -= move;
                if (Wrap(ref p.Z)) { float z = p.Z; DressVillus(p, z); }
                p.T.localPosition = At(p.Angle, p.Radius, p.Z);
                // Villi sway, each a little out of step.
                float sway = Mathf.Sin(clock * 2.2f + p.Phase) * 0.12f;
                p.T.localScale = new Vector3(p.Scale.x, p.Scale.y * (1f + sway), p.Scale.z);
            }
            for (int i = 0; i < veins.Length; i++)
            {
                Piece p = veins[i];
                p.Z -= move;
                if (Wrap(ref p.Z)) { float z = p.Z; DressVein(p, z); }
                p.T.localPosition = At(p.Angle, p.Radius, p.Z);
                p.T.localScale = p.Scale;
                // A heartbeat runs through the veins.
                float beat = 0.45f + 0.55f * Mathf.Pow(Mathf.Abs(Mathf.Sin(clock * 2.6f + p.Phase * 0.3f)), 6f);
                Look.Fade(p.R, Vein * 2.2f, Color.black, beat);
            }
            for (int i = 0; i < strands.Length; i++)
            {
                Piece p = strands[i];
                p.Z -= move;
                if (Wrap(ref p.Z)) { float z = p.Z; DressStrand(p, z); }
                p.T.localPosition = At(p.Angle, p.Radius, p.Z);
                p.T.localScale = new Vector3(p.Scale.x, p.Scale.y * (1f + Mathf.Sin(clock * 1.3f + p.Phase) * 0.08f), p.Scale.z);
            }

            for (int i = 0; i < SpeckCount; i++)
            {
                Vector3 s = speckPos[i];
                s.z -= move * speckMul[i];
                float ph = speckPhase[i];
                s.x += Mathf.Sin(clock * 0.9f + ph) * 0.4f * dt;
                s.y += Mathf.Cos(clock * 0.7f + ph) * 0.4f * dt;
                if (s.z < NearZ || s.z > FarZ)
                {
                    SpawnSpeck(i, s.z < NearZ ? s.z + Span : s.z - Span);
                    s = speckPos[i];
                }
                speckPos[i] = s;
                Vector3 at = s + rail.Bend(Mathf.Min(s.z, 200f));
                float sz = speckSize[i];
                int v = i * 4;
                speckVerts[v] = at + new Vector3(-sz, -sz, 0f);
                speckVerts[v + 1] = at + new Vector3(sz, -sz, 0f);
                speckVerts[v + 2] = at + new Vector3(sz, sz, 0f);
                speckVerts[v + 3] = at + new Vector3(-sz, sz, 0f);
            }
            speckMesh.vertices = speckVerts;
        }
    }
}
