using UnityEngine;

public class SuperCherryZ : PeaShooterZ
{
	protected override float ShotInterval => 6f;
	protected override int ResolveShotType() => 3;
	protected override int ResolveShotDamage() => base.ResolveShotDamage() * 15;

	protected override void Awake()
	{
		base.Awake();
		theZombieAttackCountDown = 3f;
	}

	public override GameObject AnimShoot() => base.AnimShoot();
}
