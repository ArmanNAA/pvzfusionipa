using UnityEngine;

public class SuperSunNut : WallNut
{
	protected BigSunNut summonedNut;

	public override void TakeDamage(int damage)
	{
		bool reduceDamage = Lawnf.TravelAdvanced(AdvBuff.无关痛痒);
		CreateItem.Instance?.SetCoin(thePlantColumn, thePlantRow, 2, 0);
		base.TakeDamage(reduceDamage ? 10 : 50);
	}

	public override bool OnClicked(Mouse mouse)
    {
        SummonAndRecover();
        return true;
    }

    public virtual void SummonAndRecover()
	{
		int cost = Lawnf.TravelAdvanced(AdvBuff.妙手回春) ? 200 : 500;
		if (board == null || board.theSun < cost) return;

		board.UseSun(cost);
		Recover(thePlantMaxHealth);
		if (summonedNut != null && summonedNut.thePlantHealth > 0)
		{
			summonedNut.Larger();
			return;
		}

		GameObject spawned = CreatePlant.Instance?.SetPlant(thePlantColumn + 1, thePlantRow, 251, isFreeSet: true);
		if (spawned == null || !spawned.TryGetComponent(out summonedNut) || summonedNut.shadow == null) return;

		Vector3 position = summonedNut.shadow.transform.position + Vector3.up * 0.5f;
		ParticleManager.Instance?.SetParticle(ParticleType.RandomCloud, position, summonedNut.thePlantRow);
	}
}
