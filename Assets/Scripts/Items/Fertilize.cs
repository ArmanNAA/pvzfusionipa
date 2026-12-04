using UnityEngine;

public class Fertilize : Bucket
{
	private Plant theTargetPlant;

	private Animator anim;

	private bool isUsing;
	private bool isSpent;
	private Vector2Int? pendingCell;
	private Board owner;

	protected override void Start()
	{
		base.Start();
		anim = GetComponent<Animator>();
		gravity = 15f;
		if (pendingCell is Vector2Int cell)
		{
			pendingCell = null;
			UseOnCell(cell);
		}
	}

	protected override void Update()
	{
		if (isUsing || isSpent) return;
		PositionUpdate();
		if (m == null || m.theItemOnMouse != gameObject)
		{
			existTime += Time.deltaTime;
			if (existTime > 30f)
			{
				Object.Destroy(base.gameObject);
			}
		}
	}

	public override void Pick()
	{
		if (m == null || isUsing || isSpent) return;
		base.Pick();
		if (anim != null) anim.SetTrigger("idleToStatic");
	}

	public override void Use()
	{
		if (isUsing || isSpent || pendingCell.HasValue) return;
		owner = GetComponentInParent<Board>();
		if (owner == null) owner = Board.Instance;
		if (owner == null || owner != Board.Instance) return;

		var mouse = owner.GetComponent<Mouse>();
		if (mouse == null) return;
		var cell = new Vector2Int(mouse.theMouseColumn, mouse.theMouseRow);
		if (m == null)
		{
			pendingCell = cell;
			return;
		}
		UseOnCell(cell);
	}

	private void UseOnCell(Vector2Int cell)
	{
		var collider = GetComponent<Collider2D>();
		if (owner != null && owner == Board.Instance && owner.plantArray != null && anim != null)
		{
			foreach (GameObject entry in owner.plantArray)
			{
				if (entry == null || !entry.TryGetComponent<Plant>(out var plant) || plant.thePlantHealth <= 0
					|| plant.thePlantColumn != cell.x || plant.thePlantRow != cell.y)
					continue;

				theTargetPlant = plant;
				Vector3 origin = plant.shadow != null ? plant.shadow.transform.position : plant.transform.position;
				transform.position = new Vector3(origin.x, origin.y + 1.5f);
				isUsing = true;
				if (collider != null) collider.enabled = false;
				if (!anim.GetCurrentAnimatorStateInfo(0).IsName("static")) anim.SetTrigger("idleToStatic");
				anim.SetTrigger("staticToUse");
				GameAPP.PlaySound(65);
				return;
			}
		}
		if (collider != null) collider.enabled = true;
	}

	private void Upgrade()
	{
		if (!isUsing || isSpent) return;
		isSpent = true;
		if (owner == null || owner != Board.Instance || owner.plantArray == null
			|| theTargetPlant == null || theTargetPlant.board != owner || theTargetPlant.thePlantHealth <= 0)
		{
			Object.Destroy(gameObject);
			return;
		}
		int thePlantColumn = theTargetPlant.thePlantColumn;
		int thePlantRow = theTargetPlant.thePlantRow;
		GameObject[] plantArray = owner.plantArray;
		foreach (GameObject gameObject in plantArray)
		{
			if (gameObject == null || !gameObject.TryGetComponent<Plant>(out var component) || component.thePlantHealth <= 0
				|| component.thePlantRow != thePlantRow || component.thePlantColumn != thePlantColumn)
			{
				continue;
			}
			if (component.thePlantType == 906)
			{
				component.Recover(450);
			}
			else
			{
				component.Recover(component.thePlantMaxHealth);
			}
			if (component.attributeCountdown > 0f)
			{
				component.attributeCountdown = ((component.attributeCountdown > 0.5f) ? 0.5f : component.attributeCountdown);
			}
			if (component is ThreeChomper chomper) chomper.SwallowAllHeads();
			if (component is ThreeSeaShroom seaShroom) seaShroom.Mature();
			switch (component.thePlantType)
			{
			case 3:
				component.Die();
				CreatePlant.Instance.SetPlant(thePlantColumn, thePlantRow, 1027, null, default(Vector2), isFreeSet: true);
				break;
			case 1043:
				component.GetComponent<DoomFume>().thePlantAttackCountDown = 0.5f;
				break;
			case 1031:
				component.GetComponent<SunShroom>().Grow();
				break;
			case 1058:
				component.Die();
				CreatePlant.Instance.SetPlant(thePlantColumn, thePlantRow, 14, null, default(Vector2), isFreeSet: true);
				break;
			case 17:
				component.Die();
				CreatePlant.Instance.SetPlant(thePlantColumn, thePlantRow, 1060, null, default(Vector2), isFreeSet: true);
				break;
			case 7:
				component.Die();
				CreatePlant.Instance.SetPlant(thePlantColumn, thePlantRow, 1070, null, default(Vector2), isFreeSet: true);
				break;
			case 12:
			{
				bool flag = false;
				foreach (Transform item in gameObject.transform)
				{
					if (item.gameObject.CompareTag("Plant"))
					{
						flag = true;
						break;
					}
				}
				if (!flag)
				{
					component.Die();
					CreatePlant.Instance.SetPlant(thePlantColumn, thePlantRow, 1067, null, default(Vector2), isFreeSet: true);
				}
				break;
			}
			case 1062:
				component.Die();
				CreatePlant.Instance.SetPlant(thePlantColumn, thePlantRow, 1075, null, default(Vector2), isFreeSet: true);
				break;
			case 1037:
				component.Die();
				CreatePlant.Instance.SetPlant(thePlantColumn, thePlantRow, 1072, null, default(Vector2), isFreeSet: true);
				break;
			}
		}
		Object.Destroy(base.gameObject);
	}
}
