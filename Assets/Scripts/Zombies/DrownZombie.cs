using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public class DrownZombie : Zombie
{
    private const int ArmedStatus = (int)ZombieStatus.Drown_withDrown;
    internal const string TridentResource = "zombies/zombie_drown/weapon";
    protected float throwTime;
    private bool throwPending;

    protected override void Awake()
    {
        base.Awake();
        theStatus = ArmedStatus;
    }

    protected override void Start()
    {
        base.Start();
        throwTime = Random.Range(5, 10);
    }

    public override void Tick(float dt)
    {
        base.Tick(dt);
        if (theStatus != ArmedStatus || throwPending || !CanThrow || throwTime <= 0f) return;
        throwTime -= dt;
        if (throwTime <= 0f) StartThrow();
    }

    private bool CanThrow => GameAPP.theGameStatus == 0 && theStatus != 1 && !beforeDying && !isMindControlled && !isFrozen;

    private void StartThrow()
    {
        if (!CanThrow || throwPending) return;
        throwPending = true;
        if (anim != null && anim.runtimeAnimatorController != null)
            anim.SetTrigger("throw");
        else
            AnimThrow();
    }

    protected void AnimThrow()
    {
        throwPending = false;
        if (theStatus != ArmedStatus || !CanThrow) return;
        ChangeStatus(0);
        Shoot(4);
        if (theZombieType != 218 && Lawnf.TravelDebuff(TravelDebuff.三叉戟散射))
        {
            Shoot(3);
            Shoot(5);
        }
        GameAPP.PlaySound(Random.Range(3, 5), 0.5f, 1f);
    }

    protected override void OnTriggerStay2D(Collider2D collision)
    {
        if (theStatus != ArmedStatus)
        {
            base.OnTriggerStay2D(collision);
            return;
        }
        if (collision != null && collision.TryGetComponent<Plant>(out var plant) && plant.thePlantRow == theZombieRow
            && !TypeMgr.IsCaltrop(plant.thePlantType))
            StartThrow();
    }

	protected override void BodyTakeDamage(int theDamage)
	{
		theHealth -= theDamage;
		if (!isLoseHand && theHealth < (float)(theMaxHealth * 2 / 3))
		{
			isLoseHand = true;
			GameAPP.PlaySound(7);
			for (int i = 0; i < base.transform.childCount; i++)
			{
				Transform child = base.transform.GetChild(i);
				if (child.CompareTag("ZombieHand"))
				{
					Object.Destroy(child.gameObject);
				}
				if (child.CompareTag("ZombieArmUpper"))
				{
					ChangeArmSpirte(child.gameObject);
				}
				if (child.name == "LoseArm")
				{
					child.gameObject.SetActive(value: true);
					child.gameObject.GetComponent<ParticleSystemRenderer>().sortingLayerName = $"zombie{theZombieRow}";
					child.gameObject.GetComponent<ParticleSystemRenderer>().sortingOrder += baseLayer + 29;
					child.gameObject.GetComponent<ParticleSystem>().collision.AddPlane(board.transform.GetChild(2 + theZombieRow));
					child.gameObject.AddComponent<ZombieHead>();
				}
			}
		}
		if (!(theHealth < (float)(theMaxHealth / 3)) || theStatus == 1)
		{
			return;
		}
		theStatus = 1;
		GameAPP.PlaySound(7);
		for (int j = 0; j < base.transform.childCount; j++)
		{
			Transform child2 = base.transform.GetChild(j);
			if (child2.CompareTag("ZombieHead"))
			{
				Object.Destroy(child2.gameObject);
			}
			if (child2.name == "LoseHead")
			{
				child2.gameObject.SetActive(value: true);
				child2.gameObject.GetComponent<ParticleSystem>().collision.AddPlane(board.transform.GetChild(2 + theZombieRow));
				child2.gameObject.GetComponent<ParticleSystemRenderer>().sortingLayerName = $"zombie{theZombieRow}";
				child2.gameObject.GetComponent<ParticleSystemRenderer>().sortingOrder += baseLayer + 29;
				child2.gameObject.AddComponent<ZombieHead>();
				Vector3 localScale = child2.transform.localScale;
				child2.transform.SetParent(board.transform);
				child2.transform.localScale = localScale;
			}
		}
	}

    protected override void ChangeArmSpirte(GameObject arm)
    {
        if (arm == null || arm.transform.childCount == 0) return;
        Transform sprite = arm.transform.GetChild(0);
        if (sprite.TryGetComponent<SpriteRenderer>(out var renderer))
        {
            var damagedArm = Resources.Load<Sprite>("zombies/zombie_drown/losearm");
            if (damagedArm != null) renderer.sprite = damagedArm;
        }
        sprite.localScale = Vector3.one * 1.5f;
    }

    protected virtual DrownProjectile GetDrownWeapon() => MakeDrownWeapon();

    protected virtual DrownProjectile MakeDrownWeapon() => DrownTrident.Launch(this,
        Resources.Load<GameObject>(TridentResource), false);

    private void Shoot(int minimumDistance)
    {
        DrownProjectile projectile = GetDrownWeapon();
        if (projectile == null) return;

        Plant target = ChooseTarget(this, minimumDistance);
        if (target == null) return;
        if (projectile is DrownTrident trident)
            trident.AimAt(target);
        else
            projectile.SetTarget(shoot != null ? (Vector2)shoot.position : (Vector2)projectile.transform.position, target);
    }

    internal static Plant ChooseTarget(Zombie source, int minimumDistance)
    {
        if (source.board == null) return null;
        var targets = new List<Plant>();
        GridSystem grid = source.board.EnsureGridSystem();
        if (grid == null) return null;
        for (int col = Mathf.Min(source.Column - minimumDistance, source.board.columnNum - 1); col >= 0; col--)
        {
            BoardGrid tile = grid.GetGrid(col, source.theZombieRow);
            if (tile == null) continue;
            foreach (var plant in tile.plants)
            {
                if (plant != null && plant.thePlantHealth > 0 && !plant.isFly && !plant.isPumpkin &&
                    !TypeMgr.IsPot(plant) && !plant.HasBuff(EffectType.Immune))
                    targets.Add(plant);
            }
        }
        if (targets.Count == 0) return null;
        if (Lawnf.TravelDebuff(TravelDebuff.三叉戟随机叉))
        {
            int mode = Random.Range(0, 3);
            if (mode < 2) return GetHealthTarget(targets, mode == 0);
        }
        return targets.Find(plant => plant.thePlantType is 1148 or 916) ?? targets[0];
    }

    private static Plant GetHealthTarget(List<Plant> plants, bool highest)
    {
        Plant best = plants[0];
        int ties = 1;
        for (int i = 1; i < plants.Count; i++)
        {
            Plant plant = plants[i];
            if (highest ? plant.thePlantHealth > best.thePlantHealth : plant.thePlantHealth < best.thePlantHealth)
            {
                best = plant;
                ties = 1;
            }
            else if (plant.thePlantHealth == best.thePlantHealth && Random.Range(0, ++ties) == 0)
                best = plant;
        }
        return best;
    }
}

internal sealed class DrownTrident : DrownProjectile
{
    private Board owner;
    private float acceleration = -10f;
    private float lifetime;
    private bool finished;

    internal static DrownTrident Launch(Zombie source, GameObject prefab, bool freezes)
    {
        if (source.board == null || prefab == null) return null;
        Vector3 position = source.shoot != null ? source.shoot.position : (Vector3)source.Position + new Vector3(-2f, 3.1f);
        var weapon = Instantiate(prefab, position, Quaternion.Euler(0f, 0f, -17f), source.board.transform);
        var trident = weapon.AddComponent<DrownTrident>();
        trident.owner = source.board;
        trident.theRow = source.theZombieRow;
        trident.cold = freezes;
        trident.damage = 0;
        if (trident.rb != null)
        {
            trident.rb.gravityScale = 0f;
            trident.rb.velocity = new Vector2(-10f, 5f);
        }
        if (!weapon.TryGetComponent<SortingGroup>(out var sorting)) sorting = weapon.AddComponent<SortingGroup>();
        sorting.sortingLayerName = $"bullet{source.board.VisualRow(trident.theRow)}";
        return trident;
    }

    internal void AimAt(Plant target)
    {
        if (target == null || rb == null) return;
        targetPlant = target;
        acceleration = Physics2D.gravity.y * 1.5f;
        Vector2 targetPosition = target.shadow != null ? target.shadow.transform.position : target.transform.position;
        rb.velocity = Lawnf.CalculateProjectileWithGravity(transform.position,
            targetPosition + Vector2.up * 0.5f, 1.5f, -acceleration);
    }

    protected override void Start()
    {
        if (TryGetComponent<Animator>(out var animator)) animator.enabled = true;
    }

    protected override void Update()
    {
        if (GameAPP.theGameStatus != 0 || finished) return;
        lifetime += Time.deltaTime;
        Vector2 position = transform.position;
        if (lifetime > 3f || (Mouse.Instance != null && position.y < Mouse.Instance.GetLandY(position.x, theRow)))
            Die();
    }

    protected override void OnFixedUpdate()
    {
        if (GameAPP.theGameStatus != 0 || finished || rb == null) return;
        rb.velocity += Vector2.up * (acceleration * Time.fixedDeltaTime);
        rb.rotation = Lawnf.GetRotateFromSpeed(rb.velocity).eulerAngles.z + 180f;
    }

    protected override void OnTriggerEnter2D(Collider2D collision)
    {
        if (GameAPP.theGameStatus != 0 || finished || targetPlant == null || collision == null ||
            !collision.TryGetComponent<Plant>(out var plant) || plant != targetPlant || plant.board != owner ||
            plant.thePlantHealth <= 0 || plant.thePlantRow != theRow || plant.isFly)
            return;

        int hitDamage = damage + Mathf.Max(60, (int)(plant.thePlantHealth * 0.2d));
        foreach (var zombie in Lawnf.GetAllZombies(owner))
        {
            if (zombie.theZombieType != 218 || zombie.theStatus == 1 || zombie.isMindControlled) continue;
            hitDamage *= 3;
            break;
        }
        if (owner.ActiveBigDrownProjectiles > 0) hitDamage *= 3;
        if (plant.thePlantType is 916 or 923) hitDamage /= 4;
        if (Lawnf.EveBalaced()) hitDamage = 20;
        plant.TakeDamage(hitDamage);
        plant.FlashOnce();
        EffectManager.SetEffect(plant, EffectType.Wet, 5f);
        if (cold) FreezedPlant.FreezePlant(plant, false);
        Die();
    }

    protected override void OnDeath()
    {
        finished = true;
        Destroy(gameObject);
    }
}
