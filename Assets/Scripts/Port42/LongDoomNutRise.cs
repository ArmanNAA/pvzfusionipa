using System.Collections.Generic;
using UnityEngine;

[DefaultExecutionOrder(150)]
internal sealed class LongDoomNutRise : MonoBehaviour
{
	private List<Transform> nodes;
	private float depth;
	private float time;
	private float applied;

	internal void Initialize(List<Transform> visuals, float sink)
	{
		nodes = visuals;
		depth = sink;
	}

	private void RemoveOffset()
	{
		if (nodes == null) return;
		Vector3 offset = Vector3.up * applied;
		foreach (Transform t in nodes)
		{
			if (t != null)
				t.position += offset;
		}
		applied = 0f;
	}

	private void Update()
	{
		RemoveOffset();
	}

	private void LateUpdate()
	{
		if (GameAPP.theGameStatus == 0)
			time += Time.deltaTime;

		if (time >= 0.18f)
		{
			Destroy(this);
			return;
		}

		float t = Mathf.Clamp01(time / 0.18f);
		float smooth = 3f * t * t - 2f * t * t * t;
		applied = (1f - smooth) * depth;

		Vector3 offset = Vector3.up * applied;
		if (nodes == null) return;
		foreach (Transform tr in nodes)
		{
			if (tr != null)
				tr.position -= offset;
		}
	}

	private void OnDestroy()
	{
		RemoveOffset();
	}
}
