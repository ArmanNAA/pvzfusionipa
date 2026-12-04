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
using Core;
using GameLevel;
using GameLevel.Scene;
using GameLevel.IZ;
using GameLevel.Abyss;
using GameLevel.Tower;
using GameLevel.OnLine;
using GameLevel.EventNodes;
using GameLevel.RogueShooting;
using AdvBuffData;
using UI;
using TaskType = TreasureTask.TaskType;
using Command = MultipleChoiceMenu3.Command;
using Option = MultipleChoiceMenu3.Option;
using ItemGainEffect = TravelRogueManager.ItemGainEffect;
using System.IO;
using System.Text.RegularExpressions;

public class TreasureManager : MonoBehaviour
{
    public static TreasureManager Instance;
    public Board board;
    public float maxTimer;
    public bool first;
    public bool evacuated;
    public List<TreasureCardData> cardData = new List<TreasureCardData>();
    public List<TextMeshProUGUI> evaText = new List<TextMeshProUGUI>();
    public TaskType taskType;
    public Queue<TreasureTask> tasks = new Queue<TreasureTask>();
    public bool Settled { get; private set; }
    private TreasureEvacuateMenu evacuationMenu;
    private UIButton evacuationButton;
    private int lastLootWave = -1;
    private bool expeditionStarted;

    public TreasureManager()
    {
    }
    private void Awake()
    {
        Instance = this;
        board = GetComponent<Board>();
        TreasureData.LoadLocalProgress();
        maxTimer = TreasureData.difficulty switch
        {
            TreasureDifficulty.Hard => 900f,
            TreasureDifficulty.Hell => 1200f,
            TreasureDifficulty.Upgrade or TreasureDifficulty.Fate => 1500f,
            _ => 600f
        };
        EventManager.AddListener_obj(GameEvent.ZombieDeath, OnZombieDeath, this);
    }

    private void OnDestroy()
    {
        EventManager.RemoveListener(GameEvent.ZombieDeath, OnZombieDeath);
        if (Instance == this) Instance = null;
    }

    public void StartExpedition()
    {
        if (Settled || board == null || Board.Instance != board || InGameUI.Instance == null) return;
        if (evacuationButton == null)
        {
            evacuationButton = InGameUI.Instance.CreateLeftButton("撤离", _ => OpenEvacuation());
            if (evacuationButton != null) evacuationButton.gameObject.SetActive(true);
        }

        if (expeditionStarted || InGameUIMgr.Instance == null) return;
        expeditionStarted = true;
        var available = TreasureData.treasureCards.Where(card => card != null && !card.inGraden
            && card.equiped && card.durability > 0).Take(board.cardCountLimit).ToList();
        if (available.Count == 0)
        {
            InGameUIMgr.Instance?.CreateAndAddCard((int)PlantType.Peashooter);
            InGameUIMgr.Instance?.CreateAndAddCard((int)PlantType.SunFlower);
        }
        foreach (var card in available) AddToBank(card);
    }

    public void OpenEvacuation()
    {
        if (Settled || board == null || Board.Instance != board || GameAPP.theGameStatus != 0
            || evacuationMenu != null || tasks.Count != 0 || UIModalInput.BlocksWorldInput) return;
        UIResourcesLoader.Push<TreasureEvacuateMenu>(UIType.TreasureEvacuateMenu, out evacuationMenu);
        if (evacuationMenu != null) evacuationMenu.manager = this;
    }

    public void Evacuate() => Settle(true);

    public void Settle(bool escaped)
    {
        if (Settled || board == null || Board.Instance != board) return;
        Settled = true;
        evacuated = escaped;
        tasks.Clear();
        if (board != null) board.droppedAwardOrOver = true;
        if (evacuationButton != null) evacuationButton.gameObject.SetActive(false);

        var previousInventory = TreasureData.treasureCards?.ToList() ?? new List<TreasureCardData>();
        int previousMoney = TreasureData.treasureMoney;
        var previousCardStates = new Dictionary<TreasureCardData, (int Durability, bool Equipped)>();
        foreach (var card in previousInventory)
            RememberCard(card);

        var hand = new HashSet<TreasureCardData>();
        if (InGameUI.Instance != null)
        {
            foreach (var slot in InGameUI.Instance.Cards)
            {
                if (slot == null || slot.data == null) continue;
                hand.Add(slot.data);
                RememberCard(slot.data);
                slot.data.durability = Mathf.Clamp(slot.Durability, 0, slot.data.maxDurability);
            }
        }
        if (escaped)
        {
            var incoming = cardData.Where(loot => loot != null && loot.durability > 0
                && (taskType != TaskType.LoseBagEvacuate || hand.Contains(loot)))
                .OrderByDescending(loot => TreasureData.GetCardLevel(loot.thePlantType)).ToList();
            cardData.Clear();
            foreach (var loot in incoming)
            {
                if (!TreasureData.WareHouseUnfull) break;
                TreasureData.GetCard(loot);
                cardData.Add(loot);
            }
            if (cardData.Count < incoming.Count)
                InGameText.Instance?.ShowText("仓库已满，已优先保留高品质卡牌", 5f, -400f);
            int bonus = TreasureData.difficulty == TreasureDifficulty.Hard ? 1000
                : TreasureData.difficulty == TreasureDifficulty.Hell ? 3000
                : TreasureData.difficulty >= TreasureDifficulty.Upgrade ? 10000 : 0;
            TreasureData.treasureMoney += bonus;
        }
        else
        {
            cardData.Clear();
        }
        var inventory = TreasureData.treasureCards ??= new List<TreasureCardData>();
        foreach (var card in inventory)
        {
            if (card == null || card.durability > 0) continue;
            RememberCard(card);
            card.equiped = false;
        }
        bool saved = TreasureData.SaveLocalProgress();
        if (!saved)
        {
            TreasureData.treasureMoney = previousMoney;
            inventory.Clear();
            inventory.AddRange(previousInventory);
            foreach (var pair in previousCardStates)
            {
                pair.Key.durability = pair.Value.Durability;
                pair.Key.equiped = pair.Value.Equipped;
            }
            InGameText.Instance?.ShowText("秘境进度未能存储，仓库、余额和耐久已恢复", 4f, -400f);
        }

        void RememberCard(TreasureCardData card)
        {
            if (card != null && !previousCardStates.ContainsKey(card))
                previousCardStates.Add(card, (card.durability, card.equiped));
        }

        Time.timeScale = 0f;
        GameAPP.theGameStatus = (int)GameAPP.GameStatus.OpenOptions;
        if (UIResourcesLoader.Push<TreasureSettleMenu>(UIType.TreasureSettleMenu, out var menu) != null)
            menu.SetResult(escaped, saved);
        else UIMgr.EnterMainMenu();
    }

    public void GetCard(TreasureCardData data)
    {
        if (Settled || board == null || Board.Instance != board || data == null || cardData.Contains(data)) return;
        cardData.Add(data);
        if (!AddToBank(data) && !first)
        {
            first = true;
            InGameText.Instance?.ShowText("多余的卡牌将在成功撤离后返回仓库", 5f, -400f);
        }
    }

    private bool AddToBank(TreasureCardData data)
    {
        var hud = InGameUIMgr.Instance;
        if (hud == null || InGameUI.Instance == null ||
            InGameUI.Instance.Cards.Count >= board.cardCountLimit) return false;
        var card = hud.CreateAndAddCard((int)data.thePlantType, true, true, false);
        if (card == null) return false;
        card.data = data;
        card.Durability = data.durability;
        card.MaxDurability = data.maxDurability;
        card.plantAction = _ =>
        {
            card.Durability = Mathf.Max(0, card.Durability - 1);
            if (card.Durability == 0) card.disabled = true;
        };
        return true;
    }

    public void GetTask(TaskType selected) => TryBeginEvacuation(selected);

    public bool TryBeginEvacuation(TaskType selected)
    {
        if (board == null || Board.Instance != board || Settled || tasks.Count != 0) return false;
        var task = new TreasureTask(this, selected);
        if (task.SpawnFailed || board == null || Board.Instance != board || Settled || tasks.Count != 0)
            return false;
        taskType = selected;
        tasks.Enqueue(task);
        return true;
    }

    private void OnZombieDeath(object value)
    {
        if (Settled || GameAPP.theGameStatus != 0 || board == null || Board.Instance != board || board.theWave < 1
            || board.theWave == lastLootWave || !(value is Zombie zombie) || zombie == null
            || zombie.board != board || zombie.isMindControlled) return;
        lastLootWave = board.theWave;
        TreasureData.DropCard(zombie.transform.position);
    }

    private void Update()
    {
        if (Settled || board == null || Board.Instance != board || GameAPP.theGameStatus != 0) return;
        if (board.theWave == 95) board.theWave = 85;
        if (board.time > maxTimer)
        {
            InGameText.Instance?.ShowText("撤离超时", 5f, -400f);
            Settle(false);
            return;
        }
        if (!tasks.TryPeek(out var task)) return;
        foreach (var label in evaText)
            if (label != null)
            {
                // Updated every frame; translate here so the English sticks.
                string text = EnglishLocalizationManager.Translate($"即将撤离（{Mathf.CeilToInt(Mathf.Max(0f, task.timer))}）");
                if (label.text != text) label.text = text;
            }
        if (!task.Check()) return;
        tasks.Dequeue();
        Settle(true);
    }
}
