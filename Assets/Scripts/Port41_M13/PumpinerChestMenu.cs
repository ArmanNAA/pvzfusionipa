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

public class PumpinerChestMenu : BaseMenu
{
    public Pumpiner pumpiner;
    public TheCard prefab;
    public RectTransform container;
    public List<TheCard> cards = new List<TheCard>();
    private Board owner;
    private float priorTimeScale;

    public void InitPlants()
    {
        if (cards != null)
        {
            foreach (var c in cards)
            {
                if (c == null) continue;
                c.gameObject.SetActive(false);
                Destroy(c.gameObject);
            }
            cards.Clear();
        }
        if (pumpiner == null) return;
        if (owner == null && pumpiner.board != null && Board.Instance == pumpiner.board)
        {
            owner = pumpiner.board;
            priorTimeScale = Time.timeScale;
        }
        if (prefab == null || container == null) return;
        prefab.gameObject.SetActive(false);

        var counts = GroupStoredCards(pumpiner);
        if (counts.Count == 0) return;

        foreach (var kv in counts)
        {
            if (kv.Value <= 0) continue;
            var card = Instantiate(prefab, container, false);
            card.gameObject.SetActive(true);
            card.name = kv.Key.ToString();
            card.thePlantType = kv.Key;
            card.SetIcon(kv.Key);
            var lvl = TreasureData.GetCardLevel(kv.Key);
            card.SetBg((CardBgType)Mathf.Clamp((int)lvl, 0, 5));
            var tmp = card.GetComponentInChildren<TextMeshProUGUI>(true);
            if (tmp != null) tmp.text = $"x{kv.Value}";
            var captured = card;
            var btn = card.GetComponent<Button>();
            if (btn == null)
            {
                btn = card.gameObject.AddComponent<Button>();
            }
            btn.onClick.RemoveAllListeners();
            btn.onClick.AddListener(() => RemoveOnePlant(captured));
            cards.Add(card);
        }
    }

    private static Dictionary<PlantType, int> GroupStoredCards(Pumpiner target)
    {
        var counts = new Dictionary<PlantType, int>();
        if (target?.contains == null) return counts;
        foreach (var stored in target.contains)
        {
            if ((int)stored < 0) continue;
            counts[stored] = counts.TryGetValue(stored, out int existing) ? existing + 1 : 1;
        }
        return counts;
    }

    public override void OnExit()
    {
        RestoreBoardTime();
        base.OnExit();
    }

    protected override void OnDestroy()
    {
        RestoreBoardTime();
        base.OnDestroy();
    }

    private void RestoreBoardTime()
    {
        if (priorTimeScale > 0f && owner != null && Board.Instance == owner && !owner.over
            && !owner.droppedAwardOrOver && GameAPP.theGameStatus == (int)GameAPP.GameStatus.InGame
            && Time.timeScale == 0f)
            Time.timeScale = priorTimeScale;
        priorTimeScale = 0f;
    }
    private void RemoveOnePlant(TheCard card)
    {
        if (card == null || pumpiner == null || pumpiner.thePlantHealth <= 0 || !cards.Contains(card)
            || owner == null || owner != Board.Instance || owner.over || owner.droppedAwardOrOver
            || !UIModalInput.CanReceive(this)) return;
        var type = card.thePlantType;
        if (!pumpiner.TryTakeCard(type)) return;

        var dropped = Lawnf.SetDroppedCard(pumpiner.transform.position + new Vector3(0.4f, 0f, 0f), type, 0);
        if (dropped == null)
        {
            pumpiner.Add(type, ignoreStack: true, fromPumpiner: true);
            return;
        }
        dropped.fromPumpiner = true;
        if (pumpiner.contains == null || !pumpiner.contains.Contains(type))
            CursorChange.SetDefaultCursor();
        if (pumpiner is EndPumpiner ep) ep.OnRemove();
        GameAPP.PlaySound(23);
        InitPlants();
    }
    private void Update()
    {
        if (pumpiner == null || pumpiner.thePlantHealth <= 0 || owner == null || owner != Board.Instance)
            PopMenu();
    }
}
