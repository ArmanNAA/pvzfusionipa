using UnityEngine;

public class Plant_snowBird : Plantwalker
{
    public bool be;
    public GameObject changeSprite;

    protected override bool Reverse => true;

    protected override void Start()
    {
        base.Start();
        AttributeEvent();
    }

    protected override void AttackZombie(Zombie target)
    {
        base.AttackZombie(target);
        GameAPP.PlaySound(74, 0.2f);
    }

    protected override void TrySearchZombie()
    {
        if (be) base.TrySearchZombie();
    }

    protected override void UpdateGetTargetZombie()
    {
        if (be) base.UpdateGetTargetZombie();
    }

    protected override void OnUpdate()
    {
        if (be || board == null) return;
        int column = Lawnf.GetColumnFromX(shadow.transform.position.x);
        if (column >= board.columnNum - 1) facingLeft = true;
        if (column <= board.columnNum - 5) facingLeft = false;
    }

    protected override void OnTriggerEnter2D(Collider2D contact)
    {
        base.OnTriggerEnter2D(contact);
        OnTriggerStay2D(contact);
    }

    private void OnTriggerStay2D(Collider2D contact)
    {
        if (be || !contact.TryGetComponent(out Bullet bullet) || bullet.isZombieBullet
            || bullet.theBulletRow != thePlantRow) return;
        be = true;
        bullet.Die();
        BeZombie();
    }

    public void BeZombie()
    {
        Die((int)DieReason.BySelf);
        CreateZombie.Instance?.SetZombie(0, thePlantRow, 98, shadow.transform.position.x);
    }

    public override void Crashed()
    {
        if (!TravelRoguePlant.HasCrushProtection(this)) TakeDamage(20);
    }

    public override void TakeDamage(int damage)
    {
        be = true;
        base.TakeDamage(damage);
        if (changeSprite != null) Lawnf.ChangeSprite(thePlantHealth, thePlantMaxHealth, changeSprite);
    }

    public override void DieEvent(DieReason reason = DieReason.Default)
    {
        if (reason == DieReason.ByShovel)
            CreateZombie.Instance?.SetZombie(0, thePlantRow, 98, shadow.transform.position.x);
        else if (reason != DieReason.BySelf)
            CreateItem.Instance?.SetCoin(0, 0, (int)ItemType.BigSun, 0,
                shadow.transform.position + Vector3.up * 0.7f, true);
    }
}
