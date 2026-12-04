using UnityEngine;

public class BloverUmbrella : Plant
{
    private void BlockAnimation()
    {
        if (this.GetPlantStatus() != PlantStatus.Default) return;
        anim.SetTrigger("block");
        this.SetPlantStatus(PlantStatus.Umbrella_blocking);
    }

    public void Block(Bullet shot)
    {
        if (shot == null || shot.UmbrellaRedirected) return;
        BlockAnimation();
        shot.UmbrellaRedirected = true;
        if (shot.theBulletType is 3 or 233)
        {
            EffectManager.SetEffect(this, EffectType.Curse, 1f, 10f);
            TakeDamage(100);
        }
        FlashOnce();
        shot.currentDireciton = new Vector2(shot.currentDireciton.x * 2f, -shot.currentDireciton.y);
        if (shot.TryGetComponent(out Rigidbody2D body))
            body.velocity = new Vector2(body.velocity.x * 2f, -body.velocity.y);
        GameAPP.PlaySound(Random.Range(0, 3));
    }

    private void OnTriggerEnter2D(Collider2D hit)
    {
        if (hit.TryGetComponent(out Bullet shot) && shot.isZombieBullet && shot.theBulletRow == thePlantRow)
            Block(shot);
    }

    public void BlockBungi(BungiZombie zombie)
    {
        GameAPP.PlaySound(106);
        BlockAnimation();
        zombie.Blocked();
    }
}
