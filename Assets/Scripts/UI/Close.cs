using UnityEngine;

public class Close : MonoBehaviour
{
	public Sprite highLightSprite;

	private Sprite originSprite;

	private Vector3 originPosition;

	private SpriteRenderer r;

	public bool CloseGroup;

	private void Start()
	{
		originPosition = base.transform.position;
		r = GetComponent<SpriteRenderer>();
		originSprite = r.sprite;
	}

	private void OnMouseEnter()
	{
		if (EvolutionCardPanel.BlocksLegacyPointer) return;
		r.sprite = highLightSprite;
		CursorChange.SetClickCursor();
	}

	private void OnMouseExit()
	{
		base.transform.position = originPosition;
		r.sprite = originSprite;
		CursorChange.SetDefaultCursor();
	}

	private void OnMouseDown()
	{
		if (EvolutionCardPanel.BlocksLegacyPointer) return;
		GameAPP.PlaySound(29);
		base.transform.position = originPosition + new Vector3(0.02f, -0.02f, 0f);
	}

	private void OnMouseUp()
	{
		base.transform.position = originPosition;
		if (EvolutionCardPanel.BlocksLegacyPointer) return;
		CursorChange.SetDefaultCursor();
		if (!CloseGroup)
		{
			Object.Destroy(base.transform.parent.gameObject);
			UIMgr.EnterMainMenu();
		}
		else
		{
			base.transform.parent.parent.GetComponent<AlmanacPlantCtrl>().ShowBasicCard();
		}
	}
}
