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

public class DamageReporter
{
    public Board board;
    public PlantType maxDamageType = (PlantType)(-1);
    public Dictionary<PlantType, long> ReportDic = new Dictionary<PlantType, long>();
    public long totalDamage;

    public DamageReporter()
    {
        maxDamageType = (PlantType)(-1);
        ReportDic = new Dictionary<PlantType, long>();
    }

    public long GetDamage(PlantType plantType)
    {
        if (ReportDic == null) return 0L;
        return ReportDic.TryGetValue(plantType, out long dmg) ? dmg : 0L;
    }

    private void OnReport(long damage)
    {
        if (Board.Instance == null || damage <= 0L) return;
        var adv = AdvantureConfig.data;
        if (adv != null && adv.CheckTalent((TalentType)44))
        {
            float pct = 0.02f;
            if (adv.CheckTalent((TalentType)45)) pct = 0.04f;
            if (adv.CheckTalent((TalentType)46)) pct = 0.08f;
            StealHealth(damage * pct);
        }
        if (Lawnf.TravelAdvanced(2005))
        {
            StealHealth(damage * 0.01f);
        }
    }

    public void Report(PlantType thePlantType, long damage) => Report(thePlantType, damage, Vector2.zero);

    public void Report(PlantType thePlantType, long damage, Vector2 position, Nullable<Color> color = null)
    {
        if (thePlantType == (PlantType)(-1)) return;
        if (GameAPP.config != null && GameAPP.config.damagePop)
        {
            Color popColor = color ?? Color.white;
            NumberPopManager.Instance?.SetPopUp(board, position, damage.ToString(), popColor);
        }

        if (ReportDic == null)
            ReportDic = new Dictionary<PlantType, long>();
        totalDamage += damage;
        if (!ReportDic.ContainsKey(thePlantType))
            ReportDic.Add(thePlantType, damage);
        else
            ReportDic[thePlantType] += damage;

        if (maxDamageType == (PlantType)(-1) || !ReportDic.TryGetValue(maxDamageType, out long prevMax) || prevMax < ReportDic[thePlantType])
        {
            if (Lawnf.TravelInvest(9) || Lawnf.TravelInvest(1004))
            {
                float bonus = (Lawnf.TravelInvest(9) ? 0.25f : 0f) + (Lawnf.TravelInvest(1004) ? 0.4f : 0f);
                if (maxDamageType != thePlantType)
                {
                    if (maxDamageType != (PlantType)(-1))
                    {
                        foreach (var oldPlant in Lawnf.GetPlants(maxDamageType, board))
                            oldPlant?.ModifyDamage(PlantDamageAdder.榜样的力量, 0f);
                    }
                    maxDamageType = thePlantType;
                    foreach (var newPlant in Lawnf.GetPlants(maxDamageType, board))
                        newPlant?.ModifyDamage(PlantDamageAdder.榜样的力量, bonus);
                }
                else
                {
                    maxDamageType = thePlantType;
                    foreach (var curPlant in Lawnf.GetPlants(maxDamageType, board))
                        curPlant?.ModifyDamage(PlantDamageAdder.榜样的力量, bonus);
                }
            }
            else
            {
                maxDamageType = thePlantType;
            }
        }

        OnReport(damage);
    }

    private void StealHealth(float health)
    {
        if (health < 1f) health = 1f;
        var plants = Lawnf.GetAllPlants(board);
        if (plants == null || plants.Count == 0) return;

        Plant target = null;
        float minRatio = float.MaxValue;
        for (int i = 0; i < plants.Count; i++)
        {
            var p = plants[i];
            if (p == null || p.thePlantMaxHealth <= 0) continue;
            float ratio = (float)p.thePlantHealth / p.thePlantMaxHealth;
            if (ratio < minRatio)
            {
                minRatio = ratio;
                target = p;
            }
        }

        if (target != null && target.thePlantHealth < target.thePlantMaxHealth)
        {
            int healAmt = Mathf.Max(1, (int)health);
            Action heal = () =>
            {
                if (target != null && target.thePlantHealth < target.thePlantMaxHealth)
                    target.Recover(healAmt);
            };
            if (GameAPP.delayAction != null)
                GameAPP.delayAction.SetAction(heal, 0f);
            else
                heal();
        }
    }
}
