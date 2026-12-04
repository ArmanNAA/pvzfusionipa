using TMPro;
using UnityEngine;

public class UIZombieNum : MonoBehaviour
{
	private TextMeshProUGUI t;
	private Board board;

	private void Start()
	{
		t = GetComponent<TextMeshProUGUI>();
		board = GetComponentInParent<Board>() ?? Board.Instance;
	}

	private void Update()
	{
		if (t == null) return;
		if (ReferenceEquals(board, null)) board = Board.Instance;
		if (board != null)
		{
			// Rewritten every frame, so translate here; the runtime translator's change would not stick.
			string text = EnglishLocalizationManager.Translate(board.boardTag.isFruitNinjia
				? $"场上敌人数量：{board.theCurrentNumOfZombieUncontroled}\n当前分数：{(int)board.thePoints}"
				: $"场上敌人数量：{board.theCurrentNumOfZombieUncontroled}");
			if (t.text != text) t.text = text;
		}
	}
}
