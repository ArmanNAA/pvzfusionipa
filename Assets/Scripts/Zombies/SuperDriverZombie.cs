using UnityEngine;

public class SuperDriverZombie : DriverZombie
{
	protected override void BodyTakeDamage(int theDamage)
	{
		theHealth -= theDamage;
		if (theHealth >= (float)theMaxHealth / 3f && theHealth < (float)theMaxHealth * 2f / 3f)
		{
			base.transform.GetChild(0).GetComponent<SpriteRenderer>().sprite = GameAPP.spritePrefab[33];
			base.transform.GetChild(1).GetComponent<SpriteRenderer>().sprite = GameAPP.spritePrefab[34];
		}
		if (theHealth < (float)theMaxHealth / 3f)
		{
			anim.SetTrigger("shake");
			base.transform.GetChild(0).GetComponent<SpriteRenderer>().sprite = GameAPP.spritePrefab[35];
			base.transform.GetChild(1).GetComponent<SpriteRenderer>().sprite = GameAPP.spritePrefab[36];
			base.transform.GetChild(1).GetChild(1).GetComponent<SpriteRenderer>()
				.sprite = GameAPP.spritePrefab[37];
			base.transform.GetChild(1).GetChild(2).GetComponent<SpriteRenderer>()
				.sprite = GameAPP.spritePrefab[37];
			base.transform.GetChild(1).GetChild(0).gameObject.SetActive(value: true);
			GameObject obj = base.transform.GetChild(1).GetChild(0).gameObject;
			obj.SetActive(value: true);
			foreach (Transform item in obj.transform)
			{
				item.GetComponent<ParticleSystem>().GetComponent<Renderer>().sortingLayerName = $"zombie{theZombieRow}";
				item.GetComponent<ParticleSystem>().GetComponent<Renderer>().sortingOrder = baseLayer + 29;
			}
		}
		if (theHealth <= 0f)
		{
			DieAndExplode();
		}
	}

	protected override void DriverPositionUpdate() => PositionUpdate(Time.deltaTime);

	public override void KillByCaltrop()
	{
		if (theStatus == 1) return;

		if (theHealth > 0.5f * (float)theMaxHealth)
		{
			TakeDamage(0, (int)((float)theMaxHealth * 0.5f));
			return;
		}
		anim.SetTrigger("shake");
		anim.SetTrigger("GoDie");
		base.transform.GetChild(0).GetComponent<SpriteRenderer>().sprite = GameAPP.spritePrefab[35];
		base.transform.GetChild(1).GetComponent<SpriteRenderer>().sprite = GameAPP.spritePrefab[36];
		base.transform.GetChild(1).GetChild(1).GetComponent<SpriteRenderer>()
			.sprite = GameAPP.spritePrefab[37];
		base.transform.GetChild(1).GetChild(2).GetComponent<SpriteRenderer>()
			.sprite = GameAPP.spritePrefab[37];
		base.transform.GetChild(1).GetChild(0).gameObject.SetActive(value: true);
		GameObject obj = base.transform.GetChild(1).GetChild(0).gameObject;
		obj.SetActive(value: true);
		foreach (Transform item in obj.transform)
		{
			item.GetComponent<ParticleSystem>().GetComponent<Renderer>().sortingLayerName = $"zombie{theZombieRow}";
			item.GetComponent<ParticleSystem>().GetComponent<Renderer>().sortingOrder = baseLayer + 29;
		}
		if (TryGetComponent<Collider2D>(out var collider)) collider.enabled = false;
		if (TryGetComponent<Rigidbody2D>(out var body)) body.velocity = Vector2.zero;
		theStatus = 1;
		Invoke(nameof(DieAndExplode), 2f);
	}

	protected override void DieEvent()
	{
		GameAPP.PlaySound(43);
		Vector2 vector = shadow.transform.position;
		Object.Instantiate(position: new Vector2(vector.x, vector.y + 0.6f), original: GameAPP.particlePrefab[36], rotation: Quaternion.identity, parent: board.transform);
	}

	protected override void PositionUpdate(float dt)
	{
		if (beforeDying)
		{
			if (TryGetComponent<Rigidbody2D>(out var body)) body.velocity = Vector2.zero;
			return;
		}
		float speed = currentSpeed;
		if (transform.childCount > 4 && board != null && board.iceRoadX != null &&
			theZombieRow >= 0 && theZombieRow < board.iceRoadX.Length &&
			board.iceRoadX[theZombieRow] > transform.GetChild(4).position.x)
		{
			speed = 0.2f;
		}

		SetGroundedDriverVelocity(isMindControlled ? speed : -speed);
	}
}
