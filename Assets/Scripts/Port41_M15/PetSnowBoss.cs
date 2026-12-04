using System.Collections;
using UnityEngine;

public class PetSnowBoss : MiniPet
{
    public ParticleSystem particle;
    public GameObject preShootPrefab;

    private Bullet lastBullet;
    private int coldCount;
    private int freezeCount;

    public override float Damage
    {
        get
        {
            float total = damage + coldCount + 5f * freezeCount;
            return level == 3 ? total * 10f : level == 2 ? total * 3f : total;
        }
        set => damage = value;
    }

    protected override void AttackReady(bool moveOver)
    {
        if (moving || board == null)
            return;

        var enemies = Lawnf.GetAllZombies(board);
        if (enemies.Count == 0)
        {
            SetTarget();
            return;
        }

        coldCount = 0;
        freezeCount = 0;
        foreach (Zombie enemy in enemies)
        {
            if (enemy.HasBuff(EffectType.Cold)) coldCount++;
            if (enemy.HasBuff(EffectType.Freeze)) freezeCount++;
        }

        lastBullet = null;
        SetEmission(true);
        GameAPP.PlaySound(138, 0.5f, 1f);
        GetExperience(3);
        Invoke(nameof(SetTarget), 1f);
        if (anim != null && anim.runtimeAnimatorController != null)
            anim.SetTrigger("shoot");
        else
            AnimAttack();
    }

    protected override void SetTarget()
    {
        int row = GetZombieMaxHealthRow();
        if (row == thePetRow) return;

        targetGrid = new Vector2Int(0, row);
        float x = Lawnf.GetBoxXFromColumn(0);
        float y = board?.SceneLayout?.HeightAtX(row, x)
            ?? (mouse != null ? mouse.GetLandY(x, row) : Lawnf.GetBoxYFromRow(row));
        targetPosition = new Vector2(x, y);
        moving = true;
    }

    protected override void AnimAttack()
    {
        if (GameAPP.theGameStatus != 0 || board == null || shoot == null)
            return;

        StartCoroutine(Shoot());
        Bullet bullet = Fire(101, shoot.position, shoot.rotation, 3f);
        if (lastBullet != null && bullet != null)
        {
            Vector3 start = lastBullet.transform.position;
            Vector3 end = shoot.position;
            Quaternion startRotation = lastBullet.transform.rotation;
            for (int i = 1; i < 7; i++)
            {
                float t = i / 7f;
                Fire(101, Vector3.Lerp(start, end, t), Quaternion.Slerp(startRotation, shoot.rotation, t), 3f);
            }
        }
        lastBullet = bullet;
        SetEmission(false);
    }

    private IEnumerator Shoot()
    {
        if (preShootPrefab == null || shoot == null || board == null)
            yield break;

        GameObject charge = Instantiate(preShootPrefab, shoot.position, Quaternion.identity, board.transform);
        bool snow = Lawnf.GetAllZombies(board).Exists(z => z.theZombieType == (int)ZombieType.UltimateSnowZombie
            && z.theStatus != (int)ZombieStatus.Dying);
        try
        {
            yield return new WaitForSeconds(0.5f);
            for (int i = 0; i < 5; i++)
            {
                if (charge == null || board == null) yield break;
                Vector3 origin = charge.transform.position;
                Bullet bullet = Fire((int)CreateBullet.BulletType.IceSpark, origin, Quaternion.identity, 2f);
                if (snow && bullet is Bullet_pierce pierce)
                    pierce.maxDistinctHits = int.MaxValue;
                GameAPP.PlaySound(68, 0.5f, 1f);
                yield return new WaitForSeconds(0.1f);
            }
            yield return new WaitForSeconds(0.5f);
        }
        finally
        {
            if (charge != null) Destroy(charge);
        }
    }

    private Bullet Fire(int type, Vector3 origin, Quaternion rotation, float speedMultiplier)
    {
        if (CreateBullet.Instance == null || GameAPP.theGameStatus != 0)
            return null;

        GameObject shot = CreateBullet.Instance.SetBullet(origin.x, origin.y, thePetRow, type, (int)BulletMoveWay.MoveRight);
        if (shot == null || !shot.TryGetComponent<Bullet>(out var bullet))
            return null;

        bullet.transform.rotation = rotation;
        bullet.StraightSpeed *= speedMultiplier;
        bullet.Damage = (int)Damage;
        return bullet;
    }

    private void SetEmission(bool active)
    {
        if (particle == null) return;
        var emission = particle.emission;
        emission.enabled = active;
    }
}
