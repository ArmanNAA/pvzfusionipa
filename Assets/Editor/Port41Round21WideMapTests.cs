using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using static Port41EngineeringTests;
using SceneFactory = GameLevel.Scene.SceneManager;
using TouchSample = UnityEngine.Touch;

public static class Port41Round21WideMapTests
{
    public static IEnumerator RunLive(Camera camera)
    {
        Require(IOSDisplayAdapter.UsesLetterbox && camera == Camera.main,
            "E24 wide-map testing uses the real letterboxed game camera.");
        var events = EventSystem.current;
        Require(events != null && events.TryGetComponent<StandaloneInputModule>(out _),
            "E24 wide-map testing uses the original EventSystem input module.");
        var module = events.GetComponent<StandaloneInputModule>();
        var previousInput = module.inputOverride;
        var input = events.gameObject.AddComponent<Port41Round21WideTouchInput>();
        module.inputOverride = input;

        try
        {
            UIMgr.EnterMainMenu();
            yield return null;
            yield return null;
            var title = GameAPP.canvas.GetComponentInChildren<MainMenu>();
            Require(title != null, "E24 opens a clean LongMap from the live title scene.");
            title.gameObject.SetActive(false);

            Require(SceneFactory.TryCreateBoard(SceneType.LongMap, out var board, out var error),
                "E24 loads the authored LongMap: " + error);
            GameAPP.theGameStatus = (int)GameAPP.GameStatus.InGame;
            Require(camera.TryGetComponent<BoardViewportController>(out var controller)
                && controller.IsTrackingLayout && BoardViewportController.CanPan(camera),
                "E24 production camera controller recognizes the 24-column wide field.");
            var hud = InitBoard.MountLevelHud(board, GameAPP.canvas.transform)?.GetComponent<InGameUIMgr>();
            Require(hud != null, "E24 the actual seed bank is present during wide-field input.");
            var card = hud.CreateAndAddCard(0, quick: true);
            Require(card != null && board.TryGetComponent<Mouse>(out _), "E24 stages a real usable seed packet.");
            var mouse = board.GetComponent<Mouse>();
            board.theSun = Mathf.Max(board.theSun, card.theSeedCost + 50);
            yield return null;
            yield return null;
            Canvas.ForceUpdateCanvases();

            var viewport = camera.pixelRect;
            var start = Rect.NormalizedToPoint(viewport, new Vector2(.83f, .49f));
            var other = Rect.NormalizedToPoint(viewport, new Vector2(.89f, .55f));
            var slide = Vector2.left * (viewport.width * .69f);
            Vector3 initial = camera.transform.position;
            float size = camera.orthographicSize;

            input.Begin(start);
            yield return null;
            input.Move(start + slide);
            yield return null;
            Require(!controller.IsPanDragging && Stable(camera, initial, size),
                "E24 one finger never moves the wide-field camera.");
            input.End(start + slide);
            yield return null;
            input.Release();
            yield return null;

            var entrance = board.createZombie.SetZombie(0, 0, 0)?.GetComponent<Zombie>();
            Require(entrance != null && camera.WorldToViewportPoint(entrance.shadow.transform.position).x > 1f,
                "E24 the default wide-field entrance keeps its authored far-right position.");
            float entranceHealth = entrance.theHealth;
            entrance.TakeDamage(0, 20);
            Require(entrance.theHealth == entranceHealth, "E24 an unseen entrant cannot be hit before appearing.");

            input.Begin(start, other);
            yield return null;
            input.Move(start + slide, other + slide);
            yield return null;
            Require(controller.IsPanDragging && camera.transform.position.x > initial.x + 1f
                && Mathf.Abs(camera.transform.position.y - initial.y) < .0001f && Mathf.Abs(camera.orthographicSize - size) < .0001f,
                "E24 two fingers move horizontally without changing camera height or scale.");
            float Right() => camera.ViewportToWorldPoint(new Vector3(1f, .5f, camera.nearClipPlane)).x;
            float expectedRight = board.SceneLayout.Bounds.xMax + 2.45f;
            for (int pass = 0; pass < 4 && Right() < expectedRight - .02f; pass++)
            {
                // The 24-column field can require more than one physical swipe.
                input.End(start + slide, other + slide);
                yield return null;
                input.Release();
                yield return null;
                input.Begin(start, other);
                yield return null;
                input.Move(start + slide, other + slide);
                yield return null;
            }
            Vector3 edge = camera.transform.position;
            Require(controller.IsPanDragging && Mathf.Abs(Right() - expectedRight) < .02f,
                $"E24 the final physical swipe clamps to the authored entrance ({Right():F3}/{expectedRight:F3}).");
            Require(camera.WorldToViewportPoint(entrance.shadow.transform.position).x <= 1f,
                "E24 the entrance comes into frame at the pan limit.");
            entrance.TakeDamage(0, 20);
            Require(entrance.theHealth < entranceHealth, "E24 the visible entrant now takes damage.");
            input.End(start + slide, other + slide);
            yield return null;
            input.Release();
            for (int frame = 0; frame < 5; frame++) yield return null;
            Require(!controller.IsPanDragging && Stable(camera, edge, size),
                "E24 releasing both contacts leaves the camera stationary at the pan limit.");

            var cardRect = (RectTransform)card.transform;
            var cardPoint = RectTransformUtility.WorldToScreenPoint(camera, cardRect.TransformPoint(cardRect.rect.center));
            Require(TouchSkillRouter.IsPointerOverUI(990, cardPoint, out var hit) && hit == card.gameObject,
                "E24 the actual seed packet remains reachable after the world pan.");
            input.Begin(cardPoint);
            yield return null;
            input.End(cardPoint);
            yield return null;
            input.Release();
            yield return null;
            Require(mouse.theCardOnMouse == card, "E24 a normal touch picks up the real seed packet.");
            var leftStart = Rect.NormalizedToPoint(viewport, new Vector2(.15f, .49f));
            var leftOther = Rect.NormalizedToPoint(viewport, new Vector2(.21f, .55f));
            input.Begin(leftStart, leftOther);
            yield return null;
            input.Move(leftStart - slide, leftOther - slide);
            yield return null;
            Require(!controller.IsPanDragging && Stable(camera, edge, size),
                "E24 a held seed blocks the entire two-finger sequence from panning.");
            input.End(leftStart - slide, leftOther - slide);
            yield return null;
            input.Release();
            yield return null;

            Debug.Log($"[E24 WIDE MAP PASS] Real LongMap one-finger and held-card motion 0, two-finger camera X {initial.x:F3} → {edge.x:F3}; viewport-gated entrance verified.");
        }
        finally
        {
            input.Release();
            module.inputOverride = previousInput;
            UnityEngine.Object.Destroy(input);
            UIMgr.EnterMainMenu();
        }
        yield return null;
    }

    private static bool Stable(Camera camera, Vector3 position, float size) =>
        Vector3.Distance(camera.transform.position, position) < .0001f
        && Mathf.Abs(camera.orthographicSize - size) < .0001f;
}

public sealed class Port41Round21WideTouchInput : BaseInput
{
    private readonly TouchSample[] contacts = new TouchSample[2];
    private int nextFinger = 900;
    private int present;

    public override bool touchSupported => true;
    public override int touchCount => present;
    public override bool mousePresent => false;
    public override TouchSample GetTouch(int index) => contacts[index];

    public void Begin(Vector2 first, Vector2? second = null) => Set(TouchPhase.Began, first, second);
    public void Move(Vector2 first, Vector2? second = null) => Set(TouchPhase.Moved, first, second);
    public void End(Vector2 first, Vector2? second = null) => Set(TouchPhase.Ended, first, second);
    public void Release() => present = 0;

    private void Set(TouchPhase phase, Vector2 first, Vector2? second)
    {
        present = second.HasValue ? 2 : 1;
        SetContact(0, phase, first);
        if (second.HasValue) SetContact(1, phase, second.Value);
    }

    private void SetContact(int index, TouchPhase phase, Vector2 point)
    {
        var previous = contacts[index];
        contacts[index] = new TouchSample
        {
            fingerId = phase == TouchPhase.Began ? ++nextFinger : previous.fingerId,
            position = point,
            rawPosition = point,
            deltaPosition = phase == TouchPhase.Began ? Vector2.zero : point - previous.position,
            deltaTime = Time.unscaledDeltaTime,
            phase = phase,
            type = TouchType.Direct,
            tapCount = 1
        };
    }
}
