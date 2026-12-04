public class DoomNut : WallNut
{
    public override void DieEvent(DieReason reason = DieReason.Default)
    {
        if (reason != DieReason.ByMix)
            board?.boardAction.SetDoom(thePlantColumn, thePlantRow, setPit: true,
                damage: attackDamage, fromType: thePlantType);
    }
}
