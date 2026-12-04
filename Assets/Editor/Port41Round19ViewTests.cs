using System;
using System.Collections;
using System.IO;
using System.Linq;
using GameLevel.Abyss;
using GameLevel.RogueShooting;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using static Port41EngineeringTests;
using Object = UnityEngine.Object;

public static class Port41Round19ViewTests
{
    private static readonly string[] Menus =
    {
        "AlmanacPlantMenu", "AlmanacZombieMenu", "AlmanacShootingMenu", "EveBuffMenu",
        "PlayerShootingMenu", "AbyssStorageMenu", "HoverGardenInterface"
    };

    public static void Run()
    {
        foreach (string name in Menus)
        {
            var prefab = Resources.Load<GameObject>("ui/prefabs/" + name);
            Require(prefab != null && prefab.GetComponent<BaseMenu>() != null, $"E22 loads the authored {name}.");
            Require(prefab.GetComponentsInChildren<Transform>(true).All(node =>
                GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(node.gameObject) == 0),
                $"E22 {name} has no missing scripts.");
            Require(prefab.GetComponentsInChildren<TMP_Text>(true).All(label =>
                label.font != null && label.fontSharedMaterial != null), $"E22 {name} has its assigned fonts.");
        }

        Require(EveBuffData.GetDescription(EveBuff.强力打击).Contains("50%")
            && PlayerShootingData.WeaponPlantPairs.ContainsKey(PlayerWeaponType.Pea),
            "E22 real Eve and shooting presentation data is available.");
    }

    public static IEnumerator RunLive()
    {
        var originalEve = EveManager.Instance;
        var host = new GameObject("E22 corrected view fixture", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        host.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = host.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        Rect safe = new Rect(68, 23, 1939, 1481);
        using var viewport = IOSDisplayAdapter.UseEditorViewport(safe, 2048, 1536);
        string sandbox = Port41VerificationPaths.Scratch("E22-views-" + Guid.NewGuid().ToString("N"));
        using var saves = EvolutionSaveProfiles.UseTestDirectory(sandbox, _ => { });
        try
        {
            var plants = Open<AlmanacPlantMenu>(host);
            yield return null;
            Require(plants.window.currentPlantType == MixData.PlantType.Peashooter &&
                HasPortrait(plants.window.background.transform) &&
                AlmanacMgr.TryGetLatestPlantInfo(0, out var pea) &&
                plants.window.showedPlantIntroduce.text == AlmanacMgr.GetLatestDisplayDescription(pea),
                "E22 the real plant almanac opens with the localized Peashooter and portrait.");
            plants.window.InitWindow(MixData.PlantType.SunFlower);
            Require(HasPortrait(plants.window.background.transform) &&
                plants.window.showedPlantName.Any(label => label != null && label.text.StartsWith(AlmanacMgr.GetLatestPlantName(1), StringComparison.Ordinal)),
                "E22 planting almanac card selection changes the name and preview.");
            plants.PopMenu();

            var zombies = Open<AlmanacZombieMenu>(host);
            yield return null;
            Require(HasPortrait(zombies.window.background.transform) &&
                !string.IsNullOrWhiteSpace(zombies.window.showedZombieIntroduce.text)
                && !zombies.window.showedZombieIntroduce.text.Contains("超级樱桃射手"),
                "E22 the authored zombie window replaces its placeholder with real data and portrait.");
            zombies.PopMenu();

            var shooting = Open<AlmanacShootingMenu>(host);
            yield return null;
            Require(shooting.Catalog != null && shooting.basicContent.GetComponentsInChildren<Button>().Length == shooting.Catalog.Roots.Count
                && shooting.routesContent.GetComponentsInChildren<Button>().Length > 0
                && shooting.buffsContent.GetComponentsInChildren<Button>().Any(button => button.interactable)
                && !shooting.basicCount.enableWordWrapping
                && shooting.coinBalance.text.StartsWith("诸神币：", StringComparison.Ordinal),
                "E22 the shooting almanac renders actual base plants, routes, and selectable bonuses.");
            var withBuffs = shooting.Catalog.Roots.Concat(shooting.Catalog.Roots
                .SelectMany(type => shooting.Catalog.GetRoutes(type)).SelectMany(route => route))
                .First(type => shooting.Catalog.GetPlant(type)?.Buffs.Count > 0);
            shooting.SelectPlant(withBuffs);
            Require(shooting.buffsContent.GetComponentsInChildren<Button>().Any(button => button.interactable),
                "E22 available modifiers have real selectable rows.");
            shooting.PopMenu();

            var eve = host.AddComponent<EveManager>();
            eve.newEveData = new NewEveData();
            var offers = Open<EveBuffMenu>(host);
            yield return null;
            Require(offers.windows.Where(window => window != null && window.isActiveAndEnabled).All(option =>
                option.title != null && option.title.text == option.buffType.ToString()
                && option.introduce.text == EveBuffData.GetDescription(option.buffType)
                && HasPortrait(option.axis)),
                "E22 Eve cards use the offered real data and portraits.");
            var first = offers.windows.First(item => item != null && item.isActiveAndEnabled);
            offers.SelectOption(first);
            Require(eve.newEveData.CheckBuff(first.buffType, eve.newEveData.selectedRow),
                "E22 the Eve choice is stored for the selected row.");

            var loadout = Open<PlayerShootingMenu>(host);
            yield return null;
            Require(loadout.options.Where(window => window != null && window.isActiveAndEnabled).All(option =>
                option.set && option.title != null && !string.IsNullOrEmpty(option.title.text)
                && option.introduce.text.Contains("伤害") && HasPortrait(option.axis)),
                "E22 shooting weapon slots use registered weapon data and plant portraits.");
            loadout.PopMenu();

            var owned = EvolutionModeSaves.Current.LoadAbyss();
            owned.currentPlants.Clear();
            owned.currentPlants.Add(MixData.PlantType.Peashooter);
            owned.currentPlants.Add(MixData.PlantType.Peashooter);
            owned.currentPlants.Add(MixData.PlantType.SunFlower);
            Require(EvolutionModeSaves.Current.SaveAbyss(owned), "E22 real owned cards can be saved in an isolated profile.");
            var warehouse = Open<AbyssStorageMenu>(host);
            yield return null;
            var storageCards = warehouse.GetComponentsInChildren<TheCard>(true).Where(c => c != null && c.gameObject.activeInHierarchy).ToArray();
            Require(storageCards.Length == 3 && storageCards.Count(c => c.thePlantType == MixData.PlantType.Peashooter) == 2
                && storageCards.All(c => c.GetComponentsInChildren<Image>(true).Any(img => img.sprite != null)),
                "E22 the warehouse uses owned cards with real previews.");
            warehouse.PopMenu();

            var hover = Open<HoverGardenInterface>(host);
            yield return null;
            yield return null;
            Require(hover.Products != null && hover.Products.Length > 0,
                "E22 the authored Hover Garden product cards deserialize into their real slot bindings.");
            var potOffers = hover.Products.Where(product => product != null && product.Tool == HoverGardenTool.Pot)
                .OrderBy(product => product.Quality).ToArray();
            Require(potOffers.Select(product => product.Name.text).SequenceEqual(
                new[] { "普通花盆", "白银花盆", "黄金花盆", "钻石花盆", "七彩花盆" })
                && potOffers.All(product => product.Icon.sprite != null && SeparateProductText(product))
                && potOffers.Select(product => product.Icon.color).Distinct().Count() == 5,
                "E22 the hover garden sidebar shows the five distinct real flowerpot qualities.");
            hover.PopMenu();

            Debug.Log("[E22 VIEWS PASS] Real almanac, Eve/loadout, warehouse and hover garden bindings.");
        }
        finally
        {
            EveManager.Instance = originalEve;
            host.SetActive(false);
            Object.Destroy(host);
            if (Directory.Exists(sandbox)) Directory.Delete(sandbox, true);
        }
        yield return null;
    }

    private static T Open<T>(GameObject host) where T : BaseMenu
    {
        var prefab = Resources.Load<GameObject>("ui/prefabs/" + typeof(T).Name);
        var target = Object.Instantiate(prefab, host.transform, false);
        target.SetActive(true);
        return target.GetComponent<T>();
    }

    private static bool SeparateProductText(HoverGardenPanel.Product product)
    {
        var lane = product.Description?.rectTransform;
        var swatch = product.QualityMark?.rectTransform;
        var purchase = product.Button?.HitGraphic?.rectTransform;
        if (lane == null || swatch == null || purchase == null) return false;

        float left = lane.anchoredPosition.x - lane.rect.width * .5f;
        float right = lane.anchoredPosition.x + lane.rect.width * .5f;
        return left > swatch.anchoredPosition.x + swatch.rect.width * .5f &&
            right < purchase.anchoredPosition.x - purchase.rect.width * .5f;
    }

    private static bool HasPortrait(Transform frame) =>
        frame != null && (frame.Find("PreviewImage") ?? frame.Find("Almanac portrait"))?.GetComponent<Image>() is Image image &&
        image.enabled && image.sprite != null && !image.raycastTarget;
}
