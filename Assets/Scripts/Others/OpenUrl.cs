using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class OpenUrl : MonoBehaviour, IPointerClickHandler
{
	private const string DefaultUrl = "https://space.bilibili.com/3546619314178489";
	private const string AlternateUrl = "https://space.bilibili.com/85881762";

	[SerializeField] private string url = string.Empty;
	public int type;

	private int lastClickFrame = -1;

	void IPointerClickHandler.OnPointerClick(PointerEventData eventData)
	{
		if (eventData != null && RetinaPointerInput.IsTap(eventData, this, eventData.pressPosition))
			QueueOpen();
	}

	private void OnMouseUp()
	{
		if (EventSystem.current != null && TryGetComponent<Graphic>(out var graphic)
			&& graphic.raycastTarget && graphic.canvas != null)
			return;

		QueueOpen();
	}

	private void QueueOpen()
	{
		if (!isActiveAndEnabled || lastClickFrame == Time.frameCount || !UIModalInput.CanReceive(this))
			return;

		lastClickFrame = Time.frameCount;
		string destination = string.IsNullOrEmpty(url) ? (type == 0 ? DefaultUrl : AlternateUrl) : url;
		StartCoroutine(OpenURLCoroutine(destination));
	}

	private IEnumerator OpenURLCoroutine(string destination)
	{
		yield return null;
		Application.OpenURL(destination);
	}
}
