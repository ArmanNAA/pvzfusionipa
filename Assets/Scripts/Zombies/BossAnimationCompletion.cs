using UnityEngine;
using UnityEngine.Scripting;

// Receives the existing boss death clip event once the board has counted the defeat.
[DisallowMultipleComponent]
public sealed class BossAnimationCompletion : MonoBehaviour
{
	[Preserve]
	public void DieAnimOver()
	{
		if (TryGetComponent<ZombieBoss>(out var boss) && boss.theStatus == (int)InitZombieList.ZombieStatus.Dying)
			Destroy(gameObject);
	}
}
