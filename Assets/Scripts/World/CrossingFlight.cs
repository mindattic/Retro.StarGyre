using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    // What is seen of the Crossing (RSG-T295), and the taking down of what was left behind.
    public sealed partial class Crossing
    {
        readonly List<Scenic.Bulk> old = new List<Scenic.Bulk>(), fresh = new List<Scenic.Bulk>(), restless = new List<Scenic.Bulk>();
        readonly List<MeshRenderer> airs = new List<MeshRenderer>(), hidden = new List<MeshRenderer>();
        int looked;

        /// <summary>Before the scenery moves: where the edges are now, and the old world's own frame once the rail has gone over to the new one.</summary>
        internal void Before(float dt, float speed)
        {
            if (!busy) return;
            Settle();
            age += dt;
            // A few of its things measured each frame, while it still stands.
            for (int n = 0; n < 6 && leaving != null && looked < leaving.Streamed.Count; n++)
            {
                Scenic.Bulk b = Scenic.Measure(leaving.Streamed[looked++]);
                if (b != null) old.Add(b);
            }
            if (!half)
            {
                if (age > 1.1f) ends -= speed * dt;
                if (leaving != null) Leave(dt, speed);
            }
            if (!swapped) return;
            begins -= speed * dt;
            if (coming == null) return;
            coming.WorldBegins = begins;
            coming.Reaching = Mathf.MoveTowards(coming.Reaching, 1f, dt / 1.4f);
            foreach (MeshRenderer r in airs) if (r != null) r.forceRenderingOff = r.transform.position.z < begins;
        }

        void Leave(float dt, float speed)
        {
            leaving.Reaching = Mathf.Clamp01(1f - age / 1.1f);
            if (age > 1.1f)
            {
                if (!leaving.IsTorn) leaving.Loose(hidden);
                leaving.WorldEnds = ends;
                foreach (Scenic.Item it in leaving.Streamed) if (it.Mul < 1f && it.Pos.z > ends) it.Pos.z -= speed * (1f - it.Mul) * dt;      // nothing stays behind out here
            }
            if (swapped) leaving.Tick(dt, speed);
            foreach (MeshRenderer r in hidden) if (r != null) r.forceRenderingOff = r.transform.position.z > ends;
            if (!swapped || ends > Behind) return;
            hidden.Clear();
            old.Clear();
            Discard(leaving);
            leaving = null;
        }

        /// <summary>After it has moved: the lifting and the settling, what is adrift, and the light.</summary>
        internal void After(float dt, float speed)
        {
            clock += dt;
            Carry(dt, speed);
            if (!busy) { Threads(); return; }
            if (leaving != null && !half && ends < Edge) { float loose = Loose; foreach (Scenic.Bulk b in old) Stir(b, (ends - b.It.Pos.z) / 105f, loose * Mathf.InverseLerp(-4f, 112f, b.It.Pos.z), 9f); }
            if (coming != null && swapped) foreach (Scenic.Bulk b in fresh) Stir(b, (b.It.Pos.z - begins) / 125f, Mathf.InverseLerp(26f, 104f, b.It.Pos.z), 13f);
            Release(speed * dt);
            Threads();

            float w = Depth;
            Color dark = Color.Lerp(from.Fog, to.Fog, swapped ? 0.8f : 0.25f * Mathf.Clamp01(age / 4f));
            dark = dark * (0.12f / Mathf.Max(0.16f, dark.maxColorComponent)) + Dim;
            dark.a = 1f;
            // The arrival alone closes right in, to change worlds unseen, and opens again.
            opened = !half || swapped ? Mathf.MoveTowards(opened, 1f, dt / 1.2f) : 0f;
            float open = half ? Mathf.SmoothStep(0f, 1f, opened) : 1f;
            rail.OverrideColor = dark;
            rail.OverrideStart = Mathf.Lerp(3f, 34f, open);
            rail.OverrideEnd = Mathf.Lerp(24f, 158f, open);
            rail.OverrideWeight = w;
            RenderSettings.ambientLight = Color.Lerp(ambient, ambient * new Color(0.72f, 0.7f, 0.95f), w);
            if (AudioHub.I != null) AudioHub.I.Fade = 1f - 0.88f * w;
            // One speed all the way over, whatever the two rails run at.
            float own = Own, want = !swapped || begins > 70f ? cruise : own;
            pace = Mathf.MoveTowards(pace, want, dt * (want < pace ? 16f : 9f));
            rail.SpeedScale = pace / own;

            if (!swapped || begins > Behind || leaving != null) return;
            if (coming != null) coming.Mend();
            rail.LetGoOthers(this);
            Told();
            Finish();
        }

        float Own => Mathf.Max(8f, rail.Active ? rail.CurrentTheme.RailSpeed : 30f);

        /// <summary>Hold a thing off its place, outward and turned, by how near its world's edge it is and how far from the ship.</summary>
        void Stir(Scenic.Bulk b, float fromEdge, float far, float most)
        {
            if (fromEdge < 0f || fromEdge >= 1f || far <= 0f || b.Wide || b.It.T == null || !b.It.T.gameObject.activeSelf) return;
            float k = (1f - fromEdge) * far;
            k *= k * (3f - 2f * k);
            Vector2 side = Scenic.Side(b).normalized;
            float off = k * (most + 0.35f * b.Size);
            Transform t = b.It.T;
            t.localPosition += new Vector3(side.x * off, side.y * off + 0.25f * off * Mathf.Max(0f, side.y), 0f);
            if (!b.Turns) return;
            // Never turned further than it has moved out of the way, so no end of it swings in to where the ship flies.
            float turn = Mathf.Min(0.9f * k, off / Mathf.Max(1f, b.Size));
            b.Was = t.localRotation;
            b.Turned = true;
            t.localRotation = Quaternion.AngleAxis(turn * Mathf.Rad2Deg, Way(b.Seed)) * b.Was;
            restless.Add(b);
        }

        static Vector3 Way(int seed)
        {
            float a = Mathf.Repeat((seed & 0xffff) * 0.618034f, 1f) * Tunnel.TwoPi, y = Mathf.Repeat((seed & 0xffff) * 0.754878f, 1f) * 1.6f - 0.8f;
            float r = Mathf.Sqrt(Mathf.Max(0f, 1f - y * y));
            return new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r);
        }

        // ---------------------------------------------------------------- pieces adrift

        const int Strands = 14, Points = 12;
        sealed class Stray { public Transform T; public Hazard H; public Vector3 At, Axis; public float Rate, Out, Mul, Size; public Color Hue; }
        readonly List<Stray> strays = new List<Stray>();
        Skein skein;
        float sinceBig, sinceNear;
        int cast, sown;
        bool drawn;

        /// <summary>As the way goes by: another piece of one world or the other, out where the veil still hides it.</summary>
        void Release(float gone)
        {
            if (Waiting) return;
            if (!half && ends > 160f || half && !Dark || swapped && begins < 112f) return;
            // The arrival alone has no edge to fly out over: a few of the old world's pieces come straight out of the dark.
            if (half && !swapped && sown < 9) Adrift(false, 36f + 15f * sown++);
            bool early = !swapped || begins > 160f;
            sinceBig += gone;
            sinceNear += gone;
            // First only the old, then a few of the new, then the new alone.
            float newer = half || swapped ? 1f : making == null ? Mathf.Clamp01((170f - ends) / 130f) : fresh.Count > 30 ? 0.25f : 0f;
            if (sinceBig > (early ? 11f : 7f))
            {
                sinceBig = 0f;
                Adrift(UnityEngine.Random.value < newer);
            }
            else if (sinceNear > 48f && early)
            {
                sinceNear = 0f;
                Near(UnityEngine.Random.value < newer);
            }
        }

        Scenic.Bulk Choose(bool isNew, bool small)
        {
            List<Scenic.Bulk> all = isNew ? fresh : old;
            for (int n = 0; n < 24 && all.Count > 0; n++)
            {
                Scenic.Bulk b = all[UnityEngine.Random.Range(0, all.Count)];
                if (b.It.T == null || b.Parts > (small ? 14 : 30) || b.Corners > (small ? 5000 : 24000) || !b.Solid) continue;
                if (small ? b.Size > 0.7f && b.Size < 14f : b.Size > 1.6f && b.Size < 30f) return b;
            }
            return null;
        }

        /// <summary>A copy of a thing of either world, its middle on the holder's own point. It shares its shapes and skins.</summary>
        Transform Copy(Scenic.Bulk b, Transform under, float size)
        {
            var hold = new GameObject("Adrift " + b.It.T.name).transform;
            hold.SetParent(under, false);
            Transform t = Instantiate(b.It.T.gameObject, hold).transform;
            t.localRotation = Quaternion.identity;
            t.localPosition = -b.Middle;
            t.gameObject.SetActive(true);
            hold.localScale = Vector3.one * (size / b.Size);
            hold.localRotation = b.It.T.localRotation;
            return hold;
        }

        void Adrift(bool isNew, float at = 164f)
        {
            Scenic.Bulk b = Choose(isNew, false);
            if (b == null) { isNew = !isNew; b = Choose(isNew, false); }
            if (b == null) return;
            float size = Mathf.Min(b.Size, 13f), a = cast++ * 2.39996f + UnityEngine.Random.Range(-0.3f, 0.3f), v = UnityEngine.Random.value;
            float r = 14.5f + size + 17f * v * Mathf.Sqrt(v);
            var s = new Stray
            {
                T = Copy(b, adrift, size), At = new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, at + size), Axis = Way(cast * 7), Size = size,
                Rate = UnityEngine.Random.Range(14f, 46f) / Mathf.Sqrt(size), Mul = UnityEngine.Random.Range(0.86f, 1.06f),
                // What has come loose goes on outward; what is arriving draws in, no nearer than its own size allows.
                Out = isNew ? -1.4f : 2.2f, Hue = Color.Lerp(Thread, (isNew ? to : from).Accent, 0.45f)
            };
            strays.Add(s);
            s.T.localPosition = s.At + rail.Bend(s.At.z);
            count++;
        }

        /// <summary>One in the way, to fly round or shoot: seen from far off, one at a time, with a thread on it.</summary>
        void Near(bool isNew)
        {
            Game g = Game.I;
            if (g == null || g.State != Game.Mode.Playing) return;
            Scenic.Bulk b = Choose(isNew, true);
            if (b == null) { isNew = !isNew; b = Choose(isNew, true); }
            if (b == null) return;
            var h = new GameObject("Flotsam").AddComponent<Flotsam>();
            h.transform.SetParent(g.HazardRoot, false);
            h.Set(Copy(b, h.transform, 1.35f), UnityEngine.Random.value * Tunnel.TwoPi, Way(++cast * 11));
            g.AddHazard(h);
            strays.Add(new Stray { T = h.transform, H = h, Size = 1.35f, Axis = Way(cast), Hue = Color.Lerp(Thread, (isNew ? to : from).Accent, 0.3f) });
        }

        void Carry(float dt, float speed)
        {
            for (int i = strays.Count - 1; i >= 0; i--)
            {
                Stray s = strays[i];
                if (s.T == null || (s.H == null ? s.At.z < Tunnel.CameraZ - 6f - s.Size : s.H.Dead))
                {
                    if (s.T != null && s.H == null) Destroy(s.T.gameObject);
                    strays.RemoveAt(i);
                    continue;
                }
                if (s.H != null) continue;      // the game moves its own
                s.At.z -= speed * s.Mul * dt;
                Vector2 p = s.At;
                p = p.normalized * Mathf.Max(14.5f + s.Size, p.magnitude + s.Out * dt);
                s.At = new Vector3(p.x, p.y, s.At.z);
                s.T.localPosition = s.At + rail.Bend(s.At.z);
                s.T.Rotate(s.Axis * (s.Rate * dt), Space.World);
            }
        }

        /// <summary>From each of the pieces a thread is drawn off ahead, all to one place far along the way.</summary>
        void Threads()
        {
            if (!busy && !drawn) return;
            skein ??= new Skein(transform, "Threads", Strands, Points);
            drawn = busy;
            float lit = Depth;
            for (int s = 0; s < Strands; s++)
            {
                int i = strays.Count - 1 - s;
                if (i < 0 || lit <= 0.01f || strays[i].T == null) { skein.Hide(s); continue; }
                Stray one = strays[i];
                Vector3 a = one.T.position, b = rail.Bend(150f) + new Vector3(0f, 5f, 150f);
                float near = Mathf.InverseLerp(Tunnel.CameraZ + 3f, 10f, a.z), seed = one.Axis.x * 9f + one.Size;
                for (int k = 0; k < Points; k++)
                {
                    float u = k / (Points - 1f), slack = Mathf.Sin(u * Mathf.PI) * 3.4f;
                    Vector3 at = Vector3.Lerp(a, b, u);
                    // It keeps wide of the middle, where the shots go.
                    Vector2 across = at;
                    float r = across.magnitude, clear = Mathf.Min(1f, u * 5f) * (1f - u) * 11f;
                    if (one.H == null && r < clear) across = (r > 0.1f ? across / r : Vector2.up) * clear;
                    at = new Vector3(across.x + slack * Mathf.Sin(clock * 0.6f + seed + u * 5f), across.y + slack * Mathf.Cos(clock * 0.47f + seed * 1.7f + u * 4f), at.z);
                    skein.Set(s, k, at, 0.13f * (1f - 0.6f * u), one.Hue, lit * near * 0.6f * Mathf.InverseLerp(122f, 62f, at.z) * Mathf.Min(1f, (1f - u) * 6f));
                }
            }
            skein.Lay(1.5f);
        }

        void OnDestroy()
        {
            skein?.Drop();
            if (nursery != null) Destroy(nursery.gameObject);
            if (attic != null) Destroy(attic.gameObject);
        }

        // ---------------------------------------------------------------- unmaking

        const int ThingsAFrame = 90, MeshesAFrame = 12, OwnAFrame = 24;
        readonly List<IEnumerator> trash = new List<IEnumerator>();

        /// <summary>Take a place out of the world now, and to pieces over the frames that follow.</summary>
        internal void Discard(Scenic s)
        {
            if (s == null) return;
            rail.Forget(s);
            s.transform.SetParent(attic, false);        // which is put away, and so is all of it
            trash.Add(Unmaking(s));
        }
        internal void Discard(GameObject land, List<UnityEngine.Object> own) => trash.Add(Unmaking(land, own));

        IEnumerator Unmaking(Scenic s)
        {
            doing = "taking down";
            var meshes = new HashSet<Mesh>();
            foreach (MeshFilter f in s.GetComponentsInChildren<MeshFilter>(true)) if (f.sharedMesh != null && !MeshKit.IsKept(f.sharedMesh)) meshes.Add(f.sharedMesh);
            var own = new List<UnityEngine.Object>();
            s.Mine(own);
            yield return null;
            Transform root = s.transform;
            for (int i = root.childCount - 1; i >= 0;)
            {
                for (int n = 0; n < ThingsAFrame && i >= 0; i--)
                {
                    GameObject g = root.GetChild(i).gameObject;
                    int many = Under(g.transform);
                    n += many;
                    freedThings += many;
                    Destroy(g);
                }
                yield return null;
            }
            // Pieces of it may still be adrift, and wrecks of them: they share its shapes.
            while (busy || strays.Count > 0) yield return null;
            for (float until = clock + 2f; clock < until;) yield return null;
            // Whatever came from the shared shelf for this place and for nothing since; and of its own, what no one else has taken up.
            foreach (Mesh m in MeshKit.Release(s)) meshes.Add(m);
            Destroy(s.gameObject);
            yield return null;
            foreach (MeshFilter f in FindObjectsByType<MeshFilter>(FindObjectsInactive.Include, FindObjectsSortMode.None)) if (f.sharedMesh != null) meshes.Remove(f.sharedMesh);
            yield return null;
            int k = 0;
            foreach (Mesh m in meshes)
            {
                if (m == null) continue;
                Destroy(m);
                freedMeshes++;
                if (++k % MeshesAFrame == 0) yield return null;
            }
            foreach (UnityEngine.Object o in own)
            {
                if (o == null) continue;
                Destroy(o);
                freedOwn++;
                if (++k % OwnAFrame == 0) yield return null;
            }
            if (trash.Count == 1) Debug.Log($"[StarGyre] taken down: {freedThings} objects, {freedMeshes} meshes, {freedOwn} materials and images; at most some {ThingsAFrame} objects, {MeshesAFrame} meshes or {OwnAFrame} materials a frame");
            doing = "";
        }

        IEnumerator Unmaking(GameObject land, List<UnityEngine.Object> own)
        {
            while (busy) yield return null;
            Destroy(land);
            foreach (UnityEngine.Object o in own) { if (o == null) continue; yield return null; Destroy(o); freedOwn++; }
        }

        static int Under(Transform t)
        {
            int n = 1;
            for (int i = 0; i < t.childCount; i++) n += Under(t.GetChild(i));
            return n;
        }

        // ---------------------------------------------------------------- the account

        int stageTo, slices, count, late, freedThings, freedMeshes, freedOwn;
        float spent, longest, worst, startedAt;
        string longestAt = "", worstAt = "", was = "";

        void Tally(int stage)
        {
            stageTo = stage;
            slices = count = late = freedThings = freedMeshes = freedOwn = looked = 0;
            spent = longest = worst = 0f;
            longestAt = worstAt = "";
            startedAt = Time.unscaledTime;
        }

        void Watch()
        {
            if (busy)
            {
                float dt = Time.unscaledDeltaTime;
                if (dt > Late) late++;
                if (dt > worst) { worst = dt; worstAt = was; }
            }
            was = doing;
        }

        void Told() => Debug.Log(FormattableString.Invariant($"[StarGyre] crossing to stage {stageTo}: {Time.unscaledTime - startedAt:0.0} s, dark held {heldFor:0.0} s for the building; {slices} slices of work, {spent:0} ms in all, the longest {longest:0} ms ({longestAt}); {count} pieces adrift; worst frame {worst * 1000f:0} ms ({worstAt}), {late} over {Late * 1000f:0} ms"));
    }

    /// <summary>A piece of one world or the other that has drifted onto the ring (RSG-T295): fly round it, or shoot it apart.</summary>
    public sealed class Flotsam : Hazard
    {
        const float Reach = 1.35f;
        float angle, z = SpawnZ + 10f;
        int hp = 3;
        Vector3 axis;
        Transform model;
        static float Speed => Railscape.I != null ? Mathf.Max(20f, Railscape.I.Speed * 0.92f) : 36f;

        internal void Set(Transform copy, float at, Vector3 about)
        {
            model = copy;
            angle = at;
            axis = about;
            transform.position = Entries.Drift(angle, z);
        }

        // What touches the ship is the thing itself, as drawn: see Solid.
        public override void Tick(float dt, Game game)
        {
            z -= Speed * dt;
            transform.position = Entries.Drift(angle, z);
            model.Rotate(axis * (34f * dt), Space.World);
            if (z < Tunnel.CameraZ - 3f) Remove();
        }

        public override bool Threatens(float a, float within)
            => z > -2f && z < Speed * within && Mathf.Abs(Tunnel.Delta(angle, a)) < (Reach + 1f) / Tunnel.RingRadius;

        public override bool ShotHits(float a, float prevZ, float zz, Vector3 p0, Vector3 p1, int damage, Game game)
        {
            if (Tunnel.SegmentDistance(p0, p1, transform.position) > Reach + 0.1f) return false;
            hp -= damage;
            if (hp > 0)
            {
                Effects.I.Sparks(Vector3.Lerp(p0, p1, 0.5f), new Color(0.8f, 0.76f, 1f), 3);
                AudioHub.I.Play(Sfx.Hit, 0.3f, 0.8f);
                return true;
            }
            Breakup.I.Wreck(model, transform.position, new Vector3(0f, 0f, -Speed * 0.35f), 0.9f, 1.2f, 0f, 10, 0f);
            Effects.I.Burst(transform.position, new Color(0.62f, 0.58f, 0.85f), 1.8f, 12, false);
            AudioHub.I.Play(Sfx.Boom, 0.45f, 1.05f);
            game.AddScore(200, transform.position);
            Remove();
            return true;
        }
    }
}
