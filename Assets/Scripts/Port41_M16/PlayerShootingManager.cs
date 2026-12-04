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

public class PlayerShootingManager : MonoBehaviour
{
    public static PlayerShootingManager Instance;
    public Board board;
    public Player player;
    public int moneyProduction;
    private bool first;
    private int lastWave;
    private int moneyWave;
    private RogueShootingTouch playerTouch;
    public List<Present> presents = new List<Present>();

    public PlayerShootingManager()
    {
    }
    private void Awake()
    {
        Instance = this;
        if (board == null) board = Board.Instance;
    }
    public void Evolution(bool zombie = true)
    {
        if (player == null) return;
        if (zombie && board?.config != null) board.config.zombieHealthMultiplier += 0.3f;
        var eligible = player.playerWeapons?.Where(weapon => weapon != null && weapon.evolution == 0).ToList();
        if (eligible != null && eligible.Count > 0)
        {
            var weapon = eligible[UnityEngine.Random.Range(0, eligible.Count)];
            weapon.OnEvoluted();
            if (PlayerShootingData.EvolutionDescription.TryGetValue(weapon.theWeaponType, out var description))
                InGameText.Instance?.ShowText(description, 5f);
            return;
        }
        player.basicDamage += 0.1f;
        InGameText.Instance?.ShowText("全体伤害+10%", 5f);
    }
    public void GetBuff(PlayerWeaponBuff playerBuff, PlayerWeaponType playerWeaponType)
    {
        if (player == null || !PlayerShootingData.buffActions.TryGetValue(playerBuff, out var entry) ||
            entry.Item1 != playerWeaponType || !player.TryGetWeapon(entry.Item1, out var weapon)) return;
        entry.Item2(weapon);
        weapon.level++;
        weapon.BuffDic[playerBuff] = weapon.BuffDic.TryGetValue(playerBuff, out var count) ? count + 1 : 1;
    }
    public string GetDescription(PlayerWeaponBuff playerBuff)
    {
        if (PlayerShootingData.BuffData != null && PlayerShootingData.BuffData.TryGetValue(playerBuff, out var desc))
            return desc;
        return playerBuff.ToString();
    }
    public static ZombieType GetZombieType(int wave, ZombieType theZombieType)
    {
        if (wave < 5) return ZombieType.NormalZombie;
        int source = (int)theZombieType;
        int column = source == 16 ? 11 : source == 35 ? 12 : source;
        if ((uint)column > 12 || (source >= 11 && source != 16 && source != 35)) return theZombieType;

        int row = wave >= 180 ? 22 : wave >= 150 ? 21 : wave >= 120 ? 20 : Mathf.Min(19, wave / 5 - 1);
        return (ZombieType)ZombieProgression[row, column];
    }

    // Native jump-table arguments are zombie IDs 0–10, 16 and 35.
    private static readonly int[,] ZombieProgression =
    {
        /*   5 */ {   0,   1,   2,   3,   2,   5,   6,   7,   5,   2,   5,   2,   5 },
        /*  10 */ {   0,   1,   2,   3,   4,   5,   6,   7,   8,   3,   3,   3,   3 },
        /*  15 */ {   2,   1,   2,   3,   4,   5,   6,   7,   8,   6,   6,   6,   6 },
        /*  20 */ {   2,   1,   4,   3,   6,   8,   6,   7,   6,   9,  10,  16,  35 },
        /*  25 */ {   2,   1,   4,   3,   4,   8,   6,   7,   8, 109,  10,  16,  35 },
        /*  30 */ {   4,   1,   4,   3,   4,   4,   6,   7,  59, 109,  10,  16,  36 },
        /*  35 */ {   4,   1,   4,   3,  21,   4,   6,   7,  15, 109,  30,  18,  36 },
        /*  40 */ {  21,   1,  21,   3,  21,  21,   6,   7,  15, 303,  30,  18,  36 },
        /*  45 */ {  21,   1,  21,   3,  34,  21,   6,   7,  15, 304,  30, 321,  36 },
        /*  50 */ {  21,   1,  21,   3,  34,  21,   6,   7,  15, 304,  30, 321,  36 },
        /*  55 */ {  21,   1,  21,   3, 324,  21,   6,   7,  15, 304, 307, 322,  36 },
        /*  60 */ {  21,   1,  21,   3, 324,  21,   6,   7, 305, 305, 307, 322,  43 },
        /*  65 */ {  21,   1,  21,   3, 324,  21,   6,   7, 305, 305, 307, 322,  43 },
        /*  70 */ { 303,   1, 303,   3, 324, 303,   6,   7, 305, 305, 307, 323,  43 },
        /*  75 */ {  21,   1,  21,   3, 324,  21,   6,   7, 305, 305, 207, 323,  43 },
        /*  80 */ {  21,   1, 323,   3, 325, 305,   6,   7, 305, 305, 207, 323,  43 },
        /*  85 */ { 207,   1, 323,   3, 325, 220,   6,   7, 220, 220, 207, 323,  43 },
        /*  90 */ { 323,   1, 222,   3, 325, 220,   6,   7, 220, 220, 323, 222,  43 },
        /*  95 */ { 323,   1, 222,   3, 325, 220,   6,   7, 220, 220, 323, 222,  43 },
        /* 100 */ { 323,   1, 222,   3, 325, 220,   6,   7, 220, 218, 323, 222,  43 },
        /* 120 */ { 323,   1, 222,   3, 325, 220,   6,   7, 220, 218, 228, 222,  43 },
        /* 150 */ { 219,   1, 222,   3, 325, 220,   6,   7, 220, 218, 228, 222,  43 },
        /* 180 */ { 219,   1, 222,   3, 325, 220,   6,   7, 224, 218, 228,  16, 212 },
    };
    private void InitPlayer()
    {
        if (player == null) player = board.GetComponentInChildren<Player>(true);
        if (player == null)
        {
            var prefab = Resources.Load<GameObject>("playerprefabs/Player");
            if (prefab != null)
            {
                var go = Instantiate(prefab, board != null ? board.transform : null);
                go.transform.position = new Vector3(-2f, -1f, 0f);
                player = go.GetComponent<Player>();
            }
        }
        board.theMoney = 0;
        if (Camera.main != null && Camera.main.orthographicSize < 6f)
            Camera.main.orthographicSize = 6f;
#if UNITY_IOS && !UNITY_EDITOR
        if (player != null)
        {
            playerTouch = RogueShootingTouch.Create(board, player, null, null);
            player.BindTouchControls(playerTouch);
        }
#endif
    }
    public PlayerShootingMenu ShowBuff(bool first = false)
    {
        if (!PlayerShootingMenu.HasOffers(player, first)) return null;
        if (UIResourcesLoader.Push<PlayerShootingMenu>(UIType.PlayerShootingMenu, out var menu) && menu != null)
        {
            menu.first = first;
            menu.PauseBattle();
            return menu;
        }
        return null;
    }
    private void Start()
    {
        if (board == null) board = Board.Instance;
        if (board != null && board.boardTag.playerShooting) InitPlayer();
    }
    private void Update()
    {
        if (board == null) board = Board.Instance;
        if (board == null || !board.boardTag.playerShooting || player == null ||
            GameAPP.theGameStatus != (int)GameAPP.GameStatus.InGame) return;

        if (!first)
        {
            first = !PlayerShootingMenu.HasOffers(player, true) || ShowBuff(true) != null;
        }

        int wave = board.theWave;
        if (wave != moneyWave)
        {
            moneyWave = wave;
            board.GetMoney(moneyProduction);
        }
        if (wave != lastWave && wave % 5 == 0)
        {
            lastWave = wave;
            SpawnPresent();
        }
    }

    private void SpawnPresent()
    {
        if (board.createPlant == null || board.columnNum <= 0 || board.rowNum <= 0 ||
            GameAPP.plantPrefab[(int)PlantType.Present] == null) return;

        for (int attempt = 0; attempt <= 50; attempt++)
        {
            int column = UnityEngine.Random.Range(0, board.columnNum);
            int row = UnityEngine.Random.Range(0, board.rowNum);
            if (Lawnf.Get1x1Plants(column, row).Count != 0) continue;
            var instance = board.createPlant.SetPlant(column, row, (int)PlantType.Present, isFreeSet: true);
            if (instance == null || !instance.TryGetComponent<Present>(out var present)) return;

            foreach (var collider in instance.GetComponentsInChildren<Collider2D>(true))
                collider.enabled = false;
            present.buff = true;
            presents.RemoveAll(item => item == null);
            presents.Add(present);
            InGameText.Instance?.ShowText("随机道具箱已刷新", 5f, -400f);
            return;
        }
    }

    private void LateUpdate()
    {
        if (board != null && board.boardTag.playerShooting) ShootingManager.SortProjectiles(board);
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
        if (playerTouch != null) Destroy(playerTouch.gameObject);
    }
}
