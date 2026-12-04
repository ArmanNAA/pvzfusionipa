using System;
using UnityEngine;

// Construct display objects from their visuals. Combat prefab components never enter a preview scene.
public static class ZombiePreview
{
	public static SpriteRenderer FindPortrait(GameObject prefab)
	{
		if (prefab == null) return null;
		if (prefab.TryGetComponent<SpriteRenderer>(out var root) && root.enabled && HasRenderableGeometry(root.sprite)) return root;
		SpriteRenderer fallback = null;
		foreach (var part in prefab.GetComponentsInChildren<SpriteRenderer>())
		{
			if (!part.enabled || !HasRenderableGeometry(part.sprite) || part.name.IndexOf("shadow", StringComparison.OrdinalIgnoreCase) >= 0) continue;
			if (part.name.IndexOf("head", StringComparison.OrdinalIgnoreCase) >= 0) return part;
			if (fallback == null) fallback = part;
		}
		return fallback;
	}

	public static GameObject CreateCursor(int id)
	{
		GameObject prefab = id == -5 ? GameAPP.prePlantPrefab[256] : GameAPP.preZombiePrefab[id];
		var part = FindPortrait(prefab);
		if (part == null && id >= 0)
		{
			prefab = GameAPP.zombiePrefab[id];
			part = FindPortrait(prefab);
		}
		if (part == null) return null;
		var cursor = new GameObject(prefab.name) { tag = "Preview" };
		cursor.transform.localScale = part.transform.lossyScale;
		cursor.transform.rotation = part.transform.rotation;
		var renderer = CopySprite(part, cursor);
		renderer.maskInteraction = SpriteMaskInteraction.None;
		renderer.sortingLayerName = "UI";
		renderer.sortingOrder = 1000;
		return cursor;
	}

	// Keep the original multipart idle rig and sprite masks in the pre-wave lineup.
	public static GameObject CreateLineup(int id, Transform board)
	{
		var source = GameAPP.zombiePrefab[id];
		if (source == null) return null;
		// A mesh-only unit can supply an authored sprite preview without loading a combat skeleton.
		if (source.GetComponentInChildren<SpriteRenderer>(true) == null)
		{
			var portrait = FindPortrait(GameAPP.preZombiePrefab[id]);
			if (portrait == null) return null;
			var standee = new GameObject(source.name) { tag = "Zombie" };
			standee.transform.SetParent(board, false);
			standee.transform.localScale = portrait.transform.lossyScale;
			CopySprite(portrait, standee).maskInteraction = SpriteMaskInteraction.None;
			return standee;
		}
		var root = new GameObject(source.name) { tag = "Zombie" };
		root.SetActive(false);
		root.transform.SetParent(board, false);
		root.transform.localScale = source.transform.localScale;
		bool legacyAnimation = Enum.IsDefined(typeof(InitZombieList.ZombietType), id) || id == 1;
		CopyVisualTree(source.transform, root, legacyAnimation);
		root.SetActive(true);
		return root;
	}

	private static void CopyVisualTree(Transform source, GameObject target, bool legacyAnimation)
	{
		if (source.TryGetComponent<SpriteRenderer>(out var sprite)) CopySprite(sprite, target);
		if (source.TryGetComponent<SpriteMask>(out var mask))
		{
			var copy = target.AddComponent<SpriteMask>();
			copy.sprite = HasRenderableGeometry(mask.sprite) ? mask.sprite : null;
			copy.alphaCutoff = mask.alphaCutoff;
			copy.isCustomRangeActive = mask.isCustomRangeActive;
			copy.backSortingLayerID = mask.backSortingLayerID;
			copy.frontSortingLayerID = mask.frontSortingLayerID;
			copy.backSortingOrder = mask.backSortingOrder;
			copy.frontSortingOrder = mask.frontSortingOrder;
			copy.enabled = mask.enabled;
		}
		if (legacyAnimation && source.TryGetComponent<Animator>(out var animator) && animator.runtimeAnimatorController != null)
		{
			var copy = target.AddComponent<Animator>();
			copy.fireEvents = false;
			copy.runtimeAnimatorController = animator.runtimeAnimatorController;
			copy.enabled = animator.enabled;
		}
		foreach (Transform child in source)
		{
			var node = new GameObject(child.name);
			node.transform.SetParent(target.transform, false);
			node.transform.localPosition = child.localPosition;
			node.transform.localRotation = child.localRotation;
			node.transform.localScale = child.localScale;
			node.SetActive(child.gameObject.activeSelf);
			CopyVisualTree(child, node, legacyAnimation);
		}
	}

	// Some imported optional parts have an empty rect and a non-finite pivot.
	internal static bool HasRenderableGeometry(Sprite sprite)
	{
		if (sprite == null) return false;
		Rect rect = sprite.rect;
		Vector2 pivot = sprite.pivot;
		return rect.width > 0f && rect.height > 0f && !float.IsInfinity(rect.width) && !float.IsInfinity(rect.height)
			&& !float.IsNaN(pivot.x) && !float.IsNaN(pivot.y)
			&& !float.IsInfinity(pivot.x) && !float.IsInfinity(pivot.y);
	}

	private static SpriteRenderer CopySprite(SpriteRenderer source, GameObject owner)
	{
		var renderer = owner.AddComponent<SpriteRenderer>();
		renderer.sprite = HasRenderableGeometry(source.sprite) ? source.sprite : null;
		renderer.sharedMaterial = source.sharedMaterial;
		renderer.color = source.color;
		renderer.flipX = source.flipX;
		renderer.flipY = source.flipY;
		renderer.drawMode = source.drawMode;
		if (source.drawMode != SpriteDrawMode.Simple) renderer.size = source.size;
		renderer.maskInteraction = source.maskInteraction;
		renderer.sortingLayerID = source.sortingLayerID;
		renderer.sortingOrder = source.sortingOrder;
		renderer.enabled = source.enabled;
		return renderer;
	}
}
