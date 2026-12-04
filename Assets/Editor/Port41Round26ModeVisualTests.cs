using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using GardenTerrain;
using TMPro;
using UnityEngine;
using UnityEngine.Tilemaps;
using UnityEngine.UI;
using Object = UnityEngine.Object;
using static Port41EngineeringTests;

public static class Port41Round26ModeVisualTests
{
    public static IEnumerator RunLive(Camera camera, Port41Round20TouchInput input, Action<string> capture)
    {
        yield return Port41Round25GrandUnificationTests.Tower(camera, input, name =>
        {
            switch (name)
            {
                case "r25-tower-upgrade":
                    VerifyTowerUpgrade(camera);
                    capture("r26-tower-upgrade");
                    break;
                case "r25-tower-wave":
                    capture("r26-tower-wave");
                    CapturePoolPhases(capture);
                    break;
            }
        });
        yield return Port41Round25EveTests.RunLive(camera, input, name =>
        {
            VerifyEveControls(camera, name == "r25-eve-buff-selection");
            capture(name.Replace("r25-", "r26-"));
        }, exerciseTeamPicker: true);
        Debug.Log("[E29 TOWER EVE VISUAL PASS] Real tower touch upgrade and close, continuous pool phases, legacy IZ controls inactive, and Eve team picker isolation.");
    }

    private static void VerifyTowerUpgrade(Camera camera)
    {
        Canvas.ForceUpdateCanvases();
        var menu = TowerUpgradeMenu.Instance;
        Require(menu != null && menu.plant != null, "E29 captures the actual active Tower upgrade modal.");
        var labels = new List<TMP_Text> { menu.des, menu.des2 };
        SelectOption(menu.upgrade1, "基础升级", labels);
        SelectOption(menu.upgrade2, "路线1", labels);
        SelectOption(menu.upgrade3, "路线2", labels);
        var close = menu.transform.Find("SeedLibrary/Cancel/Text")?.GetComponent<TMP_Text>();
        Require(close != null && close.text == "关闭", "E29 Tower close uses touch-first copy.");
        labels.Add(close);
        foreach (var label in labels)
        {
            Require(label != null && label.isActiveAndEnabled && !string.IsNullOrWhiteSpace(label.text),
                "E29 each Tower field renders populated copy.");
            label.ForceMeshUpdate();
            Require(!label.isTextOverflowing, $"E29 {label.name} must fit {label.text}.");
        }
        RequireSeparate(camera, labels.Select(label => label.rectTransform), "Tower title, price, branch and stat rows");
    }

    private static void SelectOption(GameObject option, string expectedTitle, ICollection<TMP_Text> labels)
    {
        var title = option.transform.Find("Text").GetComponent<TMP_Text>();
        var price = option.GetComponentsInChildren<TMP_Text>().SingleOrDefault(label => label.name == "text2");
        int minPrice = expectedTitle == "基础升级" ? 40 : 100;
        Require(title.text == expectedTitle && price != null && int.TryParse(price.text, out int value) && value >= minPrice,
            $"E29 {expectedTitle} and its live price use two authored regions.");
        Require(option.GetComponentsInChildren<TMP_Text>().Length == 2, "E29 stale Tower captions are inactive.");
        labels.Add(title);
        labels.Add(price);
    }

    private static void CapturePoolPhases(Action<string> capture)
    {
        var board = Board.Instance;
        var pool = board.GetComponentsInChildren<DualGridTerrainMulti>().FirstOrDefault(t => t.waterLogicTile != null);
        Require(pool != null && pool.logicMap != null && pool.renderMap != null,
            "E29 pool evaluation uses the actual ClassicTowerLawn2 tilemaps.");
        var water = pool.materials.Single(entry => entry.logicTile == pool.waterLogicTile);
        int interiorWater = 0;
        foreach (var cell in pool.logicMap.cellBounds.allPositionsWithin)
        {
            if (pool.logicMap.GetTile(cell) != pool.waterLogicTile
                || pool.logicMap.GetTile(cell + Vector3Int.up) != pool.waterLogicTile
                || pool.logicMap.GetTile(cell + Vector3Int.right) != pool.waterLogicTile
                || pool.logicMap.GetTile(cell + Vector3Int.up + Vector3Int.right) != pool.waterLogicTile)
                continue;
            Require(pool.renderMap.GetTile(cell) == water.pureTile, "E29 water keeps its authored pure tile at interior samples.");
            interiorWater++;
        }
        var renderer = pool.renderMap.GetComponent<TilemapRenderer>();
        var authored = renderer != null ? renderer.sharedMaterial : null;
        Require(interiorWater > 0 && authored != null && authored.shader.name == "GardenTerrain/Animated Pool Surface"
            && authored.GetFloat("_RippleStrength") > 0f && authored.GetFloat("_WaterStrength") > 0f,
            "E29 actual pool exists and retains live water animation.");
        var sampled = new Material(authored);
        try
        {
            renderer.sharedMaterial = sampled;
            sampled.SetFloat("_PreviewTime", .2f);
            capture("r26-tower-water-turn-1");
            sampled.SetFloat("_PreviewTime", 1.9f);
            capture("r26-tower-water-turn-2");
        }
        finally
        {
            renderer.sharedMaterial = authored;
            Object.Destroy(sampled);
        }
    }

    private static void VerifyEveControls(Camera camera, bool pickingBuff)
    {
        Canvas.ForceUpdateCanvases();
        var toolbar = IZBottomMenu.Instance;
        Require(toolbar != null, "E29 pictured Eve gameplay uses its real IZ mode toolbar.");
        foreach (var path in new[] { "SlowTrigger", "BackToMenu", "MoneyBank/BeanCount", "MoneyBank/BeanCount_1" })
        {
            var legacy = toolbar.transform.Find(path);
            Require(legacy == null || !legacy.gameObject.activeInHierarchy, $"E29 legacy lawn control {path} is absent.");
        }

        var root = InGameUI_IZ.Instance;
        // HUD setup replaces the legacy UIButton handlers with Selectable Buttons.
        var pause = root != null ? root.transform.Find("Pause")?.GetComponent<Button>() : null;
        var cards = root != null && root.zombieCardButton != null
            ? root.zombieCardButton.GetComponent<Button>() : null;
        Require(pause != null && pause.isActiveAndEnabled && pause.IsInteractable()
            && cards != null && cards.isActiveAndEnabled && cards.IsInteractable(),
            "E29 keeps the active pause and card controls on the actual upper IZ HUD.");
        var groups = new List<RectTransform>();
        foreach (var name in new[] { "Options", "EveOptions", "NewEveOptions" })
        {
            var panel = toolbar.transform.Find(name);
            if (panel == null || !panel.gameObject.activeInHierarchy) continue;
            var visibility = panel.GetComponent<CanvasGroup>();
            Require(visibility != null && (pickingBuff
                    ? visibility.alpha == 0f && !visibility.blocksRaycasts
                    : visibility.alpha == 1f && visibility.blocksRaycasts),
                $"E29 {name} always has the matching visible and interactive state.");
            if (!pickingBuff)
            {
                groups.AddRange(panel.GetComponentsInChildren<UIButton>().Where(button => button.isActiveAndEnabled)
                    .Select(button => button.HitGraphic.rectTransform));
                foreach (var label in panel.GetComponentsInChildren<TMP_Text>())
                {
                    label.ForceMeshUpdate();
                    Require(!label.isTextOverflowing, $"E29 Eve caption '{label.text}' fits inside its control.");
                }
            }
        }
        if (!pickingBuff)
        {
            Require(groups.Count > 4, "E29 Eve still exposes both mode navigation and active commands.");
            RequireSeparate(camera, groups, "Eve team and mode controls");
        }
        else
        {
            var picker = Object.FindObjectOfType<EveBuffMenu>();
            Require(picker != null && picker.quitButton != null && !picker.quitButton.activeInHierarchy,
                "E29 the live Eve draft requires a choice.");
            var choices = picker.windows.Where(window => window != null && window.isActiveAndEnabled)
                .Select(window => window.HitGraphic.rectTransform);
            RequireSeparate(camera, choices, "Eve active choices");
        }
    }

    private static void RequireSeparate(Camera camera, IEnumerable<RectTransform> controls, string description)
    {
        var bounds = new List<Rect>();
        var corners = new Vector3[4];
        Rect frame = camera.pixelRect;
        foreach (var rect in controls)
        {
            rect.GetWorldCorners(corners);
            Vector2 min = frame.max, max = frame.min;
            foreach (var corner in corners)
            {
                Vector2 point = RectTransformUtility.WorldToScreenPoint(camera, corner);
                min = Vector2.Min(min, point);
                max = Vector2.Max(max, point);
            }
            var area = Rect.MinMaxRect(min.x, min.y, max.x, max.y);
            Require(area.width > 0f && area.height > 0f
                && area.xMin >= frame.xMin - 1f && area.xMax <= frame.xMax + 1f
                && area.yMin >= frame.yMin - 1f && area.yMax <= frame.yMax + 1f,
                $"E29 {description} stays in frame at {rect.name}: {area}.");
            Require(!bounds.Any(previous => previous.Overlaps(area)), $"E29 {description} must not collide at {rect.name}.");
            bounds.Add(area);
        }
    }
}
