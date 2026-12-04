using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public interface ITouchSkillTarget
{
    void OnTouchTap(Vector2 worldPos);
    bool OnTouchLongPress(Vector2 worldPos);
    void OnTouchAimDrag(Vector2 worldPos);
    void OnTouchAimRelease(Vector2 worldPos);
    void OnTouchAimCancel();
}

/// <summary>Tracks one press without reading Unity's input state.</summary>
public sealed class TouchSkillGesture
{
    public const float HoldSeconds = 0.35f;
    public const float TapSlopPixels = 16f;

    private ITouchSkillTarget target;
    private int fingerId;
    private float pressedAt;
    private Vector2 origin;
    private Vector2 originWorld;
    private bool leftSlop;
    private bool holdAttempted;

    public bool IsAiming { get; private set; }
    public Vector2 AimScreenPosition { get; private set; }

    public bool Begin(int id, float time, Vector2 screen, Vector2 world, ITouchSkillTarget receiver, bool uiBlocked)
    {
        Cancel();
        if (uiBlocked || !IsAlive(receiver)) return false;
        fingerId = id;
        pressedAt = time;
        origin = screen;
        originWorld = world;
        target = receiver;
        return true;
    }

    public void Move(int id, float time, Vector2 screen, Vector2 world, bool uiBlocked)
    {
        if (target == null || id != fingerId) return;
        if (uiBlocked || !IsAlive(target))
        {
            Cancel();
            return;
        }

        leftSlop |= (screen - origin).sqrMagnitude > TapSlopPixels * TapSlopPixels;
        if (!holdAttempted && !leftSlop && time - pressedAt >= HoldSeconds)
        {
            holdAttempted = true;
            IsAiming = target.OnTouchLongPress(originWorld);
        }
        if (!IsAiming || !IsAlive(target)) return;

        AimScreenPosition = screen;
        target.OnTouchAimDrag(world);
    }

    public void End(int id, float time, Vector2 screen, Vector2 world, bool uiBlocked)
    {
        if (target == null || id != fingerId) return;
        Move(id, time, screen, world, uiBlocked);
        var receiver = target;
        bool commit = IsAiming;
        bool tap = !holdAttempted && !leftSlop && time - pressedAt < HoldSeconds;
        Reset();

        if (!IsAlive(receiver)) return;
        if (commit) receiver.OnTouchAimRelease(world);
        else if (tap) receiver.OnTouchTap(world);
    }

    public void Cancel()
    {
        var receiver = target;
        bool notify = IsAiming;
        Reset();
        if (notify && IsAlive(receiver)) receiver.OnTouchAimCancel();
    }

    private void Reset()
    {
        target = null;
        IsAiming = false;
        leftSlop = false;
        holdAttempted = false;
    }

    private static bool IsAlive(ITouchSkillTarget receiver) =>
        receiver != null && (!(receiver is UnityEngine.Object value) || value != null);
}

[DisallowMultipleComponent]
[DefaultExecutionOrder(1000)]
public sealed class TouchSkillRouter : MonoBehaviour
{
    private static readonly List<RaycastResult> uiHits = new List<RaycastResult>();
    private static readonly List<MonoBehaviour> pointerHandlers = new List<MonoBehaviour>();
    private static EventSystem cachedEvents;
    private static PointerEventData uiProbe;
    private Camera view;
    private Mouse owner;
    private int restoreBits;
    private bool hasWorldCapture;
    internal readonly TouchSkillGesture Gesture = new TouchSkillGesture();
    internal bool OwnsWorldClicks => hasWorldCapture;

    internal static TouchSkillRouter Attach(Camera camera, Mouse input)
    {
        if (!camera.TryGetComponent<TouchSkillRouter>(out var router))
            router = camera.gameObject.AddComponent<TouchSkillRouter>();
        router.view = camera;
        router.owner = input;
        router.RefreshCapture();
        return router;
    }

    internal void Detach(Mouse input)
    {
        if (owner != input) return;
        owner = null;
        Gesture.Cancel();
        RefreshCapture();
    }

    internal static bool ModalOpen => EvolutionCardPanel.IsOpen || EvolutionModePanel.IsOpen || UIModalInput.BlocksWorldInput;

    private void LateUpdate() => RefreshCapture();

    private void RefreshCapture()
    {
        if (view == null || ModalOpen) return;
        bool capture = owner != null && owner.isActiveAndEnabled && GameAPP.theGameStatus == 0;
        if (capture == hasWorldCapture) return;

        if (capture)
        {
            // Suppress legacy OnMouseDown for plant/pot colliders only. Unrelated UI,
            // coin pickup and prize handlers retain Unity's existing mouse emulation.
            restoreBits = view.eventMask & LayerMask.GetMask("Plant", "Zombie");
            view.eventMask &= ~restoreBits;
        }
        else
        {
            view.eventMask |= restoreBits;
            restoreBits = 0;
        }
        hasWorldCapture = capture;
    }

    private void OnDisable()
    {
        Gesture.Cancel();
        if (view != null && !ModalOpen) view.eventMask |= restoreBits;
        hasWorldCapture = false;
        restoreBits = 0;
    }

    public static bool IsPointerOverUI(int fingerId, Vector2 screenPos, out GameObject uiObject)
    {
        uiObject = null;
        if (!IOSDisplayAdapter.ContainsGameplayPoint(Camera.main, screenPos)) return false;
        var events = EventSystem.current;
        if (events == null) return false;

        // Raycast at the current position as the input module may still hold the
        // previous frame's target when Mouse.Update runs.
        if (cachedEvents != events)
        {
            cachedEvents = events;
            uiProbe = new PointerEventData(events);
        }
        uiProbe.Reset();
        uiProbe.pointerId = fingerId;
        uiProbe.position = screenPos;
        events.RaycastAll(uiProbe, uiHits);
        try
        {
            foreach (var hit in uiHits)
            {
                if (hit.gameObject == null || !(hit.module is GraphicRaycaster) &&
                    (hit.gameObject.layer != LayerMask.NameToLayer("UI") ||
                     hit.gameObject.GetComponentInParent<DroppedCard>() != null))
                    continue;
                var hitPosition = hit.module is CameraCanvasRaycaster ? hit.screenPosition : screenPos;
                if (TryFindControl(hit.gameObject, hitPosition, hit.module.eventCamera, out uiObject))
                    return true;
            }
            return false;
        }
        finally
        {
            uiHits.Clear();
            pointerHandlers.Clear();
        }
    }

    private static bool TryFindControl(GameObject hit, Vector2 screen, Camera eventCamera, out GameObject control)
    {
        control = null;
        for (var node = hit.transform; node != null; node = node.parent)
        {
            var shovel = node.GetComponent<ShovelMgr>();
            var glove = node.GetComponent<GloveMgr>();
            var hammer = node.GetComponent<Hammer>();
            var wheel = node.GetComponent<Wheel>();
            // A held tool's Graphic must leave its own drop available.
            if ((shovel != null && shovel.isPickUp) || (glove != null && glove.isPickUp)
                || (hammer != null && hammer.isPickUp) || (wheel != null && wheel.isPickUp))
                return false;

            var graphic = node.GetComponent<Graphic>();
            node.GetComponents(pointerHandlers);
            foreach (var candidate in pointerHandlers)
            {
                if (candidate == null || !candidate.isActiveAndEnabled) continue;
                Graphic target = graphic;
                if (candidate is Selectable selectable)
                    target = selectable.targetGraphic != null ? selectable.targetGraphic : graphic;
                else if (candidate is UIButton button)
                    target = button.HitGraphic;
                else if (candidate is TheButton theButton)
                    target = theButton.HitGraphic;
                else if (candidate is Hammer mallet)
                    target = InGameHudControls.GetHammerHitGraphic(mallet) ?? graphic;
                else if (!(candidate is IPointerDownHandler || candidate is IPointerClickHandler ||
                    candidate is IBeginDragHandler || candidate is IDragHandler ||
                    candidate is IScrollHandler || candidate is InGameBtn || candidate is StartGameBtn ||
                    candidate is ShovelMgr || candidate is GloveMgr || candidate is Wheel || candidate is IZECard ||
                    candidate is SlowTrigger || candidate is EveBtn))
                    continue;

                // A caption or invisible child may extend beyond the actual control. Only
                // its owner's own hit rectangle, including deliberate padding, claims input.
                bool hitControl = target != null
                    ? HitGraphic(target, screen, eventCamera)
                    : node is RectTransform rect && RectTransformUtility.RectangleContainsScreenPoint(rect, screen, eventCamera);
                if (!hitControl) continue;

                // A cooling shovel still blocks the lawn behind its HUD slot.
                if (!(candidate is ShovelMgr coolingShovel) || coolingShovel.CooldownRemaining <= 0f)
                    control = node.gameObject;
                return true;
            }
            if (node.GetComponent<Canvas>() != null) break;
        }
        return false;
    }

    internal static bool HitGraphic(Graphic graphic, Vector2 screen, Camera eventCamera) =>
        graphic != null && graphic.isActiveAndEnabled && graphic.raycastTarget &&
        RectTransformUtility.RectangleContainsScreenPoint(graphic.rectTransform, screen, eventCamera, graphic.raycastPadding) &&
        graphic.Raycast(screen, eventCamera);

    internal static ITouchSkillTarget FindTarget(Collider2D collider)
    {
        if (collider == null || !collider.enabled || !collider.gameObject.activeInHierarchy) return null;
        var target = collider.GetComponentInParent<ITouchSkillTarget>();
        if (target != null && (!(target is Behaviour behaviour) || behaviour.isActiveAndEnabled))
            return target;
        var treasure = collider.GetComponentInParent<DroppedTreasureCard>();
        if (treasure != null) return new TapTarget(treasure, treasure.Clicked);
        var pot = collider.GetComponentInParent<ScaryPot>();
        if (pot != null) return new TapTarget(pot, pot.Hitted);
        var plant = collider.GetComponentInParent<Plant>();
        if (plant == null || plant.thePlantHealth <= 0)
        {
            var mb = collider.GetComponentInParent<MonoBehaviour>();
            return mb != null ? new TapTarget(mb, () => mb.SendMessage("OnMouseDown", SendMessageOptions.DontRequireReceiver)) : null;
        }
        if (plant is TowerPlant tower && Board.Instance != null && Board.Instance.boardTag.isTowerDefence)
            return new PlantTouchTarget(tower, tower.OpenUpgradeMenu);
        if (plant is DoomFume fume) return new PlantTouchTarget(fume, () => fume.Shoot());
        if (plant is SuperSunNut nut) return new PlantTouchTarget(nut, () => nut.SummonAndRecover());
        if (plant is DoomJalapeno jalapeno)
            return new PlantTouchTarget(jalapeno, () => jalapeno.SendMessage("OnMouseDown", SendMessageOptions.DontRequireReceiver));
        return new PlantTouchTarget(plant, () =>
        {
            if (!plant.OnClicked(Mouse.Instance))
                plant.SendMessage("OnMouseDown", SendMessageOptions.DontRequireReceiver);
        });
    }

    private sealed class PlantTouchTarget : ITouchSkillTarget
    {
        private readonly Plant plant;
        private readonly Action action;

        public PlantTouchTarget(Plant plant, Action action)
        {
            this.plant = plant;
            this.action = action;
        }

        public void OnTouchTap(Vector2 worldPos)
        {
            if (plant != null && plant.isActiveAndEnabled && plant.thePlantHealth > 0) action?.Invoke();
        }

        public bool OnTouchLongPress(Vector2 worldPos)
        {
            if (plant != null && plant.isActiveAndEnabled && plant.thePlantHealth > 0)
                Core.RightMenu.RightMenu.EnsureOpenAt(worldPos, plant);
            return false;
        }

        public void OnTouchAimDrag(Vector2 worldPos) { }
        public void OnTouchAimRelease(Vector2 worldPos) { }
        public void OnTouchAimCancel() { }
    }

    private sealed class TapTarget : ITouchSkillTarget
    {
        private readonly MonoBehaviour source;
        private readonly Action action;

        public TapTarget(MonoBehaviour source, Action action)
        {
            this.source = source;
            this.action = action;
        }

        public void OnTouchTap(Vector2 worldPos)
        {
            if (source != null && source.isActiveAndEnabled) action();
        }

        public bool OnTouchLongPress(Vector2 worldPos) => false;
        public void OnTouchAimDrag(Vector2 worldPos) { }
        public void OnTouchAimRelease(Vector2 worldPos) { }
        public void OnTouchAimCancel() { }
    }
}
