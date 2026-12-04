using UnityEngine;

public class PotatoChomper : Chomper
{
	private bool deathExplosionStarted;

	public override void Die(int reason = 0)
	{
		if (deathExplosionStarted) return;
		deathExplosionStarted = true;
		base.Die(reason);
	}

	protected override void Swallow()
	{
		base.Swallow();
		Invoke(nameof(CreateMine), 0.5f);
	}

	private void CreateMine()
	{
		GameObject mine = CreatePlant.Instance?.SetPlant(thePlantColumn + 1, thePlantRow, 4);
		if (mine != null && mine.TryGetComponent<PotatoMine>(out var component))
			component.attributeCountdown = 0f;
	}

	protected override float ChompRange
	{
		get => base.ChompRange * 0.5f;
		set => base.ChompRange = value;
	}

	public override void DieEvent(DieReason reason = DieReason.Default)
	{
		Explode();
		Vector3 origin = shadow != null ? shadow.transform.position : transform.position;
		ParticleManager.Instance?.SetParticle(ParticleType.PotaoExplode, origin, 11);
		GameAPP.PlaySound(47);
		ScreenShake.TriggerShake(0.15f);
	}

	private void Explode()
	{
		Vector3 origin = shadow != null ? shadow.transform.position : transform.position;
		AoeDamage.SmallBombPotato(origin, 1f, zombieLayer, thePlantRow, 1800, thePlantType);
	}
}
