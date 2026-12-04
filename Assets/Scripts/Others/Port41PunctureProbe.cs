#if UNITY_EDITOR
using UnityEngine;

// A message receiver separate from Zombie, as on a vehicle with a bespoke controller.
[ExecuteAlways]
public sealed class Port41PunctureProbe : MonoBehaviour
{
	public int Hits { get; private set; }

	public void KillByCaltrop()
	{
		Hits++;
	}
}
#endif
