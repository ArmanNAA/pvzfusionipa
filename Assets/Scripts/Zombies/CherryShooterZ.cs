using UnityEngine;

public class CherryShooterZ : PeaShooterZ
{
	protected override int ResolveShotType() => 1;
	protected override int ResolveShotDamage() => base.ResolveShotDamage() * 2;

	public override GameObject AnimShoot() => base.AnimShoot();
}
