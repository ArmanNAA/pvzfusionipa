using System;
using UnityEngine;
using PlantType = MixData.PlantType;

[Serializable]
public sealed class LongDoomSavedBall
{
	public PlantType type;
	public bool ulti;
	public bool jala;
	public int damage;
	public int health;
	public int maxHealth;
	public int attributeCount;
	public int doomStacks;
	public Vector3 scale;
	public bool hasAnchor;
	public Vector3 anchorOffset;
}
