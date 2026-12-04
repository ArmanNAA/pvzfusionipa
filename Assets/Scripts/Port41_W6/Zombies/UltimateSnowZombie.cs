using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public class UltimateSnowZombie : Zombie
{
    [SerializeField] private new List<Transform> changeSprites = new List<Transform>();
    public List<Transform> shoots;
    public GameObject bigSnowBall;
    public bool boss;

    private float bossTimer = 30f;
    private bool CanUseAbilities => GameAPP.theGameStatus == 0 && theStatus != 1 && board != null && !IsAwaitingVisibleEntrance;

    protected override void Awake()
    {
        base.Awake();
        attributeCount = 100;
        attributeCountDown = 3f;
    }

    public override void Tick(float dt)
    {
        base.Tick(dt);
        if (!CanUseAbilities || theSpeed == 0f || attributeCountDown <= 0f) return;

        attributeCountDown -= dt;
        if (attributeCountDown <= 0f) AttributeEvent();
    }

    protected override void MoveUpdate(float dt)
    {
        base.MoveUpdate(dt);
        if (!boss || !CanUseAbilities) return;
        float limit = board.SceneLayout?.WorldX(10) ?? Lawnf.GetBoxXFromColumn(10);
        anim?.SetBool("stand", Position.x < limit);
        bossTimer -= dt;
        if (bossTimer <= 0f)
        {
            Garliced();
            bossTimer = 30f;
        }
    }

    public virtual void AttributeEvent()
    {
        if (!CanUseAbilities || anim == null) return;
        attributeCount++;
        if (attributeCount == 5) anim.SetTrigger("shoot3");

        int volleyLimit = theHealth < theMaxHealth / 6 ? 2
            : theHealth < theMaxHealth / 2 ? 10 : 20;
        if (attributeCount > volleyLimit)
        {
            attributeCount = 0;
            anim.SetTrigger("shoot2");
            GameAPP.PlaySound(138, 0.5f, 1f);
        }
        else if (SearchPlant() != null)
        {
            anim.SetTrigger("shoot1");
        }
        attributeCountDown = board.boardTag.rogueShooting ? 5f : 3f;
    }

    public virtual Plant SearchPlant()
    {
        if (board == null) return null;
        if (board.boardTag.rogueShooting)
            return Lawnf.GetAllPlants(board).Find(IsTarget);

        GridSystem grid = board.EnsureGridSystem();
        for (int column = board.columnNum - 1; column >= 0; column--)
        {
            BoardGrid cell = grid.GetGrid(column, theZombieRow);
            if (cell == null) continue;
            foreach (Plant plant in cell.plants)
            {
                if (IsTarget(plant)) return plant;
            }
        }
        return null;
    }

    private bool IsTarget(Plant plant) => plant != null && plant.thePlantHealth > 0 && !plant.isFly
        && !TypeMgr.IsPickaxeStar(plant.thePlantType)
        && (plant.shadow != null ? plant.shadow.transform.position.x : plant.transform.position.x) < Position.x;

    public virtual void AnimShoot1()
    {
        if (!CanUseAbilities) return;
        GameAPP.PlaySound(68, 0.5f, 1f);
        var target = SearchPlant();
        if (target != null && shoots != null)
        {
            foreach (var muzzle in shoots)
            {
                if (muzzle == null) continue;
                var position = muzzle.position;
                var shot = Port41BulletHelper.SpawnBullet(position.x, position.y, target.thePlantRow, 143, 8, theAttackDamage);
                if (shot == null || !shot.TryGetComponent<Bullet>(out var bullet)) continue;
                bullet.isZombieBullet = !isMindControlled;
                bullet.ThrowTo(target, duration: 0.5f);
                Vector3 destination = target.shadow != null ? target.shadow.transform.position : target.transform.position;
                bullet.transform.rotation = Lawnf.GetRotateFromSpeed((Vector2)(destination - position));
            }
        }

        var shooting = GameLevel.RogueShooting.ShootingManager.Instance;
        if (shooting != null && board.boardTag.rogueShooting) shooting.BossSpawn(null);
    }

    public virtual void AnimShoot2()
    {
        if (!CanUseAbilities) return;
        GameAPP.PlaySound(133, 0.5f, Random.Range(1.3f, 1.8f));
        float x = shadow != null ? shadow.transform.position.x : transform.position.x;
        bool hit = false;
        foreach (var plant in Lawnf.GetAllPlants(board))
        {
            if (plant == null || plant.thePlantHealth <= 0 || plant.isFly ||
                (!plant.isPumpkin && plant.GetProtectingPumpkin() == null)) continue;
            float plantX = plant.shadow != null ? plant.shadow.transform.position.x : plant.transform.position.x;
            if (plantX >= x) continue;
            plant.TakeDamage(theAttackDamage, (int)DamageType.CherryExplode);
            plant.TryBeDisable(5f, false);
            hit = true;
        }
        if (hit) GameAPP.PlaySound(Random.Range(0, 3), 0.5f, 1f);
    }

    public virtual void AnimGetSword()
    {
        if (!CanUseAbilities) return;
        Vector3 center = TryGetComponent<Collider2D>(out var hitbox) ? hitbox.bounds.center : transform.position;
        ParticleManager.Instance?.Spawn((ParticleType)85, center, 11);
        GameAPP.PlaySound(133, 0.5f, Random.Range(1.3f, 1.8f));
        if (bigSnowBall == null || !bigSnowBall.TryGetComponent<BigSnowBall>(out _)) return;

        float x = shadow != null ? shadow.transform.position.x : transform.position.x;
        for (int row = 0; row < board.roadNum; row++)
        {
            var position = new Vector3(x + Random.Range(3f, 5f), Random.Range(5f, 7f), 0f);
            var instance = Instantiate(bigSnowBall, position, Quaternion.identity, board.transform);
            var snowBall = instance.GetComponent<BigSnowBall>();
            snowBall.theRow = row;
            snowBall.damage = theAttackDamage;
            snowBall.velocity = new Vector2((row + Random.Range(-5, -7)) * 3f, -15f);
            if (instance.TryGetComponent<SortingGroup>(out var sortingGroup))
                sortingGroup.sortingLayerName = $"bullet{board.VisualRow(row)}";
        }
    }

    public virtual void AnimShoot3()
    {
        if (CanUseAbilities) StartCoroutine(ShootBarrage());
    }

    private IEnumerator ShootBarrage()
    {
        int columns = board.boxType.GetLength(0);
        float x = Lawnf.GetBoxXFromColumn(columns);
        int volleys = board.boardTag.rogueShooting ? 8 : 2;
        int shotCount = board.boardTag.rogueShooting ? 10 : 5;
        for (int volley = 0; volley < volleys; volley++)
        {
            if (!CanUseAbilities || Mouse.Instance == null) yield break;
            yield return new WaitForSeconds(0.3f);
            if (!CanUseAbilities) yield break;
            for (int i = 0; i < shotCount; i++)
            {
                int row = Random.Range(0, board.roadNum);
                int column = Random.Range(0, Mathf.Max(1, columns - 3));
                float targetX = Lawnf.GetBoxXFromColumn(column);
                float targetY = Mouse.Instance.GetLandY(targetX, row);
                float y = Mouse.Instance.GetLandY(x, row) + 1f + Random.value;
                var shot = Port41BulletHelper.SpawnBullet(x + Random.value, y, row, 101, 8, 50);
                if (shot == null || !shot.TryGetComponent<Bullet>(out var bullet)) continue;
                bullet.isZombieBullet = true;
                bullet.ThrowTo(new Vector2(targetX, targetY), duration: Random.Range(1f, 2f));
            }
        }
    }

    public override bool CanAttack(IDamageable target) => false;

    protected override void OnTriggerStay2D(Collider2D collision)
    {
        if (CanUseAbilities && collision != null && !Driver_a.TryCrushBigDoomNut(this, collision))
            CrashLandVehicle(collision, 1f, IgnorePuncture);
    }

    private static void IgnorePuncture() { }

    public override void SetCold(float time) { }
    public override void SetFreeze(float time) { }
    public override void Buttered(float time = 4f, bool sprite = true) { }
    public override void KnockBack(float distance = 1f, int reason = 0) { }
    public override void SetMindControl(bool mustControl = false) { }

    public override long GetDamage(long theDamage, DamageType theDamageType, bool fix = false, MixData.PlantType fromType = (MixData.PlantType)(-1))
    {
        long damage = base.GetDamage(theDamage, theDamageType, fix, fromType);
        return theDamageType == DamageType.MaxDamage ? System.Math.Min(damage, 5000L) : damage;
    }


    public override void Charred(int damage, MixData.PlantType reportType = (MixData.PlantType)(-1),
        bool fix = false, DamageType damageType = DamageType.Carred) => TakeCharredDamage(damage, reportType, fix, damageType);

    protected override void BodyTakeDamage(int theDamage)
    {
        theHealth -= theDamage;
        foreach (Transform part in changeSprites)
            if (part != null) Lawnf.ChangeSprite(theHealth, theMaxHealth, part.gameObject);
    }
}
