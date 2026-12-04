public class Jalakelp : Tanglekelp
{
	private bool deathStarted;

	public override void DieEvent(DieReason reason = DieReason.Default)
	{
		if (deathStarted) return;
		deathStarted = true;
		if (board != null)
			board.boardAction.CreateFireLine(thePlantRow, 1800, fromType: thePlantType);
		base.DieEvent(reason);
	}
}
