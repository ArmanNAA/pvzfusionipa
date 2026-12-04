using UnityEngine;
using UnityEngine.UI;

public class ProgressMgr : MonoBehaviour
{
	public static Slider slider;

	public static Board bg;

	private static ProgressMgr current;
	private Slider progress;
	private Board owner;

	private void Awake()
	{
		progress = GetComponent<Slider>();
		owner = GameAPP.board != null ? GameAPP.board.GetComponent<Board>() : GetComponentInParent<Board>();
		current = this;
		slider = progress;
		bg = owner;
	}

	private void Update()
	{
		if (progress == null || owner == null || owner.theMaxWave <= 0) return;

		float target = Mathf.Clamp01((float)owner.theWave / owner.theMaxWave);
		if (progress.value < target)
			progress.value = Mathf.MoveTowards(progress.value, target, Time.deltaTime * 0.1f);
	}

	private void OnDestroy()
	{
		if (current != this) return;
		current = null;
		slider = null;
		bg = null;
	}
}
