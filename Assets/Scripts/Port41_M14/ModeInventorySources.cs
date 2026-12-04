using System;
using System.Collections.Generic;
using System.Linq;
using UI;
using UnityEngine;
using PlantType = MixData.PlantType;

public static class ModeInventorySources
{
    public static Sprite PlantPortrait(int id)
    {
        var prefab = GameAPP.prePlantPrefab[id];
        var renderer = prefab == null ? null : prefab.GetComponentInChildren<SpriteRenderer>(true);
        return renderer == null ? null : renderer.sprite;
    }

    public static ModeInventoryPanel.Entry Plant(PlantType type, string category, string rarity,
        string notes = null, Action select = null)
    {
        int id = (int)type;
        string name = AlmanacMgr.GetLatestPlantName(id);
        string description = AlmanacMgr.TryGetLatestPlantInfo(id, out var info)
            ? AlmanacMgr.GetLatestDisplayDescription(info) : name;
        if (!string.IsNullOrEmpty(notes)) description = notes + "\n\n" + description;
        return new ModeInventoryPanel.Entry(id.ToString(), name, description, category, rarity, select);
    }

    public static IEnumerable<ModeInventoryPanel.Entry> Travel(TravelRogueConfig config)
    {
        foreach (TravelUnlocks item in Enum.GetValues(typeof(TravelUnlocks)))
            yield return EnumEntry(item, "植物解锁");
        foreach (AdvBuff item in Enum.GetValues(typeof(AdvBuff)))
            yield return EnumEntry(item, "进阶词条", FindDescription(TravelMgr.AdvBuffData, item));
        foreach (UltiBuff item in Enum.GetValues(typeof(UltiBuff)).Cast<UltiBuff>().Distinct())
            yield return EnumEntry(item, "究极词条");
        foreach (TravelDebuff item in Enum.GetValues(typeof(TravelDebuff)))
            yield return EnumEntry(item, "负面词条", FindDescription(TravelMgr.DeBuffData, item));
        foreach (InvestBuff item in Enum.GetValues(typeof(InvestBuff)))
        {
            string description = null;
            if (TravelMgr.InvestBuffsData != null && TravelMgr.InvestBuffsData.TryGetValue(item, out var data))
                description = data?.Description;
            yield return EnumEntry(item, "投资词条", description);
        }
        if (config != null && config.equipment != null)
            foreach (var entry in config.equipment)
            {
                if (entry == null || string.IsNullOrWhiteSpace(entry.name)) continue;
                yield return new ModeInventoryPanel.Entry(entry.id.ToString(), entry.name, entry.effect,
                    "装备", entry.basic ? "基础" : "进阶");
            }
    }

    public static string CategoryFor(BuffType type)
    {
        switch (type)
        {
            case BuffType.UnlockPlant: return "植物解锁";
            case BuffType.AdvancedBuff: return "进阶词条";
            case BuffType.UltimateBuff: return "究极词条";
            case BuffType.Debuff: return "负面词条";
            case BuffType.InvestmentBuff: return "投资词条";
            default: return "";
        }
    }

    public static MultipleChoiceMenu3.Option ToOption(ModeInventoryPanel.Entry entry)
    {
        return new MultipleChoiceMenu3.Option
        {
            title = entry.Title,
            text = entry.Description,
            category = entry.Category,
            showPreview = false,
            click = entry.Select
        };
    }

    private static string FindDescription<T>(Dictionary<T, BaseBuff<T>> entries, T key) =>
        entries != null && entries.TryGetValue(key, out var entry) ? entry?.Description : null;

    private static ModeInventoryPanel.Entry EnumEntry<T>(T value, string category, string description = null)
        where T : Enum
    {
        string text = value.ToString();
        string title = text;
        int prefix = text.IndexOf('_');
        if (prefix >= 0 && prefix + 1 < text.Length) title = text.Substring(prefix + 1);
        return new ModeInventoryPanel.Entry(Convert.ToInt64(value).ToString(), title,
            string.IsNullOrWhiteSpace(description) ? title : description, category, "");
    }
}
