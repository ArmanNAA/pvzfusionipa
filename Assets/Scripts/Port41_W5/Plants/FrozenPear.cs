using UnityEngine;

public class FrozenPear : Plant
{
    public GameObject changeSprite;

    private bool beingBitten;

    protected override void Awake()
    {
        base.Awake();
        attributeCountdown = 1.5f;
    }

    protected override void Start()
    {
        base.Start();
        ReplaceSprite();
    }

    protected override void FixedUpdate()
    {
        base.FixedUpdate();
        beingBitten = false;
    }

    private void OnTriggerStay2D(Collider2D collision)
    {
        if (collision != null && collision.TryGetComponent<Zombie>(out var zombie)
            && zombie.theZombieRow == thePlantRow && zombie.theAttackTarget == gameObject
            && zombie.theStatus != 1)
            beingBitten = true;
    }

    public override void AttributeEvent()
    {
        attributeCountdown = beingBitten ? 3f : 1.5f;
        if (beingBitten)
            anim?.SetTrigger("shoot");
    }

    public virtual void Action()
    {
        if (board != null)
            ApplyCold(Lawnf.GetNearestZombie(transform.position, thePlantRow, 3.5f));
    }

    protected virtual void AnimShoot()
    {
        if (board == null || shadow == null) return;
        Vector2 center = (Vector2)shadow.transform.position + Vector2.up * 0.5f;
        board.boardAction?.CreateCherryExplode(center, thePlantRow, CherryBombType.IceCharry,
            attackDamage, thePlantType, ApplyCold);
    }

    private static void ApplyCold(Zombie target)
    {
        if (target == null) return;
        target.SetCold(15f);
        target.AddfreezeLevel(35);
    }

    public override void TakeDamage(int damage)
    {
        base.TakeDamage(damage);
        ReplaceSprite();
    }

    public override void Recover(int health)
    {
        base.Recover(health);
        ReplaceSprite();
    }

    protected virtual void ReplaceSprite()
    {
        if (changeSprite == null) return;
        bool intact = thePlantHealth >= thePlantMaxHealth / 2;
        if (changeSprite.TryGetComponent<Renderer>(out var renderer))
            renderer.enabled = intact;
        if (changeSprite.transform.childCount > 0)
            changeSprite.transform.GetChild(0).gameObject.SetActive(!intact);
    }
}
