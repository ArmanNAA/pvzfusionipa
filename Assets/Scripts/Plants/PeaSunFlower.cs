using System.Collections;
using UnityEngine;

public class PeaSunFlower : Shooter
{
	private int shotsSinceSun;

	protected override void Update()
	{
		base.Update();
		if (board != null && GameAPP.theGameStatus == 0 && this.IsPlantActive()
			&& thePlantSpeed > 0f && anim != null && anim.speed != 0f)
		{
			PeaSunProduceUpdate();
		}
	}

	protected override GameObject FireShot() => Shoot1()?.gameObject;

	private void PeaSunProduceUpdate()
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
		CreateItem.Instance?.SetCoin(thePlantColumn, thePlantRow, 0, 0);
	}

	protected override Bullet Shoot1()
	{
		if (board == null || CreateBullet.Instance == null) return null;

		Vector3 position = (transform.Find("Shoot") ?? transform).position;
		GameObject shot = CreateBullet.Instance.SetBullet(position.x + 0.1f, position.y, thePlantRow, 8, 0);
		if (shot == null || !shot.TryGetComponent<Bullet>(out var bullet)) return null;

		bullet.Damage = attackDamage;
		bullet.fromType = (MixData.PlantType)thePlantType;
		shotsSinceSun = (shotsSinceSun + 1) % 3;
		if (bullet is SmallSun smallSun) smallSun.ConfigureTowerShot(shotsSinceSun == 0);

		GameAPP.PlaySound(Random.Range(3, 5));
		return bullet;
	}
}
