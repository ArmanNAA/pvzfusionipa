using UnityEngine;

public class Bullet_doomMelon : Bullet_melon
{
    private bool impactResolved;

    protected override void CheckZombie(GameObject zombie)
    {
        if (!TryGetComponent<Port41LobbedBulletMover>(out _))
            base.CheckZombie(zombie);
    }

    protected override void HitZombie(GameObject zombie)
    {
        // This lob resolves through the landing effect for either contact path.
        HitLand();
    }

    public override void HitLand()
    {
        if (IsDestructionRequested || impactResolved) return;
        impactResolved = true;

        Vector3 position = transform.position;
        int column = Lawnf.GetColumnFromX(position.x);
        var board = Board.Instance;
        var grid = board != null ? board.EnsureGridSystem().GetGrid(column, theBulletRow) : null;
        if (grid != null && grid.pitNum <= 0 && grid.boxType != BoxType.Water)
        {
            var crater = new BoardAction(board).SetDoom(column, theBulletRow, setPit: true,
                damage: theBulletDamage, fromType: (int)fromType);
            if (crater != null) crater.Embered = true;
        }
        else
        {
            var particle = CreateParticle.SetParticle(27, position, theBulletRow);
            if (particle != null) particle.transform.localScale *= 2f;
            AoeDamage.BigBomb(position + Vector3.up * 0.7f, 1.5f, zombieLayer, theBulletRow,
                theBulletDamage / 9, (int)fromType);
            GameAPP.PlaySound(70, 0.5f, 1f);
        }

        Die();
    }
}
