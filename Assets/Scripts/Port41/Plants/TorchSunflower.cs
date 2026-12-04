using UnityEngine;

public class TorchSunflower : Producer
{

    protected override void ProduceSun()
    {
        base.ProduceSun();
        if (board == null) return;
        Vector2 center = shadow != null ? (Vector2)shadow.transform.position : (Vector2)transform.position;
        for (int i = board.bulletArray.Count - 1; i >= 0; i--)
        {
            Bullet b = board.bulletArray[i];
            if (b == null || b.isZombieBullet) continue;
            if (Vector2.Distance(b.transform.position, center) <= 1.8f)
            {
                b.Die();
                if (CreateCoin.Instance != null)
                    CreateCoin.Instance.SetCoin(thePlantColumn, thePlantRow, (int)ItemType.LittleSun, 0);
            }
        }
    }
}
