using Cysharp.Threading.Tasks;
using UnityEngine;

public class FlyingThreePeater_sp : SuperThreePeater_sp
{
    private const int SuperFirePea = 87;
    private bool retiring;

    protected override void Awake()
    {
        base.Awake();
        isFly = true;
    }

    protected override GameObject FireShot()
    {
        if (board == null) return null;
        Transform muzzle = transform.Find("Shoot") ?? transform.Find("shoot");
        Vector3 origin = muzzle != null ? muzzle.position : transform.position + new Vector3(0.45f, 0.35f, 0f);
        int damage = Port41ContentBootstrap.GetPlantAttackDamage(this, 40);
        GameObject shot = Port41BulletHelper.SpawnBullet(origin.x, origin.y, thePlantRow, 0, 0, damage);
        GameAPP.PlaySound(Random.Range(3, 5), 0.5f, 1f);
        return shot;
    }

    public override void Die(int reason = 0)
    {
        if (retiring) return;
        retiring = true;
        // Default retirement in the parent also fires every row. The volley owns that effect here.
        int cleanupReason = reason == (int)DieReason.Default && board != null && !board.isIZ
            ? (int)DieReason.BySelf
            : reason;
        base.Die(cleanupReason);
    }

    public override void DieEvent(DieReason reason = DieReason.Default)
    {
        Board owner = board;
        if (owner == null || owner != Board.Instance) return;
        DeathVolley(owner, transform.position.x, attackDamage, (MixData.PlantType)thePlantType).Forget();
    }

    public override void DieEventMustExecute(DieReason reason = DieReason.Default)
    {
        if (reason == DieReason.ByShovel && board != null && board == Board.Instance)
            Lawnf.SetDroppedCard(transform.position, MixData.PlantType.SuperThreePeater_sp);
    }

    public override void Zhnahou8()
    {
        DieEvent();
    }

    private static async UniTask DeathVolley(Board owner, float x, int damage, MixData.PlantType source)
    {
        var token = owner.GetCancellationTokenOnDestroy();
        var actions = new BoardAction(owner);
        for (int shot = 0; shot < 6; shot++)
        {
            if (owner == null || owner != Board.Instance) return;
            for (int row = 0; row < owner.roadNum; row++)
            {
                if (shot < 4)
                    actions.CreateFireLine(row, damage * 10, fix: true, shake: false, fromType: (int)source);

                float ground = Mouse.Instance != null
                    ? Mouse.Instance.GetLandY(x, row)
                    : Lawnf.GetBoxYFromRow(row);
                GameObject projectile = CreateBullet.Instance?.SetBullet(x, ground + 0.7f, row,
                    SuperFirePea, (int)BulletMoveWay.MoveRight_threePeater);
                if (projectile != null && projectile.TryGetComponent<Bullet>(out var bullet))
                {
                    bullet.Damage = damage;
                    bullet.fromType = source;
                }
            }
            if (shot < 5 && await UniTask.Delay(167, cancellationToken: token).SuppressCancellationThrow()) return;
        }
    }
}
