using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public sealed class EvolutionCardTile : MonoBehaviour, IPointerDownHandler, IPointerUpHandler,
	IPointerClickHandler, IInitializePotentialDragHandler, IDragHandler
{
	private ScrollRect scroll;
	private Action<int> select;
	private TextMeshProUGUI caption;
	private Image portrait;
	private int seedType;
	public int BoundId => seedType;
	private int? pointer;
	private Vector2 down;
	private bool canceled;
	private int? clickPointer;

	public static bool IsScrollGesture(Vector2 press, Vector2 position)
	{
		return (position - press).sqrMagnitude > 12f * 12f;
	}

	internal void Initialize(ScrollRect parentScroll, Action<int> selected, TextMeshProUGUI text, Image image)
	{
		scroll = parentScroll;
		select = selected;
		caption = text;
		portrait = image;
	}

	internal void Bind(int id, string label, Sprite sprite)
	{
		if (id != seedType)
			canceled = true;
		seedType = id;
		caption.text = label;
		portrait.sprite = sprite;
		portrait.enabled = sprite != null;
		caption.rectTransform.anchorMin = new Vector2(sprite != null ? .34f : .04f, .04f);
	}

	public void OnPointerDown(PointerEventData e)
	{
		if (e.button != PointerEventData.InputButton.Left || pointer.HasValue)
			return;
		pointer = e.pointerId;
		down = e.position;
		clickPointer = null;
		canceled = false;
	}

	public void OnInitializePotentialDrag(PointerEventData e)
	{
		if (pointer != e.pointerId) return;
		scroll.OnInitializePotentialDrag(e);
		e.useDragThreshold = false;
	}

	public void OnDrag(PointerEventData e)
	{
		if (pointer != e.pointerId || !IsScrollGesture(down, e.position)) return;
		canceled = true;
		e.eligibleForClick = false;
		// The ScrollRect owns the rest of this gesture even if this tile is recycled.
		e.pointerDrag = scroll.gameObject;
		var current = e.position;
		e.position = down;
		scroll.OnBeginDrag(e);
		e.position = current;
		scroll.OnDrag(e);
	}

	public void OnPointerUp(PointerEventData e)
	{
		if (pointer != e.pointerId) return;
		canceled |= IsScrollGesture(down, e.position);
		clickPointer = canceled ? (int?)null : e.pointerId;
		pointer = null;
		if (canceled) e.eligibleForClick = false;
	}

	public void OnPointerClick(PointerEventData e)
	{
		if (clickPointer != e.pointerId || canceled) return;
		clickPointer = null;
		select(seedType);
	}

	private void OnDisable()
	{
		pointer = null;
		canceled = true;
		clickPointer = null;
	}
}
