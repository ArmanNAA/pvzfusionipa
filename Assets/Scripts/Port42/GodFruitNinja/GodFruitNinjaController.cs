using System;
using System.Collections.Generic;
using GameLevel.RogueShooting;
using TMPro;
using UI;
using UnityEngine;
using PlantType = MixData.PlantType;

namespace GodFruitNinja
{
    public sealed class GodFruitNinjaController : MonoBehaviour, IDamageMaker
    {
        private sealed class RainDrop
        {
            public Transform Visual;
            public Vector2 Landing;
            public Vector2 Spread;
            public Zombie Target;
            public bool Tracking;
            public int Damage;
            public Vector2 Position;
        }

        private struct CutCandidate
        {
            public MelonFlight Fruit;
            public float Along;
        }

        private sealed class CutOrder : IComparer<CutCandidate>
        {
            public static readonly CutOrder Instance = new CutOrder();
            public int Compare(CutCandidate a, CutCandidate b) => a.Along.CompareTo(b.Along);
        }

        private sealed class DoomSequence
        {
            public Vector2 Position;
            public int Damage;
            public int Remaining;
            public int Row;
            public float NextTime;
            public bool FullScreen;
        }

        private sealed class GuardSlot
        {
            public Plant Plant;
            public int Column;
            public int Row;
            public float ReviveAt;
        }

        private const float RainFruitWidth = 0.95f;
        private const float RainBlastRadius = 2f;
        public const float TargetedLaunchChance = 0.85f;
        public const int GraveCount = 12;
        public const int FirstGraveColumn = 4;
        public const float BungeeExtraRatio = 0.3f;
        public const float NutReviveSeconds = 10f;
        public const float OrbitalCooldown = 50f;
        public const float OrbitalFallSeconds = 0.9f;
        public const int NutSliceHealing = 10;
        public const int OrbitalDamage = 1000000;
        private const int RainVisualLimit = 90;
        private const int UpgradeChoiceCount = 3;

        private readonly List<RainDrop> rain = new List<RainDrop>();
        private readonly Stack<RainDrop> freeRain = new Stack<RainDrop>();
        private readonly Stack<Transform> freeRainVisuals = new Stack<Transform>();
        private readonly HashSet<Zombie> hypnoSources = new HashSet<Zombie>();
        private int rainVisualCount;

        private Rect flightBounds;
        private readonly List<MelonFlight> fruits = new List<MelonFlight>();
        private readonly List<FruitBladeController> blades = new List<FruitBladeController>();
        private readonly Dictionary<MelonKind, Sprite> sprites = new Dictionary<MelonKind, Sprite>();
        private readonly Dictionary<MelonKind, Sprite[]> splatSprites = new Dictionary<MelonKind, Sprite[]>();
        private readonly List<CutCandidate> cutCandidates = new List<CutCandidate>();

        private float gameTime;
        private float launchTimer;
        private bool begun;
        private bool firstVolley;
        private bool choosing;
        private bool battleEnded;
        private int lastChoiceWave;
        private int syntheticGesture;
        private float appliedFireAmplification;
        private TravelData travelData;
        private readonly Queue<Vector2> fireReturns = new Queue<Vector2>();
        private readonly List<DoomSequence> doomSequences = new List<DoomSequence>();
        private bool selectingProgress;
        private bool transitioning;

        private readonly List<Grave> graves = new List<Grave>();
        private readonly List<BungiZombie> bungeeDeliveries = new List<BungiZombie>();
        private bool gravesCreated;
        private int lastExtraWave;

        private readonly List<GuardSlot> nutGuards = new List<GuardSlot>();
        private readonly List<FruitTacticalProjectile> tacticalProjectiles = new List<FruitTacticalProjectile>();
        private SpriteRenderer precisionBody;
        private float precisionTimer;
        private float precisionKick;
        private Transform orbitalShell;
        private LineRenderer orbitalTrail;
        private LineRenderer orbitalMarker;
        private float orbitalAge;
        private float nextOrbitalTime;
        private bool hadOrbital;
        private FruitNinjaConsole console;

        public FruitNinjaRules Rules { get; } = new FruitNinjaRules();
        public FruitZombieRoute Route => Evolution != null
            ? FruitNinjaWavePlan.FromEvolution(ShootingManager.randomType)
            : FruitZombieRoute.Normal;
        public ShootingManager Evolution { get; private set; }
        public Rect Bounds { get; private set; }
        public Material BladeMaterial { get; private set; }
        public Material SlashMaterial { get; private set; }
        public Board Board { get; private set; }
        public Team Team { get; set; } = Team.Player;
        public FruitNinjaFeedback Feedback { get; private set; }
        public Rect FlightBounds => flightBounds;
        public int DoomExplosionsPlayed { get; private set; }
        public bool ProgressSelected { get; private set; }
        public int Round => Evolution != null ? Mathf.Max(1, Evolution.stage) : 1;
        public int TotalRounds => Evolution != null ? Mathf.Max(1, Evolution.maxStage) : 1;
        public bool ControlsBlocked => choosing || selectingProgress || (console != null && console.BlocksGameInput);
        public bool DebugReady => GameAPP.developerMode && ProgressSelected && !battleEnded && Board != null && !Board.over;
        public float OrbitalRemaining => Mathf.Max(0f, nextOrbitalTime - gameTime);
        public bool OrbitalInFlight => orbitalShell != null;
        public int OrbitalStrikesLanded { get; private set; }
        public int PrecisionShotsFired { get; private set; }

        public int LivingGuards
        {
            get
            {
                int count = 0;
                for (int i = 0; i < nutGuards.Count; i++)
                {
                    if (nutGuards[i].Plant != null) count++;
                }
                return count;
            }
        }

        public bool Running => begun
            && !battleEnded
            && !ControlsBlocked
            && !transitioning
            && GameAPP.theGameStatus == 0
            && Time.timeScale > 0f
            && (Board == null || !Board.over);

        public bool FeedbackRunning => !battleEnded && GameAPP.theGameStatus == 0 && (Board == null || !Board.over);
        public float ComboProgress => Rules != null ? Rules.ComboRemaining(gameTime) : 0f;

        public event Action<FruitSliceFeedback, SliceImpact> SliceResolved;
        public event Action FruitMissed;

        public bool CanAttack(IDamageable target) => target != null && target.Team != Team;

        public void Initialize(Board board)
        {
            Board = board;
            Evolution = board != null ? board.GetComponent<ShootingManager>() : null;
            if (Evolution != null)
            {
                Evolution.stage = Mathf.Max(1, Evolution.stage);
                Evolution.maxStage = Mathf.Max(1, Evolution.maxStage);
            }

            travelData = TravelMgr.Instance != null ? TravelMgr.Instance.data : null;

            Shader sliceShader = Resources.Load<Shader>("shaders/fruitslicesprite")
                ?? Shader.Find("GodFruitNinja/SlicedSprite")
                ?? Shader.Find("Sprites/Default");
            SlashMaterial = new Material(sliceShader);

            Shader bladeShader = Resources.Load<Shader>("shaders/fruitbladeglow")
                ?? Shader.Find("GodFruitNinja/BladeGlow")
                ?? Shader.Find("Sprites/Default");
            BladeMaterial = new Material(bladeShader);

            LoadMelonSprites();
            LoadSplatSprites();

            UpdateBounds();

            Feedback = gameObject.GetComponent<FruitNinjaFeedback>();
            if (Feedback == null) Feedback = gameObject.AddComponent<FruitNinjaFeedback>();
            Feedback.Initialize(this);
            FruitNinjaBurst.Prewarm(transform, SlashMaterial);
            PrewarmRain();

            EventManager.AddListener(GameEvent.BoardWaveAdd, OnWave, this);
            EventManager.AddListener(GameEvent.SpawnOver, SpawnWaveExtras, this);
            EventManager.AddListener_obj(GameEvent.OnZombieSpawn, OnBossSpawned, this);
            EventManager.AddListener_obj(GameEvent.ZombieDeath, OnZombieDeath, this);
            EventManager.AddListener_obj(GameEvent.OnPlantDeath, OnGuardDeath, this);

            AddBlade(false);
            FruitBladeCursor.Create(this, blades.Count > 0 ? blades[0] : null);

            var hud = gameObject.GetComponent<FruitNinjaHud>();
            if (hud == null) hud = gameObject.AddComponent<FruitNinjaHud>();
            hud.Initialize(this);

            console = gameObject.GetComponent<FruitNinjaConsole>();
            if (console == null) console = gameObject.AddComponent<FruitNinjaConsole>();
            console.Initialize(this);

            RefreshRoundName();
        }

        private void LoadMelonSprites()
        {
            (MelonKind kind, string name)[] direct =
            {
                (MelonKind.Normal, "Melon"),
                (MelonKind.Ice, "WinterMelon"),
                (MelonKind.Fire, "FireMelon"),
                (MelonKind.Iron, "IronMelon"),
                (MelonKind.Hypno, "HypnoMelon")
            };
            for (int i = 0; i < direct.Length; i++)
            {
                GameObject prefab = Resources.Load<GameObject>("fruitninja/" + direct[i].name);
                if (prefab != null)
                {
                    SpriteRenderer sr = prefab.GetComponentInChildren<SpriteRenderer>();
                    if (sr != null && sr.sprite != null)
                        sprites[direct[i].kind] = sr.sprite;
                }
            }

            sprites[MelonKind.Gold] = LoadBulletSprite("Port41/Bullets_W5/Bullet_goldMelon") ?? GetMelonSprite(MelonKind.Normal);
            sprites[MelonKind.Doom] = LoadBulletSprite("Port41/Bullets_W7/Bullet_doomMelon") ?? GetMelonSprite(MelonKind.Normal);
            sprites[MelonKind.Garlic] = LoadBulletSprite("Port41/Bullets_B4/Bullet_garlicMelon") ?? GetMelonSprite(MelonKind.Normal);
        }

        private void LoadSplatSprites()
        {
            (MelonKind kind, string dir)[] dirs =
            {
                (MelonKind.Normal, "Melonpult_particles"),
                (MelonKind.Ice, "WinterMelon_particles"),
                (MelonKind.Fire, "Melonparticles_fire"),
                (MelonKind.Iron, "IronMelon_splats"),
                (MelonKind.Hypno, "HypnoMelon_splats"),
                (MelonKind.Gold, "GoldMelon_splat")
            };

            for (int i = 0; i < dirs.Length; i++)
            {
                Sprite[] arr = Resources.LoadAll<Sprite>("particle/" + dirs[i].dir);
                if (arr != null && arr.Length > 0)
                    splatSprites[dirs[i].kind] = arr;
            }

            if (splatSprites.TryGetValue(MelonKind.Hypno, out Sprite[] hypnoSplats))
            {
                if (!splatSprites.ContainsKey(MelonKind.Doom)) splatSprites[MelonKind.Doom] = hypnoSplats;
                if (!splatSprites.ContainsKey(MelonKind.Garlic)) splatSprites[MelonKind.Garlic] = hypnoSplats;
            }
        }

        private Sprite GetMelonSprite(MelonKind kind)
        {
            if (sprites.TryGetValue(kind, out Sprite s) && s != null) return s;
            return sprites.TryGetValue(MelonKind.Normal, out Sprite fallback) ? fallback : null;
        }

        private Sprite[] GetSplats(MelonKind kind)
        {
            if (splatSprites.TryGetValue(kind, out Sprite[] s) && s != null && s.Length > 0) return s;
            return splatSprites.TryGetValue(MelonKind.Normal, out Sprite[] fallback) ? fallback : null;
        }

        public void Begin()
        {
            if (begun) return;
            begun = true;
            firstVolley = false;
            launchTimer = 0.25f;
            var hud = gameObject.GetComponent<FruitNinjaHud>();
            if (hud == null) hud = gameObject.AddComponent<FruitNinjaHud>();
            hud.Initialize(this);
            Feedback?.Begin();
        }

        public void ToggleConsole()
        {
            if (console == null || !DebugReady) return;
            if (console.IsOpen) console.Close();
            else console.Open();
        }

        private void UpdateBounds()
        {
            Camera cam = Camera.main;
            if (cam != null && cam.orthographic)
            {
                float halfH = cam.orthographicSize;
                float halfW = halfH * cam.aspect;
                Vector3 pos = cam.transform.position;
                Bounds = new Rect(pos.x - halfW, pos.y - halfH, halfW * 2f, halfH * 2f);
            }
            else
            {
                Bounds = new Rect(-8f, -5f, 16f, 10f);
            }
            flightBounds = new Rect(Bounds.xMin - 0.5f, Bounds.yMin - 0.5f, Bounds.width + 1f, Bounds.height + 1f);
        }

        private static Sprite LoadBulletSprite(string path) =>
            Resources.Load<GameObject>(path)?.GetComponentInChildren<SpriteRenderer>()?.sprite;

        private void AddBlade(bool automatic)
        {
            var go = new GameObject(automatic ? "自动水果刀" + blades.Count : "水果刀");
            go.transform.SetParent(transform, false);
            var blade = go.AddComponent<FruitBladeController>();
            blade.Initialize(this, automatic);
            blades.Add(blade);
        }

        private void Update()
        {
            if (battleEnded) return;
            if (Board != null && Board.over)
            {
                FinishBattle();
                return;
            }

            // ShootingManager changes the map synchronously after notifying us of the new round.
            if (transitioning) OnEvolutionSceneChanged();

            if (!Running)
            {
                for (int i = 0; i < blades.Count; i++)
                    blades[i]?.Suspend();
                return;
            }

            UpdateBounds();
            float dt = Time.deltaTime;
            gameTime += dt;

            Rules.ExpireCombo(gameTime);
            int round = Round;
            TickRain(dt);
            TickDoomExplosions();
            if (Round != round) return;
            TickTactics(dt);
            TickOrbital(dt);
            if (Round != round) return;

            if (Input.GetKeyDown(KeyCode.Alpha1) || Input.GetKeyDown(KeyCode.Keypad1))
                TryLaunchOrbitalStrike();

            launchTimer -= dt;
            if (launchTimer <= 0f)
            {
                LaunchVolley();
                launchTimer = Rules.LaunchInterval;
            }

            TickFruits(dt);

            for (int i = 0; i < blades.Count && Round == round; i++)
                blades[i]?.Tick(dt, gameTime);
        }

        private void TickFruits(float deltaTime)
        {
            for (int i = fruits.Count - 1; i >= 0; i--)
            {
                MelonFlight fruit = fruits[i];
                if (fruit == null)
                {
                    fruits.RemoveAt(i);
                    continue;
                }

                if (!fruit.Tick(deltaTime, flightBounds))
                {
                    bool missed = !fruit.Sliced && fruit.CountsAsMiss;
                    fruits.RemoveAt(i);
                    Destroy(fruit.gameObject);

                    if (missed)
                    {
                        Rules.RegisterMiss();
                        FruitMissed?.Invoke();
                    }
                }
            }
        }

        private void LaunchVolley()
        {
            int count = Rules.TotalVolleyCount;
            if (!firstVolley)
            {
                firstVolley = true;
                count = Math.Max(count, 3);
            }

            for (int i = 0; i < count; i++)
            {
                MelonKind kind = fireReturns.Count > 0 ? MelonKind.Fire : Rules.RollMelon(UnityEngine.Random.value);
                Vector2? ret = fireReturns.Count > 0 ? (Vector2?)fireReturns.Dequeue() : null;
                Launch(kind, ret);
            }

            LaunchFormationVolley();
        }

        public MelonFlight Launch(MelonKind kind, Vector2? returnPosition = null)
        {
            return LaunchConfigured(kind, returnPosition);
        }

        private int ChooseLaunchSide()
        {
            bool left = Rules.Has(FruitUpgrade.LeftLaunch);
            bool right = Rules.Has(FruitUpgrade.RightLaunch);
            bool top = Rules.Has(FruitUpgrade.TopLaunch);

            var options = new List<int> { 0 }; // 0 = bottom
            if (left) options.Add(1);
            if (right) options.Add(2);
            if (top) options.Add(3);
            return options[UnityEngine.Random.Range(0, options.Count)];
        }

        private MelonFlight LaunchConfigured(
            MelonKind kind,
            Vector2? returnPosition = null,
            int forcedSide = -1,
            Vector2? formationPosition = null,
            Vector2? formationVelocity = null,
            bool hasRebounded = false)
        {
            int side = forcedSide >= 0 ? forcedSide : ChooseLaunchSide();
            float scale = Rules.MelonScaleFor(kind);
            Sprite sprite = GetMelonSprite(kind);
            Zombie target = ChooseLaunchTarget();

            Vector2 pos;
            Vector2 vel;
            if (formationPosition.HasValue && formationVelocity.HasValue)
            {
                pos = formationPosition.Value;
                vel = formationVelocity.Value;
            }
            else if (side == 1 || side == 2)
            {
                pos = returnPosition ?? new Vector2(side == 1 ? Bounds.xMin - 0.35f : Bounds.xMax + 0.35f, UnityEngine.Random.Range(Bounds.yMin + 1.2f, Bounds.yMax - 1.5f));
                vel = SideLaunchVelocity(side, pos, ChooseLaunchApex(target), target);
            }
            else if (side == 3)
            {
                float x = target != null ? target.transform.position.x + UnityEngine.Random.Range(-1.2f, 1.2f) : UnityEngine.Random.Range(Bounds.xMin + 1f, Bounds.xMax - 1f);
                pos = returnPosition ?? new Vector2(Mathf.Clamp(x, Bounds.xMin + 0.8f, Bounds.xMax - 0.8f), Bounds.yMax + 0.35f);
                vel = new Vector2(UnityEngine.Random.Range(-1.5f, 1.5f), UnityEngine.Random.Range(-1f, 0.5f));
            }
            else
            {
                float x = target != null && UnityEngine.Random.value < TargetedLaunchChance
                    ? target.transform.position.x + UnityEngine.Random.Range(-1.4f, 1.4f)
                    : UnityEngine.Random.Range(Bounds.xMin + 0.9f, Bounds.xMax - 0.9f);
                pos = returnPosition ?? new Vector2(Mathf.Clamp(x, Bounds.xMin + 0.7f, Bounds.xMax - 0.7f), Bounds.yMin - 0.45f);
                vel = new Vector2(UnityEngine.Random.Range(-2f, 2f), RiseVelocity(pos.y, ChooseLaunchApex(target)));
                ConfigureVerticalLaunch(ref pos, ref vel, target, 0.75f);
            }

            var go = new GameObject("西瓜-" + kind);
            go.transform.SetParent(transform, false);
            var flight = go.AddComponent<MelonFlight>();
            flight.Initialize(kind, pos, vel, sprite, scale, side == 0 || side == 3, hasRebounded);
            fruits.Add(flight);
            return flight;
        }

        private void ConfigureVerticalLaunch(ref Vector2 position, ref Vector2 velocity, Zombie target, float margin, float groupHalfSpan = 0f, bool moveStart = true)
        {
            if (target != null && moveStart)
                position.x = Mathf.Clamp(target.transform.position.x + UnityEngine.Random.Range(-0.9f, 0.9f), Bounds.xMin + margin + groupHalfSpan, Bounds.xMax - margin - groupHalfSpan);

            float g = Physics2D.gravity.y;
            float t = FruitNinjaTrajectory.FallTime(position.y, velocity.y, Bounds.yMin - 0.5f, g);
            velocity.x = FruitNinjaTrajectory.ConfineHorizontalSpeed(position.x, velocity.x, t, Bounds.xMin, Bounds.xMax, margin + groupHalfSpan);
        }

        private Zombie ChooseLaunchTarget()
        {
            if (Board == null || Board.zombieArray == null) return null;
            var candidates = new List<Zombie>();
            for (int i = 0; i < Board.zombieArray.Count; i++)
            {
                GameObject go = Board.zombieArray[i];
                if (go == null) continue;
                Zombie z = go.GetComponent<Zombie>();
                if (Enemy(z)) candidates.Add(z);
            }
            if (candidates.Count == 0) return null;
            return candidates[UnityEngine.Random.Range(0, candidates.Count)];
        }

        private float ChooseLaunchApex(Zombie target = null)
        {
            if (target != null)
                return Mathf.Clamp(target.transform.position.y + UnityEngine.Random.Range(1.8f, 3.6f), Bounds.center.y, Bounds.yMax - 0.5f);
            return UnityEngine.Random.Range(Bounds.center.y + 0.4f, Bounds.yMax - 0.6f);
        }

        private static float RiseVelocity(float startY, float apex)
        {
            float g = Mathf.Max(0.1f, -Physics2D.gravity.y);
            float height = Mathf.Max(1.5f, apex - startY);
            return Mathf.Sqrt(2f * g * height);
        }

        private Vector2 SideLaunchVelocity(int side, Vector2 position, float apex, Zombie target)
        {
            float g = Mathf.Max(0.1f, -Physics2D.gravity.y);
            float vy = Mathf.Sqrt(2f * g * Mathf.Max(0.8f, apex - position.y));
            float t = FruitNinjaTrajectory.FallTime(position.y, vy, Bounds.yMin, -g);
            float targetX = target != null
                ? target.transform.position.x
                : (side == 1 ? UnityEngine.Random.Range(Bounds.center.x - 1f, Bounds.xMax - 1.5f) : UnityEngine.Random.Range(Bounds.xMin + 1.5f, Bounds.center.x + 1f));
            float vx = (targetX - position.x) / Mathf.Max(0.2f, t * 0.55f);
            return new Vector2(vx, vy);
        }

        public void FinishBattle()
        {
            if (battleEnded) return;
            battleEnded = true;
            console?.Close();
            ClearFlightState();
        }

        private void ClearFlightState()
        {
            for (int i = fruits.Count - 1; i >= 0; i--)
            {
                if (fruits[i] != null) Destroy(fruits[i].gameObject);
            }
            fruits.Clear();
            for (int i = rain.Count - 1; i >= 0; i--)
                RecycleRainDrop(i);
            for (int i = 0; i < blades.Count; i++)
                blades[i]?.Suspend();
            fireReturns.Clear();
            doomSequences.Clear();
            ClearTacticalProjectiles();
            CancelOrbital();
            Feedback?.Clear();
        }

        public void CutAlong(Vector2 from, Vector2 to, float radius, SliceSource source = SliceSource.Manual, int gestureId = 0, float cutSpeed = 0f)
        {
            if (!Running || fruits.Count == 0) return;

            cutCandidates.Clear();
            Vector2 seg = to - from;
            float segLen = Mathf.Max(0.0001f, seg.magnitude);
            Vector2 cutDir = seg / segLen;

            for (int i = 0; i < fruits.Count; i++)
            {
                MelonFlight fruit = fruits[i];
                if (fruit == null || !fruit.CanSlice(gameTime)) continue;

                float hitRadius = radius + fruit.Radius;
                float dist = FruitBladeController.SegmentDistance(from, to, fruit.PreviousPosition, fruit.Position);
                if (dist <= hitRadius)
                {
                    fruit.CaptureCutSpeed(cutSpeed);
                    float along = Vector2.Dot(fruit.Position - from, cutDir);
                    cutCandidates.Add(new CutCandidate { Fruit = fruit, Along = along });
                }
            }

            if (cutCandidates.Count == 0) return;
            cutCandidates.Sort(CutOrder.Instance);

            int round = Round;
            int gid = source == SliceSource.Manual && gestureId == 0 ? --syntheticGesture : gestureId;
            for (int i = 0; i < cutCandidates.Count && Running && Round == round; i++)
            {
                MelonFlight fruit = cutCandidates[i].Fruit;
                if (fruit == null || fruit.Sliced) continue;
                Slice(fruit, cutDir, source, gid);
            }
        }

        private void NotifySlice(FruitSliceFeedback feedback, SliceImpact impact)
        {
            Feedback?.CompleteSlice(feedback, impact);
            SliceResolved?.Invoke(feedback, impact);
        }

        private void Slice(MelonFlight fruit, Vector2 direction, SliceSource source, int gestureId)
        {
            if (!fruit.MarkSliced()) return;

            Vector2 pos = fruit.Position;
            Vector2 vel = fruit.Velocity;
            MelonKind kind = fruit.Kind;
            float scale = fruit.Scale;
            float blastRadius = FruitNinjaRules.BaseBlastRadius * scale * (fruit.IsSplitMelon ? FruitNinjaSplit.SizeRatio : 1f);
            Rules.RegisterSlice(gameTime);
            int damage = fruit.IsSplitMelon ? fruit.SplitDamage : Rules.Damage(kind, Rules.ComboDamage);
            HealNutGuards();

            Sprite[] splats = GetSplats(kind);
            var feedback = new FruitSliceFeedback(
                kind,
                source,
                pos,
                direction,
                vel,
                0.95f * scale,
                scale,
                blastRadius,
                fruit.transform.eulerAngles.z,
                gestureId,
                Rules.ComboCount,
                fruit.Sprite,
                fruit.CutSpeed);

            Feedback?.BeginSlice(feedback, splats);

            int round = Round;
            SliceImpact impact = BlastAndCollect(kind, pos, blastRadius, damage);
            if (Round != round) return;
            NotifySlice(feedback, impact);

            if (kind == MelonKind.Gold && UnityEngine.Random.value < Rules.GoldRainChance)
                StartGoldRain(damage);

            if (kind == MelonKind.Doom)
                QueueDoomExplosions(pos, damage, Board != null ? Mathf.Clamp(Mathf.RoundToInt(pos.y), 0, Board.roadNum - 1) : 2);

            if (kind == MelonKind.Fire && Rules.Has(FruitUpgrade.FireMutation) && !fruit.IsSplitMelon)
                fireReturns.Enqueue(pos);

            if (!fruit.IsSplitMelon && Rules.SplitCount > 0)
                SpawnSplitMelons(fruit, direction, damage);

            if (!fruit.IsSplitMelon && !fruit.HasRebounded && UnityEngine.Random.value < Rules.ReboundChance)
                LaunchConfigured(kind, pos, 0, pos, new Vector2(vel.x * -0.5f, Mathf.Max(7f, RiseVelocity(pos.y, ChooseLaunchApex()))), true);

            fruits.Remove(fruit);
            Destroy(fruit.gameObject);
        }

        private void SpawnSplitMelons(MelonFlight parent, Vector2 cutDirection, int parentDamage)
        {
            int count = Rules.SplitCount;
            if (count <= 0) return;

            Sprite sprite = GetMelonSprite(parent.Kind);
            float speed = FruitNinjaSplit.LaunchSpeed(parent.CutSpeed);

            for (int i = 0; i < count; i++)
            {
                Vector2 dir = FruitNinjaSplit.LaunchDirection(cutDirection, i, count);
                Vector2 vel = dir * speed + Vector2.up * 2.5f;
                var go = new GameObject("分裂西瓜-" + parent.Kind);
                go.transform.SetParent(transform, false);
                var child = go.AddComponent<MelonFlight>();
                child.Initialize(parent.Kind, parent.Position, vel, sprite, parent.Scale, true, true);
                child.ConfigureSplit(parentDamage, gameTime);
                fruits.Add(child);
            }
        }

        private static bool Enemy(Zombie zombie)
        {
            return zombie != null && !zombie.isMindControlled && zombie.theStatus != 1 && !zombie.beforeDying;
        }

        public void Blast(MelonKind kind, Vector2 position, float radius, int damage)
        {
            BlastAndCollect(kind, position, radius, damage);
        }

        private SliceImpact BlastAndCollect(MelonKind kind, Vector2 position, float radius, int damage, int armorDamageDivisor = 1)
        {
            if (Board == null || Board.zombieArray == null) return default;

            int hits = 0;
            int kills = 0;
            long totalDmg = 0;
            int iceVal = Rules.IceValue;
            bool iceMut = Rules.Level(FruitUpgrade.IceMutation) > 0;
            bool armorStrike = kind == MelonKind.Iron && Rules.Has(FruitUpgrade.IronMutation);
            bool hypno = kind == MelonKind.Hypno;
            bool garlic = kind == MelonKind.Garlic;
            int garlicStacks = garlic ? Rules.GarlicStacks : 0;

            var snapshot = new List<GameObject>(Board.zombieArray);
            int round = Round;
            for (int i = 0; i < snapshot.Count && Round == round; i++)
            {
                GameObject go = snapshot[i];
                if (go == null) continue;
                Zombie z = go.GetComponent<Zombie>();
                if (!Enemy(z)) continue;

                Collider2D col = z.GetComponent<Collider2D>();
                Vector2 closest = col != null && col.enabled ? col.ClosestPoint(position) : (Vector2)z.transform.position;
                if (Vector2.Distance(position, closest) > radius) continue;

                long preHealth = z.CurrentAllHealth;
                int armorDamage = Mathf.Max(0, z.theFirstArmorHealth) / Mathf.Max(1, armorDamageDivisor);
                int dmg = damage;
                if (kind == MelonKind.Ice)
                {
                    if (iceMut) z.SetFreeze(8f);
                    else
                    {
                        z.SetCold(15f);
                        z.AddfreezeLevel(iceVal);
                    }
                }
                else if (kind == MelonKind.Fire)
                {
                    z.SetJalaed();
                    z.SetEmbered();
                }

                if (garlic)
                    dmg = Rules.GarlicDamage(dmg, ApplyGarlicPoison(z, garlicStacks));

                if (Enemy(z))
                    z.TakeSourcedDamage(DamageType.CherryExplode, dmg, PlantType.Melonpult);
                if (armorStrike && armorDamage > 0 && Enemy(z))
                    z.TakeSourcedDamage(DamageType.Shieldless, armorDamage, PlantType.Melonpult);

                hits++;
                bool defeated = z == null || z.theStatus == 1 || z.beforeDying;
                long postHealth = defeated ? 0 : z.CurrentAllHealth;
                totalDmg += Math.Max(0L, preHealth - postHealth);
                if (defeated) kills++;
                else if (hypno && Enemy(z))
                    SummonHypno(z);
            }

            return new SliceImpact(hits, kills, totalDmg);
        }

        private static int ApplyGarlicPoison(Zombie zombie, int stacks)
        {
            int previousLevel = zombie.PoisonLevel;
            float previousTime = zombie.PoisonTime;
            zombie.SetPoison(10f);
            float appliedTime = zombie.PoisonTime;
            if (stacks > 1 && appliedTime > previousTime)
            {
                for (int i = 1; i < stacks; i++)
                    zombie.SetPoison(10f);
                zombie.SetPoisonTime(appliedTime);
            }
            zombie.PoisonLevel = Math.Min(zombie.PoisonLevel, previousLevel + stacks);
            return zombie.PoisonLevel;
        }

        private void SummonHypno(Zombie source)
        {
            if (source == null || !hypnoSources.Add(source)) return;
            bool blackFootball = Rules.Level(FruitUpgrade.HypnoMutation) > 0;
            int zType = blackFootball ? (int)ZombieType.BlackFootball_c : (int)source.theZombieType;
            int row = source.theZombieRow;
            float x = source.transform.position.x;

            if (CreateZombie.Instance != null)
            {
                GameObject spawned = CreateZombie.Instance.SetZombieWithMindControl(0, row, zType, x, true);
                if (spawned != null && spawned.TryGetComponent<Zombie>(out Zombie clone))
                {
                    clone.theMaxHealth = Math.Max(100, Mathf.RoundToInt(source.CurrentAllHealth * Rules.HypnoHealthRatio));
                    clone.theHealth = clone.theMaxHealth;
                    clone.theAttackDamage = Mathf.RoundToInt(clone.theAttackDamage * Rules.HypnoAttackMultiplier);
                }
            }
        }

        private Zombie HighestHealthEnemy()
        {
            if (Board == null || Board.zombieArray == null) return null;
            Zombie best = null;
            long bestHp = -1L;
            for (int i = 0; i < Board.zombieArray.Count; i++)
            {
                GameObject go = Board.zombieArray[i];
                if (go == null) continue;
                Zombie z = go.GetComponent<Zombie>();
                if (!Enemy(z)) continue;
                if (z.CurrentAllHealth > bestHp)
                {
                    bestHp = z.CurrentAllHealth;
                    best = z;
                }
            }
            return best;
        }

        private void StartGoldRain(int damage)
        {
            if (battleEnded || transitioning) return;
            bool chase = Rules.Level(FruitUpgrade.GoldMutation) > 0;
            Zombie target = chase ? HighestHealthEnemy() : null;

            for (int i = 0; i < FruitNinjaRules.RainCount; i++)
            {
                Vector2 spread = UnityEngine.Random.insideUnitCircle * FruitNinjaRules.RainSpread;
                Vector2 landing = target != null
                    ? (Vector2)target.transform.position + spread
                    : new Vector2(UnityEngine.Random.Range(Bounds.xMin + 0.8f, Bounds.xMax - 0.8f), UnityEngine.Random.Range(Bounds.yMin + 0.8f, Bounds.yMax - 0.8f));

                Vector2 spawnPos = new Vector2(landing.x + UnityEngine.Random.Range(-0.6f, 0.6f), Bounds.yMax + UnityEngine.Random.Range(0.5f, 3f));
                Transform visual = RentRainVisual();
                if (visual != null)
                {
                    SetRainScale(visual);
                    visual.position = new Vector3(spawnPos.x, spawnPos.y, 0f);
                }

                RainDrop drop = freeRain.Count > 0 ? freeRain.Pop() : new RainDrop();
                drop.Visual = visual;
                drop.Landing = landing;
                drop.Spread = spread;
                drop.Target = target;
                drop.Tracking = chase && target != null;
                drop.Damage = damage;
                drop.Position = spawnPos;
                rain.Add(drop);
            }
        }

        private Transform RentRainVisual()
        {
            while (freeRainVisuals.Count > 0)
            {
                Transform t = freeRainVisuals.Pop();
                if (t == null) continue;
                t.gameObject.SetActive(true);
                t.localRotation = Quaternion.identity;
                return t;
            }
            if (rainVisualCount >= RainVisualLimit) return null;

            var go = new GameObject("金瓜雨");
            go.transform.SetParent(transform, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = GetMelonSprite(MelonKind.Gold);
            sr.sortingLayerName = "bullet11";
            sr.sortingOrder = 16;
            rainVisualCount++;
            return go.transform;
        }

        private void PrewarmRain()
        {
            for (int i = 0; i < 15; i++)
            {
                Transform t = RentRainVisual();
                if (t != null)
                {
                    t.gameObject.SetActive(false);
                    freeRainVisuals.Push(t);
                }
                freeRain.Push(new RainDrop());
            }
        }

        private void SetRainScale(Transform visual)
        {
            Sprite s = GetMelonSprite(MelonKind.Gold);
            float w = s != null ? Mathf.Max(0.01f, s.bounds.size.x) : 1f;
            float scale = (RainFruitWidth * Rules.MelonScaleFor(MelonKind.Gold)) / w;
            visual.localScale = new Vector3(scale, scale, 1f);
        }

        private void TickRain(float deltaTime)
        {
            float fallSpeed = 16f;
            int round = Round;
            for (int i = rain.Count - 1; i >= 0; i--)
            {
                RainDrop d = rain[i];
                if (d.Tracking && Enemy(d.Target))
                    d.Landing = (Vector2)d.Target.transform.position + d.Spread;

                d.Position = Vector2.MoveTowards(d.Position, d.Landing, fallSpeed * deltaTime);
                if (d.Visual != null)
                {
                    d.Visual.position = new Vector3(d.Position.x, d.Position.y, 0f);
                    d.Visual.Rotate(0f, 0f, 360f * deltaTime);
                }

                if (Vector2.Distance(d.Position, d.Landing) <= 0.12f)
                {
                    var feedback = new FruitSliceFeedback(
                        MelonKind.Gold, SliceSource.GoldRain, d.Landing, Vector2.down, Vector2.down * fallSpeed,
                        RainFruitWidth, Rules.MelonScaleFor(MelonKind.Gold), RainBlastRadius, 0f, 0, Rules.ComboCount, GetMelonSprite(MelonKind.Gold), fallSpeed);
                    Feedback?.BeginSlice(feedback, GetSplats(MelonKind.Gold));
                    Vector2 landing = d.Landing;
                    int damage = d.Damage;
                    RecycleRainDrop(i);
                    SliceImpact impact = BlastAndCollect(MelonKind.Gold, landing, RainBlastRadius, damage);
                    if (Round != round) return;
                    NotifySlice(feedback, impact);
                }
            }
        }

        private void RecycleRainDrop(int index)
        {
            RainDrop drop = rain[index];
            if (drop.Visual != null)
            {
                drop.Visual.gameObject.SetActive(false);
                freeRainVisuals.Push(drop.Visual);
            }
            drop.Visual = null;
            drop.Target = null;
            freeRain.Push(drop);
            rain.RemoveAt(index);
        }

        private void QueueDoomExplosions(Vector2 position, int damage, int row)
        {
            doomSequences.Add(new DoomSequence
            {
                Position = position,
                Damage = damage,
                Remaining = Rules.DoomExplosionCount,
                Row = row,
                NextTime = gameTime,
                FullScreen = Rules.Has(FruitUpgrade.DoomMutation)
            });
        }

        private void TickDoomExplosions()
        {
            int round = Round;
            for (int i = doomSequences.Count - 1; i >= 0; i--)
            {
                DoomSequence seq = doomSequences[i];
                if (gameTime < seq.NextTime) continue;

                seq.Remaining--;
                seq.NextTime = gameTime + FruitNinjaRules.DoomInterval;
                if (seq.Remaining <= 0)
                    doomSequences.RemoveAt(i);
                ExplodeDoom(seq);
                if (Round != round) return;
            }
        }

        private void ExplodeDoom(DoomSequence sequence)
        {
            DoomExplosionsPlayed++;
            Vector2 pos = sequence.FullScreen ? Vector2.zero : sequence.Position;
            if (sequence.FullScreen)
            {
                BlastAndCollect(MelonKind.Doom, Vector2.zero, 30f, sequence.Damage);
            }
            else if (Board != null && Board.boardAction != null)
            {
                Board.boardAction.SetSmallDoom(pos, sequence.Row, Team, sequence.Damage);
            }
            ParticleManager.Instance?.SetParticle((int)ParticleType.Doom, pos, sequence.Row);
        }

        private void LaunchFormationVolley()
        {
            // Optional secondary side volley when multiple directions are unlocked
            if (Rules.Has(FruitUpgrade.LeftLaunch) && Rules.Has(FruitUpgrade.RightLaunch) && UnityEngine.Random.value < 0.2f)
            {
                LaunchFormationGroup(1, 2);
                LaunchFormationGroup(2, 2);
            }
        }

        private void LaunchFormationGroup(int side, int count)
        {
            for (int i = 0; i < count; i++)
                LaunchConfigured(Rules.RollMelon(UnityEngine.Random.value), null, side);
        }

        private void OnWave()
        {
            if (Board == null || Board != global::Board.Instance || Board.over || battleEnded) return;
            if (transitioning) OnEvolutionSceneChanged();
            int wave = Board.theWave;
            // BoardWaveAdd runs before the normal wave spawner reads this column.
            FruitNinjaWavePlan.ApplyToWave(InitZombieList.zombieList, wave, Route);
            hypnoSources.RemoveWhere(z => z == null);
            if (wave > 0 && wave < FruitNinjaRules.MaxWaves && wave % 2 == 0 && wave > lastChoiceWave)
            {
                lastChoiceWave = wave;
                ShowUpgrades();
            }
        }

        private void OnZombieDeath(object data)
        {
            if (data is Zombie z)
                hypnoSources.Remove(z);
        }

        private void OnBossSpawned(object data)
        {
            if (Board == null || Board.theWave != Board.theMaxWave || !(data is Zombie zombie)
                || zombie.board != Board || zombie.shadow == null) return;
            if (!TypeMgr.IsBossZombie(zombie.theZombieType) && !(zombie is UltimateSnowZombie)) return;

            var camera = Camera.main;
            if (camera == null) return;
            Vector3 ground = zombie.shadow.transform.position;
            Vector3 viewport = camera.WorldToViewportPoint(ground);
            if (viewport.x <= 1f) return;

            // The shared boss spawn uses an explicit X, just beyond some iOS camera frames.
            viewport.x = 0.965f;
            zombie.transform.position += camera.ViewportToWorldPoint(viewport) - ground;
            Physics2D.SyncTransforms();
        }

        private void OnDestroy()
        {
            EventManager.RemoveListener(GameEvent.BoardWaveAdd, OnWave);
            EventManager.RemoveListener(GameEvent.SpawnOver, SpawnWaveExtras);
            EventManager.RemoveListener(GameEvent.OnZombieSpawn, OnBossSpawned);
            EventManager.RemoveListener(GameEvent.ZombieDeath, OnZombieDeath);
            EventManager.RemoveListener(GameEvent.OnPlantDeath, OnGuardDeath);
        }

        public void SelectProgress()
        {
            if (selectingProgress || ProgressSelected || battleEnded) return;
            if (UIResourcesLoader.Push<MultipleChoiceMenu>(UIType.MultipleChoiceMenu, out var menu) == null || menu == null)
            {
                ChooseProgress(1);
                return;
            }

            selectingProgress = true;
            PauseForChoice();
            menu.RegisterWindow(3);
            menu.SetCancelable(false, false);
            menu.SetRefreshable(false, 0, false, false, false);

            for (int r = 1; r <= 3; r++)
            {
                int rounds = r;
                string desc = rounds == 1
                    ? "击败随机的大帅、将军或渊海后通关"
                    : (rounds == 2 ? "第二轮进入夜晚或雪夜，击败僵王或雪皇后通关" : "第三轮进入诸神白天或沙漠，击败黄金僵王或白车后通关");
                MelonKind roundIcon = rounds == 1 ? MelonKind.Normal : (rounds == 2 ? MelonKind.Fire : MelonKind.Gold);
                menu.RegisterOption(
                    $"{rounds}轮",
                    $"每轮100波，共{rounds * 100}波\n{desc}",
                    () => ChooseProgress(rounds),
                    (PlantType)254,
                    (ZombieType)(-1),
                    rounds == 1 ? Quality.Default : (rounds == 2 ? Quality.gold : Quality.diamond),
                    true,
                    GetMelonSprite(roundIcon));
            }
            menu.actionOnExit += () =>
            {
                selectingProgress = false;
                if (!ProgressSelected) ChooseProgress(1);
            };
            InGameText.Instance?.ShowText("请选择挑战进程：1轮、2轮或3轮", 5f, -400f);
        }

        public bool ChooseProgress(int rounds)
        {
            if (Evolution == null || ProgressSelected || battleEnded || rounds < 1 || rounds > 3)
                return false;

            Evolution.maxStage = rounds;
            ProgressSelected = true;
            selectingProgress = false;
            RefreshRoundName();
            Begin();
            return true;
        }

        public void OnEvolutionRoundChanging()
        {
            if (battleEnded) return;
            transitioning = true;
            ClearFlightState();
            Rules.ClearCombo();
            lastChoiceWave = 0;
            lastExtraWave = 0;
            launchTimer = 0f;
            if (Board != null)
            {
                Board.theWave = 0;
                Board.boardEntity?.waveZombies.Clear();
            }
        }

        public void OnEvolutionSceneChanged()
        {
            if (Board == null || battleEnded) return;
            bool newRound = transitioning;
            transitioning = false;
            UpdateBounds();
            if (newRound) SyncTactics();
            RefreshRoundName();
        }

        private void RefreshRoundName()
        {
            InGameUI.Instance?.SetLevelName($"诸神进化：水果忍者，第{Round}/{TotalRounds}轮");
        }

        public void CreateGraves()
        {
            if (gravesCreated || Board == null || Board.gridSystem == null) return;
            gravesCreated = true;

            var cells = new List<Vector2Int>();
            int cols = Board.columnNum;
            int rows = Board.roadNum;
            for (int c = FirstGraveColumn; c < cols; c++)
            {
                for (int r = 0; r < rows; r++)
                {
                    if (Board.gridSystem.HasGrave(c, r)) continue;
                    BoardGrid g = Board.gridSystem.GetGrid(c, r);
                    if (g != null && g.boxType == BoxType.Water) continue;
                    cells.Add(new Vector2Int(c, r));
                }
            }

            for (int i = 0; i < GraveCount && cells.Count > 0; i++)
            {
                int idx = UnityEngine.Random.Range(0, cells.Count);
                Vector2Int cell = cells[idx];
                cells.RemoveAt(idx);
                GridItem item = GridItem.SetGridItem(cell.x, cell.y, GridItemType.Grave);
                if (item != null && item.TryGetComponent<Grave>(out Grave grave))
                    graves.Add(grave);
            }
        }

        private void SpawnWaveExtras()
        {
            if (battleEnded || Board == null || Board != global::Board.Instance || Board.over) return;
            int wave = Board.theWave;
            if (wave <= 0 || wave == lastExtraWave) return;
            lastExtraWave = wave;

            if (graves.Count > 0)
            {
                Grave grave = graves[UnityEngine.Random.Range(0, graves.Count)];
                if (grave != null) SpawnGraveZombie(grave, wave);
            }
        }

        public void SpawnGraveZombie(Grave grave, int wave)
        {
            if (grave == null || Board == null || CreateZombie.Instance == null || !grave.CanSpawnZombie()) return;
            List<ZombieType> pool = FruitNinjaWavePlan.ReadyPool(wave, Route);
            if (pool.Count == 0) return;

            ZombieType chosen = pool[UnityEngine.Random.Range(0, pool.Count)];
            GameObject spawned = CreateZombie.Instance.SetZombie(0, grave.theItemRow, (int)chosen, grave.transform.position.x, false);
            if (spawned != null && spawned.TryGetComponent<Zombie>(out Zombie z))
                OnGraveZombieSpawned(wave, z);
        }

        private void OnGraveZombieSpawned(int wave, Zombie zombie) => TrackExtraZombie(wave, zombie);

        private void TrackExtraZombie(int wave, Zombie zombie)
        {
            if (Board != null && Board.boardEntity != null && zombie != null)
                Board.boardEntity.AddWaveZombie(wave, zombie);
        }

        private void SyncTactics()
        {
            if (Rules.Has(FruitUpgrade.NutGuard) && nutGuards.Count == 0 && Board != null)
            {
                int rows = Board.roadNum;
                for (int r = 0; r < rows; r++)
                {
                    nutGuards.Add(new GuardSlot { Column = 1, Row = r, ReviveAt = 0f });
                }
                TickNutGuards();
            }

            if (Rules.Has(FruitUpgrade.PrecisionStrike) && precisionBody == null)
            {
                var go = new GameObject("精准打击西瓜");
                go.transform.SetParent(transform, false);
                precisionBody = go.AddComponent<SpriteRenderer>();
                precisionBody.sprite = GetMelonSprite(MelonKind.Normal);
                precisionBody.sortingLayerName = "bullet11";
                precisionBody.sortingOrder = 18;
            }
        }

        private void TickNutGuards()
        {
            if (!Rules.Has(FruitUpgrade.NutGuard) || Board == null || CreatePlant.Instance == null) return;
            for (int i = 0; i < nutGuards.Count; i++)
            {
                GuardSlot slot = nutGuards[i];
                if (slot.Plant != null) continue;
                if (gameTime < slot.ReviveAt) continue;

                BoardGrid grid = Board.gridSystem?.GetGrid(slot.Column, slot.Row);
                if (grid != null && grid.plants != null && grid.plants.Count > 0)
                {
                    slot.Plant = grid.plants[0];
                    continue;
                }

                GameObject go = CreatePlant.Instance.SetPlant(slot.Column, slot.Row, (int)PlantType.MelonNut, isFreeSet: true);
                if (go != null) slot.Plant = go.GetComponent<Plant>();
            }
        }

        private void OnGuardDeath(object data)
        {
            if (data is Plant p)
            {
                for (int i = 0; i < nutGuards.Count; i++)
                {
                    if (nutGuards[i].Plant == p)
                    {
                        nutGuards[i].Plant = null;
                        nutGuards[i].ReviveAt = gameTime + NutReviveSeconds;
                    }
                }
            }
        }

        private void HealNutGuards()
        {
            for (int i = 0; i < nutGuards.Count; i++)
            {
                Plant p = nutGuards[i].Plant;
                if (p == null) continue;
                p.thePlantHealth = Math.Min(p.thePlantMaxHealth, p.thePlantHealth + NutSliceHealing);
            }
        }

        private void RemoveNutGuards()
        {
            for (int i = 0; i < nutGuards.Count; i++)
            {
                if (nutGuards[i].Plant != null)
                    nutGuards[i].Plant.Die(DieReason.BySelf);
            }
            nutGuards.Clear();
        }

        private void TickTactics(float deltaTime)
        {
            int round = Round;
            if (Rules.Has(FruitUpgrade.NutGuard))
                TickNutGuards();

            if (Rules.Has(FruitUpgrade.PrecisionStrike))
            {
                precisionKick = Mathf.Max(0f, precisionKick - deltaTime * 6f);
                if (precisionBody != null)
                {
                    precisionBody.transform.position = new Vector3(Bounds.xMin + 1.2f, Bounds.yMin + 1.1f, 0f);
                    float s = (1.4f + precisionKick * 0.25f) / Mathf.Max(0.01f, precisionBody.sprite != null ? precisionBody.sprite.bounds.size.x : 1f);
                    precisionBody.transform.localScale = new Vector3(s, s, 1f);

                    precisionTimer -= deltaTime;
                    if (precisionTimer <= 0f)
                    {
                        precisionTimer = 1.2f;
                        FruitBladeController manualBlade = blades.Count > 0 ? blades[0] : null;
                        FirePrecisionShot(manualBlade?.LastSlicePointer ?? Bounds.center);
                    }
                }
            }

            for (int i = tacticalProjectiles.Count - 1; i >= 0; i--)
            {
                FruitTacticalProjectile proj = tacticalProjectiles[i];
                if (proj != null && proj.TickFlight(deltaTime)) continue;
                if (Round != round) return;
                tacticalProjectiles.RemoveAt(i);
            }
        }

        public FruitTacticalProjectile FirePrecisionShot(Vector2 mouseWorld)
        {
            if (Board == null) return null;
            MelonKind kind = Rules.RollMelon(UnityEngine.Random.value);
            float scale = Rules.MelonScaleFor(kind);
            int damage = Rules.Damage(kind, Rules.ComboDamage);
            int row = Mathf.Clamp(Mathf.RoundToInt((Bounds.yMax - mouseWorld.y) / Mathf.Max(0.5f, Bounds.height / Math.Max(1, Board.roadNum))), 0, Math.Max(0, Board.roadNum - 1));
            Vector2 start = precisionBody != null ? (Vector2)precisionBody.transform.position : new Vector2(Bounds.xMin + 1.2f, Bounds.yMin + 1.1f);

            var go = new GameObject("精准西瓜弹-" + kind);
            go.transform.SetParent(transform, false);
            var proj = go.AddComponent<FruitTacticalProjectile>();
            proj.Initialize(Board, kind, GetMelonSprite(kind), start, mouseWorld, row, damage, scale);
            tacticalProjectiles.Add(proj);
            PrecisionShotsFired++;
            precisionKick = 1f;
            return proj;
        }

        public void ResolveTacticalImpact(MelonKind kind, Vector2 position, int row, int damage, float scale)
        {
            float blastRadius = FruitNinjaRules.BaseBlastRadius * scale;
            var feedback = new FruitSliceFeedback(
                kind, SliceSource.Tactical, position, Vector2.right, Vector2.down * 6f,
                0.95f * scale, scale, blastRadius, 0f, 0, Rules.ComboCount, GetMelonSprite(kind), 6f);
            Feedback?.BeginSlice(feedback, GetSplats(kind));
            SliceImpact impact = BlastAndCollect(kind, position, blastRadius, damage);
            NotifySlice(feedback, impact);
        }

        public bool TryLaunchOrbitalStrike()
        {
            if (!Running || ControlsBlocked || !Rules.Has(FruitUpgrade.OrbitalStrike)) return false;
            if (OrbitalRemaining > 0f || OrbitalInFlight) return false;

            var go = new GameObject("轨道炮：核弹西瓜");
            go.transform.SetParent(transform, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = GetMelonSprite(MelonKind.Doom);
            sr.sortingLayerName = "bullet11";
            sr.sortingOrder = 40;

            float w = sr.sprite != null ? Mathf.Max(0.01f, sr.sprite.bounds.size.x) : 1f;
            float s = 4.4f / w;
            go.transform.localScale = new Vector3(s, s, 1f);
            go.transform.position = new Vector3(Bounds.center.x, Bounds.yMax + 8f, 0f);

            orbitalShell = go.transform;
            orbitalTrail = MakeOrbitalLine("轨道炮尾焰", false, 0.25f, new Color(1f, 0.85f, 0.35f, 0.8f));
            orbitalMarker = MakeOrbitalLine("轨道炮落点", true, 0.06f, new Color(1f, 0.8f, 0.3f, 0.7f));
            orbitalMarker.positionCount = 48;
            for (int i = 0; i < 48; i++)
            {
                float a = Mathf.PI * 2f * i / 48f;
                orbitalMarker.SetPosition(i, new Vector3(Bounds.center.x + Mathf.Cos(a) * 3f, Bounds.center.y + Mathf.Sin(a) * 1.5f, 0f));
            }

            orbitalAge = 0f;
            nextOrbitalTime = gameTime + OrbitalCooldown;
            return true;
        }

        private LineRenderer MakeOrbitalLine(string name, bool loop, float width, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var lr = go.AddComponent<LineRenderer>();
            lr.useWorldSpace = true;
            lr.loop = loop;
            lr.positionCount = 2;
            lr.startWidth = width;
            lr.endWidth = loop ? width : width * 0.2f;
            lr.startColor = lr.endColor = color;
            lr.sortingLayerName = "bullet11";
            lr.sortingOrder = 39;
            lr.sharedMaterial = BladeMaterial ?? new Material(Shader.Find("Sprites/Default"));
            return lr;
        }

        private void TickOrbital(float deltaTime)
        {
            if (orbitalShell == null) return;
            orbitalAge += deltaTime;
            float t = Mathf.Clamp01(orbitalAge / OrbitalFallSeconds);
            Vector2 start = new Vector2(Bounds.center.x, Bounds.yMax + 8f);
            Vector2 target = Bounds.center;
            Vector2 pos = Vector2.Lerp(start, target, t * t);
            orbitalShell.position = new Vector3(pos.x, pos.y, 0f);
            orbitalShell.rotation = Quaternion.Euler(0f, 0f, orbitalAge * 360f - 15f);

            if (orbitalTrail != null)
            {
                orbitalTrail.SetPosition(0, pos);
                orbitalTrail.SetPosition(1, pos + Vector2.up * 3f);
            }

            if (t >= 1f)
            {
                CancelOrbital();
                OrbitalStrikesLanded++;
                ParticleManager.Instance?.SetParticle((int)ParticleType.Doom, Bounds.center, 2);
                BlastAndCollect(MelonKind.Doom, Bounds.center, 40f, OrbitalDamage);
            }
        }

        public void ReadyOrbitalStrike() => nextOrbitalTime = gameTime;
        private static bool TextInputFocused() => false;

        private void CancelOrbital()
        {
            if (orbitalShell != null) Destroy(orbitalShell.gameObject);
            if (orbitalTrail != null) Destroy(orbitalTrail.gameObject);
            if (orbitalMarker != null) Destroy(orbitalMarker.gameObject);
            orbitalShell = null;
            orbitalTrail = null;
            orbitalMarker = null;
        }

        private void CancelPrecisionProjectiles()
        {
            for (int i = tacticalProjectiles.Count - 1; i >= 0; i--)
                tacticalProjectiles[i]?.Cancel();
            tacticalProjectiles.Clear();
        }

        private void ClearTacticalProjectiles() => CancelPrecisionProjectiles();

        public bool TryGetAutoBladeAim(Vector2 from, out Vector2 aim)
        {
            MelonFlight best = null;
            float bestDist = float.MaxValue;
            for (int i = 0; i < fruits.Count; i++)
            {
                MelonFlight f = fruits[i];
                if (f == null || !f.CanSlice(gameTime)) continue;
                float d = Vector2.SqrMagnitude(f.Position - from);
                if (d < bestDist)
                {
                    bestDist = d;
                    best = f;
                }
            }
            if (best != null)
            {
                aim = best.Position + best.Velocity * 0.08f;
                return true;
            }
            aim = default;
            return false;
        }

        private void ShowUpgrades()
        {
            if (Board == null || Board.over || choosing) return;
            if (UIResourcesLoader.Push<MultipleChoiceMenu>(UIType.MultipleChoiceMenu, out var menu) == null || menu == null)
                return;

            choosing = true;
            PauseForChoice();
            menu.RegisterWindow(UpgradeChoiceCount);
            menu.SetCancelable(true, true);
            menu.actionOnExit += () => choosing = false;
            menu.actionOnRefresh += () =>
            {
                if (!choosing || Rules.RefreshCount <= 0) return;
                Rules.RefreshCount--;
                menu.ClearOptions();
                PopulateUpgradeOptions(menu);
                UpdateRefreshButton(menu);
            };
            PopulateUpgradeOptions(menu);
            UpdateRefreshButton(menu);
        }

        private static void PauseForChoice()
        {
            GameAPP.theGameStatus = (int)GameAPP.GameStatus.Pause;
            Time.timeScale = 0f;
        }

        private void UpdateRefreshButton(MultipleChoiceMenu menu)
        {
            menu.SetRefreshable(true, Rules.RefreshCount);
            var label = menu.refreshButton != null ? menu.refreshButton.GetComponentInChildren<TextMeshProUGUI>(true) : null;
            if (label != null) label.text = $"刷新（{Rules.RefreshCount}）";
        }

        private void PopulateUpgradeOptions(MultipleChoiceMenu menu)
        {
            var candidates = new List<Action>();
            AddScaled(menu, FruitUpgrade.Power, "力量", q => $"西瓜伤害 +{(int)(30 * FruitNinjaRules.QualityMultiplier(q))}%", MelonKind.Normal, candidates);
            AddScaled(menu, FruitUpgrade.Speed, "速度", q => $"抛瓜间隔更快 (+{(int)(20 * FruitNinjaRules.QualityMultiplier(q))}%)", MelonKind.Normal, candidates);
            AddScaled(menu, FruitUpgrade.Quantity, "数量", q => $"每次多抛 {FruitNinjaRules.QualityMultiplier(q)} 个西瓜", MelonKind.Normal, candidates);
            AddScaled(menu, FruitUpgrade.BigBlade, "大刀", q => $"刀光判定半径 +{30 * FruitNinjaRules.QualityMultiplier(q)}%", MelonKind.Normal, candidates);
            AddScaled(menu, FruitUpgrade.LingeringBlade, "延迟刀", q => $"刀光残影持续 +{0.25f * FruitNinjaRules.QualityMultiplier(q):0.00}s", MelonKind.Normal, candidates);
            AddScaled(menu, FruitUpgrade.AutoBlade, "自动刀", _ => "增加一把自动追瓜飞刀", MelonKind.Normal, candidates);
            AddScaled(menu, FruitUpgrade.Luck, "幸运", q => $"词条高品质概率提升 (+{0.2f * FruitNinjaRules.QualityMultiplier(q):0.0})", MelonKind.Gold, candidates);
            AddScaled(menu, FruitUpgrade.Investment, "合理投资", q => $"获得 {FruitNinjaRules.QualityMultiplier(q)} 次词条刷新次数", MelonKind.Gold, candidates);
            AddScaled(menu, FruitUpgrade.BigMelon, "巨型西瓜", _ => "西瓜体积与爆炸范围 +15%", MelonKind.Normal, candidates);
            AddScaled(menu, FruitUpgrade.SplitMelon, "分裂瓜", _ => "切开西瓜后向两侧额外分裂出子西瓜", MelonKind.Normal, candidates);
            AddScaled(menu, FruitUpgrade.Rebound, "回弹", _ => "切开西瓜有 10% 概率重新弹起", MelonKind.Normal, candidates);

            AddDirection(menu, FruitUpgrade.LeftLaunch, "左侧来瓜", "左侧", 0.2f, candidates);
            AddDirection(menu, FruitUpgrade.RightLaunch, "右侧来瓜", "右侧", 0.2f, candidates);
            AddDirection(menu, FruitUpgrade.TopLaunch, "天降西瓜", "上方", 0.18f, candidates);

            AddUnlock(menu, FruitUpgrade.IceUnlock, MelonKind.Ice, "获得冰瓜", "解锁冰冻西瓜，冻结减速范围内僵尸", candidates);
            AddUnlock(menu, FruitUpgrade.FireUnlock, MelonKind.Fire, "获得火瓜", "解锁烈火西瓜，灼烧并融化冰冻", candidates);
            AddUnlock(menu, FruitUpgrade.IronUnlock, MelonKind.Iron, "获得铁瓜", "解锁重铁西瓜，双倍伤害与更宽范围", candidates);
            AddUnlock(menu, FruitUpgrade.HypnoUnlock, MelonKind.Hypno, "获得魅惑瓜", "解锁魅惑西瓜，概率召唤魅惑僵尸助战", candidates);
            AddUnlock(menu, FruitUpgrade.GoldUnlock, MelonKind.Gold, "获得金瓜", "解锁黄金西瓜，触发毁灭金雨", candidates);
            AddUnlock(menu, FruitUpgrade.DoomUnlock, MelonKind.Doom, "获得毁灭瓜", "解锁毁灭西瓜，爆炸引发连环核爆", candidates);
            AddUnlock(menu, FruitUpgrade.GarlicUnlock, MelonKind.Garlic, "获得蒜瓜", "解锁毒蒜西瓜，叠加蒜毒易伤", candidates);

            AddSpecial(menu, MelonKind.Ice, FruitUpgrade.IcePower, FruitUpgrade.IceMutation, "冰瓜专属", "冰瓜冻结值 +30", "绝对零度", "冰瓜直接彻底冰封范围僵尸", candidates);
            AddSpecial(menu, MelonKind.Fire, FruitUpgrade.FirePower, FruitUpgrade.FireMutation, "火瓜专属", "火瓜爆炸倍率提高", "浴火再生", "切开火瓜后原地再次弹射一枚火瓜", candidates);
            AddSpecial(menu, MelonKind.Iron, FruitUpgrade.IronPower, FruitUpgrade.IronMutation, "铁瓜专属", "铁瓜体积与范围 +30%", "摧甲重击", "铁瓜直接穿透并无视僵尸防具", candidates);
            AddSpecial(menu, MelonKind.Hypno, FruitUpgrade.HypnoPower, FruitUpgrade.HypnoMutation, "魅惑瓜专属", "魅惑召唤物生命与攻击大幅提升", "黑橄榄援军", "魅惑瓜召唤的援军全部变为黑橄榄僵尸", candidates);
            AddSpecial(menu, MelonKind.Gold, FruitUpgrade.GoldPower, FruitUpgrade.GoldMutation, "金瓜专属", "金雨触发概率 +5%", "金雨追猎", "金雨将直接锁定场上最高血量僵尸坠落", candidates);
            AddSpecial(menu, MelonKind.Doom, FruitUpgrade.DoomPower, FruitUpgrade.DoomMutation, "毁灭瓜专属", "毁灭瓜爆炸次数 +1", "终焉连爆", "毁灭瓜每次爆炸覆盖全屏僵尸", candidates);
            AddSpecial(menu, MelonKind.Garlic, FruitUpgrade.GarlicPower, FruitUpgrade.GarlicMutation, "蒜瓜专属", "蒜毒增伤幅度提高", "三重蒜毒", "蒜瓜一次直接施加 3 层蒜毒效果", candidates);

            AddTactic(menu, FruitUpgrade.NutGuard, "战术：坚果护体", "在场内生成坚果保镖，切瓜可为坚果回血", "Port41/Plants_W7/MelonNut/MelonNutPreview", MelonKind.Iron, candidates);
            AddTactic(menu, FruitUpgrade.PrecisionStrike, "战术：精准打击", "自动发射小西瓜炮弹追踪点击/触摸位置", "Port41/Plants_W8/PeaMelon/PeaMelonpreview", MelonKind.Normal, candidates);
            AddTactic(menu, FruitUpgrade.OrbitalStrike, "战术：轨道炮打击", "按 1 或点击右下角按钮召唤毁灭核弹西瓜打击全场", null, MelonKind.Doom, candidates);

            for (int i = candidates.Count - 1; i > 0; i--)
            {
                int swap = UnityEngine.Random.Range(0, i + 1);
                Action tmp = candidates[i];
                candidates[i] = candidates[swap];
                candidates[swap] = tmp;
            }
            for (int i = 0; i < Math.Min(candidates.Count, UpgradeChoiceCount); i++)
                candidates[i].Invoke();
        }

        private bool OfferUpgrade(FruitUpgrade upgrade, float baseChance)
        {
            return Rules.CanPick(upgrade) && UnityEngine.Random.value < baseChance * Rules.LuckyMultiplier;
        }

        private void AddTactic(MultipleChoiceMenu menu, FruitUpgrade upgrade, string title, string description, string previewPath, MelonKind fallback, List<Action> pool)
        {
            if (!OfferUpgrade(upgrade, FruitNinjaRules.SpecialOfferChance)) return;
            pool.Add(() =>
            {
                Sprite s = !string.IsNullOrEmpty(previewPath) ? LoadBulletSprite(previewPath) : null;
                menu.RegisterOption(title, description, () => ApplyUpgrade(upgrade, Quality.gold), (PlantType)254, (ZombieType)(-1), Quality.gold, true, s ?? GetMelonSprite(fallback));
            });
        }

        private void AddScaled(MultipleChoiceMenu menu, FruitUpgrade upgrade, string title, Func<Quality, string> description, MelonKind icon, List<Action> pool)
        {
            if (!Rules.CanPick(upgrade)) return;
            pool.Add(() =>
            {
                Quality q = Rules.RollQuality(UnityEngine.Random.value);
                AddOption(menu, upgrade, title, description(q), q, icon);
            });
        }

        private void AddDirection(MultipleChoiceMenu menu, FruitUpgrade upgrade, string title, string side, float chance, List<Action> pool)
        {
            if (!OfferUpgrade(upgrade, chance)) return;
            pool.Add(() => AddOption(menu, upgrade, title, $"追加{side}抛瓜轨迹", Quality.Default, MelonKind.Normal));
        }

        private void AddSpecial(MultipleChoiceMenu menu, MelonKind kind, FruitUpgrade power, FruitUpgrade mutation, string powerTitle, string powerText, string mutationTitle, string mutationText, List<Action> pool)
        {
            if (OfferUpgrade(power, 0.35f))
                pool.Add(() => AddOption(menu, power, powerTitle, powerText, Quality.silver, kind));
            if (OfferUpgrade(mutation, 0.05f))
                pool.Add(() => AddOption(menu, mutation, mutationTitle, mutationText, Quality.diamond, kind));
        }

        private void AddUnlock(MultipleChoiceMenu menu, FruitUpgrade upgrade, MelonKind kind, string title, string description, List<Action> pool)
        {
            if (!OfferUpgrade(upgrade, FruitNinjaRules.SpecialOfferChance)) return;
            pool.Add(() => AddOption(menu, upgrade, title, description, Quality.gold, kind));
        }

        private void AddOption(MultipleChoiceMenu menu, FruitUpgrade upgrade, string title, string text, Quality quality, MelonKind icon)
        {
            menu.RegisterOption(title, text, () => ApplyUpgrade(upgrade, quality), (PlantType)254, (ZombieType)(-1), quality, true, GetMelonSprite(icon));
        }

        public bool ApplyUpgrade(FruitUpgrade upgrade, Quality quality)
        {
            if (!Rules.Pick(upgrade, quality)) return false;
            SyncAfterRuleChange();
            return true;
        }

        public bool SetUpgradeLevel(FruitUpgrade upgrade, int level, Quality quality = Quality.Default)
        {
            if (!Rules.SetUpgradeLevel(upgrade, level, quality)) return false;
            SyncAfterRuleChange();
            return true;
        }

        private void SyncAfterRuleChange()
        {
            SyncAutoBlades();
            SyncTactics();
            if (travelData != null)
            {
                float targetAmp = Rules.FireAmplification;
                if (Mathf.Abs(targetAmp - appliedFireAmplification) > 0.001f)
                {
                    travelData.jalaMore += (targetAmp - appliedFireAmplification);
                    appliedFireAmplification = targetAmp;
                }
            }
            if (!hadOrbital && Rules.Has(FruitUpgrade.OrbitalStrike))
            {
                hadOrbital = true;
                nextOrbitalTime = gameTime;
            }
        }

        private void SyncAutoBlades()
        {
            int desired = Rules.AutoBladeCount;
            int current = 0;
            for (int i = 0; i < blades.Count; i++)
            {
                if (blades[i] != null && blades[i].Automatic) current++;
            }
            while (current < desired)
            {
                AddBlade(true);
                current++;
            }
        }
    }
}
