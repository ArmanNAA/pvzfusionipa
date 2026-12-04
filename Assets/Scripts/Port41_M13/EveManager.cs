using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading;
using Cysharp.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.Networking;
using UnityEngine.Pool;
using UnityEngine.Tilemaps;
using UnityEngine.UI;
using SortingGroup = UnityEngine.Rendering.SortingGroup;
using SkeletonRenderer = Spine.Unity.SkeletonRenderer;
using PlantType = MixData.PlantType;
using Towards = Corner.Towards;
using BulletType = CreateBullet.BulletType;
using Layer = PlaceRule.Layer;
using BoardTag = Board.BoardTag;
using RhythmLevelData = RhythmGame.RhythmLevelData;
using EvolutionConfig = PlantEvolution.PlantEvolutionConfigLoader.EvolutionConfig;
using RouteConfig = PlantEvolution.PlantEvolutionConfigLoader.RouteConfig;
using StageConfig = PlantEvolution.PlantEvolutionConfigLoader.StageConfig;
using NumberField = GameLevel.EventNodes.EventDataEditorWindow.NumberField;
using AlmanacDataLoader = AlmanacData.AlmanacDataLoader;
using GameLevel;
using GameLevel.Scene;
using GameLevel.IZ;
using GameLevel.EventNodes;
using GameLevel.OnLine;
using GameLevel.Abyss;
using GameLevel.RogueShooting;
using Core.RightMenu;
using RhythmGame;
using RhythmGameEditor;
using ZenGarden;
using OpenBLive.Runtime;
using AutoChess;
using UI;
using ButtonState = MainMenu.ButtonState;
using Product = HoverGardenPanel.Product;
using TaskType = TreasureTask.TaskType;
using ItemGainEffect = TravelRogueManager.ItemGainEffect;

public class EveManager : MonoBehaviour
{
    private readonly int[] reviveCounters = new int[5];
    private bool pendingBuffMenu;
    private float spawnTimer;
    private float roundTimer;
    private bool roundActive;
    private bool controlsRounds;
    private bool usesBrainSettlement;
    private Coroutine roundTransition;
    private readonly HashSet<int> eliminatedRows = new HashSet<int>();

    internal static bool ControlsRounds(Board owner) => owner != null && Instance != null
        && Instance.controlsRounds && Instance.board == owner;
    public class CyclicTimer
    {
    public float timer;
    public float interval;
    public Action action;
    
public CyclicTimer(float interval, Action action)
        {
            this.interval = Mathf.Max(0.05f, interval);
            this.action = action;
            this.timer = 0f;
        }
    
public void OnUpdate()
        {
            if (GameAPP.theGameStatus != 0) return;
            timer += Time.deltaTime;
            while (interval > 0f && timer >= interval)
            {
                timer -= interval;
                action?.Invoke();
            }
        }
    
    }

    public static EveManager Instance;
    public bool newEve;
    private Board board;
    private readonly List<SceneType> SceneOrder = new List<SceneType>();
    public NewEveData newEveData;
    public Coroutine gameUpdate;
    public List<CyclicTimer> cyclicTimers = new List<CyclicTimer>();

    public EveManager()
    {
    }
public void AutoGame()
    {
        EnsureDataInitialized();
        if (board != null) board.isAutoEve = !board.isAutoEve;
        SaveThePlant();
        InGameText.Instance?.ShowText(board != null && board.isAutoEve ? "已开启自动伊芙模式" : "已关闭自动伊芙模式", 3f, -400f);
    }
    private void Awake()
    {
        Instance = this;
        if (board == null) board = Board.Instance;
    }
public void ChangeMap()
    {
        StopRound();
        CancelRoundTransition();
        EnsureDataInitialized();
        SceneType next = GetNextSceneType((SceneType)GameAPP.theBoardLevel);
        GameAPP.ChangeMusic(15);
        if (board != null)
        {
            board.ClearTheBoard();
            Destroy(board.gameObject);
            board = null;
        }
        GameAPP.board = null;
        int nextLevel = Mathf.Max(1, SceneOrder.IndexOf(next) + 1);
        UIMgr.EnterGame(2, nextLevel);
        CursorChange.SetDefaultCursor();
    }
private IEnumerator GameOver()
    {
        StopRound();
        if (board != null) board.isEveStart = false;
        EnsureDataInitialized();
        int winner = GetMaxPointIndex();
        InGameText.Instance?.ShowText($"伊芙挑战结束！获胜路数：第{winner + 1}路（积分：{newEveData.points[winner]}）", 6f, -400f);
        yield return new WaitForSeconds(2.5f);
        SaveThePlant();
    }
public void GameStart()
    {
        EnsureDataInitialized();
        if (CancelRoundTransition()) LoadPlants();
        SaveThePlant();
        if (board != null && board.theInGameUI != null)
            board.theInGameUI.SetActive(true);
        Time.timeScale = GameAPP.gameSpeed;
        OnGameStart();
    }
private IEnumerator GameUpdate()
    {
        roundActive = true;
        spawnTimer = 0f;
        roundTimer = 0f;
        yield return null;
        while (roundActive && board != null && board == Board.Instance)
        {
            if (GameAPP.theGameStatus == 0)
            {
                float dt = Time.deltaTime;
                roundTimer += dt;
                if (newEve)
                {
                    spawnTimer -= dt;
                    if (spawnTimer < 0f)
                    {
                        SetRandomZombies(1f + roundTimer / 30f);
                        spawnTimer = 5f - 4f * Mathf.Clamp01(roundTimer / 600f);
                    }
                }
                else
                {
                    spawnTimer += dt;
                    if (spawnTimer >= 4.5f)
                    {
                        spawnTimer = 0f;
                        SetRandomZombies(Mathf.Min(2f, 1f + roundTimer * 0.02f));
                    }
                }
                for (int i = 0; i < cyclicTimers.Count; i++)
                    cyclicTimers[i]?.OnUpdate();

                if (!usesBrainSettlement && roundTimer >= 90f)
                {
                    RoundOver();
                    yield break;
                }

                if (!usesBrainSettlement)
                {
                    int rowsAlive = 0;
                    for (int r = 0; r < Math.Min(5, board.roadNum); r++)
                    {
                        var rowPlants = Lawnf.GetPlantsByRow(r);
                        if (rowPlants.Count > 0)
                            rowsAlive++;
                    }
                    if (rowsAlive == 0 || rowsAlive == 1 && roundTimer > 12f)
                    {
                        RoundOver();
                        yield break;
                    }
                }
            }
            yield return null;
        }
        roundActive = false;
        gameUpdate = null;
    }
private int GetMaxPointIndex()
    {
        EnsureDataInitialized();
        int bestIdx = 0;
        int bestPts = int.MinValue;
        for (int i = 0; i < newEveData.points.Count; i++)
        {
            if (newEveData.points[i] > bestPts)
            {
                bestPts = newEveData.points[i];
                bestIdx = i;
            }
        }
        return bestIdx;
    }
private SceneType GetNextSceneType(SceneType currentScene)
    {
        EnsureDataInitialized();
        int idx = SceneOrder.IndexOf(currentScene);
        if (idx < 0) return SceneOrder[0];
        return SceneOrder[(idx + 1) % SceneOrder.Count];
    }
public static PlantType GetPlantType(int row)
    {
        var gs = Board.Instance != null ? Board.Instance.EnsureGridSystem() : null;
        if (gs != null)
        {
            for (int col = 0; col < 8; col++)
            {
                var grid = gs.GetGrid(col, row);
                if (grid?.plants != null)
                {
                    for (int i = 0; i < grid.plants.Count; i++)
                    {
                        if (grid.plants[i] != null) return (PlantType)grid.plants[i].thePlantType;
                    }
                }
            }
        }
        return (Mathf.Abs(row) % 5) switch
        {
            0 => PlantType.Peashooter,
            1 => PlantType.DoubleShooer,
            2 => PlantType.FumeShroom,
            3 => PlantType.Cornpult,
            _ => PlantType.StarFruit
        };
    }
private void Limit()
    {
        if (board != null) board.freeCD = true;
    }
public void LoadPlants()
    {
        EnsureDataInitialized();
        if (board == null) return;
        // The default profile uses the existing file location; other profiles
        // and surrogate sessions read from their isolated save directories.
        var data = EvolutionSaveProfiles.Current.LegacySaves().Load<IZData>("CustomIZ_EVE.json");
        if (data.plants == null || data.plants.Count == 0 || CreatePlant.Instance == null)
        {
            SetPlant();
            return;
        }

        foreach (var saved in data.plants)
        {
            if (saved == null) continue;
            var grid = board.EnsureGridSystem()?.GetGrid(saved.thePlantColumn, saved.thePlantRow);
            if (grid?.plants == null || grid.plants.Count != 0) continue;
            var go = CreatePlant.Instance.SetPlant(saved.thePlantColumn, saved.thePlantRow,
                (int)saved.thePlantType, null, default, true);
            if (go != null && go.TryGetComponent<Plant>(out var plant)) saved.LoadData(plant);
        }
    }
public void LookBuff(int row)
    {
        EnsureDataInitialized();
        if (row < 0 || row >= 5) row = Mathf.Clamp(newEveData.selectedRow, 0, 4);
        if (UIResourcesLoader.Push(UIType.EveBuffMenu, out EveBuffMenu menu) != null)
        {
            menu.look = true;
            menu.lookRow = row;
            return;
        }
        InGameText.Instance?.ShowText($"第{row + 1}路已拥有 {newEveData.eveBuffs[row].Count} 个词条", 3f, -400f);
    }
private void OnGameStart()
    {
        EnsureDataInitialized();
        if (board == null) return;
        controlsRounds = true;
        pendingBuffMenu = false;
        board.isEveStart = true;
        board.isEveStarted = true;
        eliminatedRows.Clear();
        var legacyBrains = board.GetComponentsInChildren<IZEBrains>(true);
        foreach (var brain in legacyBrains)
            brain.ResetForEveRound();
        bool hasDamageableBrains = board.brainManager?.brains?.Count > 0;
        if (hasDamageableBrains)
            board.brainManager.SetBrains();
        usesBrainSettlement = newEve && (legacyBrains.Any(brain => brain.isActiveAndEnabled) || hasDamageableBrains);
        cyclicTimers.Clear();
        Array.Clear(reviveCounters, 0, reviveCounters.Length);
        int rows = Math.Min(5, board.roadNum);
        int maxRow = GetMaxPointIndex();
        var action = new BoardAction(board);

        for (int r = 0; r < rows; r++)
        {
            int row = r;
            newEveData.recoverTimes[row] = newEveData.CheckBuff(EveBuff.事不过三, row) ? 3 : 0;
            var rowPlants = Lawnf.GetPlantsByRow(row);
            int plantCount = rowPlants?.Count ?? 0;

            if (newEveData.CheckBuff(EveBuff.强力打击, row))
                foreach (var p in rowPlants) p?.ModifyDamage(PlantDamageAdder.EveBuff_强力打击, 0.5f);

            if (newEveData.CheckBuff(EveBuff.破釜沉舟, row) && plantCount <= 2)
                foreach (var p in rowPlants) p?.ModifyDamage(PlantDamageAdder.EveBuff_破釜沉舟, 2f);

            if (newEveData.CheckBuff(EveBuff.背水一战, row))
            {
                foreach (var p in rowPlants)
                {
                    if (p == null) continue;
                    p.thePlantMaxHealth = Mathf.Max(50, p.thePlantMaxHealth / 2);
                    p.thePlantHealth = Mathf.Clamp(Mathf.Max(1, p.thePlantMaxHealth / 10), 1, p.thePlantMaxHealth);
                    p.ModifyDamage(PlantDamageAdder.EveBuff_背水一战, 2f);
                }
            }

            if (newEveData.CheckBuff(EveBuff.胜者为王, row))
            {
                float shield = Mathf.Max(0, newEveData.points[row]) * 50f;
                if (shield > 0f)
                    foreach (var p in rowPlants) p?.GetShield(shield);
            }

            if (newEveData.CheckBuff(EveBuff.嫉妒, row) && row == maxRow)
            {
                foreach (var p in rowPlants)
                {
                    if (p == null) continue;
                    p.thePlantMaxHealth = Mathf.Max(50, Mathf.RoundToInt(p.thePlantMaxHealth * 0.8f));
                    p.thePlantHealth = Mathf.Min(p.thePlantHealth, p.thePlantMaxHealth);
                }
            }

            if (newEveData.CheckBuff(EveBuff.临时契约, row) && CreatePlant.Instance != null)
                CreatePlant.Instance.SetPlant(6, row, (int)PlantType.WallNut, null, default, true);

            if (newEveData.CheckBuff(EveBuff.临时契约II, row) && CreatePlant.Instance != null)
                CreatePlant.Instance.SetPlant(7, row, (int)PlantType.CherryBomb, null, default, true);

            if (newEveData.CheckBuff(EveBuff.接二连三, row))
            {
                var secondColumn = Lawnf.Get1x1Plants(1, row);
                var thirdColumn = Lawnf.Get1x1Plants(2, row);
                float secondBonus = thirdColumn.Count > 0 ? thirdColumn.Max(p => p.attackDamage) * 0.5f : 0f;
                float thirdBonus = secondColumn.Count > 0 ? secondColumn.Max(p => p.attackDamage) * 0.5f : 0f;
                foreach (var p in secondColumn) p.ModifyDamage(PlantDamageAdder.EveBuff_接二连三, secondBonus);
                foreach (var p in thirdColumn) p.ModifyDamage(PlantDamageAdder.EveBuff_接二连三, thirdBonus);
            }

            if (newEveData.CheckBuff(EveBuff.一路凯歌, row) && newEveData.longDamageAdder[row] > 0f)
                foreach (var p in rowPlants) p?.ModifyDamage(PlantDamageAdder.EveBuff_一路凯歌, newEveData.longDamageAdder[row]);

            if (newEveData.CheckBuff(EveBuff.大蒜, row))
            {
                cyclicTimers.Add(new CyclicTimer(8f, () =>
                {
                    foreach (var p in Lawnf.Get1x1Plants(4, row))
                        if (p != null) ParticleManager.Instance?.SetParticle(ParticleType.GarlicCloud, p.transform.position, row);
                }));
            }
            if (newEveData.CheckBuff(EveBuff.火焰支援, row))
            {
                cyclicTimers.Add(new CyclicTimer(15f, () =>
                {
                    foreach (var z in Lawnf.GetZombiesByRow(row)) z?.SetJalaed();
                }));
            }
            if (newEveData.CheckBuff(EveBuff.火焰支援II, row))
            {
                cyclicTimers.Add(new CyclicTimer(45f, () => action.CreateFireLine(row, 1800, false, false, false)));
            }
            if (newEveData.CheckBuff(EveBuff.寒冰支援, row))
            {
                cyclicTimers.Add(new CyclicTimer(15f, () =>
                {
                    foreach (var z in Lawnf.GetZombiesByRow(row)) z?.SetCold(15f);
                }));
            }
            if (newEveData.CheckBuff(EveBuff.寒冰支援II, row))
            {
                cyclicTimers.Add(new CyclicTimer(30f, () =>
                {
                    foreach (var z in Lawnf.GetZombiesByRow(row)) z?.SetFreeze(5f);
                }));
            }
            if (newEveData.CheckBuff(EveBuff.魅惑支援, row))
            {
                cyclicTimers.Add(new CyclicTimer(30f, () =>
                {
                    if (CreateZombie.Instance == null) return;
                    float x = Lawnf.GetBoxXFromColumn(6);
                    CreateZombie.Instance.SetZombieWithMindControl(0, row, 0, x, true);
                }));
            }
            if (newEveData.CheckBuff(EveBuff.魅惑支援II, row))
            {
                cyclicTimers.Add(new CyclicTimer(45f, () =>
                {
                    foreach (var z in Lawnf.GetZombiesByRow(row))
                        if (z != null && UnityEngine.Random.value < 0.5f) z.SetMindControl(false);
                }));
            }
            if (newEveData.CheckBuff(EveBuff.恶作剧, row))
            {
                cyclicTimers.Add(new CyclicTimer(20f, () =>
                {
                    var zs = Lawnf.GetZombiesByRow(row);
                    var z = zs != null && zs.Count > 0 ? zs.GetRandom() : null;
                    if (z != null && board != null)
                        z.theZombieRow = Mathf.Clamp(row + (UnityEngine.Random.value < 0.5f ? -1 : 1), 0, Math.Max(0, board.roadNum - 1));
                }));
            }
            if (newEveData.CheckBuff(EveBuff.缓慢再生, row))
            {
                cyclicTimers.Add(new CyclicTimer(30f, () =>
                {
                    foreach (var p in Lawnf.GetPlantsByRow(row))
                        if (p != null) p.Recover(Mathf.Max(20, p.thePlantMaxHealth / 10));
                }));
            }
            if (newEveData.CheckBuff(EveBuff.五谷丰登, row))
            {
                cyclicTimers.Add(new CyclicTimer(60f, () =>
                {
                    foreach (var p in Lawnf.GetAllPlants(board))
                    {
                        if (p == null) continue;
                        int pct = p.thePlantRow == row ? 40 : 20;
                        p.Recover(Mathf.Max(20, p.thePlantMaxHealth * pct / 100));
                    }
                }));
            }
        }

        if (gameUpdate != null) StopCoroutine(gameUpdate);
        gameUpdate = StartCoroutine(GameUpdate());
    }
private void RandomZombieBuff()
    {
        EnsureDataInitialized();
        var values = Enum.GetValues(typeof(EveZombieBuff)).Cast<EveZombieBuff>().ToList();
        values.RemoveAll(b => newEveData.zombieBuffs.Contains(b));
        if (values.Count == 0) return;
        var chosen = values.GetRandom();
        newEveData.zombieBuffs.Add(chosen);
        string msg = $"{chosen}：{EveBuffData.GetDescription(chosen)}";
        InGameText.Instance?.ShowText($"僵尸获得词条：{msg}", 5f, -400f);
        IZBottomMenu.Instance?.ChangeString(msg);
    }
private void ResetPlant()
    {
        EnsureDataInitialized();
        ClearRoundUnits();
        LoadPlants();
    }

    private void ClearRoundUnits()
    {
        if (board == null) return;
        new BoardAction(board).CreateFireLine(2, 1800);
        foreach (var plant in Lawnf.GetAllPlants(board))
            plant?.Die();
        foreach (var zombie in Lawnf.GetAllZombies(board))
        {
            if (zombie != null) Destroy(zombie.gameObject);
        }
        board.zombieArray?.Clear();
        board.theCurrentNumOfZombieUncontroled = 0;
    }

    internal bool HandleBrainLoss(Board owner, int row, int remaining, int survivor)
    {
        if (!controlsRounds || owner == null || owner != board) return false;
        int rows = Math.Min(5, owner.roadNum);
        if (!roundActive || row < 0 || row >= rows || !eliminatedRows.Add(row)) return true;

        if (newEve) newEveData.GetPoint(row, 5 - remaining);
        if (remaining > 1)
        {
            Brain.ClearUnits(owner, row);
        }
        else
        {
            int winner = remaining == 1 && survivor >= 0 && survivor < rows ? survivor : -1;
            SettleRound(winner);
        }
        return true;
    }

public void RoundOver() => SettleRound(-1);

    private void SettleRound(int winner)
    {
        if (!roundActive) return;
        StopRound();
        EnsureDataInitialized();
        int rows = board != null ? Math.Min(5, board.roadNum) : 0;
        var earnedPoints = new int[rows];
        if (newEve && winner >= 0)
        {
            earnedPoints[winner] = 5;
        }
        else if (board != null)
        {
            var plants = Lawnf.GetAllPlants(board);
            for (int row = 0; row < rows; row++)
            {
                if (newEve && eliminatedRows.Contains(row)) continue;
                bool alive = plants.Exists(plant => plant != null && plant.thePlantRow == row);
                earnedPoints[row] = alive || newEveData.CheckBuff(EveBuff.盘外招, row) ? 3 : 1;
            }
        }

        ClearRoundUnits();
        if (board != null && board.isAutoEve && !newEve)
            roundTransition = StartCoroutine(RestartAutoRound(board, earnedPoints));
        else
            CompleteRound(earnedPoints);
    }

    private IEnumerator RestartAutoRound(Board owner, int[] earnedPoints)
    {
        yield return new WaitForSeconds(3f);
        roundTransition = null;
        if (owner != null && owner == board && owner == Board.Instance)
            CompleteRound(earnedPoints);
    }

    private void CompleteRound(int[] earnedPoints)
    {
        for (int row = 0; row < earnedPoints.Length; row++)
            newEveData.GetPoint(row, earnedPoints[row]);
        int completedRound = newEve ? newEveData.round : newEveData.round + 1;
        newEveData.round++;
        int best = GetMaxPointIndex();
        newEveData.longDamageAdder[best] += 0.3f;
        InGameText.Instance?.ShowText($"第 {completedRound} 轮结束，当前领先：第{best + 1}路（{newEveData.points[best]}分）", 4f, -400f);
        LoadPlants();
        if (newEve ? completedRound >= 5 : completedRound >= 10)
        {
            StartCoroutine(GameOver());
            return;
        }
        RandomZombieBuff();
        IZBottomMenu.Instance?.ChangeString($"第{completedRound}轮结束，第{best + 1}路领先，{newEveData.points[best]}分");
        if (board != null && board.isAutoEve && !newEve)
            GameStart();
        else
            OpenBuffDraft();
    }

    private bool CancelRoundTransition()
    {
        if (roundTransition == null) return false;
        StopCoroutine(roundTransition);
        roundTransition = null;
        return true;
    }

    private void StopRound()
    {
        roundActive = false;
        if (gameUpdate == null) return;
        StopCoroutine(gameUpdate);
        gameUpdate = null;
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

public void SaveCustomIZ()
    {
        EnsureDataInitialized();
        if (board == null || roundTransition != null) return;
        var hud = InGameUI_IZ.Instance;
        var roster = hud?.seed?.Where(slot => slot != null)
            .SelectMany(slot => slot.GetComponentsInChildren<IZECard>(true))
            .Where(card => card.gameObject.activeSelf).Select(card => (ZombieType)card.theZombieType)
            .Distinct().ToList();
        if ((roster == null || roster.Count == 0) && hud?.customCards != null)
            roster = hud.customCards.Distinct().ToList();
        if (roster == null || roster.Count == 0)
        {
            InGameText.Instance?.ShowText("请先选择僵尸卡片再保存关卡", 3f, -400f);
            return;
        }
        var iz = CaptureFormation();
        iz.zombietTypes = roster;
        iz.dropSunPerPlant = board.config?.izDropCount ?? 0;
        iz.redlineColumn = board.config?.redLineColumn ?? 5;
        iz.recommendDifficulty = GameAPP.config?.difficulty ?? 0;
        var store = EvolutionSaveProfiles.Current.LegacySaves();
        if (!store.TrySave("CustomIZ.json", iz))
        {
            InGameText.Instance?.ShowText("关卡保存失败", 3f, -400f);
            return;
        }
        store.TrySave("CustomIZ_EVE.json", iz);
        InGameText.Instance?.ShowText("已保存，可在我是僵尸的自定义关卡中游玩", 3f, -400f);
    }

    private IZData CaptureFormation()
    {
        return new IZData
        {
            theSun = board.theSun,
            sceneType = board.SceneLayout?.Type ?? (SceneType)GameAPP.theBoardLevel,
            plants = Lawnf.GetAllPlants(board).Where(plant => plant != null)
                .Select(plant => new SavePlantData(plant)).ToList()
        };
    }

    public void SaveThePlant()
    {
        EnsureDataInitialized();
        if (board != null && roundTransition == null)
            EvolutionSaveProfiles.Current.LegacySaves().TrySave("CustomIZ_EVE.json", CaptureFormation());
    }

    public void SelectConfirm()
    {
        EnsureDataInitialized();
        if (newEve && newEveData.selectedRow < 0) { WantSelect(); return; }
        OpenBuffDraft();
    }

public void SelectTeam(int row)
    {
        EnsureDataInitialized();
        newEveData.selectedRow = Mathf.Clamp(row, 0, 4);
        InGameText.Instance?.ShowText($"已选择第{newEveData.selectedRow + 1}路作为你的队伍", 3f, -400f);
    }
public void SetPlant()
    {
        EnsureDataInitialized();
        if (board == null) return;
        int rows = Math.Min(5, board.roadNum);
        for (int r = 0; r < rows; r++)
        {
            for (int c = 0; c < 5; c++)
            {
                var gs = board.EnsureGridSystem();
                var grid = gs != null ? gs.GetGrid(c, r) : null;
                if (grid?.plants == null || grid.plants.Count == 0)
                    board.SetEvePlants(c, r);
            }
        }
    }
private void SetRandomZombies(float more)
    {
        EnsureDataInitialized();
        if (board == null || CreateZombie.Instance == null) return;
        if (newEve)
        {
            var rowsWithBrains = new HashSet<int>();
            if (board.brainManager?.brains != null)
                foreach (var brain in board.brainManager.brains)
                    if (brain != null && brain.theHealth > 0 && brain.isActiveAndEnabled)
                        rowsWithBrains.Add(brain.theRow);
            foreach (var brain in board.GetComponentsInChildren<IZEBrains>())
                if (brain.isActiveAndEnabled && brain.theHealth > 0) rowsWithBrains.Add(brain.theRow);
            for (int row = 0; row < Mathf.Min(5, board.roadNum); row++)
            {
                if (!rowsWithBrains.Contains(row) || eliminatedRows.Contains(row)) continue;
                var spawn = CreateZombie.Instance.SetZombie(0, row, (int)ZombieType.RandomZombie, 9.9f, false, true);
                if (spawn == null || !spawn.TryGetComponent<Zombie>(out var zombie)) continue;
                zombie.theHealth = (int)(zombie.theHealth * more);
                zombie.theMaxHealth = (int)(zombie.theMaxHealth * more);
            }
            return;
        }
        int count = Mathf.Clamp(Mathf.RoundToInt(more), 1, 3);
        int[] pool = { 0, 2, 4, 8, 9, 16 };
        int rows = Math.Min(5, board.roadNum);
        var activeRows = Enumerable.Range(0, rows).Where(row => !eliminatedRows.Contains(row)).ToList();
        if (activeRows.Count == 0) return;
        for (int i = 0; i < count; i++)
        {
            int row = activeRows.GetRandom();
            int zt = pool[UnityEngine.Random.Range(0, pool.Length)];
            CreateZombie.Instance.SetZombie(0, row, zt, 9.5f, false);
        }
    }
public void ShowPlantCards()
    {
        var hud = InGameUI_IZ.Instance;
        if (hud == null) return;
        foreach (var card in hud.Cards)
            card?.gameObject.SetActive(true);
    }
public void StartEveGame() => GameStart();
public void StartEveMode()
    {
        EnsureDataInitialized();
        newEve = false;
        if (CancelRoundTransition()) LoadPlants();
        SetPlant();
        Limit();
        OnGameStart();
    }
public void StartNewEveMode()
    {
        EnsureDataInitialized();
        StopRound();
        CancelRoundTransition();
        controlsRounds = true;
        newEve = true;
        newEveData = new NewEveData { round = 1, selectedRow = -1 };
        EnsureDataInitialized();
        ResetPlant();
        WantSelect();
    }
public void WantSelect()
    {
        if (board == null && Board.Instance == null) { OpenBuffDraft(); return; }
        InGameText.Instance?.ShowText("在五个队伍中选择一个，再按确认选择词条", 4f, -400f);
    }

    private void OpenBuffDraft()
    {
        EnsureDataInitialized();
        if (pendingBuffMenu) return;
        if (UIResourcesLoader.Push<EveBuffMenu>(UIType.EveBuffMenu, out _) == null)
        {
            InGameText.Instance?.ShowText("无法打开词条选择，请重试", 3f, -400f);
            return;
        }
        // The roster preview can open the same authored picker before a
        // battle exists. Only a live board owns and pauses a pending round.
        if (board == null) return;
        pendingBuffMenu = true;
        GameAPP.theGameStatus = (int)GameAPP.GameStatus.OpenOptions;
        Time.timeScale = 0f;
    }

    internal void ResumeAfterBuffPanel()
    {
        if (!pendingBuffMenu || board == null || board != Board.Instance) return;
        GameStart();
    }

private void EnsureDataInitialized()
    {
        if (board == null) board = Board.Instance;
        if (newEveData == null) newEveData = new NewEveData();
        while (newEveData.points.Count < 5) newEveData.points.Add(0);
        while (newEveData.recoverTimes.Count < 5) newEveData.recoverTimes.Add(0);
        while (newEveData.longDamageAdder.Count < 5) newEveData.longDamageAdder.Add(0f);
        while (newEveData.eveBuffs.Count < 5) newEveData.eveBuffs.Add(new List<EveBuff>());
        if (SceneOrder.Count == 0)
        {
            SceneOrder.Add(SceneType.Day);
            SceneOrder.Add(SceneType.Night);
            SceneOrder.Add(SceneType.Pool);
            SceneOrder.Add(SceneType.Roof);
            SceneOrder.Add(SceneType.Snow);
        }
    }
}

