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

public class OppsiteBuff
{
    public static int optionCount = 3;
    public static int refreshCount = 1;

    public OppsiteBuff()
    {
    }
    private static void InitBuffPool(ref List<object> goodPool, ref List<object> badPool)
    {
        if (goodPool == null) goodPool = new List<object>();
        if (badPool == null) badPool = new List<object>();
        if (TravelMgr.Instance != null)
        {
            var adv = TravelMgr.Instance.GetAdvancedBuffPool(false);
            if (adv != null)
            {
                foreach (var a in adv) goodPool.Add(a);
            }
        }
        foreach (UltiBuff ub in Lawnf.GetEnumValues<UltiBuff>())
        {
            if (!Lawnf.TravelUltimate(ub)) goodPool.Add(ub);
        }
        foreach (TravelDebuff db in Lawnf.GetEnumValues<TravelDebuff>())
        {
            if (!Lawnf.TravelDebuff(db) && (int)db < 10000)
                badPool.Add(db);
        }
    }
    public static void ShowChoice()
    {
        var board = Board.Instance;
        var travel = TravelMgr.Instance;
        if (board == null || travel == null) return;

        var goodPool = new List<object>();
        var badPool = new List<object>();
        InitBuffPool(ref goodPool, ref badPool);
        if (goodPool.Count == 0 || badPool.Count == 0) return;

        var menu = OpenMenu(board);
        if (menu == null) return;
        menu.RegisterWindow(Mathf.Clamp(optionCount, 1, 5));
        menu.SetCancelable(false, true);
        menu.SetRefreshable(refreshCount > 0, refreshCount, true, true, false);
        int totalOptions = Mathf.Max(1, optionCount) * (Mathf.Max(0, refreshCount) + 1);
        for (int i = 0; i < totalOptions && goodPool.Count > 0 && badPool.Count > 0; i++)
        {
            var gObj = goodPool.GetRandomAndRemove();
            var bObj = badPool.GetRandomAndRemove();
            string gText = travel.GetText(gObj);
            string bText = travel.GetText(bObj);
            menu.RegisterOption("", $"{gText}\n但{bText}", () =>
            {
                if (board != null && Board.Instance == board && travel != null && TravelMgr.Instance == travel)
                {
                    if (gObj is AdvBuff ab) travel.GetNormalBuff(ab);
                    else if (gObj is UltiBuff ub) travel.GetUltiBuff(ub);
                    if (bObj is TravelDebuff td) travel.GetDebuff(td);
                }
                menu.PopMenu();
            });
        }
    }
    public static void ShowConfig(Board board)
    {
        var menu = OpenMenu(board);
        if (menu == null) return;
        InGameText.Instance?.ShowText("请选择福祸相依的难度", 5f, -400f);
        menu.RegisterWindow(3);
        menu.SetCancelable(false, true);
        menu.SetRefreshable(false, 0, false, true, false);
        void SelectDifficulty(int options, int refreshes)
        {
            optionCount = options;
            refreshCount = refreshes;
            menu.PopMenu();
        }
        menu.RegisterOption("简单难度", "2次刷新次数，5个备选项", () => SelectDifficulty(5, 2));
        menu.RegisterOption("普通难度", "1次刷新次数，3个备选项", () => SelectDifficulty(3, 1));
        menu.RegisterOption("困难难度", "0次刷新次数，2个备选项", () => SelectDifficulty(2, 0));
    }

    private static MultipleChoiceMenu OpenMenu(Board board)
    {
        if (board == null || Board.Instance != board) return null;
        var menu = UIResourcesLoader.Push(UIType.MultipleChoiceMenu, out MultipleChoiceMenu _);
        if (menu == null) return null;
        if (menu.sampleBaseWindow == null)
        {
            menu.PopMenu();
            return null;
        }

        Time.timeScale = 0f;
        GameAPP.theGameStatus = (int)GameAPP.GameStatus.OpenOptions;
        menu.actionOnExit += () =>
        {
            if (board == null || Board.Instance != board
                || GameAPP.theGameStatus != (int)GameAPP.GameStatus.OpenOptions) return;
            Time.timeScale = GameAPP.gameSpeed;
            GameAPP.theGameStatus = (int)GameAPP.GameStatus.InGame;
        };
        return menu;
    }
}
