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

public abstract class BaseSynergyData : BaseBuffData
{
    public HashSet<PlantType> plantsContained;
    private Board modifierBoard;
    private TravelData modifierData;
    private HashSet<PlantType> modifiedPlants;
    private float damageModifier;
    private float? jalaModifier;

    protected BaseSynergyData()
    {
    }
    public virtual List<SynergyLevelData> GetAllData()
    {
        return new List<SynergyLevelData>();
    }
    public virtual SynergyLevelData GetData()
    {
        if (SynergyManager.Instance == null) return null;
        int count = SynergyManager.Instance.GetSynergyPlantCount(GetSynergyType());
        var list = GetAllData();
        if (list == null) return null;
        for (int i = list.Count - 1; i >= 0; i--)
        {
            var entry = list[i];
            if (entry != null && count >= entry.ActiveCount)
                return entry;
        }
        return null;
    }
    public virtual int GetMaxCount()
    {
        var list = GetAllData();
        if (list == null || list.Count == 0) return 0;
        var sorted = list.OrderByDescending(d => d != null ? d.ActiveCount : 0).FirstOrDefault();
        return sorted != null ? sorted.ActiveCount : 0;
    }
    public virtual SynergyType GetSynergyType()
    {
        return (SynergyType)0;
    }
    protected void ApplyBoardDamage(Board board, float damage, float? jala = null)
    {
        ClearBoardDamage();
        var data = TravelMgr.Instance?.data;
        if (board == null || board != Board.Instance || data == null || (damage == 0f && !jala.HasValue)) return;
        modifierBoard = board;
        modifierData = data;
        damageModifier = damage;
        jalaModifier = jala;
        modifiedPlants = plantsContained != null ? new HashSet<PlantType>(plantsContained) : new HashSet<PlantType>();
        foreach (var type in modifiedPlants) data.AddDamage(type, damage);
        if (jala.HasValue) data.jalaMore += jala.Value;
    }

    internal float GetBoardDamageBonus(Board board, PlantType source)
    {
        return board != null && ReferenceEquals(modifierBoard, board) && modifiedPlants.Contains(source)
            ? damageModifier : 0f;
    }

    protected float GetBoardHeatBonus(Board board)
    {
        return board != null && ReferenceEquals(modifierBoard, board) ? jalaModifier.GetValueOrDefault() : 0f;
    }

    private void ClearBoardDamage()
    {
        if (modifierData == null) return;
        foreach (var type in modifiedPlants)
        {
            if (!modifierData.Damage_plant.TryGetValue(type, out float current)) continue;
            float remaining = current - damageModifier;
            if (remaining == 0f) modifierData.Damage_plant.Remove(type);
            else modifierData.Damage_plant[type] = remaining;
        }
        if (jalaModifier.HasValue) modifierData.jalaMore -= jalaModifier.Value;
        modifierData = null;
        modifierBoard = null;
        modifiedPlants = null;
        damageModifier = 0f;
        jalaModifier = null;
    }

    public virtual void OnBoardEnd(Board board)
    {
        if (ReferenceEquals(modifierBoard, board)) ClearBoardDamage();
    }

    public override void EndRuntime()
    {
        ClearBoardDamage();
        base.EndRuntime();
    }
}
