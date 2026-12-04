using System;
using UnityEngine;

[Serializable]
public struct BigDoomNutDamageArt
{
	[SerializeField]
	public SpriteRenderer body;

	[SerializeField]
	public Sprite intact;

	[SerializeField]
	public Sprite damaged;

	[SerializeField]
	public Sprite heavilyDamaged;

	public void UpdateSprite(int health, int maxHealth)
	{
		if (body == null) return;

		Sprite target;
		if ((long)health * 3L <= maxHealth)
			target = heavilyDamaged;
		else if ((long)health * 3L <= (long)maxHealth * 2L)
			target = damaged;
		else
			target = intact;

		if (body.sprite != target)
			body.sprite = target;
	}
}
