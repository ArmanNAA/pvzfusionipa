using UnityEngine;

public class Bullet_cabbage_explode : Bullet_cabbage
{
    protected override void HitZombie(GameObject zombie)
    {
        if (zombie == null || !zombie.TryGetComponent<Zombie>(out var target))
        {
            HitLand();
            return;
        }

        target.SetJalaed();
        Explode(target.theZombieRow);
        CabbageFume.RelayLobImpact(this, target.board);
    }

    public override void HitLand()
    {
        Explode(theBulletRow);
    }

    private void Explode(int row)
    {
        var lawn = Board.Instance;
        if (lawn != null)
        {
            lawn.boardAction.CreateCherryExplode(transform.position, row, CherryBombType.Bullet,
                damage: Damage, fromType: (int)fromType);
        }
        Die();
    }
}
