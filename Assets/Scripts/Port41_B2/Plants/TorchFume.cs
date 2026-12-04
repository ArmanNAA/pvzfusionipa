using Cysharp.Threading.Tasks;
using UnityEngine;

public class TorchFume : TorchWood
{
    private int storedDamage;
    private bool firing;

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (board == null || GameAPP.theGameStatus != 0 || !this.IsPlantActive()
            || !AdvancedTorchWood.TryGetBullet(collision, this, out var bullet) || bullet.hasHitTarget) return;

        switch (AdvancedTorchWood.TorchBulletType(bullet))
        {
            case (int)CreateBullet.BulletType.Pea:
                storedDamage = Mathf.Min(300, storedDamage + bullet.Damage);
                foreach (Collider2D collider in bullet.GetComponentsInChildren<Collider2D>())
                    collider.enabled = false;
                bullet.Die();
                AnimShoot();
                break;
            case (int)CreateBullet.BulletType.SnowPea:
                AdvancedTorchWood.ConvertBullet(bullet, this, (int)CreateBullet.BulletType.Pea, 0);
                break;
        }
    }

    public async void AnimShoot()
    {
        if (firing || board == null || storedDamage <= 0 || GameAPP.theGameStatus != 0) return;
        firing = true;
        var token = this.GetCancellationTokenOnDestroy();
        try
        {
            while (storedDamage > 0 && this != null && board != null && this.IsPlantActive())
            {
                int damage = storedDamage;
                storedDamage = 0;
                anim?.SetTrigger("shoot");
                Vector3 origin = Port41BulletHelper.GetShootOrigin(transform, shoot, new Vector3(0.4f, 0.4f, 0f));
                ParticleManager.Instance?.SetParticle(142, origin, thePlantRow);
                GameAPP.PlaySound(58);

                if (await UniTask.Delay(150, cancellationToken: token).SuppressCancellationThrow()
                    || this == null || board == null || GameAPP.theGameStatus != 0 || !this.IsPlantActive()) return;

                float originX = shadow != null ? shadow.transform.position.x : transform.position.x;
                foreach (Zombie target in Lawnf.GetAllZombies(board))
                {
                    if (target == null || target.theZombieRow != thePlantRow || !BulletHitFilter.CanHitGroundZombie(target)) continue;
                    float x = target.shadow != null ? target.shadow.transform.position.x : target.transform.position.x;
                    if (x <= originX || x > originX + 6f) continue;
                    target.TakeSourcedDamage(DamageType.NormalAll, damage, (MixData.PlantType)thePlantType);
                    if (target != null && target.theHealth > 0) target.Warm();
                }

                if (await UniTask.Delay(450, cancellationToken: token).SuppressCancellationThrow()) return;
            }
        }
        finally
        {
            firing = false;
        }
    }
}
