using UnityEngine;

public class PotatoPumpkin : Pumpkin
{
    private int deepestCrack;
    private bool _explodedDie;

    protected override void Awake()
    {
        base.Awake();
        isShort = true;
    }

    public override void TakeDamage(int damage)
    {
        if (_explodedDie) return;
        base.TakeDamage(damage);
    }

    public void Explode() => Explode(500);

    private void Explode(int damage)
    {
        if (board == null) return;
        Vector3 position = shadow != null ? shadow.transform.position : transform.position;
        AoeDamage.SmallBombPotato(position, 1f, zombieLayer, thePlantRow, damage, thePlantType);
        CreateParticle.SetParticle(226, position, thePlantRow, false);
        GameAPP.PlaySound(47);
    }

    public override void DieEvent(DieReason reason = DieReason.Default)
    {
        if (_explodedDie) return;
        _explodedDie = true;
        Explode(1800);
    }

    protected override void ReplaceSprite()
    {
        if (transform.childCount < 3) return;
        int crack = 0;
        if (thePlantHealth < thePlantMaxHealth / 3)
            crack = 2;
        else if (thePlantHealth < thePlantMaxHealth * 2 / 3)
            crack = 1;
        for (int i = 0; i < 3; i++)
            transform.GetChild(i).gameObject.SetActive(i == crack);

        if (crack <= deepestCrack) return;
        deepestCrack = crack;
        Explode();
    }
}
