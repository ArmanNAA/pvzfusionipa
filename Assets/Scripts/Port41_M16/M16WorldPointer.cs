using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>Input for modes that consume a screen pointer on a world-space playfield.</summary>
internal static class M16WorldPointer
{
    internal const int MouseId = -1;
    private static readonly List<RaycastResult> Hits = new List<RaycastResult>();

    private static BaseInput InputSource => EventSystem.current?.currentInputModule?.input;

    internal static int TouchCount => InputSource?.touchCount ?? Input.touchCount;

    internal static UnityEngine.Touch GetTouch(int index) =>
        InputSource == null ? Input.GetTouch(index) : InputSource.GetTouch(index);

    internal static bool TryGetMouseDown(out Vector2 position)
    {
        var source = InputSource;
        position = source == null ? (Vector2)Input.mousePosition : source.mousePosition;
        return TouchCount == 0 && (source == null ? Input.GetMouseButtonDown(0)
            : source.mousePresent && source.GetMouseButtonDown(0));
    }

    internal static bool CanPlay => GameAPP.theGameStatus == 0 && Time.timeScale > 0f
        && !UIModalInput.BlocksWorldInput && !EvolutionCardPanel.IsOpen;

    internal static bool CanBegin(int id, Vector2 position)
    {
        Rect safe = IOSDisplayAdapter.SafeArea;
        if (!CanPlay || (safe.width > 0f && safe.height > 0f && !safe.Contains(position))) return false;
        if (EventSystem.current == null) return true;
        // Legacy input and the EventSystem can update in either order on the first touch.
        EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current)
        {
            pointerId = id, position = position, button = PointerEventData.InputButton.Left
        }, Hits);
        bool overGraphic = false;
        foreach (var hit in Hits)
        {
            if (!(hit.module is GraphicRaycaster)) continue;
            overGraphic = true;
            break;
        }
        Hits.Clear();
        return !overGraphic;
    }

    internal static bool CanBeginOnLawn(int id, Vector2 screen)
    {
        Rect safe = IOSDisplayAdapter.SafeArea;
        return CanPlay && !TouchSkillRouter.ModalOpen
            && (safe.width <= 0f || safe.height <= 0f || safe.Contains(screen))
            && !TouchSkillRouter.IsPointerOverUI(id, screen, out _);
    }

    internal static bool TryGetPressedLawnPointer(out int id, out Vector2 position)
    {
        for (int index = 0; index < TouchCount; index++)
        {
            UnityEngine.Touch touch = GetTouch(index);
            if (touch.phase != TouchPhase.Began || !CanBeginOnLawn(touch.fingerId, touch.position)) continue;
            id = touch.fingerId;
            position = touch.position;
            return true;
        }
        id = MouseId;
        return TryGetMouseDown(out position) && CanBeginOnLawn(id, position);
    }

    internal static bool TryToWorld(Camera camera, Vector2 screen, float z, out Vector2 world)
    {
        world = default;
        if (camera == null || !IOSDisplayAdapter.ContainsGameplayPoint(camera, screen)) return false;
        var ray = camera.ScreenPointToRay(screen);
        var plane = new Plane(Vector3.forward, new Vector3(0f, 0f, z));
        if (!plane.Raycast(ray, out float distance)) return false;
        world = ray.GetPoint(distance);
        return true;
    }

    internal static bool TryRead(int id, out Vector2 screen, out TouchPhase phase)
    {
        if (id == MouseId && TouchCount == 0)
        {
            var source = InputSource;
            screen = source == null ? (Vector2)Input.mousePosition : source.mousePosition;
            bool release = source == null ? Input.GetMouseButtonUp(0) : source.GetMouseButtonUp(0);
            phase = release ? TouchPhase.Ended : TouchPhase.Moved;
            return release || (source == null ? Input.GetMouseButton(0)
                : source.mousePresent && source.GetMouseButton(0));
        }
        for (int index = 0; index < TouchCount; index++)
        {
            UnityEngine.Touch touch = GetTouch(index);
            if (touch.fingerId != id) continue;
            screen = touch.position;
            phase = touch.phase;
            return true;
        }
        screen = default;
        phase = TouchPhase.Canceled;
        return false;
    }
}
