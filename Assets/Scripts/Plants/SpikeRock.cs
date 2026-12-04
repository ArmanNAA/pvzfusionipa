using Cysharp.Threading.Tasks;
using UnityEngine;

public class SpikeRock : Caltrop
{
    private Zombie zombie;

	protected override void FixedUpdate()
	{
		base.FixedUpdate();
		SpriteUpdate();
	}

	private void SpriteUpdate()
	{
		if (thePlantHealth > thePlantMaxHealth / 3 && thePlantHealth <= thePlantMaxHealth * 2 / 3)
		{
			base.transform.GetChild(0).GetChild(0).gameObject.SetActive(value: false);
			base.transform.GetChild(0).GetChild(1).gameObject.SetActive(value: true);
		}
		else if (thePlantHealth <= thePlantMaxHealth / 3)
		{
			base.transform.GetChild(0).GetChild(0).gameObject.SetActive(value: false);
			base.transform.GetChild(0).GetChild(1).gameObject.SetActive(value: false);
		}
		else
		{
			base.transform.GetChild(0).GetChild(0).gameObject.SetActive(value: true);
			base.transform.GetChild(0).GetChild(1).gameObject.SetActive(value: true);
		}
	}

	protected override void OnVehiclesPunctured(int count)
	{
		foreach (var p in Lawnf.Get1x1Plants(thePlantColumn, thePlantRow))
		{
			if (p != null && p != this && TypeMgr.IsPumpkin(p.thePlantType) && TypeMgr.IsCaltrop(p.thePlantType))
			{
				p.FlashOnce();
				p.TakeDamage(50 * count);
				return;
			}
		}
		for (int i = 0; i < count; i++)
			TakeDamage(50);
		if (thePlantHealth <= 0)
			Die();
	}

    protected virtual void OnAttack(Zombie zombie)
    {
        HitSpikeTarget(zombie, this.ScaleMaLiangDamage(20), 25);
    }

    protected void HitSpikeTarget(Zombie target, int damage, int bleedDamage)
    {
        zombie = target;
        if (target == null) return;

        var source = (MixData.PlantType)thePlantType;
        target.TakeSourcedDamage(DamageType.Shieldless, damage, source);
        if (Lawnf.TravelAdvanced(AdvBuff.百炼成钢))
            Blood(target, bleedDamage, source).Forget();
    }

    private async UniTask Blood(Zombie target, int damage, MixData.PlantType source)
    {
        for (int i = 0; i < 4; i++)
        {
            await UniTask.Delay(System.TimeSpan.FromSeconds(0.5f), cancellationToken: this.GetCancellationTokenOnDestroy());
            if (target == null || target.theStatus == (int)ZombieStatus.Dying) break;
            target.TakeSourcedDamage(DamageType.Shieldless, damage, source);
        }
    }

    public override void Crashed()
    {
        if (TravelRoguePlant.HasCrushProtection(this))
            return;
        base.Crashed();
        if (thePlantHealth > 0 && (currentCrashAttacker == null || (currentCrashAttacker.theZombieType != 44 && currentCrashAttacker.theZombieType != 46)))
            isCrashed = false;
    }

    public override void TakeDamage(int damage) =>
        base.TakeDamage(GetType() == typeof(SpikeRock) ? Mathf.Min(damage, 50) : damage);
}
