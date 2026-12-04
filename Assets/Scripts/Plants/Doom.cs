using System.Collections.Generic;
using UnityEngine;

public class Doom : MonoBehaviour
{
	private Vector2 pos = new Vector2(0f, 0f);

	private const float range = 5f;

	public int theDoomType;
	internal float maLiangDamageMultiplier = 1f;

	private Board board;
	private bool projectileVisual;

	internal static GameObject ShowProjectileParticle(int id, Vector2 position, int row)
	{
		var manager = ParticleManager.Instance;
		var prefab = GameAPP.particlePrefab[id];
		GameObject effect = manager != null ? manager.Spawn(prefab, position, row)
			: CreateParticle.SetParticle(id, position, row);
		if (effect != null && effect.TryGetComponent<Doom>(out var doom))
			doom.projectileVisual = true;
		return effect;
	}

	private void Start()
	{
		if (projectileVisual) return;
		board = GetComponentInParent<Board>();
		if (board == null) board = Board.Instance;
		if (board == null) return;
		pos = base.transform.position;
		Explode();
	}

	private void Explode()
	{
		if (theDoomType == 0)
		{
			NormalDoom();
		}
		if (theDoomType == 1)
		{
			IceDoom();
		}
	}

	private void IceDoom()
	{
		List<Zombie> list = new List<Zombie>();
		foreach (GameObject item in board.zombieArray)
		{
			if (item != null)
			{
				Zombie component = item.GetComponent<Zombie>();
				if (!component.isMindControlled)
				{
					list.Add(component);
				}
			}
		}
		foreach (Zombie item2 in list)
		{
			if (item2.theHealth > 1800f)
			{
				item2.TakeDamage(3, 1800);
				continue;
			}
			item2.SetCold(10f);
			item2.Charred();
		}
	}

	private void NormalDoom()
	{
		var hit = new HashSet<Zombie>();
		Collider2D[] array = Physics2D.OverlapCircleAll(pos, range);
		foreach (Collider2D collider2D in array)
		{
			if (BulletHitFilter.TryResolveZombie(collider2D, out var component) && component.board == board
				&& !component.isMindControlled && component.theStatus != 1 && hit.Add(component))
			{
				int damage = Mathf.RoundToInt(1800 * maLiangDamageMultiplier);
				if (component.theHealth > damage)
				{
					component.TakeDamage(10, damage);
				}
				else
				{
					component.Charred();
				}
			}
		}
	}

	private void OnDrawGizmosSelected()
	{
		Gizmos.color = Color.red;
		Collider2D[] array = Physics2D.OverlapCircleAll(pos, 5f, 0);
		foreach (Collider2D obj in array)
		{
			Gizmos.color = Color.green;
			Gizmos.DrawSphere(obj.bounds.center, 0.1f);
		}
	}

	private void Die()
	{
		Object.Destroy(base.gameObject);
	}

	public static Doom SetDoom(Board board, Vector2 position, DoomType doomType, System.Action action = null, bool sprit = true)
	{
		Board b = board != null ? board : Board.Instance;
		if (b == null) return null;
		bool isIce = doomType == DoomType.IceDoom || doomType == DoomType.IceDoom_big;
		bool isBig = doomType == DoomType.Nuclear || doomType == DoomType.Nuclear2 || doomType == DoomType.Fire_big || doomType == DoomType.Portal_big || doomType == DoomType.IceDoom_big;
		int row = Mouse.Instance != null ? Mouse.Instance.GetRowFromY(position.y) : 2;
		if (sprit)
		{
			ShowProjectileParticle(isIce ? (int)ParticleType.IceDoom : (int)ParticleType.Doom,
				position, Mathf.Clamp(row, 0, 5));
		}
		GameAPP.PlaySound(41);
		ScreenShake.TriggerShake(isBig ? 0.25f : 0.12f);
		float radius = isBig ? 9.5f : 5.0f;
		int damage = doomType == DoomType.Nuclear2 ? 3600 : (isBig ? 2400 : 1800);
		if (b.zombieArray != null)
		{
			for (int i = b.zombieArray.Count - 1; i >= 0; i--)
			{
				GameObject go = b.zombieArray[i];
				if (go == null || !go.TryGetComponent<Zombie>(out var z) || z.theStatus == 1 || z.isMindControlled) continue;
				if (!isBig && Vector2.Distance(go.transform.position, position) > radius) continue;
				if (isIce)
				{
					z.SetCold(10f);
					z.SetFreeze(4f);
				}
				if (z.theHealth > damage) z.TakeDamage(isIce ? 3 : 10, damage);
				else z.Charred();
			}
		}
		action?.Invoke();
		return null;
	}
}
