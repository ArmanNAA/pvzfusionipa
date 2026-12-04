using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class EvolutionModePanel : MonoBehaviour
{
	private static readonly Color Surface = new Color32(49, 58, 42, 255);
	private static readonly Color Selected = new Color32(180, 218, 139, 255);
	private static readonly Color Unselected = new Color32(248, 233, 199, 255);
	private static readonly Vector2 EntryOffset = new Vector2(-24f, -220f);
	private static EvolutionModePanel current;
	private static int closeFrame = -1;

	private RectTransform drawer;
	private TextMeshProUGUI entryLabel;
	private TextMeshProUGUI environmentStatus;
	private readonly Option[] options = new Option[6];
	private Camera legacyCamera;
	private int previousEventMask;
	private float refreshAt;

	public static bool IsOpen => current != null;
	internal static bool BlocksLegacyPointer => IsOpen || closeFrame == Time.frameCount;

	public static EvolutionModePanel Attach(Canvas canvas)
	{
		var root = EvolutionCardPanel.MakeRect("EvolutionModeControls", canvas.transform);
		root.anchorMin = root.offsetMin = root.offsetMax = Vector2.zero;
		root.anchorMax = Vector2.one;
		var controls = root.gameObject.AddComponent<EvolutionModePanel>();
		controls.Build();
		return controls;
	}

	private void Build()
	{
		var button = EvolutionCardPanel.CreateToggle(transform, "演进模式", EntryOffset, ToggleDrawer);
		entryLabel = button.GetComponentInChildren<TextMeshProUGUI>();

		drawer = EvolutionCardPanel.MakeRect("EvolutionModeDrawer", transform);
		drawer.anchorMin = drawer.anchorMax = drawer.pivot = Vector2.one;
		drawer.gameObject.AddComponent<Image>().color = Surface;
		var layout = drawer.gameObject.AddComponent<VerticalLayoutGroup>();
		layout.padding = new RectOffset(14, 14, 12, 12);
		layout.spacing = 6;
		layout.childControlWidth = layout.childControlHeight = true;
		layout.childForceExpandWidth = layout.childForceExpandHeight = true;

		environmentStatus = EvolutionCardPanel.MakeText(
			EvolutionCardPanel.MakeRect("EnvironmentStatus", drawer), "", 24f, Color.white, TextAlignmentOptions.Center);
		AddOption(0, "SpeedBoost", "射速 +25%", () => EvolutionModeDirector.OdysseySpeedBoostEnabled,
			EvolutionModeDirector.SetOdysseySpeedBoost);
		AddOption(1, "RewardBoost", "阳光拾取与金币 +50%", () => EvolutionModeDirector.OdysseyRewardBoostEnabled,
			EvolutionModeDirector.SetOdysseyRewardBoost);
		AddOption(2, "UltimateFusion", "究极融合解锁", () => EvolutionModeDirector.UltimateFusionUnlocked,
			EvolutionModeDirector.SetUltimateFusionUnlocked);
		AddOption(3, "Fog", "浓雾", () => EvolutionFogSystem.IsFogEnabled,
			EvolutionModeDirector.SetFogEnabled);
		AddOption(4, "Snow", "极寒", () => EvolutionSnowSystem.IsSnowEnvironmentActive,
			EvolutionModeDirector.SetSnowEnvironmentActive);
		AddOption(5, "ExtendedWaves", "拓展波次与首领", () => EvolutionModeDirector.ExtendedWavesEnabled,
			EvolutionModeDirector.SetExtendedWavesEnabled);
		drawer.gameObject.SetActive(false);
		FitSafeArea();
		RefreshLabels();
	}

	private void AddOption(int index, string name, string caption, Func<bool> read, Action<bool> set)
	{
		var button = EvolutionCardPanel.MakeRect(name, drawer).gameObject.AddComponent<Button>();
		EvolutionCardPanel.StyleButton(button, caption, () => set(!read()));
		options[index] = new Option(caption, read, button);
	}

	private void ToggleDrawer()
	{
		if (current == this)
		{
			CloseDrawer();
			return;
		}
		if (EvolutionCardPanel.IsOpen || current != null)
			return;

		current = this;
		legacyCamera = Camera.main;
		if (legacyCamera != null)
		{
			previousEventMask = legacyCamera.eventMask;
			legacyCamera.eventMask = 0;
		}
		transform.SetAsLastSibling();
		drawer.gameObject.SetActive(true);
		FitSafeArea();
		RefreshLabels();
	}

	internal static void CloseCurrent() => current?.CloseDrawer();

	internal void CloseDrawer()
	{
		if (current != this)
			return;
		closeFrame = Time.frameCount;
		current = null;
		if (legacyCamera != null)
			legacyCamera.eventMask = previousEventMask;
		legacyCamera = null;
		drawer.gameObject.SetActive(false);
		RefreshLabels();
	}

	private void OnEnable()
	{
		IOSDisplayAdapter.SafeAreaChanged += FitSafeArea;
		EvolutionModeDirector.Changed += RefreshLabels;
		FitSafeArea();
		RefreshLabels();
	}

	private void OnDisable()
	{
		IOSDisplayAdapter.SafeAreaChanged -= FitSafeArea;
		EvolutionModeDirector.Changed -= RefreshLabels;
		CloseDrawer();
	}

	private void OnRectTransformDimensionsChange() => FitSafeArea();

	private void FitSafeArea()
	{
		if (drawer == null || !IOSDisplayAdapter.GetSafeAnchors(drawer, out var min, out var max))
			return;

		drawer.anchorMin = drawer.anchorMax = max;
		var size = ((RectTransform)transform).rect.size;
		float availableHeight = size.y * (max.y - min.y);
		drawer.sizeDelta = new Vector2(
			Mathf.Clamp(size.x * (max.x - min.x) - 48f, 0f, 444f),
			Mathf.Clamp(availableHeight - 320f, 0f, 410f));
		drawer.anchoredPosition = EntryOffset + new Vector2(0f, -64f);
	}

	private void Update()
	{
		if (current == this && Time.unscaledTime >= refreshAt)
		{
			refreshAt = Time.unscaledTime + 0.25f;
			RefreshEnvironmentStatus();
		}
	}

	private void RefreshLabels()
	{
		if (entryLabel == null || environmentStatus == null)
			return;
		string weather = (EvolutionFogSystem.IsFogEnabled ? " · 雾" : "")
			+ (EvolutionSnowSystem.IsSnowEnvironmentActive ? " · 寒" : "");
		entryLabel.text = current == this ? "收起模式" : "演进模式" + weather;
		foreach (var option in options)
		{
			bool enabled = option.Read();
			option.Label.text = option.Caption + (enabled ? " · 开启" : " · 关闭");
			option.Button.targetGraphic.color = enabled ? Selected : Unselected;
		}
		RefreshEnvironmentStatus();
	}

	private void RefreshEnvironmentStatus()
	{
		var seconds = Mathf.CeilToInt(EvolutionFogSystem.RemainingClearSeconds);
		string fog = !EvolutionFogSystem.IsFogEnabled ? "无雾" : seconds > 0 ? $"清雾 {seconds}s" : "浓雾生效";
		int frosted = 0;
		if (EvolutionSnowSystem.IsSnowEnvironmentActive && Board.Instance != null)
		{
			foreach (var unit in Board.Instance.plantArray)
			{
				if (unit != null && unit.TryGetComponent<Plant>(out var plant) && EvolutionSnowSystem.GetFrostLevel(plant) > 0f)
					frosted++;
			}
		}
		string snow = EvolutionSnowSystem.IsSnowEnvironmentActive ? $"极寒 · 积霜 {frosted}" : "常温";
		environmentStatus.text = fog + "   |   " + snow;
	}

	private sealed class Option
	{
		public readonly string Caption;
		public readonly Func<bool> Read;
		public readonly Button Button;
		public readonly TextMeshProUGUI Label;

		public Option(string caption, Func<bool> read, Button button)
		{
			Caption = caption;
			Read = read;
			Button = button;
			Label = button.GetComponentInChildren<TextMeshProUGUI>();
		}
	}
}
