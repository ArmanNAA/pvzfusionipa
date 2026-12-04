using UnityEngine;

public class CherryNutZ : WallNutZ
{
	protected override void FirstArmorBroken()
	{
		if ((float)theFirstArmorHealth < (float)(theFirstArmorMaxHealth * 2) / 3f && theFirstArmorBroken < 1)
		{
			theFirstArmorBroken = 1;
			SetCrackSprite(16);
		}
		if ((float)theFirstArmorHealth < (float)theFirstArmorMaxHealth / 3f && theFirstArmorBroken < 2)
		{
			theFirstArmorBroken = 2;
			SetCrackSprite(17);
		}
	}

	private void SetCrackSprite(int spriteId)
	{
		if (theFirstArmor == null || !theFirstArmor.TryGetComponent<SpriteRenderer>(out var renderer))
			return;
		var sprite = GameAPP.spritePrefab[spriteId];
		if (sprite != null)
			renderer.sprite = sprite;
	}
}
