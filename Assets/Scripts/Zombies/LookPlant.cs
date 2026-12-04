using UnityEngine;

public class LookPlant : MonoBehaviour
{
	private Vector3 originPosition;

	private SpriteRenderer r;

	private void Start()
	{
		originPosition = base.transform.position;
	}

	private void OnMouseEnter()
	{
		if (EvolutionCardPanel.BlocksLegacyPointer) return;
		base.transform.GetChild(0).gameObject.SetActive(value: true);
		CursorChange.SetClickCursor();
	}

	private void OnMouseExit()
	{
		base.transform.position = originPosition;
		base.transform.GetChild(0).gameObject.SetActive(value: false);
		CursorChange.SetDefaultCursor();
	}

	private void OnMouseDown()
	{
		if (EvolutionCardPanel.BlocksLegacyPointer) return;
		GameAPP.PlaySound(19);
		base.transform.position = originPosition + new Vector3(0.02f, -0.02f, 0f);
	}

	private void OnMouseUp()
	{
		base.transform.position = originPosition;
		if (EvolutionCardPanel.BlocksLegacyPointer) return;
		CursorChange.SetDefaultCursor();
		UIMgr.LookPlant();
		Object.Destroy(base.transform.parent.gameObject);
	}
}
