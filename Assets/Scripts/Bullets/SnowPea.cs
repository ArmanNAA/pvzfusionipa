using UnityEngine;

public class SnowPea : Pea
{
	protected override void HitZombie(GameObject zombie)
	{
		Zombie component = zombie.GetComponent<Zombie>();
		component.AddfreezeLevel(10);
		if (AdvantureData.GetResult(17, 2) && Random.Range(0, 12) == 0)
		{
			component.SetFreeze(4f);
		}
		int dmg = component.freezeSpeed == 0f ? theBulletDamage * 4 : theBulletDamage;
		DamageType dmgType = theMovingWay == 7 ? DamageType.IceShieldless : DamageType.Ice;
		component.TakeSourcedDamage(dmgType, dmg, fromType);
		GameObject gameObject = GameAPP.particlePrefab[24];
		GameObject obj = Object.Instantiate(gameObject, base.transform.position, Quaternion.identity);
		obj.transform.SetParent(GameAPP.board.transform);
		obj.name = gameObject.name;
		PlaySound(component);
		Die();
	}
}
