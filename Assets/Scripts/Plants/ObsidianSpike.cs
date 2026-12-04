using Cysharp.Threading.Tasks;
using UnityEngine;

public abstract class FusionSpikeRock : SpikeRock
{
    protected override void AnimAttack()
    {
        if (this.GetMaLiangDamageMultiplier() >= 1f) KillCar();
        Collider2D[] hits = Physics2D.OverlapBoxAll(shadow.transform.position, Vector2.one, 0f);
        bool hitTarget = false;
        foreach (Collider2D hit in hits)
        {
            if (hit.TryGetComponent<Zombie>(out var zombie)
                && zombie.theZombieRow == thePlantRow && SearchUniqueZombie(zombie))
            {
                hitTarget = true;
                OnAttack(zombie);
            }
        }
        if (hitTarget) GameAPP.PlaySound(Random.Range(0, 3));
    }

    protected override void OnAttack(Zombie zombie)
    {
        if (zombie == null) return;
        int damage = attackDamage;
        var source = (MixData.PlantType)thePlantType;
        zombie.TakeSourcedDamage(DamageType.Shieldless, damage, source);
        if (Lawnf.TravelAdvanced(AdvBuff.Shooting_玄钢刺质变))
            Bleed(zombie, damage, source).Forget();
    }

    private async UniTask Bleed(Zombie zombie, int damage, MixData.PlantType source)
    {
        var token = zombie.GetCancellationTokenOnDestroy();
        for (int hit = 0; hit < 4; hit++)
        {
            await UniTask.Delay(500, cancellationToken: token);
            if (zombie == null || zombie.theStatus == (int)ZombieStatus.Dying) return;
            zombie.TakeSourcedDamage(DamageType.Shieldless, damage, source);
        }
    }
}

public class ObsidianSpike : FusionSpikeRock
{
    protected override void Awake()
    {
        base.Awake();
        attributeCountdown = 15f;
    }

    protected override void Update()
    {
        base.Update();
        if (GameAPP.theGameStatus == 0 && thePlantHealth > 0 && attributeCountdown <= 0f)
        {
            attributeCountdown = 15f;
            Recover(500);
        }
    }

    public override void TakeDamage(int damage)
    {
        if (damage > 0 && Lawnf.TravelAdvanced(AdvBuff.百炼成钢))
            damage = Mathf.Max(1, (int)(damage * 0.05f));
        base.TakeDamage(damage);
    }

    protected override void OnAttack(Zombie zombie)
    {
        if (zombie == null) return;
        if (Lawnf.TravelAdvanced(AdvBuff.尸愁之路))
        {
            int damage = (int)System.Math.Min(int.MaxValue, 5L * attackDamage);
            zombie.TakeSourcedDamage(DamageType.Shieldless, damage, (MixData.PlantType)thePlantType);
            return;
        }
        base.OnAttack(zombie);
    }
}
