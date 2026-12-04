using UnityEngine;
using UnityEngine.Rendering;

public class ArmorZombie : Zombie
{
	protected virtual void FirstArmorBroken()
	{
	}

	protected virtual void SecondArmorBroken()
	{
	}

	protected override void FirstArmorFall()
	{
	}

	protected override void SecondArmorFall()
	{
	}

	protected void PlayArmorDebris(string childName)
	{
		int row = board != null ? board.VisualRow(theZombieRow) : theZombieRow;
		int planeIndex = 2 + theZombieRow;
		int order = TryGetComponent<SortingGroup>(out var group) ? group.sortingOrder + 1 : baseLayer + 29;
		foreach (Transform child in transform)
		{
			if (child.name != childName)
				continue;

			if (child.TryGetComponent<ParticleSystemRenderer>(out var renderer))
			{
				renderer.sortingLayerName = $"zombie{row}";
				if (group != null)
					renderer.sortingOrder = order;
				else if (!child.gameObject.activeSelf)
					renderer.sortingOrder += order;
			}
			if (!child.gameObject.activeSelf && child.TryGetComponent<ParticleSystem>(out var particles)
				&& board != null && theZombieRow >= 0 && planeIndex < board.transform.childCount)
			{
				particles.collision.AddPlane(board.transform.GetChild(planeIndex));
			}
			child.gameObject.SetActive(true);
		}
	}

	protected override int FirstArmorTakeDamage(int theDamage)
	{
		int num = theDamage;
		if (num < theFirstArmorHealth)
		{
			theFirstArmorHealth -= num;
			FirstArmorBroken();
			return 0;
		}
		num -= theFirstArmorHealth;
		Object.Destroy(theFirstArmor);
		FirstArmorFall();
		theFirstArmorHealth = 0;
		theFirstArmorType = 0;
		theFirstArmor = null;
		return num;
	}

	protected override int SecondArmorTakeDamage(int theDamage)
	{
		int num = theDamage;
		if (num < theSecondArmorHealth)
		{
			theSecondArmorHealth -= num;
			SecondArmorBroken();
			return 0;
		}
		num -= theSecondArmorHealth;
		Object.Destroy(theSecondArmor);
		SecondArmorFall();
		theSecondArmorHealth = 0;
		theSecondArmorType = 0;
		theSecondArmor = null;
		return num;
	}
}
