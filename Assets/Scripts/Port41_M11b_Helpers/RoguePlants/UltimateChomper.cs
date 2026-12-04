using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using BulletType = CreateBullet.BulletType;

public class UltimateChomper : SuperChomper
{
    public bool eatRecover = true;
    private bool undead;
    private float undeadTimer;
    private float undeadCooldown = 10f;
    protected override float OverhealDecay => 0.1f;

    protected override void Update()
    {
        base.Update();
        if (GameAPP.theGameStatus != 0) return;
        if (undeadCooldown > 0f && (undeadCooldown -= Time.deltaTime) <= 0f)
        {
            undead = true;
            undeadTimer = 0f;
        }
        if (undeadTimer > 0f && (undeadTimer -= Time.deltaTime) <= 0f)
        {
            undead = false;
            undeadTimer = 0f;
        }
    }

    public override void StarUp() => starUp = true;

    public override void TakeDamage(int damage)
    {
        base.TakeDamage(damage);
        if (!undead || thePlantHealth > 0) return;
        thePlantHealth = 1;
        ReplaceSprite();
        if (undeadTimer <= 0f)
        {
            undeadTimer = 5f;
            undeadCooldown = 10f;
        }
    }

    public override void BiteEvent()
    {
        var selected = zombie != null ? zombie.GetComponent<Zombie>() : null;
        if (selected != null && !selected.isMindControlled) Bite(selected);
        SetAttackRange();
        var hitTargets = new HashSet<Zombie>();
        foreach (Collider2D hit in Physics2D.OverlapBoxAll(pos, range, 0f, zombieLayer))
        {
            if (!BulletHitFilter.TryResolveZombie(hit, out var other) || other == selected
                || other.theZombieRow != thePlantRow || !CanBiteTarget(other) || !hitTargets.Add(other)) continue;
            Bite(other);
        }
        zombie = null;
        GameAPP.PlaySound(49);
    }

    protected virtual void Bite(Zombie target)
    {
        var source = (MixData.PlantType)thePlantType;
        int count = this.GetAttributeCount();
        if (attributeCountdown <= 0f)
        {
            if (TypeMgr.IsBossZombie(target.theZombieType))
                target.TakeSourcedDamage(DamageType.MaxDamage, 1000000, source);
            else
            {
                target.Die(2);
                if (Lawnf.TravelAdvanced(12032)) Summon();
            }
            attributeCountdown = Lawnf.TravelUltimate(1) ? 15f : 40f;
            this.SetAttributeCount(Mathf.Min(485, count + 1));
            Recover((float)thePlantMaxHealth * 4);
            undead = true;
            undeadTimer = 0f;
            if (starUp) SetChomperTrigger("supershoot");
        }
        else
        {
            float biteBonus = (3f + count * 0.2f)
                * ((long)target.theMaxHealth + target.theFirstArmorMaxHealth) * 0.01f;
            int damage = attackDamage;
            if (board != null && board.boardTag.isTravel)
            {
                float travelDamage = damage + damage * 0.001f * biteBonus;
                target.TakeSourcedDamage(DamageType.NormalAll, (int)travelDamage, source);
                Recover(travelDamage);
            }
            else
            {
                target.TakeSourcedDamage(DamageType.NormalAll, damage, source);
                Recover(damage);
                if (TravelRogueManager.IsLevel)
                    target.TakeSourcedDamage(DamageType.NormalAll, (int)(damage * (1f + count * 0.05f)), source);
                else
                    target.TakeDamage((int)DamageType.NormalAll, (int)biteBonus);
            }
        }
        GameAPP.PlaySound(49);
    }

    public override void Recover(int health) => Recover((float)health);

    public virtual void Recover(float health, DamageType damageType = DamageType.Normal, bool particle = true, bool continuous = false)
    {
        if (Lawnf.TravelUltimate(0)) health *= 3f;
        if (!eatRecover) health /= 100f;
        long cap = System.Math.Min(1000000000L, (long)thePlantMaxHealth * 4);
        if (board != null && Lawnf.TravelAdvanced(3000) && board.plantArray != null)
        {
            foreach (var entry in board.plantArray)
            {
                if (entry == null || !entry.TryGetComponent<Plant>(out var plant)) continue;
                if (plant.thePlantType != 913 && plant.thePlantType != 925) continue;
                cap = 1000000000L;
                break;
            }
        }
        RecoverWithCap((int)Mathf.Min(1000000000, health), cap, particle);
    }

    private void Summon()
    {
        if (CreateZombie.Instance == null || board == null) return;
        float x = shadow != null ? shadow.transform.position.x : transform.position.x;
        for (int row = 0; row < board.roadNum; row++)
        {
            var spawned = CreateZombie.Instance.SetZombieWithMindControl(thePlantColumn, row,
                (int)ZombieType.UltimateChomperZombie, x);
            if (spawned == null || !spawned.TryGetComponent<Zombie>(out var ally)) continue;
            ally.theMaxHealth = (int)System.Math.Min(int.MaxValue, (long)thePlantMaxHealth * 4);
            ally.theHealth = ally.theMaxHealth;
            ally.theAttackDamage = (int)((attackDamage / 100) * (1f + this.GetAttributeCount() * 0.05f));
            CreateParticle.SetParticle((int)ParticleType.MindControl, ally.shadow.transform.position + Vector3.up * 0.7f, row);
        }
    }

    public override void AnimShoot()
    {
        if (board == null || CreateBullet.Instance == null) return;
        if (starUp)
            StartCoroutine(Shooting());
        else
        {
            Vector3 pos = (transform.Find("Shoot") ?? transform).position;
            FireCherry(pos);
        }
        GameAPP.PlaySound(Random.Range(3, 5), 0.5f, 1f);
    }

    private Bullet FireCherry(Vector3 pos)
    {
        var go = CreateBullet.Instance.SetBullet(pos.x, pos.y, thePlantRow, (int)BulletType.SuperCherry, 0);
        if (go == null || !go.TryGetComponent<Bullet>(out var bullet)) return null;
        bullet.Damage = (int)((long)attackDamage * 3 / 10);
        bullet.fromType = (MixData.PlantType)thePlantType;
        bullet.parentPlant = gameObject;
        return bullet;
    }

    private IEnumerator Shooting()
    {
        Vector3 origin = (transform.Find("Shoot") ?? transform).position;
        var step = new WaitForFixedUpdate();
        for (int volley = 0; volley < 5; volley++)
        {
            if (board == null || CreateBullet.Instance == null || thePlantHealth <= 0) yield break;
            for (int shot = 0; shot < 5; shot++)
            {
                Vector3 pos = origin + new Vector3(Random.Range(-0.1f, 0.1f), Random.Range(-0.1f, 0.1f));
                var bullet = FireCherry(pos);
                if (bullet == null) continue;
                bullet.transform.rotation = Quaternion.Euler(0f, 0f, Random.Range(-30f, 30f));
                bullet.StraightSpeed = Random.Range(12f, 14f);
            }
            yield return step;
        }
    }

    public void SuperShoot()
    {
        if (board == null || CreateBullet.Instance == null) return;
        StartCoroutine(Shooting2());
        GameAPP.PlaySound(Random.Range(3, 5), 0.5f, 1f);
    }

    private IEnumerator Shooting2()
    {
        Vector3 origin = Port41BulletHelper.GetShootOrigin(
            transform, transform.Find("Shoot"), Vector3.right * 0.5f);
        var fixedUpdate = new WaitForFixedUpdate();
        for (int volley = 0; volley < 5; volley++)
        {
            if (board == null || CreateBullet.Instance == null || thePlantHealth <= 0) yield break;
            for (int shot = 0; shot < 5; shot++)
            {
                float x = origin.x + Random.Range(-0.3f, 0.3f);
                float y = origin.y + Random.Range(-0.3f, 0.3f);
                GameObject projectile = CreateBullet.Instance.SetBullet(
                    x, y, thePlantRow, (int)BulletType.SuperCherry, (int)BulletMoveWay.Throw);
                if (projectile == null || !projectile.TryGetComponent<SuperCherryBullet>(out var cherry)) continue;
                float vx = Random.Range(6f, 10f);
                float vy = -vx * Random.Range(0.2f, 0.5f);
                cherry.parentPlant = gameObject;
                cherry.fromType = (MixData.PlantType)thePlantType;
                cherry.Damage = attackDamage * 3 / 10;
                cherry.SetBallisticVelocity(new Vector2(vx, vy));
            }
            yield return fixedUpdate;
        }
    }
}
