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

[Serializable]
public class TravelRogueEquipmentData
{
    public TravelRogueEquipmentId id;
    public string name;
    public bool basic;
    public float damage;
    public float health;
    public float speed;
    public float damageReduction;
    public float sunCostReduction;
    public float cooldownReduction;
    public string effect;

    public string Description
    {
        get
        {
            var lines = new List<string>();
            if (Mathf.Abs(damage) > 0.001f) lines.Add($"攻击力 {(damage > 0 ? "+" : "")}{damage * 100f:0.#}%");
            if (Mathf.Abs(health) > 0.001f) lines.Add($"生命值 {(health > 0 ? "+" : "")}{health * 100f:0.#}%");
            if (Mathf.Abs(speed) > 0.001f) lines.Add($"攻击速度 {(speed > 0 ? "+" : "")}{speed * 100f:0.#}%");
            if (Mathf.Abs(damageReduction) > 0.001f) lines.Add($"受击减伤 {damageReduction * 100f:0.#}%");
            if (Mathf.Abs(sunCostReduction) > 0.001f) lines.Add($"阳光消耗 -{sunCostReduction * 100f:0.#}%");
            if (Mathf.Abs(cooldownReduction) > 0.001f) lines.Add($"冷却缩减 {cooldownReduction * 100f:0.#}%");
            if (!string.IsNullOrEmpty(effect)) lines.Add(effect);
            return string.Join("\n", lines);
        }
    }

    public TravelRogueEquipmentData()
    {
    }
}
