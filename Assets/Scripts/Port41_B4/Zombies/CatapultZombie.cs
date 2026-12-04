using UnityEngine;

public class CatapultZombie : Zombie
{
    protected bool shooting;
    protected Plant _target;
    [SerializeField] protected int basketballNum = 25;

    private float _shootCooldown = 3f;
    private Transform _shootPos;

    private bool IsBaseCatapult => theZombieType == (int)ZombieType.CatapultZombie;

    protected override void Awake()
    {
        base.Awake();
        _shootPos = transform.Find("shoot");
    }

    public override void Tick(float dt)
    {
        if (GameAPP.theGameStatus == 0 && theStatus != 1 && theFreezeCountDown <= 0f)
            CataUpdate();
        base.Tick(dt);
    }

    protected virtual void CataUpdate()
    {
        if (IsBaseCatapult && anim != null && anim.runtimeAnimatorController != null)
        {
            if (!isMindControlled && basketballNum > 0 && board != null && transform.position.x < CatapultTargeting.ReleaseBoundary(board))
                SearchPlantUpdate();
            else
                SetShootingTarget(null);
            return;
        }

        if (basketballNum <= 0) return;
        _shootCooldown -= Time.deltaTime;
        if (_shootCooldown <= 0f)
        {
            _shootCooldown = 3f;
            Plant target = SearchTargetPlant();
            if (target != null && transform.position.x < 9.0f)
            {
                _target = target;
                shooting = true;
                if (anim != null) anim.SetBool("shooting", true);
                AnimShoot();
            }
            else if (anim != null)
            {
                anim.SetBool("shooting", false);
                shooting = false;
            }
        }
    }

    private Plant SearchTargetPlant()
    {
        if (Board.Instance == null || Board.Instance.plantArray == null) return null;
        Plant best = null;
        float bestX = float.MaxValue;
        foreach (GameObject pGo in Board.Instance.plantArray)
        {
            if (pGo == null || !pGo.TryGetComponent<Plant>(out var p) || p.thePlantRow != theZombieRow)
                continue;
            float x = pGo.transform.position.x;
            if (x >= bestX || (IsBaseCatapult ? !CanTargetPlant(p) : x >= transform.position.x))
                continue;
            bestX = x;
            best = p;
        }
        return best;
    }

    private bool CanTargetPlant(Plant plant)
    {
        return plant != null && plant.gameObject.activeInHierarchy && plant.thePlantHealth > 0 &&
            plant.thePlantRow == theZombieRow && plant.transform.position.x <= transform.position.x &&
            !plant.isFly && !TypeMgr.FlyingPlants(plant.thePlantType) && !TypeMgr.IsCaltrop(plant.thePlantType) &&
            !TypeMgr.IsPickaxeStar(plant.thePlantType);
    }

    public void AnimShoot()
    {
        if (basketballNum <= 0 || _target == null ||
            (IsBaseCatapult && (GameAPP.theGameStatus != 0 || theStatus == 1 || isMindControlled ||
                theFreezeCountDown > 0f || theButterCountDown > 0f || !CanTargetPlant(_target)))) return;
        basketballNum--;
        Vector3 pos = _shootPos != null ? _shootPos.position : transform.position + new Vector3(-0.4f, 0.8f, 0f);
        GameObject bGo = Port41BulletHelper.SpawnBullet(pos.x, pos.y, theZombieRow, 58, 0, 60);
        if (bGo != null && bGo.TryGetComponent<Bullet>(out var b))
        {
            b.isZombieBullet = !isMindControlled;
            b.theMovingWay = -1;
            b.StraightSpeed = 0f;
            var dirMover = bGo.GetComponent<Port41DirectionalBulletMover>();
            if (dirMover == null) dirMover = bGo.AddComponent<Port41DirectionalBulletMover>();
            dirMover.direction = (_target.transform.position - pos).normalized;
            dirMover.speed = 6.5f;
        }
        if (IsBaseCatapult)
        {
            _target = null;
            GameAPP.PlaySound(101, 0.5f, 1f);
            switch (basketballNum)
            {
                case 0:
                    SetShootingTarget(null);
                    anim?.SetTrigger("walk2");
                    break;
                case 1:
                    HideBasketball("Zombie_catapult_basketball");
                    break;
                case 2:
                    HideBasketball("Zombie_catapult_basketball2");
                    break;
                case 3:
                    HideBasketball("Zombie_catapult_basketball4");
                    break;
                case 4:
                    HideBasketball("Zombie_catapult_basketball3");
                    break;
            }
        }
    }

    private void HideBasketball(string childName)
    {
        Transform child = transform.Find(childName);
        if (child != null) child.gameObject.SetActive(false);
    }

    private void SetShootingTarget(Plant target)
    {
        _target = target;
        bool canShoot = target != null;
        if (shooting == canShoot) return;
        shooting = canShoot;
        anim?.SetBool("shooting", canShoot);
    }

    public virtual void KillByCaltrop()
    {
        if (this == null) return;
        if (theZombieRow < 0) theZombieRow = 0;
        theZombieAttackCountDown = Mathf.Max(0f, theZombieAttackCountDown);
        if (theStatus != 1 && Board.Instance != null) theButterCountDown = Mathf.Max(0f, theButterCountDown);
        TakeDamage(0, Mathf.CeilToInt(theHealth) + 999);
        // DieEvent already plays the puncture burst. Retire the vehicle before the next collision step.
        Die(2);
    }

    protected override void OnTriggerStay2D(Collider2D collision)
    {
        if (board == null || GameAPP.theGameStatus != 0 || theStatus == 1 || beforeDying || collision == null) return;
        CrashEntity(collision);
    }

    public override bool CanAttack(IDamageable target) => false;

    protected override Plant CrashEntity(Collider2D collision, bool inWater = false, float knockBack = 1f)
        => CrashLandVehicle(collision, knockBack, KillByCaltrop);

    protected override void BodyTakeDamage(int theDamage)
    {
        if (this == null) return;
        if (theZombieRow < 0) theZombieRow = 0;
        theZombieAttackCountDown = Mathf.Max(0f, theZombieAttackCountDown);
        if (theStatus != 1 && Board.Instance != null) theButterCountDown = Mathf.Max(0f, theButterCountDown);
        base.BodyTakeDamage(theDamage);
        if (theHealth < theMaxHealth * 0.5f && transform.childCount > 2)
        {
            Transform c1 = transform.GetChild(1);
            Transform c2 = transform.GetChild(2);
            if (c1.TryGetComponent<Renderer>(out var r1)) r1.enabled = false;
            if (c1.childCount > 0 && c1.GetChild(0).TryGetComponent<Renderer>(out var r1b)) r1b.enabled = true;
            if (c2.TryGetComponent<Renderer>(out var r2)) r2.enabled = false;
            if (c2.childCount > 0 && c2.GetChild(0).TryGetComponent<Renderer>(out var r2b)) r2b.enabled = true;
        }
        else
        {
            Lawnf.ChangeSprite(theHealth, Mathf.Max(1f, theMaxHealth), gameObject);
        }
    }

    protected override void DieEvent()
    {
        if (this == null) return;
        if (theZombieRow < 0) theZombieRow = 0;
        theZombieAttackCountDown = Mathf.Max(0f, theZombieAttackCountDown);
        if (theStatus != 1 && Board.Instance != null) theButterCountDown = Mathf.Max(0f, theButterCountDown);
        GameAPP.PlaySound(43, 0.5f, 1f);
        if (ParticleManager.Instance != null) ParticleManager.Instance.SetParticle(11, transform.position, theZombieRow);
    }

    public virtual void SearchPlantUpdate()
    {
        if (board == null || GameAPP.theGameStatus != 0) return;
        if (IsBaseCatapult)
        {
            if (!CanTargetPlant(_target)) SetShootingTarget(SearchTargetPlant());
            return;
        }

        foreach (var p in Lawnf.GetPlantsByRow(theZombieRow))
        {
            if (p != null && !TypeMgr.IsPickaxeStar(p.thePlantType))
            {
                if (anim != null) anim.SetTrigger("shoot");
                break;
            }
        }
    }
}
