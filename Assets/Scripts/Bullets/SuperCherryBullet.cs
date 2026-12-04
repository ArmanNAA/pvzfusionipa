using UnityEngine;

public class SuperCherryBullet : Bullet_superCherry
{
	private Vector2 ballisticVelocity;
	private bool ballistic;

	protected override bool UsesLegacyZeroDamage => !ballistic;

	internal bool TryGetBallisticVelocity(out Vector2 velocity)
	{
		velocity = ballisticVelocity;
		return ballistic;
	}

	internal void SetBallisticVelocity(Vector2 velocity)
	{
		ballistic = true;
		ballisticVelocity = velocity;
	}

	protected override void FixedUpdate()
	{
		if (IsDestructionRequested) return;
		if (ballistic && !HasExploded && GameAPP.theGameStatus == 0)
		{
			Vector3 position = transform.position + (Vector3)(ballisticVelocity * Time.fixedDeltaTime);
			transform.position = position;
			float landY = Mouse.Instance != null
				? Mouse.Instance.GetLandY(position.x, theBulletRow)
				: startPosition.y - 0.55f;
			if (shadow != null)
				shadow.transform.position = new Vector3(position.x, landY + 0.2f, position.z);
			if (ballisticVelocity.y < 0f && position.y < landY + 0.5f)
			{
				HitLand();
				return;
			}
		}
		base.FixedUpdate();
	}
}
