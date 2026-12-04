using UnityEngine;

public class RedEmeraldUmbrella : EmeraldUmbrella
{
    protected override void OnTriggerEnter2D(Collider2D hit) { }

    public override void Block(Bullet incoming)
    {
        if (incoming == null) { base.Block(); return; }
        Vector3 origin = incoming.transform.position;
        var nearest = NearestThrowTarget(1);
        var melon = Port41BulletHelper.SpawnLobbedBullet(origin.x, origin.y, incoming.theBulletRow,
            nearest != null ? nearest.gameObject : null, 59, attackDamage * (UmbrellaPot != null ? 2 : 1));
        if (melon != null && melon.TryGetComponent(out Bullet shot)) shot.fromType = (MixData.PlantType)thePlantType;
        base.Block(incoming);
    }

    public override void TakeDamage(int damage) => base.TakeDamage((int)(damage * 0.1f));
}
