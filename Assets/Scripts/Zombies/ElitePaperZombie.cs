using UnityEngine;

public class ElitePaperZombie : PaperZombie
{
	protected override void BodyTakeDamage(int theDamage)
	{
		if (theStatus == (int)ZombieStatus.Paper_angry || beforeDying)
			base.BodyTakeDamage(theDamage);
	}

	public override void ApplyDamage(DamageType type, int theDamage, MixData.PlantType reportType = (MixData.PlantType)(-1))
	{
		base.ApplyDamage(theStatus == (int)ZombieStatus.Paper_lookPaper ? DamageType.Normal : type, theDamage, reportType);
	}

	public override void Buttered(float time = 4f, bool sprite = true)
	{
		if (theStatus != (int)ZombieStatus.Paper_losePaper)
			base.Buttered(time, true);
	}

	public override void SetFreeze(float time)
	{
		if (theStatus != (int)ZombieStatus.Paper_losePaper)
			base.SetFreeze(time);
	}

	public override void Charred()
	{
		if (theStatus != 6)
		{
			TakeDamage(10, 1800);
		}
		else
		{
			base.Charred();
		}
	}

	protected override void SecondArmorBroken()
	{
		if (theSecondArmorHealth < theSecondArmorMaxHealth * 2 / 3 && theSecondArmorBroken < 1)
		{
			theSecondArmorBroken = 1;
			theSecondArmor.GetComponent<SpriteRenderer>().sprite = GameAPP.spritePrefab[42];
		}
		if (theSecondArmorHealth < theSecondArmorMaxHealth / 3 && theSecondArmorBroken < 2)
		{
			theSecondArmorBroken = 2;
			theSecondArmor.GetComponent<SpriteRenderer>().sprite = GameAPP.spritePrefab[43];
		}
	}

    protected override void ChangeArmSpirte(GameObject arm)
    {
        if (arm == null || !arm.TryGetComponent<SpriteRenderer>(out var sr)) return;
        if (GameAPP.spritePrefab != null && GameAPP.spritePrefab[38] != null)
            sr.sprite = GameAPP.spritePrefab[38];
    }
}
