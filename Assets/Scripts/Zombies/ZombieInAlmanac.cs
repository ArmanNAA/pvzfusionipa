using UnityEngine;

public class ZombieInAlmanac : MonoBehaviour
{
	private void Start()
	{
		if (!TryGetComponent<Animator>(out var animator) || animator.runtimeAnimatorController == null)
			return;

		int idle = Animator.StringToHash("idle");
		if (animator.HasState(0, idle))
			animator.Play(idle, 0);

		int speed = Animator.StringToHash("Speed");
		foreach (var parameter in animator.parameters)
		{
			if (parameter.nameHash != speed || parameter.type != AnimatorControllerParameterType.Float)
				continue;

			animator.SetFloat(speed, 1.3f);
			break;
		}
	}
}
