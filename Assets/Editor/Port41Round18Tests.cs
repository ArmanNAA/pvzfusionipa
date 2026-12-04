using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;
using static Port41EngineeringTests;
using Object = UnityEngine.Object;

public static class Port41Round18Tests
{
    public static void TestE21()
    {
        Port41Round18InventoryTests.Run();
        var deck = new TravelRogueRunData { shopLevel = 1 };
        Require(deck.CardLimit == 6, "E21 authored first shop level opens six active slots.");
        deck.shopLevel = 9;
        Require(deck.CardLimit == 14 && TravelRogueConfig.Instance != null && HoverGardenConfig.Instance != null,
            "E21 the expanded deck and authentic mode configurations load.");
        Debug.Log("[E21 PASS] Full iPad prefab geometry and preserved card capacity.");
    }

    public static IEnumerator RunLive() => Port41Round4PlayRunner.RunSuites(18,
        ("4:3 rendered views and interaction", Port41Round18VisualTests.RunLive()),
        ("Travel equip and Hover Garden purchase", TestGameplayLive()));

    private static IEnumerator TestGameplayLive()
    {
        string sandbox = Port41VerificationPaths.Scratch("E21-mode-data-" + Guid.NewGuid().ToString("N"));
        using var profile = EvolutionSaveProfiles.UseTestDirectory(sandbox);
        var travelRoot = new GameObject("E21 travel equipment owner");
        var runField = typeof(TravelRogueManager).GetField("run", BindingFlags.Static | BindingFlags.NonPublic);
        Require(runField != null, "E21 finds the existing owner model for the isolated travel test.");
        var previous = runField.GetValue(null);
        var previousOwner = TravelRogueManager.Instance;
        GameObject garden = null;
        try
        {
            var travel = travelRoot.AddComponent<TravelRogueManager>();
            var deck = new TravelRogueRunData { shopLevel = 1 };
            var plant = new TravelRogueCardData { id = 1, plant = MixData.PlantType.Peashooter, quality = 1, reserve = true, slot = 0 };
            var item = TravelRogueEquipmentId.TacticalKnife;
            Require(TravelRogueConfig.Instance.Equipment(item) != null, "E21 uses the authored equipment definition.");
            deck.cards.Add(plant);
            deck.AddInventory(item, "E21-equipment");
            runField.SetValue(null, deck);
            Require(deck.CardLimit > 0 && !deck.MoveCard(true, 0, false, deck.CardLimit)
                && deck.MoveCard(true, 0, false, deck.CardLimit - 1) && deck.ActiveCards.Single() == plant,
                "E21 the real deck accepts the last available active slot and rejects the next one.");
            Require(travel.EquipToCard(plant, 0) && deck.inventory.Count == 0 && plant.equipment.Single() == item
                && plant.equipmentSources.Single() == "E21-equipment" && deck.ActiveCards.Contains(plant),
                "E21 real equip consumes one inventory item and preserves the active card and provenance.");
            Object.DestroyImmediate(travelRoot);
            travelRoot = null;
            runField.SetValue(null, previous);
            TravelRogueManager.Instance = previousOwner;
            yield return null;

            var scene = Resources.Load<GameObject>("background/sprites/GardenBattle");
            Require(scene != null, "E21 genuine garden world exists.");
            garden = Object.Instantiate(scene);
            var hover = garden.GetComponent<HoverGardenManager>() ?? garden.AddComponent<HoverGardenManager>();
            var run = hover.LoadLocalProgress();
            int cost = hover.ToolPrice(HoverGardenTool.Pot, 1);
            Require(cost > 0 && hover.IsToolUnlocked(HoverGardenTool.Pot), "E21 actual configuration yields an unlocked priced pot.");
            run.totalSun = cost;
            run.spentSun = 0f;
            int priorTools = run.tools.Count;
            Require(hover.BuyTool(HoverGardenTool.Pot, 1) && run.tools.Count == priorTools + 1
                && run.tools.Last().tool == HoverGardenTool.Pot && run.tools.Last().quality == 1
                && Mathf.Approximately(run.spentSun, cost), "E21 the affordable purchase updates the real inventory and sun.");
            Require(!hover.BuyTool(HoverGardenTool.Pot, 1) && run.tools.Count == priorTools + 1
                && Mathf.Approximately(run.spentSun, cost), "E21 an unaffordable buy leaves inventory and currency intact.");
            Debug.Log($"[E21 GAMEPLAY LIVE PASS] Travel active slot 6 and authored equipment verified, garden pot cost {cost} paid once.");
        }
        finally
        {
            if (garden != null) Object.DestroyImmediate(garden);
            if (travelRoot != null) Object.DestroyImmediate(travelRoot);
            runField.SetValue(null, previous);
            TravelRogueManager.Instance = previousOwner;
            if (Directory.Exists(sandbox)) Directory.Delete(sandbox, true);
        }
        yield return null;
    }
}
