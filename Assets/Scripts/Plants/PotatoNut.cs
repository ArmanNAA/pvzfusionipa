using UnityEngine;

public class PotatoNut : WallNut
{
	private bool isExplode1;

	private bool isExplode2;

	private float flashInterval = 3f;

	private float flashTime;

	private bool deathExplosionStarted;

	protected override void Update()
	{
		base.Update();
		SetFlash();
		flashTime += Time.deltaTime;
		if (flashTime > flashInterval)
		{
			flashTime = 0f;
			anim.Play("flash");
		}
	}

	protected override void ReplaceSprite()
	{
		if (thePlantHealth < thePlantMaxHealth * 2 / 3 && thePlantHealth > thePlantMaxHealth / 3)
		{
			base.transform.GetChild(0).gameObject.SetActive(value: false);
			base.transform.GetChild(1).gameObject.SetActive(value: true);
			base.transform.GetChild(3).gameObject.SetActive(value: false);
			if (!isExplode1)
			{
				Explode(500, isShake: false);
				isExplode1 = true;
			}
		}
		else if (thePlantHealth < thePlantMaxHealth / 3)
		{
			base.transform.GetChild(1).gameObject.SetActive(value: false);
			base.transform.GetChild(2).gameObject.SetActive(value: true);
			base.transform.GetChild(3).gameObject.SetActive(value: false);
			if (!isExplode2)
			{
				Explode(500, isShake: false);
				isExplode2 = true;
			}
		}
		else
		{
			base.transform.GetChild(0).gameObject.SetActive(value: true);
			base.transform.GetChild(1).gameObject.SetActive(value: false);
			base.transform.GetChild(2).gameObject.SetActive(value: false);
		}
	}

	public override void Die(int reason = 0)
	{
		if (deathExplosionStarted) return;
		deathExplosionStarted = true;
		Explode(1800, isShake: true);
		base.Die(reason);
	}

	private void Explode(int dmg, bool isShake)
	{
		Vector3 origin = shadow != null ? shadow.transform.position : transform.position;
		AoeDamage.SmallBombPotato(origin, 1f, zombieLayer, thePlantRow, dmg, thePlantType);
		ParticleManager.Instance?.SetParticle(ParticleType.PotaoExplode, origin, 11);
		GameAPP.PlaySound(47);
		if (isShake) ScreenShake.TriggerShake(0.15f);
	}

	private void SetFlash()
	{
		if (thePlantHealth > 3000)
		{
			flashInterval = 5f;
		}
		if (thePlantHealth > 2667 && thePlantHealth < 3000)
		{
			flashInterval = 1f;
		}
		if (thePlantHealth > 2000 && thePlantHealth > 2667)
		{
			flashInterval = 5f;
		}
		if (thePlantHealth > 1333 && thePlantHealth < 2000)
		{
			flashInterval = 1f;
		}
		if (thePlantHealth > 500 && thePlantHealth < 1333)
		{
			flashInterval = 5f;
		}
		if (thePlantHealth < 500)
		{
			flashInterval = 1f;
		}
	}
}
