using UnityEngine;

public class ScaredyDoom : ScaredyShroom
{
	private bool dying;

	protected override GameObject FireShot() => Shoot1()?.gameObject;

	private bool EveBalanced => board != null && board.isEveStarted && Lawnf.EveBalaced();

	protected override void ScaredEvent()
	{
		if (board == null || dying) return;
		if (thePlantAttackInterval == 0.2f && !EveBalanced)
		{
			// A crater can remove this plant through the grid while the explosion is in progress.
			dying = true;
			board.boardAction.SetDoom(thePlantColumn, thePlantRow, setPit: true, fromType: thePlantType);
			base.Die();
		}
		if (!board.boardTag.isShooting)
			thePlantAttackInterval = 1.5f;
	}

	public override void Die(int reason = 0)
	{
		if (dying) return;
		dying = true;
		base.Die(reason);
	}

	public override void DieEvent(DieReason reason = DieReason.Default)
	{
		if (EveBalanced)
			board.boardAction.SetDoom(thePlantColumn, thePlantRow, setPit: false, fromType: thePlantType);
	}

	protected override Bullet Shoot1()
	{
		if (board == null || CreateBullet.Instance == null) return null;

		thePlantAttackInterval = thePlantAttackInterval > 0.2f
			? thePlantAttackInterval - 0.1f
			: 0.2f;
		if (!board.boardTag.isShooting)
		{
			AdjustDamage();
			foreach (Plant neighbor in Lawnf.Get1x1Plants(thePlantColumn + 1, thePlantRow))
			{
				if (neighbor != null && neighbor.thePlantType == (int)MixData.PlantType.DoomPeashooter)
				{
					this.SetResolvedAttackDamage(neighbor.attackDamage + neighbor.GetAttributeCount());
					break;
				}
			}
		}

		Vector3 origin = (transform.Find("Shoot") ?? transform).position;
		GameObject shot = CreateBullet.Instance.SetBullet(origin.x + 0.1f, origin.y, thePlantRow, 22, 0);
		if (shot == null || !shot.TryGetComponent<Bullet>(out var bullet)) return null;
		bullet.fromType = (MixData.PlantType)thePlantType;
		bullet.Damage = attackDamage;
		GameAPP.PlaySound(57);
		return bullet;
	}
}
