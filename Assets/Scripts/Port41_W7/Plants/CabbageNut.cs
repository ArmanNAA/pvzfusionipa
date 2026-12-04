public class CabbageNut : MelonNut
{
    protected override int GetBulletType() => 52;

    protected override void SaveDamage(int damage)
    {
        if (board == null || damage <= 0) return;

        int multiplier = board.boardTag.rogueShooting ? 10 : GetDamageMultiplier(damage);
        SetSavedDamage((int)System.Math.Min(thePlantMaxHealth, savedDamage + (long)damage * multiplier));
    }

    public override void SaveDamage() => SaveDamage(150);
}
