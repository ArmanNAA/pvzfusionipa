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

public class Debuff_霸凌弱者 : BaseDebuff
{
    public override TravelDebuff BuffType => (TravelDebuff)1016;
    public override string Description => "霸凌弱者：植物因血量归零死亡时爆炸，对附近植物自身最大生命值的伤害";

    public Debuff_霸凌弱者()
    {
    }
    public override void OnBoardStart(Board board)
    {
        ListenWithData(GameEvent.PlantZeroHealth, OnPlantDeath);
    }
    private void OnPlantDeath(object obj)
    {
        if (!(obj is Plant source) || source == null || source.board == null) return;

        Vector2 pos = (Vector2)source.transform.position + Vector2.up * 0.5f;
        GameAPP.PlaySound(43, 0.5f, 1f);
        CreateParticle.SetParticle((int)ParticleType.BombJackbox, pos, source.thePlantRow);
        var affected = new HashSet<Component>();
        foreach (var hit in Physics2D.OverlapCircleAll(pos, 2f, LayerMask.GetMask("Plant", "TorchWood", "Zombie")))
        {
            if (hit == null) continue;
            var plant = hit.GetComponentInParent<Plant>();
            if (plant != null && plant != source && plant.board == source.board && plant.thePlantHealth > 0 &&
                Mathf.Abs(plant.thePlantRow - source.thePlantRow) <= 1 && affected.Add(plant))
            {
                plant.TakeDamage(source.thePlantMaxHealth);
                plant.FlashOnce();
                continue;
            }

            var zombie = hit.GetComponentInParent<Zombie>();
            if (zombie != null && zombie.board == source.board && zombie.isMindControlled &&
                Mathf.Abs(zombie.theZombieRow - source.thePlantRow) <= 1 && affected.Add(zombie))
                zombie.TakeDamage((int)DamageType.NormalAll, 1800);
        }
    }
    public virtual void OnSelect(Board board)
    {
    }
}
