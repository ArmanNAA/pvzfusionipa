using UnityEngine;

public class BigGatling : Shooter
{
    protected float attackSpeed = 1f;
    public float multiplier = 1f;
    private int shootCount;

    protected override void PlantShootUpdate()
    {
        if (this.GetPlantStatus() == PlantStatus.BigGatling_raised)
        {
            anim.SetBool("shooting", true);
            return;
        }
        thePlantAttackCountDown -= Time.deltaTime;
        if (thePlantAttackCountDown < 0f)
        {
            thePlantAttackCountDown = thePlantAttackInterval * Random.Range(.95f, 1.05f);
            if (!Shootable())
            {
                anim.SetBool("shooting", false);
                shootCount = 0;
            }
        }
        if (board.boardTag.isSingle) shootCount = 500;
    }

    public virtual void ModifyAttackSpeed() =>
        attackSpeed = shootCount > 300 ? 1.6875f : shootCount > 100 ? 1.125f : .75f;

    public void Raised() => this.SetPlantStatus(PlantStatus.BigGatling_raised);

    protected override Bullet Shoot1()
    {
        if (this.GetPlantStatus() != PlantStatus.BigGatling_raised) return null;
        ModifyAttackSpeed();
        anim.SetFloat("attackSpeed", attackSpeed * multiplier);
        float speed = shootCount > 300 ? 12f : shootCount > 100 ? 9f : 6f;
        Vector3 muzzle = transform.Find("Shoot").position;
        Bullet first = null;
        for (int offset = -1; offset <= 1; offset++)
        {
            var go = CreateBullet.Instance.SetBullet(muzzle.x, muzzle.y - .1f + .3f * offset, thePlantRow, 0, 0);
            if (go == null || !go.TryGetComponent<Bullet>(out var shot)) continue;
            shot.Damage = attackDamage;
            shot.StraightSpeed = speed;
            shot.fromType = (MixData.PlantType)thePlantType;
            if (offset == -1) first = shot;
        }
        shootCount++;
        GameAPP.PlaySound(Random.Range(3, 5), .5f, 1f);
        return first;
    }
}
