using UnityEngine;

public class IceScaredyShroom : ScaredyShroom
{
    protected override GameObject FireShot() => Shoot1()?.gameObject;

    private void AnimFreeze()
    {
        bool flag = false;
        Vector2 vector = shadow.transform.position;
        vector = new Vector2(vector.x, vector.y + 1f);
        Collider2D[] array = Physics2D.OverlapBoxAll(vector, new Vector2(3f, 3f), 0f);
        foreach (Collider2D collider2D in array)
        {
            if (collider2D != null && collider2D.TryGetComponent<Zombie>(out var component) && !component.isMindControlled && component.theStatus != 1 && Mathf.Abs(component.theZombieRow - thePlantRow) <= 1)
            {
                component.SetFreeze(4f);
                component.TakeSourcedDamage(DamageType.NormalAll, 20, (MixData.PlantType)thePlantType);
                flag = true;
            }
        }
        if (flag)
        {
            GameAPP.PlaySound(67);
        }
        GameObject obj = Object.Instantiate(GameAPP.particlePrefab[24], shadow.transform.position, Quaternion.identity, board.transform);
        Vector2 vector2 = obj.transform.localScale;
        obj.transform.localScale = new Vector3(vector2.x * 1.5f, vector2.y * 1.5f);
    }

    protected override Bullet Shoot1()
    {
        if (board == null || CreateBullet.Instance == null) return null;
        Transform muzzle = transform.Find("Shoot") ?? transform;
        Vector3 position = muzzle.position;
        GameObject shot = CreateBullet.Instance.SetBullet(position.x + 0.1f, position.y, thePlantRow,
            (int)CreateBullet.BulletType.Puff_snow, 0);
        if (shot == null || !shot.TryGetComponent<Bullet>(out var bullet)) return null;

        bullet.Damage = attackDamage;
        bullet.fromType = (MixData.PlantType)thePlantType;
        GameAPP.PlaySound(68);
        return bullet;
    }
}
