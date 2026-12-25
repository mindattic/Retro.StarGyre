using System.Collections;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// The Spinner (RSG-T251): a hub in the middle of the course that unfolds four long arms, each with an emitter at its tip out where
    /// your shots go. Four hairs of light show the cross and which way it is turning; then they are beams, and it goes on turning at just
    /// that speed. Keep ahead of the one behind you, or roll through one. An emitter shot out is an arm with no beam, and with all four
    /// gone it blows up.
    /// </summary>
    public sealed class Spinner : AttackStyle
    {
        const int Arms = 4, Tough = 3;
        const float Depth = 15f, Speed = 0.5f, Burn = 4.5f;      // radians a second; seconds
        static readonly Color Hot = new Color(1f, 0.42f, 0.16f);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() => Foes.Add<Spinner>("Spinner", new Foe { Hp = 8, Points = 1000, Radius = 1.4f, HoldZ = Depth, Near = 12f, Big = true, Color = Hot });

        Transform cross;
        readonly Transform[] arms = new Transform[Arms], tips = new Transform[Arms];
        readonly LiveLine[] beams = new LiveLine[Arms];
        readonly RingBand[] ahead = new RingBand[Arms];
        readonly int[] left = { Tough, Tough, Tough, Tough };
        readonly float[] hurt = new float[Arms];
        float open, openTo, turned, way = 1f, heat;

        protected override void Build(Transform root)
        {
            FoeArt.Ship(root, "CraizanStar", 2, Livery.Red, 4.4f);
            for (int s = -1; s <= 1; s += 2) FoeArt.Jet(root, new Vector3(s * 0.5f, 0f, -2.1f), 0.4f, 1.2f, Hot);
            Transform c = FoeArt.Joint(root, "Cross", Vector3.zero);
            Mesh collar = Foundry.Lathe("spinner collar", 18, new Vector2(-0.55f, 0.95f), new Vector2(-0.55f, 1.3f), new Vector2(-0.3f, 1.45f), new Vector2(0.3f, 1.45f), new Vector2(0.55f, 1.3f), new Vector2(0.55f, 0.95f));
            MeshKit.Child(c, "Collar", collar, Skins.Of(Surface.Plate, new Color(0.26f, 0.24f, 0.25f), 1.4f), Vector3.zero, Vector3.zero);
            var keep = new Transform[Arms];
            for (int i = 0; i < Arms; i++)
            {
                Transform a = keep[i] = FoeArt.Joint(c, "Arm" + i, Spoke(i) * 1.2f);
                Kitbash.Of("Cylinderical_Joint").Fit(0.9f).Paint(Livery.Grey, FoeArt.Steel, 0f).Put(a);
                Kitbash.Of("Storage_Arm").Fit(3f).Pivot(0f, 0f, -1f).Paint(Livery.Red, Color.white, 0f).Put(a);
                Kitbash.Of("StriderOx_Arm").Deep(2.8f).Pivot(0f, 0f, -1f).Paint(Livery.Grey, FoeArt.Steel, 0f).Put(a, new Vector3(0f, 0f, 2.6f));
                Kitbash.Of("Cylinderical_CoreShort").Fit(1.5f).Paint(Livery.Red, Color.white, 0f).Put(a, new Vector3(0f, 0f, 5.6f));
                Transform tip = FoeArt.Lamp(a, "Tip" + i, new Vector3(0f, 0f, 5.6f), Hot, 1f);
                FoeArt.Weld(a, tip);
            }
            FoeArt.Weld(c, keep);
            FoeArt.Weld(root, c);
        }

        static Vector3 Spoke(int i) => new Vector3(Mathf.Cos(i * Mathf.PI * 0.5f), Mathf.Sin(i * Mathf.PI * 0.5f), 0f);

        protected override void Rig()
        {
            cross = Find("Cross");
            for (int i = 0; i < Arms; i++) { arms[i] = Find("Arm" + i); tips[i] = Find("Tip" + i); }
            S = 0.03f;                      // the middle, but still somewhere round it
            Heading = Vector3.back;
            Lean = 0f; Agility = 10f;
        }

        protected override IEnumerator Attack()
        {
            openTo = 1f;
            while (open < 1f) yield return null;
            way = -way;
            yield return Wait(1.8f / Haste);
            yield return Turn(1.2f);
            AudioHub.I.Play(Sfx.Warning, 0.4f, 0.7f);
            for (int i = 0; i < Arms; i++)
                if (beams[i] == null) { beams[i] = Line(Hot); beams[i].Width = 0.36f; ahead[i] = RingBand.Of(G, E); }
            yield return Over(1.4f / Haste, k => { heat = k; Lay(k, false); });
            AudioHub.I.Play(Sfx.PlayerDie, 0.2f, 0.8f);
            yield return Over(Burn, k => { heat = 1f; Lay(1f, true); });
            foreach (LiveLine l in beams) l.Off();
            foreach (RingBand m in ahead) m.Off();
            yield return Over(0.7f, k => heat = 1f - k);
        }

        void Lay(float k, bool live)
        {
            for (int i = 0; i < Arms; i++)
            {
                if (left[i] <= 0) { beams[i].Off(); ahead[i].Off(); continue; }
                float a = Tunnel.AngleOf(tips[i].position);
                beams[i].Lay(tips[i].position, Tunnel.Ring(a) + Vector3.back * 5f);
                if (live) beams[i].Fire(); else beams[i].Warn(k);
                // The stretch of ring it is about to cross, on the side it is going.
                ahead[i].Show(a, a + way * 0.42f, live ? 0.6f : 0.6f * k);
            }
        }

        // The tips are what can be shot: they stand on the cone of fire, and the hub in the middle doesn't.
        int Tip(float angle)
        {
            int best = -1;
            float least = 0.95f / Tunnel.ConeRadius(Depth);
            for (int i = 0; i < Arms; i++)
            {
                float d = Mathf.Abs(Tunnel.Delta(Tunnel.AngleOf(tips[i].position), angle));
                if (left[i] > 0 && d < least) { least = d; best = i; }
            }
            return best;
        }

        public override bool Covers(float angle, float prevZ, float z, out float at)
        {
            at = E.Pos.z - 0.6f;
            return open > 0.95f && E.State == Enemy.Phase.Hold && prevZ <= at && z >= at && Tip(angle) >= 0;
        }

        public override void Stopped(float angle)
        {
            int i = Tip(angle);
            if (i < 0) return;
            Vector3 at = tips[i].position;
            hurt[i] = 0.12f;
            AudioHub.I.Play(Sfx.Hit, 0.5f);
            Effects.I.Sparks(at, Hot, 5);
            if (--left[i] > 0) return;
            Vfx.I.Fireball(at, 1.1f, Hot);
            Effects.I.Debris(at, Hot, 4, 0.9f);
            AudioHub.I.Play(Sfx.Boom, 0.5f, 1.2f);
            G.AddScore(150, at);
            foreach (int l in left) if (l > 0) return;
            E.Hit(999, G);
        }

        protected override void Pose()
        {
            open = Mathf.MoveTowards(open, openTo, Dt / 1.2f);
            turned += way * Speed * Haste * open * Dt;
            // Its nose is towards you, so a turn round its own axis goes the other way round the ring.
            cross.localRotation = Quaternion.Euler(0f, 0f, -turned * Mathf.Rad2Deg);
            for (int i = 0; i < Arms; i++)
            {
                Vector3 d = Spoke(i);
                Quaternion shut = Quaternion.LookRotation(Vector3.back + d * 0.12f, d), wide = Quaternion.LookRotation(d, Vector3.forward);
                arms[i].localRotation = Quaternion.Slerp(shut, wide, Tunnel.EaseInOut(open)) * Quaternion.Euler(left[i] <= 0 ? 24f : 0f, 0f, 0f);
                hurt[i] = Mathf.Max(0f, hurt[i] - Dt);
                tips[i].localScale = Vector3.one * (left[i] <= 0 ? 0f : hurt[i] > 0f ? 1.7f : 0.35f + 0.25f * left[i] / Tough + heat * Random.Range(0.3f, 0.7f));
            }
        }

        protected override void Ended()
        {
            openTo = 0f;
            heat = 0f;
            System.Array.Clear(beams, 0, Arms);
            System.Array.Clear(ahead, 0, Arms);
        }
    }
}
