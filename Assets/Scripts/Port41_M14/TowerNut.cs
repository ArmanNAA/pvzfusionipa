using UnityEngine;
using PlantType = MixData.PlantType;

public class TowerNut : TowerPlant
{
    public TowerNut()
    {
        towards = Corner.Towards.right;
    }

    protected override void Awake()
    {
        base.Awake();
        isNut = true;
    }

    protected override void Start()
    {
        base.Start();
        ReplaceSprite();
    }

    protected virtual void OnTriggerStay2D(Collider2D collision)
    {
        if (collision != null && collision.TryGetComponent<Zombie>(out var zombie)
            && zombie.theZombieRow == thePlantRow && zombie.theAttackTarget == gameObject
            && zombie.theStatus != 1)
        {
            thePlantSpeed = 0f;
        }
    }

    protected override void FixedUpdate()
    {
        base.FixedUpdate();
        thePlantSpeed = theConstSpeed;
    }

    protected virtual void ReplaceSprite()
    {
        if (transform.childCount < 3) return;
        int upper = thePlantMaxHealth * 2 / 3;
        int lower = thePlantMaxHealth / 3;
        if (thePlantHealth == upper || thePlantHealth == lower) return;

        int tier = thePlantHealth > upper ? 0 : thePlantHealth > lower ? 1 : 2;
        for (int i = 0; i < 3; i++)
            transform.GetChild(i).gameObject.SetActive(i == tier);
    }

    protected override bool Shootable() => false;

    public override void TakeDamage(int damage)
    {
        TakeDamage(damage, null);
    }

    public virtual void TakeDamage(int damage, IDamageMaker damageFrom, DamageType damageType = 0,
        PlantType reportType = (PlantType)(-1), bool fix = false)
    {
        base.TakeDamage(damage);
        ReplaceSprite();
    }

    public override void Recover(int health)
    {
        base.Recover(health);
        ReplaceSprite();
    }
}
