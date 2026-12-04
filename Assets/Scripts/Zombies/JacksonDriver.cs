using UnityEngine;

public class JacksonDriver : SuperDriverZombie
{
	private bool setDancer;
	private bool deathStarted;

	public override void Die(int reason = 0)
	{
		if (!deathStarted)
		{
			deathStarted = true;
			if (reason != 1 && !isMindControlled && board != null && !board.isEveStarted && CreateZombie.Instance != null)
			{
				float x = shadow != null ? shadow.transform.position.x : transform.position.x;
				CreateZombie.Instance.SetZombie(0, theZombieRow, 16, x - 1f);
				CreateZombie.Instance.SetZombie(0, theZombieRow, 18, x + 1f);
				CreateZombie.Instance.SetZombie(0, theZombieRow, 10, x);
			}
		}
		base.Die(reason);
	}

	public override void TakeDamage(int theDamageType, int theDamage)
	{
		if (theDamage > 0)
		{
			theDamage /= 4;
		}
		base.TakeDamage(theDamageType, theDamage);
	}

	protected override void DriverPositionUpdate() => PositionUpdate(Time.deltaTime);

	protected override void BodyTakeDamage(int theDamage)
	{
		theHealth -= theDamage;
		if (theHealth >= (float)theMaxHealth / 3f && theHealth < (float)theMaxHealth * 2f / 3f)
		{
			base.transform.GetChild(0).GetComponent<SpriteRenderer>().sprite = Resources.Load<Sprite>("zombies/intravel/jacksondriver/damage1");
			base.transform.GetChild(1).GetComponent<SpriteRenderer>().sprite = Resources.Load<Sprite>("zombies/intravel/jacksondriver/Zombie_zamboni_2_damage1");
		}
		if (theHealth < (float)theMaxHealth / 3f)
		{
			if (board.isEveStarted && !setDancer && !isMindControlled)
			{
				setDancer = true;
				CreateZombie.Instance.SetZombie(0, theZombieRow, 7, shadow.transform.position.x - 3f);
				Object.Instantiate(GameAPP.particlePrefab[11], new Vector3(shadow.transform.position.x - 5f, shadow.transform.position.y + 1f, 0f), Quaternion.identity).transform.SetParent(GameAPP.board.transform);
			}
			anim.SetTrigger("shake");
			base.transform.GetChild(0).GetComponent<SpriteRenderer>().sprite = Resources.Load<Sprite>("zombies/intravel/jacksondriver/damage2");
			base.transform.GetChild(1).GetComponent<SpriteRenderer>().sprite = Resources.Load<Sprite>("zombies/intravel/jacksondriver/Zombie_zamboni_2_damage2");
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

	public override void KillByCaltrop()
	{
		if (theHealth > 0.5f * (float)theMaxHealth)
		{
			TakeDamage(0, (int)((float)theMaxHealth * 0.5f));
			return;
		}
		anim.SetTrigger("shake");
		anim.SetTrigger("GoDie");
		base.transform.GetChild(0).GetComponent<SpriteRenderer>().sprite = Resources.Load<Sprite>("zombies/intravel/jacksondriver/damage2");
		base.transform.GetChild(1).GetComponent<SpriteRenderer>().sprite = Resources.Load<Sprite>("zombies/intravel/jacksondriver/Zombie_zamboni_2_damage2");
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
		GetComponent<BoxCollider2D>().enabled = false;
		theStatus = 1;
		Invoke("DieAndExplode", 2f);
	}

    protected virtual void DieEvent(int reason = 0)
    {
        base.DieEvent();
        if (board == null || CreateZombie.Instance == null || isMindControlled || Lawnf.EveBalaced()) return;
        Vector3 pos = shadow != null ? shadow.transform.position : transform.position;
        CreateZombie.Instance.SetZombie(0, theZombieRow, 16, pos.x - 1f);
        CreateZombie.Instance.SetZombie(0, theZombieRow, 18, pos.x + 1f);
        CreateZombie.Instance.SetZombie(0, theZombieRow, 10, pos.x);
    }

    protected override void PositionUpdate(float dt)
    {
        if (beforeDying || theMaxHealth <= 0)
        {
            if (TryGetComponent<Rigidbody2D>(out var body)) body.velocity = Vector2.zero;
            return;
        }
        float wheelX = transform.childCount > 4 ? transform.GetChild(4).position.x : transform.position.x;
        float dir = isMindControlled ? 1f : -1f;
        float speed = currentSpeed;
        float iceSpeed = Lawnf.EveBalaced() ? 0.1f : 0.5f;
        if (Lawnf.TravelDebuff(TravelDebuff.黑车加速)) iceSpeed *= 5f;
        if ((board != null && board.iceRoadX != null && theZombieRow >= 0 && theZombieRow < board.iceRoadX.Length && board.iceRoadX[theZombieRow] > wheelX) ||
            Lawnf.TravelDebuff(TravelDebuff.黑车加速))
        {
            speed = iceSpeed;
        }
        SetGroundedDriverVelocity(dir * speed);
    }
}
