using UnityEngine;

public class Bullet_silverButter : Bullet_butter
{
    public override void HitLand()
    {
        DropCoin();
        Die();
    }

    protected override void HitZombie(GameObject zombie)
    {
        DropCoin();
        if (zombie != null && zombie.TryGetComponent<Zombie>(out var target))
        {
            target.TakeSourcedDamage(DamageType.Shieldless, Damage, fromType);
            target.Buttered(4f, true);
        }
        Die();
    }

    private void DropCoin()
    {
        bool isSilver = theBulletType == 78;
        Vector3 position = transform.position;
        GameAPP.PlaySound(100, 0.5f, 1f);
        CreateParticle.SetParticle(isSilver ? 67 : 44, position, theBulletRow);

        var factory = CreateItem.Instance;
        if (factory != null)
        {
            ItemType item = isSilver ? ItemType.SmallSilverCoin : ItemType.SmallGoldCoin;
            factory.SetCoin(0, 0, (int)item, 0, position, freeSet: true);
        }
    }
}
