using UnityEngine;

public class Coin : MonoBehaviour
{
	public int theCoinType;

	public float dieCountDown = 7.5f;

	public int theMoveType;

	public int sunPrice = 25;

	private Transform target;
	private GameObject targetHud;
	private Board owner;
	private bool retiring;

	private float moveSpeed = 300f;

	private bool isLand;

	public float horizontalSpeed = 1.5f;

	public float verticalSpeed = 4f;

	public float gravity = 12f;

	private Vector2 velocity;

	private Vector2 startPosition;

	private void Start()
	{
		owner = GetComponentInParent<Board>();
		if (owner == null) owner = Board.Instance;
		target = FindSunTarget();
		EnsureAboveSeedBank();
		startPosition = base.transform.position;
		velocity = new Vector2(Random.Range(-1.5f, 1.5f), verticalSpeed);
		if (theCoinType == (int)ItemType.BlueSun)
		{
			sunPrice = Lawnf.TravelAdvanced(1002) ? 50 : 35;
		}
		else if (theCoinType == (int)ItemType.SmallBlueSun)
		{
			sunPrice = Lawnf.TravelAdvanced(1002) ? 25 : 20;
		}
		else if (theCoinType == (int)ItemType.BigSun)
		{
			sunPrice = 50;
		}
		else if (theCoinType == (int)ItemType.SmallSun)
		{
			sunPrice = 15;
		}
		else if (theCoinType == (int)ItemType.LittleSun)
		{
			sunPrice = 5;
		}
	}

	private Transform FindSunTarget()
	{
		targetHud = owner != null ? owner.theInGameUI : null;
		var hud = targetHud != null ? targetHud.GetComponent<InGameUIMgr>() : InGameUIMgr.Instance;
		var bank = hud != null && hud.SeedBank != null ? hud.SeedBank.transform.Find("SunPosition") : null;
		if (bank != null && bank.gameObject.activeInHierarchy) return bank;

		if (targetHud == null)
			return GameObject.Find("SunPosition")?.transform;

		foreach (var node in targetHud.GetComponentsInChildren<Transform>())
			if (node.name == "SunPosition" && node.gameObject.activeInHierarchy)
				return node;
		return null;
	}

	private void EnsureAboveSeedBank()
	{
		bool needsUiLayer = false;
		foreach (var rend in GetComponentsInChildren<Renderer>(true))
		{
			if (rend.sortingLayerName != "UI" || rend.sortingOrder < 100)
			{
				needsUiLayer = true;
				break;
			}
		}
		if (needsUiLayer)
		{
			int offset = owner != null ? 5 * owner.theTotalNumOfCoin : 0;
			CreateCoin.ApplyUiSortingLayer(gameObject, offset);
		}
	}

	private void Update()
	{
		if (retiring) return;
		if (Time.timeScale != 0f && ((GameAPP.autoCollect && isLand) || theMoveType == 1))
		{
			MoveToPosition();
		}
		else if (!isLand)
		{
			velocity.y -= gravity * Time.deltaTime;
			base.transform.Translate(velocity * Time.deltaTime);
			if (base.transform.position.y < startPosition.y - 0.5f)
			{
				isLand = true;
			}
		}
	}

	private void MoveToPosition()
	{
		if (owner == null || owner != Board.Instance)
		{
			Die();
			return;
		}
		if (target == null || !target.gameObject.activeInHierarchy || targetHud != (owner != null ? owner.theInGameUI : null))
			target = FindSunTarget();
		if (target == null)
		{
			CreditAndDie();
			return;
		}
		if ((target.position - base.transform.position).magnitude > 2f)
		{
			base.transform.position = Vector3.MoveTowards(base.transform.position, target.position, moveSpeed * Time.deltaTime);
			return;
		}
		moveSpeed -= 20f * Time.deltaTime;
		base.transform.position = Vector3.MoveTowards(base.transform.position, target.position, moveSpeed * Time.deltaTime);
		base.transform.localScale -= new Vector3(5f * Time.deltaTime, 5f * Time.deltaTime, 5f * Time.deltaTime);
		if (base.transform.localScale.x < 0.3f)
			CreditAndDie();
	}

	private void CreditAndDie()
	{
		if (retiring) return;
		if (owner != null && owner == Board.Instance)
			owner.GetSun(EvolutionModeDirector.ApplyRewardBoost(sunPrice), false);
		Die();
	}

	public void Die()
	{
		if (retiring) return;
		retiring = true;
		var parentBoard = owner != null ? owner : GetComponentInParent<Board>();
		GameObject[] coinArray = parentBoard != null ? parentBoard.coinArray : null;
		for (int i = 0; coinArray != null && i < coinArray.Length; i++)
		{
			if (coinArray[i] == base.gameObject)
			{
				coinArray[i] = null;
				break;
			}
		}
		Object.Destroy(base.gameObject);
	}

	// The legacy sprites do not have 2D colliders. Mobile world input delegates
	// here after the HUD, modal and letterbox checks.
	public bool TryCollect()
	{
		if (retiring || GameAPP.autoCollect || theMoveType == 1) return false;
		theMoveType = 1;
		return true;
	}

	private void OnMouseDown()
	{
		if (!EvolutionCardPanel.BlocksLegacyPointer)
			TryCollect();
	}
}
