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

public class TravelLookBuff : TravelBuffOptionButton
{
    public TravelLookBuff()
    {
    }
    public override void Clear()
    {
        base.Clear();
        SetText("无");
    }
    public override void OnClicked()
    {
        if (!TryActivate() || buff == null || TravelMgr.Instance == null) return;
        GameAPP.PlaySound(2);
        var mgr = TravelMgr.Instance;
        var menu = GetComponentInParent<TravelLookMenu>();
        bool redeem = menu != null && !menu.showAll && mgr.data != null
            && Board.Instance != null && Board.Instance.boardTag.isTravel;
        if (buff is UltiBuff ub)
        {
            int lvl = mgr.data != null ? mgr.data.GetBuffLevel(ub) : 1;
            if (redeem && lvl == 1 && ((int)ub is 9 or 13 or 21 or 48)
                && mgr.HasNormalBuff((int)AdvBuff.升级))
            {
                mgr.GetUltiBuff(ub, true);
                mgr.RemoveNormalBuff(AdvBuff.升级);
                menu.OnBackEnter();
            }
            else if (lvl >= 2)
                SetText(true, 2);
            else
                InGameText.EnsureToastHost()?.ShowText(mgr.GetText(ub), 2.5f, -400f);
        }
        else if (buff is AdvBuff ab)
        {
            InGameText.EnsureToastHost()?.ShowText(mgr.GetText(ab), 2.5f, -400f);
        }
        else if (buff is TravelDebuff td)
        {
            if (redeem && mgr.HasNormalBuff((int)AdvBuff.净化) && mgr.HasDebuff((int)td)
                && TravelDictionary.debuffData.TryGetValue(td, out var entry))
            {
                if (TypeMgr.IsLeaderZombie(entry.Item2))
                    InGameText.EnsureToastHost()?.ShowText("不可净化领袖词条", 2.5f, -400f);
                else if (mgr.RemoveDebuff(td))
                {
                    mgr.RemoveNormalBuff(AdvBuff.净化);
                    menu.OnBackEnter();
                }
            }
            else InGameText.EnsureToastHost()?.ShowText(mgr.GetText(td), 2.5f, -400f);
        }
    }

    public override void SetBuff(object buff, bool refresh = false)
    {
        base.SetBuff(buff, refresh);
        if (buff == null)
        {
            Clear();
            return;
        }
        if (buff is UltiBuff ub && TravelMgr.Instance?.data != null)
        {
            int lvl = TravelMgr.Instance.data.GetBuffLevel(ub);
            SetText(lvl > 0, Math.Max(1, lvl));
        }
        else
        {
            SetText(true, 1);
        }
    }
    private void SetText(string text)
    {
        if (introduce != null) introduce.text = text ?? string.Empty;
        for (int i = 0; i < transform.childCount; i++)
        {
            var tmp = transform.GetChild(i).GetComponent<TextMeshProUGUI>();
            if (tmp != null && tmp != introduce)
            {
                tmp.text = text ?? string.Empty;
                break;
            }
        }
    }
    private void SetText(bool have, int level = 1)
    {
        string badge = !have ? "未拥有" : (level >= 2 ? "已满级" : $"Lv.{level}");
        for (int i = 0; i < transform.childCount; i++)
        {
            var tmp = transform.GetChild(i).GetComponent<TextMeshProUGUI>();
            if (tmp != null && tmp != introduce)
            {
                tmp.text = badge;
                break;
            }
        }
    }
}
