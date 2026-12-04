using UnityEngine;
using PlantType = MixData.PlantType;

public class SquashPot : Pot
{
	private readonly LittleSquashSummoner summoner = new LittleSquashSummoner();
	private float summonCountdown = 4.5f;

	protected override void OnUpdate(float dt)
	{
		base.OnUpdate(dt);
		if (!this.IsPlantActive() || board == null)
		{
			return;
		}

		float workRate = hoverGardenPlant != null ? hoverGardenPlant.WorkRate : 1f;
		float bonusSpeed = summoner.GetAttributeSpeedBonus(this) + Mathf.Max(0.1f, thePlantSpeed);
		summonCountdown -= dt * workRate * bonusSpeed;

		if (summonCountdown <= 0f)
		{
			summonCountdown = 9f;
			Plant pumpkin = this.GetProtectingPumpkin();
			if (pumpkin == null || pumpkin.thePlantType != (int)PlantType.SquashPumpkin)
			{
				summoner.Summon(this);
			}
		}
	}
}
