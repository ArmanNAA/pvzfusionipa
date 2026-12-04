using UnityEngine;

public class ClgLevelMgr : MonoBehaviour
{
	public int currentPage;

	public void ChangePage(int page)
	{
		if (transform.childCount == 0) return;

		currentPage = Mathf.Clamp(page, 0, transform.childCount - 1);
		foreach (Transform item in transform)
			item.gameObject.SetActive(item.GetSiblingIndex() == currentPage);
	}
}
