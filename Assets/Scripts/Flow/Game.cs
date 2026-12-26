using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace StarGyre
{
    /// <summary>
    /// The director (RSG-T22..T27): owns the play field, runs a level's steps in order, the bonus round between
    /// levels, deaths, lives and score, and the title / pause / game over / victory states the HUD draws.
    /// Every moving thing is ticked from here in a fixed order, so hit checks always see one consistent frame.
    /// </summary>
    public sealed partial class Game : MonoBehaviour
    {
        public enum Mode { Title, Playing, GameOver, Victory }

        public static Game I { get; private set; }

        public Mode State { get; private set; } = Mode.Title;
        public bool Paused { get; private set; }
        public PlayerShip Player { get; private set; }
        public Shots Shots { get; private set; }
        public Boss Boss { get; private set; }
        public int Score { get; private set; }
        public int HiScore { get; private set; }
        public int Lives { get; private set; }
        public int Credits { get; private set; }
        public int LevelIndex { get; private set; }
        public LevelDef Level { get; private set; }
        /// <summary>How far through the sector's steps you are, 0 to 1 (the radio's mid-sector lines, RSG-T105).</summary>
        public float Progress01 { get; private set; }
        public bool InBonus { get; private set; }
        public int BonusHits { get; private set; }
        public int BonusTotal { get; private set; }

        // Banner the HUD shows.
        public string BannerTitle { get; private set; } = "";
        public string BannerSub { get; private set; } = "";
        public float BannerLeft { get; private set; }
        public float BannerLength { get; private set; } = 1f;

        // Floating score pop-ups.
        public readonly List<(Vector3 pos, string text, float life)> Popups = new List<(Vector3, string, float)>();

        readonly List<Enemy> enemies = new List<Enemy>();
        readonly List<Hazard> hazards = new List<Hazard>();
        public IReadOnlyList<Enemy> EnemiesView => enemies;
        public IReadOnlyList<Hazard> HazardsView => hazards;
        Transform enemyRoot, hazardRoot, bossRoot;
        Backdrop backdrop;
        Coroutine campaign, gameOver;
        int nextExtraLife;
        bool skipRequested;
        float respawnAt = -1f;

        const int StartLives = 3;
        const int FirstExtraLife = 25000, ExtraLifeEvery = 50000;
        /// <summary>The score when this sector began, or -1 once its points are in the save (RSG-T109).</summary>
        int sectorScoreFrom = -1;

        void Awake()
        {
            I = this;
            enemyRoot = new GameObject("Enemies").transform; enemyRoot.SetParent(transform, false);
            hazardRoot = new GameObject("Hazards").transform; hazardRoot.SetParent(transform, false);
            bossRoot = new GameObject("Boss").transform; bossRoot.SetParent(transform, false);
            Shots = new GameObject("Shots").AddComponent<Shots>();
            Shots.transform.SetParent(transform, false);
            Player = PlayerShip.Create(transform);
            SalvageDrift.Create(transform);      // RSG-T193
            Rendezvous.Create(transform);
            HiScore = Save.HiScore;
        }

        void Start()
        {
            backdrop = FindAnyObjectByType<Backdrop>();
            ToTitle();
        }

        // ---------------------------------------------------------------- states

        public void ToTitle()
        {
            RecordSector(false);
            StopCampaign();
            ClearField();
            SaveHi();                       // a run quit from pause keeps the hi score the title shows
            Paused = false;
            Time.timeScale = 1f;
            AudioHub.I.DuckMusic(false);    // pause ducked it
            State = Mode.Title;
            Player.Hide();
            Progress01 = 0f;
            Resources.UnloadUnusedAssets();     // can't be cut up, so never in flight (RSG-T295)
            // The start menu flies down the stage you have got to (RSG-T182).
            LevelDef at = Levels.Get(Save.Furthest);
            ApplyTheme(at != null ? at.Theme : Levels.TitleTheme);
            AudioHub.I.PlayMusic("title", Levels.TitleTheme.Music);
            GameInput.I.UiCapturesTouch = true;
        }

        public void StartCampaign(int level)
        {
            NewRun();
            campaign = StartCoroutine(Campaign(Mathf.Clamp(level, 0, Levels.Count - 1)));
        }

        /// <summary>One boss and nothing else, for checking it (-bossOf, RSG-T111). Kept out of the save.</summary>
        public void StartBossFight(LevelDef arena, int sector, Func<Boss> make)
        {
            NewRun(true);
            campaign = StartCoroutine(BossFight(arena, sector, make));
        }

        IEnumerator BossFight(LevelDef arena, int sector, Func<Boss> make)
        {
            LevelIndex = sector;
            Level = arena;
            ApplyTheme(arena.Theme);
            yield return Wait(0.5f);    // time for the self-test to hand over the gun it was asked for
            yield return RunBoss(make);
            yield return Wait(2f);
            Debug.Log("[StarGyre] boss fight over");
            campaign = null;
            ToTitle();
        }

        /// <summary>A stage's place with nothing in it, for looking at it (-placeView, RSG-T223). Kept out of the save.</summary>
        public void StartPlace(LevelDef place, int sector)
        {
            NewRun(true);
            LevelIndex = sector;
            Level = place;
            Progress01 = 0f;
            ApplyTheme(place.Theme);
        }

        bool bossOnly;

        void NewRun(bool only = false)
        {
            bossOnly = only;
            meeting = false;
            StopCampaign();
            ClearField();
            Score = 0;
            sectorScoreFrom = -1;
            Lives = StartLives + Loadout.SpareShips;
            Credits = 0;
            nextExtraLife = FirstExtraLife;
            Paused = false;
            Time.timeScale = 1f;
            State = Mode.Playing;
            GameInput.I.UiCapturesTouch = false;
            Player.Controllable = true;
            Player.Spawn(true);
            AudioHub.I.Play(Sfx.Select, 0.6f);
        }

        public void SetPaused(bool p)
        {
            if (State != Mode.Playing) return;
            Paused = p;
            AudioHub.I.Play(p ? Sfx.Pause : Sfx.Select, 0.5f);
            Time.timeScale = p ? 0f : 1f;
            GameInput.I.UiCapturesTouch = p;
            AudioHub.I.DuckMusic(p);
        }

        void StopCampaign()
        {
            if (campaign != null) StopCoroutine(campaign);
            campaign = null;
            // A pending game over belongs to the run being stopped; left running it would end the next one.
            if (gameOver != null) StopCoroutine(gameOver);
            gameOver = null;
        }

        void ClearField()
        {
            foreach (Enemy e in enemies) if (e != null) e.Despawn();
            enemies.Clear();
            foreach (Hazard h in hazards) if (h != null) h.Remove();
            hazards.Clear();
            if (Boss != null) { Boss.Cleanup(); Boss = null; }
            Shots.ClearAll();
            Effects.I.Clear();
            SalvageDrift.I.Clear();
            Route.Withdraw();
            Rendezvous.I.Clear();
            Popups.Clear();
            BannerLeft = 0f;
            if (Radio.I != null) Radio.I.Clear();
            InBonus = false;
            respawnAt = -1f;
        }

        /// <summary>Change the look mid-level (the expulsion's flight from gut to sea, RSG-T60).</summary>
        public void SwitchTheme(Theme t) => ApplyTheme(t);

        void ApplyTheme(Theme t)
        {
            Juice.I.SetTheme(t);
            Entries.SetPlace(t);
            if (backdrop != null) backdrop.SetTheme(t);
            if (Boss == null && t != Levels.TitleTheme) AudioHub.I.PlayMusic(Songbook.ForStage(t.Stage > 0 ? t.Stage : LevelIndex + 1), t.Music, 2.5f);
        }

        IEnumerator Campaign(int start)
        {
            int next;
            bool first = true, flows = false;
            if (Voyage) Route.Assume(start);
            for (int i = Levels.Next(start); i >= 0; i = next)   // stages not built yet are flown past (RSG-T120)
            {
                next = Route.After(i);
                LevelDef stage = Levels.Get(i);
                crossed = false;
                if (flows) ApplyTheme(stage.Theme);
                else yield return Cross(stage, i, first);
                first = false;
                LevelIndex = i;
                sectorScoreFrom = SelfTest.Active ? -1 : Score;   // the autopilot's points are not yours
                Level = stage;
                Progress01 = 0f;
                flows = Level.FlowsOn && next == i + 1;
                if (flows) StartCoroutine(Ahead(i, next));
                int step = 0;
                foreach (Step s in Level.Steps)
                {
                    Progress01 = step++ / (float)Level.Steps.Count;
                    skipRequested = false;
                    if (crossed && step == 1 && s is BannerStep) continue;      // its name has been shown
                    if (SelfTest.WallsOnly) { if (!s.HasWalls) continue; UnityEngine.Random.InitState(184 + step); }
                    yield return s.Run(this);
                }
                RecordSector(true);
                // A sector that runs straight into the next (swallowed, then thrown out: RSG-T58..T60) skips the
                // clear banner and the bonus run, so the story doesn't stop.
                if (flows) continue;
                yield return Wait(1.2f);
                ShowBanner("STAGE CLEAR", Level.Name, 2.6f);
                AudioHub.I.Play(Sfx.ExtraLife, 0.6f);
                yield return Wait(3f);
                if (next >= 0) yield return BonusRound();
                Save.Settle();
                if (next < 0 || !Voyage) continue;
                yield return Split(i);          // the way may divide here (RSG-T193)
                next = Route.After(i);
                meeting = Route.Meets(i, next);
            }
            State = Mode.Victory;
            SaveHi();
            AudioHub.I.Play(Sfx.Victory, 0.7f);
            AudioHub.I.PlayMusic("victory", -1);
            Player.Controllable = false;
            GameInput.I.UiCapturesTouch = true;
            campaign = null;
        }

        // ---------------------------------------------------------------- from one world into the next (RSG-T295)

        bool crossed;

        /// <summary>Fly over into a stage's world; the first of a run only arrives. Comes back when that world stands round the ship.</summary>
        IEnumerator Cross(LevelDef to, int index, bool arrival)
        {
            Railscape rail = Railscape.I;
            // The title may be flying down this very place already.
            if (SelfTest.Straight || rail == null || (arrival && rail.CurrentTheme.Stage == index + 1 && rail.Built(to.Theme) != null))
            {
                if (arrival) { LevelIndex = index; Level = to; }
                ApplyTheme(to.Theme);
                yield break;
            }
            if (arrival) { LevelIndex = index; Level = to; Progress01 = 0f; }
            Crossing way = Crossing.I;
            way.Begin(to.Theme, index + 1, arrival);
            if (meeting && !arrival) yield return Meet(index);
            meeting = false;
            while (way.Busy && !way.Swapped) yield return null;
            ShowBanner("", (index + 1) + "   " + to.Name, 3.4f);
            while (!way.Arrived) yield return null;
            if (rail.CurrentTheme != to.Theme) ApplyTheme(to.Theme);       // it was broken off
            crossed = true;
        }

        /// <summary>A stage that runs straight into the next has no crossing: the next place is built while this one is flown.</summary>
        IEnumerator Ahead(int index, int next)
        {
            while (Crossing.I.Busy) yield return null;
            LevelDef to = Levels.Get(next);
            if (State == Mode.Playing && LevelIndex == index && Railscape.I.Built(to.Theme) == null) Crossing.I.Prepare(to.Theme, next + 1, false);
        }

        internal void TakeTheme(Theme t) => ApplyTheme(t);

        /// <summary>Only the crossings between these stages, one after another, for looking at them (-crossing).</summary>
        internal void StartCrossings(List<int> stages)
        {
            NewRun(true);
            campaign = StartCoroutine(Crossings(stages));
        }

        IEnumerator Crossings(List<int> stages)
        {
            LevelIndex = stages[0] - 1;
            Level = Levels.Get(LevelIndex);
            Progress01 = 1f;                // as its boss leaves it
            ApplyTheme(Level.Theme);
            yield return Wait(3f);
            for (int i = 1; i < stages.Count; i++)
            {
                LevelDef to = Levels.Get(stages[i] - 1);
                Debug.Log($"[StarGyre] crossing from stage {stages[i - 1]} to {stages[i]}");
                yield return Cross(to, stages[i] - 1, false);
                LevelIndex = stages[i] - 1;
                Level = to;
                Progress01 = 0f;
                yield return Wait(6f);
            }
            campaign = null;
            ToTitle();
        }

        IEnumerator BonusRound()
        {
            InBonus = true;
            BonusHits = 0;
            BonusTotal = 0;
            AudioHub.I.PlayMusic("bonus", Levels.BonusTheme.Music);     // flown in the world just won: the crossing out of it comes after (RSG-T295)
            Shots.ClearEnemyShots();
            ShowBanner("BONUS RUN", "Shoot the gold - nothing here can hurt you", 2.4f);
            yield return Wait(2f);
            for (int g = 0; g < 4; g++)
            {
                float a = UnityEngine.Random.value * Tunnel.TwoPi;
                float dir = g % 2 == 0 ? 1f : -1f;
                var run = new WaveRun(new WaveSpec { Bonus = true });
                EntryFrom way = Entries.Pick(EntryFrom.Auto, 0, g);
                a = Entries.Angle(way, a, g);
                for (int i = 0; i < 6; i++)
                {
                    Enemy e = Enemy.Create(EnemyKind.Gold, enemyRoot);
                    e.Enter(run, way, a + i * 0.09f * dir, 1.3f * dir, 3.4f, 3.5f);
                    enemies.Add(e);
                    BonusTotal++;
                    yield return Wait(0.11f);
                }
                yield return Wait(2.2f);
            }
            while (CountAlive(EnemyKind.Gold) > 0) yield return null;
            yield return Wait(0.6f);
            bool perfect = BonusHits == BonusTotal;
            int bonus = BonusHits * 300 + (perfect ? 10000 : 0);
            AddScore(bonus, null);
            ShowBanner(perfect ? "PERFECT" : "BONUS", BonusHits + " / " + BonusTotal + "   +" + bonus.ToString("N0", System.Globalization.CultureInfo.InvariantCulture), 2.6f);
            if (perfect) AudioHub.I.Play(Sfx.ExtraLife, 0.7f);
            yield return Wait(3f);
            InBonus = false;
        }

        // ---------------------------------------------------------------- steps call these

        public IEnumerator Wait(float seconds)
        {
            float t = 0f;
            while (t < seconds) { t += Time.deltaTime; yield return null; }
        }

        public bool ConsumeSkip()
        {
            if (!skipRequested) return false;
            skipRequested = false;
            Radio.I.Clear();        // what was being said was about the part skipped (RSG-T105)
            return true;
        }

        public void ShowBanner(string title, string sub, float seconds)
        {
            BannerTitle = title;
            BannerSub = sub;
            BannerLeft = BannerLength = seconds;
        }

        public IEnumerator RunWave(WaveSpec spec)
        {
            var run = new WaveRun(spec);
            int n = spec.Pattern.Length;
            float baseAngle = UnityEngine.Random.value * Tunnel.TwoPi;
            int streams = Mathf.Max(1, spec.Streams), wave = Entries.NextWave();
            for (int i = 0; i < n; i++)
            {
                int stream = i % streams;
                EntryFrom way = Entries.Pick(spec.From, stream, wave);
                float entry = Entries.Angle(way, baseAngle + stream * Tunnel.TwoPi / streams, stream);
                float sign = stream % 2 == 0 ? 1f : -1f;
                Enemy e = Enemy.Create(WaveSpec.KindOf(spec.Pattern[i]), enemyRoot);
                bool inner = spec.TwoRings && i % 2 == 1;
                e.SlotAngle = baseAngle + i * Tunnel.TwoPi / n;
                e.SlotZ = inner ? spec.HoldZ + 5f : spec.HoldZ;
                e.SlotScale = inner ? 0.92f : 1f;      // at 0.82 a small one deep in the inner ring was out of reach of every shot (RSG-T312)
                e.Enter(run, way, entry, spec.SpinTurns * sign, spec.EnterTime + 0.35f * (stream % 3), spec.SwoopZ + 2.2f * (stream % 3));
                enemies.Add(e);
                run.Members.Add(e);
                if (stream == streams - 1) yield return Wait(spec.SpawnGap);
            }
            foreach (Enemy e in Foes.Muster(run, enemyRoot)) { enemies.Add(e); run.Members.Add(e); }

            float t = 0f, dive = spec.DiveEvery;
            while (run.Alive > 0 && t < spec.TimeLimit)
            {
                if (ConsumeSkip()) break;
                float dt = Time.deltaTime;
                t += dt;
                run.FormationRot += spec.FormationSpin * dt;
                run.Breath = Mathf.Sin(t * 1.3f);
                run.Drill.Step(run, dt, this);
                dive -= dt * run.Drill.Urge;
                if (dive <= 0f && Player.Alive && !RingClaim.Held)
                {
                    dive = spec.DiveEvery * UnityEngine.Random.Range(0.7f, 1.3f);
                    run.Drill.Dive(run, this);
                }
                yield return null;
            }
            foreach (Enemy e in run.Members) if (e != null && !e.Dead) e.Leave();
            float wait = 0f;
            while (run.Alive > 0 && wait < 2.5f) { wait += Time.deltaTime; yield return null; }
        }

        public IEnumerator RunBoss(Func<Boss> make)
        {
            Shots.ClearEnemyShots();
            skipRequested = false;   // a skip asked for on the way here was for that step, not the boss (RSG-T98)
            Boss = make();
            Boss.transform.SetParent(bossRoot, false);
            Boss.Init(this);
            ShowBanner("WARNING", Boss.Title, 2.6f);
            Juice.I.Flash(Look.Danger, 0.2f);
            AudioHub.I.PlayMusic(Songbook.ForBoss(LevelIndex + 1), Juice.I.Theme != null ? Juice.I.Theme.Music : -1, 0.9f);
            bool beaten = false;
            while (Boss.State != Boss.St.Done)
            {
                if (ConsumeSkip()) break;
                if (!beaten && Boss.State == Boss.St.Dying) { beaten = true; AudioHub.I.Quiet(3f); SalvageDrift.I.From(Boss); }
                // Beaten: the doors, bolts and wind it threw go with it, so none lands on you in the win (RSG-T91).
                if (Boss.State == Boss.St.Dying && hazards.Count > 0)
                {
                    foreach (Hazard h in hazards) if (h != null && !h.Dead) h.Remove();
                    hazards.Clear();
                }
                yield return null;
            }
            Boss.Cleanup();
            Boss = null;
            Shots.ClearEnemyShots();
        }

        public void SpawnSatellite(EnemyKind kind, float angle, float z)
        {
            Enemy e = Enemy.Create(kind, enemyRoot);
            e.Hover(angle, z, 7f);
            enemies.Add(e);
        }

        public int SatellitesAlive => CountAlive(EnemyKind.Satellite) + CountAlive(EnemyKind.SatelliteCore);

        int CountAlive(EnemyKind k)
        {
            int n = 0;
            foreach (Enemy e in enemies) if (e != null && !e.Dead && e.Kind == k) n++;
            return n;
        }

        public void SpawnBat(Vector3 at, float angle) => SpawnDiver(EnemyKind.Bat, at, angle);

        /// <summary>An enemy already diving, thrown out by a boss.</summary>
        public void SpawnDiver(EnemyKind kind, Vector3 at, float angle)
        {
            Enemy e = Enemy.Create(kind, enemyRoot);
            e.DiveFrom(at, angle);
            enemies.Add(e);
        }

        public void SpawnAsteroid(float angle, bool big, float speed) => hazards.Add(Asteroid.Create(hazardRoot, angle, big, speed));
        /// <summary>Any hazard made by its own Create(parent, ...): themed hazards (RSG-T59) add themselves here.</summary>
        public Transform HazardRoot => hazardRoot;
        public void AddHazard(Hazard h) => hazards.Add(h);

        /// <summary>A crystal asteroid (RSG-T56); z defaults to the far spawn point.</summary>
        public void SpawnCrystal(float angle, float z, int tier, float speed, float spreadVel, Color color, bool wide = false)
            => hazards.Add(Crystal.Create(hazardRoot, angle, z, tier, speed, spreadVel, color, wide));

        public void SpawnWall(float centre, float halfStart, float halfEnd, float speed, float rot, Color color)
            => hazards.Add(ArcWall.Create(hazardRoot, centre, halfStart, halfEnd, speed, rot, color));

        public int WallsAlive
        {
            get
            {
                int n = 0;
                foreach (Hazard h in hazards) if (h != null && !h.Dead && h is ArcWall) n++;
                return n;
            }
        }

        // ---------------------------------------------------------------- scoring and damage

        public void AddScore(int points, Vector3? at)
        {
            if (State != Mode.Playing) return;
            Score += points;
            if (at.HasValue) Popups.Add((at.Value, points.ToString(), 0.8f));
            while (Score >= nextExtraLife)
            {
                Lives++;
                nextExtraLife += ExtraLifeEvery;
                AudioHub.I.Play(Sfx.ExtraLife, 0.8f);
                ShowBanner("", "EXTRA SHIP", 1.6f);
            }
            if (Score > HiScore && !SelfTest.Tour && !bossOnly) HiScore = Score;   // the tour's scores stay out of the table
        }

        public void OnEnemyKilled(Enemy e)
        {
            if (e.Kind == EnemyKind.SatelliteCore)
            {
                Player.PowerUp();
                AudioHub.I.Play(Sfx.PowerUp, 0.8f);
                ShowBanner("", Player.WeaponName, 1.4f);   // the same ladder as the capsules (RSG-T68)
                Juice.I.Flash(Look.Gold, 0.25f);
                foreach (Enemy s in enemies) if (s != null && !s.Dead && s.Kind == EnemyKind.Satellite) s.Leave();
            }
            if (e.Kind == EnemyKind.Gold) BonusHits++;
            SalvageDrift.I.From(e);
        }

        /// <summary>One more ship, won by flying through a ring (RSG-T97).</summary>
        public void AwardShip(string banner)
        {
            if (State != Mode.Playing) return;
            Lives++;
            AudioHub.I.Play(Sfx.ExtraLife, 0.9f);
            ShowBanner("", banner, 2.2f);
        }

        /// <summary>A quarter in the slot (RSG-T82): one more ship, with the arcade's chime and a CREDIT banner.</summary>
        public void InsertCoin()
        {
            if (State != Mode.Playing) return;
            Lives++;
            Credits++;
            AudioHub.I.Play(Sfx.Coin, 0.9f);
            ShowBanner("", "CREDIT " + Credits + "  -  EXTRA SHIP", 1.6f);
        }

        /// <summary>A shot, beam or blast reached the ship. A roll dodges these.</summary>
        public void PlayerHit()
        {
            if (!Player.Alive || Player.Invulnerable || InBonus || SelfTest.Spared("shot")) return;
            if (SelfTest.Active) Debug.Log($"[StarGyre] shot down at {Player.Angle:0.00}, {(Boss != null ? Boss.Title : "no boss")}");
            LoseShip();
        }

        /// <summary>
        /// The ship met something that flies: an enemy, a missile, a mine. In a roll it is the other that breaks, and true comes back;
        /// at any other time it is the ship.
        /// </summary>
        public bool PlayerMeets(Vector3 at)
        {
            if (!Player.Ramming) { PlayerCrash(); return false; }
            Vfx.I.Wake(at, new Color(0.3f, 0.7f, 1f), 3.2f);
            Effects.I.Sparks(at, new Color(0.6f, 0.9f, 1f), 16);
            AudioHub.I.Play(Sfx.BigBoom, 0.45f, 1.7f);
            Juice.I.HitStop(0.035f);
            Juice.I.Shake(0.16f);
            return true;
        }

        /// <summary>The ship ran into something solid (RSG-T88). Any touch is the end of it: a roll is no protection, only the moment after a respawn is (RSG-T212).</summary>
        public void PlayerCrash()
        {
            if (!Player.Alive || Player.Shielded || !Player.Controllable || InBonus || SelfTest.Spared("crash")) return;
            Effects.I.Sparks(Player.Position, new Color(1f, 0.8f, 0.4f), 14);
            if (SelfTest.Active) Debug.Log($"[StarGyre] crashed at {Player.Angle:0.00} rolling {Player.Rolling}\n{new System.Diagnostics.StackTrace(1, false)}");
            LoseShip();
        }

        void LoseShip()
        {
            Player.Kill();
            Lives--;
            Shots.ClearEnemyShots();
            if (Lives <= 0) { if (gameOver == null) gameOver = StartCoroutine(GameOverSoon()); }
            else respawnAt = Time.time + 1.6f;
        }

        IEnumerator GameOverSoon()
        {
            yield return Wait(1.6f);
            gameOver = null;
            if (State != Mode.Playing) yield break;            // the campaign was won meanwhile
            if (Lives > 0) { respawnAt = Time.time; yield break; }   // a shot still in flight earned an extra ship
            StopCampaign();
            State = Mode.GameOver;
            RecordSector(false);
            SaveHi();
            AudioHub.I.Play(Sfx.GameOver, 0.6f);
            AudioHub.I.PlayMusic("gameover", -1);
            GameInput.I.UiCapturesTouch = true;
        }

        void OnApplicationPause(bool paused) { if (paused) SaveHi(); }
        void OnApplicationQuit() { RecordSector(false); SaveHi(); }

        void SaveHi() { Save.KeepHi(HiScore); Save.Settle(); }

        /// <summary>Put this sector's points in the save, once: on clearing it, or on the run ending in it (RSG-T109).</summary>
        void RecordSector(bool cleared)
        {
            if (sectorScoreFrom < 0) return;
            Save.Record(LevelIndex, Score - sectorScoreFrom, cleared);
            sectorScoreFrom = -1;
        }

        /// <summary>Shots call this each frame with the swept segment; true when something stopped the shot.</summary>
        public bool ResolvePlayerShot(float angle, float prevZ, float z, Vector3 a, Vector3 b, int damage)
        {
            Enemy hit = null, shield = null;
            float best = float.MaxValue;
            foreach (Enemy e in enemies)
            {
                if (e == null || e.Dead) continue;
                if (e.Style != null && e.Style.Covers(angle, prevZ, z, out float at) && at < best) { best = at; shield = e; hit = null; }
                float d = Tunnel.SegmentDistance(a, b, e.Pos);
                if (d < e.Radius + 0.18f && e.Pos.z < best) { best = e.Pos.z; hit = e; shield = null; }
            }
            if (shield != null) { shield.Style.Stopped(angle); return true; }
            if (hit != null) { hit.Hit(damage, this); return true; }

            foreach (Hazard h in hazards)
            {
                if (h == null || h.Dead) continue;
                if (h.ShotHits(angle, prevZ, z, a, b, damage, this)) return true;
            }

            return Boss != null && Boss.SweepShot(angle, prevZ, z, damage);
        }

        // ---------------------------------------------------------------- frame

        void Update()
        {
            GameInput input = GameInput.I;
            if (input.TunerTogglePressed) TunerOverlay.Toggle();

            if (BannerLeft > 0f && BannerLength < 900f) BannerLeft -= Time.deltaTime;
            for (int i = Popups.Count - 1; i >= 0; i--)
            {
                var p = Popups[i];
                p.life -= Time.unscaledDeltaTime;
                if (p.life <= 0f) Popups.RemoveAt(i); else Popups[i] = p;
            }

            switch (State)
            {
                case Mode.Title: break;      // the menus take it from here (RSG-T182)
                case Mode.GameOver:
                case Mode.Victory:
                    TickField(Time.deltaTime);
                    break;
                case Mode.Playing:
                    if (input.PausePressed && !TunerOverlay.Visible && !Menu.TakesBack && !Docked) { SetPaused(!Paused); break; }
                    if (Paused) break;
                    if (input.DevSkipPressed) skipRequested = true;
                    if (input.CoinPressed) InsertCoin();
                    TickField(Time.deltaTime);
                    if (respawnAt > 0f && Time.time >= respawnAt)
                    {
                        respawnAt = -1f;
                        Player.Spawn(false, ClearAngle());
                    }
                    break;
            }
        }

        /// <summary>Where a new ship comes in: the bottom of the ring, or the nearest place with nothing solid coming (RSG-T88).</summary>
        float ClearAngle()
        {
            const float bottom = -Mathf.PI * 0.5f;
            for (int i = 0; i <= 24; i++)
            {
                float a = Tunnel.Wrap(bottom + (i % 2 == 0 ? 1f : -1f) * ((i + 1) / 2) * Mathf.PI / 12f);
                bool clear = true;
                foreach (Hazard h in hazards)
                    if (h != null && !h.Dead && (h.Threatens(a, 3f) || h.Threatens(a - 0.12f, 3f) || h.Threatens(a + 0.12f, 3f))) { clear = false; break; }
                if (clear) return a;
            }
            return bottom;
        }

        void TickField(float dt)
        {
            Player.Tick(dt, this);
            Shots.Tick(dt, this);
            while (Foes.Launched.Count > 0) enemies.Add(Foes.Launched.Dequeue());
            for (int i = enemies.Count - 1; i >= 0; i--)
            {
                Enemy e = enemies[i];
                if (e == null || e.Dead) { enemies.RemoveAt(i); continue; }
                e.Tick(dt, this);
            }
            for (int i = hazards.Count - 1; i >= 0; i--)
            {
                Hazard h = hazards[i];
                if (h == null || h.Dead) { hazards.RemoveAt(i); continue; }
                h.Tick(dt, this);
            }
            if (Boss != null) Boss.Tick(dt);
            SalvageDrift.I.Tick(dt, Player);
            if (!InBonus && Player.Alive && !Player.Shielded && Player.Controllable && Solid.Touches(Player.Fighter, dt)) PlayerCrash();
            if (backdrop != null) backdrop.SpeedBoost = Mathf.Lerp(backdrop.SpeedBoost, Player.Rolling ? 2.2f : 1f, 1f - Mathf.Exp(-dt * 6f));
        }
    }
}
