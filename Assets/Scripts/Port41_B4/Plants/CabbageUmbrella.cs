using UnityEngine;

public class CabbageUmbrella : CornUmbrella
{
    private void OnTriggerEnter2D(Collider2D hit)
    {
        if (blocking || !hit.TryGetComponent(out Bullet bullet) || bullet.isZombieBullet || bullet.UmbrellaRedirected
            || bullet.theBulletRow != thePlantRow || !(bullet is Bullet_cabbage || bullet.GetComponent<Port41LobbedBulletMover>() != null))
            return;
        anim.SetTrigger("block2");
        AdjustBulletSpeed(bullet);
        GameAPP.PlaySound(Random.Range(0, 3));
    }

    private void AdjustBulletSpeed(Bullet bullet)
    {
        var target = NearestThrowTarget(1);
        if (target == null) { bullet.ThrowToNull(duration: 0.5f); return; }
        bullet.UmbrellaRedirected = true;
        bullet.Damage = (int)(bullet.Damage * 1.75f);
        bullet.theBulletRow = target.theZombieRow;
        var arc = bullet.GetComponent<Port41LobbedBulletMover>();
        if (arc != null) arc.InitArc(bullet.transform.position, target.Position, target.gameObject, 1.5f, 0.5f);
        else bullet.ThrowTo(target, duration: 0.5f);
        if (bullet.theBulletType == 53)
            CreateItem.Instance?.SetCoin(0, 0, (int)ItemType.LittleSun, 0, bullet.transform.position);
    }

    protected override void BlockEffect(Zombie target) => target.KnockBack(UmbrellaPot != null ? 3f : 2f);
}
