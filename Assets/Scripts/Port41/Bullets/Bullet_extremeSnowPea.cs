using UnityEngine;

public class Bullet_extremeSnowPea : SnowPea
{
    private SpriteRenderer _sprite;
    public int MagicSnowChill { get; set; } = 25;

    protected override void HitZombie(GameObject zombie)
    {
        if (zombie.TryGetComponent<Zombie>(out var z))
        {
            z.TakeSourcedDamage(DamageType.Ice, theBulletDamage, fromType);
            z.SetCold(15f);
            z.AddfreezeLevel(MagicSnowChill);
            if (GameAPP.particlePrefab[24] != null && Board.Instance != null)
            {
                GameObject fx = Object.Instantiate(GameAPP.particlePrefab[24], transform.position, Quaternion.identity, Board.Instance.transform);
                fx.name = GameAPP.particlePrefab[24].name;
            }
            PlaySound(z);
        }
        Die();
    }

    protected override void Awake()
    {
        base.Awake();
        if (transform.childCount > 0)
            _sprite = transform.GetChild(0).GetComponent<SpriteRenderer>();
    }

    protected override void Update()
    {
        base.Update();
        if (TryGetComponent<Rigidbody2D>(out var rb))
            transform.rotation = Lawnf.GetRotateFromSpeed(rb.velocity);
    }
}
