using UnityEngine;

public class CherryBomb : Plant
{
	private bool detonated;

	protected override void Start()
	{
		base.Start();
		anim.Play("Bomb");
	}

	public void Bomb()
	{
		if (detonated || board == null) return;
		detonated = true;
		Detonate(this, CherryBombType.Normal);
		Die();
	}

	public override void Crashed()
	{
		if (!uncrashable) Bomb();
	}

	public void PlaySoundStart()
	{
		GameAPP.PlaySound(39);
	}

	internal static void Detonate(Plant plant, CherryBombType type)
	{
		GameObject prefab = GameAPP.particlePrefab[type == CherryBombType.Sun ? 3 : 2];
		Vector3 axis = plant.shadow != null ? plant.shadow.transform.position : plant.transform.position;
		Vector3 position = new Vector3(axis.x, axis.y + 0.5f, 0f);
		GameObject effect = Instantiate(prefab, position, Quaternion.identity, plant.board.transform);
		effect.name = prefab.name;

		var blast = effect.GetComponent<BombCherry>();
		blast.bombRow = plant.thePlantRow;
		blast.bombType = (int)type;
		int damage = plant.attackDamage > 0 ? plant.attackDamage : plant.CalculateAttackDamage(1800);
		blast.maLiangDamageMultiplier = damage / 1800f;
		ScreenShake.TriggerShake(0.15f);
		GameAPP.PlaySound(40);
		blast.Detonate();
	}
}
