using UnityEngine;

public class IceCherry : Plant
{
    private int _energy;

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.TryGetComponent<Bullet>(out var b) && !b.isZombieBullet)
        {
            if (b.theBulletType == 1 || b.theBulletType == 3)
            {
                _energy += (b.theBulletType == 3) ? 10 : 2;
                b.Die();
                FlashOnce();
                if (_energy >= 100)
                {
                    _energy -= 100;
                    if (CreateCoin.Instance != null)
                    {
                        CreateCoin.Instance.SetCoin(thePlantColumn, thePlantRow, 0, 0);
                        CreateCoin.Instance.SetCoin(thePlantColumn, thePlantRow, 0, 0);
                    }
                }
            }
        }
    }

    public override void Die(int reason = 0)
    {
        if (board != null && reason == 0)
        {
            Vector2 pos = shadow != null ? (Vector2)shadow.transform.position : (Vector2)transform.position;
            board.CreateExplode(pos + new Vector2(0f, 0.4f), thePlantRow);
            board.CreateFreeze(pos);
            foreach (GameObject item in board.zombieArray)
            {
                if (item != null && item.TryGetComponent<Zombie>(out var z) && !z.isMindControlled && Vector2.Distance(z.transform.position, pos) <= 3.5f)
                {
                    z.SetFreeze(10f);
                }
            }
        }
        base.Die(reason);
    }

    public override void DieEvent(DieReason reason = DieReason.Default)
    {
        if (board == null || reason == DieReason.ByShovel) return;
        Vector3 pos = shadow != null ? shadow.transform.position : transform.position;
        new BoardAction(board).CreateCherryExplode(pos, thePlantRow, CherryBombType.IceCharry, 1800, thePlantType);
    }
}
