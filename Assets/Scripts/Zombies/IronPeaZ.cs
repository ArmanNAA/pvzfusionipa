using UnityEngine;

public class IronPeaZ : PeaShooterZ
{
	protected override int ResolveShotType() => 11;
	protected override int ResolveShotDamage() => base.ResolveShotDamage() * 4;

	public override GameObject AnimShoot() => base.AnimShoot();

	protected override void OnShooterHeadLost() => LoseHeadEvent();

	protected virtual void LoseHeadEvent()
	{
		if (board == null || shadow == null) return;
		GameObject prefab = Resources.Load<GameObject>("items/Bucket");
		if (prefab == null) return;

		Vector3 position = shadow.transform.position + Vector3.up;
		position.z = -2f;
		Instantiate(prefab, position, Quaternion.identity, board.transform);
	}
}
