using UnityEngine;

public class DoomShroom : Plant
{
	private bool detonated;

	public override void OnCreate(int theColumn, int theRow) => DestroyDoomCaltrops(theColumn, theRow);

	public override void OnMove(int originalColumn, int originalRow, int newColumn, int newRow)
		=> DestroyDoomCaltrops(newColumn, newRow);

	private void DestroyDoomCaltrops(int column, int row)
	{
		if (board == null) return;
		foreach (Plant plant in Lawnf.Get1x1Plants(column, row))
			if (plant != null && plant.board == board && plant.thePlantType == (int)MixData.PlantType.DoomCaltrop)
				plant.Die();
	}

	protected override void Start()
	{
		base.Start();
		anim.Play("explode");
		GameAPP.PlaySound(39);
	}

	public virtual void AnimExplode()
	{
		Detonate(iceDoom: false);
	}

	protected void Detonate(bool iceDoom)
	{
		if (detonated || board == null) return;
		detonated = true;

		Board owner = board;
		int damage = attackDamage > 0 ? attackDamage : this.CalculateAttackDamage(1800);
		Die();
		owner.boardAction.SetDoom(thePlantColumn, thePlantRow, setPit: true,
			iceDoom: iceDoom, damage: damage, effect: iceDoom ? 1 : 0, fromType: thePlantType);
	}

	public override void Crashed()
	{
		if (thePlantType == (int)MixData.PlantType.DoomShroom || thePlantType == (int)MixData.PlantType.IceDoom)
		{
			if (!uncrashable) AnimExplode();
			return;
		}
		base.Crashed();
	}
}
