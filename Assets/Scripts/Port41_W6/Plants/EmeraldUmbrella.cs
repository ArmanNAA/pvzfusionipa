using System.Collections.Generic;
using UnityEngine;

public class EmeraldUmbrella : SuperUmbrella
{
    protected virtual void OnTriggerEnter2D(Collider2D hit)
    {
        if (board == null || !hit.TryGetComponent(out Bullet shot) || shot.isZombieBullet || shot.UmbrellaRedirected
            || shot.theBulletRow != thePlantRow || !(shot is Bullet_cabbage || shot.GetComponent<Port41LobbedBulletMover>() != null))
            return;
        Zombie target = NearestThrowTarget(1);
        if (target == null)
        {
            shot.ThrowToNull(duration: 0.5f);
            return;
        }
        var arc = shot.GetComponent<Port41LobbedBulletMover>();
        if (arc != null) arc.InitArc(shot.transform.position, target.Position, target.gameObject, 1.6f, 0.5f);
        else shot.ThrowTo(target, duration: 0.5f);
        ReinforceBullet(shot, target.theZombieRow);
        if (!blocking)
        {
            blocking = true;
            anim.SetTrigger("block2");
            GameAPP.PlaySound(Random.Range(0, 3));
        }
    }

    public void ReinforceBullet(Bullet shot, int row)
    {
        shot.Damage *= Lawnf.TravelAdvanced(15) ? 4 : 2;
        shot.UmbrellaRedirected = true;
        shot.theBulletRow = row;
        if (shot.theBulletType == 53)
            CreateItem.Instance?.SetCoin(0, 0, (int)ItemType.LittleSun, 0, shot.transform.position);
        if (board.theMoney < board.maxMoney)
            CreateItem.Instance?.SetCoin(0, 0, (int)ItemType.SilverCoin, 0, shot.transform.position);
    }

    protected override void FixedUpdate()
    {
        base.FixedUpdate();
        if (board == null || GameAPP.theGameStatus != 0 || !Lawnf.TravelAdvanced(14) || anim.speed <= 0f) return;
        foreach (var hit in Physics2D.OverlapCircleAll(shadow.transform.position, 2f, zombieLayer))
            if (BulletHitFilter.TryResolveZombie(hit, out var target) && Mathf.Abs(target.theZombieRow - thePlantRow) <= 1
                && SearchUniqueZombie(target) && target.theStatus != 20 && !TypeMgr.IsDriverZombie((ZombieType)target.theZombieType))
                ConvertZombie(target, 0.1f, 0.25f);
    }

    public override void ConvertZombie(Zombie target, float goldRatio, float silverRatio) =>
        base.ConvertZombie(target, goldRatio * 2f, silverRatio * 2f);

    public override void TakeDamage(int damage) => base.TakeDamage(damage / (1 + this.GetLevel()));
}
