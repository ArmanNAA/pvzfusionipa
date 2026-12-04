using System;
using System.Collections;
using System.IO;
using System.Linq;
using GameLevel.RogueShooting;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using static Port41EngineeringTests;
using Object = UnityEngine.Object;

public static class Port41Round17Tests
{
    public static void TestE20()
    {
        Port41Round17NavigationTests.Run();
        Port41Round17TouchTests.Run();
        Port41Round17SecondaryTests.Run();
        foreach (string name in new[] { "HoverGardenPanel", "HoverGardenInterface", "AdvantureEvolutionMenu",
                     "AlmanacShootingMenu", "MultipleChoiceMenu3", "ShopOddsPopup" })
        {
            var view = Resources.Load<GameObject>("ui/prefabs/" + name);
            Require(view != null, $"E20 authored view {name}.");
            Require(view.GetComponentsInChildren<Transform>(true).All(t =>
                GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject) == 0),
                $"E20 {name} resolves all scripts.");
            Require(view.GetComponentsInChildren<TMP_Text>(true).All(text => text.font != null),
                $"E20 {name} has explicit fonts.");
        }
        Debug.Log("[E20 PASS] Default 4.1 UI, lawn touch hit testing, and authored mode views.");
    }

    public static IEnumerator RunLive() => Port41Round4PlayRunner.RunSuites(17,
        ("4.1 default menu and pause navigation", Port41Round17NavigationTests.RunLive()),
        ("Bottom row 4.1 HUD touch", Port41Round17TouchTests.RunLive()),
        ("Secondary mode input and HUD", Port41Round17SecondaryTests.RunLive()),
        ("Hover, evolution, shooting and shop views", TestViewsLive()));

    private static IEnumerator TestViewsLive()
    {
        string sandbox = Port41VerificationPaths.Scratch("E20-views-" + Guid.NewGuid().ToString("N"));
        using var profile = EvolutionSaveProfiles.UseTestDirectory(sandbox);
        var host = new GameObject("E20 mode views", typeof(Canvas), typeof(GraphicRaycaster), typeof(EventSystem));
        var events = host.GetComponent<EventSystem>();
        host.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        try
        {
            var hover = Open<HoverGardenInterface>(host.transform, "HoverGardenInterface");
            yield return null;
            yield return null;
            Require(hover.Owner?.Run != null, "E20 the authored hover garden mounted its actual saved model.");
            hover.Owner.Run.researchPoints = 14;
            hover.RefreshBalances();
            Require(hover.ResearchButton != null, "E20 the authored hover research control exists.");
            Tap(hover.ResearchButton, events, 71);
            yield return null;
            var panel = host.GetComponentInChildren<HoverGardenPanel>();
            Require(panel != null && panel.Owner == hover.Owner && panel.Research.gameObject.activeInHierarchy
                && panel.ResearchBalance.text.Contains("14"),
                "E20 iOS pointer opens the actual Research panel and binds the same balance.");
            panel.PopMenu();
            yield return null;
            Require(hover.isActiveAndEnabled, "E20 closing research restores the hover HUD.");
            Object.DestroyImmediate(hover.gameObject);
            yield return null;
            yield return null;

            var evolution = Open<AdvantureEvolutionMenu>(host.transform, "AdvantureEvolutionMenu");
            var progression = M13ProgressionView.Mount(evolution.gameObject, false);
            yield return null;
            Require(progression != null && progression.Nodes.Count > 0, "E20 authored evolution has data-backed routes.");
            progression.Nodes[0].OnPointerClick(Pointer(events, 72));
            Require(evolution.rolledCustomizedPlant != null && progression.DetailText.text.Contains("伤害"),
                "E20 pointer selection updates the authored stage model and route text.");
            Object.DestroyImmediate(evolution.gameObject);
            yield return null;

            var shooting = Open<AlmanacShootingMenu>(host.transform, "AlmanacShootingMenu");
            Require(shooting.Catalog?.Roots.Count > 0 && shooting.Catalog.GetPlant(shooting.SelectedRoot) != null,
                "E20 the authored shooting guide projects real catalog data onto its selected root.");
            shooting.PopMenu();
            Require(!shooting.gameObject.activeSelf, "E20 shooting guide returns through BaseMenu without recursion.");
            Object.DestroyImmediate(shooting.gameObject);
            yield return null;

            var owner = new GameObject("E20 travel model", typeof(TravelRogueManager)).GetComponent<TravelRogueManager>();
            owner.transform.SetParent(host.transform, false);
            var shop = Open<MultipleChoiceMenu3>(host.transform, "MultipleChoiceMenu3");
            var prep = shop.GetComponentInChildren<TravelRoguePreparation>(true);
            Require(prep != null, "E20 authored shop references a preparation view.");
            prep.Bind(owner);
            var card = prep.GetComponentInChildren<TravelRogueCardSlot>(true);
            Require(card != null, "E20 authored preparation includes card slots.");
            card.Render(new TravelRogueCardData { id = 1, plant = (MixData.PlantType)0, quality = 1 });
            Require(card.Card != null && card.GetComponentsInChildren<TMP_Text>(true)
                .Any(label => label.text.Contains(AlmanacMgr.GetPlantName(0))),
                "E20 staged card metadata binds to a visible, non-raycasting caption.");
            var odds = TravelRogueShopOddsPopup.Create(host.transform);
            Require(odds != null, "E20 authored odds popup loads.");
            odds.Show(owner, shop);
            yield return null;
            Require(odds.isActiveAndEnabled && !UIModalInput.CanReceive(shop)
                && Mathf.Abs(owner.ShopQualityOdds(1).Sum() - 1f) < 0.001f
                && odds.GetComponentsInChildren<TMP_Text>(true).Any(label => label.text.Contains("%")),
                "E20 real odds rows read normalized configuration and capture input.");
            odds.Hide();
            yield return null;
            Require(UIModalInput.CanReceive(shop), "E20 hiding odds restores the shop as input owner.");
            var animation = shop.GetComponentInChildren<TravelRogueShopAnimator>(true);
            Require(animation != null, "E20 authored shop animation is bound.");
            int completions = 0;
            animation.Play("Refresh", () => completions++, null);
            float deadline = Time.realtimeSinceStartup + 4f;
            while (animation.Playing && Time.realtimeSinceStartup < deadline) yield return null;
            Require(completions == 1, "E20 the authored shop animation completes once.");
        }
        finally
        {
            Object.DestroyImmediate(host);
            if (Directory.Exists(sandbox)) Directory.Delete(sandbox, true);
        }
        yield return null;
        Debug.Log("[E20 VIEWS LIVE PASS] Authored hover research, evolution stage, shooting guide, card slots and shop odds.");
    }

    private static T Open<T>(Transform parent, string name) where T : BaseMenu
    {
        var asset = Resources.Load<GameObject>("ui/prefabs/" + name);
        Require(asset != null, $"E20 actual menu {name} is available.");
        var view = Object.Instantiate(asset, parent, false);
        view.SetActive(true);
        return view.GetComponent<T>();
    }

    private static PointerEventData Pointer(EventSystem events, int id) => new PointerEventData(events)
    {
        pointerId = id, button = PointerEventData.InputButton.Left
    };

    private static void Tap(TheButton button, EventSystem events, int id)
    {
        var pointer = Pointer(events, id);
        button.OnPointerDown(pointer);
        button.OnPointerUp(pointer);
        button.OnPointerClick(pointer);
    }
}
