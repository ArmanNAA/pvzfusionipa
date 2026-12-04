using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class PrizeMgr : MonoBehaviour
{
	private float horizontalSpeed = 1.5f;

	private float verticalSpeed = 4f;

	private float gravity = 9.8f;

	private Vector2 velocity;

	private Vector2 startPosition;

	private bool isLand;

	private bool isClicked;

	private bool returningToMenu;

	public bool isTrophy;

	private void Start()
	{
		startPosition = base.transform.position;
		velocity = new Vector2(0f - horizontalSpeed, verticalSpeed);
		var board = Board.Instance;
		if (board != null && board.boardTag.snowBoss && transform.childCount > 0)
		{
			var image = transform.GetChild(0);
			var snowAward = Resources.Load<Sprite>("board/award/SnowBossAword");
			if (snowAward != null && image.TryGetComponent<SpriteRenderer>(out var spriteRenderer))
			{
				spriteRenderer.sprite = snowAward;
				image.localScale = Vector3.one;
			}
		}
	}

	private void Update()
	{
		if (!isLand)
		{
			velocity.y -= gravity * Time.deltaTime;
			base.transform.Translate(velocity * Time.deltaTime);
			if (base.transform.position.y < startPosition.y - 0.5f)
			{
				isLand = true;
			}
		}
		if (Input.GetMouseButtonDown(0) && !isClicked
			&& !EvolutionCardPanel.BlocksLegacyPointer && !UIModalInput.BlocksWorldInput)
		{
			Click();
		}
	}

	private void Click()
	{
		var camera = Camera.main;
		if (camera == null) return;
		foreach (var hit in Physics2D.RaycastAll(camera.ScreenToWorldPoint(Input.mousePosition), Vector2.zero))
		{
			if (hit.collider == null || hit.collider.GetComponentInParent<PrizeMgr>() != this) continue;
			Clicked();
			return;
		}
	}

	private bool TryGetCurrentBoard(out Board board)
	{
		board = GetComponentInParent<Board>(true);
		if (board == null)
		{
			board = Board.Instance;
			return true;
		}
		return board == Board.Instance && board.gameObject.activeInHierarchy;
	}

	public void GoBack()
	{
		if (returningToMenu || !TryGetCurrentBoard(out var board)) return;
		returningToMenu = true;
		SaveInfo.Instance?.SavePlayerData();
		var boardTag = board != null ? board.boardTag : default(Board.BoardTag);
		if (boardTag.rogueShooting)
		{
			UIMgr.EnterMainMenu();
			return;
		}
		if (isClicked && isTrophy && GameAPP.theBoardType == (int)LevelType.Advanture && CheckAdv.ContinueCampaign)
		{
			UIMgr.EnterGame((int)LevelType.Advanture, CheckAdv.CurrentStage);
			return;
		}
		UIMgr.EnterAdvantureMenu(boardTag);
	}

	private IEnumerator MoveAndScaleObject()
	{
		Vector3 initialPosition = base.transform.localPosition;
		Vector3 initialScale = base.transform.localScale;
		Vector3 targetPosition = new Vector3(10f, -3f, base.transform.position.z);
		Vector3 targetScale = new Vector3(0.5f, 0.5f, 0.5f);
		float moveSpeed = 0.8f;
		float t = 0f;
		while (t < 1f)
		{
			base.transform.localPosition = Vector3.Lerp(initialPosition, targetPosition, t);
			base.transform.localScale = Vector3.Lerp(initialScale, targetScale, t);
			t += Time.deltaTime * moveSpeed;
			yield return null;
		}
		StartCoroutine(LightOut());
		GameAPP.PlaySound(37);
		Invoke(nameof(GoBack), 3f);
	}

	private IEnumerator LightOut()
	{
		var image = transform.childCount > 0 ? transform.GetChild(0) : null;
		var glow = transform.childCount > 2 ? transform.GetChild(2) : null;
		var renderer = isTrophy ? null : GetComponent<SpriteRenderer>();
		if (renderer == null && image != null)
			renderer = image.GetComponent<SpriteRenderer>();
		var title = !isTrophy && image != null ? image.GetComponent<TextMeshPro>() : null;
		var outline = !isTrophy && image != null && image.childCount > 0
			? image.GetChild(0).GetComponent<TextMeshPro>() : null;
		Vector3 initialScale = transform.localScale;
		Vector3 targetScale = Vector3.one * 400f;
		const float speed = 0.25f;
		Color color = renderer != null ? renderer.color : Color.white;
		float t = 0f;
		while (t < 1f)
		{
			if (glow != null) glow.localScale = Vector3.Lerp(initialScale, targetScale, t);
			color.a = Mathf.Max(0f, color.a - Time.deltaTime * speed);
			if (renderer != null) renderer.color = color;
			if (title != null) title.color = color;
			if (outline != null) outline.color = color;
			t += Time.deltaTime * speed;
			yield return null;
		}
	}

	private static void MarkIZCompleted()
	{
		int level = GameAPP.theBoardLevel;
		if (level < 0) return;
		if (level >= GameAPP.gameLevelCompleted.Length)
			System.Array.Resize(ref GameAPP.gameLevelCompleted, level + 1);
		GameAPP.gameLevelCompleted[level] = true;
	}

	public void Clicked()
	{
		if (isClicked || returningToMenu || !TryGetCurrentBoard(out var board)) return;
		isClicked = true;
		if (!isTrophy)
		{
			RestartBoss2();
			return;
		}
		if (Mouse.Instance != null && Mouse.Instance.theItemOnMouse != null)
		{
			Mouse.Instance.ClearItemOnMouse(clearItem: true);
		}
		switch (GameAPP.theBoardType)
		{
		case 0:
			CheckAdv.RecordVictory(GameAPP.theBoardLevel);
			if (GameAPP.theBoardLevel >= 0 && GameAPP.theBoardLevel < GameAPP.advLevelCompleted.Length)
				GameAPP.advLevelCompleted[GameAPP.theBoardLevel] = true;
			break;
		case 1:
			if (GameAPP.theBoardLevel >= 0)
			{
				if (GameAPP.theBoardLevel >= GameAPP.clgLevelCompleted.Length)
					System.Array.Resize(ref GameAPP.clgLevelCompleted, GameAPP.theBoardLevel + 1);
				GameAPP.clgLevelCompleted[GameAPP.theBoardLevel] = true;
			}
			break;
		case 2:
			MarkIZCompleted();
			break;
		case 3:
			if (GameAPP.theBoardLevel >= 0)
			{
				if (GameAPP.theBoardLevel >= GameAPP.survivalLevelCompleted.Length)
					System.Array.Resize(ref GameAPP.survivalLevelCompleted, GameAPP.theBoardLevel + 1);
				GameAPP.survivalLevelCompleted[GameAPP.theBoardLevel] = true;
			}
			break;
		case (int)LevelType.Explore:
			if (GameAPP.theBoardLevel >= 0)
			{
				GameAPP.exploreLevelCompleted.Add(GameAPP.theBoardLevel);
				GameAPP.config?.levelComplete?.LevelVictory(LevelType.Explore, GameAPP.theBoardLevel);
			}
			break;
		case (int)LevelType.TravelAdvanture:
			GameAPP.config?.travelLevelCompleted_runTime?.Add((TravelAdvanture)GameAPP.theBoardLevel);
			GameAPP.config?.levelComplete?.LevelVictory(LevelType.TravelAdvanture, GameAPP.theBoardLevel);
			break;
		case (int)LevelType.SkinLevel:
			GameAPP.skinLevelCompleted.Add(GameAPP.theBoardLevel);
			GameAPP.config?.levelComplete?.LevelVictory(LevelType.SkinLevel, GameAPP.theBoardLevel);
			break;
		case (int)LevelType.AbyssRealm:
		{
			if (board != null)
				GameLevel.Abyss.AbyssManager.Instance?.OnBoardWin(board);
			var abyssData = GameLevel.Abyss.AbyssManager.Data ?? EvolutionModeSaves.Current.LoadAbyss();
			if (abyssData != null)
			{
				int nextArrived = Mathf.Max(abyssData.arrivedLevel, GameAPP.theBoardLevel + 1);
				if (nextArrived > abyssData.arrivedLevel)
				{
					abyssData.arrivedLevel = nextArrived;
					EvolutionModeSaves.Current.SaveAbyss(abyssData);
				}
			}
			GameAPP.config?.levelComplete?.LevelVictory(LevelType.AbyssRealm, GameAPP.theBoardLevel);
			break;
		}
		case (int)LevelType.TowerLevel:
		{
			var towerData = TowerManager.Instance?.Data ?? EvolutionModeSaves.Current.LoadTower();
			if (towerData == null || GameAPP.theBoardLevel < 1) break;
			int clearedLevel = GameAPP.theBoardLevel;
			if (clearedLevel + 1 > towerData.towerLevel)
				towerData.towerLevel = clearedLevel + 1;
			towerData.unlockedPlants ??= new List<MixData.PlantType>();
			foreach (var kv in TowerData.UnlockPlantLevel)
			{
				if (kv.Value <= clearedLevel && !towerData.unlockedPlants.Contains(kv.Key))
					towerData.unlockedPlants.Add(kv.Key);
			}
			EvolutionModeSaves.Current.SaveTower(towerData);
			GameAPP.config?.levelComplete?.LevelVictory(LevelType.TowerLevel, GameAPP.theBoardLevel);
			break;
		}
		case (int)LevelType.StarAdvanture:
			board?.GetComponent<AdvantureManager>()?.LevelComplete((AdvantureLevel)GameAPP.theBoardLevel);
			break;
		case (int)LevelType.NewAdvanture:
			GameAPP.config?.levelComplete?.LevelVictory(LevelType.NewAdvanture, GameAPP.theBoardLevel);
			if (GameLevel.NightSnowLevelData.SaveCleared(GameAPP.theBoardLevel)
				&& GameLevel.LevelManager.TryGetLevelData(LevelType.NewAdvanture, GameAPP.theBoardLevel, out var entry))
			{
				int rewardId = (int)entry.PlantUnlockedIfPassedThisLevel;
				if (rewardId >= 0) GameAPP.unlockMixPlant[rewardId] = true;
			}
			break;
		}
		if (GameAPP.theBoardType == (int)LevelType.Advanture || GameAPP.theBoardType == (int)LevelType.NewAdvanture)
			PlantDataManager.UpdateUnlockStatus();
		if (board != null && board.boardTag.rogueShooting
			&& board.TryGetComponent<GameLevel.RogueShooting.ShootingManager>(out var shooting))
		{
			shooting.SettleGodCoins(GameResult.Victory);
			if (!string.IsNullOrEmpty(shooting.GodCoinRewardDescription))
				InGameText.Instance?.ShowText(shooting.GodCoinRewardDescription, 4f, -400f);
		}
		StartCoroutine(MoveAndScaleObject());
		GameAPP.PlaySound(84);
		if (GameAPP.music != null) GameAPP.music.Stop();
		if (GameAPP.musicDrum != null) GameAPP.musicDrum.Stop();
		if (transform.childCount > 1) transform.GetChild(1).gameObject.SetActive(true);
		isLand = true;
		SaveInfo.Instance?.SavePlayerData();
		board?.ClearTheBoard();
	}

	public void RestartBoss2()
	{
		var board = Board.Instance;
		Destroy(gameObject);
		if (board == null) return;

		board.boardTag.isBoss2 = true;
		CreateZombie.Instance?.SetZombie(0, 2, (int)ZombieType.ZombieBoss2);
		GameAPP.ChangeMusic(MusicType.Boss2);

		foreach (var plant in Lawnf.GetAllPlants(board))
		{
			if (plant != null) plant.Die();
		}

		if (ConveyManager.Instance != null)
		{
			ConveyManager.Instance.ClearCards();
		}

		if (CreatePlant.Instance != null)
		{
			int cols = board.boxType != null ? board.boxType.GetLength(0) : 10;
			for (int row = 0; row < 5; row++)
			{
				for (int col = 0; col < cols; col++)
				{
					CreatePlant.Instance.SetPlant(col, row, (int)MixData.PlantType.Pot, isFreeSet: true);
				}
			}
		}

		if (Glove.Instance != null) Glove.Instance.gameObject.SetActive(false);
		if (Hammer.Instance != null) Hammer.Instance.gameObject.SetActive(false);

		var ui = board.theInGameUI != null ? board.theInGameUI.transform : null;
		if (ui != null && ui.childCount > 0)
		{
			var header = ui.GetChild(0);
			if (header.childCount > 0) header.GetChild(0).gameObject.SetActive(false);
			if (header.childCount > 1) header.GetChild(1).gameObject.SetActive(true);
		}
		board.theCurrentNumOfZombieUncontroled = 0;
	}
}

