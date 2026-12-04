using TMPro;
using UnityEngine;

public class LookZombie : MonoBehaviour
{
	private Vector3 originPosition;


	private void Start()
	{
		originPosition = base.transform.position;
		foreach (TMP_Text label in GetComponentsInChildren<TMP_Text>(true))
			label.text = "僵尸图鉴";
	}

	private void OnMouseEnter()
	{
		if (EvolutionCardPanel.BlocksLegacyPointer) return;
		CursorChange.SetClickCursor();
	}

	private void OnMouseExit()
	{
		base.transform.position = originPosition;
		CursorChange.SetDefaultCursor();
	}

	private void OnMouseDown()
	{
		if (EvolutionCardPanel.BlocksLegacyPointer) return;
		GameAPP.PlaySound(28);
		base.transform.position = originPosition + new Vector3(0.02f, -0.02f, 0f);
	}

	private void OnMouseUp()
	{
		base.transform.position = originPosition;
		if (EvolutionCardPanel.BlocksLegacyPointer) return;
		CursorChange.SetDefaultCursor();
		EvolutionZombieIndex.Open(transform);
	}
}
