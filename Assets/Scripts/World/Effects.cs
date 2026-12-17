using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Explosions and sparks (RSG-T12): pooled glowing shards that fly apart, spin and shrink, plus expanding
    /// shock rings. One pool, ticked centrally, so a boss chain explosion doesn't allocate.
    /// </summary>
    public sealed class Effects : MonoBehaviour
    {
        public static Effects I { get; private set; }

        sealed class Shard
        {
            public Transform T;
            public MeshRenderer R;
            public Vector3 Vel, Spin;
            public float Life, MaxLife, Size;
            public bool Ring;
        }

        readonly List<Shard> live = new List<Shard>();
        readonly Stack<Shard> pool = new Stack<Shard>();
        readonly Stack<Shard> ringPool = new Stack<Shard>();
        Mesh shardMesh, ringMesh;

        void Awake()
        {
            I = this;
            shardMesh = MeshKit.Pyramid(3, 0.5f, 0.8f);
            ringMesh = MeshKit.Circle(1f, 40);
        }

        Shard Get(bool ring)
        {
            Stack<Shard> p = ring ? ringPool : pool;
            Shard s = p.Count > 0 ? p.Pop() : null;
            if (s == null)
            {
                GameObject go = MeshKit.Make(ring ? "ShockRing" : "Shard", ring ? ringMesh : shardMesh, Look.Flash, transform);
                s = new Shard { T = go.transform, R = go.GetComponent<MeshRenderer>(), Ring = ring };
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
                Shard s = Get(false);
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
            Shard r = Get(true);
            r.R.sharedMaterial = Look.Glow(color, 2f);
            r.T.position = at;
            r.T.rotation = Quaternion.identity;
            r.Vel = Vector3.zero;
            r.Spin = Vector3.zero;
            r.Size = 0.4f * size;
            r.MaxLife = r.Life = 0.35f + 0.1f * size;
        }

        /// <summary>A few small sparks, e.g. a shot glancing off armour.</summary>
        public void Sparks(Vector3 at, Color color, int count = 4)
        {
            Material m = Look.Glow(color, 2.2f);
            for (int i = 0; i < count; i++)
            {
                Shard s = Get(false);
                s.R.sharedMaterial = m;
                s.T.position = at;
                s.T.rotation = Random.rotation;
                s.Vel = Random.onUnitSphere * Random.Range(3f, 7f);
                s.Spin = Random.insideUnitSphere * 900f;
                s.Size = 0.12f;
                s.MaxLife = s.Life = 0.22f;
            }
        }

        public void Clear()
        {
            foreach (Shard s in live) { s.T.gameObject.SetActive(false); (s.Ring ? ringPool : pool).Push(s); }
            live.Clear();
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
                    (s.Ring ? ringPool : pool).Push(s);
                    live[i] = live[live.Count - 1];
                    live.RemoveAt(live.Count - 1);
                    continue;
                }
                float k = s.Life / s.MaxLife;
                if (s.Ring)
                {
                    float grow = s.Size * (1f + (1f - k) * 9f);
                    s.T.localScale = new Vector3(grow, grow, 1f);
                }
                else
                {
                    s.T.position += s.Vel * dt;
                    s.Vel *= 1f - dt * 1.8f;
                    s.T.Rotate(s.Spin * dt, Space.Self);
                    s.T.localScale = Vector3.one * s.Size * k;
                }
            }
        }
    }
}
