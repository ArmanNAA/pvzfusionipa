using UnityEngine;

public class WallNut : Plant
{
	protected override void Start()
	{
		base.Start();
		ReplaceSprite();
	}

	public override void Recover(int health)
	{
		base.Recover(health);
		ReplaceSprite();
	}

	public override void TakeDamage(int damage)
	{
		base.TakeDamage(damage);
		ReplaceSprite();
	}

	protected virtual void ReplaceSprite()
	{
		// The legacy damage stages require three root children.
		if (transform.childCount < 3) return;

		if (thePlantHealth > thePlantMaxHealth * 2 / 3)
		{
			base.transform.GetChild(0).gameObject.SetActive(value: true);
			base.transform.GetChild(1).gameObject.SetActive(value: false);
			base.transform.GetChild(2).gameObject.SetActive(value: false);
		}
		if (thePlantHealth > thePlantMaxHealth / 3 && thePlantHealth < thePlantMaxHealth * 2 / 3)
		{
			base.transform.GetChild(0).gameObject.SetActive(value: false);
			base.transform.GetChild(1).gameObject.SetActive(value: true);
			base.transform.GetChild(2).gameObject.SetActive(value: false);
		}
		if (thePlantHealth < thePlantMaxHealth / 3)
		{
			base.transform.GetChild(0).gameObject.SetActive(value: false);
			base.transform.GetChild(1).gameObject.SetActive(value: false);
			base.transform.GetChild(2).gameObject.SetActive(value: true);
		}
	}

	protected virtual void OnTriggerStay2D(Collider2D collision)
	{
		if (BulletHitFilter.TryResolveZombie(collision, out var zombie)
			&& zombie.theZombieRow == thePlantRow && zombie.theAttackTarget == gameObject && zombie.theStatus != 1)
		{
			thePlantSpeed = 0f;
		}
	}

	protected override void FixedUpdate()
	{
		base.FixedUpdate();
		thePlantSpeed = theConstSpeed;
	}
}
