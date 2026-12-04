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
public class TravelRoguePlantData
{
    public int quality;
    public List<TravelRogueEquipmentId> equipment = new List<TravelRogueEquipmentId>();
    public List<string> equipmentSources = new List<string>();
    public bool equipmentPrivilegeCaptured;
    public List<string> ultimateSources = new List<string>();
    public TravelRogueEquipmentPlantState combat;
    public List<TravelRoguePlantMaterial> materials = new List<TravelRoguePlantMaterial>();

    public TravelRoguePlantData()
    {
    }
    public bool CanSynchronize(PlantType type, TravelRoguePlantData snapshot)
    {
        return SynchronizationUnits(type, snapshot) > 0;
    }
    public TravelRoguePlantData Copy()
    {
        var copy = new TravelRoguePlantData
        {
            quality = quality,
            equipmentPrivilegeCaptured = equipmentPrivilegeCaptured,
            equipment = equipment != null ? new List<TravelRogueEquipmentId>(equipment) : new List<TravelRogueEquipmentId>(),
            equipmentSources = equipmentSources != null ? new List<string>(equipmentSources) : new List<string>(),
            ultimateSources = ultimateSources != null ? new List<string>(ultimateSources) : new List<string>(),
            materials = new List<TravelRoguePlantMaterial>(),
            combat = combat != null ? combat.Copy() : null
        };
        if (materials != null)
        {
            for (int i = 0; i < materials.Count; i++)
                if (materials[i] != null) copy.materials.Add(materials[i].Copy());
        }
        return copy;
    }
    public static int FusionQuality(List<TravelRoguePlantMaterial> materials)
    {
        if (materials == null || materials.Count == 0) return 1;
        int maxQ = 1;
        for (int i = 0; i < materials.Count; i++)
            if (materials[i] != null && materials[i].quality > maxQ) maxQ = materials[i].quality;
        return Mathf.Clamp(maxQ, 1, TravelRogueConfig.maxCardQuality);
    }
    public void RecordType(PlantType type)
    {
        if (materials == null) materials = new List<TravelRoguePlantMaterial>();
        if (materials.Count == 0)
        {
            materials.Add(new TravelRoguePlantMaterial
            {
                quality = Mathf.Max(1, quality),
                path = new List<PlantType> { type },
                equipment = equipment != null ? new List<TravelRogueEquipmentId>(equipment) : new List<TravelRogueEquipmentId>(),
                equipmentSources = equipmentSources != null ? new List<string>(equipmentSources) : new List<string>(),
                ultimateSources = ultimateSources != null ? new List<string>(ultimateSources) : new List<string>()
            });
            return;
        }
        for (int i = 0; i < materials.Count; i++)
        {
            var m = materials[i];
            if (m == null) continue;
            m.path ??= new List<PlantType>();
            if (!m.path.Contains(type)) m.path.Add(type);
        }
    }
    public int SynchronizationUnits(PlantType type, TravelRoguePlantData snapshot)
    {
        if (snapshot == null || materials == null) return 0;
        int total = 0;
        for (int i = 0; i < materials.Count; i++)
        {
            var m = materials[i];
            if (m != null && m.path != null && m.path.Contains(type))
                total += m.SynchronizationUnits(snapshot, quality);
        }
        return total;
    }
    public bool Synchronize(PlantType type, TravelRoguePlantData snapshot)
    {
        if (!CanSynchronize(type, snapshot)) return false;
        bool updated = false;
        for (int i = 0; i < materials.Count; i++)
        {
            var m = materials[i];
            if (m != null && m.path != null && m.path.Contains(type))
            {
                m.UpdateSnapshot(snapshot);
                updated = true;
            }
        }
        if (!updated) return false;
        quality = Mathf.Max(quality, FusionQuality(materials));
        if (snapshot.equipment != null && snapshot.equipment.Count > 0)
        {
            equipment ??= new List<TravelRogueEquipmentId>();
            equipmentSources ??= new List<string>();
            while (equipmentSources.Count < equipment.Count)
                equipmentSources.Add(string.Empty);
            if (equipmentSources.Count > equipment.Count)
                equipmentSources.RemoveRange(equipment.Count, equipmentSources.Count - equipment.Count);
            for (int i = 0; i < snapshot.equipment.Count && equipment.Count < 3; i++)
            {
                var eq = snapshot.equipment[i];
                if (!equipment.Contains(eq))
                {
                    equipment.Add(eq);
                    string src = (snapshot.equipmentSources != null && i < snapshot.equipmentSources.Count) ? snapshot.equipmentSources[i] : string.Empty;
                    equipmentSources.Add(src);
                }
            }
        }
        return true;
    }
}
