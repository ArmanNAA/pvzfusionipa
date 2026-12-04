using UnityEngine;

public class ThreeNut : Shooter
{
    private int crack => _crackStage;

    private int _crackStage;

    protected override void Awake()
    {
        base.Awake();
    }

    protected override void Start()
    {
        base.Start();
        ReplaceSprite();
    }

    public override void TakeDamage(int damage)
    {
        base.TakeDamage(damage);
        ReplaceSprite();
    }

    public override void Recover(int health)
    {
        base.Recover(health);
        ReplaceSprite();
    }

    protected override GameObject SearchZombie()
    {
        if (board == null) return null;
        foreach (GameObject item in board.zombieArray)
        {
            if (item == null) continue;
            Zombie z = item.GetComponent<Zombie>();
            if (z != null && Mathf.Abs(z.theZombieRow - thePlantRow) <= 1 && z.shadow.transform.position.x < 9.2f && z.shadow.transform.position.x > shadow.transform.position.x && SearchUniqueZombie(z))
            {
                return item;
            }
        }
        return null;
    }

    protected override GameObject FireShot()
    {
        Vector3 origin = Port41BulletHelper.GetShootOrigin(transform, shoot, new Vector3(0.4f, 0.45f, 0f));
        int dmg = _crackStage == 0 ? 80 : (_crackStage == 1 ? 60 : 40);
        GameAPP.PlaySound(Random.Range(3, 5));
        GameObject mainBullet = Port41BulletHelper.SpawnBullet(origin.x + 0.1f, origin.y, thePlantRow, 2, 1, dmg);
        if (thePlantRow > 0)
        {
            Port41BulletHelper.SpawnBullet(origin.x + 0.1f, origin.y, thePlantRow - 1, 2, 4, dmg);
        }
        if (board != null && thePlantRow < board.roadNum - 1)
        {
            Port41BulletHelper.SpawnBullet(origin.x + 0.1f, origin.y, thePlantRow + 1, 2, 5, dmg);
        }
        return mainBullet;
    }

    private void ReplaceSprite()
    {
        if (thePlantMaxHealth <= 0) return;
        float ratio = (float)thePlantHealth / thePlantMaxHealth;
        if (ratio <= 0.3334f && _crackStage < 2)
        {
            _crackStage = 2;
            if (anim != null) anim.SetTrigger("fall2");
        }
        else if (ratio <= 0.6667f && _crackStage < 1)
        {
            _crackStage = 1;
            if (anim != null) anim.SetTrigger("fall1");
        }
        else if (ratio > 0.6667f)
        {
            _crackStage = 0;
        }
    }

    protected override Bullet Shoot1()
    {
        Vector3 origin = Port41BulletHelper.GetShootOrigin(transform, shoot, new Vector3(0.4f, 0.45f, 0f));
        int dmg = crack == 0 ? 80 : (crack == 1 ? 60 : 40);
        GameAPP.PlaySound(Random.Range(3, 5));
        GameObject mainBullet = Port41BulletHelper.SpawnBullet(origin.x + 0.1f, origin.y, thePlantRow, 2, 1, dmg);
        if (thePlantRow > 0)
            Port41BulletHelper.SpawnBullet(origin.x + 0.1f, origin.y, thePlantRow - 1, 2, 4, dmg);
        if (board != null && thePlantRow < board.roadNum - 1)
            Port41BulletHelper.SpawnBullet(origin.x + 0.1f, origin.y, thePlantRow + 1, 2, 5, dmg);
        return mainBullet != null ? mainBullet.GetComponent<Bullet>() : null;
    }
}
