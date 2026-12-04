using System.Collections;
using UnityEngine;

public class UltimateGatling : SuperCherryShooter
{
    private bool isShooting;
    private bool rapidReload;

    protected override void Start()
    {
        base.Start();
        RefreshReload();
    }

    protected override void PlantShootUpdate()
    {
        RefreshReload();
        if (rapidReload) thePlantAttackCountDown -= Time.deltaTime;
        base.PlantShootUpdate();
    }

    private void RefreshReload()
    {
        bool enabled = Lawnf.TravelUltimate(UltiBuff.快速填装);
        if (rapidReload == enabled) return;
        rapidReload = enabled;
        this.ModifySpeed(PlantSpeedAdder.Self, enabled ? 1f : 0f);
    }

    protected virtual bool OnStarUp() => true;

    public void CheatShoot()
    {
        StartCoroutine(Shooting());
        GameAPP.PlaySound(Random.Range(3, 5), 0.5f, 1f);
    }

    private IEnumerator Shooting()
    {
        if (board == null || CreateBullet.Instance == null) yield break;
        Vector3 origin = (shoot != null ? shoot : transform).position;
        for (int wave = 0; wave < 5; wave++)
        {
            for (int i = 0; i < 5; i++)
            {
                float x = origin.x + Random.Range(-0.1f, 0.1f);
                float y = origin.y + Random.Range(-0.1f, 0.1f);
                var go = CreateBullet.Instance.SetBullet(x, y, thePlantRow, 16, (int)BulletMoveWay.Track);
                if (go != null && go.TryGetComponent<Bullet>(out var b))
                {
                    b.transform.rotation = Quaternion.Euler(0f, 0f, Random.Range(-15f, 15f));
                    b.fromType = (MixData.PlantType)thePlantType;
                    b.Damage = attackDamage;
                    b.StraightSpeed = Random.Range(12f, 14f);
                }
            }
            yield return new WaitForFixedUpdate();
        }
    }

    protected override Bullet Shoot1()
    {
        if (isFromWheat && !isShooting)
        {
            isShooting = true;
            CheatShoot();
            isShooting = false;
            return null;
        }

        RefreshUltimateAttackBuff();
        Bullet primary = base.Shoot1();
        if (primary == null) return null;

        if (Lawnf.TravelAdvanced(AdvBuff.火力全开))
        {
            Vector2 muzzle = (shoot != null ? shoot : transform).position;
            FireWave(muzzle, 0f);
            FireWave(muzzle, .5f);
        }

        int stars = this.GetAttributeCount();
        if (stars > 0)
        {
            if (stars != 1)
                primary.transform.position -= new Vector3(0f, 0.25f, 0f);

            for (int i = 1; i <= stars; i++)
            {
                float offsetY = (i % 2 == 1) ? ((i + 1) / 2) * 0.5f : -(i / 2) * 0.5f;
                Bullet extra = base.Shoot1();
                if (extra != null)
                {
                    extra.transform.position += new Vector3(0f, offsetY, 0f);
                    extra.OnMoveWayChanged(BulletMoveWay.Free);
                    extra.fromType = (MixData.PlantType)thePlantType;
                    if (stars != 1)
                        extra.transform.position -= new Vector3(0f, 0.25f, 0f);
                }
            }
        }

        primary.fromType = (MixData.PlantType)thePlantType;
        if (Lawnf.TravelAdvanced(AdvBuff.Shooting_究樱祝福))
            CurseShoot();

        return primary;
    }

    private void CurseShoot()
    {
        if (board == null || board.damageReporter == null || CreateBullet.Instance == null || Mouse.Instance == null) return;
        float x = Lawnf.GetBoxXFromColumn(-2);
        board.damageReporter.ReportDic.TryGetValue((MixData.PlantType)thePlantType, out long selfDamage);
        long otherDamage = System.Math.Max(0L, board.damageReporter.totalDamage - selfDamage);
        int dmg = Mathf.Max(1, Lawnf.ToInt(Lawnf.MultiplyPercent(otherDamage, 0.0001f)));
        for (int row = 0; row < board.roadNum; row++)
        {
            float y = Mouse.Instance.GetLandY(x, row) + 1f;
            var shot = CreateBullet.Instance.SetBullet(x, y, row, 3, (int)BulletMoveWay.MoveRight);
            if (shot != null && shot.TryGetComponent<Bullet>(out var b))
            {
                b.fromType = (MixData.PlantType)thePlantType;
                b.Damage = dmg;
            }
        }
    }

    private void FireWave(Vector2 origin, float phase)
    {
        var shot = CreateBullet.Instance.SetBullet(origin.x, origin.y, thePlantRow,
            (int)CreateBullet.BulletType.SuperCherry, (int)BulletMoveWay.Sin);
        if (shot == null || !shot.TryGetComponent(out Bullet bullet)) return;
        bullet.Damage = attackDamage;
        bullet.fromType = (MixData.PlantType)thePlantType;
        bullet.theExistTime = phase;
    }
}
