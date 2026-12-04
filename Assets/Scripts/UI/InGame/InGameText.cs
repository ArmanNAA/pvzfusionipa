using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class InGameText : MonoBehaviour
{
	private float existTime;
	private bool modalToast;
	private TextMeshProUGUI t;
	private Canvas overlayCanvas;
	private Graphic backdrop;
	private Canvas backdropCanvas;
	private Vector2 authoredBackdropSize;
	private Color authoredBackdropColor;

	public static InGameText Instance;

	public static InGameText EnsureToastHost()
	{
		if (Instance != null && Instance.isActiveAndEnabled)
		{
			EnsureOverlayCanvas(Instance);
			return Instance;
		}
		GameObject loaded = Resources.Load<GameObject>("ui/ingamemenu/Tutor");
		if (loaded != null)
		{
			Transform parent = GameAPP.canvasUp != null ? GameAPP.canvasUp.transform : (GameAPP.canvas != null ? GameAPP.canvas.transform : null);
			GameObject go = parent != null ? Instantiate(loaded, parent, false) : Instantiate(loaded);
			go.name = "Tutor";
			Instance = go.GetComponent<InGameText>();
			if (Instance == null)
			{
				Instance = go.AddComponent<InGameText>();
			}
			EnsureOverlayCanvas(Instance);
			Instance.TimeOver();
			return Instance;
		}

		GameObject root = new GameObject("InGameToastOverlay", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
		var c = root.GetComponent<Canvas>();
		c.renderMode = RenderMode.ScreenSpaceOverlay;
		c.sortingLayerName = "UI";
		c.sortingOrder = 32500;
		var scaler = root.GetComponent<CanvasScaler>();
		scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
		scaler.referenceResolution = IOSDisplayAdapter.AuthoredResolution;
		scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
		DontDestroyOnLoad(root);

		var labelGo = new GameObject("ToastLabel", typeof(RectTransform), typeof(TextMeshProUGUI), typeof(InGameText));
		var rt = labelGo.GetComponent<RectTransform>();
		rt.SetParent(root.transform, false);
		rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
		rt.sizeDelta = new Vector2(960f, 110f);
		rt.anchoredPosition = new Vector2(0f, -380f);

		var bgGo = new GameObject("ToastBg", typeof(RectTransform), typeof(Image));
		var bgRt = bgGo.GetComponent<RectTransform>();
		bgRt.SetParent(rt, false);
		bgRt.anchorMin = Vector2.zero;
		bgRt.anchorMax = Vector2.one;
		bgRt.offsetMin = new Vector2(-24f, -10f);
		bgRt.offsetMax = new Vector2(24f, 10f);
		bgRt.SetAsFirstSibling();
		var bgImg = bgGo.GetComponent<Image>();
		bgImg.color = new Color(0f, 0f, 0f, 0.72f);
		bgImg.raycastTarget = false;

		var tmp = labelGo.GetComponent<TextMeshProUGUI>();
		tmp.fontSize = 32f;
		tmp.alignment = TextAlignmentOptions.Center;
		tmp.color = Color.white;
		tmp.raycastTarget = false;
		tmp.enabled = false;
		bgGo.SetActive(false);

		Instance = labelGo.GetComponent<InGameText>();
		EnsureOverlayCanvas(Instance);
		return Instance;
	}

	private static void EnsureOverlayCanvas(InGameText host)
	{
		if (host == null) return;
		if (host.t == null) host.t = host.GetComponent<TextMeshProUGUI>();
		if (host.t != null) host.t.raycastTarget = false;
		foreach (var g in host.GetComponentsInChildren<Graphic>(true))
		{
			if (g != null) g.raycastTarget = false;
		}
		if (host.overlayCanvas == null) host.overlayCanvas = host.GetComponent<Canvas>();
		if (host.overlayCanvas == null) host.overlayCanvas = host.gameObject.AddComponent<Canvas>();
		host.overlayCanvas.overrideSorting = true;
		host.overlayCanvas.sortingLayerName = "UI";
		host.overlayCanvas.sortingOrder = 32500;
		var raycaster = host.GetComponent<GraphicRaycaster>();
		if (raycaster != null) raycaster.enabled = false;
	}

	private void Awake()
	{
		Instance = this;
		EnsureOverlayCanvas(this);
	}

	private void OnDestroy()
	{
		if (Instance == this) Instance = null;
	}

	private void Start()
	{
		t = GetComponent<TextMeshProUGUI>();
		EnsureOverlayCanvas(this);
	}

	private void Update()
	{
		if (existTime > 0f)
		{
			existTime -= Time.unscaledDeltaTime > 0f ? Time.unscaledDeltaTime : Time.deltaTime;
			if (existTime <= 0f)
			{
				TimeOver();
				return;
			}
		}
		if (!modalToast && Board.Instance != null && (GameAPP.theGameStatus != 0 || Time.timeScale <= 0.001f))
		{
			TimeOver();
		}
	}

	public void EnableText(string text, float time)
	{
		EnsureOverlayCanvas(this);
		if (t == null) t = GetComponent<TextMeshProUGUI>();
		if (t != null)
		{
			t.enabled = true;
			t.text = text ?? string.Empty;
			t.raycastTarget = false;
		}
		modalToast = Board.Instance == null || GameAPP.theGameStatus != 0 || Time.timeScale <= 0.001f;
		ShowBackdrop();
		existTime = Mathf.Max(0.1f, time);
		transform.SetAsLastSibling();
	}

	private void ShowBackdrop()
	{
		if (transform.childCount == 0) return;
		var item = transform.GetChild(0);
		item.gameObject.SetActive(true);
		if (backdrop == null && item.TryGetComponent(out backdrop))
		{
			authoredBackdropSize = backdrop.rectTransform.sizeDelta;
			authoredBackdropColor = backdrop.color;
		}
		if (backdrop != null)
		{
			var rect = backdrop.rectTransform;
			var color = authoredBackdropColor;
			rect.sizeDelta = authoredBackdropSize;
			if (modalToast && t != null)
			{
				Vector2 parentSize = t.rectTransform.rect.size;
				Vector2 size = new Vector2(Mathf.Min(parentSize.x, t.preferredWidth) + 56f,
					Mathf.Max(56f, t.preferredHeight + 22f));
				rect.sizeDelta = size - Vector2.Scale(parentSize, rect.anchorMax - rect.anchorMin);
				color.a = Mathf.Max(color.a, 0.92f);
				if (backdropCanvas == null)
					backdropCanvas = backdrop.GetComponent<Canvas>();
				if (backdropCanvas == null)
					backdropCanvas = backdrop.gameObject.AddComponent<Canvas>();
				backdropCanvas.overrideSorting = true;
				backdropCanvas.sortingLayerID = overlayCanvas.sortingLayerID;
				backdropCanvas.sortingOrder = overlayCanvas.sortingOrder - 1;
			}
			else if (backdropCanvas != null)
				backdropCanvas.overrideSorting = false;
			backdrop.color = color;
			backdrop.raycastTarget = false;
		}
	}

	public void TimeOver()
	{
		if (t == null) t = GetComponent<TextMeshProUGUI>();
		if (t != null) t.enabled = false;
		if (transform.childCount > 0)
		{
			transform.GetChild(0).gameObject.SetActive(false);
		}
		existTime = 0f;
		modalToast = false;
	}
}
