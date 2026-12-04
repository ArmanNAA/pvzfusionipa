using System.Collections;
using System.Linq;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class M14ModeMenuEntry : MonoBehaviour
{
    private static readonly string[] Paths =
    {
        "ui/prefabs/TravelMenu", "ui/prefabs/AbyssMenu", "ui/prefabs/TowerMenu",
        "ui/prefabs/TreasureMainMenu", "ui/prefabs/PlayerSaveMenu", "ui/prefabs/LevelSaveMenu"
    };

    private static readonly string[] Labels = { "旅行", "深渊", "塔防", "宝藏", "玩家存档", "关卡存档" };
    private bool opening;
    private bool ownsMode;

    public static void Attach(GameObject title)
    {
        if (title == null || title.GetComponent<M14ModeMenuEntry>() != null) return;
        var entry = title.AddComponent<M14ModeMenuEntry>();
        var button = EvolutionCardPanel.CreateToggle(title.transform, "模式与存档", new Vector2(-24f, -324f), entry.Show);
        UISafeAreaAdapter.EnsureTouchTarget(button.targetGraphic);
    }

    private void Show()
    {
        if (opening || GameAPP.board != null) return;
        EvolutionCardPanel panel = null;
        panel = EvolutionCardPanel.Open(transform, "模式与存档", new[] { "全部" },
            _ => Enumerable.Range(0, Paths.Length).ToList(), id => Labels[id], id =>
            {
                if (opening) return;
                var prefab = Resources.Load<GameObject>(Paths[id]);
                if (prefab == null || !prefab.TryGetComponent<BaseMenu>(out _))
                {
                    panel.ShowDetail(Labels[id], "此菜单资源暂不可用。", null);
                    return;
                }

                panel.Close();
                StartCoroutine(OpenAfterModal(prefab));
            }, _ => null, "没有可打开的模式菜单");
    }

    private IEnumerator OpenAfterModal(GameObject prefab)
    {
        opening = true;
        // Let the closing modal release its same-frame input guard first.
        yield return null;
        opening = false;
        if (GameAPP.board != null) yield break;
        var below = GetComponent<BaseMenu>();
        if (below == null) below = gameObject.AddComponent<BaseMenu>();
        if (!UIModalInput.CanReceive(below)) yield break;

        GameAPP.OnModeChanging();
        var page = below.PushPrefab(prefab);
        if (page != null)
        {
            var lifecycle = page.gameObject.AddComponent<M14ModeMenuEntry>();
            lifecycle.ownsMode = true;
            UIModalInput.Attach(page.gameObject);
        }
    }

    private void OnDisable() => opening = false;

    private void OnDestroy()
    {
        if (ownsMode && Application.isPlaying)
        {
            if (GameAPP.board == null)
                GameAPP.OnModeChanging();
            ModeResourceCleanup.Request();
        }
    }
}
