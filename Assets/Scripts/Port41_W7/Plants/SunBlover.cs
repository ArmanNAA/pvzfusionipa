using System.Collections;
using UnityEngine;

public class SunBlover : Blover
{

    private bool blowing;

    public override void AnimBlow()
    {
        if (blowing || board == null || !this.IsPlantActive()) return;
        blowing = true;

        GameAPP.PlaySound((int)SoundType.Blover, 0.5f, 1f);
        BlowZombie();
        if (EvolutionFogSystem.IsFogEnabled) EvolutionFogSystem.ClearFogTemporarily(30f);
        StartCoroutine(Blowing());
    }

    protected override void BlowZombie()
    {
        foreach (var zombie in Lawnf.GetAllZombies(board))
        {
            bool flying = zombie.theStatus == (int)ZombieStatus.Flying
                || (zombie.theStatus == TypeMgr.AirborneZombieStatus && TypeMgr.IsAirborneZombie(zombie));
            if (flying && !zombie.isMindControlled && !zombie.TryGetComponent<Blow>(out _))
                zombie.gameObject.AddComponent<Blow>();
        }
    }

    private IEnumerator Blowing()
    {
        var fixedUpdate = new WaitForFixedUpdate();
        for (int angle = 10; angle <= 720; angle += 10)
        {
            while (GameAPP.theGameStatus != 0) yield return fixedUpdate;
            if (board == null || thePlantHealth <= 0) yield break;

            Vector3 position = shoot != null ? shoot.position : transform.position;
            Vector2 direction = Quaternion.Euler(0f, 0f, -angle) * Vector3.right;
            int damage = attackDamage;
            var shot = Port41BulletHelper.SpawnDirectionalBullet(position.x, position.y, thePlantRow,
                direction, (int)CreateBullet.BulletType.SmallSun, damage, rotateRoot: true);
            if (shot != null && shot.TryGetComponent<SmallSun>(out var bullet))
            {
                bullet.Damage = damage;
                bullet.fromType = (MixData.PlantType)thePlantType;
                bullet.FreeAim = true;
                bullet.ConfigureTowerShot(dropsSun: true);
            }

            yield return fixedUpdate;
        }

        Die();
    }
}
