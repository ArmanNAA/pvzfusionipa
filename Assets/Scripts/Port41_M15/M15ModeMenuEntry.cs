using System.Collections;
using System.Linq;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class M15ModeMenuEntry : MonoBehaviour
{
    private static readonly (string Label, string Resource)[] Destinations =
    {
        ("肉鸽射击", "ShootingLevelMenu"),
        ("禅境花园", "GardenUI"),
        ("大型花园", "BigGardenUI"),
        ("悬空花园", "HoverGardenInterface")
    };

    public static void Attach(GameObject title)
    {
        if (title == null || title.GetComponent<M15ModeMenuEntry>() != null) return;
        var entry = title.AddComponent<M15ModeMenuEntry>();
        var button = EvolutionCardPanel.CreateToggle(title.transform, "射击与花园", new Vector2(-24f, -424f), entry.Show);
        UISafeAreaAdapter.EnsureTouchTarget(button.targetGraphic);
    }

    private void Show()
    {
        if (GameAPP.board != null || !UIModalInput.CanReceive(this)) return;
        EvolutionCardPanel panel = null;
        panel = EvolutionCardPanel.Open(transform, "射击与花园", new[] { "全部" },
            _ => Enumerable.Range(0, Destinations.Length).ToList(), id => Destinations[id].Label, id =>
            {
                if (!panel.isActiveAndEnabled) return;
                var destination = Destinations[id];
                var prefab = Resources.Load<GameObject>("ui/prefabs/" + destination.Resource);
                if (prefab == null || !prefab.TryGetComponent<BaseMenu>(out _))
                {
                    panel.ShowDetail(destination.Label, "此菜单资源暂不可用。", null);
                    return;
                }

                panel.Close();
                StartCoroutine(OpenAfterRelease(prefab));
            }, _ => null, "没有可用的模式");
    }

    private IEnumerator OpenAfterRelease(GameObject prefab)
    {
        // Give the opening pointer event a frame to retire before activating a new menu.
        yield return null;
        if (GameAPP.board != null || !UIModalInput.CanReceive(this)) yield break;
        var below = GetComponent<BaseMenu>();
        if (below == null) below = gameObject.AddComponent<BaseMenu>();
        GameAPP.OnModeChanging();
        below.PushPrefab(prefab);
    }
}
