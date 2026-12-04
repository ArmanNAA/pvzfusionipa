using UnityEngine;

public class PassionFruit : Shooter
{
    protected override Bullet Shoot1() => FireFruit(130);

    public void AnimSuperShoot() => FireFruit(131);

    private Bullet FireFruit(int type)
    {
        Vector3 origin = (transform.Find("Shoot") ?? transform).position + Vector3.right * .1f;
        var go = CreateBullet.Instance?.SetBullet(origin.x, origin.y, thePlantRow, type, 0);
        if (go == null || !go.TryGetComponent<Bullet>(out var fruit)) return null;
        fruit.Damage = attackDamage;
        fruit.fromType = (MixData.PlantType)thePlantType;
        GameAPP.PlaySound(Random.Range(3, 5), .5f, 1f);
        return fruit;
    }
}
