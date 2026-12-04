using System.Collections.Generic;
using UnityEngine;

public class PlayerWeapon : MonoBehaviour, IDamageMaker
{
    public Player player;
    public PlayerWeaponType theWeaponType;
    public float shootTimer;
    public float shootInterval = 0.25f;
    public int magazine = 1;
    public float loadingTimer;
    public float loadingInterval = 1.2f;
    public int damage = 40;
    public int maxMagazine = 1;
    public int shootCount = 1;
    public int level = 1;
    public int evolution;
    public float loadingSpeed = 1f;
    public float shootSpeed = 1f;
    public float damageAdder = 1f;
    public Dictionary<PlayerWeaponBuff, int> BuffDic = new Dictionary<PlayerWeaponBuff, int>();
    protected float attributeTimer;
    protected LayerMask zombieLayer;
    private Team team = Team.Player;

    public Team Team { get => team; set => team = value; }
    protected int AttackDamage
    {
        get
        {
            float amount = damage * damageAdder;
            if (player != null)
            {
                amount *= player.basicDamage * player.moreDamageByColumn;
                if (player.strikeRate > 0f && Random.value < player.strikeRate)
                    amount *= 1f + player.strikeDamage;
            }
            return Mathf.Max(1, (int)amount);
        }
    }
    protected int FireDamage => player != null ? (int)(AttackDamage * player.fireDamage) : AttackDamage;

    protected virtual void Awake()
    {
        zombieLayer = LayerMask.GetMask("Zombie");
        InitData();
    }

    protected virtual void InitData()
    {
        switch (theWeaponType)
        {
            case PlayerWeaponType.Puff:
                shootInterval = 0.16f; maxMagazine = 1; damage = 25; loadingInterval = 0.9f; shootCount = 1; break;
            case PlayerWeaponType.Star:
                shootInterval = 0.28f; maxMagazine = 24; damage = 35; loadingInterval = 1.1f; shootCount = 3; break;
            case PlayerWeaponType.Fume:
            case PlayerWeaponType.Gloom:
                shootInterval = 0.35f; maxMagazine = 20; damage = 55; loadingInterval = 1.3f; shootCount = 1; break;
            case PlayerWeaponType.Laser:
            case PlayerWeaponType.BigLaser:
                shootInterval = 0.45f; maxMagazine = 12; damage = 110; loadingInterval = 1.6f; shootCount = 1; break;
            case PlayerWeaponType.Doom:
            case PlayerWeaponType.Jalapeno:
                shootInterval = 0.8f; maxMagazine = 6; damage = 240; loadingInterval = 2.0f; shootCount = 1; break;
            case PlayerWeaponType.Pea:
                shootInterval = 0.25f; maxMagazine = 1; damage = 40; loadingInterval = 1.2f; shootCount = 1; break;
            default:
                shootInterval = 0.25f; maxMagazine = 30; damage = 40; loadingInterval = 1.2f; shootCount = 1; break;
        }
        magazine = maxMagazine;
        loadingTimer = loadingInterval;
        level = 1;
    }
    public virtual bool CanAttack(IDamageable target) => target != null && target.Team != Team;
    public virtual void OnEvoluted() { evolution++; }
    protected virtual int GetBulletType() => 0;

    private void Update() => OnUpdate();

    public virtual void OnUpdate()
    {
        if (GameAPP.theGameStatus != 0) return;
        if (shootTimer > 0f) shootTimer -= Time.deltaTime * shootSpeed;
        if (shootTimer <= 0f)
        {
            shootTimer = Mathf.Max(0.05f, shootInterval);
            if (evolution != 0 && (this is Weapon_pea || this is Weapon_puff || this is Weapon_star))
                ShootEvolvedProjectiles();
            else if (evolution != 0 && this is Weapon_fume fume)
                ShootFireFume(fume);
            else
                Shoot();
        }
    }

    private void ShootEvolvedProjectiles()
    {
        bool star = theWeaponType == PlayerWeaponType.Star;
        bool puff = theWeaponType == PlayerWeaponType.Puff;
        int projectile = star ? 49 : puff ? 14 : 3;
        Vector3 origin = transform.position;
        int row = Lawnf.GetRowFromY(origin.y);
        for (int i = 0; i < Mathf.Max(1, shootCount); i++)
        {
            float angle = star ? 360f * i / shootCount : (i - (shootCount - 1) * 0.5f) * (puff ? 10f : 12f);
            var direction = Quaternion.Euler(0f, 0f, angle) * Vector3.right;
            if (star)
            {
                var shot = Port41BulletHelper.SpawnBullet(origin.x, origin.y, row, projectile, 23, AttackDamage);
                if (shot != null && shot.TryGetComponent<Bullet>(out var bullet))
                {
                    bullet.currentDireciton = direction;
                    shot.transform.right = direction;
                    if (shot.TryGetComponent<Rigidbody2D>(out var body)) body.velocity = direction * 6f;
                }
            }
            else
                Port41BulletHelper.SpawnDirectionalBullet(origin.x, origin.y, row, direction, projectile, AttackDamage);
        }
        GameAPP.PlaySound(puff ? (int)SoundType.Puff : Random.Range(3, 5), 0.5f, 1f);
    }

    private void ShootFireFume(Weapon_fume fume)
    {
        fume.fireParticle?.Play();
        Vector2 origin = transform.position;
        var targets = new HashSet<Zombie>();
        int amount = FireDamage;
        foreach (var hit in Physics2D.OverlapBoxAll(origin + Vector2.right * 3.2f,
            new Vector2(6.4f, Mathf.Max(1f, fume.height)), 0f, zombieLayer))
        {
            if (!BulletHitFilter.TryResolveZombie(hit, out var zombie) || zombie.isMindControlled ||
                !Lawnf.InLandStatus(zombie) || !targets.Add(zombie)) continue;
            zombie.TakeSourcedDamage(DamageType.NormalAll, amount, MixData.PlantType.FumeShroom);
            zombie.SetEmbered();
        }
        GameAPP.PlaySound((int)SoundType.Fume, 0.5f, 1f);
    }

    protected virtual void Shoot()
    {
        Vector3 pos = transform.position;
        int row = Mouse.Instance != null ? Mouse.Instance.GetRowFromY(pos.y) : 2;
        Port41BulletHelper.SpawnBullet(pos.x, pos.y, Mathf.Clamp(row, 0, 5), GetBulletType(), 0, AttackDamage);
        GameAPP.PlaySound(Random.Range(3, 5));
    }

    private static T GetOrAddWeapon<T>(GameObject host) where T : PlayerWeapon
    {
        return host.TryGetComponent<T>(out var weapon) ? weapon : host.AddComponent<T>();
    }

    public static PlayerWeapon GetWeapon(PlayerWeaponType playerWeaponType, Player owner)
    {
        if (owner == null) return null;
        string goName = $"Weapon_{playerWeaponType}";
        GameObject prefab = Resources.Load<GameObject>($"RogueShooting/Weapons/{goName}");
        if (prefab == null) prefab = Resources.Load<GameObject>($"PlayerWeapon/{goName}");
        GameObject go = prefab != null ? Object.Instantiate(prefab, owner.transform) : new GameObject(goName);
        if (prefab == null) go.transform.SetParent(owner.transform, false);
        go.transform.position = owner.center != null ? owner.center.position : owner.transform.position;

        PlayerWeapon w;
        switch (playerWeaponType)
        {
            case PlayerWeaponType.Pea: w = GetOrAddWeapon<Weapon_pea>(go); break;
            case PlayerWeaponType.Puff: w = GetOrAddWeapon<Weapon_puff>(go); break;
            case PlayerWeaponType.Star: w = GetOrAddWeapon<Weapon_star>(go); break;
            case PlayerWeaponType.Fume: w = GetOrAddWeapon<Weapon_fume>(go); break;
            case PlayerWeaponType.Gloom: w = GetOrAddWeapon<Weapon_gloom>(go); break;
            case PlayerWeaponType.WallNut: w = GetOrAddWeapon<Weapon_wallNut>(go); break;
            case PlayerWeaponType.Laser: w = GetOrAddWeapon<Weapon_laser>(go); break;
            case PlayerWeaponType.BigLaser: w = GetOrAddWeapon<Weapon_laser2>(go); break;
            case PlayerWeaponType.Torch: w = GetOrAddWeapon<Weapon_torch>(go); break;
            case PlayerWeaponType.Doom: w = GetOrAddWeapon<Weapon_doom>(go); break;
            case PlayerWeaponType.Sword: w = GetOrAddWeapon<Weapon_sword>(go); break;
            case PlayerWeaponType.Squash: w = GetOrAddWeapon<Weapon_squash>(go); break;
            case PlayerWeaponType.Jalapeno: w = GetOrAddWeapon<Weapon_jalapeno>(go); break;
            default: w = GetOrAddWeapon<PlayerWeapon>(go); break;
        }
        w.theWeaponType = playerWeaponType;
        w.player = owner;
        w.InitData();
        return w;
    }
}
