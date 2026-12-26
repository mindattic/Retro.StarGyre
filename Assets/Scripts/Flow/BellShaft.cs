using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Stage 56, THE BELL SHAFT (RSG-T135): down between the towers where the Called hang their bells, each the size of a ship, on beams that
    /// swing them right through the lane. You see which side a bell is on and where it is going, and take the other. Once, all of them come to the end of
    /// their swing together and are still.
    /// </summary>
    static class BellShaft
    {
        public static LevelDef Level()
        {
            LevelDef l = StageKit.Open(56);
            // A letter to a bell, by where it is as you pass: L and R out to the left or right, l and r still on the way in, T at the top of its swing.
            HazardStep Bells(float delay, float every, string rows, int held = -1) => new HazardStep().Add(delay, g => SwingingBells.Create(g, every, rows, held));

            l.Add(new WaveStep(new WaveSpec { Pattern = "BDDBDDBDD", Streams = 3, SpinTurns = 1.5f, EnterTime = 2.6f, DiveEvery = 2.1f, FireEvery = 2.6f, ShotSpeed = 17f, TimeLimit = 15f }));
            l.Add(new BannerStep("", "Bells on the beams - pass at the top of the swing", 2.3f));
            l.Add(Bells(0.1f, 1.9f, "TLTR"));
            l.Add(new WaveStep(new WaveSpec { Pattern = "GDDGDDGDDGDD", Also = "BomberWing Tether", Streams = 3, SpinTurns = -1.6f, EnterTime = 2.5f, FormationSpin = 0.34f, DiveEvery = 1.9f, FireEvery = 2.4f, ShotSpeed = 17.5f, TimeLimit = 16f }));
            l.Add(new BannerStep("", "Closer together, and each to its own time", 2f));
            l.Add(new TogetherStep(
                Bells(0.4f, 1.55f, "LRTrTLlR"),
                new WaveStep(new WaveSpec { Pattern = "WWDWWDWW", Streams = 2, SpinTurns = 1.4f, EnterTime = 2.7f, FormationSpin = 0.3f, DiveEvery = 2.6f, FireEvery = 2.8f, ShotSpeed = 17f, TimeLimit = 15f })));
            // The moment: every bell at the end of its swing at once, and nothing moves.
            l.Add(Bells(0.1f, 0.8f, "LRLRLTTTTRLR", 5));
            l.Add(new BannerStep("", "It won't stand much longer - watch the posts", 1.6f));
            l.Add(new GiveWayStep("BLB", 2.6f));      // RSG-T301
            StageKit.Breather(l, "Clear air under the bells - free points", 1.7f);
            l.Add(new BannerStep("", "They're ringing all of them", 1.8f));
            l.Add(Bells(0.1f, 1.25f, "LTRlRTLrLR"));
            l.Add(new WaveStep(new WaveSpec { Pattern = "BDGDBDGDBDGDBDGD", Also = "WallCrawler ShieldBearer", Streams = 4, SpinTurns = 1.8f, TwoRings = true, EnterTime = 2.5f, FormationSpin = 0.42f, DiveEvery = 1.7f, FireEvery = 2f, ShotSpeed = 18f, TimeLimit = 20f }));
            StageKit.BossFight(l, 56, "There's fire on the end of a cable, coming down the shaft");
            return l;
        }
    }

    /// <summary>
    /// Bronze bells the size of ships, each on a long iron beam from a gantry built into the towers, swinging across the lane. All keep one
    /// clock; held is the first of the rows you pass while that clock stands still, every bell in sight at the end of its swing.
    /// </summary>
    public sealed class SwingingBells : Works9
    {
        sealed class Bell { public float Phase; public Transform Beam, Clapper; public int Rang; public Skeleton.Spring Slack; }

        // The bearing over the middle of the lane, the beam down to a bell's shoulder, and the bell: how tall, and how far out at the lip.
        const float Up = 25f, Shoulder = 23.5f, Tall = 10.5f, Lip = 5.1f, Reach = Shoulder + Tall;
        const float Wide = 0.78f, Swing = Tunnel.TwoPi / 3.5f, Hush = 2.4f;
        static readonly float[] Side = { 0f, 1.3f, 2.5f, 2.9f, 3.05f, 3.3f, 3.8f, 4.5f, Lip };      // the bell's outline from crown to lip, evenly spaced
        float hold = -1f;                // when the held second begins
        bool hushed;
        protected override float Deep => Lip;
        protected override float Early => 0.95f;

        public static SwingingBells Create(Game g, float every, string rows, int held)
        {
            var b = Begin<SwingingBells>(g, "Swinging Bells");
            // It begins as the row before the first held one is well past, and is over before the next moving one arrives.
            float reach = (First + 6f) / Mathf.Max(1f, Brine.Rail);
            if (held >= 0) b.hold = reach + (held - 0.55f) * every;
            b.Lay(every, rows.Length, i =>
            {
                char c = rows[i];
                float p = c == 'L' ? Mathf.PI - 1.2f : c == 'R' ? -1.2f : c == 'l' ? Mathf.PI + 0.95f : c == 'r' ? 0.95f : i % 2 * Mathf.PI;
                // Near the hush each is given whatever time brings it to the end of its swing exactly then.
                if (held >= 0) p = Swing * (b.Beat(reach + i * every) - b.hold) + (c == 'L' || c == 'l' || c == 'T' && i % 2 == 1 ? Mathf.PI : 0f);
                return new Bell { Phase = p };
            });
            Destroy(b.Part("bell", b.transform).gameObject);
            Destroy(b.Part("gantry", b.transform).gameObject);
            return b;
        }

        /// <summary>The bells' own time: it runs with the clock but for the hush.</summary>
        float Beat(float clock) => hold < 0f ? clock : clock - Mathf.Clamp(clock - hold, 0f, Hush);

        /// <summary>How far over a bell is so many seconds before you are level with it, in radians; to the right is more.</summary>
        float Over(Bell b, float t, float later)
        {
            float now = Clock + later, level = Clock + t;
            return Wide * Mathf.Cos(Swing * (Beat(now) - Beat(level)) + b.Phase);
        }

        Transform Part(string key, Transform on) => Copy(key, on, t =>
        {
            Material bronze = Skins.Of(Surface.Plate, new Color(0.4f, 0.24f, 0.1f), 5f, 0.1f), worn = Skins.Of(Surface.Plate, new Color(0.56f, 0.38f, 0.17f), 4f, 0.12f), iron = Skins.Of(Surface.Plate, new Color(0.15f, 0.13f, 0.13f), 2.4f, 0.05f), stone = Skins.Of(Surface.Rock, new Color(0.34f, 0.26f, 0.24f), 5f, 0.05f);
            if (key == "gantry")
            {
                // Two trusses across, socketed in the towers either side, with the bearing between them.
                for (int s = -1; s <= 1; s += 2)
                {
                    MeshKit.Child(t, "Truss", Lastlight.Lattice(76f, 2.2f, 0.42f, 24), iron, new Vector3(-38f, Up + 0.4f, s * 2.6f), Vector3.zero);
                    MeshKit.Child(t, "Cheek", Foundry.Hull("bell cheek", new Foundry.Rib(-0.35f, 3.6f, 3.4f, 0.9f), new Foundry.Rib(0.35f, 3.6f, 3.4f, 0.9f)), iron, new Vector3(0f, Up, s * 1.7f), Vector3.zero);
                    MeshKit.Child(t, "Corbel", Foundry.Hull("bell corbel", new Foundry.Rib(0f, 5f, 4f, 0.8f), new Foundry.Rib(7f, 7f, 8f, 1f, -1.4f), new Foundry.Rib(16f, 8f, 14f, 1f, -3f)), stone, new Vector3(s * 27f, Up - 1f, 0f), new Vector3(0f, s * 90f, 0f));
                    for (int k = 0; k < 3; k++) MeshKit.Child(t, "Tie", Foundry.Rod("bell tie" + s + k, 6, 0.2f, 0.2f, new Vector3(s * (4f + 6f * k), Up + 1f, 0f), new Vector3(s * (9f + 7f * k), Up + 15f, 0f)), iron, Vector3.zero, Vector3.zero);
                }
                return;
            }
            // The beam from the bearing to the crown, then the bell; hung down -y from the bearing.
            var down = new Vector3(90f, 0f, 0f);
            MeshKit.Child(t, "Bearing", Foundry.Lathe("bell bearing", 18, new Vector2(-1.5f, 0f), new Vector2(-1.5f, 1.3f), new Vector2(1.5f, 1.3f), new Vector2(1.5f, 0f)), worn, Vector3.zero, Vector3.zero);
            MeshKit.Child(t, "Beam", Lastlight.Lattice(Shoulder - 0.6f, 1.3f, 0.34f, 9), iron, Vector3.zero, new Vector3(0f, 0f, -90f));
            MeshKit.Child(t, "Yoke", Foundry.Hull("bell yoke", new Foundry.Rib(-2.9f, 1f, 0.8f, 0.2f), new Foundry.Rib(0f, 1.7f, 1.7f, 0.3f), new Foundry.Rib(2.9f, 1f, 0.8f, 0.2f)), iron, new Vector3(0f, -Shoulder + 0.2f, 0f), new Vector3(0f, 90f, 0f));
            for (int s = -1; s <= 1; s += 2) MeshKit.Child(t, "Strap", Foundry.Rod("bell strap" + s, 6, 0.26f, 0.22f, new Vector3(s * 2.5f, -Shoulder + 0.3f, 0f), new Vector3(s * 2.55f, -Shoulder - 1.2f, 0f), new Vector3(s * 2.2f, -Shoulder - 2.2f, 0f)), iron, Vector3.zero, Vector3.zero);
            var line = new Vector2[Side.Length * 2 - 1];
            for (int i = 0; i < Side.Length; i++) line[i] = new Vector2(i * Tall / (Side.Length - 1f), Side[i]);
            for (int i = 0; i < Side.Length - 1; i++) line[Side.Length + i] = new Vector2(Mathf.Max(0.7f, (Side.Length - 1 - i) * Tall / (Side.Length - 1f) - 0.35f), Mathf.Max(0f, Side[Side.Length - 1 - i] - 0.55f));
            MeshKit.Child(t, "Bell", Foundry.Lathe("ship bell", 34, line), bronze, new Vector3(0f, -Shoulder, 0f), down);
            // Its mouldings, and the worn band where it is struck.
            for (int k = 0; k < 5; k++)
            {
                float at = Tall * (k == 0 ? 0.25f : k == 1 ? 0.3f : k == 2 ? 0.68f : k == 3 ? 0.73f : 0.95f), r = Mathf.Lerp(Side[(int)(at / Tall * 8f)], Side[(int)(at / Tall * 8f) + 1], at / Tall * 8f % 1f), h = k == 4 ? 0.4f : 0.13f;
                MeshKit.Child(t, "Moulding", Foundry.Lathe("bell moulding" + k, 34, new Vector2(at - h, r - 0.1f), new Vector2(at - h, r + 0.12f), new Vector2(at + h, r + 0.2f), new Vector2(at + h, r - 0.1f)), worn, new Vector3(0f, -Shoulder, 0f), down);
            }
            // Raised plates round the waist, one for each crew that has rung it.
            for (int k = 0; k < 10; k++)
            {
                float a = (k + 0.5f) * Tunnel.TwoPi / 10f;
                MeshKit.Child(t, "Plate", MeshKit.Box(new Vector3(0.22f, 1.9f, 1.25f)), worn, new Vector3(Mathf.Cos(a) * 3.15f, -Shoulder - 4.4f, Mathf.Sin(a) * 3.15f), new Vector3(0f, -a * Mathf.Rad2Deg, 3f));
            }
        });

        protected override void Build(Row r)
        {
            var b = (Bell)r.Own;
            Part("gantry", r.T);
            b.Beam = Part("bell", r.T);
            b.Beam.localPosition = new Vector3(0f, Up, 0f);
            Material iron = Skins.Of(Surface.Plate, new Color(0.15f, 0.13f, 0.13f), 2.4f, 0.05f);
            b.Clapper = Smith.Node(b.Beam, "Clapper");
            b.Clapper.localPosition = new Vector3(0f, -Shoulder - 1.4f, 0f);
            MeshKit.Child(b.Clapper, "Tongue", Foundry.Lathe("bell clapper", 12, new Vector2(0f, 0.2f), new Vector2(5.4f, 0.32f), new Vector2(6f, 0.95f), new Vector2(6.8f, 1.05f), new Vector2(7.4f, 0.6f), new Vector2(7.9f, 0f)), iron, Vector3.zero, new Vector3(90f, 0f, 0f));
            // A warning lamp in the lip, on the side you see.
            Lastlight.Glow(b.Beam, new Vector3(0f, -Reach + 0.6f, -Lip - 0.3f), new Color(1f, 0.74f, 0.36f), 3.2f, 0.7f);
            Pose(r, First, First / Mathf.Max(1f, Brine.Rail), 0f);
        }

        protected override void Pose(Row r, float z, float t, float dt)
        {
            r.Rise = t;
            var b = (Bell)r.Own;
            float over = Over(b, t, 0f);
            b.Beam.localRotation = Quaternion.Euler(0f, 0f, over * Mathf.Rad2Deg);
            // The tongue lags the bell and fetches up against its side.
            b.Slack.Tick(Mathf.Clamp(-over * 30f, -17f, 17f), 0.9f, 0.35f, dt);
            b.Clapper.localRotation = Quaternion.Euler(0f, 0f, Mathf.Clamp(b.Slack.At, -20f, 20f));
            int rang = over > 0f ? 1 : -1;
            if (rang != b.Rang)
            {
                if (b.Rang != 0 && z < 80f) AudioHub.I.Play(Sfx.Boom, 0.5f * Mathf.Clamp01(1f - z / 90f), 0.42f + 0.07f * (r.N % 3));
                b.Rang = rang;
            }
        }

        public override void Tick(float dt, Game game)
        {
            base.Tick(dt, game);
            bool now = hold >= 0f && Clock > hold && Clock < hold + Hush && !Dead;
            if (now != hushed) { hushed = now; AudioHub.I.DuckMusic(now); }
        }

        void OnDisable() { if (hushed) { hushed = false; AudioHub.I.DuckMusic(false); } }

        protected override bool Hits(Row r, Vector2 p, float hull, float later)
        {
            hull = Clear(hull);
            float over = Over((Bell)r.Own, r.Rise, later);
            // Along the beam from the bearing, and out to the side of it.
            Vector2 q = Lastlight.Turned(p - new Vector2(0f, Up), -over);
            float along = -q.y, u = (along - Shoulder) / Tall * (Side.Length - 1f);
            if (along < 0f || along > Reach + hull) return false;
            int i = Mathf.Clamp((int)Mathf.Max(0f, u), 0, Side.Length - 2);
            float half = u <= 0f ? 0.8f : Mathf.Lerp(Side[i], Side[i + 1], Mathf.Clamp01(u - i));
            return Mathf.Abs(q.x) < half + hull;
        }

        /// <summary>Whichever side it isn't on; from the far side of the bell if it is still coming, where it has already been.</summary>
        protected override float Lane(Row r, float t, float from)
        {
            float over = Over((Bell)r.Own, r.Rise, t);
            if (Mathf.Abs(over) > 0.68f) return float.NaN;
            return over > 0f ? Mathf.PI : 0f;
        }
    }
}
