using UnityEngine;

internal sealed class LongDoomReleaseClick : MonoBehaviour, IClickable
{
	internal LongDoomCaltrop owner;

	internal LongDoomCaltrop ToolTarget =>
		owner != null && owner.thePlantHealth > 0 && !owner.isAshy && owner.IsPlantActive() ? owner : null;

	public int Priority => 0;

	public bool OnClick(Mouse mouse)
	{
		return owner != null && owner.OnClicked(mouse);
	}
}
