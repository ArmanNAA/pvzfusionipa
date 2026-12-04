using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class DifficultyMgr : MonoBehaviour
{
	private Slider slider;

	private TextMeshProUGUI t;

	private void Start()
	{
		slider = GetComponent<Slider>();
		if (slider == null) return;

		slider.SetValueWithoutNotify(GameAPP.difficulty);
		if (transform.childCount > 3)
			t = transform.GetChild(3).GetComponent<TextMeshProUGUI>();
		Update();
	}

	private void Update()
	{
		if (slider == null) return;

		Board board = Board.Instance;
		int lockedDifficulty = GameAPP.theBoardType == (int)LevelType.SkinLevel
			? 5
			: board != null ? board.lockedDifficulty : -1;
		slider.interactable = lockedDifficulty == -1;
		if (lockedDifficulty != -1)
		{
			slider.SetValueWithoutNotify(lockedDifficulty);
			GameAPP.difficulty = lockedDifficulty;
			if (t != null) SetLabel("锁定");
			return;
		}

		GameAPP.difficulty = (int)slider.value;
		if (t == null) return;
		SetLabel(slider.value switch
		{
			0f => "简单模式",
			1f => "普通模式",
			2f => "正常模式",
			3f => "困难模式",
			4f => "极难模式",
			5f => "你确定？",
			_ => t.text
		});
	}

	// Update() rewrites this label every frame, so the runtime translator's English never sticks.
	// Translate here, and only assign when the text actually changes.
	private void SetLabel(string chinese)
	{
		string text = EnglishLocalizationManager.Translate(chinese);
		if (t.text != text) t.text = text;
	}
}
