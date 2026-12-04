using System.Collections.Generic;
using UnityEngine;

public class SuperTorch : Plant
{
    private float fireCountDown;
    private bool dying;
    private readonly HashSet<Zombie> pulseTargets = new HashSet<Zombie>();

    protected override void Update()
    {
        base.Update();
        if (dying || GameAPP.theGameStatus != 0) return;
        if (fireCountDown > 0f)
        {
            fireCountDown -= Time.deltaTime;
            return;
        }
        fireCountDown = 1.5f;
        ReadyToFire();
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (!AdvancedTorchWood.TryGetBullet(collision, this, out Bullet bullet)) return;

        switch (AdvancedTorchWood.TorchBulletType(bullet))
        {
            case 0:
            case 7:
            case 25:
            case 26:
                AdvancedTorchWood.ConvertBullet(bullet, this, 27, 40);
                break;
            case 15:
                AdvancedTorchWood.ConvertBullet(bullet, this, 0, 0);
                break;
            case 1:
                AdvancedTorchWood.ConvertBullet(bullet, this, 105, 3 * bullet.theBulletDamage);
                break;
            case 8:
                AdvancedTorchWood.ConvertBullet(bullet, this, 109, 3 * bullet.theBulletDamage);
                break;
            case 11:
                AdvancedTorchWood.ConvertBullet(bullet, this, 108, 3 * bullet.theBulletDamage);
                break;
            case 153:
                AdvancedTorchWood.ConvertBullet(bullet, this, 154, 30);
                break;
            case 175:
                AdvancedTorchWood.ConvertBullet(bullet, this, 87, 30);
                break;
            case 204:
                AdvancedTorchWood.ConvertBullet(bullet, this, 205, 3 * bullet.theBulletDamage);
                break;
        }
    }

    public override void DieEvent(DieReason reason = DieReason.Default)
    {
        if (dying) return;
        dying = true;
        board?.boardAction.CreateFireLine(thePlantRow, 1800, fromType: thePlantType);
        base.DieEvent(reason);
    }

    private void ReadyToFire()
    {
        if (board == null || shadow == null) return;

        pulseTargets.Clear();
        Collider2D[] hits = Physics2D.OverlapBoxAll(shadow.transform.position, new Vector2(4f, 4f), 0f, zombieLayer);
        foreach (Collider2D hit in hits)
        {
            if (!hit.TryGetComponent(out Zombie zombie) || zombie.theZombieRow != thePlantRow ||
                zombie.theStatus == 1 || zombie.isMindControlled || zombie.board != board || !pulseTargets.Add(zombie))
                continue;

            GameObject prefab = GameAPP.particlePrefab[35];
            if (pulseTargets.Count <= 3 && prefab != null && zombie.shadow != null)
            {
                GameObject effect = Instantiate(prefab, zombie.shadow.transform.position, Quaternion.identity, board.transform);
                if (effect.TryGetComponent(out SpriteRenderer sprite))
                    sprite.sortingLayerName = $"particle{board.VisualRow(thePlantRow)}";
            }
            zombie.TakeSourcedDamage(DamageType.NormalAll, attackDamage, (MixData.PlantType)thePlantType);
            zombie.Warm();
        }

        if (pulseTargets.Count > 0) GameAPP.PlaySound(Random.Range(59, 61), 0.5f, 1f);
    }
}
