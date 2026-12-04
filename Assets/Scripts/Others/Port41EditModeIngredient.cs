#if UNITY_EDITOR
/// <summary>Fusion can consume this test ingredient without scheduling an end-of-frame Destroy in EditMode.</summary>
public sealed class Port41EditModeIngredient : Plant
{
	public override void Die(int reason = 0)
	{
		TryRemoveFromList();
	}
}
#endif
