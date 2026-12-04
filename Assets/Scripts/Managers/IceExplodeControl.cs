using UnityEngine;

public class IceExplodeControl : MonoBehaviour
{
	private SpriteRenderer r;

	private Color color;

	private void Start()
	{
		ResetForPool();
	}

	internal void ResetForPool()
	{
		r = GetComponent<SpriteRenderer>();
		if (r != null) color = r.color;
	}

	private void FixedUpdate()
	{
		Tick();
	}

	internal void Tick()
	{
		if (r == null || color.a <= 0f) return;
		color.a = Mathf.Max(0f, color.a - 0.04f);
		r.color = color;
	}
}
