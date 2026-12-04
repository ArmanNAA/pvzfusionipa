using TMPro;
using UnityEngine;

public class UIDifficulty : MonoBehaviour
{
	private TextMeshProUGUI t;

	private void Start()
	{
		t = GetComponent<TextMeshProUGUI>();
	}

	private void Update()
	{
		if (t == null) return;
		if (GameAPP.developerMode)
			t.text = "难度：开了";
		else if (GameAPP.theBoardType == (int)LevelType.SkinLevel)
			t.text = "难度：6";
		else
			t.text = $"难度：{GameAPP.difficulty}";
	}
}
