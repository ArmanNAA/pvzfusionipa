using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Presents the authored widescreen game inside the display's safe area.
/// </summary>
public class IOSDisplayAdapter : MonoBehaviour
{
	private const float BaseOrthoSize = 5f;
	public const float TargetAspect = 16f / 9f;
	internal const float BattleOrthoSize = 4.7f;

	internal static float EffectiveBattleOrthoSize
	{
		get
		{
			if (GameAPP.config != null && GameAPP.config.cameraSize >= 4.2f && GameAPP.config.cameraSize <= 7.0f)
			{
				return GameAPP.config.cameraSize;
			}
			return BattleOrthoSize;
		}
	}
	internal static readonly Vector2 AuthoredResolution = new Vector2(1920f, 1080f);
	private static readonly Rect FullViewport = new Rect(0, 0, 1, 1);

	internal static void ConfigureSceneCanvasOrder()
	{
		SetCanvasOrder(GameAPP.canvas, -100);
		SetCanvasOrder(GameAPP.canvasUp, -90);
	}

	private static void SetCanvasOrder(GameObject root, int order)
	{
		if (root == null || !root.TryGetComponent<Canvas>(out var canvas)) return;
		canvas.sortingLayerName = "UI";
		canvas.sortingOrder = order;
	}

	internal static void ConfigureOverlayCanvas(CanvasScaler scaler)
	{
		if (UsesLetterbox && Camera.main != null && scaler.TryGetComponent<Canvas>(out var canvas))
		{
			canvas.renderMode = RenderMode.ScreenSpaceCamera;
			canvas.worldCamera = Camera.main;
			canvas.planeDistance = 1f;
			canvas.sortingLayerName = "UI";
			if (canvas.TryGetComponent<GraphicRaycaster>(out var previous) && !(previous is CameraCanvasRaycaster))
			{
				previous.enabled = false;
				var raycaster = canvas.gameObject.AddComponent<CameraCanvasRaycaster>();
				raycaster.ignoreReversedGraphics = previous.ignoreReversedGraphics;
				raycaster.blockingObjects = previous.blockingObjects;
				raycaster.blockingMask = previous.blockingMask;
				Destroy(previous);
			}
			ViewportCanvasScale.Attach(scaler);
			return;
		}
		scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
		scaler.referenceResolution = AuthoredResolution;
		scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
	}

#if UNITY_EDITOR
	private static Rect editorSafeArea;
	private static Vector2Int editorViewportSize;
	private static float editorPointerDpi;
	private static bool editorLetterbox;

	public static IDisposable UseEditorViewport(Rect safeArea, int width, int height, float dpi = 0f, bool letterbox = false)
	{
		if (width <= 0 || height <= 0) throw new ArgumentOutOfRangeException(nameof(width));
		return new EditorViewportScope(safeArea, new Vector2Int(width, height), dpi, letterbox);
	}

	private sealed class EditorViewportScope : IDisposable
	{
		private readonly Rect originalSafeArea = editorSafeArea;
		private readonly Vector2Int originalSize = editorViewportSize;
		private readonly float originalDpi = editorPointerDpi;
		private readonly bool originalLetterbox = editorLetterbox;
		private bool disposed;

		public EditorViewportScope(Rect safeArea, Vector2Int size, float dpi, bool letterbox)
		{
			editorSafeArea = safeArea;
			editorViewportSize = size;
			editorPointerDpi = dpi;
			editorLetterbox = letterbox;
		}

		public void Dispose()
		{
			if (disposed) return;
			disposed = true;
			editorSafeArea = originalSafeArea;
			editorViewportSize = originalSize;
			editorPointerDpi = originalDpi;
			editorLetterbox = originalLetterbox;
		}
	}
#endif

	internal static float PointerDpi
	{
		get
		{
#if UNITY_EDITOR
			if (editorPointerDpi > 0f) return editorPointerDpi;
#endif
			return Screen.dpi;
		}
	}

	private static Rect DeviceSafeArea
	{
		get
		{
#if UNITY_EDITOR
			if (editorViewportSize.x > 0) return editorSafeArea;
#endif
			return Screen.safeArea;
		}
	}

	internal static Vector2Int ViewportSize
	{
		get
		{
#if UNITY_EDITOR
			if (editorViewportSize.x > 0) return editorViewportSize;
#endif
			return new Vector2Int(Screen.width, Screen.height);
		}
	}

	public static bool UsesLetterbox
	{
		get
		{
#if UNITY_EDITOR
			return editorLetterbox;
#else
			return true;
#endif
		}
	}

	internal static Rect SafeArea
	{
		get
		{
			var bounds = DeviceSafeArea;
			if (!UsesLetterbox) return bounds;
			var size = ViewportSize;
			var frame = ComputeViewport(bounds, size.x, size.y);
			return new Rect(frame.x * size.x, frame.y * size.y, frame.width * size.x, frame.height * size.y);
		}
	}

	public static Rect ComputeViewport(Rect safeArea, int width, int height)
	{
		if (width <= 0 || height <= 0) return FullViewport;
		var bounds = Rect.MinMaxRect(Mathf.Clamp(safeArea.xMin, 0, width), Mathf.Clamp(safeArea.yMin, 0, height),
			Mathf.Clamp(safeArea.xMax, 0, width), Mathf.Clamp(safeArea.yMax, 0, height));
		if (bounds.width <= 0f || bounds.height <= 0f) bounds = new Rect(0, 0, width, height);
		float frameWidth = Mathf.Min(bounds.width, bounds.height * TargetAspect);
		float frameHeight = frameWidth / TargetAspect;
		float x = Mathf.Clamp((width - frameWidth) * 0.5f, bounds.xMin, bounds.xMax - frameWidth);
		float y = Mathf.Clamp((height - frameHeight) * 0.5f, bounds.yMin, bounds.yMax - frameHeight);
		return new Rect(x / width, y / height, frameWidth / width, frameHeight / height);
	}

	public static bool ContainsGameplayPoint(Camera view, Vector2 position) =>
		!UsesLetterbox || view == null || view.pixelRect.Contains(position);

	internal static bool TryScreenToCanvasLocal(RectTransform target, Vector2 point, Camera eventCamera, out Vector2 local)
	{
		local = default;
		if (target == null || !ContainsGameplayPoint(eventCamera != null ? eventCamera : Camera.main, point))
			return false;
		if (UsesLetterbox && eventCamera != null)
		{
			var root = target.GetComponentInParent<Canvas>()?.rootCanvas;
			if (root != null && root.renderMode == RenderMode.ScreenSpaceCamera
				&& root.worldCamera == eventCamera && root.transform is RectTransform canvasRect)
			{
				var uv = Rect.PointToNormalized(eventCamera.pixelRect, point);
				var canvasLocal = canvasRect.rect.min + Vector2.Scale(canvasRect.rect.size, uv);
				local = target.InverseTransformPoint(canvasRect.TransformPoint(canvasLocal));
				return true;
			}
		}
		return RectTransformUtility.ScreenPointToLocalPointInRectangle(target, point, eventCamera, out local);
	}

	private int lastWidth = -1;
	private int lastHeight = -1;

	private Rect lastSafeArea;
	private EventSystem configuredEvents;
	private int configuredDragThreshold;
	private Camera lastCamera;
	private RenderTexture lastTarget;
	private bool lastUsesLetterbox;
	private Camera clearCamera;
	public Camera ClearCamera => clearCamera;
	public static event Action SafeAreaChanged;

	// Components are left, bottom, right and top in normalized screen coordinates.
	public static Vector4 ComputeNormalizedSafePadding(Rect safeArea, int screenWidth, int screenHeight)
	{
		if (screenWidth <= 0 || screenHeight <= 0 || safeArea.width <= 0f || safeArea.height <= 0f)
			return Vector4.zero;
		float left = Mathf.Clamp01(safeArea.xMin / screenWidth);
		float right = Mathf.Clamp01(safeArea.xMax / screenWidth);
		float bottom = Mathf.Clamp01(safeArea.yMin / screenHeight);
		float top = Mathf.Clamp01(safeArea.yMax / screenHeight);
		if (left >= right || bottom >= top)
			return Vector4.zero;
		return new Vector4(left, bottom, 1f - right, 1f - top);
	}

	public static Vector4 GetNormalizedSafePadding()
	{
		return ComputeNormalizedSafePadding(SafeArea, ViewportSize.x, ViewportSize.y);
	}

	// Fit a dedicated layout root to the intersection of its parent and the screen safe area.
	internal static bool GetSafeAnchors(RectTransform target, out Vector2 min, out Vector2 max)
	{
		min = Vector2.zero;
		max = Vector2.one;
		if (target == null || !(target.parent is RectTransform parent) || parent.rect.width <= 0 || parent.rect.height <= 0)
			return false;
		Canvas canvas = target.GetComponentInParent<Canvas>();
		if (canvas == null)
			return false;
		Canvas root = canvas.rootCanvas;
		Camera camera = root.renderMode == RenderMode.ScreenSpaceOverlay ? null : root.worldCamera;
		if (UsesLetterbox && camera != null && root.renderMode == RenderMode.ScreenSpaceCamera
			&& root.transform is RectTransform canvasRect)
		{
			// The camera viewport is already fitted wholly inside the safe area. Use
			// its local canvas plane so a deliberate world pan cannot move UI anchors.
			Vector2 lowLocal = parent.InverseTransformPoint(canvasRect.TransformPoint(canvasRect.rect.min));
			Vector2 highLocal = parent.InverseTransformPoint(canvasRect.TransformPoint(canvasRect.rect.max));
			min = Rect.PointToNormalized(parent.rect, Vector2.Min(lowLocal, highLocal));
			max = Rect.PointToNormalized(parent.rect, Vector2.Max(lowLocal, highLocal));
			return min.x < max.x && min.y < max.y;
		}
		Vector4 padding = GetNormalizedSafePadding();
		var low = new Vector2(padding.x * ViewportSize.x, padding.y * ViewportSize.y);
		var high = new Vector2((1f - padding.z) * ViewportSize.x, (1f - padding.w) * ViewportSize.y);
		if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, low, camera, out var lowerLeft)
			|| !RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, high, camera, out var upperRight)
			|| !RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, new Vector2(low.x, high.y), camera, out var upperLeft)
			|| !RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, new Vector2(high.x, low.y), camera, out var lowerRight))
			return false;
		Vector2 localLow = Vector2.Min(Vector2.Min(lowerLeft, upperLeft), Vector2.Min(lowerRight, upperRight));
		Vector2 localHigh = Vector2.Max(Vector2.Max(lowerLeft, upperLeft), Vector2.Max(lowerRight, upperRight));
		min = Rect.PointToNormalized(parent.rect, localLow);
		max = Rect.PointToNormalized(parent.rect, localHigh);
		return min.x < max.x && min.y < max.y;
	}

	public static void ApplySafeArea(RectTransform target)
	{
		if (!GetSafeAnchors(target, out var min, out var max))
			return;
		target.anchorMin = min;
		target.anchorMax = max;
		target.offsetMin = target.offsetMax = Vector2.zero;
	}

	private void LateUpdate()
	{
		var events = EventSystem.current;
		var view = Camera.main;
		var target = view != null ? view.targetTexture : null;
		bool viewportChanged = ViewportSize.x != lastWidth || ViewportSize.y != lastHeight || SafeArea != lastSafeArea
			|| lastCamera != view || lastTarget != target || lastUsesLetterbox != UsesLetterbox;
		float pointerDpi = PointerDpi;
		int dragThreshold = RetinaPointerInput.DragThresholdForDpi(pointerDpi);
		if (configuredEvents != events || viewportChanged || configuredDragThreshold != dragThreshold)
		{
			configuredEvents = events;
			configuredDragThreshold = dragThreshold;
			RetinaPointerInput.ConfigureEventSystem(events, pointerDpi);
		}
		if (viewportChanged)
		{
			ApplyAdaptation(view);
			lastCamera = view;
			lastTarget = target;
			lastUsesLetterbox = UsesLetterbox;
			lastSafeArea = SafeArea;
			SafeAreaChanged?.Invoke();
		}
	}

	private void ApplyAdaptation(Camera view)
	{
		if (ViewportSize.x <= 0 || ViewportSize.y <= 0)
		{
			return;
		}
		lastWidth = ViewportSize.x;
		lastHeight = ViewportSize.y;

		if (UsesLetterbox && view != null)
		{
			view.rect = ComputeViewport(DeviceSafeArea, lastWidth, lastHeight);
			view.aspect = TargetAspect;
			if (view.orthographic &&
				(!view.TryGetComponent<BoardViewportController>(out var tracked) || !tracked.IsTrackingLayout))
			{
				bool hasConfiguredSize = GameAPP.config != null && GameAPP.config.cameraSize >= 4.2f && GameAPP.config.cameraSize <= 7.0f;
				view.orthographicSize = hasConfiguredSize ? GameAPP.config.cameraSize : BattleOrthoSize;
			}
			SetClearCamera(view);
			SetLetterboxCanvas(GameAPP.canvas);
			SetLetterboxCanvas(GameAPP.canvasUp);
			return;
		}

		if (clearCamera != null) clearCamera.enabled = false;
		if (lastUsesLetterbox && view != null)
		{
			view.rect = FullViewport;
			view.ResetAspect();
		}

		float aspect = (float)ViewportSize.x / ViewportSize.y;
		bool isNarrowerThan16By9 = aspect < (TargetAspect - 0.02f);

		if (view != null && view.orthographic &&
			(!view.TryGetComponent<BoardViewportController>(out var boardViewport) || !boardViewport.IsTrackingLayout))
		{
			view.orthographicSize = isNarrowerThan16By9
				? BaseOrthoSize * (TargetAspect / aspect)
				: BaseOrthoSize;
		}

		float match = isNarrowerThan16By9 ? 0f : 1f;
		SetCanvasMatch(GameAPP.canvas, match);
		SetCanvasMatch(GameAPP.canvasUp, match);
	}

	private void SetClearCamera(Camera view)
	{
		if (view.rect == FullViewport)
		{
			if (clearCamera != null) clearCamera.enabled = false;
			return;
		}

		if (clearCamera == null)
		{
			var background = new GameObject("Letterbox clear camera");
			background.transform.SetParent(transform, false);
			clearCamera = background.AddComponent<Camera>();
			clearCamera.depth = -100f;
			clearCamera.clearFlags = CameraClearFlags.SolidColor;
			clearCamera.backgroundColor = Color.black;
			clearCamera.cullingMask = 0;
			clearCamera.eventMask = 0;
			clearCamera.rect = FullViewport;
			clearCamera.allowHDR = false;
			clearCamera.allowMSAA = false;
			clearCamera.useOcclusionCulling = false;
		}
		clearCamera.targetDisplay = view.targetDisplay;
		clearCamera.targetTexture = view.targetTexture;
		clearCamera.enabled = true;
	}

	private static void SetLetterboxCanvas(GameObject canvasObj)
	{
		if (canvasObj != null && canvasObj.TryGetComponent<CanvasScaler>(out var scaler))
			ViewportCanvasScale.Attach(scaler);
	}

	private static void SetCanvasMatch(GameObject canvasObj, float match)
	{
		if (canvasObj == null)
		{
			return;
		}
		if (canvasObj.TryGetComponent<CanvasScaler>(out var scaler))
		{
			scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
			scaler.matchWidthOrHeight = match;
		}
	}
}

internal sealed class ViewportCanvasScale : MonoBehaviour
{
	private CanvasScaler scaler;
	private Canvas canvas;

	public static void Attach(CanvasScaler scaler)
	{
		if (!scaler.TryGetComponent<ViewportCanvasScale>(out var adapter))
			adapter = scaler.gameObject.AddComponent<ViewportCanvasScale>();
		adapter.Refresh();
	}

	private void Awake()
	{
		scaler = GetComponent<CanvasScaler>();
		canvas = GetComponent<Canvas>();
	}

	private void OnEnable() => IOSDisplayAdapter.SafeAreaChanged += Refresh;
	private void OnDisable() => IOSDisplayAdapter.SafeAreaChanged -= Refresh;

	private void Refresh()
	{
		if (!IOSDisplayAdapter.UsesLetterbox || canvas.worldCamera == null) return;
		var width = canvas.worldCamera.pixelRect.width;
		if (width <= 0f) return;
		scaler.referenceResolution = IOSDisplayAdapter.AuthoredResolution;
		scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
		scaler.scaleFactor = width / IOSDisplayAdapter.AuthoredResolution.x;
		canvas.scaleFactor = scaler.scaleFactor;
	}
}
