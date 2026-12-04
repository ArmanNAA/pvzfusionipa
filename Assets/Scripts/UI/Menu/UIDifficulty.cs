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
			SetText(EnglishLocalizationManager.Translate("难度：开了"));
		else if (GameAPP.theBoardType == (int)LevelType.SkinLevel)
			SetText(EnglishLocalizationManager.Translate("难度：6"));
		else
			SetText(EnglishLocalizationManager.Translate($"难度：{GameAPP.difficulty}"));
	}

	// Rewritten every frame: translate here (the runtime translator's changes would be overwritten)
	// and only touch the text when it actually changes.
	private void SetText(string value)
	{
		if (t.text != value) t.text = value;
	}
}
