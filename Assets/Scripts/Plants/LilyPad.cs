using Cysharp.Threading.Tasks;
using System.Linq;
using System.Collections.Generic;
using UnityEngine.Rendering;
using PlantType = MixData.PlantType;
using System.Collections;
using UnityEngine;

public class LilyPad : Plant
{
    private float growSpeed = 1f;

	private BoxCollider2D[] col;

	private readonly float floatStrength = 0.05f;

	private readonly float frequency = 1.2f;

	private float existTime;

	private int lilyType = -1;

	private SpriteRenderer r;

	[SerializeField]
	private float growTime;

	protected override void Start()
	{
		base.Start();
		col = GetComponents<BoxCollider2D>();
		startPos = base.transform.position;
		existTime = Random.Range(0f, 0.5f);
	}

	protected override void Update()
	{
		base.Update();
		PostionUpdate();
		if (lilyType != -1 && GameAPP.theGameStatus == 0)
		{
			SummonUpdate();
		}
	}

	private void SummonUpdate()
	{
		growTime += Time.deltaTime;
		if (growTime > 90f)
		{
			growTime = 0f;
			if (CreatePlant.Instance.SetPlant(thePlantColumn, thePlantRow, lilyType) != null)
			{
				Vector2 vector = base.transform.position;
				Object.Instantiate(position: new Vector2(vector.x, vector.y + 0.5f), original: GameAPP.particlePrefab[11], rotation: Quaternion.identity, parent: board.transform);
			}
		}
	}

	protected override void FixedUpdate()
	{
		base.FixedUpdate();
		if (board == null || board.plantArray == null) return;

		bool hasRider = false;
		foreach (GameObject rider in board.plantArray)
		{
			if (rider == null || !rider.TryGetComponent<Plant>(out var plant) || plant == this ||
				plant.thePlantRow != thePlantRow || plant.thePlantColumn != thePlantColumn)
				continue;

			if (lilyType != plant.thePlantType && AllowChange(plant.thePlantType))
			{
				lilyType = plant.thePlantType;
				ChangeSprite(lilyType);
			}
			if (!plant.adjustPosByLily)
			{
				plant.adjustPosByLily = true;
				plant.transform.SetParent(transform);
				AdjustPosition(plant.gameObject, RiderAnchor());
			}
			hasRider = true;
		}
		foreach (BoxCollider2D box in col)
		{
			if (box != null) box.enabled = !hasRider;
		}
	}

    internal void SetDoomGrowth()
    {
        lilyType = (int)PlantType.DoomShroom;
        ChangeSprite(lilyType);
    }

	private void ChangeSprite(int type)
	{
		Sprite sprite = null;
		switch (type)
		{
		case 1:
			sprite = Resources.Load<Sprite>("plants/lilypad/Lily_Sun");
			break;
        case (int)PlantType.DoomShroom:
            sprite = Resources.Load<Sprite>("plants/lilypad/Lily_DoomShroom");
            break;
		case 13:
			sprite = Resources.Load<Sprite>("plants/lilypad/Lily_Squash");
			break;
		case 16:
			sprite = Resources.Load<Sprite>("plants/lilypad/Lily_Jalapeno");
			break;
		case 18:
			sprite = Resources.Load<Sprite>("plants/lilypad/Lily_TorchWood");
			break;
		case 14:
			sprite = Resources.Load<Sprite>("plants/lilypad/Lily_Three");
			break;
		}
		if (sprite != null && r != null)
		{
			r.sprite = sprite;
		}
	}

	private bool AllowChange(int theSeedType)
	{
		switch (theSeedType)
		{
		case 1:
		case 13:
		case 14:
		case 16:
		case 18:
			return true;
		default:
			return false;
		}
	}

	private void PostionUpdate()
	{
		existTime += Time.deltaTime;
		float num = Mathf.Sin(existTime * frequency) * floatStrength;
		base.transform.position = startPos + Vector3.up * num;
	}

	private Vector3 RiderAnchor()
	{
		Vector3 anchor = shadow != null ? shadow.transform.position : transform.position;
		return anchor + Vector3.up * 0.08f;
	}

	private void AdjustPosition(GameObject plant, Vector3 position)
	{
		foreach (Transform item in plant.transform)
		{
			if (item.name == "Shadow")
			{
				Vector3 position2 = item.position;
				Vector3 vector = position - position2;
				plant.transform.position += vector;
			}
		}
		SetPuffTransform(plant);
	}

	public void SetPuffTransform(GameObject plant)
	{
		if (board == null || board.plantArray == null || plant == null ||
			!plant.TryGetComponent<Plant>(out var component)) return;
		CreatePlant creator = board.createPlant;
		if (creator == null || !creator.IsPuff(component.thePlantType)) return;

		bool[] occupied = new bool[3];
		foreach (GameObject rider in board.plantArray)
		{
			if (rider == null || rider == plant || !rider.TryGetComponent<Plant>(out var other) ||
				!creator.IsPuff(other.thePlantType) || !creator.InTheSameBox(component, other))
				continue;
			if (other.place >= 0 && other.place < occupied.Length)
				occupied[other.place] = true;
		}
		if (component.place < 0 || component.place >= occupied.Length || occupied[component.place])
		{
			int freeSlot = System.Array.IndexOf(occupied, false);
			if (freeSlot < 0) return;
			component.place = freeSlot;
		}

		Transform riderShadow = component.shadow != null ? component.shadow.transform : plant.transform;
		Vector3 position = RiderAnchor() + (plant.transform.position - riderShadow.position);
		switch (component.place)
		{
		case 0:
			component.transform.position = new Vector3(position.x, position.y + 0.2f);
			creator.SetPuffLayer(component.gameObject, isLower: true, component.thePlantRow);
			break;
		case 1:
			component.transform.position = new Vector3(position.x + 0.25f, position.y - 0.2f);
			creator.SetPuffLayer(component.gameObject, isLower: false, component.thePlantRow);
			break;
		case 2:
			component.transform.position = new Vector3(position.x - 0.25f, position.y - 0.2f);
			creator.SetPuffLayer(component.gameObject, isLower: false, component.thePlantRow);
			break;
		}
	}

	private IEnumerator SunBright(Material mt)
	{
		for (float j = 1f; j < 4f; j += 0.1f)
		{
			mt.SetFloat("_Brightness", j);
			yield return new WaitForFixedUpdate();
		}
		for (float j = 4f; j > 1f; j -= 0.1f)
		{
			mt.SetFloat("_Brightness", j);
			yield return new WaitForFixedUpdate();
		}
	}

	protected virtual void ProduceSun()
	{
		GameAPP.PlaySound(Random.Range(3, 5), 0.3f);
		CreateCoin.Instance.SetCoin(thePlantColumn, thePlantRow, 0, 0);
	}

	private void SunLilyUpdate()
	{
		thePlantProduceCountDown -= Time.deltaTime;
		if (!(thePlantProduceCountDown < 0f))
		{
			return;
		}
		thePlantProduceCountDown = thePlantProduceInterval;
		thePlantProduceCountDown += Random.Range(-2, 3);
		foreach (Transform item in base.transform)
		{
			if (item.name == "Shadow")
			{
				continue;
			}
			if (item.childCount != 0)
			{
				foreach (Transform item2 in item.transform)
				{
					if (item2.TryGetComponent<SpriteRenderer>(out var component))
					{
						Material material = component.material;
						StartCoroutine(SunBright(material));
					}
				}
			}
			if (item.TryGetComponent<SpriteRenderer>(out var component2))
			{
				Material material2 = component2.material;
				StartCoroutine(SunBright(material2));
			}
		}
		Invoke("ProduceSun", 0.5f);
	}

    protected override void Awake()
    {
        base.Awake();
        col = GetComponents<BoxCollider2D>();
        if (transform.childCount > 0)
            r = transform.GetChild(0).GetComponent<SpriteRenderer>();
    }

    protected virtual void MixUpdate()
    {
        if (board == null) return;
        var plants = Lawnf.Get1x1Plants(thePlantColumn, thePlantRow).ToList();
        bool hasRider = false;
        foreach (var p in plants)
        {
            if (p == null || p == this) continue;
            hasRider = true;
            if (lilyType != p.thePlantType && AllowChange(p.thePlantType))
            {
                lilyType = p.thePlantType;
                ChangeSprite(lilyType);
            }
            if (TypeData.FlyingPlants.Contains(p.thePlantType))
                continue;
            var grid = board.gridSystem?.GetGrid(thePlantColumn, thePlantRow);
            if (grid != null && grid.plants.Count > 0)
                growSpeed = 1.25f;
        }
        if (col != null)
            foreach (var box in col)
                if (box != null) box.enabled = !hasRider;
    }

    public virtual void TakeDamage(int damage, IDamageMaker damageFrom, DamageType damageType = DamageType.Normal, PlantType reportType = (PlantType)(-1), bool fix = false)
    {
        if (col != null && col.Length > 0 && !col[0].enabled)
            return;
        base.TakeDamage(damage);
    }

    private async void DoomUpdate()
    {
        await Cysharp.Threading.Tasks.UniTask.Delay(System.TimeSpan.FromSeconds(0.5f));
        if (this == null || board == null || thePlantHealth <= 0) return;
        MixUpdate();
    }
}
