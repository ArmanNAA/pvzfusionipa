using System.Collections.Generic;
using GameLevel;
using UnityEngine;

public partial class Board
{
    public bool freezeWaveCountdown;
    public int theCurrentNumOfZombieWaves => theWave;
    public int theRound;
    public struct BoardTag
	{
		public bool waveLeaders;
		public bool evolutionWar;
		public bool rhythmGame;
		public bool imZombieBoss;
		public bool allScaryPotShow;
		public bool customEdit;
		public bool allCards;
		public bool isIZ;
		public bool HorseBoss;
		public bool Iz_ai;
		public bool rShowHealth;
		public bool lessSun;
		public bool lessMoney;
		public bool zombieDropSun;
		public bool disableNormalSun;
		public bool zombieRevive;
		public bool isScaredyDream;
		public bool isTowerDefence;
		public bool isShooting;
		public bool rogueShooting;
		public bool newShooting;
		public bool isSeedRain;
		public bool isIndestructible;
		public bool isColumn;
		public bool isSuperRandom;
		public bool isNormalRandom;
		public bool isElementRandom;
		public bool isDrawCards;
		public bool isUltimateSuperRandom;
		public bool isNight;
		public bool isBigMap;
		public bool freeCamera;
		public bool isEndless;
		public bool isTravel;
		public bool isEasyTravel;
		public bool randomTravel;
		public bool superCustomEditorMode;
		public bool enableTravelPlant;
		public bool enableAllTravelPlant;
		public bool enableTravelBuff;
		public bool isRoof;
		public bool isGarden;
		public bool isMirror;
		public bool isConvey;
		public bool isExchange;
		public bool shooting_loon;
		public bool isBoss;
		public bool isBoss2;
		public bool isFreeCardSelect;
		public bool isTutor;
		public bool isObsidianImp;
		public bool isDixMix;
		public bool isSingle;
		public bool bungiBattle;
		public bool isBejeweled;
		public bool isBubbleGame;
		public bool isScaryPot;
		public bool isMidMap;
		public bool isChess;
		public bool isMidMap2;
		public bool isLookStar;
		public bool isGardenBattle;
		public bool isRandomMix;
		public bool isRandomMix2;
		public bool freeGloveZombie;
		public bool isGloveZombie { get => freeGloveZombie; set => freeGloveZombie = value; }
		public bool disableMower;
		public bool isHappyRandom;
		public bool oppsiteBuff;
		public bool pvpScaryPot;
		public bool pvpRandom;
		public bool ultimateEndless;
		public bool isHammerZombie;
		public bool fastZombie;
		public bool isHugeGravity;
		public bool zombieSplit;
		public bool fullStrike;
		public bool billiardBall;
		public bool isSnake;
		public bool isSquash;
		public bool zombieBattle;
		public bool plantingZombie;
		public bool is2048;
		public bool isFruitNinjia;
		public bool isFruitNinjia2;
		public bool lightShadow;
		public bool isLoonGame;
		public bool snowBoss;
		public bool playerShooting;
		public bool smallZombie;
		public bool isFlagGame;
		public bool isTreasure;
		public bool isBrick;
		public bool disableSummonZombie;
		public bool disableSelectCard;
		public bool disableInInterlude;
		public bool noRestart;
		public bool isTowerDefense { get => isTowerDefence; set => isTowerDefence = value; }

	}

    public BoardTag boardTag;
    public BoardConfig config = new BoardConfig();
    public BoardData boardData = new BoardData();
    public List<MixData.PlantType> seedPool = new List<MixData.PlantType>();
    public bool cardBank = true;
    public bool evebalance = true;
    public int cardCountLimit = 10;
    public int rowNum { get => roadNum; set => roadNum = value; }
    public int theCurrentPlantCount => Lawnf.GetAllPlants(this).Count;
    public bool disableSelectCard { get => boardTag.disableSelectCard; set => boardTag.disableSelectCard = value; }
    private SceneType? _sceneTypeOverride;
    public SceneType SceneType => sceneType;
    public SceneType sceneType
    {
        get => _sceneTypeOverride ?? (SceneLayout != null ? SceneLayout.Type : (SceneType)UIMgr.GetSceneType(GameAPP.theBoardType, GameAPP.theBoardLevel));
        set => _sceneTypeOverride = value;
    }
    public float timeUntilNextWave { get => nextZombieWaveCountDown; set => nextZombieWaveCountDown = value; }
    public float bulletStrikeP;
    public float bulletStrikeMultiplier = 1.5f;
    public float zombieDefenseMultiplier = 1f;
    public float sunEfficiency = 1f;
    public float moneyEfficiency = 1f;
    public int theMoney;
    public int maxSun = 99990;
    public int maxMoney = 9999999;
    public int theMaxRound = 1;
    public GameLevel.BoardVictory boardVicotry;
    public BoardStatistics boardStatistics;
    public DamageReporter damageReporter;
    public BrainManager brainManager;
    public BoardEntity boardEntity = new BoardEntity();
    public float zombieCurrentWaveHealth;
    public float zombieSpawnHealth;
    public int goldFlagSerial;
    public int goldLeaderSeenSerial;
    public int goldNormalTarget;
    public int goldSpTarget;
    public int goldNormalConsumedSerial;
    public int goldSpConsumedSerial;
    public int columnNum => SceneLayout != null ? SceneLayout.Columns : (boxType != null ? boxType.GetLength(0) : 9);

    public void SetRedLine(int column)
    {
        if (config == null) config = new BoardConfig();
        config.redLineColumn = column;
    }

    private BoardAction _boardAction;
    public BoardAction boardAction => _boardAction ?? (_boardAction = new BoardAction(this));

    public DamageReporter EnsureDamageReporter()
    {
        if (damageReporter == null)
            damageReporter = new DamageReporter();
        damageReporter.board = this;
        return damageReporter;
    }

    internal CardUI pendingCurseCard;

    public void UseSun(float count)
    {
        var purchase = pendingCurseCard;
        pendingCurseCard = null;
        bool greedyPurchase = purchase != null && Mouse.Instance?.theCardOnMouse == purchase
            && count == purchase.theSeedCost && Lawnf.TravelAdvanced(AdvBuff.Curse_贪婪诅咒);
        float multiplier = Lawnf.TravelDebuff(37) ? 1.5f : 1f;
        void Debit(float price)
        {
            int amount = (int)(price * multiplier);
            theSun -= amount;
            if (amount > 0 && boardStatistics != null)
                boardStatistics.sunConsumed += amount;
        }
        Debit(count);
        if (greedyPurchase) Debit(theSun / 2);
    }

    public BoxType GetBoxType(int column, int row)
    {
        if (SceneLayout != null && SceneLayout.ContainsCell(column, row))
            return SceneLayout.TerrainAt(column, row);
        if (boxType != null && column >= 0 && column < boxType.GetLength(0) && row >= 0 && row < boxType.GetLength(1))
            return (BoxType)boxType[column, row];
        return BoxType.Grass;
    }

    public float thePoints;

    public int enermyCount
    {
        get => theCurrentNumOfZombieUncontroled;
        set => theCurrentNumOfZombieUncontroled = value;
    }

    public void GetPoint(float count, bool killZombie = false, bool hasEffect = false, UnityEngine.Vector2? effectPosition = null, bool applyBonuses = true)
    {
        if (killZombie && TravelMgr.Instance != null && TravelMgr.Instance.data != null && TravelMgr.Instance.data.Invest)
            return;
        float mult = 1f;
        if (applyBonuses)
        {
            mult = Lawnf.TravelCurse() ? 2f : 1f;
            if ((isTravel || boardTag.isTravel) && Lawnf.TravelAdvanced(1023))
                mult = Mathf.Max(0f, mult + 1.2f - theCurrentSurvivalRound * 0.1f);
            count *= mult;
            if (TravelMgr.Instance?.data != null)
                count += count * TravelMgr.Instance.data.pointsBonus;
        }
        thePoints = Mathf.Max(0f, thePoints + count);
    }

    public void SetHealthInTravel(Zombie z)
    {
        if (z == null || z.isMindControlled || z.travelHealthApplied || z.theZombieType == 44 || z.theZombieType == 46)
            return;
        z.travelHealthApplied = true;
        float perRound = Lawnf.TravelDebuff(1004) ? 0.3f : 0.2f;
        float bonus = theCurrentSurvivalRound * perRound;
        if (TravelMgr.Instance?.data != null && TravelMgr.Instance.data.travelDifficulty == TravelDifficulty.Curse)
            bonus *= 1.5f;
        if (boardTag.isEndless)
            bonus = theCurrentSurvivalRound * 0.2f;
        if (Lawnf.TravelCurse()) bonus *= 2f;
        if (Lawnf.TravelInvest(6) && !TypeMgr.IsLeaderZombie(z.theZombieType)) bonus *= 0.9f;
        if (Lawnf.TravelInvest(7) && TypeMgr.IsLeaderZombie(z.theZombieType)) bonus *= 0.9f;
        float mult = Mathf.Min(100f, bonus + 1f);
        Lawnf.SetZombieHealth(z, mult);
    }

    public void ApplyGoldCurseReward(Zombie z, int reward)
    {
        if (z == null) return;
        EffectManager.SetEffect(z, 13, 1f);
        bool paid = false;
        z.onDeath += _ =>
        {
            if (paid) return;
            paid = true;
            GetMoney(reward, false);
        };
    }

    public void OnNaturalGoldLeader(Zombie leader)
    {
        if (leader == null || leader.isMindControlled || !TypeMgr.IsLeaderZombie(leader.theZombieType))
            return;
        if (goldLeaderSeenSerial == goldFlagSerial) return;
        goldLeaderSeenSerial = goldFlagSerial;
        int reward = Lawnf.TravelAdvanced(19) ? 1000 : 2000;
        if (goldNormalTarget > 0 && goldNormalTarget <= goldFlagSerial && goldNormalConsumedSerial != goldFlagSerial)
        {
            goldNormalTarget = -1;
            goldNormalConsumedSerial = goldFlagSerial;
            ApplyGoldCurseReward(leader, reward);
        }
        if (goldSpTarget > 0 && goldSpTarget <= goldFlagSerial && goldSpConsumedSerial != goldFlagSerial)
        {
            goldSpTarget = -1;
            goldSpConsumedSerial = goldFlagSerial;
            ApplyGoldCurseReward(leader, reward);
        }
        if (CreateZombie.Instance != null)
        {
            var go = CreateZombie.Instance.SetZombie(0, leader.theZombieRow, 212, leader.transform.position.x, false);
            if (go != null && go.TryGetComponent<Zombie>(out var spawned))
                ApplyGoldCurseReward(spawned, 2000);
        }
    }
    private BoardSpawner _boardSpawner;
    public BoardSpawner boardSpawner
    {
        get => _boardSpawner ?? (_boardSpawner = new BoardSpawner(this));
        set => _boardSpawner = value;
    }

    public void ChangeMap(UnityEngine.GameObject map)
    {
        if (map == null) return;
        for (int i = transform.childCount - 1; i >= 0; i--)
        {
            Transform child = transform.GetChild(i);
            if (child != null && child.gameObject != map && child.name == "Background")
            {
                child.gameObject.SetActive(false);
                UnityEngine.Object.Destroy(child.gameObject);
            }
        }
        if (map.transform.parent != transform)
            map.transform.SetParent(transform, false);
        map.name = "Background";
        EvolutionModeDirector.SetFogEnabled(SceneLayout != null && SceneLayout.HasFog);
        EnsureGridSystem();
    }

    public void ChangeMap(int sceneType)
    {
        var st = (SceneType)sceneType;
        var layout = GameLevel.Scene.SceneManager.CreateLayout(st, gameObject);
        if (layout != null) ApplySceneLayout(layout);
        MapData_cs.SceneSettings(this, st);
        var map = MapData_cs.GetMap(st, this);
        if (map != null) ChangeMap(map);
        EnsureGridSystem();
    }
    public bool over
    {
        get => droppedAwardOrOver;
        set => droppedAwardOrOver = value;
    }

    public void GetSun(float count, bool allowOverMax = true)
    {
        float amount = count * (sunEfficiency <= 0f ? 1f : sunEfficiency);
        if (boardTag.lessSun) amount *= 0.5f;
        if (AdvantureConfig.data?.CheckTalent((TalentType)14) == true) amount += 5f;
        int next = theSun + (int)amount;
        int cap = Lawnf.TravelAdvanced(1012) ? maxSun * 2 : maxSun;
        if (!allowOverMax && next > cap)
        {
            int extraCharge = (next - cap) / 50;
            if (extraCharge > 0)
            {
                foreach (var p in Lawnf.GetAllPlants(this))
                {
                    if (p is GoldSunflower gsf && p.thePlantHealth > 0)
                        gsf.AddExcessSunCharge(extraCharge);
                }
            }
        }
        int limit = allowOverMax ? 9999999 : cap;
        theSun = Mathf.Clamp(next, 0, Mathf.Max(0, limit));
        if (amount > 0f) OnGetSun();
    }

    public void GetMoney(float count, bool allowOverMax = true)
    {
        float amount = count * (moneyEfficiency <= 0f ? 1f : moneyEfficiency);
        if (boardTag.lessMoney) amount *= 0.5f;
        int delta = Mathf.RoundToInt(amount);
        int limit = allowOverMax ? 9999999 : maxMoney;
        theMoney = Mathf.Clamp(theMoney + delta, 0, Mathf.Max(0, limit));
        if (delta > 0) EvolutionEconomy.AddMoney(delta);
    }

    public float bigStarActiveCountDown;
    public float bigStarActiveMaxTime = 20f;
    private float _nextMeteoriteTime;

    public void ActiveCreateMeteorite()
    {
        if (Time.time < _nextMeteoriteTime) return;
        float cd = bigStarActiveMaxTime > 0f ? bigStarActiveMaxTime : 20f;
        bigStarActiveCountDown = cd;
        _nextMeteoriteTime = Time.time + cd;
        GameAPP.PlaySound(14);
        int spawned = 0;
        if (plantArray != null)
        {
            foreach (GameObject pGo in plantArray)
            {
                if (pGo == null || !pGo.TryGetComponent<Plant>(out var p) || p.thePlantHealth <= 0) continue;
                if (p.thePlantType == 1104 || p is SuperStarfruit || p is UltimateStar)
                {
                    spawned++;
                    if (GameAPP.particlePrefab != null && GameAPP.particlePrefab[10] != null)
                    {
                        var starGo = UnityEngine.Object.Instantiate(GameAPP.particlePrefab[10], p.transform.position + new Vector3(0f, 3f, 0f), Quaternion.identity, transform);
                        if (starGo != null && starGo.TryGetComponent<BigStar>(out var star))
                        {
                            star.baseDamage = Mathf.Max(180, p.attackDamage * 3);
                            star.fromType = (MixData.PlantType)p.thePlantType;
                        }
                    }
                    else
                    {
                        var nz = Lawnf.GetNearestZombie(p.transform.position, -1, 14f);
                        if (nz != null) nz.TakeDamage(0, Mathf.Max(180, p.attackDamage * 3));
                    }
                    if (spawned >= 6) break;
                }
            }
        }
        if (spawned == 0)
        {
            Invoke(nameof(PassiveCreateMeteorite), 0.5f);
        }
    }

    public void PassiveCreateMeteorite()
    {
        int dmg = 300;
        var zombies = Lawnf.GetAllZombies(this);
        if (zombies != null && zombies.Count > 0)
        {
            var target = zombies[Random.Range(0, zombies.Count)];
            if (target != null && target.theStatus != 1 && !target.isMindControlled)
            {
                CreateParticle.SetParticle(41, target.transform.position, Mathf.Clamp(target.theZombieRow, 0, 5));
                target.TakeDamage(0, dmg);
            }
        }
    }

    public void ShowPlantHealth(bool show = true)
    {
        var all = Lawnf.GetAllPlants(this);
        for (int i = 0; i < all.Count; i++)
        {
            var pl = all[i];
            if (pl == null) continue;
            var hs = pl.GetComponentInChildren<HealthSlider>(true);
            if (hs != null) hs.gameObject.SetActive(show);
        }
    }

    public void ShowZombieHealth(bool show = true)
    {
        var all = Lawnf.GetAllZombies(this);
        for (int i = 0; i < all.Count; i++)
        {
            var z = all[i];
            if (z == null) continue;
            var hs = z.GetComponentInChildren<HealthSlider>(true);
            if (hs != null) hs.gameObject.SetActive(show);
        }
    }

    public void TravelNextRound()
    {
        if (TravelLevelData.IsActive)
        {
            AdvanceCustomTravelRound();
            return;
        }
        if (this != Instance) return;
        TravelMgr.Instance?.OnBoardEnd(this);
        theCurrentSurvivalRound++;
        theWave = 0;
        droppedAwardOrOver = false;
        if (TravelMgr.IsLegacyPreset(GameAPP.theBoardLevel))
            nextTravelScene = TravelMgr.LegacyScene(GameAPP.theBoardLevel, theCurrentSurvivalRound, null);

        UIResourcesLoader.PopAll();
        Time.timeScale = GameAPP.gameSpeed;
        if ((isTravel || boardTag.isTravel) && Application.isPlaying)
        {
            SaveMgr.EnterNextTravelBoard(this);
            return;
        }
        SaveMgr.SaveBoard(GameAPP.theBoardLevel);
        GameAPP.theGameStatus = (int)GameAPP.GameStatus.InGame;
        InitZombieList.InitZombie(GameAPP.theBoardType, GameAPP.theBoardLevel, theCurrentSurvivalRound);
    }
}

