using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading;
using Cysharp.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.Networking;
using UnityEngine.Pool;
using UnityEngine.Tilemaps;
using UnityEngine.UI;
using SortingGroup = UnityEngine.Rendering.SortingGroup;
using SkeletonRenderer = Spine.Unity.SkeletonRenderer;
using PlantType = MixData.PlantType;
using Towards = Corner.Towards;
using BulletType = CreateBullet.BulletType;
using Layer = PlaceRule.Layer;
using BoardTag = Board.BoardTag;
using BLiveConfig = OpenBLive.Runtime.BLiveConfig;
using WorkView = HoverGardenInterface.WorkView;
using Indicator = HoverGardenInterface.Indicator;
using Core;
using GameLevel;
using GameLevel.Scene;
using GameLevel.IZ;
using GameLevel.Abyss;
using GameLevel.Tower;
using GameLevel.OnLine;
using GameLevel.EventNodes;
using GameLevel.RogueShooting;
using GameLevel.RogueShooting.CurseBuffs;
using AdvBuffData;
using ZenGarden;
using UI;

public class Player : Entity
{
    public List<PlayerWeapon> playerWeapons = new List<PlayerWeapon>();
    public List<Transform> weaponTransforms = new List<Transform>();
    public Transform center;
    public Transform backShoot;
    public SpriteSlider healthSlider;
    public float moveSpeed;
    public float basicDamage;
    public float defence;
    public float fireDamage;
    public float moreDamageByColumn = 1f;
    public float moreDamagePerColumn;
    public float strikeRate;
    public float strikeDamage;
    public int currentHealth;
    public int maxHealth;
    public int level;
    public int refreshCount;
    public bool cameraFollow;
    public bool moving;
    public Towards towards;
    public Dictionary<PlayerBuff, int> BuffCountDic = new Dictionary<PlayerBuff, int>();
    private IEffect flash;
    private Transform mainCamera;
    private SortingGroup sortingGroup;
    private float timer_summonZombie;
    private float timer_invisiable;

    private RogueShootingTouch touchControls;
    private float nextAimedSkill;
    private readonly List<LineRenderer> weaponBeams = new List<LineRenderer>();

    public int Column => Board.Instance?.SceneLayout?.NearestColumn(transform.position.x) ?? 0;
    public override int Row => Board.Instance?.SceneLayout?.NearestRow(transform.position) ?? 0;
    public Vector3 AimOrigin => center != null ? center.position : transform.position;

    internal void BindTouchControls(RogueShootingTouch controller)
    {
        touchControls = controller;
        if (TryGetComponent<Rigidbody2D>(out var body))
        {
            body.bodyType = RigidbodyType2D.Kinematic;
            body.gravityScale = 0f;
            body.velocity = Vector2.zero;
            body.angularVelocity = 0f;
        }
    }

    public bool TryUseAimedSkill(Vector2 direction)
    {
        if (touchControls == null || !touchControls.CanOperate || Time.time < nextAimedSkill
            || direction.sqrMagnitude <= 0.0001f) return false;
        Vector3 origin = AimOrigin;
        var projectile = Port41BulletHelper.SpawnDirectionalBullet(origin.x, origin.y, Row,
            direction, 0, Mathf.Max(1, Mathf.RoundToInt(40f * basicDamage)), speed: 7f, rotateRoot: true);
        if (projectile == null) return false;
        if (projectile.TryGetComponent<Bullet>(out var bullet)) bullet.FreeAim = true;
        ShootingManager.SortProjectile(projectile);
        nextAimedSkill = Time.time + 0.25f;
        return true;
    }

    public Player()
    {
    }
    private void CameraUpdate()
    {
        if (!cameraFollow) return;
        var cam = Camera.main;
        if (cam == null) return;
        var cpos = cam.transform.position;
        cpos.x = Mathf.Lerp(cpos.x, Mathf.Clamp(transform.position.x, -2.5f, 2.5f), Time.deltaTime * 6f);
        cam.transform.position = cpos;
    }
    private void CheckPresent()
    {
        var b = Board.Instance;
        if (b == null || b.plantArray == null) return;
        for (int i = b.plantArray.Length - 1; i >= 0; i--)
        {
            var go = b.plantArray[i];
            if (go == null) continue;
            if ((go.transform.position - transform.position).sqrMagnitude <= 1.2f && go.TryGetComponent<Present>(out var present) && present.buff)
            {
                var eligible = PlayerShootingData.PlayerDescription
                    .Where(entry => entry.Value.Item2 == 0 || GetBuffCount(entry.Key) < entry.Value.Item2)
                    .Select(entry => entry.Key).ToList();
                if (eligible.Count == 0) return;
                GetBuff(eligible[UnityEngine.Random.Range(0, eligible.Count)]);
                PlayerShootingManager.Instance?.presents.Remove(present);
                present.buff = false;
                present.Die();
                GameAPP.PlaySound(125);
                break;
            }
        }
    }
    private void Die()
    {
        currentHealth = 0;
        moving = false;
        UIMgr.EnterLoseMenu("你被僵尸撞死了");
    }
    private void FixedUpdate()
    {
        flash?.OnFixedUpdate();
        if (GameAPP.theGameStatus != 0) return;
        if (level > 1 && currentHealth < maxHealth)
            Recover((int)((level - 1) * 100f * Time.fixedDeltaTime));
        if (healthSlider != null && maxHealth > 0)
            healthSlider.value = Mathf.Clamp01((float)currentHealth / maxHealth);
    }
    private void GetBuff(PlayerBuff playerBuff)
    {
        var board = Board.Instance;
        if (board == null || !PlayerShootingData.PlayerDescription.TryGetValue(playerBuff, out var reward)) return;
        int count = GetBuffCount(playerBuff);
        if (reward.Item2 > 0 && count >= reward.Item2) return;
        BuffCountDic[playerBuff] = count + 1;
        InGameText.Instance?.ShowText(reward.Item1, 5f, -400f);
        var manager = PlayerShootingManager.Instance;
        int weaponCount = playerWeapons?.Count(weapon => weapon != null) ?? 0;
        switch (playerBuff)
        {
            case PlayerBuff.Defence:
                defence += 0.1f;
                break;
            case PlayerBuff.LevelUp:
                Upgrade();
                break;
            case PlayerBuff.Refresh:
                refreshCount += 2;
                break;
            case PlayerBuff.BigStar:
                var star = Resources.Load<GameObject>("items/SolarStar");
                if (star != null) Instantiate(star, board.transform, false);
                break;
            case PlayerBuff.UltimateCactus:
                for (int row = 0; row < board.rowNum; row++)
                {
                    var go = board.createPlant?.SetPlant(0, row, (int)PlantType.UltimateCactus, isFreeSet: true);
                    if (go == null || !go.TryGetComponent<Plant>(out var cactus)) continue;
                    cactus.GetExtraState().baseAttackDamageOverride = level * 300;
                    GameAPP.delayAction?.SetAction(() => { if (cactus != null) cactus.Die(); }, 3f);
                }
                break;
            case PlayerBuff.Solar:
                if (Solar.Instance == null)
                {
                    var prefab = Resources.Load<GameObject>("items/Solar");
                    if (prefab != null)
                        Instantiate(prefab, new Vector3(-25f, 35f, 0f), Quaternion.identity, transform);
                }
                Solar.Instance?.SetDamage();
                break;
            case PlayerBuff.Sun:
                board.theSun += board.theSun;
                break;
            case PlayerBuff.Turn:
                foreach (var zombie in Lawnf.GetAllZombies(board))
                    if (zombie != null && !zombie.isMindControlled) zombie.SetMindControl();
                break;
            case PlayerBuff.Weapons1:
                maxHealth += (int)(maxHealth * (0.25f * weaponCount));
                break;
            case PlayerBuff.Weapons2:
                if (manager != null) manager.moneyProduction += 5 * weaponCount;
                break;
            case PlayerBuff.Weapons3:
                var draw = InGameUI.Instance?.Cards.OfType<SpecialCard>()
                    .FirstOrDefault(card => card.theCardType == FunctionCardType.PlayerExtractBuff);
                if (draw != null)
                {
                    draw.d = 1f - 0.07f * weaponCount;
                    draw.theSeedCost = (int)(draw.theSeedCost * draw.d);
                }
                break;
            case PlayerBuff.Weapons4:
                basicDamage += 0.1f * weaponCount;
                break;
            case PlayerBuff.Money:
                if (manager != null) manager.moneyProduction += 5;
                break;
            case PlayerBuff.DamageLessHealth:
                maxHealth = (int)(maxHealth * 0.75f);
                currentHealth = Mathf.Min(currentHealth, maxHealth);
                basicDamage += 0.3f;
                break;
            case PlayerBuff.LevelUpWeapon:
                manager?.Evolution(false);
                break;
            case PlayerBuff.Invincible:
                timer_invisiable = 15f;
                break;
            case PlayerBuff.BulletTime:
                foreach (var zombie in Lawnf.GetAllZombies(board))
                    if (zombie != null && !zombie.isMindControlled) zombie.theOriginSpeed = 0.2f;
                break;
            case PlayerBuff.RightColumn:
                moreDamagePerColumn += 0.01f;
                break;
            case PlayerBuff.Strike1:
                strikeRate += 0.05f;
                break;
            case PlayerBuff.StrikeDamage:
                strikeDamage += 0.1f;
                break;
            case PlayerBuff.WeaponUpgrade1:
            case PlayerBuff.WeaponUpgrade2:
            case PlayerBuff.WeaponUpgrade3:
            case PlayerBuff.WeaponUpgrade4:
                int slot = (int)playerBuff - (int)PlayerBuff.WeaponUpgrade1;
                if (playerWeapons != null && slot < playerWeapons.Count && playerWeapons[slot] != null)
                    playerWeapons[slot].damage += (int)(playerWeapons[slot].damage * (0.1f * (slot + 1)));
                break;
        }
    }
    public int GetBuffCount(PlayerBuff playerBuff)
    {
        return BuffCountDic != null && BuffCountDic.TryGetValue(playerBuff, out var c) ? c : 0;
    }
    private void MoveUpdate()
    {
        if (GameAPP.theGameStatus != 0) return;
        Vector2 keyAxis = new Vector2(
            (GameAPP.GetKey(KeyCode.D) ? 1f : 0f) - (GameAPP.GetKey(KeyCode.A) ? 1f : 0f),
            (GameAPP.GetKey(KeyCode.W) ? 1f : 0f) - (GameAPP.GetKey(KeyCode.S) ? 1f : 0f));
        Vector2 axis = touchControls != null
            ? touchControls.Movement
            : new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical")) + keyAxis;
        if (axis.sqrMagnitude > 1f) axis.Normalize();
        if (touchControls != null || axis.sqrMagnitude > 0.001f) moving = axis.sqrMagnitude > 0f;
        if (!moving && touchControls == null) return;
        if (moving && Mathf.Abs(axis.x) > 0.01f)
            towards = axis.x > 0f ? Towards.right : Towards.left;
        float speed = moveSpeed > 0f ? moveSpeed : 4.5f;
        Vector3 pos = transform.position;
        pos += (Vector3)(axis * (speed * Time.deltaTime));
        Rect bounds = Board.Instance?.SceneLayout?.Bounds ?? Rect.MinMaxRect(-6.5f, -3.8f, 6.5f, 3.8f);
        float margin = Mathf.Min(0.2f, 0.25f * Mathf.Min(bounds.width, bounds.height));
        pos.x = Mathf.Clamp(pos.x, bounds.xMin + margin, bounds.xMax - margin);
        pos.y = Mathf.Clamp(pos.y, bounds.yMin + margin, bounds.yMax - margin);
        transform.position = pos;
    }
    private void OnTriggerStay2D(Collider2D collision)
    {
        if (GameAPP.theGameStatus != 0 || currentHealth <= 0
            || !BulletHitFilter.TryResolveZombie(collision, out var zombie)
            || zombie.isMindControlled || zombie.theHealth <= 0f || zombie.theZombieRow != Row
            || !Lawnf.InLandStatus(zombie)) return;

        if (timer_invisiable > 0f)
        {
            zombie.Die();
            return;
        }

        float resistance = Mathf.Max(0.01f, defence);
        float contactHealth = zombie.CurrentFirstHealth;
        if (contactHealth <= currentHealth * resistance) zombie.Die();
        int damage = (int)Mathf.Min(currentHealth, contactHealth / resistance);
        TakeDamage(damage, null);
    }
    private void Recover(int value)
    {
        if (value <= 0 || currentHealth <= 0) return;
        currentHealth = Mathf.Min(maxHealth, currentHealth + value);
        if (healthSlider != null && maxHealth > 0)
            healthSlider.value = Mathf.Clamp01((float)currentHealth / maxHealth);
    }
    private void Start()
    {
        sortingGroup = GetComponent<UnityEngine.Rendering.SortingGroup>();
        mainCamera = Camera.main != null ? Camera.main.transform : null;
        if (maxHealth <= 0) maxHealth = 300;
        if (currentHealth <= 0) currentHealth = maxHealth;
        if (moveSpeed <= 0f) moveSpeed = 4.5f;
        if (basicDamage <= 0f) basicDamage = 1f;
        if (defence <= 0f) defence = 1f;
        if (fireDamage <= 0f) fireDamage = 1f;
        if (strikeDamage <= 0f) strikeDamage = 0.5f;
        moreDamageByColumn = 1f + moreDamagePerColumn * Column;
        if (flash == null)
            flash = new FlashEffect(GetComponentsInChildren<SpriteRenderer>(true).ToList());
    }
    private void SummonZombieUpdate()
    {
        if (GameAPP.theGameStatus != 0) return;
        timer_summonZombie -= Time.deltaTime;
        if (timer_summonZombie >= 0f) return;
        timer_summonZombie = 10f;
        var board = Board.Instance;
        int stacks = GetBuffCount(PlayerBuff.ZombieHelp);
        if (stacks == 0 || board == null || CreateZombie.Instance == null) return;
        int type = level < 5 ? 100 : level < 15 ? 108 : level < 25 ? 118 : 225;
        for (int group = 0; group < stacks; group++)
        {
            for (int row = 0; row < board.rowNum; row++)
            {
                float x = transform.position.x + UnityEngine.Random.Range(-1f, 1f);
                var ally = CreateZombie.Instance.SetZombieWithMindControl(0, row, type, x, true);
                if (ally != null && ally.TryGetComponent<Zombie>(out var zombie)) zombie.theOriginSpeed *= 3f;
            }
        }
    }
    public virtual void TakeDamage(int value, IDamageMaker damageFrom, DamageType DamageType = 0, PlantType reportType = (PlantType)(-1), bool fix = false)
    {
        if (value <= 0 || currentHealth <= 0) return;
        currentHealth = Mathf.Max(0, currentHealth - value);
        flash?.Main();
        if (healthSlider != null && maxHealth > 0)
            healthSlider.value = Mathf.Clamp01((float)currentHealth / maxHealth);
        if (currentHealth <= 0)
            Die();
    }
    public bool TryGetWeapon(PlayerWeaponType playerWeaponType, out PlayerWeapon playerWeapon)
    {
        if (playerWeapons != null)
        {
            foreach (var w in playerWeapons)
            {
                if (w != null && w.theWeaponType == playerWeaponType)
                {
                    playerWeapon = w;
                    return true;
                }
            }
        }
        playerWeapon = null;
        return false;
    }
    private void Update()
    {
        if (GameAPP.theGameStatus != (int)GameAPP.GameStatus.InGame) return;
        MoveUpdate();
        moreDamageByColumn = 1f + moreDamagePerColumn * Column;
        CameraUpdate();
        SummonZombieUpdate();
        CheckPresent();
        timer_invisiable = Mathf.Max(0f, timer_invisiable - Time.deltaTime);
        UpdateWeaponFire();
    }
    internal void EquipShootingWeapon(PlayerWeapon weapon)
    {
        // The shared weapon also updates itself. The shooting player owns its magazine cadence.
        if (weapon is Weapon_pea && weapon.GetComponent<SpriteRenderer>() == null)
        {
            var prefab = Resources.Load<GameObject>("_other/playerweapon/Pea");
            if (prefab != null && prefab.TryGetComponent<Weapon_pea>(out var authored))
            {
                var mounted = Instantiate(authored, weapon.transform.parent, false);
                mounted.player = this;
                mounted.damage = weapon.damage;
                mounted.shootInterval = weapon.shootInterval;
                mounted.loadingInterval = weapon.loadingInterval;
                weapon.gameObject.SetActive(false);
                Destroy(weapon.gameObject);
                weapon = mounted;
            }
        }
        weapon.enabled = false;
        playerWeapons ??= new List<PlayerWeapon>();
        playerWeapons.Add(weapon);
    }

    private void UpdateWeaponFire()
    {
        float elapsed = Time.deltaTime;
        if (playerWeapons == null || elapsed <= 0f) return;
        foreach (var weapon in playerWeapons)
        {
            if (weapon == null || weapon.enabled || !weapon.gameObject.activeInHierarchy) continue;
            if (weapon.magazine <= 0)
            {
                weapon.loadingTimer -= elapsed * weapon.loadingSpeed;
                if (weapon.loadingTimer > 0f) continue;
                weapon.magazine = weapon.maxMagazine;
                weapon.shootTimer = 0f;
            }

            bool fires = weapon.shootTimer <= elapsed * weapon.shootSpeed;
            weapon.OnUpdate();
            if (fires && --weapon.magazine == 0) weapon.loadingTimer = weapon.loadingInterval;
        }
    }

    private void LateUpdate()
    {
        if (playerWeapons == null) return;
        foreach (var weapon in playerWeapons)
        {
            if (weapon == null) continue;
            if (weapon is Weapon_laser || weapon is Weapon_laser2)
            {
                weapon.GetComponentsInChildren<LineRenderer>(weaponBeams);
                foreach (var beam in weaponBeams) ShootingManager.SortWeaponEffect(beam);
            }
            if (weapon is Weapon_fume fume)
            {
                if (fume.particle != null && fume.particle.TryGetComponent<ParticleSystemRenderer>(out var particle))
                    ShootingManager.SortWeaponEffect(particle);
                if (fume.fireParticle != null && fume.fireParticle.TryGetComponent<ParticleSystemRenderer>(out var fireParticle))
                    ShootingManager.SortWeaponEffect(fireParticle);
            }
        }
    }

    public void Upgrade()
    {
        level++;
        basicDamage = Mathf.Max(1f, basicDamage) + 0.1f;
        maxHealth += 5000;
        currentHealth = Mathf.Min(maxHealth, currentHealth + 5000);
        refreshCount++;
        InGameText.Instance?.ShowText("武器上限+1（最多4），所有武器等级上限+2，全体伤害+10%\n生命恢复+100/秒生命上限+5000，免费刷新次数+1", 7f);
    }
}
