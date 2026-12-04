using UnityEngine;

public class SeaStarfruit : StarFruit
{
    private int growLevel;

    protected override int GetBulletType()
    {
        return 41;
    }

    protected override void Start()
    {
        base.Start();
        attributeCountdown = 60f;
    }

    public override void AttributeEvent()
    {
        Grow();
    }

    public void Grow()
    {
        if (growLevel != 0) return;

        growLevel++;
        if (anim != null) anim.SetTrigger("grow");
        GameAPP.PlaySound((int)SoundType.PlantGrow, 0.5f, 1f);
    }

    protected override GameObject SetBullet(Vector3 origin, Vector2 dir, int bType, int dmg)
    {
        var shot = base.SetBullet(origin, dir, bType, attackDamage);
        if (shot != null && shot.TryGetComponent<Bullet>(out var bullet))
        {
            bullet.parentPlant = gameObject;
            bullet.fromType = (MixData.PlantType)thePlantType;
        }
        return shot;
    }
}
