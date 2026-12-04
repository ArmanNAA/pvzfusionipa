public class GoldDoom : Plant
{
    public override bool SuperSkill()
    {
        if (attributeCountdown > 0f || board == null)
            return false;

        board.boardAction.SetDoom(thePlantColumn, thePlantRow, setPit: false,
            damage: attackDamage, fromType: thePlantType);
        attributeCountdown = 30f;
        Recover(thePlantMaxHealth);
        return true;
    }
}
