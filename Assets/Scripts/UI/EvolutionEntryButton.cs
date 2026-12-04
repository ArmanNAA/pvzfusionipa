using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public sealed class EvolutionEntryButton : Button
{
	private static readonly HashSet<EvolutionEntryButton> visible = new HashSet<EvolutionEntryButton>();

	protected override void OnEnable()
	{
		base.OnEnable();
		visible.Add(this);
		IOSDisplayAdapter.SafeAreaChanged += FitCorner;
		FitCorner();
	}

	protected override void OnDisable()
	{
		visible.Remove(this);
		IOSDisplayAdapter.SafeAreaChanged -= FitCorner;
		base.OnDisable();
	}

	internal void FitCorner()
	{
		var rect = (RectTransform)transform;
		if (IOSDisplayAdapter.GetSafeAnchors(rect, out _, out var corner))
			rect.anchorMin = rect.anchorMax = corner;
	}

	internal static bool ContainsScreenPoint(Vector2 point)
	{
		foreach (var entry in visible)
		{
			var graphic = entry.targetGraphic;
			if (graphic == null || graphic.canvas == null || !entry.IsInteractable())
				continue;
			var canvas = graphic.canvas.rootCanvas;
			var camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
			if (TouchSkillRouter.HitGraphic(graphic, point, camera))
				return true;
		}
		return false;
	}
}
