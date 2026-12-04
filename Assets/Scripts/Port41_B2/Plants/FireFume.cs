using UnityEngine;

public class FireFume : FumeShroom
{

    private static readonly int ShootState = Animator.StringToHash("shoot");
    private bool fumeActive;

    protected override void FixedUpdate()
    {
        base.FixedUpdate();
        if (!fumeActive) return;
        if (!IsInShootState())
        {
            fumeActive = false;
            return;
        }
        if (GameAPP.theGameStatus == 0 && this.IsPlantActive()) AttackZombie();
    }

    protected override void AttackZombie()
    {
        if (board == null || board.zombieArray == null) return;
        float startX = shadow != null ? shadow.transform.position.x : transform.position.x;
        int damage = attackDamage;
        for (int i = board.zombieArray.Count - 1; i >= 0; i--)
        {
            GameObject entry = board.zombieArray[i];
            if (entry == null || !entry.TryGetComponent<Zombie>(out var target)
                || target.theZombieRow != thePlantRow || !SearchUniqueZombie(target))
                continue;
            float x = target.shadow != null ? target.shadow.transform.position.x : target.transform.position.x;
            if (x < startX || x > startX + 7f) continue;
            target.TakeSourcedDamage(DamageType.MaxDamage, damage, (MixData.PlantType)thePlantType);
            target.SetJalaed();
        }
    }

    protected override GameObject FireShot() => Shoot1()?.gameObject;

    protected override Bullet Shoot1()
    {
        if (board == null || GameAPP.theGameStatus != 0) return null;
        Vector3 position = Port41BulletHelper.GetShootOrigin(transform, shoot, new Vector3(0.4f, 0.4f, 0f));
        GameObject effect = CreateParticle.SetParticle(ParticleType.DirtSplat2, position, board.VisualRow(thePlantRow));
        if (effect != null) effect.transform.rotation = Quaternion.Euler(0f, 90f, 0f);
        GameAPP.PlaySound(Random.Range(59, 61));
        fumeActive = IsInShootState();
        if (!fumeActive) AttackZombie();
        return null;
    }

    private bool IsInShootState()
    {
        return anim != null && (anim.GetCurrentAnimatorStateInfo(0).shortNameHash == ShootState
            || (anim.IsInTransition(0) && anim.GetNextAnimatorStateInfo(0).shortNameHash == ShootState));
    }
}
