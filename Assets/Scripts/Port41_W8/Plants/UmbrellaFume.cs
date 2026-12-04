using Cysharp.Threading.Tasks;
using System.Threading;
using System.Collections.Generic;
using UnityEngine;

public class UmbrellaFume : CornUmbrella
{
    private bool locked;

    protected float _portAuraTimer;

    protected override void Awake()
    {
        base.Awake();
        Transform sh = transform.Find("Shoot");
        if (sh == null) sh = transform.Find("shoot");
        if (sh == null && transform.Find("Shadow") == null)
        {
            var shadowGo = new GameObject("Shadow");
            shadowGo.transform.SetParent(transform, false);
        }
    }

    protected override void Start()
    {
        base.Start();
        ShootUpdate();
    }

    protected override void Update()
    {
        base.Update();
        if (board == null || GameAPP.theGameStatus != 0) return;
        if (_portAuraTimer > 0f) _portAuraTimer -= Time.deltaTime;
        if (_portAuraTimer <= 0f)
        {
            _portAuraTimer = 0.5f;
        }
    }

    public override void Block(Bullet bullet)
    {
        base.Block(bullet);
        if (bullet != null)
            this.SetAttributeCount(this.GetAttributeCount() + bullet.Damage);
    }

    protected virtual void DamageHealth(int count)
    {
        locked = true;
        if (count > 0)
        {
            int dmg = count == 1 ? 1000 : count <= 4 ? 1500 : 2500;
            TakeDamage(dmg, (int)DamageType.Normal);
        }
        locked = false;
    }

    public virtual void DamageHealth()
    {
        DamageHealth(1);
    }

    public override void TakeDamage(int damage, int damageType = 0)
    {
        if (!locked)
            this.SetAttributeCount(this.GetAttributeCount() + Mathf.Min(damage / 2, thePlantMaxHealth));
        int reduced = Mathf.Max(1, Lawnf.Multiply(damage, 0.1f));
        base.TakeDamage(reduced, damageType);
    }

    public virtual async void ShootUpdate()
    {
        var token = this.GetCancellationTokenOnDestroy();
        while (!token.IsCancellationRequested && this != null)
        {
            float ms = 1500f / Mathf.Max(0.1f, thePlantSpeed);
            if (await UniTask.Delay((int)ms, cancellationToken: token).SuppressCancellationThrow()) return;
            if (GameAPP.theGameStatus != 0 || board == null) continue;
            float baseX = (shadow != null ? shadow.transform.position : transform.position).x;
            var rowZ = Lawnf.GetZombiesByRow(thePlantRow);
            if (rowZ != null && rowZ.Exists(z => z != null && z.theZombieRow == thePlantRow
                && Lawnf.InLandStatus(z) && z.Position.x >= baseX && z.Position.x <= baseX + 7f))
            {
                anim?.SetTrigger("shoot");
            }
        }
    }

    protected override void BlockEffect(Zombie zombie)
    {
        if (zombie == null) return;
        zombie.TakeSourcedDamage(DamageType.NormalAll, attackDamage, (MixData.PlantType)thePlantType);
        zombie.KnockBack(UmbrellaPot != null ? 2f : 3f, 0);
        this.SetAttributeCount(this.GetAttributeCount() + attackDamage);
    }

    public virtual async void AnimShoot()
    {
        if (board == null) return;
        var token = this.GetCancellationTokenOnDestroy();
        Vector3 fxPos = shoot != null ? shoot.position : transform.position + new Vector3(0.5f, 0.35f, 0f);
        CreateParticle.SetParticle(161, fxPos, thePlantRow);
        GameAPP.PlaySound(58, 0.5f, 1f);
        if (await UniTask.Delay(100, cancellationToken: token).SuppressCancellationThrow()) return;
        if (board == null) return;

        int dmg = attackDamage + this.GetAttributeCount();
        float baseX = (shadow != null ? shadow.transform.position : transform.position).x;
        bool hitAny = false;
        var rowZ = Lawnf.GetZombiesByRow(thePlantRow);
        if (rowZ != null)
        {
            foreach (var z in rowZ)
            {
                if (z != null && z.theZombieRow == thePlantRow && Lawnf.InLandStatus(z)
                    && z.Position.x >= baseX && z.Position.x <= baseX + 7f)
                {
                    z.TakeSourcedDamage(DamageType.NormalAll, dmg, (MixData.PlantType)thePlantType);
                    hitAny = true;
                }
            }
        }
        this.SetAttributeCount(0);
        if (hitAny) GameAPP.PlaySound(Random.Range(0, 3), 0.5f, 1f);
    }
}
