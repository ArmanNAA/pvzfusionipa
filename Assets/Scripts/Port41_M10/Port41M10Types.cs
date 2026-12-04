using Cysharp.Threading.Tasks;
using System;
using System.Collections.Generic;
using UnityEngine;

public enum ParticleType
{
    PeaSplat = 0,
    Dirt = 1,
    BombCloud = 2,
    SunBombCloud = 3,
    CherrySplat = 4,
    NutPartical = 5,
    CherryNutPartical = 6,
    NutSplat = 7,
    PotaoExplode = 8,
    PotatoRise = 9,
    GreenCherrySplat = 10,
    RandomCloud = 11,
    ZombieBlockSplat = 12,
    PurpleNutDust = 13,
    BombCloudSmall = 14,
    PotatoSplat = 15,
    Health = 16,
    PuffSplat = 17,
    IronPeaSplat = 18,
    Fume = 19,
    MindControl = 20,
    FumeColorful = 21,
    FumeColorful2 = 22,
    Star = 23,
    SnowPeaSplat = 24,
    Doom = 25,
    PuffBlackSplat = 26,
    DoomSplat = 27,
    IceDoomSplat = 28,
    IceDoom = 29,
    FumeIce = 30,
    FumeDoom = 31,
    WaterSplats = 32,
    Fire = 33,
    MachineExplode = 34,
    FireFree = 35,
    MachineExplodeRed = 36,
    Gloom = 37,
    GloomFire = 38,
    GloomIce = 39,
    LanternShine = 40,
    BombKirov = 41,
    BombJackbox = 42,
    LanternLaser = 43,
    StarSplat = 44,
    PickaxeStarSplat = 45,
    MagnetStarSplat = 46,
    JackboxStarSplat = 47,
    MagnetLight = 48,
    BombStarCloud = 49,
    UltimateStarSplat = 50,
    UltimateStarCloud = 51,
    SuperGloom = 52,
    LightningArcExplosion = 53,
    MachineExplodeBrown = 54,
    MelonSplat = 55,
    WinterMelonSplat = 56,
    Splat_white = 57,
    Splat_white_big = 58,
    CannonSplat = 59,
    MelonSplat_kernal = 60,
    MelonSplat_butter = 61,
    PrizeSplat = 62,
    BallFire = 63,
    BallIce = 64,
    ZumaSplat = 65,
    CannonMelonSplat = 66,
    SilverCoinSplat = 67,
    SmallCannonSplat = 68,
    SuperKillEffect = 69,
    MelonSplat_silver = 70,
    MelonSplat_gold = 71,
    Flame = 72,
    JalaedCloudSmall = 73,
    MelonSplat_fire = 74,
    BossExplosion = 75,
    SummonFireBall = 76,
    SummonIceBall = 77,
    GarlicCloud = 78,
    Fume_magnet = 79,
    Fume_iron = 80,
    Fume_helmet = 81,
    Fume_garlic = 82,
    SteelPeaSplat = 83,
    Splat_sun = 84,
    IceBallExplode = 85,
    Doom_solar = 86,
    ElectricSplat = 87,
    LanternCloud = 88,
    Fume_fire = 89,
    EmberedCloudSmall = 90,
    AttackEnergy = 91,
    DirtSplat = 92,
    BombCloud_vision = 93,
    FireOcean = 94,
    Pow = 95,
    ShootCloud = 96,
    ProtalPeaSplat = 97,
    ProtalGlow = 98,
    HypnoEmperorSkinCloud = 99,
    BombCloud_blue = 100,
    DirtSplat2 = 101,
    BrownCloud_small = 102,
    FastShoot = 103,
    DirtSplat3 = 104,
    BombCloud_vision_doom = 105,
    PointsSplat = 106,
    BombCloud_Darkgreen = 107,
    BombCloud_vision_water = 108,
    BambooDeath = 109,
    ShootFire = 110,
    SmallMelonSplat = 111,
    MelonSplat_hypno = 112,
    BombCloud_vision_pea = 113,
    HypnoPeaSplat = 114,
    Fume_long = 115,
    LightRedSplat = 116,
    BombCloud_sun = 117,
    BombCloud_vision_glow = 118,
    GraveSplat = 119,
    Fade = 120,
    BombCloud_black = 121,
    BigWaterSplats = 122,
    MelonSplat_magnet = 123,
    MelonSplat_iron = 124,
    MelonSplat_portal = 125,
    RandomCloud_small = 126,
    BombCloudSmall_vision = 127,
    FireCloud = 128,
    BombCloud_vison_blue = 129,
    FreeFume = 130,
    BombCloud_vision_light = 131,
    Shield = 132,
    Fume_potato = 133,
    LavaSplats = 134,
    LavaBigExplosion = 135,
    LavaPreExplode = 136,
    ShockWave = 137,
    Shield_obsidian = 138,
    Shield_machineNut = 139,
    Shield_dark = 140,
    DeathMineExplode = 141,
    Fume_torch = 142,
    IceDoomSplat_poison = 143,
    Fume_cactus = 144,
    IceTrap = 145,
    Perfect = 146,
    Great = 147,
    Good = 148,
    PotaoExplode_ice = 149,
    BombCloud_purple = 150,
    BombCloud_purple_small = 151,
    IronPeaSplat_curse = 152,
    Fume_cherry = 153,
    SteelPeaSplat_fire = 154,
    TemperExplode = 155,
    BigChomp = 156,
    ZombieNutSplat = 157,
    Fume_caltrop = 158,
    Fume_fire_zombie = 159,
    ShockWave_small = 160,
    Fume_green = 161,
    Fume_zombie = 162,
    LostSplat = 163,
    LostSplat_big = 164,
    Dizziness = 165,
    LichenAttack = 166,
    BombCloud_white = 167,
    PuffSplat_green = 168,
    Fume_squash = 169,
    IceImpact = 170,
    BombCloud_white_poison = 171,
    WhiteBombCloud = 172,
    BombCloud_vision_hole = 173,
    Doom_yellow = 174,
    Doom_ultiHypno = 175,
    Doom_portal = 176,
    Doom_fire = 177,
    Doom_nuclear = 178,
    Doom_nuclear2 = 179,
    Doom_fire_big = 180,
    Doom_portal_big = 181,
    IceDoom_big = 182,
    Miasma = 183,
    Miasma2 = 184,
    Doom_shader = 185,
    External = -1,
}

public enum GridItemType
{
    CraterDay = 0,
    CraterNight = 1,
    Ladder = 3,
    ScaryPot = 4,
    ScaryPot_plant = 5,
    ScaryPot_zombie = 6,
    Grave = 7,
    IceBlock = 8,
    ScaryPot_hypnoZombie = 9,
    ScaryPot_obsidian = 10,
    ScaryPot_gold = 11,
    ScaryPot_red = 12
}

public enum MowerType
{
    LawnMower = 0,
    PoolMower = 1,
    Cleaner = 2,
    SolarMower = 4,
    LunarMower = 5
}

public enum GraveType
{
    Default = 0,
    Sunflower = 1,
    Sunshroom = 2
}

public enum SoundType
{
    Splat = 0,
    Splat2 = 1,
    Splat3 = 2,
    Throw = 3,
    Throw2 = 4,
    ZombieFalling1 = 5,
    ZombieFalling2 = 6,
    LimbsPop = 7,
    Chomp = 8,
    Chomp2 = 9,
    ChompSoft = 10,
    Gulp = 11,
    PlasticHit = 12,
    PlasticHit2 = 13,
    ShieldHit = 14,
    ShieldHit2 = 15,
    Points = 16,
    Coin = 17,
    Tap = 19,
    Tap2 = 20,
    Shovel = 21,
    Plant = 22,
    Plant2 = 23,
    PlantWater = 24,
    SeedLift = 25,
    Buzzer = 26,
    Bleep = 27,
    GraveButton = 28,
    ButtonClick = 29,
    Pause = 30,
    ReadySetPlant = 31,
    HugeWave = 32,
    FinalWave = 33,
    Awooga = 34,
    Siren = 35,
    LightFill = 37,
    RollIn = 38,
    ReverseExplosion = 39,
    CherryBomb = 40,
    DoomShroom = 41,
    Jalapeno = 42,
    Explosion = 43,
    NewspaperRip = 44,
    NewspaperRargh = 45,
    NewspaperRargh2 = 46,
    PotatoMine = 47,
    DirtRise = 48,
    BigChomp = 49,
    GrassStep = 50,
    PoleVault = 51,
    LoseMusic = 52,
    Bowling = 53,
    BowlingImpact = 54,
    BowlingImpact2 = 55,
    PlantGrow = 56,
    Puff = 57,
    Fume = 58,
    Ignite = 59,
    Ignite2 = 60,
    FirePea = 61,
    Floop = 62,
    MindControlled = 63,
    Bonk = 64,
    Fertilizer = 65,
    Prize = 66,
    Frozen = 67,
    SnowPeaSparkles = 68,
    Dancer = 69,
    SmallDoom = 70,
    SquashHmm = 72,
    SquashHmm2 = 73,
    GargantuarThump = 74,
    ZombieSplash = 75,
    Zamboni = 76,
    BalloonPop = 77,
    DolphinAppears = 78,
    DolphinBeforeJumping = 79,
    CattailHit = 80,
    CattailPlant1 = 81,
    CattailPlant2 = 82,
    MagnetShroom = 83,
    WinMusic = 84,
    Pattern = 85,
    BalloonInflate = 86,
    Blover = 87,
    Digger = 88,
    JackintheBox = 89,
    JackSurprise = 90,
    JackSurprise2 = 91,
    KirovReproting = 92,
    Swing = 93,
    WakeUp = 94,
    Portal = 95,
    Lighting = 96,
    MoneyFalls = 97,
    KernelPult = 98,
    KernelPult2 = 99,
    Butter = 100,
    Basketball = 101,
    Yuck = 102,
    Yuck2 = 103,
    MelonImpact = 104,
    MelonImpact2 = 105,
    Boing = 106,
    CobLaunch = 107,
    Shoop = 108,
    PogoZombie = 109,
    Imp = 110,
    Imp2 = 111,
    GargantuarDeath = 112,
    Watering = 113,
    Ceramic = 114,
    BugSpray = 115,
    Phonograph = 116,
    Chime = 117,
    RVthrow = 120,
    Diamond = 125,
    VaseBreaking = 126,
    LaserCharge = 127,
    Laser = 128,
    SnowShield = 129,
    SnowShield2 = 130,
    SnowShield3 = 131,
    GraveBusterChomp = 132,
    Sword = 133,
    ExplodeSword = 134,
    BigSniper = 135,
    LawnMower = 136,
    PoolCleaner = 137,
    Knife = 138,
    WaterBomb = 139,
    DoomSniperShoot = 140,
    HorseHit = 141,
    HorseDie = 142,
    Bubble = 143,
    LaserLong = 144,
    CannonShoot = 145,
    bungee_scream1 = 146,
    bungee_scream2 = 147,
    bungee_scream3 = 148,
    hydraulic = 149,
    hydraulic_short = 150,
    bossboulderattack = 151,
    HypnoCattail1 = 152,
    HypnoCattail2 = 153,
    HypnoCattail3 = 154,
    ThunderLightning = 155,
    DragonFlameShoot = 156
}

public enum MusicType
{
    MainMenu = 0,
    SelectCard = 1,
    Day = 2,
    Day_drum = 3,
    Night = 4,
    Night_drum = 5,
    Pool = 6,
    Pool_drum = 7,
    Fog = 8,
    Fog_drum = 9,
    Roof = 10,
    Roof_drum = 11,
    Roof_pre = 12,
    Loon = 13,
    UltimateBattle = 14,
    IZ = 15,
    Garden = 16,
    Boss = 17,
    Boss2 = 18,
    Snow = 19,
    Snow_drum = 20,
    Snow_boss = 21,
    RoofPool = 22,
    RoofPool_drum = 23,
    NightSnow = 24,
    NightSnow_drum = 25,
    HorseBoss = 26,
    SeaBoss = 27,
    BossJacksonDriver = 28
}

public enum Team
{
    Player = 0,
    AI = 1
}

public enum DamageType
{
    Normal = 0,
    NormalAll = 1,
    Ice = 2,
    IceAll = 3,
    Shieldless = 4,
    IceShieldless = 5,
    RealDamage = 6,
    Explode = 10,
    Squash = 11,
    Carred = 12,
    Hammer = 13,
    MaxDamage = 14,
    CherryExplode = 15,
    JackboxExplode = 16,
    UltimateTallNutAll = 17,
    DoomExplode = 18,
    UltimateBamboo = 19,
    Crash = 20,
    Curse = 21,
    PhysicalCherryExplode = 22
}

public interface IDamageMaker
{
    Team Team { get; set; }
    bool CanAttack(IDamageable target);
}

public interface IDamageable
{
    int Row { get; }
    Team Team { get; set; }
    void TakeDamage(int value, IDamageMaker damageFrom, DamageType damageType = DamageType.Normal, int reportType = -1, bool fix = false);
}

public interface IEffect
{
    void Main();
    void OnFixedUpdate();
    void OnUpdate();
}

[Serializable]
public class BrainManager
{
    public Board board;

    public List<Brain> brains = new List<Brain>();
    public int winRoad;

    public void SetBrain(int row)
    {
        var b = board != null ? board : Board.Instance;
        if (b == null) return;
        float x = Lawnf.GetBoxXFromColumn(-1);
        float y = Mouse.Instance != null ? Mouse.Instance.GetLandY(x, row) : Lawnf.GetBoxYFromRow(row);
        GameObject prefab = Resources.Load<GameObject>("griditem/Brain");
        GameObject go = prefab != null ? UnityEngine.Object.Instantiate(prefab, b.transform) : new GameObject($"Brain_{row}");
        if (prefab == null) go.transform.SetParent(b.transform, false);
        go.name = $"Brain_{row}";
        go.transform.position = new Vector3(x, y, 0f);
        var sr = go.GetComponentInChildren<SpriteRenderer>();
        if (sr == null)
        {
            sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = Resources.Load<Sprite>("image/brain");
            sr.sortingOrder = 1;
        }
        var col = go.GetComponent<BoxCollider2D>();
        if (col == null)
        {
            col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(0.8f, 0.8f);
        }
        if (!go.TryGetComponent<Brain>(out var brain))
            brain = go.AddComponent<Brain>();
        brain.theRow = row;
        brain.board = b;
        brain.brainManager = this;
        brains.Add(brain);
    }

    public void SetBrains()
    {
        foreach (var br in new List<Brain>(brains))
        {
            if (br != null && br.gameObject != null) UnityEngine.Object.Destroy(br.gameObject);
        }
        brains.Clear();
        var b = board != null ? board : Board.Instance;
        int rows = b != null ? Mathf.Max(1, b.roadNum) : 5;
        for (int r = 0; r < rows; r++) SetBrain(r);
    }

    public void Win()
    {
        UIResourcesLoader.PopAll();
        foreach (var br in brains)
        {
            if (br != null && br.gameObject != null) UnityEngine.Object.Destroy(br.gameObject);
        }
        brains.Clear();
        UIMgr.EVEAuto(winRoad);
    }
}

public class BrickBall : MonoBehaviour, IDamageMaker
{
    public int thePlantType;
    public Transform paddle;
    public Rigidbody2D rb;
    public float speed = 10f;
    public bool isLaunched;
    public Team Team { get; set; }
    public bool CanAttack(IDamageable target) => target != null && target.Team != Team;

    private void Awake()
    {
        if (rb == null) rb = GetComponent<Rigidbody2D>();
        if (rb != null)
        {
            rb.gravityScale = 0f;
            rb.isKinematic = true;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        }
    }

    public void Die()
    {
        var launcher = paddle != null ? paddle.GetComponent<BallLauncher>() : null;
        if (launcher != null && launcher.balls != null)
            launcher.balls.Remove(this);
        if (gameObject != null) Destroy(gameObject);
    }

    private void FixedUpdate()
    {
        if (rb == null || GameAPP.theGameStatus != (int)GameAPP.GameStatus.InGame) return;
        Vector2 velocity = rb.velocity;
        rb.angularVelocity = velocity.x < 0f ? 180f : -180f;
        if (!isLaunched) return;

        velocity = velocity.sqrMagnitude > 0.0000000001f ? velocity.normalized * speed : Vector2.right * speed;
        if (Mathf.Abs(velocity.x) < 1f) velocity.x = velocity.x < 0f ? -1f : 1f;
        rb.velocity = velocity;
        if (paddle != null && transform.position.x < paddle.position.x) Die();
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (collision?.rigidbody == null || !collision.rigidbody.TryGetComponent<Grave>(out var grave)) return;
        grave.TakeDamage(500);
        GameAPP.PlaySound(UnityEngine.Random.Range((int)SoundType.BowlingImpact, (int)SoundType.BowlingImpact2 + 1));
        ScreenShake.TriggerShake(0.02f);
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (!isLaunched || rb == null || rb.velocity.sqrMagnitude < 1e-10f || collision == null
            || !collision.TryGetComponent<Zombie>(out var zombie) || zombie.theStatus == 1 || zombie.isMindControlled)
            return;

        switch (thePlantType)
        {
            case (int)MixData.PlantType.CherryNut:
                Board.Instance?.boardAction?.CreateCherryExplode(transform.position, zombie.theZombieRow,
                    CherryBombType.Bullet, 500);
                break;
            case (int)MixData.PlantType.IceNut:
                zombie.SetFreeze(2f);
                zombie.SetCold(10f);
                break;
            default:
                if (thePlantType == (int)MixData.PlantType.HypnoNut)
                {
                    var duplicate = CreateZombie.Instance?.SetZombieWithMindControl(0, zombie.theZombieRow,
                        zombie.theZombieType, zombie.transform.position.x);
                    if (duplicate != null && duplicate.TryGetComponent<Zombie>(out var ally))
                        Lawnf.SetZombieHealth(ally, 0.25f);
                }
                else if (thePlantType == (int)MixData.PlantType.SunNut)
                    CreateItem.Instance?.SetCoin(0, 0, (int)ItemType.LittleSun, 0, transform.position);

                zombie.TakeDamage((int)DamageType.Shieldless, 500);
                break;
        }

        GameAPP.PlaySound(UnityEngine.Random.Range((int)SoundType.BowlingImpact, (int)SoundType.BowlingImpact2 + 1));
        ScreenShake.TriggerShake(0.02f);
        Vector2 normal = (rb.position - collision.ClosestPoint(transform.position)).normalized;
        rb.velocity = normal * speed;
    }
}


namespace RhythmGame
{
    public enum NoteType
    {
        Tap = 0,
        Hold = 1
    }

    public enum JudgeResult
    {
        Miss = 0,
        Good = 1,
        Great = 2,
        Perfect = 3
    }

    [Serializable]
    public class NoteData
    {
        public float time;
        public int track;
        public NoteType type;
        public bool spawned;
        public float endTime;
    }

    [Serializable]
    public class RhythmLevelData
    {
        public global::MusicType musicType = global::MusicType.Loon;
        public string musicName = "song";
        public float fallTime = 1f;
        public float bpm = 160f;
        public float audioOffset;
        public List<NoteData> notes = new List<NoteData>();
    }

    [Serializable]
    public class ComboManager
    {
        public int currentCombo;
        public int maxCombo;
        public int perfectCount;
        public int greatCount;
        public int goodCount;
        public int missCount;
    }

    public class FallingNote : MonoBehaviour
    {
    private GameObject holdBar;
    private GameObject holdTail;
    private float fallTime = 1.5f;
    private float targetY = -3.5f;
    private float startY = 4.5f;
    private bool isHolding;
    private bool finished;

        public NoteData data;
        public int trackIndex;
    
        private void CreateHoldBar()
        {
            if (data == null || data.type != NoteType.Hold) return;
            CreateHoldBarDynamic();
            if (holdBar != null)
            {
                holdBar.name = "HoldBar";
                holdBar.transform.SetParent(transform, false);
                holdBar.transform.localScale = new Vector3(0.35f, 1.5f, 1f);
                holdBar.transform.localPosition = new Vector3(0f, 0.75f, 0f);
            }
        }

        private void CreateHoldBarDynamic()
        {
            if (holdBar != null) return;
            holdBar = GameObject.CreatePrimitive(PrimitiveType.Quad);
            holdBar.name = "HoldBarDynamic";
            holdBar.transform.SetParent(transform, false);
            var col = holdBar.GetComponent<Collider>();
            if (col != null) UnityEngine.Object.Destroy(col);
            var rend = holdBar.GetComponent<Renderer>();
            if (rend != null) rend.material.color = new Color(0.35f, 0.85f, 1f, 0.75f);
        }

        private void CreateHoldTail()
        {
            if (data == null || data.type != NoteType.Hold) return;
            if (holdTail == null)
            {
                holdTail = GameObject.CreatePrimitive(PrimitiveType.Quad);
                holdTail.name = "HoldTail";
                holdTail.transform.SetParent(transform, false);
                var col = holdTail.GetComponent<Collider>();
                if (col != null) UnityEngine.Object.Destroy(col);
            }
            holdTail.transform.localPosition = new Vector3(0f, 1.5f, 0f);
        }

        private void HideNote()
        {
            if (finished) return;
            finished = true;
            if (holdBar != null) UnityEngine.Object.Destroy(holdBar);
            if (holdTail != null) UnityEngine.Object.Destroy(holdTail);
            var mgr = RhythmGameManager.Instance;
            if (mgr != null && trackIndex >= 0 && trackIndex < mgr.tracks.Count && mgr.tracks[trackIndex] != null)
                mgr.tracks[trackIndex].RemoveNote(this);
            if (Board.Instance != null && Board.Instance.boardVicotry != null && mgr != null && mgr.comboManager != null && mgr.comboManager.maxCombo >= 50)
                Board.Instance.boardVicotry.Win();
            UnityEngine.Object.Destroy(gameObject);
        }

        public void Initialize(NoteData noteData, float notePreTime, float targetYPos)
        {
            data = noteData;
            fallTime = Mathf.Max(0.2f, notePreTime > 0f ? notePreTime : 1.5f);
            targetY = targetYPos;
            startY = transform.position.y;
            finished = false;
            isHolding = false;
            if (data != null && data.type == NoteType.Hold)
            {
                CreateHoldBar();
                CreateHoldTail();
                InitializeHoldBarLength();
            }
        }

        private void InitializeHoldBarLength()
        {
            if (holdBar == null || data == null) return;
            float dur = Mathf.Max(0.2f, data.endTime - data.time);
            float h = dur * 2.5f;
            holdBar.transform.localScale = new Vector3(0.35f, h, 1f);
            holdBar.transform.localPosition = new Vector3(0f, h * 0.5f, 0f);
        }

        private void OnHoldComplete()
        {
            isHolding = false;
            var mgr = RhythmGameManager.Instance;
            if (mgr != null && mgr.comboManager != null)
            {
                mgr.comboManager.currentCombo++;
                mgr.comboManager.perfectCount++;
                mgr.comboManager.maxCombo = Mathf.Max(mgr.comboManager.maxCombo, mgr.comboManager.currentCombo);
            }
            HideNote();
        }

        private void OnHoldFailed()
        {
            isHolding = false;
            var mgr = RhythmGameManager.Instance;
            if (mgr != null && mgr.comboManager != null)
            {
                mgr.comboManager.currentCombo = 0;
                mgr.comboManager.missCount++;
            }
            GameAPP.PlaySound(26);
            HideNote();
        }

        public void OnHoldStart()
        {
            isHolding = true;
            CreateHoldTail();
            TriggerHoldBeatJudge(RhythmGameManager.Instance != null ? RhythmGameManager.Instance.currentBGMTime : Time.time);
            GameAPP.PlaySound(3);
        }

        private void OnMiss()
        {
            var mgr = RhythmGameManager.Instance;
            if (mgr != null && trackIndex >= 0 && trackIndex < mgr.tracks.Count && mgr.tracks[trackIndex] != null)
                mgr.tracks[trackIndex].RemoveNote(this);
            if (mgr != null && mgr.comboManager != null)
            {
                mgr.comboManager.currentCombo = 0;
                mgr.comboManager.missCount++;
            }
            HideNote();
        }

        private void TriggerHoldBeatJudge(float currentTime)
        {
            var mgr = RhythmGameManager.Instance;
            if (mgr == null || mgr.comboManager == null) return;
            mgr.comboManager.currentCombo++;
            mgr.comboManager.greatCount++;
            mgr.comboManager.maxCombo = Mathf.Max(mgr.comboManager.maxCombo, mgr.comboManager.currentCombo);
        }

        private void Update()
        {
            if (finished || GameAPP.theGameStatus != 0) return;
            float curTime = RhythmGameManager.Instance != null ? RhythmGameManager.Instance.currentBGMTime : Time.time;
            if (data != null && data.type == NoteType.Hold)
            {
                UpdateHoldNote(curTime);
                return;
            }
            Vector3 p = transform.position;
            float ny = p.y - Time.deltaTime * 4.5f;
            transform.position = new Vector3(p.x, ny, p.z);
            if (ny < targetY - 1.5f) OnMiss();
        }

        private void UpdateHoldBarLength(float currentTime, float endTime)
        {
            if (holdBar == null) return;
            float rem = Mathf.Max(0f, endTime - currentTime);
            float h = rem * 2.5f;
            holdBar.transform.localScale = new Vector3(0.35f, h, 1f);
            holdBar.transform.localPosition = new Vector3(0f, h * 0.5f, 0f);
            if (holdTail != null) holdTail.transform.localPosition = new Vector3(0f, h, 0f);
        }

        private void UpdateHoldNote(float currentTime)
        {
            if (data == null) return;
            if (!isHolding)
            {
                Vector3 p = transform.position;
                transform.position = new Vector3(p.x, p.y - Time.deltaTime * 4.5f, p.z);
            }
            else
            {
                Vector3 p = transform.position;
                transform.position = new Vector3(p.x, targetY, p.z);
                UpdateHoldBarLength(currentTime, data.endTime);
                if (currentTime >= data.endTime) OnHoldComplete();
            }
        }

        private async void FireZombies()
        {
            await UniTask.Yield();
            var b = Board.Instance;
            if (b == null) return;
            int row = Mathf.Clamp(trackIndex, 0, Mathf.Max(0, b.roadNum - 1));
            foreach (var go in new List<GameObject>(b.zombieArray))
            {
                if (go != null && go.TryGetComponent<Zombie>(out var z) && z.theZombieRow == row && z.theStatus != 1)
                    z.TakeDamage(0, 120);
            }
            CreateParticle.SetParticle((int)ParticleType.Fire, transform.position, row);
        }

        public async void OnClick()
        {
            await UniTask.Yield();
            if (finished) return;
            var mgr = RhythmGameManager.Instance;
            if (mgr != null && mgr.comboManager != null)
            {
                mgr.comboManager.currentCombo++;
                mgr.comboManager.perfectCount++;
                mgr.comboManager.maxCombo = Mathf.Max(mgr.comboManager.maxCombo, mgr.comboManager.currentCombo);
            }
            FireZombies();
            CreateParticle.SetParticle((int)ParticleType.Perfect, transform.position, Mathf.Clamp(trackIndex, 0, 5));
            HideNote();
        }
}

    public class NoteJudgeSystem
    {
        internal const float HitWindow = 0.15f;

        public JudgeResult Judge(float clickTime, float noteTargetTime)
        {
            float error = Mathf.Abs(clickTime - noteTargetTime);
            if (error <= 0.07f) return JudgeResult.Perfect;
            if (error <= 0.12f) return JudgeResult.Great;
            return error <= HitWindow ? JudgeResult.Good : JudgeResult.Miss;
        }

        public int GetScore(JudgeResult result)
        {
            return result switch
            {
                JudgeResult.Perfect => 100,
                JudgeResult.Great => 60,
                JudgeResult.Good => 30,
                _ => 0
            };
        }

        public bool JudgeHoldReleasedEarly(float releaseTime, float noteEndTime) =>
            releaseTime < noteEndTime - 0.1f;
    }
}
