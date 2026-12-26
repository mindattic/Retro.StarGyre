using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Explosions and sparks (RSG-T12): pooled glowing shards that fly apart, spin and shrink, plus expanding
    /// shock rings. One pool, ticked centrally, so a boss chain explosion doesn't allocate. RSG-T78 adds tumbling
    /// low-poly debris for kills, star-shaped glints for muzzle flashes and the roll's landing sparkle, and hands
    /// the ribbon effects (roll streak, afterimages, engine exhaust) to <see cref="Vfx"/>.
    /// </summary>
    public sealed class Effects : MonoBehaviour
    {
        public static Effects I { get; private set; }

        // Shard is the burst's spinning pyramid, Ring the shock ring, Debris a lit tumbling chunk of hull, Glint a
        // flat four-point star (RSG-T78).
        enum Kind { Shard, Ring, Debris, Glint }
        const int KindCount = 4;

        sealed class Shard
        {
            public Transform T;
            public MeshRenderer R;
            public MeshFilter F;
            public Vector3 Vel, Spin;
            public float Life, MaxLife, Size, Twinkle;
            public Kind Kind;
        }

        readonly List<Shard> live = new List<Shard>();
        readonly Stack<Shard>[] pools = new Stack<Shard>[KindCount];
        Mesh shardMesh, ringMesh, glintMesh;
        Mesh[] debrisMeshes;

        void Awake()
        {
            I = this;
            for (int i = 0; i < KindCount; i++) pools[i] = new Stack<Shard>();
            shardMesh = MeshKit.Pyramid(3, 0.5f, 0.8f);
            ringMesh = MeshKit.Circle(1f, 40);
            glintMesh = MeshKit.Star(4, 0.5f, 0.11f, 0.02f);
            debrisMeshes = new[]
            {
                MeshKit.Box(new Vector3(0.5f, 0.28f, 0.12f)),
                MeshKit.Octa(0.34f, 0.18f, 0.1f),
                MeshKit.Prism(3, 0.3f, 0.14f),
                MeshKit.Pyramid(4, 0.28f, 0.42f),
            };
            gameObject.AddComponent<Vfx>();
            gameObject.AddComponent<Breakup>();
            gameObject.AddComponent<Solid>();
            gameObject.AddComponent<DangerSlice>();
        }

        Shard Get(Kind kind)
        {
            Stack<Shard> p = pools[(int)kind];
            Shard s = p.Count > 0 ? p.Pop() : null;
            if (s == null)
            {
                Mesh mesh = kind == Kind.Ring ? ringMesh : kind == Kind.Glint ? glintMesh : kind == Kind.Debris ? debrisMeshes[0] : shardMesh;
                GameObject go = MeshKit.Make(kind.ToString(), mesh, Look.Flash, transform);
                s = new Shard { T = go.transform, R = go.GetComponent<MeshRenderer>(), F = go.GetComponent<MeshFilter>(), Kind = kind };
            }
            s.T.gameObject.SetActive(true);
            live.Add(s);
            return s;
        }

        /// <summary>A burst of shards in the given colour; size 1 is an enemy, 3 is a boss part.</summary>
        /// <param name="shockRing">false for scenery blasts (RSG-T56): far-off fights shouldn't fill the view with rings.</param>
        public void Burst(Vector3 at, Color color, float size = 1f, int count = 14, bool shockRing = true)
        {
            Material m = Look.Glow(color, 2.6f);
            for (int i = 0; i < count; i++)
            {
                Shard s = Get(Kind.Shard);
                s.R.sharedMaterial = (i % 4 == 0) ? Look.Glow(Color.white, 2.5f) : m;
                s.T.position = at;
                s.T.rotation = Random.rotation;
                s.Vel = Random.onUnitSphere * Random.Range(4f, 13f) * Mathf.Sqrt(size);
                s.Vel.z *= 0.5f;
                s.Spin = Random.insideUnitSphere * 720f;
                s.Size = Random.Range(0.18f, 0.42f) * Mathf.Sqrt(size);
                s.MaxLife = s.Life = Random.Range(0.35f, 0.8f) * (0.7f + 0.3f * size);
            }
            if (!shockRing) return;
            Shard r = Get(Kind.Ring);
            r.R.sharedMaterial = Look.Glow(color, 2f);
            r.T.position = at;
            r.T.rotation = Quaternion.identity;
            r.Vel = Vector3.zero;
            r.Spin = Vector3.zero;
            r.Size = 0.4f * size;
            r.MaxLife = r.Life = 0.35f + 0.1f * size;
        }

        /// <summary>A lone shock ring (RSG-T100), e.g. where plasma lands.</summary>
        public void Shock(Vector3 at, Color color, float size, float life = 0.22f)
        {
            Shard r = Get(Kind.Ring);
            r.R.sharedMaterial = Look.Glow(color, 1.6f);
            r.T.position = at;
            r.T.rotation = Quaternion.identity;
            r.Vel = r.Spin = Vector3.zero;
            r.Size = size;
            r.MaxLife = r.Life = life;
        }

        /// <summary>A few small sparks, e.g. a shot glancing off armour.</summary>
        public void Sparks(Vector3 at, Color color, int count = 4)
        {
            Material m = Look.Glow(color, 2.2f);
            for (int i = 0; i < count; i++)
            {
                Shard s = Get(Kind.Shard);
                s.R.sharedMaterial = m;
                s.T.position = at;
                s.T.rotation = Random.rotation;
                s.Vel = Random.onUnitSphere * Random.Range(3f, 7f);
                s.Spin = Random.insideUnitSphere * 900f;
                s.Size = 0.12f;
                s.MaxLife = s.Life = 0.22f;
            }
        }

        /// <summary>
        /// Chunks of a destroyed enemy's hull (RSG-T78): lit, faintly glowing low-poly pieces in its colour that tumble
        /// slowly away, drift down the tunnel and shrink out. No physics, just a velocity with drag.
        /// </summary>
        public void Debris(Vector3 at, Color color, int count = 4, float size = 1f)
        {
            Material m = Look.Lit(color, 0.9f);
            for (int i = 0; i < count; i++)
            {
                Shard s = Get(Kind.Debris);
                s.F.sharedMesh = debrisMeshes[Random.Range(0, debrisMeshes.Length)];
                s.R.sharedMaterial = m;
                s.T.position = at;
                s.T.rotation = Random.rotation;
                Vector3 dir = Random.onUnitSphere;
                dir.z = Mathf.Abs(dir.z) * 0.6f + 0.2f;                 // mostly sideways, a little away down the tunnel
                s.Vel = dir.normalized * Random.Range(3f, 7.5f) * Mathf.Sqrt(size);
                s.Spin = Random.onUnitSphere * Random.Range(220f, 520f);
                s.Size = Random.Range(0.7f, 1.15f) * size;
                s.MaxLife = s.Life = Random.Range(0.75f, 1.15f);
            }
        }

        /// <summary>A muzzle flash (RSG-T78): a flat glowing star at the gun that lives a frame or two.</summary>
        public void Muzzle(Vector3 at, Color color, float size = 1f)
        {
            Shard s = Get(Kind.Glint);
            s.R.sharedMaterial = Look.Glow(color, 4f);
            s.T.position = at;
            s.T.rotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 90f));
            s.Vel = Vector3.zero;
            s.Spin = Vector3.zero;
            s.Size = size * Random.Range(0.85f, 1.15f);
            s.Twinkle = 0f;
            s.MaxLife = s.Life = 0.045f;
        }

        /// <summary>A scatter of twinkling star glints (RSG-T78), e.g. where the barrel roll lands. No ring.</summary>
        public void Sparkle(Vector3 at, Color color, int count = 8, float size = 1f)
        {
            Material m = Look.Glow(color, 3.4f), w = Look.Glow(Color.white, 3.6f);
            for (int i = 0; i < count; i++)
            {
                Shard s = Get(Kind.Glint);
                s.R.sharedMaterial = (i % 3 == 0) ? w : m;
                s.T.position = at + Random.insideUnitSphere * 0.3f;
                s.T.rotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 90f));
                Vector3 v = Random.onUnitSphere;
                v.z *= 0.3f;
                s.Vel = v * Random.Range(2.5f, 6.5f) * size;
                s.Spin = new Vector3(0f, 0f, Random.Range(-360f, 360f));
                s.Size = Random.Range(0.35f, 0.7f) * size;
                s.Twinkle = Random.Range(0.1f, 6.28f);
                s.MaxLife = s.Life = Random.Range(0.28f, 0.45f);
            }
        }

        public void Clear()
        {
            foreach (Shard s in live) { s.T.gameObject.SetActive(false); pools[(int)s.Kind].Push(s); }
            live.Clear();
            if (Vfx.I != null) Vfx.I.Clear();
            if (Breakup.I != null) Breakup.I.Clear();
        }

        void Update()
        {
            float dt = Time.deltaTime;
            for (int i = live.Count - 1; i >= 0; i--)
            {
                Shard s = live[i];
                s.Life -= dt;
                if (s.Life <= 0f)
                {
                    s.T.gameObject.SetActive(false);
                    pools[(int)s.Kind].Push(s);
                    live[i] = live[live.Count - 1];
                    live.RemoveAt(live.Count - 1);
                    continue;
                }
                float k = s.Life / s.MaxLife;
                switch (s.Kind)
                {
                    case Kind.Ring:
                        float grow = s.Size * (1f + (1f - k) * 9f);
                        s.T.localScale = new Vector3(grow, grow, 1f);
                        break;
                    case Kind.Debris:
                        s.T.position += s.Vel * dt;
                        s.Vel *= 1f - dt * 1.1f;
                        s.T.Rotate(s.Spin * dt, Space.Self);
                        s.T.localScale = Vector3.one * s.Size * Mathf.Clamp01(k * 2.5f);   // holds, then shrinks out
                        break;
                    case Kind.Glint:
                        s.T.position += s.Vel * dt;
                        s.Vel *= 1f - dt * 3f;
                        s.T.Rotate(s.Spin * dt, Space.Self);
                        float tw = s.Twinkle == 0f ? 1f : 0.55f + 0.45f * Mathf.Abs(Mathf.Sin(s.Twinkle + s.Life * 38f));
                        s.T.localScale = Vector3.one * s.Size * (s.Twinkle == 0f ? 0.7f + 0.3f * k : k * tw);
                        break;
                    default:
                        s.T.position += s.Vel * dt;
                        s.Vel *= 1f - dt * 1.8f;
                        s.T.Rotate(s.Spin * dt, Space.Self);
                        s.T.localScale = Vector3.one * s.Size * k;
                        break;
                }
            }
        }
    }
}
