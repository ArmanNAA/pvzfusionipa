using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using UnityEngine;

public class AbyssSwordStar : SwordStarfruit
{
    public static AbyssSwordStar Instance;
    public GameObject bigSwordPrefab;

    private Vector2 ShootPosition => shoot != null ? shoot.position : transform.position;

    protected override void Awake()
    {
        base.Awake();
        if (!GameAPP.developerMode && !Lawnf.TravelAdvanced(0x138A))
        {
            if (Instance != null)
            {
                Instance.Die();
                InGameText.Instance?.ShowText("该植物只能存在一株", 3f, -400f);
            }
            Instance = this;
        }
        else if (Instance == null)
        {
            Instance = this;
        }
    }

    protected override void Start()
    {
        base.Start();
        if (board != null && board.boardTag.rogueShooting)
            anim?.Play("idle2");
    }

    protected override void PlantShootUpdate()
    {
        thePlantAttackCountDown -= Time.deltaTime * Mathf.Max(0.1f, thePlantSpeed);
        if (thePlantHealth <= 0 || thePlantAttackCountDown >= 0f) return;

        thePlantAttackCountDown = thePlantAttackInterval * Random.Range(0.95f, 1.05f);
        if (SearchZombie() == null) return;

        anim?.SetTrigger(board.boardTag.rogueShooting ? "shoot2" : "shoot");
        EventManager.TriggerEvent(GameEvent.OnPlantShoot, this);
    }

    public void SetStatus(int status) => this.SetPlantStatus((PlantStatus)status);

    private void SetSwords()
    {
        if (board == null || bigSwordPrefab == null || GameAPP.theGameStatus != 0) return;

        int count = 1 + this.GetAttributeCount();
        for (int i = 0; i < count; i++)
        {
            var origin = new Vector3(Random.Range(-3f, 8f), 20f, 0f);
            var sword = Instantiate(bigSwordPrefab, origin, Quaternion.identity, board.transform);
            if (sword.TryGetComponent<BigSword>(out var bigSword))
            {
                bigSword.plant = this;
                bigSword.onLand = AttackZombie;
            }
        }
    }

    protected override void FixedUpdate()
    {
        base.FixedUpdate();
        if (board == null || !board.boardTag.rogueShooting || GameAPP.theGameStatus != 0 || thePlantHealth <= 0) return;

        Vector2 origin = ShootPosition;
        int damage = (int)((attackDamage / 50) * this.GetAttributeSpeed());
        var hit = new HashSet<Zombie>();
        foreach (var collider in Physics2D.OverlapCircleAll(origin, 2f, zombieLayer))
        {
            if (BulletHitFilter.TryResolveZombie(collider, out var zombie) && IsSwordTarget(zombie) && hit.Add(zombie))
                zombie.TakeSourcedDamage(DamageType.NormalAll, damage, (MixData.PlantType)thePlantType);
        }
    }

    public virtual bool CheckStatus(Zombie zombie)
    {
        if (zombie == null) return false;
        switch ((ZombieStatus)zombie.theStatus)
        {
            case ZombieStatus.Pol_jump:
            case ZombieStatus.Snokle_inWater:
            case ZombieStatus.Dolphinrider_jump:
            case ZombieStatus.Flying:
            case ZombieStatus.Miner_digging:
            case ZombieStatus.Imp_fly:
            case ZombieStatus.Polo_bigJump:
            case ZombieStatus.Boss:
            case ZombieStatus.Bungi_down:
            case ZombieStatus.Bungi_up:
            case ZombieStatus.Bungi_awake:
                return false;
            default:
                return true;
        }
    }

    internal bool IsSwordTarget(Zombie zombie) =>
        zombie != null && zombie.board == board && zombie.theHealth > 0f &&
        !zombie.isMindControlled && zombie.theStatus != (int)ZombieStatus.Dying &&
        Mathf.Abs(zombie.theZombieRow - thePlantRow) <= 1 && CheckStatus(zombie);

    public virtual void AttackZombie(Vector2 position)
    {
        if (board == null || GameAPP.theGameStatus != 0) return;
        var source = (MixData.PlantType)thePlantType;
        var hit = new HashSet<Zombie>();
        foreach (var collider in Physics2D.OverlapCircleAll(position, 1.5f, zombieLayer))
        {
            if (BulletHitFilter.TryResolveZombie(collider, out var zombie) && zombie.board == board &&
                zombie.theHealth > 0f && !zombie.isMindControlled && zombie.theStatus != (int)ZombieStatus.Dying &&
                hit.Add(zombie))
                zombie.TakeSourcedDamage(DamageType.NormalAll, attackDamage, source);
        }

        GameAPP.PlaySound(134, 0.5f, Random.Range(1.2f, 1.4f));
        int row = Mouse.Instance != null ? Mouse.Instance.GetRowFromY(position.y) : thePlantRow;
        ParticleManager.Instance?.SetParticle(101, position, row);
    }

    protected override GameObject FireShot() => Shoot1()?.gameObject;

    public new virtual Bullet Shoot1()
    {
        if (board == null || GameAPP.theGameStatus != 0 || !Lawnf.TravelAdvanced(0x2EF5)) return null;

        int count = 5 * (1 + this.GetAttributeCount());
        if (count <= 0) return null;
        float spacing = 360f / count;
        Vector2 origin = ShootPosition;
        GameAPP.PlaySound(Random.Range(3, 5), 0.5f, 1f);
        Bullet first = null;
        for (int i = 0; i < count; i++)
        {
            // The Live base bullet uses movement 5 for a right-moving arc. This shot supplies its own motion.
            var shot = Port41BulletHelper.SpawnBullet(origin.x, origin.y, thePlantRow, 244, -1, attackDamage / 2);
            if (shot == null || !shot.TryGetComponent<Bullet>(out var bullet)) continue;

            float angle = i * spacing;
            bullet.FreeAim = true;
            if (bullet is Bullet_sword_ulti sword)
                sword.sourcePlantType = (MixData.PlantType)thePlantType;
            bullet.transform.rotation = Quaternion.Euler(0f, 0f, angle + 90f);
            RotateSwordBullet(bullet, origin, angle).Forget();
            if (first == null) first = bullet;
        }
        return first;
    }

    private static async UniTask RotateSwordBullet(Bullet bullet, Vector2 origin, float angle)
    {
        if (!bullet.TryGetComponent<Rigidbody2D>(out var body)) return;

        var token = bullet.GetCancellationTokenOnDestroy();
        float radius = 0f;
        while (bullet != null && body != null && bullet.theMovingWay == -1)
        {
            if (await UniTask.Yield(PlayerLoopTiming.Update, token).SuppressCancellationThrow())
                return;
            if (bullet == null || body == null || bullet.theMovingWay != -1)
                return;
            if (GameAPP.theGameStatus != 0) continue;

            angle += 180f * Time.deltaTime;
            radius += 3f * Time.deltaTime;
            float radians = angle * Mathf.Deg2Rad;
            body.MovePosition(origin + radius * new Vector2(Mathf.Cos(radians), Mathf.Sin(radians)));
            body.rotation = angle + 90f;
        }
    }
}
