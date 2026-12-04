using System.Runtime.CompilerServices;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

/// <summary>Binds the authored HUD controls to the board services used by both HUD generations.</summary>
internal static class InGameHudControls
{
    private static readonly ConditionalWeakTable<Button, UnityAction> boundActions =
        new ConditionalWeakTable<Button, UnityAction>();

    public static void BindButton(GameObject node, UnityAction action)
    {
        if (node == null || action == null) return;
        Graphic graphic = node.GetComponent<Graphic>() ?? node.GetComponentInChildren<Graphic>(true);
        if (graphic == null) return;
        if (node.TryGetComponent<InGameBtn>(out var legacy)) legacy.enabled = false;
        if (node.TryGetComponent<SlowTrigger>(out var slowTrigger)) slowTrigger.enabled = false;
        if (node.TryGetComponent<StartGameBtn>(out var start)) start.enabled = false;
        if (node.TryGetComponent<UIButton>(out var authored)) authored.enabled = false;
        foreach (var legacyHitbox in node.GetComponentsInChildren<Collider2D>(true))
            legacyHitbox.enabled = false;
        if (!node.TryGetComponent<Button>(out var button))
            button = node.AddComponent<Button>();
        button.transition = Selectable.Transition.None;
        button.targetGraphic = graphic;
        UseRootGraphic(node);
        if (boundActions.TryGetValue(button, out var previous))
        {
            button.onClick.RemoveListener(previous);
            boundActions.Remove(button);
        }

        UnityAction listener = () =>
        {
            if (UIModalInput.CanReceive(button) && !EvolutionCardPanel.IsOpen && !EvolutionModePanel.IsOpen)
                action();
        };
        button.onClick.AddListener(listener);
        boundActions.Add(button, listener);
    }

    public static void BindTools(GameObject shovelBank, GameObject gloveBank, GameObject hammerBank = null, GameObject wheelBank = null)
    {
        var shovel = shovelBank != null ? shovelBank.transform.Find("Shovel") : null;
        if (shovel != null)
        {
            if (shovel.TryGetComponent<Shovel>(out var authored)) authored.enabled = false;
            if (!shovel.TryGetComponent<ShovelMgr>(out var tool))
                tool = shovel.gameObject.AddComponent<ShovelMgr>();
            tool.defaultParent = shovelBank;
            UseRootGraphic(shovel.gameObject);
        }
        var glove = gloveBank != null ? gloveBank.transform.Find("Glove") : null;
        if (glove != null)
        {
            if (glove.TryGetComponent<Glove>(out var authored)) authored.enabled = false;
            if (!glove.TryGetComponent<GloveMgr>(out var tool))
                tool = glove.gameObject.AddComponent<GloveMgr>();
            tool.defaultParent = gloveBank;
            UseRootGraphic(glove.gameObject);
        }
        var hammer = hammerBank != null ? hammerBank.GetComponentInChildren<Hammer>(true) : null;
        if (hammer != null)
        {
            hammer.defaultParent = hammerBank;
            var body = GetHammerHitGraphic(hammer);
            if (body != null)
            {
                body.raycastTarget = true;
                foreach (var child in hammer.GetComponentsInChildren<Graphic>(true))
                    if (child != body) child.raycastTarget = false;
                UISafeAreaAdapter.EnsureTouchTarget(body);
            }
            else UseRootGraphic(hammer.gameObject);
        }
        var wheel = wheelBank != null ? wheelBank.GetComponentInChildren<Wheel>(true) : null;
        if (wheel != null)
        {
            wheel.defaultParent = wheelBank;
            UseRootGraphic(wheel.gameObject);
        }
    }

    internal static Graphic GetHammerHitGraphic(Hammer hammer) =>
        hammer != null ? hammer.transform.Find("hammer")?.GetComponent<Graphic>() : null;

    public static void UseRootGraphic(GameObject control)
    {
        if (control == null) return;
        Graphic hit = control.GetComponent<Graphic>() ?? control.GetComponentInChildren<Graphic>(true);
        if (hit == null) return;
        hit.raycastTarget = true;
        foreach (var child in control.GetComponentsInChildren<Graphic>(true))
            if (child != hit) child.raycastTarget = false;
        UISafeAreaAdapter.EnsureTouchTarget(hit);
    }

    public static void DisableSlotGraphics(GameObject[] slots)
    {
        if (slots == null) return;
        foreach (var slot in slots)
            if (slot != null && slot.TryGetComponent<Graphic>(out var decoration))
                decoration.raycastTarget = false;
    }

    public static void Pin(GameObject node, Transform parent, Vector2 corner, Vector2 position, float scale = 1f)
    {
        if (node == null || !(node.transform is RectTransform rect)) return;
        if (rect.parent != parent) rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = rect.pivot = corner;
        rect.anchoredPosition = position;
        rect.localScale = Vector3.one * scale;
    }

    public static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        rect.localScale = Vector3.one;
    }
}
