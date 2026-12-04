using UnityEngine;

public class LanternStarFruit : StarFruit
{
    private ParticleSystem lightShine;

    protected override int GetBulletType()
    {
        return 40;
    }

    protected override void Awake()
    {
        base.Awake();
        if (thePlantMaxHealth <= 0) thePlantMaxHealth = 300;
        if (thePlantHealth <= 0) thePlantHealth = thePlantMaxHealth;
        lightShine = transform.Find("LanternShine")?.GetComponent<ParticleSystem>();
    }

    protected override void Update()
    {
        base.Update();
        if (lightShine != null)
        {
            var emission = lightShine.emission;
            emission.enabled = this.GetLightLevel() >= 2;
        }
    }

    protected override void PlantShootUpdate()
    {
        if (!this.IsPlantActive() || board == null || GameAPP.theGameStatus != 0) return;
        thePlantAttackCountDown -= Time.deltaTime;
        if (thePlantAttackCountDown >= 0f) return;

        float interval = thePlantAttackInterval > 0f ? thePlantAttackInterval : 3f;
        thePlantAttackCountDown = interval * Random.Range(0.95f, 1.05f);
        int lightLevel = this.GetLightLevel();
        if ((lightLevel < 2 || board.boardTag.isBejeweled) && SearchZombie() == null && SearchBoss() == null)
            return;

        if (anim != null) anim.SetTrigger("shoot");
        else AnimShoot();
    }

    protected override GameObject SearchZombie()
    {
        if (this.GetLightLevel() == 0) return base.SearchZombie();
        if (board?.zombieArray == null) return null;

        float entrance = IOSDisplayAdapter.UsesLetterbox
            ? Mathf.Max(9.2f, CreateZombie.GetDefaultEntranceX(board) + 0.05f) : 9.2f;
        foreach (GameObject obj in board.zombieArray)
        {
            if (obj == null || !obj.TryGetComponent<Zombie>(out var target)
                || target.theZombieRow != thePlantRow || target.shadow == null)
                continue;

            if (target.shadow.transform.position.x < entrance && SearchUniqueZombie(target))
                return obj;
        }
        return null;
    }

    protected override GameObject FireStarVolley()
    {
        if (GetBulletType() != 40) return base.FireStarVolley();
        if (board == null) return null;

        int lightLevel = this.GetLightLevel();
        int bulletType = lightLevel >= 1 ? 40 : 39;
        BulletStatus status = lightLevel >= 3 ? BulletStatus.Lanternstar_advanced : BulletStatus.Default;
        GameObject last = null;
        for (int i = 1; i <= 5; i++)
        {
            var muzzle = transform.Find($"Shoot{i}");
            if (muzzle == null) continue;

            Vector3 position = muzzle.position;
            GameObject shot = Port41BulletHelper.SpawnBullet(position.x, position.y, thePlantRow, bulletType, -1);
            if (shot == null || !shot.TryGetComponent<Bullet_star>(out var star)) continue;
            star.Damage = attackDamage;
            star.fromType = (MixData.PlantType)thePlantType;
            star.transform.rotation = muzzle.rotation;
            star.BeginLanternShot(i == 3 ? Vector2.left : (Vector2)muzzle.right, i == 3, status);
            last = shot;
        }
        GameAPP.PlaySound(Random.Range(3, 5), 0.5f, 1f);
        return last;
    }

    protected virtual void SetBullet(Transform _transform, BulletMoveWay theMovingWay)
    {
        if (board == null || _transform == null) return;
        int dmg = Port41ContentBootstrap.GetPlantAttackDamage(this, 40);
        GameObject go = Port41BulletHelper.SpawnBullet(_transform.position.x, _transform.position.y, thePlantRow, 30, (int)theMovingWay, dmg);
        if (go != null && go.TryGetComponent<Bullet>(out var b))
            b.transform.rotation = _transform.rotation;
    }
}
