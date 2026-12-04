using UnityEngine;

public class SeaHypno : Plant
{
    public virtual void Eat()
    {
        if (board != null && GameAPP.theGameStatus == 0 && thePlantHealth > 0)
            anim?.SetTrigger("eat");
    }

    public virtual void AnimEat()
    {
        if (board == null || GameAPP.theGameStatus != 0 || thePlantHealth <= 0) return;
        Vector3 position = transform.position;
        ParticleManager.Instance?.SetParticle(11, (Vector2)position + Vector2.up * 0.5f, thePlantRow);
        board.createZombie?.SetZombieWithMindControl(0, thePlantRow, (int)ZombieType.ZombieDuck, position.x, withEffect: true);
    }
}
