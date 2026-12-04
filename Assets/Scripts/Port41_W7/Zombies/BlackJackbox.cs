using UnityEngine;

public class BlackJackbox : JackboxZombie
{
    private bool boxThrown;
    private bool exploded;
    private float reloadCountdown;

    public virtual void AnimPop()
    {
        AnimExplode();
    }

    public virtual void AnimThrow()
    {
        if (boxThrown || exploded || beforeDying || theStatus == (int)ZombieStatus.Dying
            || GameAPP.theGameStatus != 0 || board == null || CreateBullet.Instance == null) return;

        Vector3 origin = Port41BulletHelper.GetShootOrigin(transform, shoot, new Vector3(-0.4f, 0.3f, 0f));
        GameObject shot = CreateBullet.Instance.SetBullet(origin.x, origin.y, theZombieRow,
            Bullet_jackbox_black.ProjectileType, (int)BulletMoveWay.Throw);
        if (shot == null || !shot.TryGetComponent<Bullet>(out var bullet)) return;

        boxThrown = true;
        bullet.isZombieBullet = !isMindControlled;
        bullet.Damage = theAttackDamage * 20;
        Plant target = isMindControlled ? null : FindLastPlant(origin.x);
        if (target != null)
            bullet.ThrowTo(target);
        else
        {
            float direction = isMindControlled ? 1f : -1f;
            float x = origin.x + direction * 4.5f;
            float y = board.SceneLayout?.HeightAtX(theZombieRow, x) ?? Lawnf.GetBoxYFromRow(theZombieRow);
            bullet.ThrowTo(new Vector2(x, y));
        }

        if (Lawnf.TravelDebuff(TravelDebuff.恶意过载))
            reloadCountdown = 6f;
    }

    public virtual void ChangeArmSpirte()
    {
        Lawnf.ChangeSprite(theHealth, Mathf.Max(1f, theMaxHealth), gameObject);
    }

    public virtual void CursePlant(Plant plant)
    {
        if (plant != null) EffectManager.SetEffect(plant, EffectType.Curse, 10f);
    }

    public virtual void FirstArmorBroken()
    {
        Lawnf.ChangeSprite(theFirstArmorHealth, theFirstArmorMaxHealth, theFirstArmor);
    }

    protected override int FirstArmorTakeDamage(int damage)
    {
        if (damage < theFirstArmorHealth)
        {
            theFirstArmorHealth -= damage;
            FirstArmorBroken();
            return 0;
        }

        int remaining = damage - theFirstArmorHealth;
        theFirstArmorHealth = 0;
        theFirstArmorType = 0;
        theFirstArmor = null;
        return remaining;
    }

    public virtual void GetNewOne()
    {
        if (exploded || beforeDying || theStatus == (int)ZombieStatus.Dying || GameAPP.theGameStatus != 0) return;
        boxThrown = false;
        popCountDown = originalCountDown;
        reloadCountdown = 0f;
    }

    public virtual void PlayEatSound2() => GameAPP.PlaySound(Random.Range(0, 3));

    public override void PopUpdate()
    {
        if (exploded || beforeDying || theStatus == (int)ZombieStatus.Dying || theSpeed <= 0f || shadow == null)
            return;

        if (reloadCountdown > 0f)
        {
            reloadCountdown -= Time.deltaTime;
            if (reloadCountdown <= 0f) GetNewOne();
        }
        if (popCountDown <= 0f || boxThrown) return;

        popCountDown = Mathf.Max(0f, popCountDown - Time.deltaTime);
        if (popCountDown > 0f) return;

        if (Random.Range(0, 3) == 0)
        {
            if (anim != null) Pop();
            else AnimExplode();
        }
        else if (anim != null)
            anim.SetTrigger("throw");
        else
            AnimThrow();
    }

    public new void AnimExplode()
    {
        if (exploded || boxThrown || theStatus == (int)ZombieStatus.Dying) return;
        exploded = true;

        Vector2 position = (Vector2)(shadow != null ? shadow.transform.position : transform.position) + Vector2.up * 0.7f;
        Die(2);
        Bullet_jackbox_black.Explode(board, position, theZombieRow, isMindControlled,
            1000000, 1800, DamageType.JackboxExplode, CursePlant);
    }

    private Plant FindLastPlant(float sourceX)
    {
        if (board.plantArray == null) return null;
        Plant last = null;
        foreach (GameObject unit in board.plantArray)
        {
            if (unit == null || !unit.TryGetComponent<Plant>(out var plant) || plant.thePlantRow != theZombieRow
                || plant.thePlantHealth <= 0 || plant.isPot || plant.isLily || plant.isFly
                || plant.transform.position.x >= sourceX) continue;
            if (last == null || plant.thePlantColumn < last.thePlantColumn
                || (plant.thePlantColumn == last.thePlantColumn && plant.isPumpkin))
                last = plant;
        }
        return last;
    }
}
