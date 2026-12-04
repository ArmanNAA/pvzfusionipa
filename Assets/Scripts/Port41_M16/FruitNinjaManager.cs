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
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using Unity.Collections;
using Unity.Jobs;
using Unity.VisualScripting;
using UnityEngine.U2D;
using PlantType = MixData.PlantType;
using Towards = Corner.Towards;
using BulletType = CreateBullet.BulletType;
using Layer = PlaceRule.Layer;
using BoardTag = Board.BoardTag;
using BLiveConfig = OpenBLive.Runtime.BLiveConfig;
using WorkView = HoverGardenInterface.WorkView;
using Indicator = HoverGardenInterface.Indicator;
using Core;
using GameLevel;
using GameLevel.Scene;
using GameLevel.IZ;
using GameLevel.Abyss;
using GameLevel.Tower;
using GameLevel.OnLine;
using GameLevel.EventNodes;
using GameLevel.RogueShooting;
using GameLevel.RogueShooting.CurseBuffs;
using AdvBuffData;
using ZenGarden;
using AutoChess;
using RhythmGame;
using RhythmGameEditor;
using VarietyFX;
using PVPScaryPot;
using HuaLun;
using UI;

public class FruitNinjaManager : MonoBehaviour
{
    public enum FruitStart
    {
    上方 = 0,
    左边 = 1,
    右边 = 2,
    下方 = 3,
    }

    public static FruitNinjaManager Instance;
    [Header("游戏设置")]
    public bool isGameOver;
    public bool rogue;
    public bool combo;
    public int comboCount;
    [Header("水果设置")]
    public GameObject bombPrefab;
    public float spawnRate = 1f;
    public float minSpawnForce = 8f;
    public float maxSpawnForce = 10f;
    private Dictionary<FruitType, GameObject> FruitPrefabs = new Dictionary<FruitType, GameObject>();
    private readonly List<FruitType> allFruitTypes = new List<FruitType>();
    private float timer;
    private Board board;
    private int lastWave;
    private FruitNinjaMenu buffMenu;
    private int displayedScore = int.MinValue;
    public readonly Dictionary<FruitBuffType, ValueTuple<string, int>> BuffDescriptions =
        new Dictionary<FruitBuffType, ValueTuple<string, int>>
    {
        { FruitBuffType.力大砖飞, ("西瓜获得 60% 伤害加成", 0) },
        { FruitBuffType.有丝分裂, ("多分裂一个西瓜，分裂体坠落免扣分", 3) },
        { FruitBuffType.多多益善, ("每次多抛一个水果，切中额外得 1 分", 0) },
        { FruitBuffType.东风快递, ("解锁右侧抛射，切中额外得 1 分", 1) },
        { FruitBuffType.天降甘露, ("解锁顶部落果，切中额外得 1 分", 1) },
        { FruitBuffType.西夷贡品, ("解锁左侧抛射，切中额外得 1 分", 1) },
        { FruitBuffType.御剑飞行, ("新增自动刀光，只切水果", 3) },
        { FruitBuffType.一刀两断, ("连击攻击的范围扩大 20%", 5) },
        { FruitBuffType.回光返照, ("坠落水果弹回的概率增加 25 个百分点", 3) },
        { FruitBuffType.僵尸盛宴, ("击败僵尸后掉出水果的概率增加 10 个百分点", 5) },
        { FruitBuffType.金瓜蛋子, ("切果得分提高 10%", 0) },
        { FruitBuffType.防爆墙, ("扣分降低 10%", 0) },
        { FruitBuffType.至极手速, ("水果抛射频率提高 30%，切中额外得 1 分", 0) },
        { FruitBuffType.怒火攻心, ("将火瓜加入水果池", 1) },
        { FruitBuffType.火神之力, ("火瓜获得 50% 伤害加成", 3) },
        { FruitBuffType.火神专精, ("用火神瓜替换普通火瓜", 1) },
        { FruitBuffType.冰封千里, ("将冰瓜加入水果池", 1) },
        { FruitBuffType.冰神之力, ("冰瓜多冻结 2 秒，对免疫减速者多造成 100% 伤害", 3) },
        { FruitBuffType.三尺之寒, ("解冻造成当前生命值 30% 的伤害，对免疫减速者额外造成其当前生命值的 10%", 1) },
        { FruitBuffType.来硬的, ("将铁瓜加入水果池", 1) },
        { FruitBuffType.当头一棒, ("铁瓜获得 20% 伤害加成和 50% 击退加成", 3) },
        { FruitBuffType.铁头娃, ("铁瓜命中可打碎防具", 1) },
        { FruitBuffType.催眠曲, ("将魅惑瓜加入水果池", 1) },
        { FruitBuffType.魅惑神力, ("魅惑瓜生成的僵尸获得 20% 生命值和 100% 伤害加成", 3) },
        { FruitBuffType.大局逆转, ("切开魅惑瓜有机会触发幻灭爆炸", 1) },
    };
    private readonly Dictionary<FruitBuffType, int> buffCount = new Dictionary<FruitBuffType, int>();

    public FruitNinjaManager()
    {
    }
    public void AddScore(float points)
    {
        if (!IsRunning) return;
        if (Count(FruitBuffType.东风快递) > 0) points++;
        if (Count(FruitBuffType.天降甘露) > 0) points++;
        if (Count(FruitBuffType.西夷贡品) > 0) points++;
        points += Count(FruitBuffType.多多益善) + Count(FruitBuffType.至极手速);
        points *= 1f + 0.1f * Count(FruitBuffType.金瓜蛋子);
        board.GetPoint(points);
        comboCount = Mathf.Max(0, comboCount + 1);
        RefreshScore();
    }
    private void Awake()
    {
        Instance = this;
        board = GetComponentInParent<Board>();
        if (board == null) board = Board.Instance;
        if (board != null && board.thePoints == 0f) board.thePoints = 500f;
        if (spawnRate <= 0f) spawnRate = 1f;
        if (minSpawnForce <= 0f) minSpawnForce = 8f;
        if (maxSpawnForce <= minSpawnForce) maxSpawnForce = 10f;
        foreach (FruitType fruitType in Enum.GetValues(typeof(FruitType)))
        {
            var prefab = Resources.Load<GameObject>($"fruitninja/{fruitType}");
            if (prefab == null) continue;
            if (fruitType != FruitType.UltimateFireMelon) allFruitTypes.Add(fruitType);
            FruitPrefabs[fruitType] = prefab;
        }
        if (bombPrefab == null) bombPrefab = Resources.Load<GameObject>("fruitninja/FruitBomb");
    }
    private FruitType GetFruitType()
    {
        if (!rogue)
            return allFruitTypes.Count > 0 ? allFruitTypes[UnityEngine.Random.Range(0, allFruitTypes.Count)] : FruitType.Melon;

        var pool = new List<FruitType> { FruitType.Melon, FruitType.ButterMelon };
        if (Count(FruitBuffType.怒火攻心) > 0)
            pool.Add(Count(FruitBuffType.火神专精) > 0 ? FruitType.UltimateFireMelon : FruitType.FireMelon);
        if (Count(FruitBuffType.冰封千里) > 0) pool.Add(FruitType.WinterMelon);
        if (Count(FruitBuffType.来硬的) > 0) pool.Add(FruitType.IronMelon);
        if (Count(FruitBuffType.催眠曲) > 0) pool.Add(FruitType.HypnoMelon);
        return pool[UnityEngine.Random.Range(0, pool.Count)];
    }
    public void GetNewBuff(FruitBuffType fruitBuffType)
    {
        if (!CanOffer(fruitBuffType)) return;
        buffCount[fruitBuffType] = Count(fruitBuffType) + 1;
        if (fruitBuffType == FruitBuffType.御剑飞行)
        {
            var prefab = Resources.Load<GameObject>("fruitninja/Blade");
            FruitBlade blade;
            if (prefab != null)
                blade = Instantiate(prefab, transform, false).GetComponent<FruitBlade>();
            else
            {
                var sourceBlade = GetComponentInChildren<FruitBlade>(true);
                var go = new GameObject("Auto blade", typeof(BoxCollider2D), typeof(TrailRenderer));
                go.transform.SetParent(transform, false);
                var collider = go.GetComponent<BoxCollider2D>();
                collider.isTrigger = true;
                collider.size = new Vector2(0.5f, 0.5f);
                var trail = go.GetComponent<TrailRenderer>();
                trail.time = 0.2f;
                trail.widthMultiplier = 0.2f;
                if (sourceBlade != null && sourceBlade.TryGetComponent<TrailRenderer>(out var sourceTrail))
                {
                    trail.sharedMaterials = sourceTrail.sharedMaterials;
                    trail.time = sourceTrail.time;
                    trail.widthMultiplier = sourceTrail.widthMultiplier;
                    trail.widthCurve = sourceTrail.widthCurve;
                    trail.colorGradient = sourceTrail.colorGradient;
                    trail.minVertexDistance = sourceTrail.minVertexDistance;
                    trail.numCornerVertices = sourceTrail.numCornerVertices;
                    trail.numCapVertices = sourceTrail.numCapVertices;
                }
                blade = go.AddComponent<FruitBlade>();
            }
            if (blade != null)
            {
                blade.auto = true;
                ApplyForegroundSorting(blade.gameObject, 60);
            }
        }
        else if (fruitBuffType == FruitBuffType.三尺之寒)
            TravelMgr.Instance?.GetUltiBuff(UltiBuff.三尺之寒);
        GameAPP.PlaySound(14);
    }
    private Vector4 GetSpawnData()
    {
        var starts = new List<FruitStart> { FruitStart.下方 };
        if (Count(FruitBuffType.东风快递) > 0) starts.Add(FruitStart.右边);
        if (Count(FruitBuffType.天降甘露) > 0) starts.Add(FruitStart.上方);
        if (Count(FruitBuffType.西夷贡品) > 0) starts.Add(FruitStart.左边);

        float x = Lawnf.GetBoxXFromColumn(UnityEngine.Random.Range(0, Mathf.Min(10, board.columnNum)));
        Zombie target = null;
        if (UnityEngine.Random.Range(0, 2) == 0 && TryGetLeftZombieX(out target))
        {
            x = target.transform.position.x - UnityEngine.Random.Range(0f, 0.5f);
            starts.Remove(FruitStart.左边);
            starts.Remove(FruitStart.右边);
        }

        int GetUpperRow() => UnityEngine.Random.Range(0, Mathf.Min(3, board.roadNum));
        float LandY(float positionX, int row) => Mouse.Instance != null
            ? Mouse.Instance.GetLandY(positionX, row) : Lawnf.GetBoxYFromRow(row);
        switch (starts[UnityEngine.Random.Range(0, starts.Count)])
        {
            case FruitStart.上方:
                return new Vector4(x, LandY(x, 0) + 4f, 0f, 0f);
            case FruitStart.左边:
                x = Lawnf.GetBoxXFromColumn(0) - 3f;
                return new Vector4(x, LandY(x, GetUpperRow()), UnityEngine.Random.Range(6f, 11f), 0f);
            case FruitStart.右边:
                x = Lawnf.GetBoxXFromColumn(board.columnNum) + 2f;
                return new Vector4(x, LandY(x, GetUpperRow()), -UnityEngine.Random.Range(5f, 10f), 0f);
            default:
                float y = LandY(x, board.roadNum - 1) - 1f;
                float velocity = target == null ? UnityEngine.Random.Range(minSpawnForce, maxSpawnForce)
                    : Mathf.Sqrt(Mathf.Abs(2f * Physics2D.gravity.y * (target.transform.position.y + 1f - y)))
                        * UnityEngine.Random.Range(1f, 1.05f);
                return new Vector4(x, y, 0f, velocity);
        }
    }
    private static readonly int[][] ZombieTypesByWave =
    {
        new[] { 0 },
        new[] { 0, 2, 5 },
        new[] { 0, 2, 4, 5, 8, 3 },
        new[] { 2, 4, 5, 82, 6, 3 },
        new[] { 2, 4, 82, 81, 10, 6, 16, 9, 35 },
        new[] { 2, 4, 82, 81, 10, 6, 16, 9, 66, 35 },
        new[] { 4, 21, 81, 10, 16, 66, 35, 32 },
        new[] { 4, 21, 15, 10, 16, 109, 36, 34 },
        new[] { 21, 15, 10, 16, 303, 36, 34 },
        new[] { 21, 15, 10, 321, 303, 36, 34 },
        new[] { 21, 15, 10, 321, 303, 36, 34, 30 },
        new[] { 21, 15, 307, 321, 303, 36, 34, 30 },
        new[] { 21, 15, 307, 321, 303, 43, 34, 30 },
        new[] { 21, 15, 307, 321, 304, 43, 324 },
        new[] { 21, 15, 307, 322, 304, 43, 324 },
        new[] { 127, 15, 308, 322, 304, 233, 324 },
        new[] { 127, 15, 308, 322, 304, 233, 325 },
        new[] { 127, 15, 308, 322, 305, 233, 325 },
        new[] { 127, 15, 308, 323, 305, 233, 325 },
        new[] { 127, 15, 309, 323, 305, 241, 325 },
    };

    public static ZombieType GetZombieType(int wave)
    {
        int band = Mathf.Clamp(wave / 5, 0, ZombieTypesByWave.Length - 1);
        var types = ZombieTypesByWave[band];
        return (ZombieType)types[UnityEngine.Random.Range(0, types.Length)];
    }
    public void LoseScore(float value)
    {
        if (!IsRunning) return;
        comboCount = 0;
        float penalty = value * Mathf.Pow(0.9f, Count(FruitBuffType.防爆墙));
        board.GetPoint(-penalty);
        board.thePoints = Mathf.Max(0f, board.thePoints);
        RefreshScore();
        if (board.thePoints <= 0f)
        {
            isGameOver = true;
            UIMgr.EnterLoseMenu();
        }
        else if (board.thePoints <= 100f && InGameText.Instance != null)
            InGameText.Instance.ShowText("你的分数过低，请小心！", 3f);
    }
    public void ShowBuff()
    {
        if (!IsRunning || buffMenu != null || !BuffDescriptions.Keys.Any(CanOffer)) return;
        var loaded = UIResourcesLoader.Push<FruitNinjaMenu>(UIType.FruitNinjaMenu, out buffMenu);
        if (loaded != null && buffMenu != null)
            buffMenu.OpenFor(this, board);
    }
    internal static void ApplyForegroundSorting(GameObject root, int baseOrder = 50)
    {
        if (root == null) return;
        if (root.TryGetComponent<SortingGroup>(out var sg))
        {
            sg.sortingLayerName = "up1";
            sg.sortingOrder = baseOrder;
        }
        foreach (var r in root.GetComponentsInChildren<Renderer>(true))
        {
            if (r == null) continue;
            int relative = r is TrailRenderer ? 0 : Mathf.Clamp(r.sortingOrder, -10, 20);
            r.sortingLayerName = "up1";
            r.sortingOrder = baseOrder + relative;
        }
    }
    private void SpawnBomb(Vector2 position, float force)
    {
        if (isGameOver) return;
        if (board != null && board.SceneLayout != null)
            position.x = Mathf.Min(position.x, board.SceneLayout.Bounds.xMax - 1f);
        GameObject go;
        if (bombPrefab != null)
            go = Instantiate(bombPrefab, position, Quaternion.identity, transform);
        else
        {
            go = new GameObject("FruitBomb", typeof(CircleCollider2D), typeof(Rigidbody2D), typeof(FruitBomb));
            go.transform.SetParent(transform, false);
            go.transform.position = position;
            go.GetComponent<CircleCollider2D>().isTrigger = true;
        }
        ApplyForegroundSorting(go, 55);
        var fb = go.GetComponent<FruitBomb>();
        if (fb != null && fb.rb != null)
        {
            fb.rb.AddForce(Vector2.up * force, ForceMode2D.Impulse);
            fb.rb.AddTorque(UnityEngine.Random.Range(-5f, 5f), ForceMode2D.Impulse);
        }
    }
    public FruitObject SpawnFruit(FruitType fruitType, Vector2 position, Vector2 force)
    {
        if (board != null && board.SceneLayout != null)
            position.x = Mathf.Min(position.x, board.SceneLayout.Bounds.xMax - 1f);
        GameObject go;
        if (FruitPrefabs.TryGetValue(fruitType, out var prefab) && prefab != null)
            go = Instantiate(prefab, position, Quaternion.identity, transform);
        else
        {
            go = new GameObject($"Fruit_{fruitType}", typeof(CircleCollider2D), typeof(Rigidbody2D), typeof(FruitObject));
            go.transform.SetParent(transform, false);
            go.transform.position = position;
            go.GetComponent<CircleCollider2D>().isTrigger = true;
        }
        ApplyForegroundSorting(go, 50);
        if (!go.TryGetComponent<FruitObject>(out var fo))
            fo = go.AddComponent<FruitObject>();
        fo.fruitType = fruitType;
        fo.manager = this;
        if (fo.scoreValue <= 0) fo.scoreValue = 1;
        if (fo.rb != null)
        {
            fo.rb.AddForce(force, ForceMode2D.Impulse);
            fo.rb.AddTorque(UnityEngine.Random.Range(-5f, 5f), ForceMode2D.Impulse);
        }
        return fo;
    }
    private void SpawnObject()
    {
        if (UnityEngine.Random.value < 0.1f)
        {
            var spawn = GetSpawnData();
            SpawnBomb(new Vector2(spawn.x, spawn.y), spawn.w);
            return;
        }

        FruitType fruitType = GetFruitType();
        int count = rogue ? 1 + Count(FruitBuffType.多多益善) : 1;
        for (int i = 0; i < count; i++)
        {
            var spawn = GetSpawnData();
            SpawnFruit(fruitType, new Vector2(spawn.x, spawn.y), new Vector2(spawn.z, spawn.w));
        }
    }
    private void Start()
    {
        if (board == null) board = Board.Instance;
        if (board != null && board.boardTag.isFruitNinjia)
            StartCoroutine(ShowIntroHintWhenInGame());
    }

    private IEnumerator ShowIntroHintWhenInGame()
    {
        while (board != null && board == Board.Instance && !isGameOver
            && GameAPP.theGameStatus != (int)GameAPP.GameStatus.InGame)
        {
            yield return null;
        }
        if (this == null || board == null || board != Board.Instance || isGameOver) yield break;
        if (InGameText.Instance != null)
            InGameText.Instance.ShowText("在僵尸身边破坏水果，注意不要让你左下角的分数低于0\n手指滑动屏幕即可切开水果", 7f);
    }
    public bool TryGetBuffCount(FruitBuffType fruitBuffType, out int count)
    {
        return buffCount.TryGetValue(fruitBuffType, out count);
    }
    internal int Count(FruitBuffType type) => buffCount.TryGetValue(type, out int count) ? count : 0;

    internal bool CanOffer(FruitBuffType type)
    {
        if (!BuffDescriptions.TryGetValue(type, out var info) || (info.Item2 > 0 && Count(type) >= info.Item2))
            return false;

        FruitBuffType? required = type switch
        {
            FruitBuffType.火神之力 => FruitBuffType.怒火攻心,
            FruitBuffType.火神专精 => FruitBuffType.火神之力,
            FruitBuffType.冰神之力 => FruitBuffType.冰封千里,
            FruitBuffType.三尺之寒 => FruitBuffType.冰神之力,
            FruitBuffType.当头一棒 => FruitBuffType.来硬的,
            FruitBuffType.铁头娃 => FruitBuffType.当头一棒,
            FruitBuffType.魅惑神力 => FruitBuffType.催眠曲,
            FruitBuffType.大局逆转 => FruitBuffType.魅惑神力,
            _ => null
        };
        return !required.HasValue || Count(required.Value) > 0;
    }

    private bool IsRunning => board != null && board == Board.Instance && !board.over
        && !board.droppedAwardOrOver && !isGameOver && GameAPP.theGameStatus == (int)GameAPP.GameStatus.InGame;

    private void RefreshScore()
    {
        if (board.boardTag.isFruitNinjia) return;
        var hud = InGameUIMgr.Instance;
        int score = Mathf.FloorToInt(board.thePoints);
        if (hud == null || score == displayedScore) return;
        displayedScore = score;
        hud.SetIntroLevelName($"分数：{score}");
    }

    private bool TryGetLeftZombieX(out Zombie leftZombie)
    {
        leftZombie = null;
        float minX = float.MaxValue;
        foreach (var z in Lawnf.GetAllZombies(board))
        {
            if (z != null && z.theStatus != 1 && !z.isMindControlled && z.transform.position.x < minX)
            {
                minX = z.transform.position.x;
                leftZombie = z;
            }
        }
        return leftZombie != null;
    }
    private void OnEnable() => EventManager.AddListener_obj(GameEvent.ZombieDeath, OnZombieDeath, this);

    private void OnDisable() => EventManager.RemoveListener(GameEvent.ZombieDeath, OnZombieDeath);

    private void OnDestroy()
    {
        if (buffMenu != null) buffMenu.PopMenu();
        if (Instance == this) Instance = null;
    }

    private void OnZombieDeath(object payload)
    {
        if (payload is Zombie zombie) ZombieDeath(zombie);
    }

    private void Update()
    {
        if (!IsRunning) return;
        RefreshScore();
        int wave = board.theWave;
        if (rogue && wave > 0 && wave % 4 == 0 && lastWave != wave)
        {
            lastWave = wave;
            ShowBuff();
            if (buffMenu != null) return;
        }
        timer += Time.deltaTime * (1f + 0.3f * Count(FruitBuffType.至极手速));
        if (timer >= spawnRate)
        {
            timer = 0f;
            SpawnObject();
        }
        float progress = (float)wave / Mathf.Max(1, board.theMaxWave);
        spawnRate = rogue ? 0.8f - 0.6f * Mathf.Clamp01(progress)
            : 1f - 0.8f * Mathf.Clamp01(progress);
    }
    public void ZombieDeath(Zombie zombie)
    {
        if (!IsRunning || zombie == null || zombie.board != board || zombie.isMindControlled) return;
        int chance = 10 * Count(FruitBuffType.僵尸盛宴);
        if (chance <= 0 || UnityEngine.Random.Range(0, 100) >= chance) return;
        Vector2 position = (Vector2)zombie.transform.position + Vector2.up * 0.5f;
        SpawnFruit(GetFruitType(), position, Vector2.up * UnityEngine.Random.Range(3f, 5f));
    }
}
