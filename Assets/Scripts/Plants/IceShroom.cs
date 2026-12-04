using UnityEngine;

public class IceShroom : Plant
{
	private float ExplodeCountDown = 1.5f;
    private bool activated;

	protected override void Update()
	{
		base.Update();
		if (activated || board == null || thePlantHealth <= 0) return;

		ExplodeCountDown -= Time.deltaTime;
		if (ExplodeCountDown >= 0f) return;

        activated = true;
        Explode();
    }

    protected virtual void Explode()
    {
		board.CreateFreeze(shadow != null ? shadow.transform.position : transform.position,
			this.GetMaLiangDamageMultiplier());
		foreach (Plant plant in Lawnf.GetAllPlants(board))
		{
			if (plant == null || plant.thePlantHealth <= 0) continue;
			switch (plant)
			{
				case WaterSwordshroom sword:
					sword.InfluenceByIceShroom();
					break;
				case WaterShieldshroom shield:
					shield.InfluenceByIceShroom();
					break;
				case LotusAloes aloes:
					aloes.InfluenceByIceShroom();
					break;
				case WaterLichen lichen:
					lichen.InfluenceByIceShroom();
					break;
				case TumbleWater tumble:
					tumble.InfluenceByIceShroom();
					break;
			}
		}
		Die();
	}
}
